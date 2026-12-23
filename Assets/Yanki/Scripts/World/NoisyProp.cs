using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// İtilebilen, devrilebilen eşya (kova, tabure, çaydanlık). Sertçe çarparsa ses çıkarır ve NPC'ler duyar:
    /// karanlıkta basılan bir kova oyuncuyu ele verebilir, uzaktan taşla devrilen kova ise tuzak olur.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
    public class NoisyProp : MonoBehaviour
    {
        [SerializeField] AudioClip[] clips;
        [SerializeField] float quietSpeed = 0.9f;      // bundan yavaş çarpma duyulmaz
        [SerializeField] float loudSpeed = 5f;
        [SerializeField] float maxNoise = 12f;

        AudioSource source;
        float nextSound;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            nextSound = Time.time + 2f;                // sahne açılırken yerleşme sesi çıkmasın
        }

        void OnCollisionEnter(Collision c)
        {
            float speed = c.relativeVelocity.magnitude;
            if (c.gameObject.layer == GameLayers.Npc) nextSound = Time.time + 1.5f;   // NPC kendi çarptığı eşyaya aldanmasın
            if (Time.time < nextSound || speed < quietSpeed) return;
            nextSound = Time.time + 0.18f;
            float k = Mathf.InverseLerp(quietSpeed, loudSpeed, speed);
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(clips[Random.Range(0, clips.Length)], Mathf.Lerp(0.25f, 1f, k));
            NoiseSystem.Emit(transform.position, Mathf.Lerp(3f, maxNoise, k), NoiseKind.Stone, this);
        }
    }
}
