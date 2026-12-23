using System.Collections;
using UnityEngine;

namespace Yanki
{
    /// <summary>Rıza Kaptan'ın sandalı: suyla birlikte yüzer, sonda kuleye yanaşır.</summary>
    public class BoatArrival : MonoBehaviour
    {
        [SerializeField] Transform from, to;
        [SerializeField] float seconds = 22f;
        [SerializeField] float draft = 0.18f;
        Vector3 basePosition;
        Quaternion baseRotation;

        void Awake() { basePosition = transform.position; baseRotation = transform.rotation; }

        public void Arrive() => StartCoroutine(Row());

        IEnumerator Row()
        {
            baseRotation = Quaternion.LookRotation(Vector3.Scale(to.position - from.position, new Vector3(1, 0, 1)));
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                basePosition = Vector3.Lerp(from.position, to.position, 1f - (1f - t) * (1f - t));
                yield return null;
            }
        }

        void Update()
        {
            float y = Mathf.Max(basePosition.y, RisingWater.Level - draft);
            transform.SetPositionAndRotation(
                new Vector3(basePosition.x, y + Mathf.Sin(Time.time * 0.9f) * 0.025f, basePosition.z),
                baseRotation * Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 1.1f, 0f, Mathf.Sin(Time.time * 1.1f) * 1.6f));
        }
    }
}
