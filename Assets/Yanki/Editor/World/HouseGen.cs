using System;
using System.Collections.Generic;
using UnityEngine;
using Opening = Yanki.EditorTools.MeshKit.Opening;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Bir evin iki halini aynı temelden üretir: bu geceki harabe ve 1971'deki sağlam ev (taş zemin kat,
    /// ahşap karkaslı çıkmalı üst kat, alaturka kiremit çatı). Çarpışma kutuları ikisi için ortaktır.
    /// </summary>
    public static class HouseGen
    {
        public class Spec
        {
            public string name;
            public float x, z, yaw, w = 8f, d = 7f, h = 2.9f, ruin = 0.6f;
            public bool upper = true, backDoor;
            public float doorAt = 0.5f, doorWidth = 1.15f;
            public int seed = 1;
            public Color plaster = Color.white;
            public string stone = "rustic_stone_wall_02";
            public bool partition;
            public float? groundY;
        }

        public class House { public GameObject root, now, past; public Transform t; public Vector3 At(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z)); }

        const float Thick = 0.48f;

        public static House Build(Transform parent, Spec s)
        {
            var root = new GameObject(s.name) { layer = GameLayers.World };
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(new Vector3(s.x, s.groundY ?? TerrainGen.Height(s.x, s.z), s.z), Quaternion.Euler(0, s.yaw, 0));
            var walls = Layout(s);
            var house = new House { root = root, t = root.transform };
            house.now = BlenderModel(s, root.transform) ?? Ruin(s, walls, root.transform);
            house.past = Intact(s, walls, root.transform);
            Colliders(s, walls, root.transform);
            return house;
        }

        struct WallDef { public Vector3 start; public float yaw, length; public List<Opening> ops; public bool front; public Matrix4x4 Matrix(float y = 0) => Matrix4x4.TRS(start + Vector3.up * y, Quaternion.Euler(0, yaw, 0), Vector3.one); }

        const float DoorTop = 2.6f;   // duvarlar zeminin 0,4 m altından başlar; net geçiş 2,2 m

        static List<WallDef> Layout(Spec s)
        {
            float w = s.w, d = s.d, hw = w / 2, hd = d / 2;
            var list = new List<WallDef>();
            List<Opening> Windows(float len, float from, float to)
            {
                var l = new List<Opening>();
                int n = Mathf.Max(0, Mathf.FloorToInt((to - from) / 2.3f));
                for (int i = 0; i < n; i++)
                {
                    float c = Mathf.Lerp(from, to, (i + 0.5f) / n);
                    l.Add(new Opening(c - 0.45f, c + 0.45f, 0.95f, 2.15f));
                }
                return l;
            }
            float door = w * s.doorAt, dw = s.doorWidth / 2;
            var front = new List<Opening> { new(door - dw, door + dw, 0f, DoorTop) };
            front.AddRange(Windows(w, 0.5f, door - dw - 0.3f));
            front.AddRange(Windows(w, door + dw + 0.3f, w - 0.5f));
            list.Add(new WallDef { start = new(-hw, 0, -hd), yaw = 0, length = w, ops = front, front = true });
            list.Add(new WallDef { start = new(hw, 0, -hd), yaw = -90, length = d, ops = Windows(d, 0.7f, d - 0.7f) });
            var back = s.backDoor ? new List<Opening> { new(w * 0.5f - 0.6f, w * 0.5f + 0.6f, 0f, DoorTop) } : Windows(w, w * 0.3f, w * 0.7f);
            list.Add(new WallDef { start = new(hw, 0, hd), yaw = 180, length = w, ops = back });
            list.Add(new WallDef { start = new(-hw, 0, hd), yaw = 90, length = d, ops = Windows(d, 0.7f, d - 0.7f) });
            if (s.partition) list.Add(new WallDef { start = new(-hw + w * 0.62f, 0, -hd), yaw = -90, length = d, ops = new List<Opening> { new(d * 0.5f - 0.65f, d * 0.5f + 0.65f, 0, DoorTop) } });
            return list;
        }

        // ------------------------------------------------------------------ Blender

        // Blender'daki malzeme adı -> oyundaki kaplama. Tools/Blender/ev.py aynı adları yazar.
        static Material Surface(string slot, Spec s) => slot switch
        {
            "bl_tas" => Mats.Surface(s.stone, Era.Now),
            "bl_yosun" => Mats.Surface("mossy_stone_wall", Era.Now, null, 1f, 0.25f, "_Kuru"),   // duvar tepesi: az camurlu, parlamaz
            "bl_siva" => Mats.Surface("damaged_plaster", Era.Now, new Color(0.72f, 0.72f, 0.66f)),
            "bl_ahsap" => Mats.Surface("weathered_planks", Era.Now, new Color(0.55f, 0.52f, 0.48f)),
            "bl_kiremit" => Mats.Surface("clay_roof_tiles_02", Era.Now, new Color(0.6f, 0.5f, 0.45f)),
            "bl_doseme" => Mats.Surface("weathered_brown_planks", Era.Now, new Color(0.6f, 0.56f, 0.5f)),
            _ => Mats.Surface("brown_mud_rocks_01", Era.Now)
        };

        const float DistanceBias = 1f;   // uzaktaki ev bir kademe erken sadeleşir

        /// <summary>Evin Blender'da yapılmış harabesi varsa onu yerleştirir, yoksa null döner ve ev kodla kurulur. Çarpışma kutuları değişmez.</summary>
        public static GameObject BlenderModel(Spec s, Transform parent)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Mats.Art + "Blender/" + s.name.Replace(" ", "") + ".fbx");
            if (!asset) return null;
            var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = "Simdi";
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                r.gameObject.layer = GameLayers.World;
                r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => Surface(m ? m.name : "", s));
                // Gölge, her ışık için evi bir kez daha çizdirir. Göz ayrıntılı taşları görür, gölgeyi "Golge" adlı sade gövde düşürür.
                bool shadow = r.name == "Golge";
                r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.meshLodSelectionBias = DistanceBias;
            }
            return go;
        }

        // ------------------------------------------------------------------ bu gece

        static GameObject Ruin(Spec s, List<WallDef> walls, Transform parent)
        {
            var k = new MeshKit { Rng = new System.Random(s.seed) };
            var stone = Mats.Surface(s.stone, Era.Now);
            var inner = Mats.Surface("damaged_plaster", Era.Now, new Color(0.72f, 0.72f, 0.66f));
            var cap = Mats.Surface("mossy_stone_wall", Era.Now);
            var wood = Mats.Surface("weathered_planks", Era.Now, new Color(0.55f, 0.52f, 0.48f));
            var tileM = Mats.Surface("clay_roof_tiles_02", Era.Now, new Color(0.6f, 0.5f, 0.45f));
            float seed = s.seed * 13.7f;
            int tall = k.Rng.Next(4);
            for (int i = 0; i < walls.Count; i++)
            {
                var wd = walls[i];
                k.M = wd.Matrix();
                int wi = i;
                float Top(float x)
                {
                    float n = Mathf.PerlinNoise(x * 0.42f + seed, wi * 3.3f) * 0.75f + Mathf.PerlinNoise(x * 1.9f + seed, wi * 5.1f) * 0.25f;
                    float t = Mathf.Lerp(s.h + 0.35f, 1.35f, Mathf.Clamp01(n * 1.5f - 0.35f) * s.ruin * 1.35f);
                    float corner = Mathf.Min(x, wd.length - x);                   // köşeler daha sağlam kalır
                    t = Mathf.Max(t, Mathf.Lerp(s.h * 0.95f, 1.35f, corner / 1.6f));
                    if (s.upper && (wi == tall || wi == (tall + 1) % 4))          // bir köşede üst kattan parça kalmış
                    {
                        float c = wi == tall ? wd.length - x : x;
                        t = Mathf.Max(t, Mathf.Lerp(s.h + 2.5f, 1.5f, c / 3.6f) + (n - 0.5f) * 0.9f);
                    }
                    return Mathf.Round(t / 0.21f) * 0.21f + (n - 0.5f) * 0.09f;
                }
                k.Wall(stone, inner, cap, wd.length, wi == 4 ? 0.2f : Thick, wd.ops, Top, 0.34f, -0.4f);
                foreach (var o in wd.ops)                                          // çürümüş kasa ve lento
                {
                    if (Top((o.x0 + o.x1) / 2) + 0.4f < o.y1) continue;
                    k.Beam(wood, new Vector3(o.x0 - 0.2f, o.y1 - 0.36f, 0), new Vector3(o.x1 + 0.2f, o.y1 - 0.34f, 0), Thick * 0.9f, 0.13f, 0.012f);
                    if (o.y0 > 0.1f && k.R(0, 1) < 0.6f) k.Beam(wood, new Vector3(o.x0 + 0.03f, o.y0 - 0.4f, -0.12f), new Vector3(o.x0 + 0.05f, o.y1 - 0.42f, -0.12f), 0.08f, 0.09f, 0.008f, k.R(-4, 4));
                }
            }
            k.M = Matrix4x4.identity;
            float hw = s.w / 2 - 0.5f, hd = s.d / 2 - 0.5f;
            // Çöken çatının kirişleri ve kiremitleri
            int beams = Mathf.RoundToInt(3 + s.ruin * 7);
            for (int i = 0; i < beams; i++)
            {
                float x = k.R(-hw, hw), z = k.R(-hd, hd);
                bool leaning = k.R(0, 1) < 0.5f;
                Vector3 a = new(x, 0.1f, z), b = leaning ? new Vector3(Mathf.Sign(x) * hw, k.R(1.5f, 2.7f), z + k.R(-1, 1)) : a + new Vector3(k.R(-2.4f, 2.4f), k.R(0f, 0.3f), k.R(-2f, 2f));
                if (Mathf.Abs(z) < 0.9f && s.partition) continue;
                k.Beam(wood, a, b, k.R(0.11f, 0.18f), k.R(0.12f, 0.2f), 0.02f, k.R(-20, 20));
            }
            for (int i = 0; i < 26 * s.ruin; i++)
                k.Box(k.R(0, 1) < 0.65f ? tileM : cap, new Vector3(k.R(-hw, hw), k.R(0f, 0.08f), k.R(-hd, hd)), new Vector3(k.R(0.15f, 0.42f), k.R(0.03f, 0.14f), k.R(0.15f, 0.36f)), Quaternion.Euler(k.R(-22, 22), k.R(0, 360), k.R(-22, 22)), 1, 0.02f);
            // Duvar dibine yığılmış taşlar
            for (int i = 0; i < 46 * s.ruin; i++)
            {
                var wd = walls[k.Rng.Next(4)];
                Vector3 p = wd.Matrix().MultiplyPoint3x4(new Vector3(k.R(0, wd.length), 0, -k.R(0.3f, 1.1f)));
                bool atDoor = Mathf.Abs(p.x - (-s.w / 2 + s.w * s.doorAt)) < 1.1f && p.z < 0;
                if (atDoor) continue;
                float q = k.R(0.14f, 0.42f);
                k.Box(k.R(0, 1) < 0.5f ? cap : stone, p + Vector3.up * q * 0.2f, new Vector3(q * k.R(1, 1.6f), q * 0.8f, q), Quaternion.Euler(k.R(-18, 18), k.R(0, 360), k.R(-18, 18)), 1, q * 0.14f);
            }
            k.Box(Mats.Surface("weathered_brown_planks", Era.Now, new Color(0.6f, 0.56f, 0.5f)), new Vector3(0, -0.02f, 0), new Vector3(s.w - 0.9f, 0.08f, s.d - 0.9f), null, 0);
            return k.Build("Simdi", parent, GameLayers.World, "houses");
        }

        // ------------------------------------------------------------------ 1971

        static GameObject Intact(Spec s, List<WallDef> walls, Transform parent)
        {
            var k = new MeshKit { Rng = new System.Random(s.seed + 77) };
            var stone = Mats.Surface(s.stone, Era.Past);
            var plasterIn = Mats.Whitewash("KirecSiva", "clay_plaster", new Color(0.86f, 0.80f, 0.68f), new Color(0.42f, 0.33f, 0.21f));
            var plasterOut = Mats.Surface("plastered_stone_wall", Era.Past, s.plaster, 1f, 0f, "_" + ColorUtility.ToHtmlStringRGB(s.plaster));
            var wood = Mats.Surface("medieval_wood", Era.Past, new Color(1f, 0.86f, 0.74f));
            var trim = Mats.Surface("raw_wooden_floor_01", Era.Past, new Color(1f, 0.9f, 0.78f));
            for (int i = 0; i < walls.Count; i++)
            {
                var wd = walls[i];
                k.M = wd.Matrix();
                k.Wall(stone, plasterIn, trim, wd.length, i == 4 ? 0.2f : Thick, wd.ops, _ => s.h + 0.4f, 0.8f, -0.4f);
                foreach (var o in wd.ops) WindowOrDoor(k, o, -0.4f, wood, trim, o.y0 < 0.05f, wd.front, Thick);
            }
            k.M = Matrix4x4.identity;
            k.Box(trim, new Vector3(0, -0.02f, 0), new Vector3(s.w - Thick + 0.02f, 0.08f, s.d - Thick + 0.02f), null, 0);
            k.Box(trim, new Vector3(0, s.h + 0.02f, 0), new Vector3(s.w - Thick + 0.02f, 0.07f, s.d - Thick + 0.02f), null, 0);   // tavan
            // Köşe taşları
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    for (float y = 0.12f; y < s.h - 0.1f; y += 0.36f)
                        k.Box(stone, new Vector3(sx * (s.w / 2 + 0.01f), y, sz * (s.d / 2 + 0.01f)), new Vector3(0.5f, 0.33f, 0.46f), Quaternion.Euler(0, Mathf.Round(y / 0.36f) % 2 * 90, 0), 1, 0.012f);

            float roofY = s.h, rw = s.w, rd = s.d, shift = 0f;
            if (s.upper)
            {
                const float over = 0.55f, uh = 2.55f;
                rw = s.w + 0.5f; rd = s.d + over; shift = -over / 2;
                // Çıkmayı taşıyan kiriş uçları ve payandalar
                for (float x = -s.w / 2 + 0.3f; x < s.w / 2; x += 0.62f) k.Beam(wood, new Vector3(x, s.h + 0.09f, -s.d / 2 - over - 0.08f), new Vector3(x, s.h + 0.09f, s.d / 2), 0.13f, 0.17f, 0.006f);
                for (float x = -s.w / 2 + 0.6f; x < s.w / 2; x += 2.1f) k.Beam(wood, new Vector3(x, s.h - 0.75f, -s.d / 2 - 0.2f), new Vector3(x, s.h, -s.d / 2 - over + 0.05f), 0.13f, 0.13f);
                UpperFloor(k, s, rw, rd, shift, s.h + 0.18f, uh, plasterOut, plasterIn, wood, trim);
                roofY = s.h + 0.18f + uh;
            }
            Roof(k, rw, rd, shift, roofY, wood, trim, stone);
            var go = k.Build("1971", parent, GameLayers.Past, "houses");
            go.AddComponent<PastObject>().Collect();
            return go;
        }

        static void WindowOrDoor(MeshKit k, Opening o, float y, Material wood, Material trim, bool door, bool front, float thick)
        {
            float cx = (o.x0 + o.x1) / 2, w = o.x1 - o.x0, y0 = o.y0 + (door ? 0 : y), y1 = o.y1 + y + (door ? 0.4f : 0), h = y1 - y0, zf = -thick / 2;
            if (door) y1 = DoorTop + y;
            h = y1 - y0;
            k.Box(wood, new Vector3(cx, y1 + 0.04f, zf - 0.02f), new Vector3(w + 0.3f, 0.16f, 0.14f), null, 0);
            k.Box(wood, new Vector3(o.x0 + 0.02f, y0 + h / 2, zf - 0.01f), new Vector3(0.1f, h, 0.12f));
            k.Box(wood, new Vector3(o.x1 - 0.02f, y0 + h / 2, zf - 0.01f), new Vector3(0.1f, h, 0.12f));
            if (door)
            {
                var rot = Quaternion.Euler(0, -108, 0);                              // kapı ardına kadar açık
                Vector3 hinge = new(o.x0 + 0.06f, y0 + h / 2, thick / 2);
                k.Box(trim, hinge + rot * new Vector3((w - 0.1f) / 2, 0, 0), new Vector3(w - 0.1f, h - 0.04f, 0.06f), rot);
                return;
            }
            k.Box(wood, new Vector3(cx, y0 - 0.03f, zf - 0.05f), new Vector3(w + 0.26f, 0.09f, 0.26f), null, 0);
            Panes(k, cx, y0, w, h, 0f, wood);
            for (int side = -1; side <= 1; side += 2)                                 // panjurlar
                k.Box(trim, new Vector3(cx + side * (w / 2 + w * 0.24f), y0 + h / 2, zf - 0.05f), new Vector3(w * 0.46f, h, 0.04f), Quaternion.Euler(0, side * 6, 0));
            if (front) k.Box(Mats.Surface("clay_roof_tiles_02", Era.Past), new Vector3(cx, y0 + 0.09f, zf - 0.13f), new Vector3(w * 0.8f, 0.14f, 0.16f));
            if (front) Flowers(k, new Vector3(cx, y0 + 0.17f, zf - 0.13f), w * 0.75f);
        }

        static void Flowers(MeshKit k, Vector3 c, float w)
        {
            var leaf = Mats.Plain("SaksiYaprak", new Color(0.25f, 0.45f, 0.16f), 0.3f, 0, Era.Past);
            var petal = Mats.Plain("Sardunya", new Color(0.9f, 0.14f, 0.14f), 0.35f, 0, Era.Past);
            for (int i = 0; i < 22; i++)
            {
                Vector3 p = c + new Vector3(k.R(-w / 2, w / 2), k.R(0, 0.14f), k.R(-0.07f, 0.07f));
                float q = k.R(0.04f, 0.09f);
                k.Quad(i % 3 == 0 ? petal : leaf, p + new Vector3(-q, 0, k.R(-q, q)), p + new Vector3(0, q, k.R(-q, q)), p + new Vector3(q, 0, k.R(-q, q)), p + new Vector3(0, -q, k.R(-q, q)));
            }
        }

        static void Panes(MeshKit k, float cx, float y0, float w, float h, float z, Material wood)
        {
            var glow = Mats.Plain("PencereIsigi", new Color(0.5f, 0.35f, 0.2f), 0.85f, 0, Era.Past, new Color(5.5f, 3.2f, 1.3f));
            var lace = Mats.Plain("Perde", new Color(0.85f, 0.82f, 0.74f), 0.15f, 0, Era.Past, new Color(0.5f, 0.36f, 0.2f));
            k.Quad(glow, new(cx - w / 2, y0, z), new(cx - w / 2, y0 + h, z), new(cx + w / 2, y0 + h, z), new(cx + w / 2, y0, z));
            for (int side = -1; side <= 1; side += 2)
                for (int f = 0; f < 4; f++)
                {
                    float a = cx + side * (w / 2 - f * w * 0.07f), b = cx + side * (w / 2 - (f + 1) * w * 0.07f), za = z - 0.02f - (f % 2) * 0.03f, zb = z - 0.02f - ((f + 1) % 2) * 0.03f;
                    if (side < 0) k.Quad(lace, new(a, y0, za), new(a, y0 + h, za), new(b, y0 + h, zb), new(b, y0, zb));
                    else k.Quad(lace, new(b, y0, zb), new(b, y0 + h, zb), new(a, y0 + h, za), new(a, y0, za));
                }
            foreach (float face in new[] { -0.05f, 0.05f })                              // dış ve iç kayıtlar
            {
                k.Box(wood, new Vector3(cx, y0 + h / 2, z + face), new Vector3(0.045f, h, 0.05f));
                k.Box(wood, new Vector3(cx, y0 + h * 0.62f, z + face), new Vector3(w, 0.045f, 0.05f), null, 0);
            }
            // İçeriden görünen tül perde ve denizlik
            const int folds = 14;
            for (int i = 0; i < folds; i++)
            {
                if (i is > 4 and < 9) continue;
                float a = cx - w * 0.56f + w * 1.12f * i / folds, b = cx - w * 0.56f + w * 1.12f * (i + 1) / folds, za = z + 0.17f + (i % 2) * 0.045f, zb = z + 0.17f + ((i + 1) % 2) * 0.045f;
                k.Quad(lace, new(a, y0 - 0.12f, za), new(a, y0 + h + 0.1f, za), new(b, y0 + h + 0.1f, zb), new(b, y0 - 0.12f, zb));
            }
            k.Box(wood, new Vector3(cx, y0 + h + 0.12f, z + 0.2f), new Vector3(w * 1.25f, 0.035f, 0.035f), null, 0);
        }

        static void UpperFloor(MeshKit k, Spec s, float w, float d, float shift, float y, float h, Material outer, Material inner, Material wood, Material trim)
        {
            float hw = w / 2, z0 = shift - d / 2, z1 = shift + d / 2;
            var defs = new[]
            {
                (new Vector3(-hw, y, z0), 0f, w), (new Vector3(hw, y, z0), -90f, d), (new Vector3(hw, y, z1), 180f, w), (new Vector3(-hw, y, z1), 90f, d)
            };
            for (int i = 0; i < 4; i++)
            {
                var (start, yaw, len) = defs[i];
                k.M = Matrix4x4.TRS(start, Quaternion.Euler(0, yaw, 0), Vector3.one);
                int n = Mathf.Max(2, Mathf.RoundToInt(len / (i == 0 ? 1.55f : 2.1f)));
                var ops = new List<Opening>();
                for (int j = 0; j < n; j++) { float c = len * (j + 0.5f) / n; ops.Add(new Opening(c - 0.42f, c + 0.42f, 0.75f, 2.0f)); }
                k.Wall(outer, inner, trim, len, 0.2f, ops, _ => h, 0.9f);
                foreach (var o in ops) WindowOrDoor(k, o, 0f, wood, trim, false, false, 0.2f);
                // Ahşap karkas
                float f = -0.13f;
                k.Beam(wood, new(0, 0.08f, f), new(len, 0.08f, f), 0.06f, 0.17f);
                k.Beam(wood, new(0, h - 0.08f, f), new(len, h - 0.08f, f), 0.06f, 0.17f);
                k.Beam(wood, new(0, 0.66f, f), new(len, 0.66f, f), 0.05f, 0.1f);
                for (int j = 0; j <= n; j++)
                {
                    float x = Mathf.Clamp(len * j / n, 0.07f, len - 0.07f);
                    k.Beam(wood, new(x, 0, f), new(x, h, f), 0.15f, 0.06f, 0.004f);
                    if (j < n && (j == 0 || j == n - 1)) k.Beam(wood, new(j == 0 ? 0.1f : len - 0.1f, 0.1f, f + 0.01f), new(j == 0 ? len / n * 0.28f : len - len / n * 0.28f, h - 0.15f, f + 0.01f), 0.05f, 0.1f);
                }
            }
            k.M = Matrix4x4.identity;
            k.Box(trim, new Vector3(0, y - 0.04f, shift), new Vector3(w, 0.08f, d), null, 0);
        }

        static void Roof(MeshKit k, float w, float d, float shift, float y, Material wood, Material trim, Material stone)
        {
            var tiles = Mats.Surface("clay_roof_tiles_02", Era.Past, new Color(1f, 0.9f, 0.85f));
            float e = 0.65f, hw = w / 2 + e, hd = d / 2 + e, rise = Mathf.Min(hw, hd) * 0.52f, inset = Mathf.Min(hw, hd);
            Vector3 c = new(0, y, shift);
            Vector3 a = c + new Vector3(-hw, 0, -hd), b = c + new Vector3(hw, 0, -hd), g = c + new Vector3(hw, 0, hd), f = c + new Vector3(-hw, 0, hd);
            bool alongX = hw >= hd;
            Vector3 r0 = c + (alongX ? new Vector3(-hw + inset, rise, 0) : new Vector3(0, rise, -hd + inset));
            Vector3 r1 = c + (alongX ? new Vector3(hw - inset, rise, 0) : new Vector3(0, rise, hd - inset));
            float slope = Mathf.Sqrt(rise * rise + inset * inset);
            void Slope4(Vector3 lo0, Vector3 hi0, Vector3 hi1, Vector3 lo1)
            {
                float len = Vector3.Distance(lo0, lo1), top = Vector3.Distance(hi0, hi1), off = (len - top) / 2;
                k.Quad(tiles, lo0, hi0, hi1, lo1, new(0, 0), new(off, slope), new(off + top, slope), new(len, 0));
            }
            void Slope3(Vector3 lo0, Vector3 hi, Vector3 lo1) { float len = Vector3.Distance(lo0, lo1); k.Tri(tiles, lo0, hi, lo1, new(0, 0), new(len / 2, slope), new(len, 0)); }
            if (alongX) { Slope4(a, r0, r1, b); Slope4(g, r1, r0, f); Slope3(b, r1, g); Slope3(f, r0, a); }
            else { Slope4(b, r0, r1, g); Slope4(f, r1, r0, a); Slope3(a, r0, b); Slope3(g, r1, f); }
            k.Quad(trim, a - Vector3.up * 0.02f, b - Vector3.up * 0.02f, g - Vector3.up * 0.02f, f - Vector3.up * 0.02f);
            foreach (var (p, q) in new[] { (a, b), (b, g), (g, f), (f, a) }) k.Beam(wood, p, q, 0.05f, 0.15f);
            foreach (var (p, q) in new[] { (r0, r1), (a, r0), (b, alongX ? r1 : r0), (g, r1), (f, alongX ? r0 : r1) })   // mahya kiremitleri
                if ((p - q).sqrMagnitude > 0.05f) k.Beam(tiles, p + Vector3.up * 0.04f, q + Vector3.up * 0.04f, 0.2f, 0.1f);
            k.Box(stone, c + new Vector3(hw * 0.45f, rise * 0.75f, hd * 0.25f), new Vector3(0.6f, 1.5f, 0.6f));
            k.Box(trim, c + new Vector3(hw * 0.45f, rise * 0.75f + 0.8f, hd * 0.25f), new Vector3(0.75f, 0.09f, 0.75f));
        }

        // ------------------------------------------------------------------ çarpışma

        static void Colliders(Spec s, List<WallDef> walls, Transform parent)
        {
            var go = new GameObject("Carpisma") { layer = GameLayers.World };
            go.transform.SetParent(parent, false);
            for (int i = 0; i < walls.Count; i++)
            {
                var wd = walls[i];
                var w = new GameObject("Duvar" + i) { layer = GameLayers.World };
                w.transform.SetParent(go.transform, false);
                w.transform.localPosition = wd.start;
                w.transform.localRotation = Quaternion.Euler(0, wd.yaw, 0);
                w.AddComponent<SurfaceTag>().kind = SurfaceKind.Stone;
                float thick = i == 4 ? 0.2f : Thick;
                void Add(float x0, float x1, float y0, float y1)
                {
                    if (x1 - x0 < 0.02f || y1 - y0 < 0.05f) return;
                    var b = w.AddComponent<BoxCollider>();
                    b.center = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0);
                    b.size = new Vector3(x1 - x0, y1 - y0, thick);
                }
                float at = 0;
                foreach (var o in Sorted(wd.ops))
                {
                    Add(at, o.x0, -0.4f, s.h);
                    if (o.y0 > 0.05f) Add(o.x0, o.x1, -0.4f, o.y0 - 0.4f);
                    Add(o.x0, o.x1, o.y1 - 0.4f + (o.y0 < 0.05f ? 0.05f : 0), s.h);
                    at = o.x1;
                }
                Add(at, wd.length, -0.4f, s.h);
            }
            var floor = new GameObject("Doseme") { layer = GameLayers.World };
            floor.transform.SetParent(go.transform, false);
            floor.AddComponent<SurfaceTag>().kind = SurfaceKind.Wood;
            var fb = floor.AddComponent<BoxCollider>();
            fb.center = new Vector3(0, -0.02f, 0);
            fb.size = new Vector3(s.w - 0.8f, 0.08f, s.d - 0.8f);
        }

        static List<Opening> Sorted(List<Opening> l) { var c = new List<Opening>(l); c.Sort((a, b) => a.x0.CompareTo(b.x0)); return c; }
    }
}
