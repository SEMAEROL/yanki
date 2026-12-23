using System.Collections.Generic;
using UnityEngine;

namespace Yanki
{
    /// <summary>Taşlar, anahtarlar ve mektuplar.</summary>
    public class PlayerInventory : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] int startStones = 2;

        readonly HashSet<string> keys = new();
        public List<LetterData> Letters { get; } = new();
        public int Stones { get; private set; }

        void Start()
        {
            Stones = startStones;
            GameEvents.RaiseStones(Stones);
        }

        public bool AddStone()
        {
            if (Stones >= config.maxStones) return false;
            GameEvents.RaiseStones(++Stones);
            return true;
        }

        public bool UseStone()
        {
            if (Stones <= 0) return false;
            GameEvents.RaiseStones(--Stones);
            return true;
        }

        public void AddKey(string id)
        {
            keys.Add(id);
            GameEvents.RaiseProgress();
        }

        public bool HasKey(string id) => string.IsNullOrEmpty(id) || keys.Contains(id);

        public void AddLetter(LetterData letter)
        {
            Letters.Add(letter);
            GameEvents.RaiseLetter(letter);
        }
    }
}
