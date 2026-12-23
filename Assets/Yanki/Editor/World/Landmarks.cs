using System.Collections.Generic;
using UnityEngine;
using Opening = Yanki.EditorTools.MeshKit.Opening;

namespace Yanki.EditorTools
{
    /// <summary>Tek seferlik yapılar: taş köprü, saat kulesi, istinat duvarı, uzaktaki baraj, sandal.</summary>
    public static class Landmarks
    {
        // ------------------------------------------------------------------ köprü

        public const float BridgeA = -43.5f, BridgeB = -20.5f, BridgeMid = -32f, GapHalf = 4.6f;
        static float Deck(float z)
        {
            float t = Mathf.InverseLerp(BridgeA, BridgeB, z);
            return Mathf.Lerp(0.62f, 1.38f, t) + Mathf.Sin(t * Mathf.PI) * 1.25f;
        }

        static float Under(float z)
        {
            float q = (z - BridgeMid) / 5.2f;
            return Mathf.Abs(q) >= 1f ? -4.2f : Mathf.Lerp(-2.9f, Deck(BridgeMid) - 0.75f, Mathf.Sqrt(1f - q * q));
        }

        static void BridgePart(MeshKit k, Material side, Material top, float z0, float z1, bool brokenStart, bool brokenEnd)
        {
            const float hw = 1.75f, wall = 0.32f, par = 0.85f;
            int n = Mathf.CeilToInt((z1 - z0) / 0.45f);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(z0, z1, i / (float)n), b = Mathf.Lerp(z0, z1, (i + 1f) / n);
                float ya = Deck(a), yb = Deck(b), ua = Under(a), ub = Under(b);
                k.Quad(top, new(-hw, ya, a), new(-hw, yb, b), new(hw, yb, b), new(hw, ya, a), new(-hw, a), new(-hw, b), new(hw, b), new(hw, a));
                k.Quad(side, new(hw, ua, a), new(hw, ub, b), new(-hw, ub, b), new(-hw, ua, a), new(hw, a), new(hw, b), new(-hw, b), new(-hw, a));
                float edge = brokenEnd ? (z1 - b) : brokenStart ? (a - z0) : 9f;
                float ph = par * Mathf.Clamp01(edge * 0.55f + 0.05f) * (brokenEnd || brokenStart ? k.R(0.75f, 1f) : 1f);
                foreach (float s in new[] { -1f, 1f })
                {
                    float o = s * (hw + wall / 2), xo = s * (hw + wall), xi = s * hw;
                    Vector3 A(float x, float y, float z) => new(x, y, z);
                    if (s > 0) k.Quad(side, A(xo, ua, a), A(xo, ya + ph, a), A(xo, yb + ph, b), A(xo, ub, b), new(a, ua), new(a, ya + ph), new(b, yb + ph), new(b, ub));
                    else k.Quad(side, A(xo, ub, b), A(xo, yb + ph, b), A(xo, ya + ph, a), A(xo, ua, a), new(-b, ub), new(-b, yb + ph), new(-a, ya + ph), new(-a, ua));
                    if (s > 0) k.Quad(side, A(xi, yb, b), A(xi, yb + ph, b), A(xi, ya + ph, a), A(xi, ya, a), new(-b, 0), new(-b, ph), new(-a, ph), new(-a, 0));
                    else k.Quad(side, A(xi, ya, a), A(xi, ya + ph, a), A(xi, yb + ph, b), A(xi, yb, b), new(a, 0), new(a, ph), new(b, ph), new(b, 0));
                    k.Box(side, new Vector3(o, (ya + yb) / 2 + ph + 0.05f, (a + b) / 2), new Vector3(wall + 0.1f, 0.13f, b - a + 0.01f), Quaternion.Euler(-Mathf.Atan2(yb - ya, b - a) * Mathf.Rad2Deg, 0, 0), 1, brokenEnd || brokenStart ? 0.03f : 0.006f);
                }
            }
            void Face(float z, bool forward)
            {
                float y = Deck(z), u = Under(z), x = hw + wall;
                if (forward) k.Quad(side, new(x, u, z), new(x, y, z), new(-x, y, z), new(-x, u, z)); else k.Quad(side, new(-x, u, z), new(-x, y, z), new(x, y, z), new(x, u, z));
            }
            Face(z0, false); Face(z1, true);
        }

