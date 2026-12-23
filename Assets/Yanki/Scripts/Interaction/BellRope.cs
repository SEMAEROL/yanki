using UnityEngine;

namespace Yanki
{
    /// <summary>Okul çanı: çok uzaktan duyulur. Suskunları okula çekip başka bir yeri boşaltmak için kullanılır.</summary>
    public class BellRope : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform bell;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip clip;
        [SerializeField] float noiseRadius = 75f;
        [SerializeField] float cooldown = 9f;
        float rungAt = -99f;

        public string Prompt => "Çanı çal";
        public float HoldSeconds => 0.5f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.3f;
        public bool CanInteract(PlayerInteractor player) => Time.time - rungAt > cooldown;

        public void Interact(PlayerInteractor player)
        {
            rungAt = Time.time;
            audioSource.PlayOneShot(clip);
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Bell, this);
        }

        void Update()
        {
            float t = Time.time - rungAt;
            if (t > 8f) return;
            bell.localRotation = Quaternion.Euler(Mathf.Sin(t * 5.5f) * 32f * Mathf.Exp(-t * 0.45f), 0f, 0f);
        }
    }
}
