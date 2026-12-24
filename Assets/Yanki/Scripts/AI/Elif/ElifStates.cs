using UnityEngine;

namespace Yanki
{
    public abstract class ElifState : NpcState
    {
        protected readonly ElifBrain e;
        protected ElifState(ElifBrain brain) => e = brain;
        protected float Elapsed => e.Machine.TimeInState;
        protected static PlayerStealth Player => PlayerStealth.Instance;
    }

    /// <summary>Okulda çömelmiş, ninni mırıldanarak bekler.</summary>
    public class ElifHidden : ElifState
    {
        public ElifHidden(ElifBrain b) : base(b) { }
        public override void Enter() { e.Mood = NpcMood.Peaceful; e.Halt(); e.Body.PlayAction("Crouch", 0.05f); }
        public override void Tick()
        {
            e.Halt();
            if (e.PlayerDistance < 7f) e.Body.LookAt = Player.HeadPosition;
        }
        public override void Exit() => e.Body.StopAction(0.8f);
    }

    /// <summary>Defne'nin yanında yürür; hızını ona göre ayarlar.</summary>
    public class ElifFollow : ElifState
    {
        float idleSince;
        public ElifFollow(ElifBrain b) : base(b) { }

        public override void Enter() { e.Mood = NpcMood.Peaceful; idleSince = Time.time; }

        public override void Tick()
        {
            if (e.Danger) { e.Machine.Change(new ElifHide(e)); return; }
            float d = e.PlayerDistance;
            e.CatchUp();
            e.Body.LookAt = d < 6f ? Player.HeadPosition : null;
            if (d > 2.4f)
            {
                Vector3 side = Player.transform.position - Player.transform.right * 0.9f - Player.transform.forward * 0.6f;
                float speed = d > 7f || Player.Motor.Running ? e.Config.chaseSpeed : Mathf.Lerp(1.2f, e.Config.investigateSpeed, d / 5f);
                e.GoTo(side, speed, 0.7f);
            }
            else e.Halt();
            if (Player.Motor.PlanarVelocity.magnitude > 0.3f) idleSince = Time.time;
            if (Time.time - idleSince > 6f) e.Machine.Change(new ElifLead(e));
        }
    }

    /// <summary>Oyuncu ne yapacağını bilemiyorsa hedefe doğru koşar, dönüp el sallar.</summary>
    public class ElifLead : ElifState
    {
        bool waved;
        public ElifLead(ElifBrain b) : base(b) { }

        public override void Enter()
        {
            Vector3 to = e.Objectives.CurrentTarget() - Player.transform.position;
            e.Interest = Player.transform.position + Vector3.ClampMagnitude(to, 7.5f);
        }

        public override void Tick()
        {
            if (e.Danger) { e.Machine.Change(new ElifHide(e)); return; }
            if (!waved)
            {
                e.Body.LookAt = null;
                if (e.GoTo(e.Interest, e.Config.investigateSpeed) && !e.Arrived && Elapsed < 7f) return;
                waved = true;
                if (!e.Barks.Say("gel", 0f, 1f)) e.Voice.Mutter();
                e.Body.PlayAction("Wave");
            }
            e.Halt();
            e.Face(Player.transform.position);
            e.Body.LookAt = Player.HeadPosition;
            if (Player.Motor.PlanarVelocity.magnitude > 0.5f || Elapsed > 14f) e.Machine.Change(new ElifFollow(e));
        }

        public override void Exit() => e.Body.StopAction();
    }

    /// <summary>Elli yıl sonra ablasına koşar, elini tutar.</summary>
    public class ElifReunion : ElifState
    {
        readonly Transform sister;
        public ElifReunion(ElifBrain b, Transform who) : base(b) => sister = who;
        public override void Tick()
        {
            e.Body.LookAt = sister.position + Vector3.up * 1.45f;
            if (Vector3.Distance(e.transform.position, sister.position) > 1.15f) { e.GoTo(sister.position, e.Config.investigateSpeed, 0.9f); return; }
            e.Halt();
            e.Face(sister.position);
            e.Body.ReachFor = sister.position + Vector3.up * 1.0f;
        }
        public override void Exit() { e.Body.ReachFor = null; e.Body.LookAt = null; }
    }

    /// <summary>Tehlikeyi ondan önce sezer: irkilir, Defne'nin arkasına geçip çömelir.</summary>
    public class ElifHide : ElifState
    {
        bool down;
        public ElifHide(ElifBrain b) : base(b) { }

        public override void Enter()
        {
            e.Mood = NpcMood.Afraid;
            e.Voice.Alert();
            e.Barks.Say("dikkat", 0.6f, 1f);
        }

        public override void Tick()
        {
            if (!e.Danger) { e.Machine.Change(new ElifFollow(e)); return; }
            e.CatchUp();
            Vector3 threat = e.Danger.transform.position;
            Vector3 behind = Player.transform.position + (Player.transform.position - threat).normalized * 1.1f;
            e.Body.LookAt = threat + Vector3.up;
            if (Vector3.Distance(e.transform.position, behind) > 1.5f)
            {
                down = false;
                e.GoTo(behind, e.Config.chaseSpeed, 0.4f);
                return;
            }
            e.Halt();
            e.Face(threat);
            if (down) return;
            down = true;
            e.Body.PlayAction("Crouch");
        }

        public override void Exit() { e.Mood = NpcMood.Peaceful; e.Body.StopAction(); e.Body.LookAt = null; }
    }

    /// <summary>Su yükselince kulenin merdivenine koşar, Defne geride kalırsa bekleyip çağırır.</summary>
    public class ElifPanic : ElifState
    {
        public ElifPanic(ElifBrain b) : base(b) { }

        public override void Enter() { e.Mood = NpcMood.Afraid; e.Voice.Alert(); e.Barks.Say("su", 0.5f, 20f); }

        public override void Tick()
        {
            if (e.PlayerDistance > 9f && RisingWater.DepthAt(e.transform.position) < 0.6f)
            {
                e.Halt();
                e.Face(Player.transform.position);
                e.CatchUp();
            }
            else e.GoTo(e.TowerTop.position, e.Config.chaseSpeed);
            if (RisingWater.DepthAt(e.transform.position) < 0.05f && Elapsed > 4f) e.Machine.Change(new ElifFollow(e));
        }
    }

    /// <summary>Son sahne: işaret ateşinin yanında durup köye bakar.</summary>
    public class ElifFarewell : ElifState
    {
        bool waved;
        public ElifFarewell(ElifBrain b) : base(b) { }
        public override void Enter() { e.Mood = NpcMood.Peaceful; e.Agent.Warp(e.TowerTop.position); }
        public override void Tick()
        {
            e.Halt();
            e.Body.LookAt = Player.HeadPosition;
            e.Face(Player.transform.position);
            if (waved || Elapsed < 7f) return;
            waved = true;
            e.Body.PlayAction("Wave");
        }
    }
}
