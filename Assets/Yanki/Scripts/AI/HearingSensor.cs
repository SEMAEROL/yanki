using System;
using UnityEngine;

namespace Yanki
{
    /// <summary>Kulak: NoiseSystem'e kaydolur ve menzildeki sesleri beyne iletir.</summary>
    public class HearingSensor : MonoBehaviour
    {
        [SerializeField] NpcConfig config;
        [SerializeField] float earHeight = 1.5f;

        public event Action<Noise, float> Heard;
        /// <summary>Selde Suskunların kulağı keskinleşir.</summary>
        public float Boost { get; set; } = 1f;
        public float Sensitivity => config.hearing * Boost;
        public Vector3 Ear => transform.position + Vector3.up * earHeight;

        void OnEnable() => NoiseSystem.Add(this);
        void OnDisable() => NoiseSystem.Remove(this);
        public void Hear(in Noise noise, float strength) => Heard?.Invoke(noise, strength);
    }
}
