using UnityEngine;

namespace Yanki
{
    /// <summary>Can, kısa dokunulmazlık, hatırada iyileşme ve boğulma.</summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] PlayerConfig config;

        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public float Breath { get; private set; } = 1f;

        PlayerMotor motor;
        float safeUntil, healTimer;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            Current = config.maxHealth;
        }

        void Start() => GameEvents.RaiseHealth(Current, config.maxHealth);

        public bool TakeHit(int damage, Vector3 from)
        {
            if (IsDead || Time.time < safeUntil || !GameManager.Instance.IsPlaying) return false;
            safeUntil = Time.time + config.invulnerableSeconds;
            healTimer = 0f;
            Current = Mathf.Max(0, Current - damage);
            motor.Knock(from, 5f);
            GameEvents.RaiseHurt(from);
            GameEvents.RaiseHealth(Current, config.maxHealth);
            if (IsDead) GameEvents.RaiseDied();
            return true;
        }

        void Update()
        {
            if (IsDead || !GameManager.Instance.IsPlaying) return;
            Heal();
            Drown();
        }

        void Heal()
        {
            if (Current >= config.maxHealth || !MemoryField.Instance.IsInMemory(transform.position)) return;
            healTimer += Time.deltaTime;
            if (healTimer < config.healSeconds) return;
            healTimer = 0f;
            Current++;
            GameEvents.RaiseHealth(Current, config.maxHealth);
        }

        void Drown()
        {
            bool under = motor.WaterDepth > config.drownDepth;
            Breath = Mathf.Clamp01(Breath + Time.deltaTime * (under ? -1f / config.breathSeconds : 0.5f));
            bool fell = transform.position.y < -25f;      // haritanın altına düşerse kayıt noktasına dönebilsin
            if (Breath > 0f && !fell) return;
            Current = 0;
            GameEvents.RaiseHealth(0, config.maxHealth);
            GameEvents.RaiseDied();
        }

        public void Revive()
        {
            Current = config.maxHealth;
            Breath = 1f;
            safeUntil = Time.time + 2f;
            GameEvents.RaiseHealth(Current, config.maxHealth);
        }
    }
}
