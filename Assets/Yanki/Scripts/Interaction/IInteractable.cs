using UnityEngine;

namespace Yanki
{
    /// <summary>Oyuncunun E ile kullanabildiği her şeyin ortak sözleşmesi.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        float HoldSeconds { get; }
        Vector3 PromptPoint { get; }
        bool CanInteract(PlayerInteractor player);
        void Interact(PlayerInteractor player);
    }
}
