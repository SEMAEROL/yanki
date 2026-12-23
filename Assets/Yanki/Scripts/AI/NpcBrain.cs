using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Yanki
{
    public enum NpcMood { Calm, Curious, Hostile, Afraid, Peaceful }

    /// <summary>
    /// Bütün NPC'lerin ortak gövdesi: NavMeshAgent, duyular ve durum makinesi. Bekçi, Suskun ve Elif
    /// bundan türer; ne yapacaklarını kendi durum sınıfları söyler.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(StuckRecovery))]
    public abstract class NpcBrain : MonoBehaviour
    {
        public static readonly List<NpcBrain> All = new();

        [SerializeField] protected NpcConfig config;
        [SerializeField] protected NpcAnimator body;
        [SerializeField] protected NpcVoice voice;

        public NpcConfig Config => config;
        public NpcAnimator Body => body;
        public NpcVoice Voice => voice;
        public NavMeshAgent Agent { get; private set; }
        public VisionSensor Vision { get; private set; }
        public HearingSensor Hearing { get; private set; }
        public StateMachine Machine { get; } = new();
        public NpcMood Mood { get; set; }
        /// <summary>Fark etme göstergesi (0..1); kafasının üstündeki işaret bunu gösterir.</summary>
        public float Awareness { get; set; }
        /// <summary>Şüphe veya kovalama için hatırlanan son yer.</summary>
        public Vector3 Interest { get; set; }
        public Vector3 HomePosition { get; private set; }
        public Quaternion HomeRotation { get; private set; }
        protected static PlayerStealth Player => PlayerStealth.Instance;

        Renderer[] parts;
        ShadowCastingMode[] partShadows;
        /// <summary>Kamera ile Defne'nin arasındayken görünmez; gölgesi yerde kalır.</summary>
        public bool SeenThrough { get; private set; }

        public void SeeThrough(bool on)
        {
            if (on == SeenThrough) return;
            SeenThrough = on;
            if (parts == null)
            {
                parts = GetComponentsInChildren<Renderer>(true);
                partShadows = System.Array.ConvertAll(parts, p => p.shadowCastingMode);
            }
            for (int i = 0; i < parts.Length; i++) if (parts[i]) parts[i].shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : partShadows[i];
        }

        protected virtual void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();
            Hearing = GetComponent<HearingSensor>();
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
        }

        protected virtual void OnEnable()
        {
            All.Add(this);
            if (Hearing) Hearing.Heard += OnHeard;
        }

        protected virtual void OnDisable()
        {
            All.Remove(this);
            if (Hearing) Hearing.Heard -= OnHeard;
        }

        // Ajan sahnede kapalı kaydedilir: Windows sürümünde ajanlar NavMesh'ten önce uyanır ve açık olsalar yere bağlanamazdı.
        protected virtual void Start()
        {
            Agent.enabled = true;
            Machine.Change(InitialState());
        }

        protected virtual void Update()
        {
            if (!Agent.isOnNavMesh) return;
            Think();
            Machine.Tick();
        }

        protected abstract NpcState InitialState();
        /// <summary>Her durumda geçerli olan üst öncelikli geçişler (korku, huzur, sel...).</summary>
        protected virtual void Think() { }
        protected virtual void OnHeard(Noise noise, float strength) { }

        public virtual void ResetToStart()
        {
            if (!isActiveAndEnabled) return;
            Agent.Warp(HomePosition);
            transform.rotation = HomeRotation;
            Awareness = 0f;
            Machine.Change(InitialState());
        }

        // ---- Durumların kullandığı hareket yardımcıları ----

        Vector3 goal = Vector3.positiveInfinity;
        float nextRepath;

        public bool GoTo(Vector3 point, float speed, float stop = 0.3f)
        {
            Agent.speed = speed;
            Agent.stoppingDistance = stop;
            Agent.isStopped = false;
            if (!NavMesh.SamplePosition(point, out var hit, 4f, Agent.areaMask)) return false;
            // Aynı hedefe her kare yeniden yol istemez; yol yarım kaldıysa varabildiği yerde "ulaştı" sayılır.
            bool same = (goal - hit.position).sqrMagnitude < 0.04f;
            if (same && (Agent.hasPath || Agent.pathPending || Time.time < nextRepath)) return true;
            goal = hit.position;
            nextRepath = Time.time + 1.5f;
            return Agent.SetDestination(goal);
        }

        public void Halt()
        {
            Agent.isStopped = true;
            Agent.velocity = Vector3.MoveTowards(Agent.velocity, Vector3.zero, 12f * Time.deltaTime);
        }

        public bool Arrived => !Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= Agent.stoppingDistance + 0.25f);

        public void Face(Vector3 point, float degreesPerSecond = 260f)
        {
            Vector3 d = point - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
        }

        /// <summary>Merkezin çevresinde yürünebilir rastgele bir nokta.</summary>
        public Vector3 RandomPoint(Vector3 center, float radius)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                if (NavMesh.SamplePosition(center + new Vector3(r.x, 0f, r.y), out var hit, 2.5f, Agent.areaMask) &&
                    RisingWater.DepthAt(hit.position) < 0.5f) return hit.position;
            }
            return transform.position;
        }

        public float PlayerDistance => Vector3.Distance(transform.position, Player.transform.position);
    }
}