        public static void Bridge(Transform parent)
        {
            var root = new GameObject("Tas Kopru").transform; root.SetParent(parent, false);
            var now = new MeshKit { Rng = new System.Random(3) };
            var sideN = Mats.Surface("old_stone_wall", Era.Now); var topN = Mats.Surface("cobblestone_floor_08", Era.Now);
            BridgePart(now, sideN, topN, BridgeA, BridgeMid - GapHalf, false, true);
            BridgePart(now, sideN, topN, BridgeMid + GapHalf, BridgeB, true, false);
            for (int i = 0; i < 34; i++)
                now.Box(sideN, new Vector3(now.R(-2.6f, 2.6f), now.R(-2.7f, -1.5f), BridgeMid + now.R(-3.6f, 3.6f)), Vector3.one * now.R(0.4f, 1.1f), Quaternion.Euler(now.R(0, 360), now.R(0, 360), 0), 1, 0.09f);
            var stub = now.Build("Simdi", root, GameLayers.World, "landmarks", true);
            stub.AddComponent<SurfaceTag>().kind = SurfaceKind.Stone;

            var past = new MeshKit { Rng = new System.Random(4) };
            BridgePart(past, Mats.Surface("old_stone_wall", Era.Past), Mats.Surface("cobblestone_floor_08", Era.Past), BridgeA, BridgeB, false, false);
            past.Build("1971", root, GameLayers.Past, "landmarks").AddComponent<PastObject>().Collect();

            // Orta açıklık: yalnızca hatırada üstüne basılır.
            var mid = new MeshKit();
            BridgePart(mid, sideN, topN, BridgeMid - GapHalf - 0.1f, BridgeMid + GapHalf + 0.1f, false, false);
            var solid = mid.Build("Orta Aciklik (gecmis)", root, GameLayers.World, "landmarks", true);
            Object.DestroyImmediate(solid.GetComponent<MeshRenderer>());
            solid.AddComponent<SurfaceTag>().kind = SurfaceKind.Stone;
            // Engel ayrı nesnede durur: NavMeshSurface, NavMeshObstacle taşıyan nesneyi yürünebilir saymaz.
            var ob = new GameObject("Yol engeli").AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.transform.SetParent(solid.transform, false);
            ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.carving = true; ob.carveOnlyStationary = false;
            ob.center = new Vector3(0, 2f, BridgeMid); ob.size = new Vector3(4f, 3.5f, GapHalf * 2f);
            var probe = new GameObject("Olcum").transform; probe.SetParent(solid.transform, false); probe.position = new Vector3(0, 2f, BridgeMid);
            var ts = solid.AddComponent<TimeSolid>();
            Wire.Set(ts, ("era", TimeSolid.Era.Past), ("solids", new Collider[] { solid.GetComponent<MeshCollider>() }), ("blocker", ob), ("probe", probe));
        }

        // ------------------------------------------------------------------ saat kulesi

        public const float TowerRise = 2.4f, Inner = 6.6f, Wall = 0.95f, StairW = 1.35f;
        public const int Runs = 7;
        public static float TowerTop => Runs * TowerRise;

        public static Transform Tower(Transform parent, Vector3 at)
        {
            var root = new GameObject("Saat Kulesi").transform; root.SetParent(parent, false); root.position = at;
            foreach (var era in new[] { Era.Now, Era.Past })
            {
                var k = new MeshKit { Rng = new System.Random(8) };
                TowerShell(k, era);
                var go = k.Build(era == Era.Now ? "Simdi" : "1971", root, era == Era.Now ? GameLayers.World : GameLayers.Past, "landmarks");
                if (era == Era.Past) go.AddComponent<PastObject>().Collect();
            }
            TowerColliders(root);
            return root;
        }

        static readonly Vector2[] corner = { new(-1, -1), new(-1, 1), new(1, 1), new(1, -1) };

