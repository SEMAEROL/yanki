using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Hedef işareti: Q ile seslenince ya da hedef değişince birkaç saniye görünür, sonra kaybolur.
    /// Hedef ekranın dışındaysa kenarda durup yönü gösterir.
    /// </summary>
    public class TargetMarkerView : MonoBehaviour
    {
        [SerializeField] ObjectiveDirector objectives;
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform canvas, arrow;
        [SerializeField] TMP_Text distance;
        [SerializeField] float afterEcho = 11f, afterObjective = 7f;
        [SerializeField] float hideNear = 5f;
        float until;
        string lastObjective;

        void OnEnable() { GameEvents.EchoCalled += OnEcho; GameEvents.ObjectiveChanged += OnObjective; }
        void OnDisable() { GameEvents.EchoCalled -= OnEcho; GameEvents.ObjectiveChanged -= OnObjective; }

        void OnEcho(Vector3 from) => until = Time.time + afterEcho;

        void OnObjective(string text)
        {
            if (text == lastObjective) return;
            lastObjective = text;
            until = Time.time + afterObjective;
        }

        void LateUpdate()
        {
            Vector3 target = objectives.CurrentTarget() + Vector3.up * 2.2f;
            float d = Vector3.Distance(PlayerStealth.Instance.transform.position, target);
            bool show = Time.time < until && d > hideNear && GameManager.Instance.IsPlaying;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            if (group.alpha <= 0f) return;

            Vector3 v = Camera.main.WorldToViewportPoint(target);
            bool behind = v.z < 0f;
            Vector2 p = new Vector2(v.x - 0.5f, v.y - 0.5f) * (behind ? -1f : 1f);
            if (behind) p = p.normalized * 2f;
            Vector2 limit = new(0.44f, p.y > 0f ? 0.24f : 0.33f);          // üstte bildirim yazısının altında kalır
            bool inside = !behind && Mathf.Abs(p.x) < limit.x && Mathf.Abs(p.y) < limit.y;
            if (!inside) p *= Mathf.Min(limit.x / Mathf.Max(0.001f, Mathf.Abs(p.x)), limit.y / Mathf.Max(0.001f, Mathf.Abs(p.y)));
            ((RectTransform)transform).anchoredPosition = p * canvas.rect.size;
            arrow.gameObject.SetActive(!inside);
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg);
            distance.text = $"{d:0} m";
        }
    }
}
