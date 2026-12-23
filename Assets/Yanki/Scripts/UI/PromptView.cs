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
        [SerializeField, Range(0f, 0.6f)] float minScreenHeight = 0.36f;
        bool shown;

        // İpucu hiçbir şeyin arkasında kalmaz: dünya-uzayı yazısı derinlik testine girmeden çizilir.
        void Awake()
        {
            foreach (var g in GetComponentsInChildren<Graphic>(true))
            {
                var m = new Material(g.materialForRendering);
                m.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
                if (g is TMP_Text t) t.fontMaterial = m; else g.material = m;
            }
        }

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
            var view = Camera.main;
            var cam = view.transform;
            Vector3 p = interactor.Current.PromptPoint;
            Vector3 screen = view.WorldToViewportPoint(p + (cam.position - p).normalized * 0.35f);
            screen.y = Mathf.Clamp(screen.y, minScreenHeight, 0.85f);   // altyazı şeridinin üstünde kalsın
            transform.position = view.ViewportToWorldPoint(screen);
            transform.rotation = cam.rotation;
            transform.localScale = Vector3.one * (0.0011f * Mathf.Max(1f, Vector3.Distance(cam.position, p)));
        }
    }
}
