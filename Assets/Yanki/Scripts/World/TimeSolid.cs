using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>
    /// Zamana bağlı katılık. "Şimdi" nesnesi (moloz) hatıra alanında kaybolur, "Geçmiş" nesnesi (sağlam köprü)
    /// ise yalnızca hatıra alanında üstüne basılabilir hale gelir. NavMesh engeli NPC yollarını da buna uydurur.
    /// </summary>
    public class TimeSolid : MonoBehaviour
    {
        public enum Era { Now, Past }

        [SerializeField] Era era = Era.Now;
        [SerializeField] Collider[] solids;
        [SerializeField] NavMeshObstacle blocker;   // yol kapalıyken NavMesh'i oyar
        [SerializeField] Transform probe;

        public bool PathOpen { get; private set; }

        void Start() => Apply(false);

        void Update()
        {
            bool open = MemoryField.Instance.IsInMemory(probe ? probe.position : transform.position, 0.5f);
            if (open != PathOpen) Apply(open);
        }

        void Apply(bool open)
        {
            PathOpen = open;
            if (blocker) blocker.enabled = !open;
            foreach (var c in solids) c.enabled = era == Era.Past ? open : !open;
        }
    }
}
