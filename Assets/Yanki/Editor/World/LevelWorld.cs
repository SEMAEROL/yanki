using System.Collections.Generic;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Köyün yerleşimi: sokaklar, evler, ağaçlar, dekor ve görünmez sınırlar.</summary>
    public static class LevelWorld
    {
        public static readonly Vector3 TowerAt = new(6f, 0f, 102f);
        static System.Random rng = new(11);
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Vector2 V(float x, float z) => new(x, z);

        static readonly HouseGen.Spec[] houses =
        {
            // Çamur düzlüğü: gölün en derinindeki üç harabe
            new() { name = "Kayikhane", x = 10.5f, z = -84.5f, yaw = 90, w = 7, d = 6, seed = 21, upper = false, ruin = 0.45f, doorWidth = 1.8f, plaster = new Color(0.8f, 0.9f, 0.95f) },
            new() { name = "Degirmenci Evi", x = -26, z = -61, yaw = -60, w = 8.5f, d = 7, seed = 22, ruin = 0.95f, plaster = new Color(0.96f, 0.86f, 0.7f) },
            new() { name = "Balikci Evi", x = 25, z = -58, yaw = 70, w = 8, d = 6.5f, seed = 23, ruin = 0.9f, plaster = new Color(0.7f, 0.82f, 0.88f) },
            new() { name = "Yikik Ev", x = -13, z = -73, yaw = -30, w = 7, d = 6, seed = 24, upper = false, ruin = 1.1f },
            // Köy sokağı ve meydan
            new() { name = "Sokak Evi Bati", x = -10.5f, z = -13.5f, yaw = -90, w = 8.5f, d = 7, seed = 3, plaster = new Color(0.97f, 0.88f, 0.72f), backDoor = true },
            new() { name = "Sokak Evi Dogu", x = 10.5f, z = -14, yaw = 90, w = 8, d = 7, seed = 9, plaster = new Color(0.68f, 0.8f, 0.86f) },
            new() { name = "Muhtarin Evi", x = 19.5f, z = -2.5f, yaw = 111, w = 9, d = 7.5f, seed = 31, plaster = new Color(0.93f, 0.76f, 0.66f), partition = true },
            new() { name = "Cinaralti Kahvesi", x = -18.5f, z = 9, yaw = -77, w = 10, d = 7, seed = 32, upper = false, ruin = 0.4f, doorWidth = 2.0f, plaster = new Color(0.95f, 0.93f, 0.85f) },
            new() { name = "Saatcinin Evi", x = 18.5f, z = 14.5f, yaw = 62, w = 8.5f, d = 7, seed = 33, plaster = new Color(0.82f, 0.88f, 0.76f) },
            new() { name = "Terzi Evi", x = -16.5f, z = -4.5f, yaw = -123, w = 7.5f, d = 6.5f, seed = 34, plaster = new Color(0.96f, 0.9f, 0.8f) },
            new() { name = "Firin", x = -10f, z = 22.5f, yaw = 200, w = 8, d = 6.5f, seed = 35, upper = false, ruin = 0.55f },
            // Okul
            new() { name = "Yanki Ilkokulu", x = -52, z = 16, yaw = -90, w = 15, d = 8.5f, h = 3.3f, seed = 41, upper = false, ruin = 0.3f, doorWidth = 1.6f, doorAt = 0.35f, partition = true, plaster = new Color(0.97f, 0.92f, 0.78f) },
            // Yukarı mahalle
            new() { name = "Yukari Ev 1", x = -5, z = 49.5f, yaw = -90, w = 8, d = 7, seed = 51, plaster = new Color(0.95f, 0.82f, 0.7f) },
            new() { name = "Yukari Ev 2", x = 17.5f, z = 51, yaw = 90, w = 8.5f, d = 7, seed = 52, plaster = new Color(0.76f, 0.84f, 0.82f), backDoor = true },
            new() { name = "Yukari Ev 3", x = 19, z = 66, yaw = 80, w = 8, d = 7, seed = 53, ruin = 0.85f, plaster = new Color(0.94f, 0.9f, 0.76f) },
            new() { name = "Yukari Ev 4", x = -25, z = 57, yaw = -50, w = 7.5f, d = 6.5f, seed = 54, ruin = 0.9f },
            new() { name = "Ninenin Evi", x = -9.5f, z = 67, yaw = -90, w = 10, d = 8, seed = 55, ruin = 0.3f, partition = true, plaster = new Color(1f, 0.9f, 0.74f) },
        };

        /// <summary>Haritanın çizdiği yerler: evler ve ağaçlar.</summary>
        public static IReadOnlyList<HouseGen.Spec> AllHouses => houses;
        public static readonly Vector2[] Trees =
        {
            V(-6, -78), V(17, -72), V(-34, -50), V(9, -50), V(-16, -47), V(34, -68), V(5, -63), V(-41, -70), V(-5.5f, -23), V(6, -21.5f), V(-22, -20), V(24, -14), V(-28, 4), V(-27, 20), V(28, 6), V(12.5f, 27), V(-3, 30), V(-20, 30), V(30, 31),
            V(-44, 26), V(-37.5f, 6), V(-14, 41.5f), V(12, 42), V(26, 44), V(-15, 58), V(11, 60), V(-17, 74), V(14, 76), V(-4, 84), V(17, 90), V(-7, 97), V(27, 60), V(-33, 66), V(33, 78), V(-26, 88), V(40, -10), V(-42, -10), V(44, 44), V(-45, 48)
        };

        public static HouseGen.Spec House(string name) => System.Array.Find(houses, h => h.name == name);

        // ------------------------------------------------------------------ zemin

        public static void Prepare()
        {
            TerrainGen.Pads.Clear(); TerrainGen.Streets.Clear();
            foreach (var h in houses) TerrainGen.AddPad(h.x, h.z, h.yaw, h.w + 0.8f, h.d + 0.8f, 2.4f);
            TerrainGen.AddPad(TowerAt.x, TowerAt.z, 0, 14, 14, 5f, 9.4f);
            TerrainGen.AddPad(-41, 16, 0, 15, 24, 3f);                     // okul bahçesi
            TerrainGen.AddPad(46, 22, 0, 20, 17, 5f);                      // bekçi kampı
            var s = TerrainGen.Streets;
            s.Add((new[] { V(0, -21), V(0, 5) }, 3.6f));
            s.Add((new[] { V(-2, 8), V(-20, 15.5f), V(-34, 12), V(-43, 13) }, 2.8f));
            s.Add((new[] { V(2, 10), V(6, 27), V(6, 52), V(4, 68), V(6, 84), V(6, 97) }, 3.4f));
            s.Add((new[] { V(6, 24), V(22, 24), V(33, 21) }, 2.6f));
        }

        public static void Ground(Transform root)
        {
            var mat = TerrainGen.BuildAssets();
            TerrainGen.BuildMesh(root, mat);
        }

        public static void Houses(Transform root)
        {
            var t = Group(root, "Evler");
            foreach (var h in houses) HouseGen.Build(t, h);
        }

        public static Transform Structures(Transform root)
        {
            var t = Group(root, "Yapilar");
            Landmarks.Bridge(t);
            Landmarks.Retaining(t, -72, 4f);
            Landmarks.Retaining(t, 8f, 72);
            Landmarks.Dam(t);
            DamLights(t);
            YardWall(t);
            return Landmarks.Tower(t, TowerAt + Vector3.up * TerrainGen.Height(TowerAt.x, TowerAt.z));
        }

        static void DamLights(Transform t)
        {
            var m = Mats.Plain("BarajLambasi", Color.black, 0.2f, 0, Era.Always, new Color(260, 200, 120));
            var k = new MeshKit();
            for (int i = -6; i <= 6; i++) { float a = i * 4.6f * Mathf.Deg2Rad; k.Box(m, new Vector3(Mathf.Sin(a) * 186, 29, -395 + Mathf.Cos(a) * 186), Vector3.one * 0.7f); }
            k.Build("Baraj isiklari", t, 0, "landmarks", false, false);
        }

        /// <summary>Okul bahçesinin yüksek duvarı; tek giriş kilitli kapı.</summary>
        static void YardWall(Transform t)
        {
            var k = new MeshKit { Rng = new System.Random(6) };
            var m = Mats.Surface("rustic_stone_wall_02", Era.Always); var cap = Mats.Surface("mossy_stone_wall", Era.Always);
            void Line(float x0, float z0, float x1, float z1)
            {
                Vector3 a = TerrainGen.At(x0, z0), b = TerrainGen.At(x1, z1); float y = Mathf.Min(a.y, b.y) - 0.4f, top = Mathf.Max(a.y, b.y) + 2.45f - y;
                a.y = b.y = y; Vector3 d = b - a;
                k.M = Matrix4x4.TRS(a, Quaternion.LookRotation(d) * Quaternion.Euler(0, -90, 0), Vector3.one);
                k.Wall(m, m, cap, d.magnitude, 0.45f, new List<MeshKit.Opening>(), x => top + 0.16f * Mathf.PerlinNoise(x * 0.6f, x0), 0.7f);
            }
            Line(-34, 3, -34, 10.9f); Line(-34, 13.1f, -34, 29); Line(-34, 29, -46, 29); Line(-46, 29, -58, 29); Line(-34, 3, -46, 3); Line(-46, 3, -58, 3); Line(-58, 3, -58, 16); Line(-58, 16, -58, 29);
            foreach (float z in new[] { 10.75f, 13.25f }) { k.M = Matrix4x4.Translate(TerrainGen.At(-34, z)); k.Box(m, new Vector3(0, 1.35f, 0), new Vector3(0.75f, 3.2f, 0.75f), null, 1, 0.01f); k.Box(cap, new Vector3(0, 3.02f, 0), new Vector3(0.95f, 0.18f, 0.95f)); }
            k.Build("Okul Duvari", t, GameLayers.World, "landmarks", true).AddComponent<SurfaceTag>();
        }

        // ------------------------------------------------------------------ bitkiler

        public static void Plants(Transform root)
        {
            var t = Group(root, "Bitkiler");
            var now = new Mesh[5]; var nowM = new Material[5][]; var past = new Mesh[5]; var pastM = new Material[5][];
            for (int i = 0; i < 5; i++)
            {
                var spec = new PlantGen.TreeSpec { seed = 60 + i * 7, height = 5.5f + i * 0.9f, radius = 0.17f + i * 0.035f, depth = 4 };
                now[i] = PlantGen.Tree(spec, out nowM[i]);
                spec.leaves = true; spec.era = Era.Past; spec.leafCount = 7;
                past[i] = PlantGen.Tree(spec, out pastM[i]);
            }
            var big = new PlantGen.TreeSpec { seed = 7, height = 11, radius = 0.62f, depth = 5, spread = 44, leafSize = 0.5f };
            var cn = PlantGen.Tree(big, out var cnm); big.leaves = true; big.era = Era.Past; big.leafCount = 6; var cp = PlantGen.Tree(big, out var cpm);
            TreeAt(t, 0.6f, 6.4f, 0, 1, cn, cnm, cp, cpm, 0.8f, "Cinar");
            foreach (var p in Trees) { int i = rng.Next(5); TreeAt(t, p.x + R(-1, 1), p.y + R(-1, 1), R(0, 360), R(0.8f, 1.25f), now[i], nowM[i], past[i], pastM[i], 0.24f, "Agac"); }

            bool Free(float x, float z)
            {
                foreach (var h in houses)
                {
                    var d = Quaternion.Euler(0, -h.yaw, 0) * new Vector3(x - h.x, 0, z - h.z);
                    if (Mathf.Abs(d.x) < h.w / 2 + 0.15f && Mathf.Abs(d.z) < h.d / 2 + 0.15f) return false;
                }
                float y = TerrainGen.Height(x, z);
                bool street = TerrainGen.OnStreet(x, z);
                return y > -1.6f && !(street && Mathf.PerlinNoise(x * 3, z * 3) < 0.8f) && !(Mathf.Abs(x - TowerAt.x) < 4.5f && Mathf.Abs(z - TowerAt.z) < 4.5f);
            }
            var mt = Group(root, "Cayirlar");
            PlantGen.Meadow(mt, "Cayir Iskele", new Vector3(3.5f, 0, -81), 16, 26000, Free, 1);
            PlantGen.Meadow(mt, "Cayir Kopru", new Vector3(-3.6f, 0, -46), 21, 34000, Free, 2);
            PlantGen.Meadow(mt, "Cayir Meydan", new Vector3(3, 0, 1), 22, 30000, Free, 3);
            PlantGen.Meadow(mt, "Cayir Mahalle", new Vector3(0, 0, 67), 18, 30000, Free, 4);
            PlantGen.Meadow(mt, "Cayir Okul", new Vector3(-42, 0, 16), 19, 30000, Free, 5);
            PlantGen.Meadow(mt, "Cayir Kule", new Vector3(6, 0, 88), 17, 22000, Free, 6);
            PlantGen.Reeds(t, 210, 3);
        }

        static void TreeAt(Transform t, float x, float z, float yaw, float scale, Mesh now, Material[] nowM, Mesh past, Material[] pastM, float trunk, string name)
        {
            var root = new GameObject(name) { layer = GameLayers.World }; root.transform.SetParent(t, false);
            root.transform.SetPositionAndRotation(TerrainGen.At(x, z, -0.12f), Quaternion.Euler(0, yaw, 0)); root.transform.localScale = Vector3.one * scale;
            void Part(string n, Mesh m, Material[] ms, int layer)
            {
                var g = new GameObject(n) { layer = layer }; g.transform.SetParent(root.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = ms;
                if (layer == GameLayers.Past) g.AddComponent<PastObject>().Collect();
            }
            Part("Simdi", now, nowM, GameLayers.World); Part("1971", past, pastM, GameLayers.Past);
            var c = root.AddComponent<CapsuleCollider>(); c.radius = trunk; c.height = 4; c.center = Vector3.up * 1.6f;
            root.AddComponent<SurfaceTag>().kind = SurfaceKind.Wood;
        }

        // ------------------------------------------------------------------ dekor

        static Transform decor;
        static GameObject P(string model, float x, float z, float yaw = 0, float scale = 1, Hit hit = Hit.Box, string part = "", float up = 0, Era era = Era.Now, float tilt = 0, float silt = 1)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, TerrainGen.Normal(x, z), 0.8f)) * Quaternion.Euler(tilt, yaw, 0);
            return Props.Place(decor, model, TerrainGen.At(x, z, up), rot, scale, era, hit, part, era == Era.Past ? GameLayers.Past : GameLayers.World, silt);
        }

        /// <summary>Hem bugün (çamurlu) hem 1971'de (temiz) aynı yerde duran eşya.</summary>
        static void Both(string model, float x, float z, float yaw = 0, float scale = 1, Hit hit = Hit.Box, string part = "", float up = 0)
        {
            P(model, x, z, yaw, scale, hit, part, up);
            P(model, x, z, yaw, scale, Hit.None, part, up, Era.Past).AddComponent<PastObject>().Collect();
        }

        static void InHouse(string house, string model, float lx, float lz, float yaw, float scale = 1, float up = 0.03f, Hit hit = Hit.Box, string part = "")
        {
            var h = House(house); var q = Quaternion.Euler(0, h.yaw, 0); var p = q * new Vector3(lx, 0, lz);
            Vector3 at = new(h.x + p.x, TerrainGen.Height(h.x, h.z) + up, h.z + p.z);
            Props.Place(decor, model, at, q * Quaternion.Euler(0, yaw, 0), scale, Era.Now, hit, part);
            Props.Place(decor, model, at, q * Quaternion.Euler(0, yaw, 0), scale, Era.Past, Hit.None, part, GameLayers.Past, 0).AddComponent<PastObject>().Collect();
        }

        public static void DecorLake(Transform root)
        {
            rng = new System.Random(5); decor = Group(root, "Dekor Gol");
            Pier(decor);
            // Batık sandallar
            foreach (var (x, z, yaw, tilt) in new[] { (-9f, -86f, 40f, 24f), (15f, -76f, 130f, -20f), (-21f, -69f, 80f, 16f), (30f, -47f, 10f, 28f) })
            {
                var b = Landmarks.Boat(decor, "Batik Sandal", Era.Always, true);
                b.transform.SetPositionAndRotation(TerrainGen.At(x, z, -0.12f), Quaternion.Euler(0, yaw, tilt));
                b.AddComponent<BoxCollider>();
            }
            P("dead_tree_trunk_02", -8, -68, 30, 1.1f); P("dead_tree_trunk_02", 13, -60, 110, 1.2f); P("dead_tree_trunk", 4, -72, 65, 1.3f); P("root_cluster_01", -31, -72, 20, 1); P("root_cluster_01", 20, -49, 200, 0.9f); P("tree_stump_01", -3, -56, 0, 0.8f); P("tree_stump_01", 11, -68, 80, 0.7f);
            foreach (var (x, z) in new[] { (-37f, -58f), (38f, -56f), (-44f, -78f), (43f, -74f), (-20f, -42f), (31f, -39f), (-48f, -45f), (50f, -44f) })
                P(rng.Next(2) == 0 ? "namaqualand_boulder_04" : "boulder_01", x, z, R(0, 360), R(0.9f, 1.8f), Hit.Box, "", -0.25f);
            for (int i = 1; i <= 3; i++) { P("rock_moss_set_01", -26 + i * 13, -40 - i % 2, R(0, 360), 0.55f, Hit.Box, "rock_moss_set_01_rock0" + i, -0.2f); }
            P("old_tyre", -4, -61, 20, 1, Hit.None, "", 0.05f, Era.Now, 70); P("rubber_boots", 6.5f, -79, 40, 1, Hit.None, "rubber_boots_dirt_r"); P("rusted_spade_01", 7.2f, -80.8f, 0, 1.2f, Hit.None, "", 0.02f, Era.Now, 82);
            for (int i = 0; i < 26; i++) P("dry_branches_medium_01", R(-38, 38), R(-84, -44), R(0, 360), R(0.9f, 1.6f), Hit.None, "dry_branches_medium_01_" + "abc"[rng.Next(3)], 0.0f);
            for (int i = 0; i < 40; i++) P("namaqualand_stones_01", R(-40, 40), R(-86, -40), R(0, 360), R(1.3f, 3.2f), Hit.None, "namaqualand_stones_01_" + "abc"[rng.Next(3)] + "_LOD0");
            InHouse("Kayikhane", "wooden_crate_01", 2.2f, 1.6f, 20); InHouse("Kayikhane", "wooden_barrels_01", -2.3f, 1.7f, 0, 1, 0.03f, Hit.Box, "wooden_barrels_01_barrel01"); InHouse("Kayikhane", "wooden_bucket_01", 1.2f, 1.9f, 0);
            InHouse("Degirmenci Evi", "wooden_barrels_01", 2.6f, 2.0f, 0, 1, 0.03f, Hit.Box, "wooden_barrels_01_barrel02"); InHouse("Degirmenci Evi", "WoodenTable_01", -1.5f, 1.6f, 8);
            InHouse("Balikci Evi", "wicker_basket_01", 1.8f, 1.6f, 30); InHouse("Balikci Evi", "old_bed_frame", -2.2f, 1.2f, 90); Poles(decor);
        }

        static void Pier(Transform t)
        {
            var k = new MeshKit { Rng = new System.Random(2) }; var plank = Mats.Surface("weathered_brown_planks", Era.Always, new Color(0.8f, 0.78f, 0.74f)); var post = Mats.Surface("bark_brown_02", Era.Always, new Color(0.55f, 0.52f, 0.5f));
            const float y = -0.28f;
            for (float z = -105.4f; z < -85.4f; z += 0.235f) if (k.R(0, 1) > 0.025f) k.Box(plank, new Vector3(k.R(-0.05f, 0.05f), y + k.R(-0.012f, 0.012f), z), new Vector3(2.5f + k.R(-0.12f, 0.12f), 0.06f, 0.21f), Quaternion.Euler(k.R(-1, 1), k.R(-1.6f, 1.6f), k.R(-0.6f, 0.6f)), 0, 0.006f);
            foreach (float x in new[] { -0.95f, 0.95f }) k.Beam(plank, new Vector3(x, y - 0.12f, -105.2f), new Vector3(x, y - 0.12f, -85.6f), 0.12f, 0.18f);
            for (float z = -105; z < -86; z += 3.1f)
                foreach (float x in new[] { -1.22f, 1.22f })
                {
                    float top = k.R(0.25f, 0.95f); Vector3 lean = new(k.R(-0.08f, 0.08f), 0, k.R(-0.08f, 0.08f));
                    k.Tube(post, new[] { new Vector3(x, -4.5f, z) - lean, new Vector3(x, y, z), new Vector3(x, y + top, z) + lean * 0.4f }, new[] { 0.13f, 0.12f, 0.10f }, 9, true);
                }
            var go = k.Build("Iskele", t, GameLayers.World, "landmarks"); go.AddComponent<SurfaceTag>().kind = SurfaceKind.Wood;
            var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(0, y - 0.05f, -95.4f); b.size = new Vector3(2.5f, 0.16f, 20);
        }

        static void Poles(Transform t)
        {
            // 1971'de köye elektrik yeni gelmişti: eğilmiş direkler, kopuk teller
            var k = new MeshKit { Rng = new System.Random(4) }; var wood = Mats.Surface("bark_brown_02", Era.Always, new Color(0.6f, 0.56f, 0.52f)); var wire = Mats.Plain("Tel", new Color(0.05f, 0.05f, 0.05f), 0.4f, 0.4f);
            var tops = new List<Vector3>();
            foreach (var (x, z, lx, lz) in new[] { (5.4f, -70f, 0.12f, 0.02f), (4.8f, -52f, -0.05f, 0.1f), (4.4f, -18f, 0.03f, 0.02f), (4.2f, -7f, -0.04f, 0.03f), (10.6f, 21f, 0.02f, -0.05f), (10.4f, 45f, 0.05f, 0.02f), (9.8f, 62f, -0.05f, 0.04f), (11f, 82f, 0.03f, -0.03f) })
            {
                Vector3 a = TerrainGen.At(x, z, -0.5f), up = new Vector3(lx, 1, lz).normalized, b = a + up * 7.4f;
                k.Tube(wood, new[] { a, Vector3.Lerp(a, b, 0.5f), b }, new[] { 0.15f, 0.13f, 0.1f }, 9, true);
                Vector3 arm = Vector3.Cross(up, Vector3.forward).normalized; k.Beam(wood, b - up * 0.5f - arm * 0.8f, b - up * 0.5f + arm * 0.8f, 0.09f, 0.11f); tops.Add(b - up * 0.42f);
                var g = new GameObject("Direk") { layer = GameLayers.World }; g.transform.SetParent(t, false); g.transform.position = a; var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.16f; c.height = 6; c.center = Vector3.up * 3;
            }
            for (int i = 1; i < tops.Count; i++)
                foreach (float s in new[] { -0.7f, 0.7f })
                {
                    Vector3 a = tops[i - 1] + Vector3.right * s, b = tops[i] + Vector3.right * s; bool cut = k.R(0, 1) < 0.4f; if (cut) b = Vector3.Lerp(a, b, 0.3f) + Vector3.down * 6.2f;
                    var pts = new List<Vector3>(); var rr = new List<float>(); for (int j = 0; j <= 14; j++) { float q = j / 14f; pts.Add(Vector3.Lerp(a, b, q) + Vector3.down * (cut ? 1.2f : 1.7f) * 4 * q * (1 - q)); rr.Add(0.013f); }
                    k.Tube(wire, pts, rr, 4);
                }
            k.Build("Elektrik Direkleri", t, 0, "landmarks");
        }

        public static void DecorVillage(Transform root)
        {
            rng = new System.Random(8); decor = Group(root, "Dekor Koy");
            Fountain(decor, 8.2f, 11.5f);
            // Kahvenin önü: masalar, tabureler, çay takımları
            foreach (var (x, z) in new[] { (-9.5f, 8.2f), (-10.5f, 12.2f), (-6.2f, 11.2f) })
            {
                Both("round_wooden_table_01", x, z, R(0, 360), 0.85f);
                float y = 0.86f; for (int i = 0; i < 3; i++) { float a = R(0, 6.28f) + i * 2.1f; Both("wooden_stool_01", x + Mathf.Cos(a) * 1.15f, z + Mathf.Sin(a) * 1.15f, R(0, 360), 1, Hit.None); }
                Both("tea_set_01", x, z, R(0, 360), 1, Hit.None, "tea_set_01_cup_small_01", y); Both("tea_set_01", x + 0.25f, z + 0.1f, R(0, 360), 1, Hit.None, "tea_set_01_cup_small_02", y);
            }
            InHouse("Cinaralti Kahvesi", "barrel_stove", 3.4f, 2.0f, 0); InHouse("Cinaralti Kahvesi", "WoodenTable_01", -1.4f, 1.6f, 0); InHouse("Cinaralti Kahvesi", "brass_pot_01", -1.7f, 1.6f, 0, 1, 0.58f, Hit.None); InHouse("Cinaralti Kahvesi", "WoodenChair_01", -3.1f, 1.4f, 140, 1, -0.0f, Hit.None);
            InHouse("Muhtarin Evi", "WoodenTable_01", -1.4f, 1.8f, 0); InHouse("Muhtarin Evi", "painted_wooden_cabinet", 3.1f, 2.4f, 0); InHouse("Muhtarin Evi", "vintage_radio_transceiver", 3.1f, 2.4f, 180, 1, 1.22f, Hit.None);
            InHouse("Saatcinin Evi", "mantel_clock_01", -1.3f, 1.6f, 190, 1.3f, 0.58f, Hit.None); InHouse("Saatcinin Evi", "WoodenTable_01", -1.4f, 1.6f, 0); InHouse("Terzi Evi", "spinning_wheel_01", 1.6f, 1.3f, 210); InHouse("Terzi Evi", "vintage_suitcase", -2.2f, 1.6f, 0, 1, 0.03f, Hit.Box, "vintage_suitcase_01_");
            InHouse("Sokak Evi Bati", "old_bed_frame", -2.8f, 1.6f, 90); InHouse("Sokak Evi Bati", "painted_wooden_cabinet", 2.6f, -1.6f, 180); InHouse("Sokak Evi Dogu", "WoodenTable_01", 1.4f, 1.4f, 30); InHouse("Firin", "barrel_stove", 0, 2.1f, 0, 1.2f); InHouse("Firin", "wooden_barrels_01", 2.9f, 1.8f, 0, 1, 0.03f, Hit.Box, "wooden_barrels_01_barrel01");
            Both("wooden_barrels_01", -5.4f, -10f, 0, 1, Hit.Box, "wooden_barrels_01_barrel02"); Both("wooden_barrels_01", -5.6f, -10.9f, 0, 1, Hit.Box, "wooden_barrels_01_barrel01"); Both("wooden_crate_02", 5.6f, -10.5f, 15); Both("wooden_crate_01", 5.7f, -9.4f, 60); Both("wooden_ladder", -5.4f, -17.2f, 90); Both("wooden_axe", 13.6f, 9.4f, 0, 1, Hit.None);
            P("old_tyre", 3.4f, -4.6f, 0, 1, Hit.None, "", 0.05f, Era.Now, 86); P("dead_tree_trunk_02", 12.5f, 5.8f, 75, 1); P("root_cluster_01", -24, -10, 50, 0.9f); P("boulder_01", 28, 14, 20, 1.5f, Hit.Box, "", -0.2f); P("namaqualand_boulder_02", -26, 27, 120, 1.4f, Hit.Box, "", -0.1f); P("boulder_01", -30, -3, 200, 1.7f, Hit.Box, "", -0.2f);
            for (int i = 0; i < 30; i++) P("namaqualand_stones_01", R(-26, 26), R(-20, 34), R(0, 360), R(1.3f, 3), Hit.None, "namaqualand_stones_01_" + "abc"[rng.Next(3)] + "_LOD0");
            for (int i = 0; i < 14; i++) P("dry_branches_medium_01", R(-26, 26), R(-18, 34), R(0, 360), R(0.8f, 1.4f), Hit.None, "dry_branches_medium_01_" + "abc"[rng.Next(3)]);
            // Okul: sınıf ve bahçe
            for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) { InHouse("Yanki Ilkokulu", "SchoolDesk_01", -5.6f + c * 1.9f, -1.6f + r * 1.55f, 180 + R(-6, 6)); InHouse("Yanki Ilkokulu", "SchoolChair_01", -5.6f + c * 1.9f, -2.35f + r * 1.55f, 180 + R(-12, 12), 0.9f, 0.03f, Hit.None); }
            InHouse("Yanki Ilkokulu", "standing_chalkboard_01", -3.6f, 3.1f, 180); InHouse("Yanki Ilkokulu", "painted_wooden_cabinet", 6.4f, 3.2f, 0); InHouse("Yanki Ilkokulu", "barrel_stove", 1.0f, 3.2f, 0);
        }

        static void Fountain(Transform t, float x, float z)
        {
            foreach (var era in new[] { Era.Now, Era.Past })
            {
                var k = new MeshKit { Rng = new System.Random(4) }; var s = Mats.Surface("monastery_stone_floor", era); var o = Mats.Surface("old_stone_wall", era);
                k.Box(o, new Vector3(0, 1.0f, 0.55f), new Vector3(2.9f, 2.6f, 0.6f), null, 0, 0.015f); k.Box(s, new Vector3(0, 2.36f, 0.5f), new Vector3(3.2f, 0.16f, 0.85f), null, 0); k.Box(s, new Vector3(0, 1.05f, 0.23f), new Vector3(1.5f, 1.9f, 0.08f));
                foreach (var (c, q) in new[] { (new Vector3(0, 0.2f, -0.95f), new Vector3(2.6f, 0.75f, 0.2f)), (new Vector3(-1.2f, 0.2f, -0.35f), new Vector3(0.2f, 0.75f, 1.2f)), (new Vector3(1.2f, 0.2f, -0.35f), new Vector3(0.2f, 0.75f, 1.2f)) }) k.Box(s, c, q, null, 0, 0.006f);
                var brass = Mats.Plain("Pirinc", new Color(0.72f, 0.55f, 0.28f), era == Era.Past ? 0.8f : 0.35f, 1, era); k.Tube(brass, new[] { new Vector3(0, 1.15f, 0.2f), new Vector3(0, 1.15f, -0.05f), new Vector3(0, 1.05f, -0.12f) }, new[] { 0.03f, 0.028f, 0.025f }, 8, true);
                if (era == Era.Past) { k.Box(Mats.Plain("Su1971", new Color(0.25f, 0.38f, 0.4f), 0.97f, 0, Era.Past), new Vector3(0, 0.46f, -0.35f), new Vector3(2.2f, 0.02f, 1.1f)); k.Beam(Mats.Plain("SuAkis", new Color(0.75f, 0.85f, 0.9f), 0.95f, 0, Era.Past), new Vector3(0, 1.05f, -0.13f), new Vector3(0, 0.46f, -0.2f), 0.02f, 0.02f); }
                var go = k.Build(era == Era.Now ? "Cesme" : "Cesme 1971", t, era == Era.Now ? GameLayers.World : GameLayers.Past, "landmarks", era == Era.Now);
                go.transform.SetPositionAndRotation(TerrainGen.At(x, z), Quaternion.Euler(0, 50, 0));
                if (era == Era.Past) go.AddComponent<PastObject>().Collect(); else go.AddComponent<SurfaceTag>();
            }
        }

        public static void DecorUpper(Transform root)
        {
            rng = new System.Random(9); decor = Group(root, "Dekor Yukari");
            InHouse("Ninenin Evi", "spinning_wheel_01", -3.2f, -2.5f, 30); InHouse("Ninenin Evi", "WoodenTable_01", -1.6f, 2.0f, 0); InHouse("Ninenin Evi", "vintage_oil_lamp", -1.9f, 2.0f, 0, 1, 0.58f, Hit.None); InHouse("Ninenin Evi", "standing_picture_frame_01", -1.2f, 2.05f, 200, 1.1f, 0.58f, Hit.None);
            InHouse("Ninenin Evi", "old_bed_frame", 3.6f, 1.6f, 180); InHouse("Ninenin Evi", "painted_wooden_cabinet", 3.6f, -2.9f, 180); InHouse("Ninenin Evi", "barrel_stove", -4.0f, 2.8f, 0); InHouse("Ninenin Evi", "WoodenChair_01", -2.4f, -1.4f, 20, 1, 0, Hit.None);
            InHouse("Yukari Ev 1", "WoodenTable_01", 1.4f, 1.4f, 15); InHouse("Yukari Ev 2", "old_bed_frame", -2.4f, 1.0f, 90); InHouse("Yukari Ev 3", "wooden_barrels_01", 2.6f, 1.9f, 0, 1, 0.03f, Hit.Box, "wooden_barrels_01_barrel02");
            Both("wooden_bucket_01", -2.6f, 63.4f, 0); Both("jug_01", -3.2f, 70.8f, 40, 1.3f, Hit.None); Both("wooden_crate_02", 12.6f, 48, 80); Both("wooden_barrels_01", 12.5f, 55.6f, 0, 1, Hit.Box, "wooden_barrels_01_barrel01"); Both("wicker_basket_01", -3.4f, 64.2f, 10, 1.1f, Hit.None);
            P("boulder_01", 24, 84, 0, 1.9f, Hit.Box, "", -0.2f); P("namaqualand_boulder_04", -14, 88, 40, 1.4f, Hit.Box, "", -0.3f); P("dead_tree_trunk_02", 1.5f, 80, 20, 1); P("root_cluster_01", 15, 82, 0, 0.9f); P("namaqualand_boulder_02", -20, 45, 0, 1.6f, Hit.Box, "", -0.1f);
            for (int i = 0; i < 26; i++) P("namaqualand_stones_01", R(-24, 28), R(42, 98), R(0, 360), R(1.3f, 3), Hit.None, "namaqualand_stones_01_" + "abc"[rng.Next(3)] + "_LOD0");
            Fences(decor);
        }

        static void Fences(Transform t)
        {
            var k = new MeshKit { Rng = new System.Random(4) }; var w = Mats.Surface("weathered_planks", Era.Always, new Color(0.7f, 0.68f, 0.64f));
            var root = new GameObject("Citler") { layer = GameLayers.World }; root.transform.SetParent(t, false);
            void Run(params Vector2[] pts)
            {
                for (int i = 1; i < pts.Length; i++)
                {
                    float len = Vector2.Distance(pts[i - 1], pts[i]); int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.8f)); Vector3 prev = Vector3.zero;
                    for (int j = 0; j <= n; j++)
                    {
                        Vector2 p = Vector2.Lerp(pts[i - 1], pts[i], j / (float)n); Vector3 a = TerrainGen.At(p.x, p.y, -0.3f), b = a + new Vector3(k.R(-0.1f, 0.1f), k.R(1.25f, 1.5f), k.R(-0.1f, 0.1f)); k.Beam(w, a, b, 0.1f, 0.1f, 0.008f);
                        if (j > 0) foreach (float h in new[] { 0.65f, 1.1f }) if (k.R(0, 1) > 0.13f) k.Beam(w, prev + Vector3.up * (h + k.R(-0.05f, 0.05f)), a + Vector3.up * (h + (k.R(0, 1) < 0.12f ? -0.5f : k.R(-0.05f, 0.05f))), 0.03f, 0.13f, 0.006f);
                        prev = a;
                    }
                    Vector3 s = TerrainGen.At(pts[i - 1].x, pts[i - 1].y), e = TerrainGen.At(pts[i].x, pts[i].y); var g = new GameObject("c") { layer = GameLayers.World }; g.transform.SetParent(root.transform, false); g.transform.SetPositionAndRotation((s + e) / 2 + Vector3.up * 0.5f, Quaternion.LookRotation(e - s)); g.AddComponent<BoxCollider>().size = new Vector3(0.14f, 1.3f, len); g.AddComponent<SurfaceTag>().kind = SurfaceKind.Wood;
                }
            }
            Run(V(2.4f, 58.5f), V(1.8f, 63)); Run(V(1.4f, 70.6f), V(1.8f, 75.5f), V(-12, 76)); Run(V(13.5f, 58), V(13.2f, 61)); Run(V(-14, 28), V(-5, 27.4f)); Run(V(24, 5), V(27, 11));
            k.Build("Citler mesh", root.transform, GameLayers.World, "landmarks");
        }

        // ------------------------------------------------------------------ bekçi kampı

        public class Camp { public List<Light> lights = new(); public List<Renderer> lamps = new(); public Vector3 generator; }

        public static Camp BuildCamp(Transform root)
        {
            rng = new System.Random(12); decor = Group(root, "Bekci Kampi"); var camp = new Camp();
            Tent(decor, 53, 17, 20); Tent(decor, 54, 27.5f, -15); Tent(decor, 40.5f, 29, 100);
            foreach (var (x, z, yaw) in new[] { (33.5f, 17.4f, 90f), (33.2f, 24.6f, 96f), (35f, 27.6f, 60f), (35.6f, 14.6f, 130f), (41f, 12.6f, 8f) }) P("concrete_road_barrier", x, z, yaw, 1.15f, Hit.Box, "", 0, Era.Always, 0, 0.3f);
            P("WoodenTable_01", 47, 27.6f, 5, 1.1f, Hit.Box, "", 0, Era.Always, 0, 0); P("vintage_radio_transceiver", 47.2f, 27.6f, 170, 1.2f, Hit.None, "", 0.6f, Era.Always, 0, 0); P("WoodenChair_01", 46.6f, 28.7f, 0, 1, Hit.None, "", 0, Era.Always, 0, 0);
            foreach (var (x, z) in new[] { (43f, 16f), (43.9f, 15.4f), (50.6f, 20.6f), (56f, 22f) }) P("wooden_crate_02", x, z, R(0, 180), 1.1f, Hit.Box, "", 0, Era.Always, 0, 0.1f); P("wooden_crate_02", 43.4f, 15.7f, 30, 1.1f, Hit.Box, "", 0.55f, Era.Always, 0, 0.1f);
            P("utility_box_01", 48.9f, 30.4f, 0, 1.1f, Hit.Box, "", 0, Era.Always, 0, 0); P("metal_jerrycan", 49.4f, 28.9f, 30, 1, Hit.None, "", 0, Era.Always, 0, 0); P("metal_jerrycan", 49.8f, 29.2f, 80, 1, Hit.None, "", 0, Era.Always, 0, 0);
            camp.generator = TerrainGen.At(50.5f, 30f);
            foreach (var (x, z, tx, tz) in new[] { (38f, 15f, 30f, 20f), (45f, 31f, 44f, 18f), (56f, 14f, 47f, 22f) })
            {
                var k = new MeshKit(); var iron = Mats.Plain("ProjektorDemiri", new Color(0.16f, 0.17f, 0.15f), 0.4f, 0.8f); float h = 4.2f;
                k.Tube(iron, new[] { Vector3.zero, Vector3.up * h }, new[] { 0.045f, 0.04f }, 8); for (int i = 0; i < 3; i++) { float a = i * 2.094f; k.Tube(iron, new[] { new Vector3(Mathf.Cos(a) * 0.8f, 0, Mathf.Sin(a) * 0.8f), Vector3.up * 1.5f }, new[] { 0.025f, 0.025f }, 6); }
                var mast = k.Build("Projektor", decor, GameLayers.World, "landmarks"); mast.transform.position = TerrainGen.At(x, z); var mc = mast.AddComponent<CapsuleCollider>(); mc.radius = 0.25f; mc.height = 4; mc.center = Vector3.up * 2;
                var head = new GameObject("Kafa").transform; head.SetParent(mast.transform, false); head.localPosition = Vector3.up * h; head.LookAt(TerrainGen.At(tx, tz));
                var body = Props.Place(head, "portable_searchlight", Vector3.zero, Quaternion.identity, 2.4f, Era.Always, Hit.None, "", GameLayers.World, 0); body.transform.localPosition = new Vector3(0, -0.2f, 0); body.transform.localRotation = Quaternion.identity;
                var disc = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(disc.GetComponent<Collider>()); disc.name = "Mercek"; disc.transform.SetParent(head, false); disc.transform.localPosition = new Vector3(0, 0.05f, 0.3f); disc.transform.localScale = new Vector3(0.3f, 0.3f, 0.05f);
                var mr = disc.GetComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Plain("ProjektorCami", Color.black, 0.9f, 0, Era.Always, new Color(1500, 1450, 1250)); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; camp.lamps.Add(mr);
                camp.lights.Add(LightingGen.Punctual(head, "Isik", new Vector3(0, 0.05f, 0.4f), new Color(1f, 0.95f, 0.84f), 2600f, 34f, true, 58f, 1024, 1.4f));
            }
            return camp;
        }

        static void Tent(Transform t, float x, float z, float yaw)
        {
            var k = new MeshKit { Rng = new System.Random((int)(x * 3)) }; var cloth = Mats.Plain("Branda", new Color(0.36f, 0.38f, 0.27f), 0.22f, 0, Era.Always, null, true); var pole = Mats.Plain("CadirDiregi", new Color(0.4f, 0.33f, 0.24f), 0.3f);
            const float w = 1.7f, h = 2.35f, l = 2.2f; const int n = 10;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < 5; j++)
                    {
                        Vector3 Q(int a, int b) { float u = a / (float)n, v = b / 5f; return new Vector3(s * w * v, h * (1 - v) - 0.13f * Mathf.Sin(v * Mathf.PI) - 0.10f * Mathf.Sin(u * Mathf.PI) * (1 - v), Mathf.Lerp(-l, l, u)) + new Vector3(0, 0.02f * Mathf.Sin(a * 2.4f + b * 1.7f), 0); }
                        if (s > 0) k.Quad(cloth, Q(i, j + 1), Q(i, j), Q(i + 1, j), Q(i + 1, j + 1)); else k.Quad(cloth, Q(i + 1, j + 1), Q(i + 1, j), Q(i, j), Q(i, j + 1));
                    }
            k.Tri(cloth, new(-w, 0, l), new(0, h - 0.02f, l), new(w, 0, l), Vector2.zero, Vector2.up, Vector2.right); k.Tri(cloth, new(-w, 0, -l), new(0, h, -l), new(-0.5f, 0, -l + 0.1f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(cloth, new(0.6f, 0, -l + 0.1f), new(0, h, -l), new(w, 0, -l), Vector2.zero, Vector2.up, Vector2.right);
            foreach (float e in new[] { -l, l }) k.Beam(pole, new(0, 0, e), new(0, h + 0.15f, e), 0.06f, 0.06f);
            var go = k.Build("Cadir", t, GameLayers.World, "landmarks"); go.transform.SetPositionAndRotation(TerrainGen.At(x, z), Quaternion.Euler(0, yaw, 0)); var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1f, 0); b.size = new Vector3(2.9f, 2f, 4.3f);
        }

        // ------------------------------------------------------------------ sınırlar

        /// <summary>Oyuncunun derin suya ve dağa çıkmasını engelleyen görünmez duvarlar.</summary>
        public static void Bounds(Transform root)
        {
            var t = Group(root, "Sinirlar");
            void Wall(float x0, float z0, float x1, float z1, float h = 16)
            {
                var g = new GameObject("Sinir") { layer = 2 }; g.transform.SetParent(t, false); Vector3 a = new(x0, 0, z0), b = new(x1, 0, z1);
                g.transform.SetPositionAndRotation((a + b) / 2 + Vector3.up * (h / 2 - 5), Quaternion.LookRotation(b - a)); g.AddComponent<BoxCollider>().size = new Vector3(0.6f, h, Vector3.Distance(a, b) + 0.6f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Wall(s * 59, -90, s * 59, 34); Wall(s * 40, 40, s * 40, 118, 30); Wall(s * 59, 34, s * 40, 40, 30);
                Wall(s * 1.5f, -106, s * 1.5f, -90.2f, 9); Wall(s * 1.5f, -90.2f, s * 22, -88.5f, 9); Wall(s * 22, -88.5f, s * 59, -87, 9);
                foreach (float side in new[] { -4.9f, 4.7f })
                    for (float x = 2.35f; x < 59; x += 7.1f) Wall(s * x, TerrainGen.StreamZ(s * x) + side, s * Mathf.Min(59, x + 7.1f), TerrainGen.StreamZ(s * Mathf.Min(59, x + 7.1f)) + side, 9);
                Wall(s * 2.3f, -37.2f, s * 2.3f, -26.8f, 5);
            }
            Wall(-40, 117, 40, 117, 40); Wall(-1.5f, -106, 1.5f, -106, 9);
        }

        public static Transform Group(Transform root, string name) { var g = new GameObject(name).transform; g.SetParent(root, false); return g; }
    }
}