        static void TowerShell(MeshKit k, Era era)
        {
            var stone = Mats.Surface("old_stone_wall", era); var inner = Mats.Surface("stone_wall_04", era);
            var step = Mats.Surface("monastery_stone_floor", era); var wood = Mats.Surface(era == Era.Now ? "weathered_planks" : "medieval_wood", era);
            float o = Inner + Wall * 2, h = TowerTop;
            for (int i = 0; i < 4; i++)
            {
                k.M = Matrix4x4.Rotate(Quaternion.Euler(0, -90 * i, 0)) * Matrix4x4.Translate(new Vector3(-o / 2, 0, -o / 2 + Wall / 2));
                var ops = new List<Opening>();
                if (i == 0) ops.Add(new Opening(o / 2 - 0.85f, o / 2 + 0.85f, 0, 2.7f));
                for (int f = 0; f < 3; f++) ops.Add(new Opening(o / 2 - 0.35f, o / 2 + 0.35f, 4.3f + f * 4.3f, 6.2f + f * 4.3f));
                k.Wall(stone, inner, stone, o, Wall, ops, _ => h, 1.2f, -0.6f);
                foreach (float y in new[] { 0.3f, 6.9f, h - 0.15f }) k.Box(stone, new Vector3(o / 2, y, -Wall / 2 - 0.08f), new Vector3(o + 0.35f, 0.42f, 0.3f), null, 0, 0.01f);
                for (float y = 0.4f; y < h; y += 0.55f) k.Box(stone, new Vector3(0.18f, y, 0.1f), new Vector3(0.75f, 0.5f, 1.2f), null, 1, 0.012f);
                Clock(k, new Vector3(o / 2, h - 3.2f, -Wall / 2 - 0.05f), 1.25f, era);
            }
            k.M = Matrix4x4.identity;
            float half = Inner / 2, mid = half - StairW / 2, run = Inner - StairW * 2;
            for (int r = 0; r < Runs; r++)
            {
                Vector2 a = corner[r % 4], b = corner[(r + 1) % 4];
                Vector3 pa = new(a.x * mid, r * TowerRise, a.y * mid), pb = new(b.x * mid, (r + 1) * TowerRise, b.y * mid);
                Vector3 dir = new Vector3(pb.x - pa.x, 0, pb.z - pa.z).normalized;
                var rot = Quaternion.LookRotation(dir);
                if (r > 0) k.Box(step, pa - Vector3.up * 0.12f, new Vector3(StairW, 0.24f, StairW));
                const int steps = 12;
                for (int i = 0; i < steps; i++)
                {
                    float t = (i + 0.5f) / steps, y = r * TowerRise + (i + 1) * TowerRise / steps;
                    k.Box(step, pa + dir * (StairW / 2 + run * t) + Vector3.up * (y - r * TowerRise - 0.13f), new Vector3(StairW, 0.26f, run / steps + 0.02f), rot, 0, 0.006f);
                }
                Vector3 side = Vector3.Cross(Vector3.up, dir);                         // iç kenar korkuluğu
                if (Vector3.Dot(side, pa) > 0) side = -side;
                Vector3 e0 = pa + dir * (StairW / 2) + side * (StairW / 2 - 0.05f), e1 = pb - dir * (StairW / 2) + side * (StairW / 2 - 0.05f);
                k.Beam(wood, e0 + Vector3.up * 0.95f, e1 + Vector3.up * 0.95f, 0.08f, 0.1f, 0.006f);
                for (int i = 0; i <= 4; i++) { Vector3 p = Vector3.Lerp(e0, e1, i / 4f); k.Beam(wood, p, p + Vector3.up * 0.95f, 0.07f, 0.07f, 0.005f); }
            }
            // Üst kat: merdiven boşluğu doğu duvarında
            var plank = Mats.Surface(era == Era.Now ? "weathered_brown_planks" : "raw_wooden_floor_01", era);
            foreach (var (c, s) in TopSlabs()) k.Box(plank, c, s, null, 0);
            for (int i = 0; i < 4; i++)
            {
                k.M = Matrix4x4.Rotate(Quaternion.Euler(0, -90 * i, 0));
                k.Box(stone, new Vector3(0, h + 0.5f, -o / 2 + 0.25f), new Vector3(o, 1.0f, 0.42f), null, 0);
                k.Box(stone, new Vector3(0, h + 1.05f, -o / 2 + 0.25f), new Vector3(o + 0.1f, 0.14f, 0.6f), null, 0);
                k.Box(stone, new Vector3(-o / 2 + 0.5f, h + 1.9f, -o / 2 + 0.5f), new Vector3(0.95f, 3.8f, 0.95f), null, 1, 0.01f);
                k.Beam(wood, new Vector3(-o / 2, h + 3.9f, -o / 2 + 0.4f), new Vector3(o / 2, h + 3.9f, -o / 2 + 0.4f), 0.35f, 0.3f);
                float e = o / 2 + 0.5f;
                Vector3 apex = new(0, h + 7.6f, 0);
                var tiles = Mats.Surface("clay_roof_tiles_02", era);
                if (era == Era.Past) k.Tri(tiles, new(-e, h + 4.05f, -e), apex, new(e, h + 4.05f, -e), new(0, 0), new(e, 5.8f), new(2 * e, 0));
                else for (int j = 0; j < 4; j++) k.Beam(wood, new Vector3(Mathf.Lerp(-e, e, j / 3f), h + 4.05f, -e), Vector3.Lerp(new Vector3(0, h + 7.6f, 0), new Vector3(0, h + 4, 0), 0.02f * j), 0.14f, 0.18f, 0.01f);
            }
            k.M = Matrix4x4.identity;
        }

