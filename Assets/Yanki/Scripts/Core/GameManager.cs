using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Yanki
{
    /// <summary>
    /// Oyunun üst düzey durumunu yönetir: menü, giriş, oyun, duraklatma, harita, yenilgi ve son.
    /// Hangi geçişin serbest olduğu yalnızca burada belirlenir.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] PlayerHealth player;
        [SerializeField] PlayerMotor motor;
        [SerializeField] Transform startPoint;
        [SerializeField] RisingWater water;
        [SerializeField] SubtitleSequence introLines;
        [SerializeField] float introSeconds = 9f;

        public GameState State { get; private set; } = GameState.Menu;
        public int Deaths { get; private set; }
        public float PlayTime { get; private set; }
        public bool IsPlaying => State == GameState.Playing;

        Vector3 checkpointPosition;
        Quaternion checkpointRotation;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = -1;
            checkpointPosition = startPoint.position;
            checkpointRotation = startPoint.rotation;
        }

        void OnEnable()
        {
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.LampLit += OnLampLit;
        }

        void OnDisable()
        {
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.LampLit -= OnLampLit;
        }

        void Start() => SetState(GameState.Menu);

        /// <summary>Oyuncu başka pencereye geçerse oyun kendiliğinden durur (Editor'de ve ölçümde durmaz).</summary>
        void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor && !Benchmark.Running) PauseIfPlaying();
        }

        void PauseIfPlaying()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
        }

        void Update()
        {
            if (IsPlaying) PlayTime += Time.deltaTime;
        }

        public void SetState(GameState next)
        {
            State = next;
            Time.timeScale = next is GameState.Paused or GameState.Map ? 0f : 1f;
            bool free = next is GameState.Menu or GameState.Paused or GameState.GameOver;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
            GameEvents.RaiseState(next);
        }

        public void StartGame()
        {
            if (State != GameState.Menu) return;
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            motor.Teleport(startPoint.position, startPoint.rotation);
            SetState(GameState.Intro);
            GameEvents.RaiseSubtitle(introLines);
            yield return new WaitForSeconds(introSeconds);
            while (State == GameState.Intro && DialogueDirector.Instance.Busy) yield return null;    // son cümle yarıda kalmasın
            if (State == GameState.Intro) SetState(GameState.Playing);
        }

        public void SkipIntro()
        {
            if (State == GameState.Intro) SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State is GameState.Paused or GameState.Map) SetState(GameState.Playing);
        }

        /// <summary>Haritaya bakarken oyun durur; bekçiler o sırada yaklaşamaz.</summary>
        public void ToggleMap()
        {
            if (State == GameState.Playing && motor.enabled && !player.IsDead) SetState(GameState.Map);
            else if (State == GameState.Map) SetState(GameState.Playing);
        }

        /// <summary>Son yanan lambadan devam eder; yanan lambalar ve bulunan mektuplar korunur.</summary>
        public void ContinueFromCheckpoint()
        {
            motor.Teleport(checkpointPosition, checkpointRotation);
            player.Revive();
            water.Rewind(999f);                 // sel, kayıt noktasından itibaren adil biçimde yeniden başlar
            Deaths++;
            foreach (var npc in NpcBrain.All) npc.ResetToStart();
            SetState(GameState.Playing);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnLampLit(LampPost lamp)
        {
            checkpointPosition = lamp.RespawnPoint.position;
            checkpointRotation = lamp.RespawnPoint.rotation;
        }

        void OnPlayerDied()
        {
            if (State is GameState.Playing) StartCoroutine(GameOverAfter(2.2f));
        }

        IEnumerator GameOverAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            SetState(GameState.GameOver);
        }
    }
}
