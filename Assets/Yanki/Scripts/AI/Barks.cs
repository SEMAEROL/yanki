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
            [Tooltip("Hikâye konuşması sürerken sırasını bekler")] public bool polite;
            [Tooltip("Hikâyenin iki cümlesi arasında söz alır")] public bool between;
        }

        [SerializeField] Speaker speaker;
        [SerializeField] SpeechBubble bubble;
        [SerializeField] Pool[] pools;
        [SerializeField] float hearDistance = 24f;
        [SerializeField] string shownName = "";

        // Kalabalıkta herkes aynı anda konuşmasın: son laf bitene kadar ötekiler sırasını bekler.
        static float crowdBusyUntil;
        static readonly List<Barks> crowd = new();

        /// <summary>Balonda görünen ad. Suskunlarda ışığa çıkana kadar boştur.</summary>
        public string Named { get => shownName; set => shownName = value; }
        public bool Talking => waiting || Time.time < talkingUntil;
        /// <summary>Kalabalıktan biri şu an konuşuyor mu? Hikâye onun sözünü kesmeden başlar.</summary>
        public static bool SomeoneTalking => Time.time < crowdBusyUntil;

        SubtitleLine pending;
        bool waiting, polite, between;
        float talkingUntil;
        float earliest, expires;
        int last = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartFresh() { crowdBusyUntil = 0f; crowd.Clear(); }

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

        bool Ready => Willing && !((polite || between) && DialogueDirector.Instance.Busy);
        bool Willing => waiting && Time.time >= earliest && Time.time <= expires && Distance <= hearDistance && !speaker.TellingStory;     // kendi hikâyesini bölmez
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
            if (Time.time < crowdBusyUntil || !GameManager.Instance.IsPlaying || !Ready) return;
            float mine = Rank();
            foreach (var other in crowd) if (other != this && other.Ready && other.Rank() < mine) return;
            Speak();
        }

        /// <summary>
        /// Hikâyenin iki cümlesi arasında "Kurtar beni!" diyecek biri varsa ona söz verir; kaç saniye beklenmesi gerektiğini döner.
        /// </summary>
        public static float SpeakBetweenLines()
        {
            if (Time.time < crowdBusyUntil) return 0f;
            Barks first = null;
            foreach (var b in crowd) if (b.between && b.Willing && (!first || b.Rank() < first.Rank())) first = b;
            if (!first) return 0f;
            first.Speak();
            return first.pending.Duration;
        }

        void Speak()
        {
            waiting = false;
            talkingUntil = Time.time + pending.Duration;
            crowdBusyUntil = Time.time + pending.Duration;
            speaker.Say(pending.voice);
            bubble.Show(Named, pending);
        }
    }
}
