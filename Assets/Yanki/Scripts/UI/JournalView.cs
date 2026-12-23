using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Bulunan mektubu ekrana getirir; Tab ile eskiler tekrar okunur.</summary>
    public class JournalView : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] UiFade fade;
        [SerializeField] TMP_Text title, origin, body, counter;
        [SerializeField] int total = 8;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip paper;
        [Tooltip("Mektupları yazanın sesiyle okur")] [SerializeField] AudioSource reader;

        readonly List<LetterData> letters = new();
        int index;
        AudioClip pending;
        public int Found => letters.Count;
        public int Total => total;

        void OnEnable() { GameEvents.LetterFound += OnFound; GameEvents.StateChanged += OnState; input.Journal += Toggle; }
        void OnDisable() { GameEvents.LetterFound -= OnFound; GameEvents.StateChanged -= OnState; input.Journal -= Toggle; }

        void OnState(GameState s) { if (s != GameState.Playing && s != GameState.Paused) Close(); else if (s == GameState.Paused) fade.Show(false); }

        void Close()
        {
            fade.Show(false);
            reader.Stop();
            pending = null;
        }

        // Hikâye konuşması bitmeden okumaya başlamaz.
        void Update()
        {
            if (!pending || DialogueDirector.Instance.Busy) return;
            reader.clip = pending;
            reader.Play();
            pending = null;
        }

        void OnFound(LetterData l)
        {
            letters.Add(l);
            Show(letters.Count - 1);
        }

        void Toggle()
        {
            if (!GameManager.Instance.IsPlaying) return;
            if (letters.Count == 0) { GameEvents.RaiseToast("Henüz mektup bulmadın"); return; }
            if (!fade.Visible) Show(letters.Count - 1);
            else if (index > 0) Show(index - 1);
            else Close();
        }

        void Show(int i)
        {
            index = i;
            var l = letters[i];
            title.text = l.title; origin.text = l.origin; body.text = l.body;
            counter.text = $"{i + 1} / {total}      Tab: {(i > 0 ? "önceki" : "kapat")}";
            audioSource.PlayOneShot(paper);
            reader.Stop();
            pending = l.voice;
            fade.Show(true);
        }
    }
}
