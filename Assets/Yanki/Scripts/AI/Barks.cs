using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Yanki
{
    /// <summary>
    /// NPC'nin kısa lafları: "Kim var orada?", "Beni kurtar...". Durum makinesi yalnız ne olduğunu söyler
    /// (Say("fark")); hangi cümlenin seçileceğine ve sıranın kimde olduğuna burası karar verir.
    /// </summary>
    public class Barks : MonoBehaviour
    {
        [Serializable] public class Pool
        {
            public string key;
            public SubtitleSequence lines;
            [Tooltip("Sohbet: hikâye anlatılırken bütün konuşmanın bitmesini bekler")] public bool polite;
            [Tooltip("Yalvarış: hikâyenin iki cümlesi arasında söz alır")] public bool between;
        }

        [SerializeField] Speaker speaker;
        [SerializeField] SpeechBubble bubble;
        [SerializeField] Pool[] pools;
        [SerializeField] float hearDistance = 24f;
        [SerializeField] string shownName = "";

        static readonly List<Barks> crowd = new();          // sırasını bekleyenler birbirini buradan görür

        /// <summary>Balonda görünen ad. Suskunlarda ışığa çıkana kadar boştur.</summary>
        public string Named { get => shownName; set => shownName = value; }
        public bool Talking => waiting || Time.time < talkingUntil;

        SubtitleLine pending;
        bool waiting, polite, between;
        float talkingUntil;
        float earliest, expires;
        int last = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() => crowd.Clear();

        void OnEnable() => crowd.Add(this);
        void OnDisable() { crowd.Remove(this); waiting = false; }

        /// <summary>Bir laf ister. Sırası <paramref name="patience"/> saniye içinde gelmezse vazgeçer.</summary>
        public bool Say(string key, float delay = 0f, float patience = 2f)
        {
            var pool = Array.Find(pools, p => p.key == key);
            if (pool == null || !pool.lines || pool.lines.lines.Length == 0) return false;
            int n = pool.lines.lines.Length, i = Random.Range(0, n);
            if (i == last) i = (i + 1) % n;
            last = i;
            pending = pool.lines.lines[i];
            polite = pool.polite;
            between = pool.between;
            waiting = true;
            earliest = Time.time + delay;
            expires = earliest + patience;
            return true;
        }

        public SubtitleSequence Lines(string key) => Array.Find(pools, p => p.key == key)?.lines;

        // Bağırış ("Yakalayın!") mektup okumayı keser; sohbet ve yalvarış kimsenin sözünü kesmez.
        VoiceRank Voice => polite || between ? VoiceRank.Chat : VoiceRank.Shout;
        bool Willing => waiting && Time.time >= earliest && Time.time <= expires && Distance <= hearDistance;
        bool Ready => Willing && !DialogueDirector.Instance.Busy;
        float Distance => Vector3.Distance(PlayerStealth.Instance.transform.position, transform.position);

        /// <summary>Sıra kimde? En yakındaki ve ekranda görünen öne geçer; arkadaki 12 metre uzaktaymış sayılır.</summary>
        float Rank()
        {
            var cam = Camera.main.transform;
            return Distance + (Vector3.Dot(cam.forward, (transform.position - cam.position).normalized) > 0.7f ? 0f : 12f);
        }

        void Update()
        {
            if (!waiting || Time.time < earliest) return;
            if (Time.time > expires) { waiting = false; return; }
            if (!GameManager.Instance.IsPlaying || !Ready || !VoiceFloor.Allows(Voice)) return;
            float mine = Rank();
            foreach (var other in crowd) if (other != this && other.Ready && other.Rank() < mine) return;
            Speak();
        }

        /// <summary>
        /// Hikâyenin iki cümlesi arasında bağıracak ya da "Kurtar beni!" diyecek biri varsa ona söz verir.
        /// </summary>
        public static bool SpeakBetweenLines()
        {
            Barks first = null;
            foreach (var b in crowd) if (!b.polite && b.Willing && (!first || b.Rank() < first.Rank())) first = b;
            if (first) first.Speak();
            return first;
        }

        void Speak()
        {
            waiting = false;
            talkingUntil = Time.time + pending.Duration;
            VoiceFloor.Take(speaker.Source, Voice, pending.Duration);
            speaker.Say(pending.voice);
            bubble.Show(Named, pending);
        }
    }
}
