using UnityEngine;

namespace Yanki
{
    public class KeyPickup : Pickup
    {
        [SerializeField] string keyId;
        [SerializeField] string foundText;

        protected override bool Give(PlayerInteractor player)
        {
            player.Inventory.AddKey(keyId);
            GameEvents.RaiseToast(foundText);
            return true;
        }
    }
}
