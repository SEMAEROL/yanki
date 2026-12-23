using UnityEngine;

namespace Yanki
{
    /// <summary>Köyde bulunan mektup ve hatıralar.</summary>
    [CreateAssetMenu(menuName = "Yanki/Mektup")]
    public class LetterData : ScriptableObject
    {
        public string title;
        public string origin;
        [TextArea(4, 12)] public string body;
        [Tooltip("Mektubu yazanın sesinden okunuşu")] public AudioClip voice;
    }
}
