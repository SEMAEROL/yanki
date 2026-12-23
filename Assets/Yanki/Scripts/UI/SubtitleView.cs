using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Altyazı kuyruğu.</summary>
    public class SubtitleView : MonoBehaviour
    {
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text speaker, line;
        readonly Queue<SubtitleLine> queue = new();
        float until;

        void OnEnable() { GameEvents.SubtitleRequested += Add; GameEvents.StateChanged += OnState; }
        void OnDisable() { GameEvents.SubtitleRequested -= Add; GameEvents.StateChanged -= OnState; }

        void OnState(GameState s)
        {
            if (s is not (GameState.Menu or GameState.GameOver)) return;
            queue.Clear();
            until = 0f;
        }

        void Add(SubtitleSequence s)
        {
            // Yeni sahne eskisinin bekleyen satırlarını atlar; ekrandaki satır yine de okunacak kadar kalır.
            if (queue.Count > 0) queue.Clear();
            until = Mathf.Min(until, Time.time + 1.6f);
            foreach (var l in s.lines) queue.Enqueue(l);
        }

        void Update()
        {
            if (Time.time < until) return;
            if (queue.Count == 0) { fade.Show(false); return; }
            var next = queue.Dequeue();
            speaker.text = next.speaker;
            line.text = next.text;
            until = Time.time + next.seconds;
            fade.Show(true);
        }
    }
}
