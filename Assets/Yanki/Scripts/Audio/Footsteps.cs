using System;
using UnityEngine;

namespace Yanki
{
    public enum SurfaceKind { Mud, Wood, Stone, Water }

    /// <summary>
    /// Gidilen yola göre adım sesi üretir; oyuncu ve bütün NPC'ler aynı bileşeni kullanır.
    /// Zemin türü: su derinliği, sonra çarpışan nesnenin SurfaceTag'i, sonra çamur.
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] SoundBank bank;
        [SerializeField] AudioSource source;
        [SerializeField] float strideWalk = 0.72f, strideRun = 1.25f;
        [SerializeField] float volume = 0.6f;

        public event Action<SurfaceKind> Stepped;
        Vector3 last;
        float travelled;

        void OnEnable() => last = transform.position;

        void Update()
        {
            Vector3 d = transform.position - last;
            last = transform.position;
            if (d.magnitude > 1f || Time.deltaTime <= 0f) return;          // ışınlanma adım değildir
            float climb = d.y; d.y = 0f;
            float speed = d.magnitude / Time.deltaTime;
            if (speed < 0.25f || Mathf.Abs(climb) / Time.deltaTime > 6f) return;
            travelled += d.magnitude;
            if (travelled < Mathf.Lerp(strideWalk, strideRun, Mathf.InverseLerp(1.8f, 4.4f, speed))) return;
            travelled = 0f;
            Step(Mathf.InverseLerp(0.6f, 4.6f, speed));
        }

        void Step(float effort)
        {
            var surface = Probe();
            source.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            source.PlayOneShot(bank.Step(surface), volume * Mathf.Lerp(0.25f, 1f, effort));
            Stepped?.Invoke(surface);
        }

        SurfaceKind Probe()
        {
            if (RisingWater.DepthAt(transform.position) > 0.04f) return SurfaceKind.Water;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out var hit, 1.2f, GameLayers.Walkable, QueryTriggerInteraction.Ignore))
                return SurfaceKind.Mud;
            return hit.collider.TryGetComponent<SurfaceTag>(out var tag) ? tag.kind : SurfaceKind.Mud;
        }
    }
}
