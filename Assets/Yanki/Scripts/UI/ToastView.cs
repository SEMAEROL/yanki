using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Kısa bilgi yazıları.</summary>
    public class ToastView : MonoBehaviour
    {
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text label;
        [SerializeField] float seconds = 3.2f;
        float until;

        void OnEnable() => GameEvents.Toast += Show;
        void OnDisable() => GameEvents.Toast -= Show;
        void Show(string text) { label.text = text; until = Time.time + seconds; fade.Show(true); }
        void Update() => fade.Show(Time.time < until && GameManager.Instance.State != GameState.Map);
    }
}
