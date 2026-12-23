using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Yanki
{
    /// <summary>Etkileşim ipucu: nesnenin üstünde duran dünya-uzayı yazısı ve basılı tutma halkası.</summary>
    public class PromptView : MonoBehaviour
    {
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text label;
        [SerializeField] Image ring;
        bool shown;

        void OnEnable() => GameEvents.PromptChanged += OnPrompt;
        void OnDisable() => GameEvents.PromptChanged -= OnPrompt;

        void OnPrompt(string text, float hold)
        {
            shown = !string.IsNullOrEmpty(text);
            if (shown) label.text = text;
            ring.fillAmount = hold;
        }

        void LateUpdate()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, shown ? 1f : 0f, Time.deltaTime * 6f);
            if (interactor.Current == null) return;
            var cam = Camera.main.transform;
            Vector3 p = interactor.Current.PromptPoint;
            transform.position = p + (cam.position - p).normalized * 0.35f;
            transform.rotation = cam.rotation;
            transform.localScale = Vector3.one * (0.0011f * Mathf.Max(1f, Vector3.Distance(cam.position, p)));
        }
    }
}
