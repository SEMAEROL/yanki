using System.Collections.Generic;
using UnityEngine;

namespace Yanki
{
    public enum NoiseKind { Footstep, Stone, Echo, Whistle, Bell, Door, Scream }

    public readonly struct Noise
    {
        public readonly Vector3 position;
        public readonly float radius;
        public readonly NoiseKind kind;
        public readonly Object source;

        public Noise(Vector3 position, float radius, NoiseKind kind, Object source)
        {
            this.position = position; this.radius = radius; this.kind = kind; this.source = source;
        }
    }

    /// <summary>
    /// Oyundaki her gürültü buradan geçer. Ses çıkaran Emit çağırır; kulağı olan NPC'ler (HearingSensor)
    /// menzildeyse haber alır. Duvarlar sesi boğar.
    /// </summary>
    public static class NoiseSystem
    {
        static readonly List<HearingSensor> listeners = new();
        const float WallDamping = 0.6f;

        public static void Add(HearingSensor l) => listeners.Add(l);
        public static void Remove(HearingSensor l) => listeners.Remove(l);

        public static void Emit(Vector3 position, float radius, NoiseKind kind, Object source)
        {
            var noise = new Noise(position, radius, kind, source);
            for (int i = listeners.Count - 1; i >= 0; i--)
            {
                var l = listeners[i];
                float reach = radius * l.Sensitivity;
                float distance = Vector3.Distance(position, l.Ear);
                if (distance > reach) continue;
                if (distance > reach * WallDamping &&
                    Physics.Linecast(position + Vector3.up * 0.4f, l.Ear, GameLayers.Occluders, QueryTriggerInteraction.Ignore)) continue;
                l.Hear(noise, 1f - distance / reach);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => listeners.Clear();
    }
}
