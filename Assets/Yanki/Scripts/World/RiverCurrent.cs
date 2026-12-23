using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Köyü ikiye bölen derenin akıntısı. Suya düşen oyuncuyu sürükler, bir can alır ve en son bastığı
    /// sağlam yere bırakır; böylece dere, köprü hatırlanana kadar gerçek bir engel olur ama oyunu kilitlemez.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RiverCurrent : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerHealth health;
        [SerializeField] RisingWater water;
        [SerializeField] float minDepth = 0.35f;
        [SerializeField] float struggleSeconds = 1.1f;
        [SerializeField] int damage = 1;
        [SerializeField] string toast = "Akıntı çok güçlü. Köprüden başka yol yok";
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip splash;

        BoxCollider zone;
        Vector3 safePoint;
        Quaternion safeRotation;
        float inWater, nextSample;

        void Awake()
        {
            zone = GetComponent<BoxCollider>();
            safePoint = motor.transform.position;
        }

        void Update()
        {
            if (!GameManager.Instance.IsPlaying || health.IsDead || RisingWater.Level > water.StartLevel + 0.4f) { inWater = 0f; return; }
            bool caught = motor.WaterDepth > minDepth && zone.bounds.Contains(motor.transform.position);
            if (!caught) { inWater = 0f; RememberGround(); return; }

            if (inWater <= 0f) audioSource.PlayOneShot(splash);
            inWater += Time.deltaTime;
            if (inWater < struggleSeconds) return;
            inWater = 0f;
            health.TakeHit(damage, transform.position);
            if (health.IsDead) return;
            motor.Teleport(safePoint, safeRotation);
            GameEvents.RaiseToast(toast);
        }

        // Kenardan bir adım geride kalması için yalnız yarım saniyede bir ve kuru zeminde kaydeder.
        void RememberGround()
        {
            if (Time.time < nextSample || !motor.Grounded || motor.WaterDepth > 0.05f) return;
            nextSample = Time.time + 0.5f;
            Vector3 p = motor.transform.position;
            if (Physics.CheckSphere(p + motor.transform.forward * 0.9f + Vector3.down * 0.2f, 0.45f, GameLayers.Walkable))
                (safePoint, safeRotation) = (p, motor.transform.rotation);
        }
    }
}
