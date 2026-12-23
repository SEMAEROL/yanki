using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>Menteşeli kapı. Kilitliyse anahtar ister; açılırken gıcırdar ve bu ses duyulur.</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform hinge;
        [SerializeField] float openAngle = 105f;
        [SerializeField] float seconds = 1.4f;
        [SerializeField] string keyId = "";
        [SerializeField] string lockedText = "Kilitli";
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip openClip, lockedClip;
        [SerializeField] float noiseRadius = 9f;
        [Tooltip("Yalnız jeneratörle açılan kapılar için kapalı bırakılır")] [SerializeField] bool usable = true;

        public bool IsOpen { get; private set; }
        Quaternion closed;
        float t;

        public string Prompt => "Kapıyı aç";
        public float HoldSeconds => 0.35f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.2f;
        public bool CanInteract(PlayerInteractor player) => usable && !IsOpen;

        void Awake() => closed = hinge.localRotation;

        public void Interact(PlayerInteractor player)
        {
            if (!player.Inventory.HasKey(keyId))
            {
                audioSource.PlayOneShot(lockedClip);
                GameEvents.RaiseToast(lockedText);
                NoiseSystem.Emit(transform.position, 5f, NoiseKind.Door, player);
                return;
            }
            Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            audioSource.PlayOneShot(openClip);
            if (obstacle) obstacle.enabled = false;
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Door, this);
        }

        void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.deltaTime / seconds);
            hinge.localRotation = closed * Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, t), 0f);
        }
    }
}
