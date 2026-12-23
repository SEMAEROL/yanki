using UnityEngine;

namespace Yanki
{
    /// <summary>CanvasGroup'u yumuşakça açıp kapatır; duraklatma sırasında da çalışır.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UiFade : MonoBehaviour
    {
        [SerializeField] float seconds = 0.35f;
        [SerializeField] bool startVisible;
        CanvasGroup group;
        float target;

        public bool Visible => target > 0.5f;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            target = group.alpha = startVisible ? 1f : 0f;
            group.interactable = group.blocksRaycasts = startVisible;
        }

        public void Show(bool on)
        {
            target = on ? 1f : 0f;
            group.interactable = group.blocksRaycasts = on;
        }

        void Update() => group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / seconds);
    }
}
