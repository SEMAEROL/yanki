using System;
using UnityEngine;

namespace Yanki
{
    /// <summary>Sağ tuşla nişan al, bırakınca at. Taşın düştüğü yer gürültü çıkarır ve NPC'leri oraya çeker.</summary>
    public class StoneThrower : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] ThrownStone stonePrefab;
        [SerializeField] Transform hand;
        [SerializeField] Transform cameraTransform;
        [SerializeField] LineRenderer arc;
        [SerializeField] Transform landingMark;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip throwClip;

        public event Action Thrown;
        public bool Aiming { get; private set; }

        const int Points = 28;
        const float Step = 0.06f;
        readonly Vector3[] points = new Vector3[Points];
        PlayerInputReader input;
        PlayerInventory inventory;
        PlayerMotor motor;
        PlayerHealth health;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            inventory = GetComponent<PlayerInventory>();
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
        }

        void Update()
        {
            bool aim = input.AimHeld && inventory.Stones > 0 && !health.IsDead;
            if (Aiming && !aim && GameManager.Instance.IsPlaying && !health.IsDead) Throw();
            Aiming = aim;
            arc.enabled = aim;
            landingMark.gameObject.SetActive(aim);
            motor.FaceDirection = aim ? cameraTransform.forward : null;
            if (aim) DrawArc();
        }

        Vector3 LaunchVelocity() => (cameraTransform.forward + Vector3.up * 0.28f).normalized * config.throwSpeed;

        void Throw()
        {
            if (!inventory.UseStone()) return;
            var stone = Instantiate(stonePrefab, hand.position, UnityEngine.Random.rotation);
            stone.Launch(LaunchVelocity(), config.stoneNoise);
            audioSource.PlayOneShot(throwClip);
            Thrown?.Invoke();
        }

        void DrawArc()
        {
            Vector3 p = hand.position, v = LaunchVelocity();
            int count = Points;
            for (int i = 0; i < Points; i++)
            {
                points[i] = p;
                Vector3 next = p + v * Step + Physics.gravity * (0.5f * Step * Step);
                if (Physics.Linecast(p, next, out var hit, GameLayers.Walkable, QueryTriggerInteraction.Ignore))
                {
                    points[i] = hit.point;
                    count = i + 1;
                    landingMark.SetPositionAndRotation(hit.point + hit.normal * 0.03f, Quaternion.LookRotation(hit.normal));
                    break;
                }
                v += Physics.gravity * Step;
                p = next;
            }
            arc.positionCount = count;
            arc.SetPositions(points);
        }
    }
}
