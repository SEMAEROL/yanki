using UnityEngine;

namespace Yanki
{
    /// <summary>Yaşlı duruşu: animasyonun üstüne belden bir eğim ekler, başı yeniden karşıya kaldırır.</summary>
    [DefaultExecutionOrder(-10)]
    public class AgedBody : MonoBehaviour
    {
        [SerializeField, Range(0f, 30f)] float stoop = 14f;
        [SerializeField] Transform[] spine;
        [SerializeField] Transform neck;

        void LateUpdate()
        {
            Vector3 axis = transform.right;
            foreach (var s in spine) s.rotation = Quaternion.AngleAxis(stoop / spine.Length, axis) * s.rotation;
            neck.rotation = Quaternion.AngleAxis(-stoop * 0.8f, axis) * neck.rotation;
        }
    }
}
