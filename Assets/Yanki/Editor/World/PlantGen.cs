using System.Collections.Generic;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Ağaçlar (kuru ve yapraklı), ot, gelincik ve sazlar.</summary>
    public static class PlantGen
    {
        public class TreeSpec { public int seed = 1; public float height = 6, radius = 0.22f; public bool leaves; public int depth = 4; public float spread = 38, crown = 1f; public Era era = Era.Now; public float leafSize = 0.42f; public int leafCount = 9; public float lean = 0f; }

        public static Mesh Tree(TreeSpec s, out Material[] mats)
        {
            var k = new MeshKit { Rng = new System.Random(s.seed) };
            var bark = Mats.Surface("bark_brown_02", s.era, s.era == Era.Past ? new Color(1f, 0.95f, 0.88f) : new Color(0.52f, 0.5f, 0.46f), 1f, 0.45f);
            var leaf = s.leaves ? LeafMaterial(s.era) : null;
            Grow(k, bark, leaf, s, Vector3.zero, (Vector3.up + new Vector3(s.lean, 0, s.lean * 0.4f)).normalized, s.height * 0.42f, s.radius, 0);
            var mesh = k.ToMesh($"Agac_{s.seed}_{s.era}");
            MeshKit.Store(mesh, "trees");
            mats = s.leaves ? new[] { bark, leaf } : new[] { bark };
            return mesh;
        }

        static void Grow(MeshKit k, Material bark, Material leaf, TreeSpec s, Vector3 p, Vector3 dir, float len, float r, int depth)
        {
            int seg = depth == 0 ? 7 : 4;
            var path = new List<Vector3> { p }; var rad = new List<float> { depth == 0 ? r * 1.5f : r };
            Vector3 bend = new(k.R(-1, 1), k.R(-0.2f, 0.6f), k.R(-1, 1));
            float end = r * (depth >= s.depth ? 0.15f : 0.62f);
            for (int i = 1; i <= seg; i++)
            {
                dir = (dir + bend * 0.09f + new Vector3(k.R(-1, 1), k.R(-0.3f, 0.7f), k.R(-1, 1)) * (0.08f + depth * 0.03f)).normalized;
                p += dir * len / seg;
                path.Add(p);
                rad.Add(Mathf.Lerp(r, end, i / (float)seg) * (depth == 0 && i == 1 ? 1.08f : 1f));
            }
            k.Tube(bark, path, rad, depth == 0 ? 11 : depth == 1 ? 7 : depth == 2 ? 5 : 3);
            if (leaf && depth >= s.depth - 1)
                for (int i = 0; i < s.leafCount; i++) Leaf(k, leaf, Vector3.Lerp(path[1], p, k.R(0, 1.1f)) + new Vector3(k.R(-1, 1), k.R(-0.7f, 0.8f), k.R(-1, 1)) * 0.28f, s.leafSize * k.R(0.7f, 1.25f), p);
            if (depth >= s.depth) return;
            int kids = depth == 0 ? 4 + k.Rng.Next(2) : 2 + (k.R(0, 1) < 0.6f ? 1 : 0);
            float twist = k.R(0, 360);
            for (int i = 0; i < kids; i++)
            {
                float ang = s.spread * k.R(0.65f, 1.25f) * s.crown;
                Vector3 side = Quaternion.AngleAxis(twist + i * 360f / kids + k.R(-25, 25), dir) * Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 nd = Quaternion.AngleAxis(ang, Vector3.Cross(dir, side)) * dir;
                Vector3 from = i == 0 ? p : Vector3.Lerp(path[seg - 2], p, k.R(0.2f, 1f));
                Grow(k, bark, leaf, s, from, nd, len * k.R(0.62f, 0.85f), end * k.R(0.7f, 0.95f), depth + 1);
            }
        }

        static void Leaf(MeshKit k, Material m, Vector3 p, float q, Vector3 center)
        {
            var rot = Quaternion.Euler(k.R(-55, 55), k.R(0, 360), k.R(-55, 55));
            Vector3 x = rot * Vector3.right * q * 0.5f, y = rot * Vector3.up * q * 0.5f;
            Vector3 n = ((p - center) * 0.6f + Vector3.up).normalized;                   // yumuşak, hacimli gölgeleme
            k.Quad(m, p - x - y, p - x + y, p + x + y, p + x - y, new(0, 0), new(0, 1), new(1, 1), new(1, 0), n);
        }

        static Material LeafMaterial(Era era) => Mats.Model("island_tree_02", "island_tree_02_leaves", era, 0f);

        /// <summary>Diskin içine ot ve gelincik eker; tek mesh, yalnızca hatırada görünür.</summary>
        public static GameObject Meadow(Transform parent, string name, Vector3 center, float radius, int blades, System.Func<float, float, bool> allowed, int seed)
        {
            var k = new MeshKit { Rng = new System.Random(seed) };
            var g1 = Mats.Plain("Ot1", new Color(0.42f, 0.53f, 0.20f), 0.32f, 0, Era.Past, null, true);
            var g2 = Mats.Plain("Ot2", new Color(0.62f, 0.60f, 0.30f), 0.3f, 0, Era.Past, null, true);
            var red = Mats.Plain("Gelincik", new Color(0.88f, 0.12f, 0.07f), 0.3f, 0, Era.Past, null, true);
            var white = Mats.Plain("Papatya", new Color(0.95f, 0.94f, 0.88f), 0.3f, 0, Era.Past, null, true);
            for (int i = 0; i < blades; i++)
            {
                float a = k.R(0, 6.2832f), r = radius * Mathf.Sqrt(k.R(0, 1)), x = center.x + Mathf.Cos(a) * r, z = center.z + Mathf.Sin(a) * r;
                float clump = Mathf.PerlinNoise(x * 0.35f + 90, z * 0.35f + 40);
                if (clump < k.R(0.15f, 0.6f) || !allowed(x, z)) continue;
                Vector3 p = TerrainGen.At(x, z, -0.02f);
                float yaw = k.R(0, 6.2832f), h = k.R(0.14f, 0.38f) * (0.6f + clump), w = k.R(0.006f, 0.013f);
                Vector3 side = new(Mathf.Cos(yaw) * w, 0, Mathf.Sin(yaw) * w), lean = new Vector3(-Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * h * k.R(0.1f, 0.65f);
                Vector3 mid = p + Vector3.up * h * 0.55f + lean * 0.35f, tip = p + Vector3.up * h + lean;
                var m = k.R(0, 1) < 0.72f ? g1 : g2;
                Vector3 n = (Vector3.up * 1.6f + lean).normalized;
                k.Quad(m, p - side, mid - side * 0.75f, mid + side * 0.75f, p + side, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, n);
                k.Quad(m, mid - side * 0.75f, tip, tip, mid + side * 0.75f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, n);
                if (k.R(0, 1) > 0.013f * clump * 2f) continue;
                bool poppy = k.R(0, 1) < 0.7f;
                Vector3 top = p + Vector3.up * k.R(0.32f, 0.55f);
                k.Quad(g1, p - side * 0.7f, top - side * 0.5f, top + side * 0.5f, p + side * 0.7f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                int petals = poppy ? 5 : 9; float size = poppy ? 0.052f : 0.028f;
                for (int j = 0; j < petals; j++)
                {
                    var q = Quaternion.Euler(0, j * 360f / petals, 0) * Quaternion.Euler(poppy ? -38 : -8, 0, 0);
                    Vector3 f = q * Vector3.forward * size, s = q * Vector3.right * size * (poppy ? 0.7f : 0.28f);
                    k.Quad(poppy ? red : white, top, top + f * 0.6f - s, top + f * 1.15f, top + f * 0.6f + s, Vector2.zero, Vector2.up, Vector2.one, Vector2.right, (Vector3.up + f * 4).normalized);
                }
            }
            var go = k.Build(name, parent, GameLayers.Past, "plants", false, false);
            go.AddComponent<PastObject>().Collect();
            return go;
        }

        /// <summary>Su kenarında kurumuş sazlar (bugün).</summary>
        public static void Reeds(Transform parent, int count, int seed)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var m = Mats.Plain("KuruSaz", new Color(0.46f, 0.40f, 0.28f), 0.35f, 0, Era.Always, null, true);
            for (int c = 0; c < count; c++)
            {
                float x = R(-66, 66), z = R(-94, -24);
                float y = TerrainGen.Height(x, z);
                if (y < -1.9f || y > 0.1f || (Mathf.Abs(x) < 5f && z > -46f)) continue;
                var k = new MeshKit { Rng = rng };
                int n = rng.Next(28, 75);
                for (int i = 0; i < n; i++)
                {
                    float px = x + R(-1.3f, 1.3f), pz = z + R(-1.3f, 1.3f), h = R(0.6f, 2.0f), w = R(0.006f, 0.014f), yaw = R(0, 6.28f);
                    Vector3 p = TerrainGen.At(px, pz, -0.05f), s = new(Mathf.Cos(yaw) * w, 0, Mathf.Sin(yaw) * w), l = new Vector3(R(-1, 1), 0, R(-1, 1)) * h * R(0.05f, 0.45f);
                    Vector3 a = p + Vector3.up * h * 0.6f + l * 0.3f, t = p + Vector3.up * h * (R(0, 1) < 0.25f ? 0.5f : 1f) + l;
                    k.Quad(m, p - s, a - s, a + s, p + s); k.Quad(m, a - s, t - s * 0.4f, t + s * 0.4f, a + s);
                }
                k.Build("Saz", parent, 0, "plants", false, false);
            }
        }
    }
}