        static IEnumerable<(Vector3, Vector3)> TopSlabs()
        {
            float half = Inner / 2, y = TowerTop - 0.12f, hole = half - StairW, z0 = -half + StairW, z1 = half - StairW - 0.35f;
            yield return (new Vector3((-half + hole) / 2, y, 0), new Vector3(half + hole, 0.24f, Inner));
            yield return (new Vector3((hole + half) / 2, y, (-half + z0) / 2), new Vector3(StairW, 0.24f, z0 + half));
            yield return (new Vector3((hole + half) / 2, y, (z1 + half) / 2), new Vector3(StairW, 0.24f, half - z1));
        }

        static void Clock(MeshKit k, Vector3 c, float r, Era era)
        {
            var saved = k.M;
            k.M = k.M * Matrix4x4.Translate(c);
            var face = Mats.Plain("SaatKadrani", new Color(0.62f, 0.6f, 0.52f), 0.5f, 0, era, era == Era.Past ? new Color(2.4f, 1.7f, 0.9f) : null, false, 0.35f);
            var iron = Mats.Plain("SaatDemiri", new Color(0.03f, 0.03f, 0.03f), 0.45f, 0.6f, era);
            const int n = 36;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2, b = (i + 1f) / n * Mathf.PI * 2;
                Vector3 pa = new(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0), pb = new(Mathf.Sin(b) * r, Mathf.Cos(b) * r, 0);
                k.Tri(face, Vector3.zero, pa, pb, Vector2.zero, pa, pb);
                k.Beam(iron, pa, pb, 0.12f, 0.12f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2; Vector3 d = new(Mathf.Sin(a), Mathf.Cos(a), 0);
                k.Beam(iron, d * r * 0.76f - Vector3.forward * 0.02f, d * r * 0.92f - Vector3.forward * 0.02f, i % 3 == 0 ? 0.09f : 0.05f, 0.03f);
            }
            void Hand(float deg, float len, float w) { float a = deg * Mathf.Deg2Rad; k.Beam(iron, Vector3.back * 0.05f, new Vector3(Mathf.Sin(a) * len, Mathf.Cos(a) * len, -0.05f), w, 0.03f); }
            Hand(98f, r * 0.5f, 0.09f); Hand(102f, r * 0.78f, 0.06f);                   // 03:17'de durmuş
            k.M = saved;
        }

