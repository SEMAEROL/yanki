using System;
using UnityEngine;

namespace Yanki
{
    [Serializable]
    public struct SubtitleLine
    {
        public string speaker;
        [TextArea] public string text;
        [Tooltip("Ses dosyası yoksa ekranda kalma süresi")] public float seconds;
        public AudioClip voice;

        public float Duration => voice ? voice.length + 0.35f : seconds;
    }

    /// <summary>Art arda söylenecek replikler. Hikâye metni kodda değil, bu veri dosyalarında durur.</summary>
    [CreateAssetMenu(menuName = "Yanki/Altyazı dizisi")]
    public class SubtitleSequence : ScriptableObject
    {
        [Tooltip("Açıksa o an konuşanın sözünü keser (sel uyarısı gibi)")] public bool urgent;
        public SubtitleLine[] lines;

        public float Duration
        {
            get { float t = 0f; foreach (var l in lines) t += l.Duration; return t; }
        }
    }
}
