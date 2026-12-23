using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Köyün eski gaz lambası. Yakılınca hatıra küresi açar, kayıt noktası olur ve yakındaki Suskunları huzura kavuşturur.
    /// </summary>
    public class LampPost : MonoBehaviour, IInteractable
    {
        [SerializeField] string displayName = "Lamba";
        [SerializeField] float memoryRadius = 16f;
        [SerializeField] float holdSeconds = 2.4f;
        [SerializeField] Transform respawnPoint;
        [SerializeField] Transform memoryCenter;
        [SerializeField] Light flame;
        [SerializeField] Light sun;                  // hatıranın gölgeli güneşi
        [SerializeField] float flameCandela = 420f;
        [SerializeField] float sunCandela = 9000f;
        [SerializeField] Renderer glass;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] ParticleSystem dust;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioSource memoryAudio;
        [SerializeField] AudioClip igniteClip;

        static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");
        MaterialPropertyBlock block;
        float level;

        public bool IsLit { get; private set; }
        public string DisplayName => displayName;
        public float MemoryRadius => memoryRadius;
        public Transform RespawnPoint => respawnPoint;
        public string Prompt => "Lambayı yak";
        public float HoldSeconds => holdSeconds;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.5f;
        public bool CanInteract(PlayerInteractor player) => !IsLit;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            flame.enabled = sun.enabled = false;
        }

        public void Interact(PlayerInteractor player)
        {
            IsLit = true;
            player.Lantern.Refill();
            flame.enabled = sun.enabled = true;
            sparks.Play();
            dust.Play();
            audioSource.PlayOneShot(igniteClip);
            memoryAudio.Play();
            MemoryField.Instance.AddSphere(memoryCenter, memoryRadius, 3.5f);
            GameEvents.RaiseLampLit(this);
        }

        void Update()
        {
            if (!IsLit) return;
            level = Mathf.MoveTowards(level, 1f, Time.deltaTime / 3.5f);
            float flicker = 0.92f + 0.12f * Mathf.PerlinNoise(Time.time * 3f, transform.position.x);
            flame.intensity = flameCandela * level * flicker;
            sun.intensity = sunCandela * level * level;
            glass.GetPropertyBlock(block);
            block.SetColor(EmissiveId, new Color(1f, 0.55f, 0.2f) * (1600f * level * flicker));
            glass.SetPropertyBlock(block);
        }

        public void FadeSun() => sunCandela = 0f;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireSphere(memoryCenter ? memoryCenter.position : transform.position, memoryRadius);
        }
    }
}
