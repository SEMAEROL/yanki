using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Defne'nin bedeni: hız karışımı gerçek hareketten beslenir. Eğilme, fener tutma, seslenme ve lamba yakma
    /// hareketleri ters kinematikle (IK) eklenir.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] LanternController lantern;
        [SerializeField] EchoCaller echo;
        [SerializeField] StoneThrower thrower;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] PlayerHealth health;
        [SerializeField] Transform lanternModel;
        [SerializeField] Transform cameraTransform;
        [SerializeField] float crouchDrop = 0.36f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        Animator animator;
        float speed, crouch, hold, call, reach, aim, hurt, fall, throwTime = 9f, callUntil;

        void Awake() => animator = GetComponent<Animator>();

        void OnEnable()
        {
            echo.Called += OnCalled;
            thrower.Thrown += OnThrown;
            GameEvents.PlayerHurt += OnHurt;
        }

        void OnDisable()
        {
            echo.Called -= OnCalled;
            thrower.Thrown -= OnThrown;
            GameEvents.PlayerHurt -= OnHurt;
        }

        void OnCalled() => callUntil = Time.time + 1.5f;
        void OnThrown() => throwTime = 0f;
        void OnHurt(Vector3 from) => hurt = 1f;

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 v = motor.PlanarVelocity;
            speed = Mathf.Lerp(speed, v.magnitude, 1f - Mathf.Exp(-12f * dt));
            animator.SetFloat(SpeedId, speed);
            animator.SetBool(GroundedId, motor.Grounded);
            crouch = Mathf.MoveTowards(crouch, motor.Crouching ? 1f : 0f, dt * 4f);
            hold = Mathf.MoveTowards(hold, lantern.IsLit ? 1f : 0f, dt * 4f);
            call = Mathf.MoveTowards(call, Time.time < callUntil ? 1f : 0f, dt * 5f);
            reach = Mathf.MoveTowards(reach, interactor.Busy ? 1f : 0f, dt * 4f);
            aim = Mathf.MoveTowards(aim, thrower.Aiming ? 1f : 0f, dt * 6f);
            hurt = Mathf.MoveTowards(hurt, 0f, dt * 2.2f);
            fall = Mathf.MoveTowards(fall, health.IsDead ? 1f : 0f, dt * (health.IsDead ? 0.9f : 9f));
            throwTime += dt;
        }

        void OnAnimatorIK(int layer)
        {
            Body();
            Feet();
            Hands();
            animator.SetLookAtWeight(0.55f * (1f - fall), 0.15f, 0.8f, 0f, 0.6f);
            animator.SetLookAtPosition(cameraTransform.position + cameraTransform.forward * 12f);
        }

        // Kalçayı aşağı alır, gövdeyi öne eğer; ayaklar yerde kaldığı için dizler doğal bükülür.
        void Body()
        {
            float down = crouchDrop * Mathf.SmoothStep(0f, 1f, crouch) + 0.62f * Mathf.SmoothStep(0f, 1f, fall) + 0.08f * hurt;
            animator.bodyPosition += Vector3.down * down - transform.forward * (0.08f * crouch);
            float lean = 26f * crouch + 34f * fall + 12f * hurt + Mathf.Clamp(speed - 2.5f, 0f, 2.5f) * 1.5f;
            animator.bodyRotation = Quaternion.AngleAxis(lean, transform.right) * animator.bodyRotation;
        }

        void Feet()
        {
            float w = Mathf.Max(crouch, fall) * 0.95f;
            for (int i = 0; i < 2; i++)
            {
                var goal = i == 0 ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                Vector3 foot = animator.GetIKPosition(goal);
                float still = 1f - Mathf.Clamp01(speed / 0.6f);
                Vector3 p = foot;
                float weight = w;
                // Dururken ayaklar eğimli zemine oturur.
                if (still > 0f && motor.Grounded && Physics.Raycast(foot + Vector3.up * 0.5f, Vector3.down, out var hit, 0.9f, GameLayers.Walkable, QueryTriggerInteraction.Ignore))
                {
                    p.y = Mathf.Max(foot.y, hit.point.y + (foot.y - transform.position.y));
                    weight = Mathf.Max(weight, still);
                }
                animator.SetIKPositionWeight(goal, weight);
                animator.SetIKPosition(goal, p);
            }
        }

        void Hands()
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 fwd = transform.forward, right = transform.right;
            float low = crouchDrop * crouch;
            // Sol el: fener
            Vector3 lanternHand = transform.position + fwd * 0.40f - right * 0.27f + Vector3.up * (1.18f - low + Mathf.Sin(Time.time * 2f) * 0.01f);
            Vector3 left = lanternHand; float leftW = hold * 0.9f;
            Vector3 mouth = head.position + fwd * 0.13f + Vector3.up * 0.02f;
            if (call > 0.01f) { left = Vector3.Lerp(lanternHand, mouth - right * 0.07f, call * (1f - hold)); leftW = Mathf.Max(leftW, call); }
            // Sağ el: seslenme, lambaya uzanma, taş atma
            Vector3 rightHand = mouth + right * 0.07f; float rightW = call;
            if (reach > 0.01f && interactor.Current != null)
            {
                Vector3 to = Vector3.ClampMagnitude(interactor.Current.PromptPoint - (head.position + Vector3.down * 0.25f), 0.55f);
                rightHand = head.position + Vector3.down * 0.25f + to; rightW = reach * 0.9f;
            }
            if (aim > 0.01f) { rightHand = head.position - fwd * 0.10f + right * 0.30f + Vector3.up * 0.12f; rightW = aim; }
            if (throwTime < 0.35f) { rightHand = head.position + fwd * Mathf.Lerp(0.1f, 0.6f, throwTime / 0.2f) + right * 0.15f; rightW = 1f - throwTime / 0.35f; }
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, leftW * (1f - fall));
            animator.SetIKPosition(AvatarIKGoal.LeftHand, left);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, rightW * (1f - fall));
            animator.SetIKPosition(AvatarIKGoal.RightHand, rightHand);
        }

        // Fener elde asılı durur: kemik nasıl dönerse dönsün hep yere dik sallanır.
        void LateUpdate()
        {
            float sway = Mathf.Sin(Time.time * 5.2f) * Mathf.Clamp01(speed / 3f) * 9f;
            lanternModel.rotation = Quaternion.LookRotation(transform.forward) * Quaternion.Euler(sway, 0f, sway * 0.6f);
        }
    }
}
