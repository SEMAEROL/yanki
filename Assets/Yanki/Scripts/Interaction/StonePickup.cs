namespace Yanki
{
    public class StonePickup : Pickup
    {
        protected override bool Give(PlayerInteractor player)
        {
            if (player.Inventory.AddStone()) return true;
            GameEvents.RaiseToast("Daha fazla taş taşıyamazsın");
            return false;
        }
    }
}
