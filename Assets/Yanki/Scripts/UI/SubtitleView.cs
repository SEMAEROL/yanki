using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Altyazıyı gösterir. Sırayı ve süreyi DialogueDirector yönetir; burası yalnız ekrana yazar.
    /// Harita açılınca çekilir, kapanınca kaldığı cümleyle geri gelir.</summary>
    public class SubtitleView : MonoBehaviour
    {
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text speaker, line;
        bool speaking;

        void OnEnable() { GameEvents.LineSpoken += Show; GameEvents.LineEnded += Hide; GameEvents.StateChanged += OnState; }
        void OnDisable() { GameEvents.LineSpoken -= Show; GameEvents.LineEnded -= Hide; GameEvents.StateChanged -= OnState; }

        void Show(SubtitleLine l)
        {
            speaker.text = l.speaker;
            line.text = l.text;
            speaking = true;
            fade.Show(true);
        }

        void Hide() { speaking = false; fade.Show(false); }
        void OnState(GameState s) => fade.Show(speaking && s != GameState.Map);
    }
}
