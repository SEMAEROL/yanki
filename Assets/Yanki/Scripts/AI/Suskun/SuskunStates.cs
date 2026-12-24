using UnityEngine;

namespace Yanki
{
    public abstract class SuskunState : NpcState
    {
        protected readonly SuskunBrain s;
        protected SuskunState(SuskunBrain brain) => s = brain;
        protected float Elapsed => s.Machine.TimeInState;
        protected static PlayerStealth Player => PlayerStealth.Instance;
    }

    /// <summary>Çamurda diz çökmüş bekler. Yeterince yakın bir ses onu uyandırır.</summary>
    public class SuskunDormant : SuskunState
    {
        public SuskunDormant(SuskunBrain b) : base(b) { }
        public override void Enter()
        {
            s.Mood = NpcMood.Calm;
            s.Awareness = 0f;
            s.Halt();
            s.Body.PlayAction("Crouch", 0.05f);
        }
        public override void Tick() => s.Halt();
        public override void Exit() => s.Body.StopAction(0.9f);
    }

    /// <summary>Evinin çevresinde amaçsızca dolanır, arada durup dinler.</summary>
    public class SuskunWander : SuskunState
    {
        float listenUntil;
        Vector3 point;
        public SuskunWander(SuskunBrain b) : base(b) { }

        public override void Enter()
        {
            s.Mood = NpcMood.Calm;
            s.Body.LookAt = null;
            point = s.RandomPoint(s.HomePosition, s.Config.wanderRadius);
        }

        public override void Tick()
        {
            s.Awareness = Mathf.MoveTowards(s.Awareness, 0f, Time.deltaTime * 0.25f);
            if (Time.time < listenUntil) { s.Halt(); return; }
            if (s.GoTo(point, s.Config.walkSpeed) && !s.Arrived) return;
            listenUntil = Time.time + Random.Range(2f, 6f);
            point = s.RandomPoint(s.HomePosition, s.Config.wanderRadius);
        }
    }

    /// <summary>Sesin geldiği yere yürür, orada başını çevirip dinler.</summary>
    public class SuskunInvestigate : SuskunState
    {
        float arrivedAt = -1f;
        Vector3 target;
        public SuskunInvestigate(SuskunBrain b) : base(b) { }

        public override void Enter()
        {
            s.Mood = NpcMood.Curious;
            target = s.Interest;
            s.Voice.Mutter();
        }

        public override void Tick()
        {
            if ((s.Interest - target).sqrMagnitude > 1f) { target = s.Interest; arrivedAt = -1f; }
            s.Body.LookAt = target + Vector3.up * 1.2f;
            if (arrivedAt < 0f)
            {
                if (Elapsed < 0.7f) { s.Halt(); s.Face(target); return; }          // önce kulak kesilir
                if (s.GoTo(target, s.Config.investigateSpeed, 0.8f) && !s.Arrived && Elapsed < 30f) return;
                arrivedAt = Time.time;
            }
            s.Halt();
            if (Time.time - arrivedAt > s.Config.investigateSeconds) s.Machine.Change(new SuskunWander(s));
        }

        public override void Exit() => s.Body.LookAt = null;
    }

    /// <summary>Oyuncunun son sesine koşar. Oyuncu susarsa izi kaybeder.</summary>
    public class SuskunChase : SuskunState
    {
        public SuskunChase(SuskunBrain b) : base(b) { }

        public override void Enter()
        {
            bool fresh = s.Mood != NpcMood.Hostile;
            s.Mood = NpcMood.Hostile;
            s.Awareness = 1f;
            if (fresh) s.Scream();
        }

        public override void Tick()
        {
            if (!Player.Targetable) { s.Machine.Change(new SuskunWander(s)); return; }
            s.Body.LookAt = s.Interest + Vector3.up * 1.3f;
            s.GoTo(s.Interest, s.Brave ? s.Config.chaseSpeed * 1.1f : s.Config.chaseSpeed, 0.4f);
            if (s.PlayerDistance < s.Config.attackRange) { s.Machine.Change(new SuskunAttack(s)); return; }
            float silence = Time.time - s.LastHeardPlayer;
            if (silence > s.Config.loseSightSeconds && s.Arrived) s.Machine.Change(new SuskunInvestigate(s));
            else if (silence > s.Config.loseSightSeconds * 3f) s.Machine.Change(new SuskunInvestigate(s));
        }

        public override void Exit() => s.Body.LookAt = null;
    }

    /// <summary>İki eliyle uzanıp aşağı çekmeye çalışır.</summary>
    public class SuskunAttack : SuskunState
    {
        bool struck;
        public SuskunAttack(SuskunBrain b) : base(b) { }

