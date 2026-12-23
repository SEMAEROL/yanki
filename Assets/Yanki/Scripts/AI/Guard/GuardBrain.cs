using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Baraj bekçisi: el feneriyle devriye gezer, GÖREREK avlanır, düdükle arkadaşlarını çağırır.
    /// Durumlar: Patrol, Suspicious, Investigate, Chase, Attack, Search, Flee, Stagger.
    /// </summary>
    public class GuardBrain : NpcBrain, IAlertable, IDamageable
    {
        [SerializeField] Transform[] route;
        [SerializeField] Transform evacuation;
        [SerializeField] Light torch;
        [SerializeField] Barks barks;

        public Transform[] Route => route;
        public Barks Barks => barks;
        public Transform Evacuation => evacuation;
        public int RouteIndex { get; set; }
        public NpcBrain Threat { get; private set; }
        public bool Evacuating { get; private set; }
        float nextThreatCheck;

        protected override NpcState InitialState() => new GuardPatrol(this);

        protected override void OnEnable() { base.OnEnable(); GameEvents.FloodStarted += Evacuate; }
        protected override void OnDisable() { base.OnDisable(); GameEvents.FloodStarted -= Evacuate; }

        void Evacuate()
        {
            Evacuating = true;
            Machine.Change(new GuardFlee(this));
        }

        protected override void Think()
        {
            UpdateAwareness();
            if (Time.time < nextThreatCheck || Evacuating) return;
            nextThreatCheck = Time.time + 0.4f;
            Threat = FindSuskun(7f);
            if (Threat && !Machine.Is<GuardFlee>()) Machine.Change(new GuardFlee(this));
        }

        // Görüş gücü biriktikçe fark etme göstergesi dolar; görmeyince yavaşça boşalır.
        void UpdateAwareness()
        {
            float gain = Vision.Sees ? Mathf.Lerp(0.35f, 2.2f, Vision.Strength) / config.detectSeconds : -0.28f;
            Awareness = Mathf.Clamp01(Awareness + gain * Time.deltaTime);
            if (Vision.Sees) Interest = Vision.LastSeen;
        }

        /// <summary>Bekçiler Suskunlardan korkar: gördükleri düşman bir Suskun yakındaysa kaçarlar.</summary>
        NpcBrain FindSuskun(float range)
        {
            foreach (var npc in All)
                if (npc is SuskunBrain && npc.Mood != NpcMood.Peaceful &&
                    Vector3.Distance(npc.transform.position, transform.position) < range &&
                    Vision.HasLine(npc.transform.position + Vector3.up * 1.3f)) return npc;
            return null;
        }

        protected override void OnHeard(Noise noise, float strength)
        {
            if (Evacuating || noise.kind is NoiseKind.Whistle or NoiseKind.Scream) return;
            if (noise.kind == NoiseKind.Footstep && strength < 0.3f) return;       // uzak adımı önemsemez
            if (Machine.Is<GuardChase>() || Machine.Is<GuardAttack>() || Machine.Is<GuardFlee>()) return;
            Interest = noise.position;
            Awareness = Mathf.Max(Awareness, 0.35f);
            if (Machine.Is<GuardPatrol>()) Machine.Change(new GuardSuspicious(this));
            else if (Machine.Is<GuardSearch>() || Machine.Is<GuardInvestigate>()) Machine.Change(new GuardInvestigate(this));
        }

        public void OnAllyAlert(Vector3 position, NpcBrain sender)
        {
            if (Evacuating || Machine.Is<GuardChase>() || Machine.Is<GuardAttack>() || Machine.Is<GuardFlee>()) return;
            Interest = position;
            Awareness = Mathf.Max(Awareness, 0.6f);
            Machine.Change(new GuardInvestigate(this));
        }

        public void RaiseAlarm()
        {
            voice.Alert();
            barks.Say("yakala", 0.7f, 1.5f);
            NoiseSystem.Emit(transform.position, 20f, NoiseKind.Whistle, this);    // düdüğü Suskunlar da duyar!
            AlertNetwork.Raise(this, Interest, config.alertRadius);
        }

        public bool TakeHit(int damage, Vector3 from)
        {
            Interest = from;
            Machine.Change(new GuardStagger(this));
            return true;
        }

        public override void ResetToStart()
        {
            if (Evacuating) return;
            RouteIndex = 0;
            base.ResetToStart();
        }

        public void TorchColor(Color c) => torch.color = c;
    }
}
