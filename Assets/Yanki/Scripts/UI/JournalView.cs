using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Yanki
{
    /// <summary>Bulunan mektubu ekrana getirir; Tab ile eskiler tekrar okunur, sağ ve sol okla aralarında gezilir.
    /// Kapatmak için E, Tab ya da Esc yeter; Esc'i MenuController iletir.</summary>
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
        bool open;                                       // duraklatınca kâğıt çekilir ama mektup açık sayılır
        float shownAt;
        AudioClip voice;                                 // okunan mektubun sesi
        float heard;                                     // kaçıncı saniyesinde kaldı
        public int Found => letters.Count;
        public int Total => total;
        public bool Open => open;

        void OnEnable() { GameEvents.LetterFound += OnFound; GameEvents.StateChanged += OnState; input.Journal += Toggle; input.Interacted += OnInteract; input.Page += Turn; }
        void OnDisable() { GameEvents.LetterFound -= OnFound; GameEvents.StateChanged -= OnState; input.Journal -= Toggle; input.Interacted -= OnInteract; input.Page -= Turn; }

        void OnState(GameState s)
        {
            if (s is not (GameState.Playing or GameState.Paused or GameState.Map)) Close();
            else fade.Show(open && s == GameState.Playing);
        }

        // Mektubu yerden aldıran E basışı onu hemen kapatmasın.
        void OnInteract() { if (open && Time.unscaledTime > shownAt + 0.4f) Close(); }

        void Turn(int step)
        {
            int to = index + step;
            if (open && GameManager.Instance.IsPlaying && to >= 0 && to < letters.Count) Show(to);
        }

        public void Close()
        {
            open = false;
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
            if (open) Close(); else Show(letters.Count - 1);
        }

        void Show(int i)
        {
            index = i;
            var l = letters[i];
            title.text = l.title; origin.text = l.origin; body.text = l.body;
            counter.text = "<color=#8A2F12>E</color> ya da <color=#8A2F12>Esc</color>  kapat" + (letters.Count > 1 ? $"\n<color=#8A2F12>←  →</color>  öteki mektuplar   {i + 1} / {letters.Count}" : "");
            open = true;
            shownAt = Time.unscaledTime;
            audioSource.PlayOneShot(paper);
            Hush();
            voice = l.voice;
            fade.Show(true);
        }
    }
}
