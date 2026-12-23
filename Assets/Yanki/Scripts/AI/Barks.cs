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

        SubtitleLine pending;
        bool waiting, polite;
        float talkingUntil;
        float earliest, expires;
        int last = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { crowdBusyUntil = 0f; crowd.Clear(); }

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
            waiting = true;
            earliest = Time.time + delay;
            expires = earliest + patience;
            return true;
        }

        public SubtitleSequence Lines(string key) => Array.Find(pools, p => p.key == key)?.lines;

        bool Ready => waiting && Time.time >= earliest && !(polite && DialogueDirector.Instance.Busy) && Distance <= hearDistance;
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
            waiting = false;
            talkingUntil = Time.time + pending.Duration;
            crowdBusyUntil = Time.time + pending.Duration * 0.85f;
            speaker.Say(pending.voice);
            bubble.Show(Named, pending);
        }
    }
}
