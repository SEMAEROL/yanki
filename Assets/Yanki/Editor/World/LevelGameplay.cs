using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Yanki.EditorTools
{
    /// <summary>Oynanış nesneleri: lambalar, kapılar, toplanan eşyalar, tetikleyiciler ve NPC'lerin yerleri.</summary>
    public static class LevelGameplay
    {
        static Transform Empty(Transform parent, string name, Vector3 world, float yaw = 0)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.SetPositionAndRotation(world, Quaternion.Euler(0, yaw, 0)); return t;
        }

        static SphereCollider Touch(GameObject go, float radius, Vector3 center) { var s = go.AddComponent<SphereCollider>(); s.isTrigger = true; s.radius = radius; s.center = center; return s; }

        // ------------------------------------------------------------------ lambalar

        static LampPost Lamp(Transform parent, string name, float x, float z, float yaw, float radius, float respawnYaw)
        {
            var go = new GameObject(name) { layer = GameLayers.Interactable }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(TerrainGen.At(x, z), Quaternion.Euler(0, yaw, 0));
            var iron = Mats.Plain("LambaDemiri", new Color(0.13f, 0.12f, 0.11f), 0.45f, 0.85f); var stone = Mats.Surface("mossy_stone_wall", Era.Always);
            var k = new MeshKit { Rng = new System.Random((int)(x * 11)) };
            k.Box(stone, new Vector3(0, 0.12f, 0), new Vector3(0.62f, 0.5f, 0.62f), null, 1, 0.02f);
            k.Tube(iron, new[] { new Vector3(0, 0.3f, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0.55f, 0), new Vector3(0, 2.55f, 0), new Vector3(0, 2.62f, 0) }, new[] { 0.085f, 0.075f, 0.045f, 0.036f, 0.06f }, 12, true);
            var arc = new List<Vector3>(); var rad = new List<float>(); for (int i = 0; i <= 12; i++) { float a = i / 12f * Mathf.PI * 0.98f; arc.Add(new Vector3(0, 2.45f + Mathf.Sin(a) * 0.28f, 0.25f - Mathf.Cos(a) * 0.25f)); rad.Add(0.02f); }
            k.Tube(iron, arc, rad, 8); for (int i = 0; i < 3; i++) k.Box(iron, new Vector3(0, 0.9f + i * 0.7f, 0), new Vector3(0.11f, 0.035f, 0.11f), Quaternion.Euler(0, 45, 0));
            var post = k.Build("Direk", go.transform, GameLayers.World, "landmarks"); var pc = post.AddComponent<CapsuleCollider>(); pc.radius = 0.16f; pc.height = 2.7f; pc.center = Vector3.up * 1.35f;
            var hook = Empty(go.transform, "Fener", go.transform.TransformPoint(new Vector3(0, 2.42f, 0.5f))); hook.localRotation = Quaternion.identity;
            var lan = Props.Place(hook, "Lantern_01", Vector3.zero, Quaternion.identity, 1.7f, Era.Always, Hit.None, "", GameLayers.World, 0); lan.transform.localPosition = new Vector3(0, -0.5f, 0); lan.transform.localRotation = Quaternion.identity;
            foreach (var r in lan.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(fl.GetComponent<Collider>()); fl.name = "Alev"; fl.transform.SetParent(hook, false); fl.transform.localPosition = new Vector3(0, -0.29f, 0); fl.transform.localScale = new Vector3(0.03f, 0.07f, 0.03f);
            var fr = fl.GetComponent<MeshRenderer>(); fr.sharedMaterial = Mats.Plain("Alev", Color.black, 0.1f, 0, Era.Always, new Color(0.01f, 0.01f, 0.01f)); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Touch(go, 0.7f, Vector3.up * 1.2f);
            var flame = LightingGen.Punctual(hook, "Alev isigi", new Vector3(0, -0.27f, 0), new Color(1f, 0.64f, 0.32f), 120f, 24f, true, 0, 512, 0.22f);
            var center = Empty(go.transform, "Hatira merkezi", go.transform.position + Vector3.up * 1.5f);
            Vector3 dir = SunDir; float dist = radius * 2.6f;
            var sun = LightingGen.Punctual(go.transform, "1971 gunesi", Vector3.zero, new Color(1f, 0.74f, 0.46f), 1, dist + radius * 2.4f, true, Mathf.Atan(radius * 1.02f / dist) * Mathf.Rad2Deg * 2f, 2048, 0.35f);
            sun.transform.position = center.position + dir * dist; sun.transform.LookAt(center.position); sun.innerSpotAngle = sun.spotAngle * 0.93f;
            var sparks = ActorGen.Particles(hook, "Kivilcim", ActorGen.UnlitGlow("Kivilcim", new Color(1f, 0.55f, 0.18f) * 60f, "fx_soft"), 0.03f, 1.1f, 2.2f, 0, 0.05f, true, false, 0.25f); var sm = sparks.main; sm.loop = false; sparks.emission.SetBursts(new[] { new ParticleSystem.Burst(0, 45), new ParticleSystem.Burst(0.25f, 30) });
            var dust = ActorGen.Particles(go.transform, "Polen", ActorGen.UnlitGlow("Polen", new Color(1f, 0.82f, 0.5f) * 16f, "fx_soft"), 0.028f, 7f, 0.25f, radius * 3.4f, radius * 0.72f, true); dust.transform.localPosition = Vector3.up * 2f; var ds = dust.shape; ds.scale = new Vector3(1, 0.22f, 1);
            var resp = Empty(go.transform, "Kayit noktasi", TerrainGen.At(x + Mathf.Sin(respawnYaw * Mathf.Deg2Rad) * 1.6f, z + Mathf.Cos(respawnYaw * Mathf.Deg2Rad) * 1.6f, 0.05f), respawnYaw);
            return Wire.Set(go.AddComponent<LampPost>(), ("displayName", name), ("memoryRadius", radius), ("respawnPoint", resp), ("memoryCenter", center), ("flame", flame), ("sun", sun), ("flameCandela", 120f), ("sunCandela", 27f * dist * dist),
                ("glass", fr), ("sparks", sparks), ("dust", dust), ("audioSource", ActorGen.Source(go.transform, "Ses", Vector3.up * 2, 1f, 3, 40)), ("memoryAudio", ActorGen.Source(go.transform, "Hatira sesi", Vector3.up, 0.55f, radius * 0.35f, radius * 1.4f, true, StoryGen.Clip("Ambience/memory"))), ("igniteClip", StoryGen.Clip("Sfx/lamp_ignite")));
        }

        public static readonly Vector3 SunDir = new Vector3(-0.5f, 0.8f, -0.55f).normalized;

        // ------------------------------------------------------------------ toplanan eşyalar

        static T Pick<T>(Transform parent, string name, string model, Vector3 at, float yaw, float scale, string label, string clip, string part = "", float tilt = 0) where T : Pickup
        {
            GameObject go = model == null ? new GameObject(name) : Props.Place(parent, model, at, Quaternion.Euler(tilt, yaw, 0), scale, Era.Always, Hit.None, part, GameLayers.Interactable, 0);
            go.name = name; go.layer = GameLayers.Interactable; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(tilt, yaw, 0));
            var s = Touch(go, 0.45f / go.transform.localScale.x, Vector3.up * 0.1f);
            Glint(go.transform);
            return Wire.Set(go.AddComponent<T>(), ("label", label), ("clip", StoryGen.Clip("Sfx/" + clip)));
        }

        static void Glint(Transform t)
        {
            var g = ActorGen.Particles(t, "Parilti", ActorGen.UnlitGlow("Parilti", new Color(1f, 0.85f, 0.6f) * 14f, "fx_soft"), 0.028f, 1.8f, 0.12f, 5, 0.16f, true, true); g.transform.position = t.position + Vector3.up * 0.15f;
            var m = g.main; m.maxParticles = 14;
        }

        // İtilince devrilen, ses çıkaran eşya. Konum yerden biraz yukarıda verilir, fizik yerine oturtur.
        static void Loose(Transform parent, string model, Vector3 at, float yaw, float mass, bool metal = false, float scale = 1f)
        {
            var go = Props.Place(parent, model, at + Vector3.up * 0.03f, Quaternion.Euler(0, yaw, 0), scale, Era.Always, Hit.Convex, "", GameLayers.Interactable, 0.5f); go.name = "Esya - " + model;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.angularDamping = 0.6f;
            var src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f; src.minDistance = 2f; src.maxDistance = 30f; src.rolloffMode = AudioRolloffMode.Linear;
            string k = metal ? "Sfx/prop_metal_" : "Sfx/prop_wood_"; Wire.Set(go.AddComponent<NoisyProp>(), ("clips", new[] { StoryGen.Clip(k + 0), StoryGen.Clip(k + 1), StoryGen.Clip(k + 2) }));
        }

        static void LooseProps(Transform parent)
        {
            void W(string model, float x, float z, float yaw, float mass, bool metal = false, float scale = 1f) => Loose(parent, model, TerrainGen.At(x, z), yaw, mass, metal, scale);
            W("wooden_bucket_01", 1.6f, -68.5f, 20, 2.5f); W("wicker_basket_01", -3.4f, -58.2f, 70, 1.2f); W("wooden_bucket_01", 4.6f, -53.5f, 130, 2.5f);
            W("wooden_stool_01", 3.6f, -3.5f, 40, 3f); W("jug_01", -4.2f, 6.8f, 10, 1.6f, true, 1.3f); W("wooden_bucket_01", 8.4f, 9.6f, 80, 2.5f); W("brass_pot_01", 12.2f, 13.4f, 0, 1.4f, true);
            W("brass_pot_01", 41.5f, 22.6f, 30, 1.4f, true); W("wooden_bucket_01", 48.2f, 26.0f, 0, 2.5f); W("wooden_stool_01", 45.4f, 18.2f, 200, 3f);
            W("wooden_bucket_01", 4.2f, 52.5f, 60, 2.5f); W("jug_01", 7.6f, 68.8f, 0, 1.6f, true, 1.3f); W("wicker_basket_01", 2.4f, 81.5f, 15, 1.2f);
            W("wooden_stool_01", -38.4f, 15.2f, 110, 3f); W("brass_pot_01", -36.8f, 20.6f, 0, 1.4f, true);
            Loose(parent, "wooden_stool_01", In("Ninenin Evi", 0.9f, -0.4f, 0.04f), 35, 3f); Loose(parent, "wooden_stool_01", In("Yanki Ilkokulu", 1.8f, -0.6f, 0.04f), 75, 3f);
        }

        static void Letter(Transform parent, LetterData data, Vector3 at, float yaw)
        {
            var go = new GameObject("Mektup - " + data.title) { layer = GameLayers.Interactable }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var k = new MeshKit { Rng = new System.Random(data.title.Length) }; var paper = PaperMaterial(); const int n = 6;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { Vector3 Q(int a, int b) { float u = a / (float)n, v = b / (float)n; return new Vector3((u - 0.5f) * 0.21f, 0.006f + 0.014f * Mathf.Sin(u * 5f + v * 2f) * u, (v - 0.5f) * 0.28f); } k.Quad(paper, Q(i, j), Q(i, j + 1), Q(i + 1, j + 1), Q(i + 1, j), new(i / (float)n, j / (float)n), new(i / (float)n, (j + 1f) / n), new((i + 1f) / n, (j + 1f) / n), new((i + 1f) / n, j / (float)n)); }
            k.Build("Kagit", go.transform, GameLayers.Interactable, "landmarks"); Touch(go, 0.5f, Vector3.up * 0.1f); Glint(go.transform);
            Wire.Set(go.AddComponent<LetterPickup>(), ("label", "Oku: " + data.title), ("clip", StoryGen.Clip("Sfx/paper")), ("letter", data));
        }

        static Material PaperMaterial()
        {
            var m = Mats.NewLit(); m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats.Art + "Ui/ui_paper.png")); m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.4f); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_Smoothness", 0.2f);
            return Mats.Finish(m, "Kagit", Era.Always, 0);
        }

        static Vector3 In(string house, float lx, float lz, float up)
        {
            var h = LevelWorld.House(house); var p = Quaternion.Euler(0, h.yaw, 0) * new Vector3(lx, 0, lz); return new Vector3(h.x + p.x, TerrainGen.Height(h.x, h.z) + up, h.z + p.z);
        }

        // ------------------------------------------------------------------ kapılar

        static Door Gate(Transform parent, string name, Vector3 at, float yaw, float width, float height, bool twoLeaves, string key, string locked, bool electric = false, SubtitleSequence comment = null)
        {
            var root = new GameObject(name) { layer = GameLayers.Interactable }; root.transform.SetParent(parent, false); root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var iron = Mats.Plain("KapiDemiri", new Color(0.17f, 0.12f, 0.09f), 0.42f, 0.75f);
            GameObject Leaf(float w)
            {
                var k = new MeshKit(); foreach (float y in new[] { 0.25f, height * 0.55f, height - 0.2f }) k.Box(iron, new Vector3(w / 2, y, 0), new Vector3(w, 0.06f, 0.045f));
                k.Box(iron, new Vector3(0.03f, height / 2, 0), new Vector3(0.06f, height, 0.06f)); k.Box(iron, new Vector3(w - 0.03f, height / 2, 0), new Vector3(0.05f, height, 0.05f)); int n = Mathf.RoundToInt(w / 0.15f);
                for (int i = 1; i < n; i++) { float x = w * i / n; k.Tube(iron, new[] { new Vector3(x, 0.08f, 0), new Vector3(x, height + 0.05f, 0), new Vector3(x, height + 0.2f, 0) }, new[] { 0.013f, 0.013f, 0.002f }, 6); }
                return k.Build("Kanat", root.transform, GameLayers.World, "landmarks");
            }
            void Solid(GameObject l, float w) { var b = l.AddComponent<BoxCollider>(); b.center = new Vector3(w / 2, height / 2, 0); b.size = new Vector3(w, height, 0.1f); l.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true; var o = l.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = b.size; o.carving = true; o.enabled = false; }   // kapalıyken yolu kökteki NavMeshObstacle keser, açılınca kanatlarınki devreye girer
            float lw = twoLeaves ? width / 2 : width;
            var a = Leaf(lw); a.transform.localPosition = new Vector3(-width / 2, 0, 0); Solid(a, lw);
            var ob = root.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.center = Vector3.up * height / 2; ob.size = new Vector3(width, height, 0.35f); ob.carving = true;
            Touch(root, 1.1f, Vector3.up);
            var src = ActorGen.Source(root.transform, "Ses", Vector3.up, 1, 3, 32);
            Door Make(Transform hinge, float angle, NavMeshObstacle o, GameObject host) => Wire.Set(host.AddComponent<Door>(), ("hinge", hinge), ("openAngle", angle), ("keyId", key), ("lockedText", locked), ("obstacle", o), ("audioSource", src), ("openClip", StoryGen.Clip("Sfx/door_open")), ("lockedClip", StoryGen.Clip("Sfx/door_locked")), ("electric", electric), ("lockedLines", comment));
            var door = Make(a.transform, -100, ob, root);
            if (twoLeaves)
            {
                var b = Leaf(lw); b.transform.localPosition = new Vector3(width / 2, 0, 0); b.transform.localRotation = Quaternion.Euler(0, 180, 0); Solid(b, lw);
                Wire.Set(door, ("secondHinge", b.transform));
            }
            Wire.Set(door, ("leaves", root.GetComponentsInChildren<NavMeshObstacle>().Where(o => o != ob).ToArray()));
            return door;
        }

        static void Trigger(Transform parent, string name, Vector3 at, Vector3 size, SubtitleSequence seq)
        {
            var g = new GameObject("Tetik - " + name) { layer = 2 }; g.transform.SetParent(parent, false); g.transform.position = at; var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = size; Wire.Set(g.AddComponent<StoryTrigger>(), ("sequence", seq));
        }

        // ------------------------------------------------------------------ hepsi

        public class Result { public LampPost[] lamps; public TowerBeacon beacon; public Transform towerTop; public Door northGate, schoolGate; public Transform generator, key; public ObjectiveDirector objectives; }

        public static Result Build(Transform root, StoryGen.Story story, LevelWorld.Camp camp, Transform tower, RisingWater water)
        {
            var r = new Result(); var t = LevelWorld.Group(root, "Etkilesim");
            r.lamps = new[]
            {
                Lamp(t, "İskele lambası", 2.9f, -82.5f, 40, 14, 10), Lamp(t, "Köprü lambası", -3.4f, -45.5f, 160, 21, 20), Lamp(t, "Meydan lambası", 5.2f, 3.4f, 230, 20, 330),
                Lamp(t, "Ninemin lambası", -1.6f, 67.2f, 270, 17, 90), Lamp(t, "Okul lambası", -42.5f, 18.5f, 100, 18.5f, 110)
            };
            // Kapılar
            r.northGate = Gate(t, "Yukari Mahalle Kapisi", TerrainGen.At(6, 36.6f, -0.05f), 0, 4f, 3.1f, true, "", "Elektrikle kilitli. Ampullü kabloyu izle: enerji bekçi kampından geliyor", true, story.gateLocked);
            GateLock(t, r.northGate); PowerLine(t, camp); Signs(t); HouseLight(t);
            r.schoolGate = Gate(t, "Okul Kapisi", TerrainGen.At(-34, 12, -0.02f), 90, 1.75f, 2.5f, false, "okul", "Kilitli. Okulun anahtarı ninenin evinde");
            GateFrame(t);
            // Jeneratör
            var gen = Props.Place(t, "portable_generator", camp.generator, Quaternion.Euler(0, 200, 0), 1.5f, Era.Always, Hit.None, "", GameLayers.Interactable, 0); gen.name = "Jenerator"; Touch(gen, 0.6f, Vector3.up * 0.4f);
            var gb = new GameObject("Carpisma") { layer = GameLayers.World }; gb.transform.SetParent(gen.transform, false); var gbc = gb.AddComponent<BoxCollider>(); gbc.center = Vector3.up * 0.3f; gbc.size = new Vector3(0.85f, 0.6f, 0.6f);
            r.generator = gen.transform;
            Wire.Set(gen.AddComponent<GeneratorSwitch>(), ("poweredLights", camp.lights.ToArray()), ("poweredLamps", camp.lamps.ToArray()), ("gate", r.northGate), ("engine", ActorGen.Source(gen.transform, "Motor", Vector3.up * 0.4f, 0.8f, 3, 38, true, StoryGen.Clip("Ambience/generator"), 1, true)), ("stopClip", StoryGen.Clip("Sfx/generator_stop")), ("offLines", story.generatorOff));
            Bell(t);
            // Fener gazı, taş, anahtar, mektup
            var p = LevelWorld.Group(t, "Toplananlar");
            foreach (var (h, x, z) in new[] { ("Kayikhane", 1.0f, 0.4f), ("Balikci Evi", -0.6f, 1.2f), ("Sokak Evi Dogu", -1.8f, 0.8f), ("Firin", -1.4f, 1.0f), ("Yukari Ev 2", 1.2f, 0.4f), ("Yukari Ev 3", -1.0f, 0.5f) }) Pick<OilPickup>(p, "Gaz tenekesi", "metal_jerrycan", In(h, x, z, 0.04f), 30 + x * 50, 0.75f, "Fener gazı al", "pickup");
            foreach (var (x, z) in new[] { (3.9f, -78.5f), (-5f, -66f), (10f, -57f), (3.2f, -49f), (-3.2f, -19f), (4.4f, -6.5f), (-7f, 0.5f), (11.5f, 8.4f), (-24f, 14.5f), (26f, 21f), (31f, 26.5f), (4.2f, 30f), (8.6f, 44f), (3f, 55f), (8f, 72f), (3.6f, 86f), (-37f, 24f) }) Pick<StonePickup>(p, "Tas", "stone_01", TerrainGen.At(x, z, 0.02f), x * 40, 1.7f, "Taş al", "stone_hit_0", "stone_01_LOD0");
            var key = Pick<KeyPickup>(p, "Okul anahtari", null, In("Ninenin Evi", -1.2f, 1.75f, 0.60f), 40, 1, "Okulun anahtarını al", "keys"); Wire.Set(key, ("keyId", "okul"), ("foundText", "Yankı İlkokulu'nun anahtarı"), ("foundLines", story.keyFound)); r.key = key.transform; KeyMesh(key.transform);
            var L = story.letters;
            Letter(p, L[0], new Vector3(0.55f, -0.24f, -90.5f), 20); Letter(p, L[1], TerrainGen.At(16.3f, -74.6f, 0.03f), 70); Letter(p, L[2], In("Cinaralti Kahvesi", -1.1f, 1.45f, 0.59f), -60); Letter(p, L[3], In("Muhtarin Evi", -1.2f, 1.7f, 0.59f), 120);
            Letter(p, L[4], TerrainGen.At(46.6f, 27.5f, 0.63f), 10); Letter(p, L[5], In("Ninenin Evi", -1.7f, 1.8f, 0.59f), -70); Letter(p, L[6], In("Yanki Ilkokulu", -3.7f, -0.05f, 0.92f), 95); Letter(p, L[7], tower.position + new Vector3(-1.4f, Landmarks.TowerTop + 0.03f, 1.9f), 30);
            LooseProps(LevelWorld.Group(root, "Devrilen esyalar"));
            // Kulenin tepesindeki işaret ateşi
            r.towerTop = Empty(tower, "Kule tepesi", tower.position + new Vector3(-1.7f, Landmarks.TowerTop + 0.02f, -1.4f), 180); r.beacon = Beacon(tower);
            // Hikâye tetikleri
            Trigger(t, "Camur", new Vector3(0, 1, -71), new Vector3(60, 8, 3), story.mud); Trigger(t, "Kopru", new Vector3(0, 2, -48.5f), new Vector3(16, 8, 3), story.bridge); Trigger(t, "Kamp", new Vector3(28, 4, 22), new Vector3(3, 8, 14), story.camp);
            // Akış
            var od = LevelWorld.Group(root, "Hedefler").gameObject.AddComponent<ObjectiveDirector>();
            var steps = new ObjectiveDirector.LampStep[]
            {
                new() { objective = "İskelenin başındaki lambayı yak", how = "Yaklaş ve E tuşuna basılı tut", onLit = story.lamp1 },
                new() { objective = "Köprüdeki lambayı bul", how = "Yoldan yukarı, dere yatağına yürü. Yolunu kaybedersen Q ile seslen", onLit = story.lamp2 },
                new() { objective = "Meydandaki lambayı yak", how = "Köprüyü geç, köy sokağını izle", onLit = story.lamp3 },
                new() { objective = "Ninenin evindeki lambayı yak", how = "Açılan kapıdan yukarı çık. Ev solda, kapısında fener yanıyor", onLit = story.lamp4,
                        gate = r.northGate, unlocker = r.generator, unlockObjective = "Bekçi kampındaki jeneratörü kapat", unlockHow = "Yukarı mahallenin kapısı elektrikle kilitli. Meydanın sağındaki projektörlere git" },
                new() { objective = "Okulun bahçesindeki lambayı yak", how = "Elif yanında. Lamba okulun önünde",
                        gate = r.schoolGate, unlocker = r.key, unlockObjective = "Okulun anahtarını al", unlockHow = "Ninenin evinde, masanın üstünde" }
            };
            for (int i = 0; i < steps.Length; i++) steps[i].lamp = r.lamps[i];
            Wire.Set(od, ("steps", steps), ("beacon", r.beacon), ("elifFoundLines", story.elif), ("floodLines", story.flood), ("water", water)); r.objectives = od;
            return r;
        }

        // ------------------------------------------------------------------ yol gösteren işaretler

        /// <summary>Kapı ayağındaki elektrik kutusu: kilitliyken kırmızı, açılınca yeşil lamba; altında uyarı levhası.</summary>
        static void GateLock(Transform t, Door gate)
        {
            float y = TerrainGen.Height(6, 36.3f); var steel = Mats.Plain("PanoSaci", new Color(0.30f, 0.33f, 0.34f), 0.45f, 0.6f);
            var k = new MeshKit(); k.Box(steel, new Vector3(8.2f, y + 1.55f, 35.77f), new Vector3(0.38f, 0.55f, 0.18f)); k.Box(steel, new Vector3(8.2f, y + 1.85f, 35.77f), new Vector3(0.44f, 0.04f, 0.24f)); k.Build("Kilit panosu", t, GameLayers.World, "landmarks");
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(bulb.GetComponent<Collider>()); bulb.name = "Durum lambasi"; bulb.transform.SetParent(t, false); bulb.transform.position = new Vector3(8.2f, y + 1.98f, 35.72f); bulb.transform.localScale = Vector3.one * 0.12f;
            var mr = bulb.GetComponent<MeshRenderer>(); mr.sharedMaterial = Mats.Plain("DurumLambasi", Color.black, 0.8f, 0, Era.Always, new Color(40, 3, 1)); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var l = LightingGen.Punctual(bulb.transform, "Isik", Vector3.zero, new Color(1f, 0.08f, 0.03f), 26f, 7f, false); l.transform.position = new Vector3(8.0f, y + 2.0f, 35.3f);
            Wire.Set(gate, ("statusLamp", mr), ("statusLight", l));
            Board(t, "sign_warning", new Vector3(3.78f, y + 1.75f, 35.82f), 180, 0.62f, 0.434f);
        }

        /// <summary>Kapıdan jeneratöre uzanan ampullü kablo. Oyuncu bunu izleyerek kampı bulur; jeneratör susunca söner.</summary>
        /// <summary>Kapıdan jeneratöre giden kablonun direkleri (x, z).</summary>
        public static readonly Vector2[] Cable = { new(9.2f, 35.2f), new(15.5f, 34.2f), new(22f, 33.4f), new(28.5f, 32.6f), new(34.5f, 32.6f), new(40.5f, 32.8f), new(46.5f, 32.4f), new(50.2f, 30.9f) };

        static void PowerLine(Transform t, LevelWorld.Camp camp)
        {
            var root = LevelWorld.Group(t, "Ampullu kablo"); var wood = Mats.Surface("bark_brown_02", Era.Always); var rubber = Mats.Plain("KabloLastigi", new Color(0.015f, 0.015f, 0.015f), 0.35f); var glow = Mats.Plain("KabloAmpulu", Color.black, 0.7f, 0, Era.Always, new Color(520, 290, 95));
            var poles = Cable; var tops = poles.Select((p, i) => TerrainGen.At(p.x, p.y, i == poles.Length - 1 ? 1.1f : 2.75f)).ToArray();
            var k = new MeshKit { Rng = new System.Random(8) }; var b = new MeshKit();
            for (int i = 0; i < poles.Length; i++)
            {
                if (i < poles.Length - 1)
                {
                    k.Tube(wood, new[] { TerrainGen.At(poles[i].x, poles[i].y, -0.3f), tops[i] + new Vector3(k.R(-.05f, .05f), 0.12f, k.R(-.05f, .05f)) }, new[] { 0.055f, 0.04f }, 8, true);
                    var c = new GameObject("Direk") { layer = GameLayers.World }; c.transform.SetParent(root, false); c.transform.position = TerrainGen.At(poles[i].x, poles[i].y); var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 0.07f; cc.height = 3f; cc.center = Vector3.up * 1.4f;
                }
                Vector3 a = i == 0 ? new Vector3(8.2f, TerrainGen.Height(6, 36.3f) + 1.85f, 35.75f) : tops[i - 1], z = tops[i]; float len = Vector3.Distance(a, z); int n = Mathf.Max(4, Mathf.RoundToInt(len / 0.4f)); var path = new Vector3[n + 1]; var rad = new float[n + 1];
                for (int j = 0; j <= n; j++) { float u = j / (float)n; path[j] = Vector3.Lerp(a, z, u) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * len * 0.055f); rad[j] = 0.012f; }
                k.Tube(rubber, path, rad, 5);
                for (int j = 2; j < n; j += 3) { var p = path[j]; k.Tube(rubber, new[] { p, p + Vector3.down * 0.06f }, new[] { 0.014f, 0.016f }, 6); b.Tube(glow, new[] { p + Vector3.down * 0.055f, p + Vector3.down * 0.075f, p + Vector3.down * 0.105f, p + Vector3.down * 0.13f }, new[] { 0.012f, 0.028f, 0.030f, 0.008f }, 8, true); }
            }
            k.Build("Kablo", root, GameLayers.World, "landmarks"); var bulbs = b.Build("Ampuller", root, GameLayers.World, "landmarks", false, false);
            camp.lamps.Add(bulbs.GetComponent<MeshRenderer>());
            foreach (int i in new[] { 0, 2, 4, 6 }) camp.lights.Add(LightingGen.Punctual(root, "Kablo isigi", tops[i] + Vector3.down * 0.35f - root.position, new Color(1f, 0.66f, 0.34f), 34f, 11f, false));
        }

        static void Board(Transform t, string image, Vector3 at, float yaw, float w, float h, float post = 0)
        {
            var m = Mats.NewLit(); m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats.Art + $"Ui/{image}.png")); m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.5f); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_Smoothness", 0.25f);
            m = Mats.Finish(m, image, Era.Always, 0); var k = new MeshKit { Rng = new System.Random(image.Length) }; var q = Quaternion.Euler(0, yaw, 0); Vector3 x = q * Vector3.right * w / 2, y = Vector3.up * h / 2, f = q * Vector3.forward * 0.012f;
            // Ön ve arka yüz aynı yöne okunur
            k.Quad(m, at + f + x - y, at + f + x + y, at + f - x + y, at + f - x - y, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            if (post > 0) k.Beam(Mats.Surface("medieval_wood", Era.Always), at - q * Vector3.forward * 0.05f + Vector3.down * post, at - q * Vector3.forward * 0.05f + Vector3.up * (h / 2 + 0.1f), 0.09f, 0.09f, 0.004f);
            k.Build("Levha " + image, t, GameLayers.World, "landmarks");
        }

        static void Signs(Transform t)
        {
            // Meydandaki yön direği: güneyden gelen oyuncuya bakar
            var at = TerrainGen.At(2.4f, 7.6f); var k = new MeshKit { Rng = new System.Random(4) }; k.Beam(Mats.Surface("medieval_wood", Era.Always), at + Vector3.down * 0.4f, at + Vector3.up * 2.75f, 0.13f, 0.13f, 0.006f); k.Build("Yon diregi", t, GameLayers.World, "landmarks");
            var c = new GameObject("Yon diregi carpisma") { layer = GameLayers.World }; c.transform.SetParent(t, false); c.transform.position = at + Vector3.up * 1.3f; var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 0.1f; cc.height = 2.8f;
            Board(t, "sign_yukari", at + new Vector3(0.12f, 2.45f, -0.09f), 176, 1.25f, 0.26f); Board(t, "sign_okul", at + new Vector3(-0.28f, 2.12f, -0.09f), 184, 1.1f, 0.23f); Board(t, "sign_kamp", at + new Vector3(0.26f, 1.8f, -0.09f), 172, 1.2f, 0.25f);
        }

        /// <summary>Ninenin kapısında yanan fener: yukarı mahallede ışığı olan tek ev.</summary>
        static void HouseLight(Transform t)
        {
            var at = In("Ninenin Evi", 1.35f, -4.35f, 2.15f); var g = Empty(t, "Kapi feneri", at);
            var lan = Props.Place(g, "Lantern_01", Vector3.zero, Quaternion.identity, 1.5f, Era.Always, Hit.None, "", GameLayers.World, 0); lan.transform.localPosition = new Vector3(0, -0.4f, 0); lan.transform.localRotation = Quaternion.identity; foreach (var r in lan.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(fl.GetComponent<Collider>()); fl.name = "Alev"; fl.transform.SetParent(g, false); fl.transform.localPosition = new Vector3(0, -0.24f, 0); fl.transform.localScale = new Vector3(0.05f, 0.09f, 0.05f);
            var fr = fl.GetComponent<MeshRenderer>(); fr.sharedMaterial = Mats.Plain("KapiFeneriAlevi", Color.black, 0.1f, 0, Era.Always, new Color(900, 420, 120)); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LightingGen.Punctual(g, "Isik", new Vector3(0, -0.2f, 0), new Color(1f, 0.62f, 0.3f), 95f, 17f, true, 0, 512, 0.8f);
        }

        static void KeyMesh(Transform t)
        {
            var m = Mats.Plain("EskiPirinc", new Color(0.62f, 0.45f, 0.2f), 0.55f, 1); var k = new MeshKit(); var ring = new List<Vector3>(); var rad = new List<float>(); for (int i = 0; i <= 18; i++) { float a = i / 18f * 6.2832f; ring.Add(new Vector3(Mathf.Cos(a) * 0.026f, 0.008f, Mathf.Sin(a) * 0.026f - 0.07f)); rad.Add(0.005f); }
            k.Tube(m, ring, rad, 7); k.Tube(m, new[] { new Vector3(0, 0.008f, -0.045f), new Vector3(0, 0.008f, 0.07f) }, new[] { 0.006f, 0.006f }, 8, true); k.Box(m, new Vector3(0.016f, 0.008f, 0.058f), new Vector3(0.026f, 0.006f, 0.008f)); k.Box(m, new Vector3(0.013f, 0.008f, 0.042f), new Vector3(0.02f, 0.006f, 0.008f)); k.Build("Anahtar", t, GameLayers.Interactable, "landmarks");
        }

        static void GateFrame(Transform t)
        {
            var k = new MeshKit { Rng = new System.Random(3) }; var s = Mats.Surface("old_stone_wall", Era.Always); float y = TerrainGen.Height(6, 36.3f);
            foreach (float x in new[] { 3.65f, 8.35f }) { k.Box(s, new Vector3(x, y + 1.7f, 36.4f), new Vector3(0.75f, 4.4f, 1.1f), null, 1, 0.012f); k.Box(s, new Vector3(x, y + 3.98f, 36.4f), new Vector3(0.95f, 0.18f, 1.3f)); }
            k.Build("Kapi Ayaklari", t, GameLayers.World, "landmarks", true);
        }

        static void Bell(Transform t)
        {
            var root = new GameObject("Okul cani") { layer = GameLayers.Interactable }; root.transform.SetParent(t, false); root.transform.SetPositionAndRotation(TerrainGen.At(-30.6f, 16.4f), Quaternion.Euler(0, 70, 0));
            var k = new MeshKit { Rng = new System.Random(3) }; var w = Mats.Surface("medieval_wood", Era.Always, new Color(0.8f, 0.75f, 0.7f)); foreach (float x in new[] { -0.75f, 0.75f }) k.Beam(w, new Vector3(x, -0.4f, 0), new Vector3(x, 2.9f, 0), 0.16f, 0.16f, 0.006f); k.Beam(w, new Vector3(-0.95f, 2.85f, 0), new Vector3(0.95f, 2.85f, 0), 0.16f, 0.18f, 0.006f);
            var rope = Mats.Plain("Ip", new Color(0.5f, 0.42f, 0.3f), 0.15f); var pts = new[] { new Vector3(0.3f, 2.75f, 0.1f), new Vector3(0.32f, 1.9f, 0.12f), new Vector3(0.3f, 1.0f, 0.13f) }; k.Tube(rope, pts, new[] { 0.013f, 0.013f, 0.02f }, 6, true);
            var frame = k.Build("Cerceve", root.transform, GameLayers.World, "landmarks"); foreach (float x in new[] { -0.75f, 0.75f }) { var b = frame.AddComponent<BoxCollider>(); b.center = new Vector3(x, 1.4f, 0); b.size = new Vector3(0.2f, 3, 0.2f); }
            var bell = new GameObject("Can").transform; bell.SetParent(root.transform, false); bell.localPosition = new Vector3(0, 2.75f, 0); var kb = new MeshKit(); var brass = Mats.Plain("CanBronzu", new Color(0.42f, 0.33f, 0.18f), 0.5f, 1);
            kb.Tube(brass, new[] { new Vector3(0, -0.06f, 0), new Vector3(0, -0.12f, 0), new Vector3(0, -0.2f, 0), new Vector3(0, -0.36f, 0), new Vector3(0, -0.48f, 0), new Vector3(0, -0.52f, 0) }, new[] { 0.02f, 0.10f, 0.135f, 0.155f, 0.21f, 0.235f }, 20, true); kb.Build("Govde", bell, GameLayers.World, "landmarks");
            Touch(root, 0.9f, Vector3.up); Wire.Set(root.AddComponent<BellRope>(), ("bell", bell), ("audioSource", ActorGen.Source(root.transform, "Ses", Vector3.up * 2.5f, 1, 8, 110)), ("clip", StoryGen.Clip("Sfx/bell")));
        }

        static TowerBeacon Beacon(Transform tower)
        {
            var go = new GameObject("Isaret atesi") { layer = GameLayers.Interactable }; go.transform.SetParent(tower, false); go.transform.localPosition = new Vector3(-0.6f, Landmarks.TowerTop, 0.4f);
            var k = new MeshKit { Rng = new System.Random(5) }; var iron = Mats.Plain("MangalDemiri", new Color(0.1f, 0.09f, 0.08f), 0.4f, 0.8f); k.Tube(iron, new[] { new Vector3(0, 0.5f, 0), new Vector3(0, 0.62f, 0), new Vector3(0, 0.85f, 0) }, new[] { 0.28f, 0.42f, 0.55f }, 16); for (int i = 0; i < 4; i++) { float a = i * 1.571f + 0.6f; k.Beam(iron, new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f), new Vector3(Mathf.Cos(a) * 0.36f, 0.6f, Mathf.Sin(a) * 0.36f), 0.05f, 0.05f); }
            var wood = Mats.Surface("bark_brown_02", Era.Always); for (int i = 0; i < 11; i++) { float a = i * 0.6f; k.Tube(wood, new[] { new Vector3(Mathf.Cos(a) * 0.4f, 0.7f, Mathf.Sin(a) * 0.4f), new Vector3(-Mathf.Cos(a) * 0.12f, 1.12f + i * 0.015f, -Mathf.Sin(a) * 0.12f) }, new[] { 0.05f, 0.04f }, 7, true); }
            var body = k.Build("Mangal", go.transform, GameLayers.World, "landmarks"); var c = body.AddComponent<CapsuleCollider>(); c.radius = 0.5f; c.height = 1.3f; c.center = Vector3.up * 0.6f; Touch(go, 1.1f, Vector3.up);
            var fire = ActorGen.Particles(go.transform, "Ates", ActorGen.UnlitGlow("Ates", new Color(1f, 0.80f, 0.62f) * 2.6f, "fx_flame", false), 1.5f, 0.8f, 0.25f, 20, 0.22f, true, false, -0.03f); fire.transform.localPosition = Vector3.up * 1.55f; ActorGen.Flipbook(fire, 8, 4);
            var sp = ActorGen.Particles(fire.transform, "Kor", ActorGen.UnlitGlow("Kor", new Color(1f, 0.5f, 0.15f) * 14f, "fx_soft"), 0.05f, 2.6f, 2.4f, 26, 0.3f, true, false, -0.12f); sp.transform.localPosition = Vector3.up * 0.4f;
            var light = LightingGen.Punctual(go.transform, "Isik", Vector3.up * 1.9f, new Color(1f, 0.58f, 0.25f), 420, 60, true, 0, 1024, 0.08f);
            return Wire.Set(go.AddComponent<TowerBeacon>(), ("fireLight", light), ("fire", fire), ("audioSource", ActorGen.Source(go.transform, "Ses", Vector3.up, 0.9f, 4, 60, true, StoryGen.Clip("Ambience/fire"))), ("igniteClip", StoryGen.Clip("Sfx/lamp_ignite")), ("candela", 420f));
        }

        // ------------------------------------------------------------------ NPC'ler

        public static ElifBrain Npcs(Transform root, StoryGen.Configs cfg, ActorGen.Controllers ctrl, Result r, StoryGen.Story story)
        {
            var t = LevelWorld.Group(root, "NPC"); int id = 0;
            var men = new Queue<string>(new[] { "SAATÇİ NURİ", "BALIKÇI HASAN", "KAHVECİ RIFAT", "DEMİRCİ OSMAN", "FIRINCI HALİL", "ÇOBAN YUSUF", "MARANGOZ ALİ", "NALBANT İSMAİL", "TERZİ HÜSEYİN", "DEĞİRMENCİ SALİH", "ARICI VELİ", "MUHTAR KEMAL", "KAYIKÇI DURSUN" });
            var women = new Queue<string>(new[] { "EBE FATMA", "ÖĞRETMEN NERMİN", "DOKUMACI HATİCE", "GELİN AYŞE" });
            void S(float x, float z, int kind, bool dormant, string act) { ActorGen.Suskun(t, TerrainGen.At(x, z), x * 37 + z * 11, kind, dormant, act, cfg, ctrl, ++id, story, (kind == 2 ? women : men).Dequeue()); }
            // Göl dibi
            S(-6.5f, -64, 0, true, "Work"); S(7.5f, -58, 2, true, "Wave"); S(-19, -55, 1, false, "Talk"); S(19, -66, 0, true, "Work"); S(14, -47.5f, 1, false, "Work");
            // Köy sokağı ve meydan
            S(3.4f, -10, 2, false, "Wave"); S(-8, 3.4f, 0, true, "Talk"); S(9.5f, 6, 1, false, "Talk"); S(-4.5f, 13.5f, 1, true, "Work"); S(-23, 13, 0, false, "Talk");
            // Yukarı mahalle, okul, kule tepesi
            S(9.5f, 57, 0, false, "Wave"); S(-4, 73.5f, 1, false, "Work"); S(13, 71, 2, true, "Talk"); S(-41, 25, 0, false, "Wave"); S(-39, 7, 2, true, "Wave"); S(1, 88, 1, false, "Talk"); S(12, 92, 0, true, "Work");
            int g = 0; var ex = Empty(t, "Tahliye noktasi", TerrainGen.At(57, 27));
            void G(params Vector2[] pts) { var route = pts.Select((p, i) => Empty(t, $"Durak {g + 1}.{i + 1}", TerrainGen.At(p.x, p.y))).ToArray(); ActorGen.Guard(t, route[0].position, route, ex, cfg, ctrl, ++g, story); }
            G(new(39, 18), new(47, 15), new(52, 23), new(44, 25)); G(new(36, 22), new(27, 22), new(13, 21), new(9, 26), new(24, 25)); G(new(47.6f, 23.5f), new(53, 25.2f), new(49, 21)); G(new(9, 47), new(9.5f, 62), new(3.5f, 78), new(9, 84));
            var el = In("Yanki Ilkokulu", 0.7f, 0.9f, 0.05f);
            var elif = ActorGen.Elif(t, el, 90, cfg, ctrl, r.objectives, r.towerTop, story); Wire.Set(r.objectives, ("elif", elif));
            // Nine: her lambada aynı kişi bekler
            var farewell = Empty(t, "Nine veda", TerrainGen.At(3.2f, 7.2f), 200); var spots = new Vector2[] { new(0.2f, -79.6f), new(-0.4f, -48.2f), new(2.0f, 1.0f), new(-4.3f, 65.2f), new(-45.2f, 15.6f) };
            for (int i = 0; i < 5; i++) ActorGen.Nine(t, i, TerrainGen.At(spots[i].x, spots[i].y), r.lamps[i], cfg, ctrl, r.objectives, story.nine[i], i == 4 ? elif : null, i == 3 ? farewell : null);
            return elif;
        }
    }
}
