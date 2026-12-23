using UnityEngine;

namespace Yanki
{
    public abstract class GuardState : NpcState
    {
        protected readonly GuardBrain g;
        protected GuardState(GuardBrain brain) => g = brain;
        protected float Elapsed => g.Machine.TimeInState;
        protected static PlayerStealth Player => PlayerStealth.Instance;
    }

    /// <summary>Durakları sırayla gezer, her birinde durup etrafa bakar.</summary>
    public class GuardPatrol : GuardState
    {
        float waitUntil;
        bool waiting;
        public GuardPatrol(GuardBrain b) : base(b) { }

        public override void Enter()
        {
            g.Mood = NpcMood.Calm;
            g.Body.LookAt = null;
            g.TorchColor(new Color(1f, 0.93f, 0.8f));
        }

        public override void Tick()
        {
            if (g.Awareness > 0.3f) { g.Machine.Change(new GuardSuspicious(g)); return; }
            if (waiting)
            {
                g.Halt();
                if (Time.time < waitUntil) return;
                waiting = false;
                g.Body.StopAction();
                g.RouteIndex = (g.RouteIndex + 1) % g.Route.Length;
                return;
            }
            var stop = g.Route[g.RouteIndex];
            bool reachable = g.GoTo(stop.position, g.Config.walkSpeed);
            if (reachable && !g.Arrived) return;
            waiting = true;
            waitUntil = Time.time + Random.Range(2.5f, 5f);
            bool radio = Random.value < 0.5f;
            g.Body.PlayAction(radio ? "Radio" : "LookAround");
            if (radio) g.Barks.Say("telsiz", 0.8f, 0.8f);
        }

        public override void Exit() => g.Body.StopAction();
    }

    /// <summary>"Bir şey mi vardı?" Durur, şüpheli yöne döner; göstergesi dolarsa kovalar.</summary>
    public class GuardSuspicious : GuardState
    {
        public GuardSuspicious(GuardBrain b) : base(b) { }

        public override void Enter()
        {
            g.Mood = NpcMood.Curious;
            if (!g.Barks.Say("kim", 0f, 1f)) g.Voice.Mutter();
        }

        public override void Tick()
        {
            g.Halt();
            g.Face(g.Interest, 170f);
            g.Body.LookAt = g.Interest + Vector3.up * 1.2f;
            if (g.Awareness >= 1f) g.Machine.Change(new GuardChase(g));
            else if (Elapsed > 1.5f && !g.Vision.Sees) g.Machine.Change(new GuardInvestigate(g));
            else if (Elapsed > 6f) g.Machine.Change(new GuardInvestigate(g));
        }
    }

    /// <summary>Sesin geldiği yere gidip bakar.</summary>
    public class GuardInvestigate : GuardState
    {
        float arrivedAt = -1f;
        public GuardInvestigate(GuardBrain b) : base(b) { }

        public override void Enter() => g.Mood = NpcMood.Curious;

        public override void Tick()
        {
            if (g.Awareness >= 1f) { g.Machine.Change(new GuardChase(g)); return; }
            if (arrivedAt < 0f)
            {
                g.Body.LookAt = g.Interest + Vector3.up;
                bool reachable = g.GoTo(g.Interest, g.Config.investigateSpeed, 1.2f);
                if ((reachable && !g.Arrived) && Elapsed < 25f) return;
                arrivedAt = Time.time;
                g.Body.LookAt = null;
                g.Body.PlayAction("LookAround");
                return;
            }
            g.Halt();
            if (Time.time - arrivedAt <= g.Config.investigateSeconds) return;
            g.Barks.Say("vazgec", 0f, 2f);
            g.Machine.Change(new GuardPatrol(g));
        }

        public override void Exit() { g.Body.StopAction(); g.Body.LookAt = null; }
    }

    /// <summary>Koşarak kovalar. Gözden kaybederse son görülen yere gider, sonra aramaya geçer.</summary>
    public class GuardChase : GuardState
    {
        float lastSeen;
        public GuardChase(GuardBrain b) : base(b) { }

        public override void Enter()
        {
            bool fresh = g.Mood != NpcMood.Hostile;
            g.Mood = NpcMood.Hostile;
            g.Awareness = 1f;
            lastSeen = Time.time;
            g.TorchColor(new Color(1f, 0.72f, 0.55f));
            if (fresh) g.RaiseAlarm();
        }

