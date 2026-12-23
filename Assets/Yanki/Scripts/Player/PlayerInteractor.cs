using System;
using UnityEngine;

namespace Yanki
{
    /// <summary>En yakın etkileşilebilir nesneyi bulur, ipucunu yayınlar ve basılı tutmayı yönetir.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] float radius = 1.9f;

        public PlayerInventory Inventory { get; private set; }
        public LanternController Lantern { get; private set; }
        public IInteractable Current { get; private set; }
        public float HoldProgress { get; private set; }
        public bool Busy => HoldProgress > 0f;

        readonly Collider[] hits = new Collider[24];
        PlayerInputReader input;
        PlayerMotor motor;
        PlayerHealth health;
        Transform view;
        bool waitRelease;
        string shownPrompt;
        float shownHold;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
            Inventory = GetComponent<PlayerInventory>();
            Lantern = GetComponent<LanternController>();
            view = Camera.main.transform;
        }

        void Update()
        {
            var next = health.IsDead || !GameManager.Instance.IsPlaying ? null : FindBest();
            if (next != Current) { Current = next; HoldProgress = 0f; }
            if (!input.InteractHeld) { waitRelease = false; HoldProgress = 0f; }
            else if (Current != null && !waitRelease) Hold();
            motor.FaceDirection = Busy && Current != null ? Current.PromptPoint - transform.position : motor.FaceDirection;
            Publish();
        }

        void Hold()
        {
            HoldProgress += Time.deltaTime / Mathf.Max(0.01f, Current.HoldSeconds);
            if (HoldProgress < 1f) return;
            HoldProgress = 0f;
            waitRelease = true;
            var used = Current;
            Current = null;              // eşya bu karede yok olabilir; ipucu artık ona bakmasın
            used.Interact(this);
        }

        IInteractable FindBest()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, radius, hits,
                (1 << GameLayers.Interactable) | (1 << GameLayers.Npc), QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var item = hits[i].GetComponentInParent<IInteractable>();
                if (item == null || !item.CanInteract(this)) continue;
                Vector3 d = item.PromptPoint - transform.position; d.y *= 0.4f;
                // Yakınlık + bakış: yan yana duran iki eşyadan kameranın baktığı seçilir.
                float look = Vector3.Dot((item.PromptPoint - view.position).normalized, view.forward);
                float score = d.magnitude - Vector3.Dot(d.normalized, transform.forward) * 0.4f - look * 4f;
                if (score < bestScore) { bestScore = score; best = item; }
            }
            return best;
        }

        void Publish()
        {
            string prompt = Current?.Prompt;
            if (prompt == shownPrompt && Mathf.Approximately(shownHold, HoldProgress)) return;
            shownPrompt = prompt;
            shownHold = HoldProgress;
            GameEvents.RaisePrompt(prompt, HoldProgress);
        }
    }
}
