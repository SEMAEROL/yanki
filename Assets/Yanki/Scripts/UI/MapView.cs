using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Büyük harita (M). Açıkken oyun durur; oyuncunun yerini, baktığı yönü ve sıradaki hedefi gösterir.</summary>
    public class MapView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] MapSheet sheet;
        [SerializeField] UiFade fade;
        [SerializeField] RectTransform page, player, target;
        [SerializeField] TMP_Text objective, distance;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip paper;

        string goal = "";

        void OnEnable() { input.Chart += Toggle; GameEvents.StateChanged += OnState; GameEvents.ObjectiveChanged += OnObjective; }
        void OnDisable() { input.Chart -= Toggle; GameEvents.StateChanged -= OnState; GameEvents.ObjectiveChanged -= OnObjective; }

        void Toggle() => GameManager.Instance.ToggleMap();
        void OnObjective(string text) => goal = text;

        void OnState(GameState s)
        {
            bool open = s == GameState.Map;
            if (open == fade.Visible) return;
            fade.Show(open);
            audioSource.PlayOneShot(paper);
            if (open) Place();
        }

        // Sayfa her ekran oranında tamamıyla görünsün diye gerekirse küçülür.
        void Fit()
        {
            Vector2 screen = ((RectTransform)transform).rect.size;
            page.localScale = Vector3.one * Mathf.Min(1f, screen.x / page.rect.width, screen.y / page.rect.height);
        }

        void Place()
        {
            Fit();
            var me = PlayerStealth.Instance.transform;
            Vector3 there = sheet.Objectives.CurrentTarget();
            player.anchoredPosition = sheet.At(me.position);
            player.localRotation = Quaternion.Euler(0f, 0f, -me.eulerAngles.y);
            target.anchoredPosition = sheet.At(there);
            objective.text = goal;
            Vector3 way = there - me.position; way.y = 0f;
            distance.text = $"{way.magnitude:0} metre, {Compass(way)}";
        }

        static readonly string[] winds = { "kuzeyde", "kuzeydoğuda", "doğuda", "güneydoğuda", "güneyde", "güneybatıda", "batıda", "kuzeybatıda" };
        static string Compass(Vector3 way) => winds[Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 360f) / 45f) % 8];

        // Oyun durduğu için gerçek zamanla nefes alır.
        void Update()
        {
            if (!fade.Visible) return;
            float k = Mathf.Sin(Time.unscaledTime * 4f);
            target.localScale = Vector3.one * (1f + 0.14f * k);
            player.localScale = Vector3.one * (1f + 0.05f * k);
        }
    }
}
