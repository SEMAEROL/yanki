using UnityEngine;

namespace Yanki
{
    /// <summary>Rıza Kaptan: konuşulunca ipucu verir, Defne yaklaşınca ona döner.</summary>
    public class Boatman : MonoBehaviour, IInteractable
    {
        [SerializeField] SubtitleSequence[] talks;
        [SerializeField] Animator animator;
        int next;
        float busyUntil;

        public string Prompt => "Rıza Kaptan ile konuş";
        public float HoldSeconds => 0.2f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.4f;
        public bool CanInteract(PlayerInteractor player) => Time.time > busyUntil;

        public void Interact(PlayerInteractor player)
        {
            busyUntil = Time.time + 6f;
            GameEvents.RaiseSubtitle(talks[next]);
            next = Mathf.Min(next + 1, talks.Length - 1);
            animator.CrossFadeInFixedTime("Talk", 0.4f);
        }

        void OnAnimatorIK(int layer)
        {
            var player = PlayerStealth.Instance;
            bool near = player && Vector3.Distance(player.transform.position, transform.position) < 7f;
            animator.SetLookAtWeight(near ? 0.8f : 0f, 0.3f, 0.9f);
            if (near) animator.SetLookAtPosition(player.HeadPosition);
        }
    }
}
