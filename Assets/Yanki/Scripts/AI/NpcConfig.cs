using UnityEngine;

namespace Yanki
{
    /// <summary>Bir NPC türünün bütün sayıları. Bekçi, Suskun ve Elif için ayrı birer dosya vardır.</summary>
    [CreateAssetMenu(menuName = "Yanki/NPC ayarları")]
    public class NpcConfig : ScriptableObject
    {
        [Header("Hız (m/sn)")]
        public float walkSpeed = 1.4f;
        public float investigateSpeed = 1.9f;
        public float chaseSpeed = 4.1f;
        [Header("Görme")]
        public float viewDistance = 17f;
        [Range(5f, 180f)] public float viewAngle = 95f;
        [Tooltip("Tam görüşte fark etme süresi (sn)")] public float detectSeconds = 1.1f;
        [Header("İşitme")]
        [Tooltip("Gürültü yarıçapını çarpar: 1.6 = çok keskin kulak")] public float hearing = 1f;
        [Header("Karar süreleri (sn)")]
        public float investigateSeconds = 4f;
        public float loseSightSeconds = 2.6f;
        public float searchSeconds = 14f;
        [Header("Saldırı")]
        public float attackRange = 1.5f;
        public float attackWindup = 0.45f;
        public float attackRecover = 1.3f;
        public int damage = 1;
        [Header("Haberleşme")]
        public float alertRadius = 26f;
        [Header("Yalnız Suskun")]
        [Tooltip("Bu kadar yakındaki oyuncuyu ses çıkmasa da sezer")] public float touchRadius = 1.6f;
        public float lightFearRadius = 5.5f;
        [Tooltip("Işığa bu kadar dayandıktan sonra yine de saldırır")] public float courageSeconds = 7f;
        public float wanderRadius = 11f;
    }
}
