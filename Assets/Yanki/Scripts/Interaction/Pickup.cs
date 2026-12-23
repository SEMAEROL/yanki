using UnityEngine;

namespace Yanki
{
    /// <summary>Yerden alınan her şeyin ortak davranışı; ne kazandırdığını alt sınıf söyler.</summary>
    public abstract class Pickup : MonoBehaviour, IInteractable
    {
        [SerializeField] protected string label = "Al";
        [SerializeField] AudioClip clip;

        public string Prompt => label;
        public float HoldSeconds => 0.15f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 0.25f;
        public virtual bool CanInteract(PlayerInteractor player) => true;

        public void Interact(PlayerInteractor player)
        {
            if (!Give(player)) return;
            if (clip) AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
            Destroy(gameObject);
        }

        protected abstract bool Give(PlayerInteractor player);
    }
}