        static void TowerColliders(Transform root)
        {
            var c = new GameObject("Carpisma") { layer = GameLayers.World }; c.transform.SetParent(root, false);
            void Box(Vector3 center, Vector3 size, Quaternion rot, SurfaceKind kind = SurfaceKind.Stone)
            {
                var g = new GameObject("b") { layer = GameLayers.World }; g.transform.SetParent(c.transform, false);
                g.transform.localPosition = center; g.transform.localRotation = rot;
                g.AddComponent<BoxCollider>().size = size; g.AddComponent<SurfaceTag>().kind = kind;
            }
            float o = Inner + Wall * 2, h = TowerTop, wc = Inner / 2 + Wall / 2;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, -90 * i, 0);
                if (i == 0)
                {
                    float side = (o - 1.7f) / 2;
                    Box(new Vector3(-0.85f - side / 2, h / 2, -wc), new Vector3(side, h + 1.2f, Wall), q);
                    Box(new Vector3(0.85f + side / 2, h / 2, -wc), new Vector3(side, h + 1.2f, Wall), q);
                    Box(new Vector3(0, 2.1f + (h - 2.1f) / 2, -wc), new Vector3(1.7f, h - 2.1f, Wall), q);
                }
                else Box(q * new Vector3(0, h / 2, -wc), new Vector3(o, h + 1.2f, Wall), q);
                Box(q * new Vector3(0, h + 1.2f, -wc), new Vector3(o, 2.4f, 0.5f), q);
            }
            float half = Inner / 2, mid = half - StairW / 2, run = Inner - StairW * 2;
            for (int r = 0; r < Runs; r++)
            {
                Vector2 a = corner[r % 4], b = corner[(r + 1) % 4];
                Vector3 pa = new(a.x * mid, r * TowerRise, a.y * mid), pb = new(b.x * mid, (r + 1) * TowerRise, b.y * mid);
                Vector3 dir = new Vector3(pb.x - pa.x, 0, pb.z - pa.z).normalized;
                if (r > 0) Box(pa - Vector3.up * 0.12f, new Vector3(StairW, 0.24f, StairW), Quaternion.identity);
                Vector3 s0 = pa + dir * (StairW / 2 - 0.05f), s1 = pb - dir * (StairW / 2 - 0.05f);
                var rot = Quaternion.LookRotation(s1 - s0);
                Box((s0 + s1) / 2 - rot * Vector3.up * 0.12f, new Vector3(StairW, 0.24f, Vector3.Distance(s0, s1)), rot);
                Vector3 side = Vector3.Cross(Vector3.up, dir); if (Vector3.Dot(side, pa) > 0) side = -side;
                Box((s0 + s1) / 2 + side * (StairW / 2) + Vector3.up * 0.5f, new Vector3(0.08f, 1.1f, Vector3.Distance(s0, s1)), rot);
            }
            foreach (var (p, s) in TopSlabs()) Box(p, s, Quaternion.identity, SurfaceKind.Wood);
            float hx = half - StairW;                                                   // üst katta boşluğun korkuluğu
            Box(new Vector3(hx, h + 0.5f, 0.2f), new Vector3(0.1f, 1f, Inner - StairW * 1.3f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ istinat duvarı, baraj, sandal

        public static void Retaining(Transform parent, float x0, float x1)
        {
            var k = new MeshKit { Rng = new System.Random((int)(x0 * 7)) };
            var m = Mats.Surface("mossy_stone_wall", Era.Always); var cap = Mats.Surface("old_stone_wall", Era.Always);
            float len = x1 - x0;
            k.M = Matrix4x4.Translate(new Vector3(x0, 0, 36.3f));
            k.Wall(m, m, cap, len, 0.7f, new List<Opening>(), x => 7.6f + 0.35f * Mathf.PerlinNoise(x * 0.3f, x0), 0.8f, -1.2f);
            var go = k.Build("Istinat Duvari", parent, GameLayers.World, "landmarks", true);
            go.AddComponent<SurfaceTag>();
        }

        public static void Dam(Transform parent)
        {
            var k = new MeshKit { Rng = new System.Random(5) };
            var c = Mats.Surface("concrete_wall_008", Era.Always, new Color(0.7f, 0.7f, 0.7f));
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.Lerp(-32, 32, i / 24f) * Mathf.Deg2Rad, b = Mathf.Lerp(-32, 32, (i + 1) / 24f) * Mathf.Deg2Rad;
                Vector3 P(float t, float r, float y) => new(Mathf.Sin(t) * r, y, Mathf.Cos(t) * r);
                k.Quad(c, P(a, 200, -20), P(a, 190, 26), P(b, 190, 26), P(b, 200, -20));
                k.Quad(c, P(a, 190, 26), P(a, 183, 26), P(b, 183, 26), P(b, 190, 26));
                k.Quad(c, P(b, 183, -20), P(b, 183, 26), P(a, 183, 26), P(a, 183, -20));
            }
            var go = k.Build("Baraj", parent, 0, "landmarks", false, false);
            go.transform.SetPositionAndRotation(new Vector3(0, 0, -395), Quaternion.identity);
        }

        /// <summary>Ahşap sandal: kaburga kesitlerinden örülmüş gövde.</summary>
        public static GameObject Boat(Transform parent, string name, Era era, bool wreck = false)
        {
            var k = new MeshKit { Rng = new System.Random(wreck ? 5 : 2) };
            var wood = Mats.Surface(wreck ? "weathered_planks" : "weathered_brown_planks", era, wreck ? new Color(0.5f, 0.47f, 0.42f) : new Color(0.62f, 0.72f, 0.74f), 1f, 1f, wreck ? "_wreck" : "_boat");
            var rim = Mats.Surface("old_planks_02", era);
            const int n = 18, m = 7; const float L = 4.6f;
            Vector3 Rib(int i, int j, float inset)
            {
                float t = i / (float)n, s = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI);
                float halfW = 0.78f * Mathf.Pow(Mathf.Clamp01(s * 1.25f), 0.6f) - inset, depth = 0.55f + 0.32f * Mathf.Pow(Mathf.Abs(t - 0.5f) * 2, 2.4f);
                float u = j / (float)m * 2f - 1f, prof = Mathf.Pow(Mathf.Abs(u), 2.3f);
                float keel = 0.16f * Mathf.Pow(Mathf.Abs(t - 0.5f) * 2, 3f);
                return new Vector3(Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 0.7f) * Mathf.Max(0.02f, halfW), keel + prof * depth + inset, (t - 0.5f) * L);
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    if (wreck && k.R(0, 1) < 0.17f) continue;
                    float u0 = j / (float)m * 1.7f, u1 = (j + 1f) / m * 1.7f, v0 = i / (float)n * L, v1 = (i + 1f) / n * L;
                    k.Quad(wood, Rib(i, j, 0), Rib(i, j + 1, 0), Rib(i + 1, j + 1, 0), Rib(i + 1, j, 0), new(u0, v0), new(u1, v0), new(u1, v1), new(u0, v1));
                    k.Quad(wood, Rib(i + 1, j, 0.035f), Rib(i + 1, j + 1, 0.035f), Rib(i, j + 1, 0.035f), Rib(i, j, 0.035f), new(u0, v1), new(u1, v1), new(u1, v0), new(u0, v0));
                }
            for (int i = 0; i < n; i++)
            {
                if (wreck && k.R(0, 1) < 0.2f) continue;
                k.Beam(rim, Rib(i, 0, 0), Rib(i + 1, 0, 0), 0.07f, 0.06f); k.Beam(rim, Rib(i, m, 0), Rib(i + 1, m, 0), 0.07f, 0.06f);
                if (i % 2 == 1) for (int j = 0; j < m; j++) k.Beam(rim, Rib(i, j, 0.05f), Rib(i, j + 1, 0.05f), 0.05f, 0.04f);
            }
            if (!wreck)
            {
                foreach (float z in new[] { -1.15f, 0.05f, 1.2f }) k.Box(rim, new Vector3(0, 0.42f, z), new Vector3(1.38f - Mathf.Abs(z) * 0.18f, 0.045f, 0.27f), null, 0);
                foreach (float s in new[] { -1f, 1f }) { k.Beam(rim, new Vector3(s * 0.55f, 0.52f, -0.9f), new Vector3(s * 0.45f, 0.6f, 1.6f), 0.05f, 0.05f); k.Box(rim, new Vector3(s * 0.44f, 0.61f, 1.85f), new Vector3(0.17f, 0.03f, 0.65f), null, 2); }
            }
            return k.Build(name, parent, GameLayers.World, "landmarks");
        }
    }
}
