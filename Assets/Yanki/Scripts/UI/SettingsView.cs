using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yanki
{
    /// <summary>Ses, fare hassasiyeti ve görüntü kalitesi. Seçimler PlayerPrefs ile saklanır.</summary>
    public class SettingsView : MonoBehaviour
    {
        [SerializeField] Slider master, music, sensitivity;
        [SerializeField] Button quality;
        [SerializeField] TMP_Text qualityLabel;
        [SerializeField] QualityController qualityController;
        static readonly string[] Names = { "Performans", "Dengeli", "Yüksek" };

        void Start()
        {
            Bind(master, "ses", 0.9f, v => AudioListener.volume = v);
            Bind(music, "muzik", 0.8f, v => AudioDirector.MusicVolume = v);
            Bind(sensitivity, "hassasiyet", 0.5f, v => CameraRig.UserSensitivity = Mathf.Lerp(0.3f, 1.9f, v));
            SetQuality(PlayerPrefs.GetInt("kalite", 1));
            quality.onClick.AddListener(() => SetQuality((PlayerPrefs.GetInt("kalite", 1) + 1) % Names.Length));
        }

        void Bind(Slider s, string key, float fallback, System.Action<float> apply)
        {
            s.value = PlayerPrefs.GetFloat(key, fallback);
            apply(s.value);
            s.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(key, v); apply(v); });
        }

        void SetQuality(int level)
        {
            PlayerPrefs.SetInt("kalite", level);
            qualityLabel.text = "Görüntü: " + Names[level];
            qualityController.Apply(level);
        }
    }
}
