using UnityEngine;

namespace Yanki
{
    /// <summary>Müzik katmanlarını oyunun gidişine göre birbirine geçirir.</summary>
    public class AudioDirector : MonoBehaviour
    {
        public static float MusicVolume = 0.8f;

        [SerializeField] AudioSource theme, explore, dangerTrack, finale, ending;
        [SerializeField] AudioSource night, water, siren;
        [SerializeField] AudioSource oneShot;
        [SerializeField] AudioClip sting;

        GameState state;
        DangerLevel danger;
        bool flood;
        float lastSting = -99f;

        void OnEnable()
        {
            GameEvents.StateChanged += OnState;
            GameEvents.DangerChanged += OnDanger;
            GameEvents.FloodStarted += OnFlood;
        }

        void OnDisable()
        {
            GameEvents.StateChanged -= OnState;
            GameEvents.DangerChanged -= OnDanger;
            GameEvents.FloodStarted -= OnFlood;
        }

        void OnState(GameState s)
        {
            state = s;
            if (s == GameState.Ending) { ending.Play(); siren.Stop(); }
            AudioListener.pause = s == GameState.Paused;
        }

        void OnDanger(DangerLevel d)
        {
            if (d == DangerLevel.Hunted && danger != d && Time.time - lastSting > 6f)
            {
                lastSting = Time.time;
                oneShot.PlayOneShot(sting, 0.7f);
            }
            danger = d;
        }

        void OnFlood()
        {
            flood = true;
            finale.Play();
            siren.Play();
        }

        void Update()
        {
            bool playing = state is GameState.Playing or GameState.Paused;
            bool hunted = danger == DangerLevel.Hunted;
            float duck = DialogueDirector.Instance.Busy ? 0.45f : 1f;                 // konuşma anlaşılsın diye müzik geri çekilir
            Fade(theme, state is GameState.Menu or GameState.Intro ? 0.8f * duck : 0f, 0.35f);
            Fade(explore, playing && !flood && !hunted ? 0.5f * duck : 0f, 0.4f);
            Fade(dangerTrack, playing && !flood && hunted ? 0.75f : 0f, 1.2f);
            Fade(finale, playing && flood ? 0.85f * Mathf.Sqrt(duck) : 0f, 0.6f);
            Fade(ending, state == GameState.Ending ? 0.9f * Mathf.Sqrt(duck) : 0f, 0.5f);
            night.volume = Mathf.MoveTowards(night.volume, MemoryField.Instance.IsInMemory(transform.position) ? 0.12f : 0.55f, Time.deltaTime * 0.3f);
            float lake = Mathf.Clamp01(1f - Mathf.Abs(transform.position.y - RisingWater.Level) / 9f);
            water.volume = Mathf.MoveTowards(water.volume, lake * 0.45f, Time.deltaTime * 0.3f);
        }

        static void Fade(AudioSource s, float target, float speed) =>
            s.volume = Mathf.MoveTowards(s.volume, target * MusicVolume, speed * Time.unscaledDeltaTime);
    }
}
