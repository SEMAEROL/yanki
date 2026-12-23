using UnityEngine;

namespace Yanki
{
    /// <summary>Fizikle uçan taş: çarptığı yerde gürültü çıkarır, NPC'ye isabet ederse sersemletir.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ThrownStone : MonoBehaviour
    {
        [SerializeField] AudioClip[] hitClips;
        [SerializeField] AudioSource audioSource;
        [SerializeField] ParticleSystem hitEffect;
        float noise;
        int hits;

        public void Launch(Vector3 velocity, float noiseRadius)
        {
            noise = noiseRadius;
            var rb = GetComponent<Rigidbody>();
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 12f;
            Destroy(gameObject, 20f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (hits >= 3 || c.relativeVelocity.magnitude < 1.5f) return;
            audioSource.PlayOneShot(hitClips[Random.Range(0, hitClips.Length)], hits == 0 ? 1f : 0.4f);
            if (hits == 0)
            {
                if (hitEffect) hitEffect.Play();
                NoiseSystem.Emit(c.GetContact(0).point, noise, NoiseKind.Stone, this);
                c.collider.GetComponentInParent<IDamageable>()?.TakeHit(1, transform.position);
            }
            hits++;
        }
    }
}
