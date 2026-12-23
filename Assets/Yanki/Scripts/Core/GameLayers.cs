using UnityEngine;

namespace Yanki
{
    /// <summary>Katman (layer) numaralarını tek yerde toplar; kodun geri kalanı isimle erişir.</summary>
    public static class GameLayers
    {
        public const int Ground = 6;
        public const int World = 7;
        public const int Player = 8;
        public const int Npc = 9;
        public const int Interactable = 10;
        public const int Past = 11;

        /// <summary>Görüşü ve sesi kesen katmanlar.</summary>
        public static readonly LayerMask Occluders = (1 << 0) | (1 << Ground) | (1 << World);
        public static readonly LayerMask Walkable = (1 << 0) | (1 << Ground) | (1 << World);
    }
}
