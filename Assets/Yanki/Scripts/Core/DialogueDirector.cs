using System.Collections.Generic;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Hikâye konuşmalarının sırası. Aynı anda tek kişi konuşur: replik sıraya girer, sesi konuşanın ağzından
    /// (<see cref="Speaker"/>) çalar, altyazı arayüzü de aynı anda haber alır.
    /// </summary>
    public class DialogueDirector : MonoBehaviour
    {
        public static DialogueDirector Instance { get; private set; }

        [Tooltip("Sahnede bedeni olmayan sesler (Defne'nin içinden geçenler, telsiz) buradan çalar")]
        [SerializeField] AudioSource narrator;
        [SerializeField] float forgetDistance = 26f;

        readonly List<SubtitleLine> queue = new();
        SubtitleLine current;
        AudioSource playing;
        float until;
        Vector3 askedAt;
        bool showing, gaveWay, urgent;
        GameState last;

        public bool Busy => showing || queue.Count > 0;

        void Awake() => Instance = this;
        void OnEnable() { GameEvents.SubtitleRequested += Add; GameEvents.StateChanged += OnState; }
        void OnDisable() { GameEvents.SubtitleRequested -= Add; GameEvents.StateChanged -= OnState; }

        void OnState(GameState s)
        {
            // Yenilince söz yarıda kesilir ama unutulmaz: Defne lambaya dönünce aynı cümleden sürer.
            if (s == GameState.GameOver && showing) { if (!gaveWay) queue.Insert(0, current); Silence(); }
            // Menüye dönünce ya da giriş atlanınca kalan sözler silinir.
            if (s == GameState.Menu || (s == GameState.Playing && last == GameState.Intro)) Clear();
            last = s;
        }

        void Add(SubtitleSequence s)
        {
            Vector3 here = PlayerStealth.Instance.transform.position;
            if (s.urgent) Clear();
            else if (Vector3.Distance(here, askedAt) > forgetDistance) queue.Clear();     // geride bırakılan konuşma yeni olanı bekletmez
            askedAt = here;
            urgent = s.urgent;
            queue.AddRange(s.lines);
        }

        void Clear()
        {
            queue.Clear();
            Silence();
        }

        void Silence()
        {
            until = 0f;
            if (playing) { playing.Stop(); VoiceFloor.Release(playing); }
            if (showing) GameEvents.RaiseLineEnded();
            showing = false;
        }

        void Update()
        {
            if (Time.time < until || last is GameState.GameOver or GameState.Menu) return;
            if (queue.Count == 0)
            {
                if (showing) GameEvents.RaiseLineEnded();
                showing = false;
                return;
            }
            // Konuşan biri varsa sözünü bitirmesi beklenir; yalnız acil haber beklemez.
            var rank = urgent ? VoiceRank.Urgent : VoiceRank.Story;
            if (!VoiceFloor.Allows(rank)) return;
            // Bir bekçi bağıracaksa ya da bir köylü yalvarıyorsa anlatan susar; her aralıkta en çok bir kişi konuşur.
            if (showing && !gaveWay && !urgent && GameManager.Instance.IsPlaying)
            {
                gaveWay = true;
                if (Barks.SpeakBetweenLines()) { GameEvents.RaiseLineEnded(); return; }
            }
            gaveWay = false;
            var line = current = queue[0];
            queue.RemoveAt(0);
            showing = true;
            until = Time.time + line.Duration;
            var who = Speaker.Find(line.speaker);
            playing = who ? who.Source : narrator;
            VoiceFloor.Take(playing, rank, line.Duration - 0.2f);
            if (who) who.Say(line.voice, true, !GameManager.Instance.IsPlaying); else Narrate(line.voice);
            GameEvents.RaiseLine(line);
        }

        void Narrate(AudioClip clip)
        {
            narrator.Stop();
            narrator.clip = clip;
            if (clip) narrator.Play();
        }
    }
}
