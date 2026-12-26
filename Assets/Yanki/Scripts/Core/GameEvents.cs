using System;
using UnityEngine;

namespace Yanki
{
    public enum GameState { Menu, Intro, Playing, Paused, GameOver, Ending, Map }
    public enum DangerLevel { Calm, Suspicious, Hunted }

    /// <summary>
    /// Sistemler arası tek haberleşme noktası. Gönderen, kimin dinlediğini bilmez.
    /// Örnek: PlayerHealth "canım değişti" der; HUD, ses ve ekran efekti bunu ayrı ayrı dinler.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<GameState> StateChanged;
        public static event Action<float, float> HealthChanged;      // güncel, en fazla
        public static event Action<Vector3> PlayerHurt;              // darbenin geldiği yer
        public static event Action PlayerDied;
        public static event Action<float> OilChanged;                // 0..1
        public static event Action<float> StaminaChanged;            // 0..1
        public static event Action<float> EchoCooldownChanged;       // 0..1, 1 = hazır
        public static event Action<int> StonesChanged;
        public static event Action<string, float> PromptChanged;     // yazı (boşsa gizle), basılı tutma oranı
        public static event Action<string> ObjectiveChanged;
        public static event Action<LampPost> LampLit;
        public static event Action<Vector3> EchoCalled;
        public static event Action<SubtitleSequence> SubtitleRequested;
        public static event Action<SubtitleLine> LineSpoken;         // altyazı ekrana gelirken
        public static event Action LineEnded;                         // sırada replik kalmadı
        public static event Action ProgressMade;                      // kapı açıldı, anahtar bulundu...
        public static event Action<LetterData> LetterFound;
        public static event Action<string> Toast;
        public static event Action<DangerLevel> DangerChanged;
        public static event Action ElifFound;
        public static event Action FloodStarted;
        public static event Action BeaconLit;

        public static void RaiseState(GameState s) => StateChanged?.Invoke(s);
        public static void RaiseHealth(float v, float max) => HealthChanged?.Invoke(v, max);
        public static void RaiseHurt(Vector3 from) => PlayerHurt?.Invoke(from);
        public static void RaiseDied() => PlayerDied?.Invoke();
        public static void RaiseOil(float v) => OilChanged?.Invoke(v);
        public static void RaiseStamina(float v) => StaminaChanged?.Invoke(v);
        public static void RaiseEchoCooldown(float v) => EchoCooldownChanged?.Invoke(v);
        public static void RaiseStones(int n) => StonesChanged?.Invoke(n);
        public static void RaisePrompt(string t, float hold) => PromptChanged?.Invoke(t, hold);
        public static void RaiseObjective(string t) => ObjectiveChanged?.Invoke(t);
        public static void RaiseLampLit(LampPost l) => LampLit?.Invoke(l);
        public static void RaiseEcho(Vector3 p) => EchoCalled?.Invoke(p);
        public static void RaiseSubtitle(SubtitleSequence s) { if (s != null) SubtitleRequested?.Invoke(s); }
        public static void RaiseLine(SubtitleLine l) => LineSpoken?.Invoke(l);
        public static void RaiseLineEnded() => LineEnded?.Invoke();
        public static void RaiseProgress() => ProgressMade?.Invoke();
        public static void RaiseLetter(LetterData l) => LetterFound?.Invoke(l);
        public static void RaiseToast(string t) => Toast?.Invoke(t);
        public static void RaiseDanger(DangerLevel d) => DangerChanged?.Invoke(d);
        public static void RaiseElifFound() => ElifFound?.Invoke();
        public static void RaiseFlood() => FloodStarted?.Invoke();
        public static void RaiseBeacon() => BeaconLit?.Invoke();

        // Unity 6 oynatma moduna girerken static alanları sıfırlamayabilir; eski dinleyiciler kalmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            StateChanged = null; HealthChanged = null; PlayerHurt = null; PlayerDied = null; OilChanged = null;
            StaminaChanged = null; EchoCooldownChanged = null; StonesChanged = null; PromptChanged = null;
            ObjectiveChanged = null; LampLit = null; EchoCalled = null; SubtitleRequested = null; LetterFound = null;
            Toast = null; LineSpoken = null; LineEnded = null; ProgressMade = null; DangerChanged = null; ElifFound = null; FloodStarted = null; BeaconLit = null;
        }
    }
}
