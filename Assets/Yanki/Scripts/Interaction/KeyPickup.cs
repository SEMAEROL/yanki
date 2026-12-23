using UnityEngine;

namespace Yanki
{
    public class KeyPickup : Pickup
    {
        [SerializeField] string keyId;
        [SerializeField] string foundText;
        [SerializeField] SubtitleSequence foundLines;

        protected override bool Give(PlayerInteractor player)
        {
            player.Inventory.AddKey(keyId);
            GameEvents.RaiseToast(foundText);
            GameEvents.RaiseSubtitle(foundLines);
            return true;
        }
    }
}
