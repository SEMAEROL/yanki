using System.Collections.Generic;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Bir karakterin ağzı: sesi 3B çalar, çenesini sesin o anki şiddetine göre oynatır, arada göz kırpar.
    /// Adı varsa hikâye replikleri onu bulup buradan konuşur.
    /// </summary>
    public class Speaker : MonoBehaviour
    {
        static readonly List<Speaker> all = new();

        [Tooltip("Altyazıdaki konuşan adı (NİNE, ELİF...). Boşsa yalnız kısa laflar için kullanılır")]
        [SerializeField] string speakerName;
        [SerializeField] AudioSource source;
        [SerializeField] Transform jaw;
        [SerializeField] Transform[] lids;
        [SerializeField] Vector3 jawAxis = Vector3.forward;
        [SerializeField] float jawAngle = 11f;
        [SerializeField] float lidAngle = 22f;

        readonly float[] samples = new float[256];
        float open, loudest = 0.05f, nextBlink, blink, spatial;
        Quaternion jawRest;
        Quaternion[] lidRest;

        public bool Talking => source.isPlaying;
        public float PlayerDistance => Vector3.Distance(transform.position, PlayerStealth.Instance.transform.position);

        void Awake()
        {
            spatial = source.spatialBlend;
            if (jaw) jawRest = jaw.localRotation;
            lidRest = System.Array.ConvertAll(lids ?? new Transform[0], l => l.localRotation);
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Aynı adda birden çok karakter olabilir (her lambada bir nine); oyuncuya en yakını konuşur.</summary>
        public static Speaker Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Speaker best = null;
            float bestDistance = 150f;
            foreach (var s in all)
            {
                if (s.speakerName != name) continue;
                float d = s.PlayerDistance;
                if (d < bestDistance) { bestDistance = d; best = s; }
            }
            return best;
        }

        /// <summary>Ara sahnede kamera uzakta olsa da ses yakından gelir (<paramref name="onScreen"/>).</summary>
        public AudioSource Say(AudioClip clip, bool onScreen = false)
        {
            source.Stop();
            source.spatialBlend = onScreen ? 0f : spatial;
            source.clip = clip;
            if (clip) source.Play();
            return source;
        }

        // Animatör kemikleri yerleştirdikten sonra çene ve göz kapağı eklenir.
        void LateUpdate()
        {
            float target = 0f;
            if (source.isPlaying)
            {
                source.GetOutputData(samples, 0);
                float sum = 0f;
                foreach (float s in samples) sum += s * s;
                float level = Mathf.Sqrt(sum / samples.Length);
                loudest = Mathf.Max(loudest * 0.999f, level, 0.004f);
                target = Mathf.Clamp01(level / loudest * 1.3f);
            }
            open = Mathf.Lerp(open, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
            if (jaw) jaw.localRotation = jawRest * Quaternion.AngleAxis(jawAngle * open, jawAxis);

            if (lidRest.Length == 0) return;
            if (Time.time > nextBlink) { nextBlink = Time.time + Random.Range(2.2f, 5.5f); blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 6f);
            float close = Mathf.Sin(blink * Mathf.PI);
            for (int i = 0; i < lids.Length; i++) lids[i].localRotation = lidRest[i] * Quaternion.AngleAxis(lidAngle * close, jawAxis);
        }
    }
}
