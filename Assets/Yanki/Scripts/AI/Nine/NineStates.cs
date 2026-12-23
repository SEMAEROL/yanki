using UnityEngine;

namespace Yanki
{
    public abstract class NineState : NpcState
    {
        protected readonly NineBrain n;
        protected NineState(NineBrain brain) => n = brain;
        protected float Elapsed => n.Machine.TimeInState;
        protected static PlayerStealth Player => PlayerStealth.Instance;

        /// <summary>Defne'ye döner; o uzaklaşırsa ışığın sınırına kadar peşinden gelir.</summary>
        protected bool StayWithPlayer(float distance)
        {
            n.Body.LookAt = Player.HeadPosition;
            Vector3 toPlayer = Player.transform.position - n.transform.position; toPlayer.y = 0f;
            Vector3 want = n.InsideLight(Player.transform.position - toPlayer.normalized * distance);
            if (toPlayer.magnitude > distance + 1.4f && Vector3.Distance(want, n.transform.position) > 0.8f)
            {
                n.GoTo(want, toPlayer.magnitude > 6f ? n.Config.investigateSpeed : n.Config.walkSpeed);
                return false;
            }
            n.Halt();
            n.Face(Player.transform.position, 140f);
            return true;
        }
    }

    /// <summary>Lamba yanana kadar yalnız bir anıdır: görünmez, ama Seslenme halkası geçerken bir an belirir.</summary>
    public class NineMemory : NineState
    {
        public NineMemory(NineBrain b) : base(b) { }
        public override void Enter() { n.Mood = NpcMood.Peaceful; n.Halt(); }
        public override void Tick() => n.Halt();
    }

    /// <summary>Işık açılınca Defne'nin yanına yürür.</summary>
    public class NineArrive : NineState
    {
        public NineArrive(NineBrain b) : base(b) { }
        public override void Tick()
        {
            if (Elapsed < 1.2f) { n.Halt(); n.Face(Player.transform.position, 90f); return; }
            bool there = StayWithPlayer(2.1f);
            if ((there && Elapsed > 5f) || Elapsed > 9f) n.Machine.Change(new NineTell(n, n.Tale));
        }
    }

    /// <summary>Anlatır: konuşurken el kol hareketi yapar, susunca dinler. Bitince yolu gösterir.</summary>
    public class NineTell : NineState
    {
        readonly SubtitleSequence lines;
        bool gesturing;
        public NineTell(NineBrain b, SubtitleSequence what) : base(b) => lines = what;

        public override void Enter()
        {
            GameEvents.RaiseSubtitle(lines);
            n.Told = true;
        }

        public override void Tick()
        {
            bool still = StayWithPlayer(2.1f);
            bool talk = still && n.Mouth.Talking;
            if (talk != gesturing)
            {
                gesturing = talk;
                if (talk) n.Body.PlayAction("Talk", 0.5f); else n.Body.StopAction(0.5f);
            }
            if (Elapsed > 1f && !DialogueDirector.Instance.Busy) n.Machine.Change(new NineGuide(n));
        }

        public override void Exit() => n.Body.StopAction();
    }

    /// <summary>Işığın kenarına yürür ve gidilecek yönü eliyle gösterir.</summary>
    public class NineGuide : NineState
    {
        float pointingSince = -1f;
        Vector3 target, edge;
        public NineGuide(NineBrain b) : base(b) { }

        public override void Enter()
        {
            target = n.Objectives.CurrentTarget();
            edge = n.InsideLight(n.Objectives.PathPoint(n.transform.position, n.Lamp.MemoryRadius));
        }

        public override void Tick()
        {
            if (pointingSince < 0f)
            {
                n.Body.LookAt = null;
                if (n.GoTo(edge, n.Config.walkSpeed) && !n.Arrived && Elapsed < 16f) return;
                pointingSince = Time.time;
            }
            n.Halt();
            float t = Time.time - pointingSince;
            n.Face(target, 120f);
            n.Body.PointAt = t is > 0.6f and < 6f ? target + Vector3.up * 1.2f : null;
            n.Body.LookAt = t is > 2.6f and < 4.4f ? Player.HeadPosition : target + Vector3.up * 1.4f;   // "anladın mı?" der gibi döner
            if (t > 6.8f) n.Machine.Change(new NineWait(n));
        }

        public override void Exit() => n.Body.PointAt = null;
    }

    /// <summary>Bekler. Yanına gelinirse konuşulabilir; Defne oyalanırsa kendi hatırlatır.</summary>
    public class NineWait : NineState
    {
        float idleSince, nextWork;
        public NineWait(NineBrain b) : base(b) { }
        public override void Enter() { n.Mood = NpcMood.Peaceful; idleSince = Time.time; nextWork = Time.time + 6f; }

        public override void Tick()
        {
            n.Halt();
            float d = n.PlayerDistance;
            if (d < 7f)
            {
                n.Body.LookAt = Player.HeadPosition;
                n.Face(Player.transform.position, 90f);
                n.Body.StopAction();
                if (Time.time - idleSince > 45f && !DialogueDirector.Instance.Busy) n.Machine.Change(new NineTell(n, n.Hint));
                return;
            }
            idleSince = Time.time;
            n.Body.LookAt = null;
            if (Time.time < nextWork) return;
            nextWork = Time.time + Random.Range(9f, 16f);
            n.Body.PlayAction("Work");
        }

        public override void Exit() => n.Body.StopAction();
    }

    /// <summary>Okulun lambası: elli yıl sonra kardeşine kavuşur.</summary>
    public class NineReunion : NineState
    {
        bool speaking;
        public NineReunion(NineBrain b) : base(b) { }

        public override void Tick()
        {
            var elif = n.Sister;
            if (!elif.Found) { n.Halt(); n.Face(elif.transform.position, 90f); return; }     // Elif bulunana dek okula bakar
            if (!speaking)
            {
                elif.Meet(n.transform);
                n.Body.LookAt = elif.transform.position + Vector3.up * 1.1f;
                bool close = Vector3.Distance(n.transform.position, elif.transform.position) < 1.35f;
                if (!close && Elapsed < 14f)
                {
                    n.GoTo(n.InsideLight(elif.transform.position), n.Config.investigateSpeed, 0.95f);
                    return;
                }
                speaking = true;
                n.Told = true;
                GameEvents.RaiseSubtitle(n.Tale);
            }
            n.Halt();
            n.Face(elif.transform.position, 200f);
            n.Body.LookAt = elif.transform.position + Vector3.up * 1.15f;
            n.Body.ReachFor = Vector3.Distance(n.transform.position, elif.transform.position) < 1.7f ? elif.transform.position + Vector3.up * 0.95f : null;
            if (DialogueDirector.Instance.Busy) return;
            elif.LetGo();
            n.Machine.Change(new NineGuide(n));
        }

        public override void Exit() => n.Body.ReachFor = null;
    }

    /// <summary>Son sahne: bütün köy ışıktayken meydanda durup el sallar.</summary>
    public class NineFarewell : NineState
    {
        float next;
        public NineFarewell(NineBrain b) : base(b) { }

        public override void Enter()
        {
            n.Agent.Warp(n.FarewellSpot.position);
            n.transform.rotation = n.FarewellSpot.rotation;
            n.Body.LookAt = null;
        }

        public override void Tick()
        {
            n.Halt();
            if (Time.time < next) return;
            next = Time.time + 4.5f;
            n.Body.PlayAction("Wave");
        }
    }
}
