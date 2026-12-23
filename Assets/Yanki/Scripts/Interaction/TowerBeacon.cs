using UnityEngine;

namespace Yanki
{
    /// <summary>Saat kulesinin tepesindeki işaret ateşi: yakılınca oyun kazanılır.</summary>
    public class TowerBeacon : MonoBehaviour, IInteractable
    {
        [SerializeField] Light fireLight;
        [SerializeField] ParticleSystem fire;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip igniteClip;
        [SerializeField] float candela = 6000f;

        bool unlocked;
        float level;
        public bool IsLit { get; private set; }
        public string Prompt => unlocked ? "İşaret ateşini yak" : "Önce beş lamba yanmalı";
        public float HoldSeconds => unlocked ? 2.5f : 999f;
        public Vector3 PromptPoint => transform.position + Vector3.up;
        public bool CanInteract(PlayerInteractor player) => !IsLit;
        public void Unlock() => unlocked = true;
        void Awake() => fireLight.enabled = false;

        public void Interact(PlayerInteractor player)
        {
            if (!unlocked) return;
            IsLit = true;
            fireLight.enabled = true;
            fire.Play();
            audioSource.PlayOneShot(igniteClip);
            audioSource.Play();
            GameEvents.RaiseBeacon();
        }

        void Update()
        {
            if (!IsLit) return;
            level = Mathf.MoveTowards(level, 1f, Time.deltaTime / 2f);
            fireLight.intensity = candela * level * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 6f, 1f));
        }
    }
}
