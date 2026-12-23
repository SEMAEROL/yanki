using UnityEngine;

namespace Yanki
{
    /// <summary>Bekçi kampının jeneratörü: kapatılınca projektörler söner ve elektrikli kapı serbest kalır.</summary>
    public class GeneratorSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] Light[] poweredLights;
        [SerializeField] Renderer[] poweredLamps;
        [SerializeField] Door gate;
        [SerializeField] AudioSource engine;
        [SerializeField] AudioClip stopClip;
        [SerializeField] SubtitleSequence offLines;
        [SerializeField] float noiseRadius = 17f;

        bool off;
        public string Prompt => "Jeneratörü kapat";
        public float HoldSeconds => 1.6f;
        public Vector3 PromptPoint => transform.position + Vector3.up * 0.8f;
        public bool CanInteract(PlayerInteractor player) => !off;

        public void Interact(PlayerInteractor player)
        {
            off = true;
            engine.Stop();
            engine.PlayOneShot(stopClip);
            foreach (var l in poweredLights) l.enabled = false;
            foreach (var r in poweredLamps) r.material.SetColor("_EmissiveColor", Color.black);
            gate.Open();
            GameEvents.RaiseToast("Işıklar söndü. Yukarı mahallenin kapısı açıldı");
            GameEvents.RaiseSubtitle(offLines);
            NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Door, player);
        }
    }
}
