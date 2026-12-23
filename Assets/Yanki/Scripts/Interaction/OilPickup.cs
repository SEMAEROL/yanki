namespace Yanki
{
    public class OilPickup : Pickup
    {
        protected override bool Give(PlayerInteractor player)
        {
            if (player.Lantern.Refill()) return true;
            GameEvents.RaiseToast("Fener zaten dolu");
            return false;
        }
    }
}
