using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Elif: müttefik NPC. Okulda bulunur, sonra Defne'yi izler, tehlikeyi önceden haber verir ve
    /// boş kalınca sıradaki hedefe doğru yol gösterir.
    /// Durumlar: Hidden, Follow, Hide, Lead, Panic, Farewell.
    /// </summary>
    public class ElifBrain : NpcBrain, IInteractable
    {
        [SerializeField] ObjectiveDirector objectives;
        [SerializeField] Transform towerTop;
        [SerializeField] AudioSource hum;
        [SerializeField] Collider touch;
        [SerializeField] Barks barks;
        [SerializeField] float dangerRadius = 10f;
        [SerializeField] float auraRadius = 2.3f;
        [SerializeField] float humVolume = 0.75f;

        public ObjectiveDirector Objectives => objectives;
        public Barks Barks => barks;
        public Transform TowerTop => towerTop;
        public bool Found { get; private set; }
        public NpcBrain Danger { get; private set; }
        float nextLook;

        public string Prompt => "Elif'in elini tut";
        public float HoldSeconds => 0.8f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.1f;
        public bool CanInteract(PlayerInteractor player) => !Found;

        protected override NpcState InitialState() => Found ? new ElifFollow(this) : new ElifHidden(this);

        public void Interact(PlayerInteractor player)
        {
            Found = true;
            touch.enabled = false;
            hum.Stop();
            MemoryField.Instance.AddSphere(transform, auraRadius, 2f, false);   // 1971'i yanında taşır
            Machine.Change(new ElifFollow(this));
            GameEvents.RaiseElifFound();
        }

        protected override void OnEnable() { base.OnEnable(); GameEvents.BeaconLit += OnBeacon; }
        protected override void OnDisable() { base.OnDisable(); GameEvents.BeaconLit -= OnBeacon; }
        /// <summary>Okulun lambasında ablasına koşar ve sözleri bitene dek yanında kalır.</summary>
        public void Meet(Transform sister) { if (!Machine.Is<ElifReunion>()) Machine.Change(new ElifReunion(this, sister)); }
        public void LetGo() { if (Machine.Is<ElifReunion>()) Machine.Change(new ElifFollow(this)); }

        void OnBeacon() => Machine.Change(new ElifFarewell(this));

        // Biri konuşurken ninnisini alçaltır; sesleri birbirine karışmasın.
        void LateUpdate()
        {
            if (!Found) hum.volume = Mathf.MoveTowards(hum.volume, VoiceFloor.Free ? humVolume : humVolume * 0.12f, Time.deltaTime * 1.5f);
        }

        protected override void Think()
        {
            if (!Found || Machine.Is<ElifFarewell>()) return;
            if (RisingWater.DepthAt(transform.position) > 0.35f && !Machine.Is<ElifPanic>()) { Machine.Change(new ElifPanic(this)); return; }
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.3f;
            Danger = FindDanger();
        }

        NpcBrain FindDanger()
        {
            NpcBrain nearest = null;
            float best = dangerRadius;
            foreach (var npc in All)
            {
                if (npc == this || npc.Mood is NpcMood.Peaceful or NpcMood.Afraid) continue;
                float d = Vector3.Distance(npc.transform.position, transform.position);
                if (d < best) { best = d; nearest = npc; }
            }
            return nearest;
        }

        public override void ResetToStart()
        {
            if (!Found) { base.ResetToStart(); return; }
            Agent.Warp(Player.transform.position - Player.transform.forward);
            Machine.Change(new ElifFollow(this));
        }

        /// <summary>Çok geride kalırsa kamera görmeden yanına gelir; oyuncu Elif'i asla kaybetmez.</summary>
        public void CatchUp()
        {
            if (PlayerDistance < 20f) return;
            Vector3 behind = Player.transform.position - Camera.main.transform.forward * 3f;
            Agent.Warp(RandomPoint(behind, 2f));
        }
    }
}
