using UnityEngine;
using UnityEngine.UI;

namespace Yanki
{
    /// <summary>Ana menü, duraklatma, ayarlar, yenilgi ve son panellerini oyun durumuna göre açar.</summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] UiFade main, pause, settings, controls, gameOver;
        [SerializeField] Button startButton, resumeButton, continueButton;
        [SerializeField] Button[] settingsButtons, controlsButtons, restartButtons, quitButtons, backButtons;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip click;
        [SerializeField] JournalView journal;

        GameManager Game => GameManager.Instance;

        void Awake()
        {
            On(startButton, () => Game.StartGame());
            On(resumeButton, () => Game.TogglePause());
            On(continueButton, () => Game.ContinueFromCheckpoint());
            foreach (var b in settingsButtons) On(b, () => { settings.Show(true); Under(false); });
            foreach (var b in controlsButtons) On(b, () => { controls.Show(true); Under(false); });
            foreach (var b in restartButtons) On(b, () => Game.RestartGame());
            foreach (var b in quitButtons) On(b, () => Game.QuitGame());
            foreach (var b in backButtons) On(b, () => { settings.Show(false); controls.Show(false); Under(true); });
        }

        void On(Button b, System.Action action) => b.onClick.AddListener(() => { audioSource.PlayOneShot(click); action(); });

        void OnEnable() { GameEvents.StateChanged += OnState; input.Pause += OnPause; }
        void OnDisable() { GameEvents.StateChanged -= OnState; input.Pause -= OnPause; }

        void OnPause()
        {
            if (Game.State == GameState.Intro) { Game.SkipIntro(); return; }
            if (settings.Visible || controls.Visible) { settings.Show(false); controls.Show(false); Under(true); return; }
            if (Game.IsPlaying && journal.Open) { journal.Close(); return; }      // Esc önce mektubu kapatır
            Game.TogglePause();
        }

        void Under(bool on)
        {
            if (Game.State == GameState.Menu) main.Show(on);
            if (Game.State == GameState.Paused) pause.Show(on);
        }

        void OnState(GameState s)
        {
            main.Show(s == GameState.Menu);
            pause.Show(s == GameState.Paused);
            gameOver.Show(s == GameState.GameOver);
            settings.Show(false);
            controls.Show(false);
        }
    }
}
