using System;
using System.Collections;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Seslenme (Q): Defne "Elif!" diye bağırır. Ses halkasının geçtiği yerde birkaç saniyeliğine 1971 görünür,
    /// Elif'in ninnisi de sıradaki hedef yönünden cevap verir. Bedeli: herkes duyar.
    /// </summary>
    public class EchoCaller : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] ObjectiveDirector objectives;
        [SerializeField] AudioSource voice;
        [SerializeField] SubtitleSequence calls;     // "Elif!", "Elif, neredesin?"
        [SerializeField] AudioClip ring;             // hikâye anlatılırken bağırmaz, yalnız halkanın sesi duyulur
        [SerializeField] float callSeconds = 1.5f;   // sözün kendisi; sonrası dağın yankısıdır
        [SerializeField] AudioSource reply;          // 3B kaynak: hedefin yönüne taşınır
        [SerializeField] SubtitleSequence replies;   // Elif bulunana kadar uzaktan kendi sesi
        [SerializeField] AudioClip lullaby;          // sonrasında yalnız ninnisi
        [SerializeField] EchoTrail trail;
        [SerializeField] float replyDistance = 11f;

        public event Action Called;
        public float Ready { get; private set; } = 1f;

        PlayerInputReader input;
        PlayerMotor motor;
        PlayerHealth health;

        void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            motor = GetComponent<PlayerMotor>();
            health = GetComponent<PlayerHealth>();
        }

        void OnEnable() => input.Echo += Call;
        void OnDisable() => input.Echo -= Call;

        void Update()
        {
            if (Ready >= 1f) return;
            Ready = Mathf.Min(1f, Ready + Time.deltaTime / config.echoCooldown);
            GameEvents.RaiseEchoCooldown(Ready);
        }

        void Call()
        {
            if (Ready < 1f || health.IsDead) return;
            Ready = 0f;
            StartCoroutine(CallRoutine());
        }

        static AudioClip Any(SubtitleSequence s) => s.lines[UnityEngine.Random.Range(0, s.lines.Length)].voice;

        IEnumerator CallRoutine()
        {
            Called?.Invoke();
            motor.SpeedScale = 0.35f;
            if (DialogueDirector.Instance.Busy) voice.PlayOneShot(ring);
            else
            {
                VoiceFloor.Take(voice, VoiceRank.Urgent, callSeconds);
                voice.PlayOneShot(Any(calls));
            }
            yield return new WaitForSeconds(0.35f);
            Vector3 origin = transform.position + Vector3.up * 1.4f;
            MemoryField.Instance.Pulse(origin, config.echoRadius);
            NoiseSystem.Emit(transform.position, config.echoNoise, NoiseKind.Echo, this);
            GameEvents.RaiseEcho(origin);
            yield return new WaitForSeconds(0.7f);
            motor.SpeedScale = 1f;
            yield return new WaitForSeconds(0.9f);
            Vector3 target = objectives.CurrentTarget();
            Vector3 dir = target - origin;
            reply.transform.position = origin + Vector3.ClampMagnitude(dir, replyDistance);
            if (!DialogueDirector.Instance.Busy && VoiceFloor.Allows(VoiceRank.Shout))
            {
                var answer = objectives.ElifFound ? lullaby : Any(replies);
                VoiceFloor.Take(reply, VoiceRank.Shout, Mathf.Min(answer.length, callSeconds));
                reply.PlayOneShot(answer);
            }
            trail.Play(origin + transform.forward * 1.2f, target);
        }
    }
}
