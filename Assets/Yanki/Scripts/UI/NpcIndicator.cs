using UnityEngine;
using UnityEngine.UI;

namespace Yanki
{
    /// <summary>NPC'nin başının üstündeki farkındalık göstergesi: dolarken sarı, kovalarken kırmızı, huzurda altın.</summary>
    public class NpcIndicator : MonoBehaviour
    {
        [SerializeField] NpcBrain brain;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image fill;
        [SerializeField] float height = 2.15f;
        static readonly Color Curious = new(1f, 0.82f, 0.35f), Hostile = new(1f, 0.22f, 0.12f);

        void LateUpdate()
        {
            bool visible = brain.Mood is NpcMood.Curious or NpcMood.Hostile || (brain.Mood == NpcMood.Calm && brain.Awareness > 0.08f);
            float distance = brain.PlayerDistance;
            group.alpha = Mathf.MoveTowards(group.alpha, visible && distance < 32f && GameManager.Instance.IsPlaying ? 1f : 0f, Time.deltaTime * 4f);
            if (group.alpha <= 0f) return;
            fill.fillAmount = brain.Mood == NpcMood.Hostile ? 1f : brain.Awareness;
            fill.color = brain.Mood == NpcMood.Hostile ? Hostile : Curious;
            var cam = Camera.main.transform;
            transform.position = brain.transform.position + Vector3.up * height;
            transform.rotation = cam.rotation;
            transform.localScale = Vector3.one * (0.0011f * Mathf.Max(2.5f, Vector3.Distance(cam.position, transform.position)));
        }
    }
}
