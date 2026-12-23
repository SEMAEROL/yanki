using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// Göz: önce uzaklık, sonra görüş konisi, en son Raycast ile arada engel var mı bakar.
    /// Hedefin görünürlüğü (fener, eğilme) menzili uzatır veya kısaltır.
    /// </summary>
    public class VisionSensor : MonoBehaviour
    {
        [SerializeField] NpcConfig config;
        [SerializeField] Transform eye;
        [SerializeField] float interval = 0.1f;

        /// <summary>0: görmüyor. 1: burnunun dibinde ve tam karşısında.</summary>
        public float Strength { get; private set; }
        public bool Sees => Strength > 0f;
        public Vector3 LastSeen { get; private set; }

        float nextCheck;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + interval * Random.Range(0.9f, 1.1f);
            Strength = Evaluate();
            if (Sees) LastSeen = PlayerStealth.Instance.transform.position;
        }

        float Evaluate()
        {
            var target = PlayerStealth.Instance;
            if (!target || !target.Targetable) return 0f;
            float range = config.viewDistance * target.Visibility;
            Vector3 to = target.ChestPosition - eye.position;
            float distance = to.magnitude;
            if (distance > range) return 0f;
            float angle = Vector3.Angle(FlatForward(), new Vector3(to.x, 0f, to.z));
            if (angle > config.viewAngle * 0.5f && distance > 1.4f) return 0f;
            if (!HasLine(target.ChestPosition) && !HasLine(target.HeadPosition)) return 0f;
            float near = 1f - distance / range;
            float centered = 1f - angle / (config.viewAngle * 0.5f + 1f) * 0.5f;
            return Mathf.Clamp(near * 1.4f * centered, 0.08f, 1f);
        }

        /// <summary>Gözden noktaya engelsiz bir çizgi var mı?</summary>
        public bool HasLine(Vector3 point) =>
            !Physics.Linecast(eye.position, point, GameLayers.Occluders, QueryTriggerInteraction.Ignore);

        Vector3 FlatForward()
        {
            Vector3 f = transform.forward; f.y = 0f;
            return f;
        }

        void OnDrawGizmosSelected()
        {
            if (!config || !eye) return;
            Gizmos.color = Sees ? Color.red : Color.yellow;
            float h = config.viewAngle * 0.5f;
            Vector3 prev = eye.position;
            for (int i = 0; i <= 12; i++)
            {
                Vector3 p = eye.position + Quaternion.Euler(0, Mathf.Lerp(-h, h, i / 12f), 0) * transform.forward * config.viewDistance;
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
            Gizmos.DrawLine(prev, eye.position);
        }
    }
}
