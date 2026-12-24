using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>Menteşeli kapı. Kilitliyse anahtar ister; açılırken gıcırdar ve bu ses duyulur.</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform hinge;
        [Tooltip("Çift kanatlı kapının ikinci menteşesi (isteğe bağlı)")] [SerializeField] Transform secondHinge;
        [SerializeField] float openAngle = 105f;
        [SerializeField] float seconds = 1.4f;
        [SerializeField] string keyId = "";
        [SerializeField] string lockedText = "Kilitli";
        [Tooltip("Kapalıyken geçidi keser")] [SerializeField] NavMeshObstacle obstacle;
        [Tooltip("Açık kanatlar: yol bulma içlerinden geçmesin")] [SerializeField] NavMeshObstacle[] leaves;
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip openClip, lockedClip;
        [SerializeField] float noiseRadius = 9f;
        [Tooltip("Elektrikli kapıyı oyuncu açamaz; denerse kilitli olduğunu öğrenir, jeneratör açar")] [SerializeField] bool electric;
        [SerializeField] SubtitleSequence lockedLines;
        [Tooltip("Kilitliyken kırmızı, açılınca yeşil yanan lamba (isteğe bağlı)")] [SerializeField] Renderer statusLamp;
        [SerializeField] Light statusLight;

        public bool IsOpen { get; private set; }
        Quaternion closed, secondClosed;
        float t, nextComment;

        public bool IsLockedFor(PlayerInventory bag) => !IsOpen && (electric || !bag.HasKey(keyId));

        public string Prompt => "Kapıyı aç";
        public float HoldSeconds => 0.35f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 1.2f;
        public bool CanInteract(PlayerInteractor player) => !IsOpen;

        void Awake()
        {
            Status(new Color(1f, 0.08f, 0.03f));
            closed = hinge.localRotation;
            if (secondHinge) secondClosed = secondHinge.localRotation;
        }

        public void Interact(PlayerInteractor player)
        {
            if (IsLockedFor(player.Inventory))
            {
                audioSource.PlayOneShot(lockedClip);
                GameEvents.RaiseToast(lockedText);
                if (Time.time > nextComment) { nextComment = Time.time + 12f; GameEvents.RaiseSubtitle(lockedLines); }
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
            Status(new Color(0.1f, 1f, 0.25f));
            GameEvents.RaiseProgress();
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Door, this);
        }

        void Status(Color c)
        {
            if (statusLight) statusLight.color = c;
            if (statusLamp) statusLamp.material.SetColor("_EmissiveColor", c * 40f);
        }

        void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(t, target)) return;
            t = Mathf.MoveTowards(t, target, Time.deltaTime / seconds);
            float angle = openAngle * Mathf.SmoothStep(0f, 1f, t);
            hinge.localRotation = closed * Quaternion.Euler(0f, angle, 0f);
            if (secondHinge) secondHinge.localRotation = secondClosed * Quaternion.Euler(0f, -angle, 0f);
            if (t >= 1f) foreach (var l in leaves) l.enabled = true;
        }
    }
}
