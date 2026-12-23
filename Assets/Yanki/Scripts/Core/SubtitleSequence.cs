using System;
using UnityEngine;

namespace Yanki
{
    [Serializable]
    public struct SubtitleLine
    {
        public string speaker;
        [TextArea] public string text;
        public float seconds;
    }

    /// <summary>Art arda gösterilecek altyazılar. Hikâye metni kodda değil, bu veri dosyalarında durur.</summary>
    [CreateAssetMenu(menuName = "Yanki/Altyazı dizisi")]
    public class SubtitleSequence : ScriptableObject
    {
        public SubtitleLine[] lines;
    }
}
