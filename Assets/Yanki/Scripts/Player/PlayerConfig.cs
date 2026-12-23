using UnityEngine;

namespace Yanki
{
    /// <summary>Oyuncunun bütün ayarları. Kod değiştirmeden Inspector'dan denge yapılır.</summary>
    [CreateAssetMenu(menuName = "Yanki/Oyuncu ayarları")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Hareket (m/sn)")]
        public float walkSpeed = 1.9f;
        public float runSpeed = 4.6f;
        public float crouchSpeed = 1.05f;
        public float acceleration = 11f;
        public float turnSpeed = 620f;
        public float jumpHeight = 0.85f;
        public float gravity = -19f;
        [Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre")] public float coyoteTime = 0.12f;
        public float pushForce = 2.2f;
        [Header("Dayanıklılık (saniye)")]
        public float staminaSeconds = 8f;
        public float staminaRecoverSeconds = 6f;
        [Header("Can")]
        public int maxHealth = 3;
        public float invulnerableSeconds = 1.6f;
        [Tooltip("Lambanın hatırasında bir canın geri gelme süresi")] public float healSeconds = 4f;
        [Tooltip("Su bu derinliği geçince nefes azalır")] public float drownDepth = 1.45f;
        public float breathSeconds = 7f;
        [Header("Ayak sesi menzili (metre)")]
        public float walkNoise = 6.5f;
        public float runNoise = 15f;
        public float crouchNoise = 1.6f;
        public float landNoise = 9f;
        [Header("Fener")]
        public float oilSeconds = 150f;
        public float oilPerCan = 0.5f;
        [Header("Seslenme")]
        public float echoRadius = 34f;
        public float echoNoise = 24f;
        public float echoCooldown = 9f;
        [Header("Taş")]
        public int maxStones = 6;
        public float throwSpeed = 13f;
        public float stoneNoise = 16f;
    }
}
