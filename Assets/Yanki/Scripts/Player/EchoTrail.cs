using UnityEngine;
using UnityEngine.AI;

namespace Yanki
{
    /// <summary>Seslenmenin cevabı: hedefe giden yol boyunca süzülen ışık böcekleri. Yolu NavMesh hesaplar.</summary>
    public class EchoTrail : MonoBehaviour
    {
        [SerializeField] ParticleSystem moths;
        [SerializeField] Light glow;
        [SerializeField] float speed = 7f;
        [SerializeField] float maxLength = 24f;

        NavMeshPath path;
        float travelled, length;
        bool playing;

        void Awake() => path = new NavMeshPath();

        public void Play(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 6f, NavMesh.AllAreas)) return;
            if (!NavMesh.SamplePosition(to, out var b, 12f, NavMesh.AllAreas)) return;
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            if (path.corners.Length < 2) return;
            length = 0f;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            length = Mathf.Min(length, maxLength);
            travelled = 0f;
            playing = true;
            transform.position = PointAt(0f);
            moths.Clear();
            moths.Play();
        }

        void Update()
        {
            glow.enabled = playing;
            if (!playing) return;
            travelled += speed * Time.deltaTime;
            float sway = Mathf.Sin(Time.time * 3.1f) * 0.35f;
            transform.position = PointAt(travelled) + new Vector3(sway, 1.1f + Mathf.Sin(Time.time * 4.3f) * 0.25f, -sway);
            if (travelled < length) return;
            playing = false;
            moths.Stop();
        }

        Vector3 PointAt(float d)
        {
            var c = path.corners;
            for (int i = 1; i < c.Length; i++)
            {
                float seg = Vector3.Distance(c[i - 1], c[i]);
                if (d <= seg) return Vector3.Lerp(c[i - 1], c[i], seg > 0f ? d / seg : 0f);
                d -= seg;
            }
            return c[^1];
        }
    }
}
