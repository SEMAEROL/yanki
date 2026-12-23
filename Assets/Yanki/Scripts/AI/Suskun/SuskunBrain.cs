using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Suskun: gölde kalmış köylü. Kördür, DUYARAK avlanır, ışıktan çekinir. Lambanın hatırasına girince
    /// 1971'deki kendisi olur ve artık kimseye zarar vermez.
    /// Durumlar: Dormant, Wander, Investigate, Chase, Attack, Recoil, Homecoming, Peace, Stagger.
    /// </summary>
    public class SuskunBrain : NpcBrain, IAlertable, IDamageable, IInteractable
    {
        [SerializeField] bool startDormant;
        [SerializeField] Footsteps steps;
        [Tooltip("Hatırada yapacağı hareket: Wave, Talk, Work, Sit")] [SerializeField] string pastAction = "Talk";

        [SerializeField] Barks barks;
        [Tooltip("Unutulmuş adı; ışığa kavuşunca konuşma balonunda görünür")] [SerializeField] string personName;

        public string PastAction => pastAction;
        public Barks Barks => barks;
        public string PersonName => personName;
        public float LastHeardPlayer { get; private set; } = -99f;
        public float Courage { get; private set; }
        public Vector3 HomeLamp { get; private set; }
        public float HomeRadius { get; private set; }
        bool flood;

        // Işığa kavuşan köylüyle konuşulabilir.
        public string Prompt => personName + " ile konuş";
        public float HoldSeconds => 0.2f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.3f;
        public bool CanInteract(PlayerInteractor player) => Machine.Is<SuskunPeace>() && !DialogueDirector.Instance.Busy && !barks.Talking;
        public void Interact(PlayerInteractor player)
        {
            barks.Say("sohbet", 0f, 6f);
            body.PlayAction("Talk");
        }

        protected override NpcState InitialState() => startDormant && !flood ? new SuskunDormant(this) : new SuskunWander(this);

        protected override void OnEnable()
        {
            base.OnEnable();
            GameEvents.LampLit += OnLampLit;
            GameEvents.FloodStarted += OnFlood;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            GameEvents.LampLit -= OnLampLit;
            GameEvents.FloodStarted -= OnFlood;
        }

        // Yeni lambanın yakınındaki Suskunlar eve çağrılır.
        void OnLampLit(LampPost lamp)
        {
            if (Mood == NpcMood.Peaceful) return;
            if (Vector3.Distance(lamp.transform.position, transform.position) < lamp.MemoryRadius + 9f)
                ComeHome(lamp.transform.position, lamp.MemoryRadius);
        }

        public void ComeHome(Vector3 lamp, float radius)
        {
            HomeLamp = lamp;
            HomeRadius = radius;
            Mood = NpcMood.Peaceful;
            Machine.Change(new SuskunHomecoming(this));
        }

        void OnFlood()
        {
            flood = true;
            Hearing.Boost = 1.5f;
            if (Machine.Is<SuskunDormant>()) Machine.Change(new SuskunWander(this));
        }

        protected override void Think()
        {
            if (Mood == NpcMood.Peaceful) return;
            if (MemoryField.Instance.IsInMemory(transform.position, 1f) &&
                MemoryField.Instance.TryGetNearestLamp(transform.position, out var c, out float r)) { ComeHome(c, r); return; }

            if (Player.Targetable && PlayerDistance < config.touchRadius) SensePlayer();
            bool lit = FeelsLantern(config.lightFearRadius);
            Courage = Mathf.Clamp(Courage + (lit ? Time.deltaTime : -Time.deltaTime * 0.5f), 0f, config.courageSeconds + 4f);
            bool brave = Courage > config.courageSeconds;
            if (lit && !brave && !Machine.Is<SuskunRecoil>() && !Machine.Is<SuskunDormant>() && !Machine.Is<SuskunStagger>())
                Machine.Change(new SuskunRecoil(this));
        }

        public bool Brave => Courage > config.courageSeconds;

        public bool FeelsLantern(float radius)
        {
            var lantern = Player.Lantern;
            return lantern.IsLit && Vector3.Distance(lantern.FlamePosition, transform.position + Vector3.up) < radius &&
                   !Physics.Linecast(transform.position + Vector3.up * 1.4f, lantern.FlamePosition, GameLayers.Occluders, QueryTriggerInteraction.Ignore);
        }

        void SensePlayer()
        {
            LastHeardPlayer = Time.time;
            Interest = Player.transform.position;
            Awareness = 1f;
            if (Machine.Is<SuskunWander>() || Machine.Is<SuskunDormant>() || Machine.Is<SuskunInvestigate>()) Machine.Change(new SuskunChase(this));
        }

        protected override void OnHeard(Noise noise, float strength)
        {
            if (Mood == NpcMood.Peaceful || noise.kind == NoiseKind.Scream) return;
            bool dormant = Machine.Is<SuskunDormant>();
            if (dormant && strength < 0.35f) return;                               // uykusu ağırdır
            Interest = noise.position;
            Awareness = Mathf.Max(Awareness, 0.3f + strength * 0.7f);
            bool fromPlayer = noise.source is PlayerStealth or EchoCaller;
            if (fromPlayer) LastHeardPlayer = Time.time;
            if (Machine.Is<SuskunChase>() || Machine.Is<SuskunAttack>() || Machine.Is<SuskunRecoil>()) return;
            // Yakın ve net bir adım sesi doğrudan kovalamaya, belirsiz ses araştırmaya götürür.
            if (fromPlayer && noise.kind == NoiseKind.Footstep && strength > 0.45f) Machine.Change(new SuskunChase(this));
            else Machine.Change(new SuskunInvestigate(this));
        }

        public void OnAllyAlert(Vector3 position, NpcBrain sender)
        {
            if (Mood == NpcMood.Peaceful || Machine.Is<SuskunChase>() || Machine.Is<SuskunAttack>()) return;
            Interest = position;
            Awareness = Mathf.Max(Awareness, 0.6f);
            Machine.Change(new SuskunInvestigate(this));
        }

        public void Scream()
        {
            voice.Alert();
            NoiseSystem.Emit(transform.position, 14f, NoiseKind.Scream, this);
            AlertNetwork.Raise(this, Interest, config.alertRadius);
        }

        public bool TakeHit(int damage, Vector3 from)
        {
            if (Mood == NpcMood.Peaceful) return false;
            Interest = from;
            Machine.Change(new SuskunStagger(this));
            return true;
        }

        public override void ResetToStart()
        {
            if (Mood == NpcMood.Peaceful) return;
            Courage = 0f;
            LastHeardPlayer = -99f;
            base.ResetToStart();
        }
    }
}
