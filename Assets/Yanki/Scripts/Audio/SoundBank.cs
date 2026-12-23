using UnityEngine;

namespace Yanki
{
    /// <summary>Adım sesleri: her zemin için birkaç çeşit, aynısı arka arkaya çalmaz.</summary>
    [CreateAssetMenu(menuName = "Yanki/Ses bankası")]
    public class SoundBank : ScriptableObject
    {
        public AudioClip[] mud, wood, stone, water;
        int last;

        public AudioClip Step(SurfaceKind kind)
        {
            var set = kind switch
            {
                SurfaceKind.Wood => wood,
                SurfaceKind.Stone => stone,
                SurfaceKind.Water => water,
                _ => mud
            };
            last = (last + Random.Range(1, set.Length)) % set.Length;
            return set[last];
        }
    }
}
