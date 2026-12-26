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
        AudioClip voice;                                 // okunan mektubun sesi
        float heard;                                     // kaçıncı saniyesinde kaldı
        public int Found => letters.Count;
        public int Total => total;

        void OnEnable() { GameEvents.LetterFound += OnFound; GameEvents.StateChanged += OnState; input.Journal += Toggle; }
        void OnDisable() { GameEvents.LetterFound -= OnFound; GameEvents.StateChanged -= OnState; input.Journal -= Toggle; }

        void OnState(GameState s) { if (s is not (GameState.Playing or GameState.Paused or GameState.Map)) Close(); else if (s != GameState.Playing) fade.Show(false); }

        void Close()
        {
            fade.Show(false);
            Hush();
        }

        void Hush()
        {
            reader.Stop();
            VoiceFloor.Release(reader);
            voice = null;
            heard = 0f;
        }

        // Söz boşalınca okur. Biri araya girerse susar, o bitirince kaldığı yerden sürdürür.
        void Update()
        {
            if (!voice || !GameManager.Instance.IsPlaying) return;
            if (reader.isPlaying) { heard = reader.time; return; }
            if (heard > voice.length - 0.4f) { voice = null; return; }
            if (DialogueDirector.Instance.Busy || !VoiceFloor.Allows(VoiceRank.Letter)) return;
            reader.clip = voice;
            reader.time = Mathf.Max(0f, heard - 0.5f);
            VoiceFloor.Take(reader, VoiceRank.Letter, voice.length - reader.time);
            reader.Play();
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
            Hush();
            voice = l.voice;
            fade.Show(true);
        }
    }
}
