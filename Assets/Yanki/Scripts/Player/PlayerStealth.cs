using UnityEngine;

namespace Yanki
{
    /// <summary>Oyuncunun ne kadar duyulduğunu ve görüldüğünü hesaplar; NPC'ler bunu okur.</summary>
    public class PlayerStealth : MonoBehaviour
    {
        public static PlayerStealth Instance { get; private set; }

        [SerializeField] PlayerConfig config;
        [SerializeField] Transform chest;
        [SerializeField] Transform head;

        PlayerMotor motor;
        PlayerHealth health;
        LanternController lantern;
        Footsteps steps;
        PlayerInventory inventory;

        public Vector3 ChestPosition => chest.position;
        public Vector3 HeadPosition => head.position;
        public PlayerMotor Motor => motor;
        public LanternController Lantern => lantern;
        public PlayerHealth Health => health;
        public PlayerInventory Inventory => inventory;
        public bool Targetable => !health.IsDead && GameManager.Instance.IsPlaying;

        /// <summary>Görüş menzilini çarpan: karanlıkta eğilirken 0.5, fener açıkken 1.7.</summary>
        public float Visibility
        {
            get
            {
                float v = motor.Crouching ? 0.5f : 1f;
                if (motor.Running) v += 0.2f;
                if (lantern.IsLit) v = Mathf.Max(v, 1f) + 0.7f;
                return v;
            }
        }

        void Awake()
        {
            Instance = this;
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
            lantern = GetComponent<LanternController>();
            steps = GetComponent<Footsteps>();
            inventory = GetComponent<PlayerInventory>();
        }

        void OnEnable() { steps.Stepped += OnStep; motor.Landed += OnLand; }
        void OnDisable() { steps.Stepped -= OnStep; motor.Landed -= OnLand; }

        void OnStep(SurfaceKind surface)
        {
            float radius = motor.Crouching ? config.crouchNoise : motor.Running ? config.runNoise : config.walkNoise;
            if (surface is SurfaceKind.Water) radius *= 1.4f;
            if (surface is SurfaceKind.Wood) radius *= 1.2f;
            NoiseSystem.Emit(transform.position, radius, NoiseKind.Footstep, this);
        }

        void OnLand(float speed) => NoiseSystem.Emit(transform.position, config.landNoise, NoiseKind.Footstep, this);
    }
}