        public override void Tick()
        {
            if (!Player.Targetable) { g.Awareness = 0f; g.Machine.Change(new GuardPatrol(g)); return; }
            if (g.Vision.Sees) { lastSeen = Time.time; g.Interest = Player.transform.position; }
            // Kısa süre boyunca oyuncunun nereye gittiğini tahmin eder; köşede hemen kaybetmez.
            else if (Time.time - lastSeen < 0.8f) g.Interest = Player.transform.position;
            g.Body.LookAt = g.Interest + Vector3.up * 1.3f;
            g.GoTo(g.Interest, g.Config.chaseSpeed, 0.6f);
            if (g.PlayerDistance < g.Config.attackRange && g.Vision.HasLine(Player.ChestPosition)) g.Machine.Change(new GuardAttack(g));
            else if (Time.time - lastSeen > g.Config.loseSightSeconds) g.Machine.Change(new GuardSearch(g));
        }
    }

    /// <summary>Hazırlanır, hamle yapar, toparlanır. Hazırlık sırasında kaçan oyuncu kurtulur.</summary>
    public class GuardAttack : GuardState
    {
        bool struck;
        public GuardAttack(GuardBrain b) : base(b) { }

        public override void Tick()
        {
            g.Halt();
            g.Face(Player.transform.position, struck ? 60f : 420f);
            float t = Elapsed;
            g.Body.ReachFor = t < g.Config.attackWindup + 0.35f ? Player.ChestPosition : null;
            if (!struck && t >= g.Config.attackWindup)
            {
                struck = true;
                if (g.PlayerDistance < g.Config.attackRange + 0.35f) Player.Health.TakeHit(g.Config.damage, g.transform.position);
            }
            if (t > g.Config.attackWindup + g.Config.attackRecover) g.Machine.Change(new GuardChase(g));
        }

        public override void Exit() => g.Body.ReachFor = null;
    }

    /// <summary>Son görülen yerin çevresinde birkaç noktayı arar.</summary>
    public class GuardSearch : GuardState
    {
        Vector3 point;
        float pauseUntil;
        public GuardSearch(GuardBrain b) : base(b) { }

        public override void Enter()
        {
            g.Mood = NpcMood.Curious;
            g.Awareness = 0.6f;
            point = g.Interest;
            g.Barks.Say("nerede", 0.4f, 2f);
        }

        public override void Tick()
        {
            if (g.Awareness >= 1f) { g.Machine.Change(new GuardChase(g)); return; }
            if (Elapsed > g.Config.searchSeconds) { g.Barks.Say("vazgec", 0.5f, 2f); g.Awareness = 0f; g.Machine.Change(new GuardPatrol(g)); return; }
            if (Time.time < pauseUntil) { g.Halt(); return; }
            g.Body.LookAt = null;
            if (g.GoTo(point, g.Config.investigateSpeed * 1.25f, 0.6f) && !g.Arrived) return;
            pauseUntil = Time.time + Random.Range(0.8f, 1.8f);
            point = g.RandomPoint(g.Interest, 8f);
        }
    }

    /// <summary>Suskundan ya da yükselen sudan kaçar.</summary>
    public class GuardFlee : GuardState
    {
        float nextPoint;
        public GuardFlee(GuardBrain b) : base(b) { }

        public override void Enter()
        {
            g.Mood = NpcMood.Afraid;
            g.Voice.Alert();
            g.Barks.Say(g.Evacuating ? "su" : "kac", 0.5f, 2f);
            g.Body.LookAt = null;
        }

        public override void Tick()
        {
            if (g.Evacuating)
            {
                g.GoTo(g.Evacuation.position, g.Config.chaseSpeed);
                if (g.Arrived && Elapsed > 2f) g.gameObject.SetActive(false);
                return;
            }
            if (!g.Threat && Elapsed > 3.5f) { g.Awareness = 0f; g.Machine.Change(new GuardPatrol(g)); return; }
            if (!g.Threat || Time.time < nextPoint) return;
            nextPoint = Time.time + 0.7f;
            Vector3 away = (g.transform.position - g.Threat.transform.position).normalized;
            g.GoTo(g.RandomPoint(g.transform.position + away * 9f, 4f), g.Config.chaseSpeed * 0.95f);
        }
    }

    /// <summary>Taş yiyince kısa süre sersemler, sonra taşın geldiği yöne bakar.</summary>
    public class GuardStagger : GuardState
    {
        public GuardStagger(GuardBrain b) : base(b) { }
        public override void Enter() { g.Mood = NpcMood.Curious; g.Body.ShieldFace = true; g.Voice.Mutter(); }
        public override void Tick()
        {
            g.Halt();
            if (Elapsed > 1.5f) g.Machine.Change(new GuardInvestigate(g));
        }
        public override void Exit() => g.Body.ShieldFace = false;
    }
}
