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
        [Tooltip("Üst kapaklar ve aynı sırayla altlarındaki kapaklar; göz, üst kapak alttakine inince kapanır")]
        [SerializeField] Transform[] lids, lowerLids;
        [SerializeField] Vector3 jawAxis = Vector3.back;
        [SerializeField] float jawAngle = 8.5f;

        readonly float[] samples = new float[256];
        float open, loudest = 0.05f, nextBlink, blink, spatial;
        bool story;
        Quaternion jawRest;
        Vector3[] lidOpen, lidShut;

        public bool Talking => source.isPlaying;
        public bool TellingStory => story && source.isPlaying;
        public static bool AnyoneTalking => all.Exists(s => s.Talking && s.PlayerDistance < 30f);
        public float PlayerDistance => Vector3.Distance(transform.position, PlayerStealth.Instance.transform.position);

        void Awake()
        {
            spatial = source.spatialBlend;
            if (jaw) jawRest = jaw.localRotation;
            lids ??= new Transform[0];
            lidOpen = System.Array.ConvertAll(lids, l => l.localPosition);
            lidShut = new Vector3[lids.Length];
            for (int i = 0; i < lids.Length; i++) lidShut[i] = lids[i].parent.InverseTransformPoint(lowerLids[i].position);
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

        /// <summary>
        /// <paramref name="tellsStory"/>: hikâye sözüdür, oyuncu uzaklaşsa da kaybolmaz.
        /// <paramref name="onScreen"/>: ara sahnede kamera uzakta olsa da ses yakından gelir.
        /// </summary>
        public AudioSource Say(AudioClip clip, bool tellsStory = false, bool onScreen = false)
        {
            source.Stop();
            story = tellsStory && !onScreen;
            source.spatialBlend = onScreen ? 0f : story ? StoryBlend : spatial;
            source.clip = clip;
            if (clip) source.Play();
            return source;
        }

        // Uzaklaştıkça ses, konuşanın yönünden kulağın dibine kayar.
        float StoryBlend => Mathf.Lerp(spatial, 0.15f, Mathf.InverseLerp(6f, 16f, PlayerDistance));

        // Animatör kemikleri yerleştirdikten sonra çene ve göz kapağı eklenir.
        void LateUpdate()
        {
            float target = 0f;
            if (source.isPlaying)
            {
                if (story) source.spatialBlend = StoryBlend;
                source.GetOutputData(samples, 0);
                float sum = 0f;
                foreach (float s in samples) sum += s * s;
                float level = Mathf.Sqrt(sum / samples.Length);
                loudest = Mathf.Max(loudest * 0.999f, level, 0.004f);
                target = Mathf.Clamp01(level / loudest * 1.3f);
            }
            open = Mathf.Lerp(open, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
            if (jaw) jaw.localRotation = jawRest * Quaternion.AngleAxis(jawAngle * open, jawAxis);

            if (lids.Length == 0) return;
            if (Time.time > nextBlink) { nextBlink = Time.time + Random.Range(2.2f, 5.5f); blink = 1f; }
            blink = Mathf.MoveTowards(blink, 0f, Time.deltaTime * 6f);
            float close = Mathf.Sin(blink * Mathf.PI);
            for (int i = 0; i < lids.Length; i++) lids[i].localPosition = Vector3.Lerp(lidOpen[i], lidShut[i], close);
        }
    }
}
