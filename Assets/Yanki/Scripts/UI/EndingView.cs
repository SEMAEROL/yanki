using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Kazanma ekranı: süre, bulunan mektuplar ve yeniden başlama.</summary>
    public class EndingView : MonoBehaviour
    {
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text stats;
        [SerializeField] JournalView journal;

        public void Show()
        {
            var g = GameManager.Instance;
            int m = Mathf.FloorToInt(g.PlayTime / 60f), s = Mathf.FloorToInt(g.PlayTime % 60f);
            stats.text = $"Süre  {m}:{s:00}      Mektup  {journal.Found} / {journal.Total}      Düşüş  {g.Deaths}";
            fade.Show(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
