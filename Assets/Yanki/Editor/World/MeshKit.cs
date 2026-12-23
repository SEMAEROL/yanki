using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Kodla geometri kurar: kutu, dörtgen, duvar, çatı, silindir. UV'ler metre cinsindendir.</summary>
    public class MeshKit
    {
        class Sub
        {
            public readonly List<Vector3> v = new(), n = new();
            public readonly List<Vector2> uv = new();
            public readonly List<Color32> c = new();
            public readonly List<int> t = new();
        }

        readonly Dictionary<Material, Sub> subs = new();
        public Matrix4x4 M = Matrix4x4.identity;
        public Color32 Tint = new(255, 255, 255, 255);
        public System.Random Rng = new(1);

        public float R(float a, float b) => a + (float)Rng.NextDouble() * (b - a);
        Sub Get(Material m) { if (!subs.TryGetValue(m, out var s)) subs[m] = s = new Sub(); return s; }

        /// <summary>a-b-c-d saat yönünde (dıştan bakınca).</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, Vector3? normal = null)
        {
            var s = Get(m);
            int i = s.v.Count;
            Vector3 n = normal ?? Vector3.Cross(b - a, c - a).normalized;
            n = M.MultiplyVector(n).normalized;
            s.v.Add(M.MultiplyPoint3x4(a)); s.v.Add(M.MultiplyPoint3x4(b)); s.v.Add(M.MultiplyPoint3x4(c)); s.v.Add(M.MultiplyPoint3x4(d));
            for (int k = 0; k < 4; k++) { s.n.Add(n); s.c.Add(Tint); }
            s.uv.Add(uvA); s.uv.Add(uvB); s.uv.Add(uvC); s.uv.Add(uvD);
            s.t.Add(i); s.t.Add(i + 1); s.t.Add(i + 2); s.t.Add(i); s.t.Add(i + 2); s.t.Add(i + 3);
        }

        /// <summary>UV'yi kenar uzunluklarından çıkarır: u, a'dan d'ye; v, a'dan b'ye.</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 o = default)
        {
            float h = Vector3.Distance(a, b), w = Vector3.Distance(a, d);
            Quad(m, a, b, c, d, o, o + new Vector2(0, h), o + new Vector2(w, h), o + new Vector2(w, 0));
        }

        public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            var s = Get(m);
            int i = s.v.Count;
            Vector3 n = M.MultiplyVector(Vector3.Cross(b - a, c - a)).normalized;
            s.v.Add(M.MultiplyPoint3x4(a)); s.v.Add(M.MultiplyPoint3x4(b)); s.v.Add(M.MultiplyPoint3x4(c));
            for (int k = 0; k < 3; k++) { s.n.Add(n); s.c.Add(Tint); }
            s.uv.Add(ua); s.uv.Add(ub); s.uv.Add(uc);
            s.t.Add(i); s.t.Add(i + 1); s.t.Add(i + 2);
        }

        /// <summary>Kutu. grain: dokunun damar yönü (0: x, 1: y, 2: z) – ahşapta uzun kenar.</summary>
        public void Box(Material m, Vector3 center, Vector3 size, Quaternion? rot = null, int grain = 1, float jitter = 0f)
        {
            var saved = M;
            M = M * Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one);
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
                p[i] = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z)
                       + (jitter > 0 ? new Vector3(R(-jitter, jitter), R(-jitter, jitter), R(-jitter, jitter)) : Vector3.zero);
            Vector2 o = new(R(0, 4), R(0, 4));
            void F(int a, int b, int c, int d, int axisU, int axisV)
            {
                Vector2 Uv(int i)
                {
                    float u = p[i][axisU], v = p[i][axisV];
                    return (axisU == grain ? new Vector2(v, u) : new Vector2(u, v)) + o;
                }
                Quad(m, p[a], p[b], p[c], p[d], Uv(a), Uv(b), Uv(c), Uv(d));
            }
            F(0, 2, 3, 1, 0, 1); F(5, 7, 6, 4, 0, 1);
            F(4, 6, 2, 0, 2, 1); F(1, 3, 7, 5, 2, 1);
            F(2, 6, 7, 3, 0, 2); F(4, 0, 1, 5, 0, 2);
            M = saved;
        }

        /// <summary>İki nokta arasında kiriş.</summary>
        public void Beam(Material m, Vector3 a, Vector3 b, float w, float h, float jitter = 0f, float roll = 0f)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-5f) return;
            var rot = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, roll);
            Box(m, (a + b) * 0.5f, new Vector3(w, h, d.magnitude), rot, 2, jitter);
        }

        /// <summary>Bükülebilen, inceltilebilen boru (dal, direk, halat).</summary>
        public void Tube(Material m, IReadOnlyList<Vector3> path, IReadOnlyList<float> radius, int sides, bool capEnd = false)
        {
            var s = Get(m);
            int start = s.v.Count;
            float along = 0f;
            Vector3 up = Mathf.Abs((path[1] - path[0]).normalized.y) > 0.9f ? Vector3.right : Vector3.up;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 dir = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(dir, up).normalized;
                up = Vector3.Cross(side, dir).normalized;
                if (i > 0) along += Vector3.Distance(path[i], path[i - 1]);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * Mathf.PI * 2f;
                    Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    s.v.Add(M.MultiplyPoint3x4(path[i] + n * radius[i]));
                    s.n.Add(M.MultiplyVector(n).normalized);
                    s.c.Add(Tint);
                    s.uv.Add(new Vector2(k / (float)sides * Mathf.Max(1f, Mathf.Round(radius[0] * 6.28f)), along));
                }
            }
            int w = sides + 1;
            for (int i = 0; i < path.Count - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = start + i * w + k;
                    s.t.Add(a); s.t.Add(a + w + 1); s.t.Add(a + w); s.t.Add(a); s.t.Add(a + 1); s.t.Add(a + w + 1);
                }
            if (!capEnd) return;
            int last = path.Count - 1;
            Vector3 c = path[last];
            for (int k = 0; k < sides; k++)
            {
                Vector3 P(int j) => M.inverse.MultiplyPoint3x4(s.v[start + last * w + j]);
                Tri(m, c, P(k + 1), P(k), Vector2.zero, Vector2.right * 0.2f, Vector2.up * 0.2f);
            }
        }

        public struct Opening { public float x0, x1, y0, y1; public Opening(float x0, float x1, float y0, float y1) { this.x0 = x0; this.x1 = x1; this.y0 = y0; this.y1 = y1; } }

        /// <summary>
        /// Yerel x boyunca uzanan, delikli ve üstü düzensiz olabilen duvar. Kalınlık z yönünde, dış yüz -z.
        /// top(x) o noktadaki yüksekliktir: sağlam duvarda sabit, harabede kırık çizgi.
        /// </summary>
        public void Wall(Material outer, Material inner, Material cap, float length, float thick, IList<Opening> openings, Func<float, float> top, float step = 0.32f, float baseY = 0f)
        {
            var cuts = new SortedSet<float> { 0f, length };
            foreach (var o in openings) { cuts.Add(Mathf.Clamp(o.x0, 0, length)); cuts.Add(Mathf.Clamp(o.x1, 0, length)); }
            var xs = new List<float>();
            float prev = -1f;
            foreach (float c in cuts)
            {
                if (prev >= 0f)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt((c - prev) / step));
                    for (int i = 0; i < n; i++) xs.Add(Mathf.Lerp(prev, c, i / (float)n));
                }
                prev = c;
            }
            xs.Add(length);
            int count = xs.Count - 1;
            var cols = new List<Vector2>[count];
            for (int i = 0; i < count; i++)
            {
                float mid = (xs[i] + xs[i + 1]) * 0.5f;
                var list = new List<Vector2> { new(0f, Mathf.Max(0.05f, top(mid))) };
                foreach (var o in openings)
                {
                    if (mid < o.x0 || mid > o.x1) continue;
                    var next = new List<Vector2>();
                    foreach (var r in list)
                    {
                        if (o.y0 > r.x + 0.01f) next.Add(new Vector2(r.x, Mathf.Min(r.y, o.y0)));
                        if (o.y1 < r.y - 0.01f) next.Add(new Vector2(Mathf.Max(r.x, o.y1), r.y));
                    }
                    list = next;
                }
                cols[i] = list;
            }
            float z0 = -thick * 0.5f, z1 = thick * 0.5f;
            Vector3 P(float x, float y, float z) => new(x, baseY + y, z);
            for (int i = 0; i < count; i++)
            {
                float a = xs[i], b = xs[i + 1];
                foreach (var r in cols[i])
                {
                    Quad(outer, P(a, r.x, z0), P(a, r.y, z0), P(b, r.y, z0), P(b, r.x, z0), new(a, r.x), new(a, r.y), new(b, r.y), new(b, r.x));
                    Quad(inner, P(b, r.x, z1), P(b, r.y, z1), P(a, r.y, z1), P(a, r.x, z1), new(-b, r.x), new(-b, r.y), new(-a, r.y), new(-a, r.x));
                    Quad(cap, P(a, r.y, z0), P(a, r.y, z1), P(b, r.y, z1), P(b, r.y, z0), new(a, 0), new(a, thick), new(b, thick), new(b, 0));
                    if (r.x > 0.01f) Quad(cap, P(a, r.x, z1), P(a, r.x, z0), P(b, r.x, z0), P(b, r.x, z1), new(a, 0), new(a, thick), new(b, thick), new(b, 0));
                    foreach (var e in Exposed(r, i > 0 ? cols[i - 1] : null)) Quad(cap, P(a, e.x, z1), P(a, e.y, z1), P(a, e.y, z0), P(a, e.x, z0), new(0, e.x), new(0, e.y), new(thick, e.y), new(thick, e.x));
                    foreach (var e in Exposed(r, i < count - 1 ? cols[i + 1] : null)) Quad(cap, P(b, e.x, z0), P(b, e.y, z0), P(b, e.y, z1), P(b, e.x, z1), new(0, e.x), new(0, e.y), new(thick, e.y), new(thick, e.x));
                }
            }
        }

        static IEnumerable<Vector2> Exposed(Vector2 r, List<Vector2> neighbour)
        {
            var open = new List<Vector2> { r };
            if (neighbour != null)
                foreach (var n in neighbour)
                {
                    var next = new List<Vector2>();
                    foreach (var o in open)
                    {
                        if (n.y <= o.x || n.x >= o.y) { next.Add(o); continue; }
                        if (n.x > o.x + 0.005f) next.Add(new Vector2(o.x, n.x));
                        if (n.y < o.y - 0.005f) next.Add(new Vector2(n.y, o.y));
                    }
                    open = next;
                }
            return open;
        }

        public bool Empty => subs.Count == 0;

        /// <summary>Toplanan geometriyi tek nesne yapar, mesh'i diske kaydeder.</summary>
        public GameObject Build(string name, Transform parent, int layer, string meshFile, bool collider = false, bool shadows = true)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            if (Empty) return go;
            var mesh = ToMesh(name);
            Store(mesh, meshFile);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var mats = new Material[subs.Count];
            subs.Keys.CopyTo(mats, 0);
            r.sharedMaterials = mats;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        public Mesh ToMesh(string name)
        {
            int total = 0;
            foreach (var s in subs.Values) total += s.v.Count;
            // Biçim en başta seçilir: sonradan değiştirmek alt mesh'leri siler.
            var mesh = new Mesh { name = name, indexFormat = total < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color32>();
            var tris = new List<List<int>>();
            foreach (var s in subs.Values)
            {
                int o = v.Count;
                v.AddRange(s.v); n.AddRange(s.n); uv.AddRange(s.uv); c.AddRange(s.c);
                tris.Add(s.t.ConvertAll(i => i + o));
            }
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        public static void Store(Mesh mesh, string file)
        {
            string path = Mats.Art + "Meshes/" + file + ".asset";
            if (!File.Exists(path)) AssetDatabase.CreateAsset(mesh, path);
            else AssetDatabase.AddObjectToAsset(mesh, path);
        }

        public static void ClearStore()
        {
            foreach (var g in AssetDatabase.FindAssets("", new[] { Mats.Art + "Meshes" })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(g));
        }
    }
}
