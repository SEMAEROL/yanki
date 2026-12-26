using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// NPC'nin başının üstünde beliren söz. Yazı keskin kalsın diye ekran katmanında çizilir,
    /// ama her karede konuşanın başının ekrandaki yerine taşınır; uzaklaşınca küçülür ve kaybolur.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] RectTransform panel;
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text line;
        [SerializeField] Transform head;
        [SerializeField] float maxDistance = 20f;
        float until;

        public void Show(string name, SubtitleLine l)
        {
            line.text = string.IsNullOrEmpty(name) ? l.text : $"<size=66%><color=#F2A652>{name}</color></size>\n{l.text}";
            until = Time.time + l.Duration + 0.6f;
        }

        void LateUpdate()
        {
            bool talking = Time.time < until && GameManager.Instance.IsPlaying;
            if (!talking && !canvas.enabled) return;
            var cam = Camera.main;
            Vector3 at = cam.WorldToScreenPoint(head.position + Vector3.up * 0.34f);
            bool visible = talking && at.z > 0f && at.z < maxDistance;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            canvas.enabled = talking || group.alpha > 0f;
            if (at.z <= 0f) return;
            panel.anchoredPosition = (Vector2)at / canvas.scaleFactor;
            panel.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.92f, Mathf.InverseLerp(3f, 16f, at.z));
        }
    }
}