        public override void Tick()
        {
            s.Halt();
            s.Face(Player.transform.position, struck ? 40f : 360f);
            float t = Elapsed;
            s.Body.ReachFor = t < s.Config.attackWindup + 0.5f ? Player.HeadPosition : null;
            if (!struck && t >= s.Config.attackWindup)
            {
                struck = true;
                if (s.PlayerDistance < s.Config.attackRange + 0.3f && Player.Health.TakeHit(s.Config.damage, s.transform.position)) s.Voice.Mutter();
            }
            if (t > s.Config.attackWindup + s.Config.attackRecover) s.Machine.Change(new SuskunChase(s));
        }

        public override void Exit() => s.Body.ReachFor = null;
    }

    /// <summary>Fenerden kollarıyla yüzünü kapatarak geri çekilir. Cesareti dolunca ışığa rağmen saldırır.</summary>
    public class SuskunRecoil : SuskunState
    {
        float nextStep;
        public SuskunRecoil(SuskunBrain b) : base(b) { }

        public override void Enter()
        {
            s.Mood = NpcMood.Curious;
            s.Body.ShieldFace = true;
            s.Voice.Mutter();
        }

        public override void Tick()
        {
            Vector3 light = Player.Lantern.FlamePosition;
            if (s.Brave) { s.Interest = Player.transform.position; s.Machine.Change(new SuskunChase(s)); return; }
            if (!s.FeelsLantern(s.Config.lightFearRadius + 1.5f))
            {
                if (Elapsed > 1f) s.Machine.Change(new SuskunInvestigate(s));
                return;
            }
            s.Agent.updateRotation = false;                                        // yüzü ışığa dönük, geri geri gider
            s.Face(light, 200f);
            if (Time.time < nextStep) return;
            nextStep = Time.time + 0.5f;
            Vector3 away = s.transform.position - light; away.y = 0f;
            s.GoTo(s.transform.position + away.normalized * 4f, s.Config.walkSpeed * 1.2f);
        }

        public override void Exit()
        {
            s.Agent.updateRotation = true;
            s.Body.ShieldFace = false;
        }
    }

    /// <summary>Yanan lambaya doğru yürür; hatıra sınırını geçince eski haline döner.</summary>
    public class SuskunHomecoming : SuskunState
    {
        Vector3 spot;
        bool crossed;
        public SuskunHomecoming(SuskunBrain b) : base(b) { }

        public override void Enter()
        {
            s.Mood = NpcMood.Peaceful;
            s.Awareness = 0f;
            s.Body.LookAt = s.HomeLamp + Vector3.up * 2f;
            s.Voice.IdleEnabled = false;
            s.Voice.Calm();
            s.Barks.Say("kurtar", Random.Range(0.3f, 1.2f), 14f);          // karanlıktan ışığa ilk söz
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(4.5f, Mathf.Max(6f, s.HomeRadius * 0.6f));
            spot = s.RandomPoint(s.HomeLamp + new Vector3(r.x, 0f, r.y), 2.5f);
        }

        public override void Tick()
        {
            if (!crossed && Elapsed > 4f && MemoryField.Instance.IsInMemory(s.transform.position, 0.6f))
            {
                crossed = true;
                s.Barks.Named = s.PersonName;                                         // adını hatırladı
                s.Barks.Say("huzur", 0.4f, 40f);
            }
            if (Elapsed < 1.6f) { s.Halt(); s.Face(s.HomeLamp, 120f); return; }
            if (s.GoTo(spot, s.Config.walkSpeed) && !s.Arrived && Elapsed < 40f) return;
            s.Machine.Change(new SuskunPeace(s));
        }
    }

    /// <summary>1971'deki gündelik hayatına döner; Defne geçerken ona bakar.</summary>
    public class SuskunPeace : SuskunState
    {
        float nextAction, nextGreeting = 0f;
        public SuskunPeace(SuskunBrain b) : base(b) { }
        public override void Enter() { s.Barks.Named = s.PersonName; nextGreeting = Time.time + 12f; }

        public override void Tick()
        {
            s.Halt();
            bool near = s.PlayerDistance < 5f;
            s.Body.LookAt = near ? Player.HeadPosition : s.HomeLamp + Vector3.up * 1.6f;
            if (near) s.Face(Player.transform.position, 70f);
            if (near && Time.time > nextGreeting && !DialogueDirector.Instance.Busy)
            {
                nextGreeting = Time.time + Random.Range(35f, 60f);
                s.Barks.Say("selam", 0f, 3f);
            }
            if (Time.time < nextAction) return;
            nextAction = Time.time + Random.Range(6f, 11f);
            s.Body.PlayAction(near && Random.value < 0.5f ? "Wave" : s.PastAction);
        }
    }

    public class SuskunStagger : SuskunState
    {
        public SuskunStagger(SuskunBrain b) : base(b) { }
        public override void Enter() { s.Mood = NpcMood.Curious; s.Body.ShieldFace = true; s.Voice.Mutter(); }
        public override void Tick()
        {
            s.Halt();
            if (Elapsed > 2.2f) s.Machine.Change(new SuskunInvestigate(s));
        }
        public override void Exit() => s.Body.ShieldFace = false;
    }
}
