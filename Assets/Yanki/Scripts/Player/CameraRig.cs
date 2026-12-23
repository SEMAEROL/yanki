using Unity.Cinemachine;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Cinemachine'in takip ettiği hedefi fareyle döndürür. Duvara girmeyi CinemachineThirdPersonFollow'un
    /// engel çözücüsü önler; bu sınıf yalnızca açı, mesafe ve sarsıntıyı yönetir.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerInputReader input;
        [SerializeField] StoneThrower thrower;
        [SerializeField] CinemachineCamera cam;
        [SerializeField] CinemachineThirdPersonFollow follow;
        [SerializeField] CinemachineImpulseSource impulse;
        [SerializeField] float shoulderHeight = 1.5f;
        [SerializeField] float sensitivity = 0.09f;
        [SerializeField] Vector2 pitchLimits = new(-38f, 62f);
        [SerializeField] float distance = 2.7f, runDistance = 3.2f, aimDistance = 1.5f;
        [SerializeField] float fov = 52f, runFov = 58f, aimFov = 42f;

        public static float UserSensitivity = 1f;
        float yaw, pitch = 8f, height;

        void Start()
        {
            height = shoulderHeight;
            SnapBehindPlayer();
        }

        void OnEnable() => GameEvents.PlayerHurt += Shake;
        void OnDisable() => GameEvents.PlayerHurt -= Shake;

        void Shake(Vector3 from) => impulse.GenerateImpulse((motor.transform.position - from).normalized * 0.7f);

        public void SnapBehindPlayer() => yaw = motor.transform.eulerAngles.y;

        void LateUpdate()
        {
            Vector2 look = input.Look * (sensitivity * UserSensitivity * (thrower.Aiming ? 0.6f : 1f));
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, pitchLimits.x, pitchLimits.y);
            float k = 1f - Mathf.Exp(-7f * Time.deltaTime);
            height = Mathf.Lerp(height, motor.Crouching ? shoulderHeight * 0.68f : shoulderHeight, k);
            transform.SetPositionAndRotation(motor.transform.position + Vector3.up * height, Quaternion.Euler(pitch, yaw, 0f));

            float d = thrower.Aiming ? aimDistance : motor.Running ? runDistance : distance;
            float f = thrower.Aiming ? aimFov : motor.Running ? runFov : fov;
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, d, k);
            cam.Lens.FieldOfView = Mathf.Lerp(cam.Lens.FieldOfView, f, k);
        }
    }
}
