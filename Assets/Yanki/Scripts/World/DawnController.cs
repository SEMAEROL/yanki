using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki
{
    /// <summary>Geceyi gün doğumuna çevirir: ay söner, güneş ufuktan yükselir, sis ısınır.</summary>
    public class DawnController : MonoBehaviour
    {
        [SerializeField] Light moon, sun;
        [SerializeField] Volume nightVolume, dawnVolume;
        [SerializeField] float sunLux = 9f;
        [SerializeField] Vector3 sunFrom = new(-2f, 200f, 0f), sunTo = new(9f, 188f, 0f);

        void Awake() { sun.enabled = false; dawnVolume.weight = 0f; }

        public void Play(float seconds) => StartCoroutine(Run(seconds));

        IEnumerator Run(float seconds)
        {
            float moonStart = moon.intensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                dawnVolume.weight = k;
                moon.intensity = moonStart * (1f - Mathf.Clamp01(k * 2f));
                if (k > 0.5f && moon.enabled) { moon.enabled = false; sun.enabled = true; }     // aynı anda tek yönlü ışık gölge atar
                sun.intensity = sunLux * Mathf.Clamp01(k * 2f - 1f);
                sun.transform.rotation = Quaternion.Euler(Vector3.Lerp(sunFrom, sunTo, k));
                yield return null;
            }
        }
    }
}
