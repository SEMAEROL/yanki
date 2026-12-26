using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Nine (Zehra): Defne'nin büyükannesi, Elif'in ablası. Öleli bir ay oldu; yalnız yanan lambaların 1971'inde vardır.
    /// Her lambada bir tane bekler ama hepsi aynı kişidir. Hikâyeyi anlatır, yol gösterir, sorulunca ipucu verir; ışığın dışına çıkamaz.
    /// Durumlar: Memory, Arrive, Tell, Guide, Wait, Reunion, Farewell.
    /// </summary>
    public class NineBrain : NpcBrain, IInteractable
    {
        [SerializeField] LampPost lamp;
        [SerializeField] ObjectiveDirector objectives;
        [SerializeField] Speaker mouth;
        [Header("Sözleri")]
        [SerializeField] SubtitleSequence tale;
        [Tooltip("Yol kapalıyken (jeneratör açık, anahtar alınmamış) verilen ipucu")] [SerializeField] SubtitleSequence hintBlocked;
        [SerializeField] SubtitleSequence hintOpen;
        [Header("Sahneleme")]
        [Tooltip("Boş değilse hikâyeyi Elif'e sarılarak anlatır (okul lambası)")] [SerializeField] ElifBrain sister;
        [Tooltip("Boş değilse final sahnesinde burada durup el sallar")] [SerializeField] Transform farewellSpot;
        [SerializeField, Range(0.4f, 0.95f)] float lightEdge = 0.8f;

        public LampPost Lamp => lamp;
        public ObjectiveDirector Objectives => objectives;
        public Speaker Mouth => mouth;
        public ElifBrain Sister => sister;
        public Transform FarewellSpot => farewellSpot;
        public SubtitleSequence Tale => tale;
        public SubtitleSequence Hint => objectives.Blocked && hintBlocked ? hintBlocked : hintOpen;
        public bool Told { get; set; }

        public string Prompt => "Ninenle konuş";
        public float HoldSeconds => 0.25f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.3f;
        public bool CanInteract(PlayerInteractor player) => Machine.Is<NineWait>() && !DialogueDirector.Instance.Busy;
        public void Interact(PlayerInteractor player) => Machine.Change(new NineTell(this, Hint));

        protected override NpcState InitialState() => lamp.IsLit ? new NineWait(this) : new NineMemory(this);

        protected override void OnEnable() { base.OnEnable(); GameEvents.LampLit += OnLamp; GameEvents.BeaconLit += OnBeacon; }
        protected override void OnDisable() { base.OnDisable(); GameEvents.LampLit -= OnLamp; GameEvents.BeaconLit -= OnBeacon; }

        void OnLamp(LampPost lit)
        {
            if (lit != lamp) return;
            Machine.Change(sister ? new NineReunion(this) : new NineArrive(this));
        }

        void OnBeacon()
        {
            if (farewellSpot) Machine.Change(new NineFarewell(this));
            else gameObject.SetActive(false);          // finalde bütün köy 1971'dir; Nine tek kişi kalsın
        }

        /// <summary>"Işık nerede biterse ben de orada biterim": noktayı hatıra küresinin içine çeker.</summary>
        public Vector3 InsideLight(Vector3 p)
        {
            Vector3 c = lamp.transform.position, d = p - c; d.y = 0f;
            d = Vector3.ClampMagnitude(d, lamp.MemoryRadius * lightEdge);
            return new Vector3(c.x + d.x, p.y, c.z + d.z);
        }

        // Hikâyesini anlattığı lambada kalır; Defne yenilip dönünce baştan başlamaz.
        public override void ResetToStart() { if (!lamp.IsLit) base.ResetToStart(); }
    }
}
