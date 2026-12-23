using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki
{
    /// <summary>Tehlike, yara, su altı ve hatıra hislerini post-process ile gösterir.</summary>
    public class ScreenEffects : MonoBehaviour
    {
        [SerializeField] Volume dangerVolume, hurtVolume, waterVolume, memoryVolume;
        [SerializeField] AudioSource heartbeat;
        [SerializeField] AudioClip[] hurtClips;
        [SerializeField] AudioSource oneShot;

        float hurt, lowHealth;
        DangerLevel danger;

        void OnEnable()
        {
            GameEvents.DangerChanged += OnDanger;
            GameEvents.PlayerHurt += OnHurt;
            GameEvents.HealthChanged += OnHealth;
        }

        void OnDisable()
        {
            GameEvents.DangerChanged -= OnDanger;
            GameEvents.PlayerHurt -= OnHurt;
            GameEvents.HealthChanged -= OnHealth;
        }

        void OnDanger(DangerLevel d) => danger = d;
        void OnHealth(float now, float max) => lowHealth = now <= 1f ? 0.45f : 0f;

        void OnHurt(Vector3 from)
        {
            hurt = 1f;
            oneShot.PlayOneShot(hurtClips[Random.Range(0, hurtClips.Length)]);
        }

        void Update()
        {
            bool playing = GameManager.Instance.IsPlaying;
            hurt = Mathf.MoveTowards(hurt, 0f, Time.deltaTime * 0.9f);
            Blend(hurtVolume, Mathf.Max(hurt, playing ? lowHealth : 0f), 6f);
            Blend(dangerVolume, playing && danger == DangerLevel.Hunted ? 1f : 0f, 1.6f);
            var cam = Camera.main.transform.position;
            Blend(waterVolume, RisingWater.Level > cam.y ? 1f : 0f, 8f);
            Blend(memoryVolume, MemoryField.Instance.IsInMemory(cam) ? 1f : 0f, 1.2f);
            float beat = !playing ? 0f : danger == DangerLevel.Hunted ? 0.8f : lowHealth > 0f ? 0.5f : 0f;
            heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, beat, Time.deltaTime);
        }

        static void Blend(Volume v, float target, float speed) => v.weight = Mathf.MoveTowards(v.weight, target, speed * Time.deltaTime);
    }
}
