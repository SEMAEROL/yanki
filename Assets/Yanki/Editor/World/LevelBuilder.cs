using System.Linq;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Yankı köyünü baştan kurar. Adımlar sırayla çalışır ve sahneyi kaydeder; elle yapılan sahne düzenlemeleri silinir,
    /// kalıcı değişiklikler kurucu sınıflarda veya Data klasöründeki ayar dosyalarında yapılmalıdır.
    /// </summary>
    public static class LevelBuilder
    {
        public const string ScenePath = "Assets/Yanki/Scenes/Yanki.unity";
        static Transform World => GameObject.Find("Dunya").transform;

        [MenuItem("Yanki/Oyunu oyna", priority = 0)]
        static void Play()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Yanki/Geliştirici/Köyü koddan yeniden üret...", priority = 100)]
        static void AskAndBuild()
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Köyü yeniden üret", "Önce oyunu durdur.", "Tamam"); return; }
            if (EditorUtility.DisplayDialog("Köyü yeniden üret",
                "Bu komut oyunu başlatmaz. Köyün bütün modellerini siler ve koddan yeniden üretir. Sahnede elle yaptığın değişiklikler de silinir.\n\nBir iki dakika sürebilir, bitene kadar Unity'yi kapatma. Yarıda kalırsa eski köy kendiliğinden geri gelir.\n\nYalnızca oynamak istiyorsan Vazgeç'e bas.",
                "Yeniden üret", "Vazgeç")) BuildAll();
        }

        public static void BuildAll()
        {
            var steps = new (string name, System.Func<string> run)[] { ("Zemin", Step1Ground), ("Evler", Step2Houses), ("Kule, köprü, duvarlar", Step3Structures), ("Bitkiler", Step4Plants), ("Eşyalar", Step5Decor), ("Karakterler ve arayüz", Step6Gameplay), ("Yürüme alanı", Step7Nav) };
            BuildBackup.Take();
            try
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Köy yeniden üretiliyor, Unity'yi kapatma", $"{i + 1} / {steps.Length}  {steps[i].name}", (float)i / steps.Length);
                    steps[i].run();
                }
                BuildBackup.Done();
            }
            catch
            {
                BuildBackup.Restore();           // yarım köy bırakma
                throw;
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        public static string Step1Ground()
        {
            Mats.Clear(); MeshKit.ClearStore();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var root = new GameObject("Dunya").transform;
            LevelWorld.Prepare(); LevelWorld.Ground(root);
            var b = root.gameObject.AddComponent<GroundBinder>();
            Wire.Set(b, ("textures", AssetDatabase.LoadAssetAtPath<GroundTextures>("Assets/Yanki/Data/GroundTextures.asset")));
            return Save("zemin");
        }

        public static string Step2Houses() { LevelWorld.Prepare(); LevelWorld.Houses(World); return Save("evler"); }
        public static string Step3Structures() { LevelWorld.Prepare(); LevelWorld.Structures(World); LevelWorld.Bounds(World); return Save("yapilar"); }
        public static string Step4Plants() { LevelWorld.Prepare(); LevelWorld.Plants(World); return Save("bitkiler"); }
        public static string Step5Decor() { LevelWorld.Prepare(); LevelWorld.DecorLake(World); LevelWorld.DecorVillage(World); LevelWorld.DecorUpper(World); return Save("dekor"); }

        // ------------------------------------------------------------------ oynanış ve sistemler

        public static string Step6Gameplay()
        {
            LevelWorld.Prepare();
            foreach (var old in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (old.name is "Oyun" or "Isik") Object.DestroyImmediate(old);
            var oldCamp = World.Find("Bekci Kampi"); if (oldCamp) Object.DestroyImmediate(oldCamp.gameObject);
            var story = StoryGen.Build(); var cfg = StoryGen.BuildConfigs(); var ctrl = ActorGen.BuildControllers();
            var lightRoot = new GameObject("Isik").transform; var rig = LightingGen.Build(lightRoot);
            var game = new GameObject("Oyun").transform;
            var tower = GameObject.Find("Saat Kulesi").transform;
            foreach (var n in new[] { "Isaret atesi", "Kule tepesi" }) while (tower.Find(n)) Object.DestroyImmediate(tower.Find(n).gameObject);
            var camp = LevelWorld.BuildCamp(World);

            var sys = LevelWorld.Group(game, "Sistemler"); var go = sys.gameObject;
            Wire.Set(go.AddComponent<MemoryField>(), ("sunDirection", LevelGameplay.SunDir));
            var water = Wire.Set(go.AddComponent<RisingWater>(), ("surface", rig.lake.transform), ("finalLevel", 18.5f), ("riseSeconds", 112f), ("roar", ActorGen.Source(sys, "Sel sesi", Vector3.zero, 0, 1, 500, true, StoryGen.Clip("Ambience/flood"), 0)));
            go.AddComponent<DangerMonitor>();
            var dawn = Wire.Set(go.AddComponent<DawnController>(), ("moon", rig.moon), ("sun", rig.sun), ("nightVolume", rig.night), ("dawnVolume", rig.dawn), ("sunLux", 34f));

            var play = LevelGameplay.Build(game, story, camp, tower, water);

            // Kamera
            var camGo = new GameObject("Ana Kamera") { tag = "MainCamera" }; camGo.transform.SetParent(game, false);
            var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.08f; cam.farClipPlane = 650; cam.fieldOfView = 52; camGo.AddComponent<AudioListener>();
            var hd = camGo.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; hd.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; hd.allowDynamicResolution = true; hd.allowDeepLearningSuperSampling = true; hd.dithering = true;
            var brain = camGo.AddComponent<CinemachineBrain>(); brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0); brain.CustomBlends = Blends();
            var rigGo = new GameObject("Kamera Hedefi").transform; rigGo.SetParent(game, false);

            var start = new Vector3(0, -0.22f, -101.5f);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Yanki/Data/Kontroller.inputactions");
            var motor = ActorGen.Player(game, start, Quaternion.identity, cfg, ctrl, actions, play.objectives, story, rigGo, camGo.transform, out var parts);
            var startPoint = new GameObject("Baslangic").transform; startPoint.SetParent(game, false); startPoint.position = start;

            var follow = VCam(game, "Oyun Kamerasi", 52); follow.Priority = 10; follow.Follow = rigGo;
            var tp = follow.gameObject.AddComponent<CinemachineThirdPersonFollow>(); tp.Damping = new Vector3(0.12f, 0.22f, 0.18f); tp.ShoulderOffset = new Vector3(0.46f, 0f, 0f); tp.VerticalArmLength = 0.06f; tp.CameraSide = 1; tp.CameraDistance = 2.7f;
            var ob = tp.AvoidObstacles; ob.Enabled = true; ob.CollisionFilter = GameLayers.Walkable; ob.IgnoreTag = "Player"; ob.CameraRadius = 0.19f; ob.DampingIntoCollision = 0.05f; ob.DampingFromCollision = 0.55f; tp.AvoidObstacles = ob;
            follow.gameObject.AddComponent<CinemachineImpulseListener>();
            var noise = follow.gameObject.AddComponent<CinemachineBasicMultiChannelPerlin>(); noise.NoiseProfile = AssetDatabase.FindAssets("Handheld_normal_mild t:NoiseSettings").Select(g => AssetDatabase.LoadAssetAtPath<NoiseSettings>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(); noise.AmplitudeGain = 0.45f; noise.FrequencyGain = 0.6f;
            var impulse = rigGo.gameObject.AddComponent<CinemachineImpulseSource>();
            Wire.Set(rigGo.gameObject.AddComponent<CameraRig>(), ("motor", motor), ("input", parts.input), ("thrower", parts.thrower), ("cam", follow), ("follow", tp), ("impulse", impulse));

            Wire.Set(go.AddComponent<Benchmark>(), ("motor", motor), ("rig", rigGo.GetComponent<CameraRig>()), ("player", motor.GetComponent<PlayerInteractor>()), ("objectives", play.objectives));

            // Dere akıntısı
            var river = new GameObject("Dere akintisi") { layer = 2 }; river.transform.SetParent(game, false); river.transform.position = new Vector3(0, -2.2f, -32);
            var rz = river.AddComponent<BoxCollider>(); rz.isTrigger = true; rz.size = new Vector3(126, 3.4f, 14);
            Wire.Set(river.AddComponent<RiverCurrent>(), ("motor", motor), ("health", parts.health), ("water", water), ("audioSource", ActorGen.Source(river.transform, "Ses", Vector3.zero, 0.9f, 1, 60, false, null, 0)), ("splash", StoryGen.Clip("Sfx/splash")));

            // NPC'ler, sandal, Rıza Kaptan
            var elif = LevelGameplay.Npcs(game, cfg, ctrl, play, story);
            var boat = Landmarks.Boat(game, "Riza'nin Sandali", Era.Always); boat.transform.SetPositionAndRotation(new Vector3(2.35f, -1.12f, -100.2f), Quaternion.Euler(0, 4, 0));
            var bc = boat.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.35f, 0); bc.size = new Vector3(1.4f, 0.7f, 4.4f);
            ActorGen.Riza(boat.transform, Vector3.zero, 0, ctrl, story.riza).transform.parent.localPosition = new Vector3(0, 0.12f, -0.35f);
            boat.transform.Find("Riza Kaptan").localRotation = Quaternion.Euler(0, -75, 0);
            LightingGen.Punctual(boat.transform, "Sandal feneri", new Vector3(0, 1.15f, 1.7f), new Color(1f, 0.64f, 0.32f), 55, 14, true, 0, 512, 0.8f);
            var lan = Props.Place(boat.transform, "Lantern_01", Vector3.zero, Quaternion.identity, 1.2f, Era.Always, Hit.None, "", GameLayers.World, 0); lan.transform.localPosition = new Vector3(0, 0.62f, 1.7f); lan.transform.localRotation = Quaternion.identity; foreach (var r in lan.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            Transform At(string n, Vector3 p) { var x = new GameObject(n).transform; x.SetParent(game, false); x.position = p; return x; }
            var arrival = Wire.Set(boat.AddComponent<BoatArrival>(), ("from", At("Sandal gelis", new Vector3(34, 0, 60))), ("to", At("Sandal varis", new Vector3(13.2f, 0, 95.5f))));

            // Ses, görüntü efektleri, arayüz
            var quality = Wire.Set(go.AddComponent<QualityController>(), ("cameraData", hd), ("profile", rig.nightProfile));
            AudioSource A(string n, string clip, float vol = 0, bool play2 = true) => ActorGen.Source(camGo.transform, n, Vector3.zero, vol, 1, 500, true, StoryGen.Clip(clip), 0, play2);
            var one = ActorGen.Source(camGo.transform, "Tek sesler", Vector3.zero, 0.9f, 1, 500, false, null, 0);
            Wire.Set(camGo.AddComponent<AudioDirector>(), ("theme", A("Muzik tema", "Music/theme")), ("explore", A("Muzik kesif", "Music/explore")), ("dangerTrack", A("Muzik tehlike", "Music/danger")), ("finale", A("Muzik final", "Music/finale", 0, false)), ("ending", A("Muzik son", "Music/ending", 0, false)),
                ("night", A("Gece", "Ambience/night")), ("water", A("Su", "Ambience/water")), ("siren", A("Siren", "Ambience/siren", 0.32f, false)), ("oneShot", one), ("sting", StoryGen.Clip("Sfx/sting")));
            Wire.Set(go.AddComponent<DialogueDirector>(), ("narrator", ActorGen.Source(camGo.transform, "Anlatan ses", Vector3.zero, 1f, 1, 500, false, null, 0)));
            Wire.Set(go.AddComponent<ScreenEffects>(), ("dangerVolume", rig.danger), ("hurtVolume", rig.hurt), ("waterVolume", rig.water), ("memoryVolume", rig.memory), ("heartbeat", A("Kalp", "Sfx/heartbeat")), ("hurtClips", new[] { StoryGen.Clip("Sfx/hurt_0"), StoryGen.Clip("Sfx/hurt_1") }), ("oneShot", one));
            var ui = UiGen.Build(game, parts.input, parts.interactor, quality, play.objectives);

            Wire.Set(go.AddComponent<GameManager>(), ("player", parts.health), ("motor", motor), ("startPoint", startPoint), ("water", water), ("introLines", story.intro), ("introSeconds", 17f));
            Cinematics(game, play, water, dawn, story, elif.gameObject, arrival, ui);
            var mixer = MixerGen.Build();
            Wire.Set(camGo.GetComponent<AudioDirector>(), ("mixer", mixer));
            Debug.Log("Mikser: " + MixerGen.Route(mixer));
            return Save("oynanis");
        }

        static CinemachineCamera VCam(Transform parent, string name, float fov)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var c = g.AddComponent<CinemachineCamera>(); c.Priority = 0;
            var l = LensSettings.Default; l.FieldOfView = fov; l.NearClipPlane = 0.08f; l.FarClipPlane = 650; c.Lens = l; return c;
        }

        static CinemachineBlenderSettings Blends()
        {
            const string p = "Assets/Yanki/Settings/KameraGecisleri.asset"; AssetDatabase.DeleteAsset(p); var b = ScriptableObject.CreateInstance<CinemachineBlenderSettings>();
            b.CustomBlends = new[] { new CinemachineBlenderSettings.CustomBlend { From = "**ANY CAMERA**", To = "Oyun Kamerasi", Blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.4f) } };
            AssetDatabase.CreateAsset(b, p); return b;
        }

        static void Cinematics(Transform game, LevelGameplay.Result play, RisingWater water, DawnController dawn, StoryGen.Story story, GameObject elif, BoatArrival boat, UiGen.Ui ui)
        {
            var root = new GameObject("Sinematik").transform; root.SetParent(game, false); int n = 0; Vector3 top = play.towerTop.position;
            CinematicDirector.Shot Shot(Vector3 a, Vector3 la, Vector3 b, Vector3 lb, float fov, float s)
            {
                var c = VCam(root, "Cekim " + ++n, fov); Transform P(string k, Vector3 p, Vector3 l) { var t = new GameObject(k + n).transform; t.SetParent(root, false); t.position = p; t.LookAt(l); return t; }
                var f = P("bas", a, la); var e = P("son", b, lb); c.transform.SetPositionAndRotation(f.position, f.rotation); return new CinematicDirector.Shot { cam = c, from = f, to = e, seconds = s };
            }
            Vector3 G(float x, float z, float up) => TerrainGen.At(x, z, up); Vector3 tw = LevelWorld.TowerAt + Vector3.up * 9.4f;
            var menu = Shot(new(-7.5f, 1.5f, -97), new(4, 2.4f, -78), new(-4.6f, 1.9f, -99), new(6, 2.8f, -78), 40, 46);
            var intro = new[] { Shot(new(-34, 14, -120), new(6, 6, -20), new(-14, 9, -112), new(4, 5, -20), 38, 6f), Shot(new(5.2f, 0.55f, -97.2f), new(1.6f, 0.5f, -100.4f), new(4.2f, 0.7f, -96.2f), new(1.2f, 0.6f, -100.6f), 34, 5.6f), Shot(new(-1.7f, 1.75f, -104.2f), new(0.5f, 1.3f, -90), new(-1.0f, 1.55f, -103.4f), new(0.6f, 1.3f, -90), 48, 5.4f) };
            var end = new[]
            {
                Shot(top + new Vector3(4.6f, 1.9f, 0.6f), top + new Vector3(-0.2f, 1.1f, 1.2f), top + new Vector3(4.0f, 1.7f, -1.2f), top + new Vector3(0, 1.1f, 1.4f), 48, 6.5f),
                Shot(tw + new Vector3(16, 31, 22), G(0, 20, 4), tw + new Vector3(26, 27, -4), G(-4, 4, 3), 50, 9f), Shot(G(-6, -9, 4.2f), G(4, 14, 3), G(-3, -3, 2.6f), G(5, 12, 2.6f), 46, 8f),
                Shot(tw + new Vector3(30, 26, -34), tw + Vector3.up * 13, tw + new Vector3(24, 21, -44), tw + Vector3.up * 12, 42, 15f), Shot(new(24, 21.4f, 76), new(1.4f, 19, 95.6f), new(27, 23, 70), new(0.8f, 21, 96.6f), 38, 24f)
            };
            Wire.Set(root.gameObject.AddComponent<CinematicDirector>(), ("menuShot", menu), ("intro", intro), ("ending", end), ("beaconCenter", play.beacon.transform), ("water", water), ("dawn", dawn), ("endingLines", story.ending), ("farewellLines", story.farewell), ("elif", elif), ("boat", boat), ("endingView", ui.ending), ("lamps", play.lamps));
        }

        // ------------------------------------------------------------------ NavMesh

        public static string Step7Nav()
        {
            LevelWorld.Prepare();
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]); var s = so.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            s.FindPropertyRelative("agentRadius").floatValue = 0.3f; s.FindPropertyRelative("agentHeight").floatValue = 1.75f; s.FindPropertyRelative("agentSlope").floatValue = 46; s.FindPropertyRelative("agentClimb").floatValue = 0.35f; so.ApplyModifiedProperties();
            var old = World.Find("NavMesh"); if (old) Object.DestroyImmediate(old.gameObject);
            var g = LevelWorld.Group(World, "NavMesh"); var surf = g.gameObject.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Volume; surf.center = new Vector3(0, 14, 6); surf.size = new Vector3(122, 46, 222); surf.layerMask = GameLayers.Walkable; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.overrideVoxelSize = true; surf.voxelSize = 0.1f; surf.overrideTileSize = true; surf.tileSize = 256; surf.minRegionArea = 4;
            void No(Vector3 c, Vector3 size, float yaw = 0) { var v = new GameObject("Yurunmez").AddComponent<NavMeshModifierVolume>(); v.transform.SetParent(g, false); v.transform.SetPositionAndRotation(c, Quaternion.Euler(0, yaw, 0)); v.size = size; v.center = Vector3.zero; v.area = 1; }
            for (float x = -62; x < 62; x += 6) No(new Vector3(x + 3, -2.2f, TerrainGen.StreamZ(x + 3)), new Vector3(6.4f, 4.3f, 10));
            No(new Vector3(0, -3, -100), new Vector3(124, 5.0f, 20));
            surf.BuildNavMesh();
            const string p = "Assets/Yanki/Scenes/YankiNavMesh.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(surf.navMeshData, p); EditorUtility.SetDirty(surf);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return Save("navmesh " + surf.navMeshData.sourceBounds.size);
        }

        static string Save(string what)
        {
            var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc, ScenePath); return what + " tamam";
        }
    }
}
