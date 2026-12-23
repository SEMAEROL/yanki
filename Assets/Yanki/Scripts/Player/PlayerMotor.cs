using System;
using UnityEngine;

namespace Yanki
{
    /// <summary>Kameraya göre yürüme, koşma, eğilme, zıplama ve yokuş. Yalnızca bedeni hareket ettirir.</summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] Transform cameraYaw;

        public event Action Jumped;
        public event Action<float> Landed;

        public Vector3 PlanarVelocity { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Crouching => input.Crouching;
        public bool Running { get; private set; }
        public float Stamina { get; private set; } = 1f;
        public float WaterDepth { get; private set; }
        /// <summary>Lamba yakarken veya seslenirken hareketi kısan çarpan.</summary>
        public float SpeedScale { get; set; } = 1f;
        /// <summary>Doluysa beden bu yöne döner (nişan alma).</summary>
        public Vector3? FaceDirection { get; set; }

        CharacterController body;
        PlayerInputReader input;
        PlayerHealth health;
        float lastGrounded, standHeight;
        bool exhausted;
        Vector3 groundNormal = Vector3.up, knock;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<PlayerHealth>();
            standHeight = body.height;
        }

        void OnEnable() => input.Jump += TryJump;
        void OnDisable() => input.Jump -= TryJump;

        void TryJump()
        {
            if (Time.time - lastGrounded > config.coyoteTime || health.IsDead || WaterDepth > 0.9f) return;
            if (Crouching) { input.StandUp(); return; }
            VerticalVelocity = Mathf.Sqrt(-2f * config.gravity * config.jumpHeight);
            lastGrounded = -1f;
            Grounded = false;
            Jumped?.Invoke();
        }

        void Update()
        {
            WaterDepth = RisingWater.DepthAt(transform.position);
            UpdateStamina();
            Vector3 wish = health.IsDead ? Vector3.zero : WishDirection();
            float speed = TargetSpeed() * SpeedScale * Mathf.Lerp(1f, 0.45f, WaterDepth / 1.2f);
            PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, wish * speed, config.acceleration * Time.deltaTime);
            Turn(wish);
            ApplyGravity();
            ResizeCapsule();
            Move();
        }

        Vector3 WishDirection()
        {
            Vector3 f = cameraYaw.forward; f.y = 0f;
            Vector3 r = cameraYaw.right; r.y = 0f;
            return Vector3.ClampMagnitude(f.normalized * input.Move.y + r.normalized * input.Move.x, 1f);
        }

        float TargetSpeed() => Crouching ? config.crouchSpeed : Running ? config.runSpeed : config.walkSpeed;

        void UpdateStamina()
        {
            bool wants = input.RunHeld && input.Move.sqrMagnitude > 0.1f && !Crouching && !input.AimHeld;
            Running = wants && !exhausted && WaterDepth < 0.8f;
            float before = Stamina;
            Stamina = Mathf.Clamp01(Stamina + Time.deltaTime * (Running ? -1f / config.staminaSeconds : 1f / config.staminaRecoverSeconds));
            if (Stamina <= 0f) exhausted = true;
            if (Stamina > 0.35f) exhausted = false;
            if (!Mathf.Approximately(before, Stamina)) GameEvents.RaiseStamina(Stamina);
        }

        void Turn(Vector3 wish)
        {
            Vector3 dir = FaceDirection ?? (PlanarVelocity.sqrMagnitude > 0.05f ? wish : Vector3.zero);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), config.turnSpeed * Time.deltaTime);
        }

        void ApplyGravity()
        {
            if (Grounded && VerticalVelocity < 0f) VerticalVelocity = -4f;   // yokuş aşağı zemine yapışık kal
            else VerticalVelocity += config.gravity * Time.deltaTime;
        }

        void Move()
        {
            Vector3 planar = PlanarVelocity + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 14f * Time.deltaTime);
            float slope = Vector3.Angle(groundNormal, Vector3.up);
            if (Grounded && slope > body.slopeLimit)   // çok dik yüzeyde kay
                planar += Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized * 3f;
            else if (Grounded && VerticalVelocity < 0f)
                planar = Vector3.ProjectOnPlane(planar, groundNormal);

            bool wasGrounded = Grounded;
            float fall = VerticalVelocity;
            groundNormal = Vector3.up;
            var flags = body.Move((planar + Vector3.up * VerticalVelocity) * Time.deltaTime);
            Grounded = (flags & CollisionFlags.Below) != 0;
            if ((flags & CollisionFlags.Above) != 0 && VerticalVelocity > 0f) VerticalVelocity = 0f;
            if (!Grounded) return;
            bool realFall = Time.time - lastGrounded > 0.3f;   // basamaktan inmek düşme sayılmaz
            lastGrounded = Time.time;
            if (!wasGrounded && realFall && fall < -3f) Landed?.Invoke(-fall);
        }

        void ResizeCapsule()
        {
            float target = Crouching ? standHeight * 0.62f : standHeight;
            if (target > body.height && Physics.SphereCast(transform.position + Vector3.up * 0.4f, 0.25f, Vector3.up, out _,
                    standHeight - 0.6f, GameLayers.Walkable, QueryTriggerInteraction.Ignore)) return;   // tavan alçak
            body.height = Mathf.MoveTowards(body.height, target, 4f * Time.deltaTime);
            body.center = Vector3.up * (body.height * 0.5f + body.skinWidth);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y > 0.2f) groundNormal = hit.normal;
            var rb = hit.rigidbody;
            if (rb && !rb.isKinematic && hit.moveDirection.y > -0.3f)
                rb.AddForceAtPosition(new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * config.pushForce, hit.point, ForceMode.Impulse);
        }

        public void Knock(Vector3 from, float strength)
        {
            Vector3 d = transform.position - from; d.y = 0f;
            knock = d.normalized * strength;
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            body.enabled = true;
            PlanarVelocity = knock = Vector3.zero;
            VerticalVelocity = 0f;
            lastGrounded = Time.time;
            Stamina = 1f;
            Physics.SyncTransforms();
        }
    }
}
