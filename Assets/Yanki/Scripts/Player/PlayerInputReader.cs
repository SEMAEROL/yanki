using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Yanki
{
    /// <summary>Input System ile oyun kodu arasındaki tek köprü. Oyun durduğunda hareket girdilerini sıfırlar.</summary>
    [DefaultExecutionOrder(-90)]
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;

        public event Action Jump, Lantern, Echo, Pause, Journal, Chart, Interacted;
        public event Action<int> Page;
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool RunHeld { get; private set; }
        public bool Crouching { get; private set; }
        public bool InteractHeld { get; private set; }
        public bool AimHeld { get; private set; }

        InputActionMap map;
        InputAction move, look, run, crouch, interact, aim;

        void Awake()
        {
            actions = Instantiate(actions);   // sahne yeniden yüklenince eski abonelikler ortak dosyada kalmasın
            map = actions.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true); look = map.FindAction("Look", true);
            run = map.FindAction("Run", true); crouch = map.FindAction("Crouch", true);
            interact = map.FindAction("Interact", true); aim = map.FindAction("Aim", true);
            Bind("Jump", () => Jump?.Invoke());
            Bind("Lantern", () => Lantern?.Invoke());
            Bind("Echo", () => Echo?.Invoke());
            map.FindAction("Pause", true).performed += _ => Pause?.Invoke();
            map.FindAction("Journal", true).performed += _ => Journal?.Invoke();
            map.FindAction("Map", true).performed += _ => Chart?.Invoke();
            map.FindAction("Page", true).performed += c => Page?.Invoke(c.ReadValue<float>() > 0f ? 1 : -1);
            Bind("Interact", () => Interacted?.Invoke());
        }

        void Bind(string action, Action callback) =>
            map.FindAction(action, true).performed += _ => { if (Active) callback(); };

        void OnEnable() => map.Enable();
        void OnDisable() => map.Disable();
        void OnDestroy() => Destroy(actions);

        static bool Active => GameManager.Instance.IsPlaying;

        void Update()
        {
            if (!Active)
            {
                Move = Look = Vector2.zero;
                RunHeld = InteractHeld = AimHeld = false;
                return;
            }
            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            Look = look.ReadValue<Vector2>();
            RunHeld = run.IsPressed();
            InteractHeld = interact.IsPressed();
            AimHeld = aim.IsPressed();
            if (crouch.WasPressedThisFrame()) Crouching = !Crouching;
            if (RunHeld && Move.sqrMagnitude > 0.1f) Crouching = false;
        }

        public void StandUp() => Crouching = false;
    }
}
