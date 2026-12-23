using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Kare hızı ölçümü. Oyun "YANKI.exe -benchmark" ile açılırsa köyü kendi kendine gezer, her durağın
    /// kare sürelerini (ve birer ekran görüntüsünü) kayıt klasörüne yazar, sonra kapanır. Normal oyunda hiçbir şey yapmaz.
    /// </summary>
    public class Benchmark : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] CameraRig rig;
        [SerializeField] PlayerInteractor player;
        [SerializeField] ObjectiveDirector objectives;
        [SerializeField] float secondsPerView = 1.5f;

        public static bool Running { get; private set; }

        readonly StringBuilder report = new();
        readonly List<float> frames = new();

        void Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("-benchmark")) { enabled = false; return; }
            Running = true;
            QualitySettings.vSyncCount = 0;
            StartCoroutine(Run());
        }

        void Update() => frames.Add(Time.unscaledDeltaTime * 1000f);

        IEnumerator Run()
        {
            report.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | {Screen.width}x{Screen.height}");
            yield return new WaitForSeconds(4f);
            yield return Measure("Ana menu", 4f);
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(1f);
            GameManager.Instance.SkipIntro();
            var start = NpcBrain.All.ToDictionary(n => n, n => n.transform.position);
            foreach (var step in objectives.Steps)
            {
                yield return Tour(step.lamp, "gece");
                frames.Clear();
                step.lamp.Interact(player);
                yield return new WaitForSeconds(4f);
                Write(step.lamp.DisplayName + " yanarken");
                yield return Tour(step.lamp, "1971");
            }
            int bound = start.Keys.Count(n => n.Agent.isOnNavMesh);
            int moved = start.Count(p => Vector3.Distance(p.Key.transform.position, p.Value) > 1f);
            int stuck = start.Keys.Sum(n => n.GetComponent<StuckRecovery>().Recoveries);
            report.AppendLine($"NPC: {start.Count} toplam, {bound} NavMesh üzerinde, {moved} yer değiştirdi, {stuck} takılma kurtarması, {GameManager.Instance.Deaths} yenilgi");
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "benchmark.txt"), report.ToString());
            Debug.Log(report.ToString());
            Application.Quit();
        }

        // Lambanın yanında dört yöne bakar.
        IEnumerator Tour(LampPost lamp, string when)
        {
            frames.Clear();
            for (int i = 0; i < 4; i++)
            {
                if (GameManager.Instance.State == GameState.GameOver) GameManager.Instance.ContinueFromCheckpoint();
                motor.Teleport(lamp.RespawnPoint.position, Quaternion.Euler(0f, i * 90f, 0f));
                rig.SnapBehindPlayer();
                yield return new WaitForSeconds(secondsPerView);
            }
            Write($"{lamp.DisplayName} {when}");
            yield return Photo($"{lamp.DisplayName} {when}");
        }

        IEnumerator Measure(string title, float seconds)
        {
            frames.Clear();
            yield return new WaitForSeconds(seconds);
            Write(title);
            yield return Photo(title);
        }

        // Ölçüm bittikten sonra ekran görüntüsü; dosya yazma süresi sonuca karışmaz.
        static IEnumerator Photo(string title)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath, title + ".png"));
            yield return new WaitForSeconds(0.5f);
        }

        // Ortalama, en yavaş yüzde birin ortalaması ve en uzun tek kare.
        void Write(string title)
        {
            if (frames.Count == 0) return;
            var sorted = frames.OrderByDescending(f => f).ToList();
            float average = 1000f / frames.Average();
            float low = 1000f / sorted.Take(Mathf.Max(1, sorted.Count / 100)).Average();
            report.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-32} ort {1,5:0} fps | %1 {2,5:0} fps | en uzun kare {3,6:0.0} ms", title, average, low, sorted[0]));
            frames.Clear();
        }
    }
}
