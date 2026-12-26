using UnityEngine;

namespace Yanki
{
    /// <summary>NPC'nin 3B sesleri. Üst üste binmesin diye aralık bırakır; biri konuşurken inleme ve telsiz susar.</summary>
    public class NpcVoice : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [SerializeField] AudioClip[] idle;       // arada bir (inleme / telsiz)
        [SerializeField] AudioClip[] alert;      // çığlık / düdük
        [SerializeField] AudioClip[] calm;       // huzur
        [SerializeField] Vector2 idleGap = new(7f, 16f);

        public bool IdleEnabled { get; set; } = true;
        float nextIdle, busyUntil, full;
        bool murmur;                             // çalan ses yalnız ortam sesi mi?

        void Awake() => full = source.volume;

        void Start() => nextIdle = Time.time + Random.Range(1f, idleGap.y);

        void Update()
        {
            source.volume = Mathf.MoveTowards(source.volume, murmur && !VoiceFloor.Free ? full * 0.12f : full, Time.deltaTime * 4f);
            if (!IdleEnabled || idle.Length == 0 || Time.time < nextIdle || !VoiceFloor.Free) return;
            nextIdle = Time.time + Random.Range(idleGap.x, idleGap.y);
            Play(idle, 0.8f);
        }

        public void Alert() { busyUntil = 0f; Play(alert, 1f); }
        public void Calm() => Play(calm, 0.8f);
        public void Mutter() { if (VoiceFloor.Free) Play(idle, 0.9f); }

        void Play(AudioClip[] set, float volume)
        {
            if (set == null || set.Length == 0 || Time.time < busyUntil) return;
            var clip = set[Random.Range(0, set.Length)];
            source.pitch = Random.Range(0.94f, 1.06f);
            murmur = set == idle;
            source.PlayOneShot(clip, volume);
            busyUntil = Time.time + clip.length * 0.7f;
        }
    }
}
