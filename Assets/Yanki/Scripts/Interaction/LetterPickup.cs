using UnityEngine;

namespace Yanki
{
    public class LetterPickup : Pickup
    {
        [SerializeField] LetterData letter;

        protected override bool Give(PlayerInteractor player)
        {
            player.Inventory.AddLetter(letter);
            return true;
        }
    }
}
