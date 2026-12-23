using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>
    /// Bedeni sürer: yürüyüş karışımı (blend tree) NavMeshAgent'ın GERÇEK hızını izler, böylece ayak kaymaz.
    /// Uzanma, yüzünü kapama ve bakış ise ters kinematikle (IK) eklenir.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class NpcAnimator : MonoBehaviour
    {
        [SerializeField] NavMeshAgent agent;
        [SerializeField] float lookWeight = 0.7f;
        [SerializeField] bool lanternArm;                    // bekçi: sağ el el fenerini tutar
        [SerializeField] Transform flashlight;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int LocomotionId = Animator.StringToHash("Locomotion");

        public Vector3? LookAt { get; set; }
        /// <summary>Eller bu noktaya uzanır (yakalama).</summary>
        public Vector3? ReachFor { get; set; }
        /// <summary>Sağ kol bu yönü gösterir.</summary>
        public Vector3? PointAt { get; set; }
        /// <summary>Işıktan korunmak için kollarla yüzü kapatır.</summary>
        public bool ShieldFace { get; set; }
        public Animator Animator { get; private set; }

        float look, reach, shield, point, speed;
        Vector3 lookPoint, reachPoint, pointDirection;
        bool inAction;

        void Awake() => Animator = GetComponent<Animator>();

        void Update()
        {
            speed = Mathf.Lerp(speed, agent.velocity.magnitude, 1f - Mathf.Exp(-10f * Time.deltaTime));
            Animator.SetFloat(SpeedId, speed);
            if (inAction && speed > 0.35f) StopAction();
            look = Mathf.MoveTowards(look, LookAt.HasValue ? lookWeight : 0f, Time.deltaTime * 2f);
            reach = Mathf.MoveTowards(reach, ReachFor.HasValue ? 1f : 0f, Time.deltaTime * 5f);
            shield = Mathf.MoveTowards(shield, ShieldFace ? 1f : 0f, Time.deltaTime * 4f);
            point = Mathf.MoveTowards(point, PointAt.HasValue ? 1f : 0f, Time.deltaTime * 1.8f);
            if (PointAt.HasValue) pointDirection = (PointAt.Value - transform.position - Vector3.up * 1.3f).normalized;
            if (LookAt.HasValue) lookPoint = Vector3.Lerp(lookPoint, LookAt.Value, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (ReachFor.HasValue) reachPoint = ReachFor.Value;
        }

        /// <summary>Animator'daki bir eylem durumuna yumuşak geçiş (Talk, Radio, LookAround, Crouch, Wave...).</summary>
        public void PlayAction(string state, float fade = 0.35f)
        {
            Animator.CrossFadeInFixedTime(state, fade);
            inAction = true;
        }

        public void StopAction(float fade = 0.3f)
        {
            if (!inAction) return;
            inAction = false;
            Animator.CrossFadeInFixedTime(LocomotionId, fade);
        }

        void OnAnimatorIK(int layer)
        {
            Animator.SetLookAtWeight(look, 0.25f, 0.9f, 0f, 0.6f);
            Animator.SetLookAtPosition(lookPoint);
            Transform head = Animator.GetBoneTransform(HumanBodyBones.Head);
            for (int side = 0; side < 2; side++)
            {
                var goal = side == 0 ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
                float sign = side == 0 ? -1f : 1f;
                Vector3 target = reachPoint + transform.right * (0.16f * sign);
                float w = reach * 0.85f;
                if (shield > reach)
                {
                    target = head.position + transform.forward * 0.27f + transform.right * (0.10f * sign) + Vector3.up * (0.04f * sign);
                    w = shield * 0.9f;
                }
                else if (point > reach && side == 1)
                {
                    Vector3 shoulder = Animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
                    target = shoulder + pointDirection * 0.62f;
                    w = Mathf.SmoothStep(0f, 1f, point);
                }
                else if (lanternArm && side == 1 && !inAction && reach < 0.1f)
                {
                    target = transform.position + transform.forward * 0.42f + transform.right * 0.24f + Vector3.up * 1.16f;
                    w = 0.75f;
                }
                Animator.SetIKPositionWeight(goal, w);
                Animator.SetIKPosition(goal, target);
            }
        }

        void LateUpdate()
        {
            if (!flashlight) return;
            // El feneri kemikle birlikte gelir ama ışığı bakılan yere çevrilir; yürürken titremez.
            Vector3 aim = LookAt.HasValue ? lookPoint - flashlight.position
                                          : transform.forward * 6f + transform.right * Mathf.Sin(Time.time * 0.8f) * 1.6f + Vector3.down * 0.9f;
            flashlight.rotation = Quaternion.Slerp(flashlight.rotation, Quaternion.LookRotation(aim), 1f - Mathf.Exp(-7f * Time.deltaTime));
        }
    }
}
