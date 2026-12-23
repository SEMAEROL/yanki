using System.Collections.Generic;
using UnityEngine;

namespace Yanki
{
    /// <summary>
    /// "Hatıra" alanı: yanan lambaların çevresinde ve Seslenme halkasının geçtiği yerde dünya 1971'e döner.
    /// Bu sınıf küreleri shader'a (YankiMemory.hlsl) gönderir ve geçmişe ait nesneleri açıp kapatır.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class MemoryField : MonoBehaviour
    {
        public const int MaxLamps = 8;
        public static MemoryField Instance { get; private set; }

        class Sphere { public Transform center; public float radius, target, speed; public bool safe; }

        [Header("1971 ışığı")]
        [SerializeField, ColorUsage(false, true)] Color sunColor = new(1f, 0.73f, 0.44f);
        [SerializeField] float sunNits = 21f;
        [SerializeField] Vector3 sunDirection = new(-0.55f, 0.62f, -0.56f);
        [Header("Sınır parıltısı")]
        [SerializeField] Color edgeColor = new(1f, 0.5f, 0.15f);
        [SerializeField] float edgeNits = 14f;
        [SerializeField] float edgeWidth = 0.35f;
        [Header("Seslenme halkası")]
        [SerializeField] float pulseSpeed = 15f;
        [SerializeField] float pulseThickness = 5.5f;

        static readonly int LampsId = Shader.PropertyToID("_YankiLamps");
        static readonly int CountId = Shader.PropertyToID("_YankiLampCount");
        static readonly int EdgeId = Shader.PropertyToID("_YankiEdge");
        static readonly int PulseId = Shader.PropertyToID("_YankiPulse");
        static readonly int PulseShapeId = Shader.PropertyToID("_YankiPulseShape");
        static readonly int SunId = Shader.PropertyToID("_YankiSun");
        static readonly int SunDirId = Shader.PropertyToID("_YankiSunDir");

        readonly List<Sphere> spheres = new();
        readonly Vector4[] packed = new Vector4[MaxLamps];
        readonly List<PastObject> past = new();

        const int WarmFrames = 6;

        Vector3 pulseCenter;
        float pulseRadius = -1f, pulseMax, currentSpeed;
        int warmed;

        public bool PulseActive => pulseRadius >= 0f;
        public Vector3 PulseCenter => pulseCenter;
        public float PulseRadius => pulseRadius;

        void Awake()
        {
            Instance = this;
            Push();
        }

        void OnDestroy()
        {
            Shader.SetGlobalInt(CountId, 0);
            Shader.SetGlobalVector(PulseId, new Vector4(0, 0, 0, -100));
        }

        public void Register(PastObject p) => past.Add(p);
        public void Unregister(PastObject p) => past.Remove(p);

        /// <summary>Yeni bir hatıra küresi büyütmeye başlar. "safe" değilse yalnızca görüntüdür (Elif'in küçük küresi).</summary>
        public void AddSphere(Transform center, float radius, float seconds, bool safe = true)
        {
            if (spheres.Count >= MaxLamps) return;
            spheres.Add(new Sphere { center = center, radius = 0f, target = radius, speed = radius / Mathf.Max(0.1f, seconds), safe = safe });
        }

        /// <summary>Bütün hatıraları yavaşça söndürür (son sahne).</summary>
        public void Dissolve(float seconds)
        {
            foreach (var s in spheres) { s.target = 0f; s.speed = s.radius / seconds; }
        }

        public void Pulse(Vector3 center, float maxRadius, float speedScale = 1f)
        {
            pulseCenter = center;
            pulseRadius = 0f;
            pulseMax = maxRadius;
            currentSpeed = pulseSpeed * speedScale;
        }

        /// <summary>Nokta şu anda yanan bir lambanın 1971'inde mi? (Yapay zekâ ve fizik için, kenar gürültüsü yok.)</summary>
        public bool IsInMemory(Vector3 point, float margin = 0f)
        {
            foreach (var s in spheres)
                if (s.safe && (point - s.center.position).sqrMagnitude < Sq(Mathf.Max(0f, s.radius - margin))) return true;
            return false;
        }

        public bool TryGetNearestLamp(Vector3 point, out Vector3 center, out float radius)
        {
            center = default; radius = 0f; float best = float.MaxValue;
            foreach (var s in spheres)
            {
                if (!s.safe) continue;
                float d = (point - s.center.position).sqrMagnitude;
                if (d < best) { best = d; center = s.center.position; radius = s.radius; }
            }
            return best < float.MaxValue;
        }

        void Update()
        {
            foreach (var s in spheres) s.radius = Mathf.MoveTowards(s.radius, s.target, s.speed * Time.deltaTime);
            if (PulseActive)
            {
                pulseRadius += currentSpeed * Time.deltaTime;
                if (pulseRadius > pulseMax) pulseRadius = -1f;
            }
            Push();
            // İlk birkaç kare geçmiş açık bırakılır: küre olmadığı için tek pikseli bile görünmez ama ekran kartı
            // doku ve gölgelendiricileri yükler; böylece ilk lamba yanınca oyun takılmaz.
            if (warmed++ < WarmFrames) return;
            foreach (var p in past) p.SetVisible(Touches(p.Bounds));
        }

        // Kürelerden veya halkadan hiçbiri değmiyorsa geçmişteki nesne hiç çizilmez.
        bool Touches(Bounds b)
        {
            foreach (var s in spheres)
                if (b.SqrDistance(s.center.position) < Sq(s.radius + 2f)) return true;
            if (!PulseActive) return false;
            float near = Mathf.Sqrt(b.SqrDistance(pulseCenter));
            float far = near + b.size.magnitude;
            return near < pulseRadius + 2f && far > pulseRadius - pulseThickness - 2f;
        }

        void Push()
        {
            for (int i = 0; i < spheres.Count; i++)
            {
                Vector3 p = spheres[i].center.position;
                packed[i] = new Vector4(p.x, p.y, p.z, spheres[i].radius);
            }
            Shader.SetGlobalVectorArray(LampsId, packed);
            Shader.SetGlobalInt(CountId, spheres.Count);
            Shader.SetGlobalVector(EdgeId, new Vector4(edgeColor.r * edgeNits, edgeColor.g * edgeNits, edgeColor.b * edgeNits, edgeWidth));
            float fade = PulseActive ? Mathf.Clamp01((pulseMax - pulseRadius) / (pulseMax * 0.35f)) : 0f;
            Shader.SetGlobalVector(PulseId, new Vector4(pulseCenter.x, pulseCenter.y, pulseCenter.z, PulseActive ? pulseRadius : -100f));
            Shader.SetGlobalVector(PulseShapeId, new Vector4(pulseThickness * fade, 0, 0, 0));
            Shader.SetGlobalVector(SunId, new Vector4(sunColor.r * sunNits, sunColor.g * sunNits, sunColor.b * sunNits, 0));
            Shader.SetGlobalVector(SunDirId, sunDirection.normalized);
        }

        static float Sq(float v) => v * v;
    }
}
