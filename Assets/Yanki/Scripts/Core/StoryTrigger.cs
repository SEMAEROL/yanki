using UnityEngine;

namespace Yanki
{
    /// <summary>Oyuncu bu hacme ilk girdiğinde bir altyazı dizisi oynatır.</summary>
    [RequireComponent(typeof(Collider))]
    public class StoryTrigger : MonoBehaviour
    {
        [SerializeField] SubtitleSequence sequence;
        bool used;

        void OnTriggerEnter(Collider other)
        {
            if (used || !other.TryGetComponent<PlayerMotor>(out _)) return;
            used = true;
            GameEvents.RaiseSubtitle(sequence);
        }
    }
}
