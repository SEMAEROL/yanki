using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Yanki
{
    /// <summary>Oyun içi göstergeler. Hiçbir şeyi her karede sormaz; yalnızca olayları dinler.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] UiFade root;
        [SerializeField] Image[] hearts;
        [SerializeField] Image oilFill, staminaFill, echoFill;
        [SerializeField] CanvasGroup staminaGroup;
        [SerializeField] TMP_Text stones, objective;
        [SerializeField] UiFade objectiveFade;
        [SerializeField] Color heartOn = new(0.93f, 0.62f, 0.30f), heartOff = new(1f, 1f, 1f, 0.13f);

        void OnEnable()
        {
            GameEvents.StateChanged += OnState;
            GameEvents.HealthChanged += OnHealth;
            GameEvents.OilChanged += OnOil;
            GameEvents.StaminaChanged += OnStamina;
            GameEvents.EchoCooldownChanged += OnEcho;
            GameEvents.StonesChanged += OnStones;
            GameEvents.ObjectiveChanged += OnObjective;
        }

        void OnDisable()
        {
            GameEvents.StateChanged -= OnState;
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.OilChanged -= OnOil;
            GameEvents.StaminaChanged -= OnStamina;
            GameEvents.EchoCooldownChanged -= OnEcho;
            GameEvents.StonesChanged -= OnStones;
            GameEvents.ObjectiveChanged -= OnObjective;
        }

        void OnState(GameState s) => root.Show(s == GameState.Playing);

        void OnHealth(float now, float max)
        {
            for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < now ? heartOn : heartOff;
        }

        void OnOil(float v)
        {
            oilFill.fillAmount = v;
            oilFill.color = v < 0.2f ? new Color(0.9f, 0.25f, 0.15f) : new Color(0.95f, 0.72f, 0.38f);
        }

        void OnStamina(float v)
        {
            staminaFill.fillAmount = v;
            staminaGroup.alpha = v < 0.99f ? 1f : 0f;
        }

        void OnEcho(float v) => echoFill.fillAmount = v;
        void OnStones(int n) => stones.text = n.ToString();

        void OnObjective(string text)
        {
            objective.text = text;
            objectiveFade.Show(true);
        }
    }
}
