using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Altyazıyı gösterir. Sırayı ve süreyi DialogueDirector yönetir; burası yalnız ekrana yazar.</summary>
    public class SubtitleView : MonoBehaviour
    {
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text speaker, line;

        void OnEnable() { GameEvents.LineSpoken += Show; GameEvents.LineEnded += Hide; }
        void OnDisable() { GameEvents.LineSpoken -= Show; GameEvents.LineEnded -= Hide; }

        void Show(SubtitleLine l)
        {
            speaker.text = l.speaker;
            line.text = l.text;
            fade.Show(true);
        }

        void Hide() => fade.Show(false);
    }
}
