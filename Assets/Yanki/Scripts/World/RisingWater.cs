using UnityEngine;

namespace Yanki
{
    /// <summary>Gölün su seviyesi. Finalde baraj kapakları kapanınca yükselir.</summary>
    public class RisingWater : MonoBehaviour
    {
        public static float Level { get; private set; }

        [SerializeField] Transform surface;
        [SerializeField] float finalLevel = 11f;
        [SerializeField] float riseSeconds = 170f;
        [SerializeField] AnimationCurve curve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] AudioSource roar;

        static readonly int WaterId = Shader.PropertyToID("_YankiWaterLevel");
        float startLevel, time;
        bool rising;

        void Awake()
        {
            startLevel = Level = surface.position.y;
            Shader.SetGlobalFloat(WaterId, Level);
        }

        public void StartRising()
        {
            rising = true;
            if (roar) roar.Play();
        }

        void Update()
        {
            if (!rising || GameManager.Instance.State is GameState.GameOver) return;
            time += Time.deltaTime;
            SetLevel(Mathf.Lerp(startLevel, finalLevel, curve.Evaluate(time / riseSeconds)));
            if (roar) roar.volume = Mathf.MoveTowards(roar.volume, 0.8f, Time.deltaTime * 0.2f);
        }

        /// <summary>Son sahnede suyu verilen seviyeye taşır.</summary>
        public void MoveTo(float level, float seconds)
        {
            rising = false;
            StopAllCoroutines();
            StartCoroutine(Move(level, seconds));
        }

        System.Collections.IEnumerator Move(float target, float seconds)
        {
            float from = Level;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                SetLevel(Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t)));
                if (roar) roar.volume = Mathf.MoveTowards(roar.volume, 0f, Time.deltaTime * 0.3f);
                yield return null;
            }
            SetLevel(target);
        }

        void SetLevel(float value)
        {
            Level = value;
            var p = surface.position; p.y = value; surface.position = p;
            Shader.SetGlobalFloat(WaterId, value);
        }

        public float StartLevel => startLevel;
        public float FinalLevel => finalLevel;

        /// <summary>Oyuncu finalde ölürse suyu biraz geri çeker ki tekrar denenebilsin.</summary>
        public void Rewind(float seconds) => time = Mathf.Max(0f, time - seconds);

        public static float DepthAt(Vector3 feet) => Mathf.Max(0f, Level - feet.y);
    }
}
