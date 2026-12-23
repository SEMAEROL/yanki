using System;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Gaz feneri: yolu aydınlatır ve Suskunları geri iter, ama yağ yakar ve bekçilerin seni
    /// uzaktan görmesine yol açar.
    /// </summary>
    public class LanternController : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] Light flame;
        [SerializeField] Renderer glass;
        [SerializeField] float candela = 160f;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip onClip, offClip;

        public event Action<bool> Toggled;
        public bool IsLit { get; private set; }
        public float Oil { get; private set; } = 1f;
        public Vector3 FlamePosition => flame.transform.position;

        static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");
        PlayerInputReader input;
        MaterialPropertyBlock block;
        float level;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            block = new MaterialPropertyBlock();
        }

        void OnEnable() => input.Lantern += Toggle;
        void OnDisable() => input.Lantern -= Toggle;
        void Start() => GameEvents.RaiseOil(Oil);

        void Toggle()
        {
            if (!IsLit && Oil <= 0f) { GameEvents.RaiseToast("Fenerin yağı bitti"); return; }
            Set(!IsLit);
        }

        public void Set(bool on)
        {
            if (IsLit == on) return;
            IsLit = on;
            audioSource.PlayOneShot(on ? onClip : offClip);
            Toggled?.Invoke(on);
        }

        public bool Refill()
        {
            if (Oil > 0.97f) return false;
            Oil = Mathf.Min(1f, Oil + config.oilPerCan);
            GameEvents.RaiseOil(Oil);
            return true;
        }

        void Update()
        {
            if (IsLit && GameManager.Instance.IsPlaying)
            {
                Oil = Mathf.Max(0f, Oil - Time.deltaTime / config.oilSeconds);
                GameEvents.RaiseOil(Oil);
                if (Oil <= 0f) { Set(false); GameEvents.RaiseToast("Fenerin yağı bitti"); }
            }
            level = Mathf.MoveTowards(level, IsLit ? 1f : 0f, Time.deltaTime * 5f);
            float low = Oil < 0.12f ? Mathf.PerlinNoise(Time.time * 9f, 3f) * 0.6f : 0f;    // yağ azalınca titrer
            float flicker = 0.88f + 0.2f * Mathf.PerlinNoise(Time.time * 5f, 0.3f) - low;
            flame.enabled = level > 0.01f;
            flame.intensity = candela * level * flicker;
            if (!glass) return;
            glass.GetPropertyBlock(block);
            block.SetColor(EmissiveId, new Color(1f, 0.52f, 0.17f) * (260f * level * flicker));
            glass.SetPropertyBlock(block);
        }
    }
}
