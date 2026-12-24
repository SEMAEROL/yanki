using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki.EditorTools
{
    /// <summary>Karakterlerin malzemelerini, Animator'larını ve bileşenlerini kurar.</summary>
    public static class ActorGen
    {
        const string Chars = Mats.Art + "Characters/";

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Mats.Art}Animations/{name}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));

        // ------------------------------------------------------------------ malzeme

        public static Material Skin(string name, string color, string normal, Era era, bool hair, float smooth, float wet)
        {
            var m = Mats.NewLit();
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            if (normal != null) { m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal)); m.SetFloat("_NormalScale", 1.1f); }
            m.SetFloat("_Smoothness", Mathf.Max(smooth, wet));
            m.SetFloat("_Metallic", 0f);
            if (hair || era != Era.Always) { m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", hair ? 0.35f : 0.1f); }
            if (hair) { m.SetFloat("_DoubleSidedEnable", 1f); m.SetFloat("_DoubleSidedNormalMode", 0f); }
            return Mats.Finish(m, name, era, 0f);
        }

        /// <summary>FBX'in malzeme sırasına göre (body/head/opacity/equipment) takım üretir.</summary>
        static Material[] Set(Renderer r, string dir, string pre, Era era, string drowned = null)
        {
            return r.sharedMaterials.Select(src =>
            {
                string part = src.name.Substring(src.name.IndexOf('_') + 1);
                bool hair = part == "opacity";
                string baseDir = $"{Chars}{dir}/{pre}_{part}";
                string color = drowned != null ? $"{Chars}Suskun/{drowned}_{part}_color" + (hair ? ".png" : ".jpg") : baseDir + "_color" + (hair ? ".png" : ".jpg");
                string normal = hair ? null : baseDir + "_normal.jpg";
                float smooth = part == "head" ? 0.42f : part == "body" ? 0.28f : 0.35f;
                return Skin($"{(drowned ?? pre)}_{part}_{era}", color, normal, era, hair, smooth, drowned != null ? 0.66f : 0f);
            }).ToArray();
        }

        // ------------------------------------------------------------------ animator

        public static AnimatorController Controller(string name, (string clip, float speed)[] move, params (string state, string clip, float speed)[] actions)
        {
            string path = $"{Mats.Art}Animations/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            var layers = c.layers; layers[0].iKPass = true; c.layers = layers;
            var state = c.CreateBlendTreeInController("Locomotion", out BlendTree tree);
            tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            foreach (var (clip, speed) in move) tree.AddChild(Clip(clip), speed);
            c.layers[0].stateMachine.defaultState = state;
            state.iKOnFeet = true;
            foreach (var (s, clip, speed) in actions)
            {
                var st = c.layers[0].stateMachine.AddState(s);
                st.motion = Clip(clip); st.speed = speed; st.iKOnFeet = true;
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        // Eşikler, kliplerin gerçek ilerleme hızıdır (m/sn); böylece ayak kaymaz.
        static readonly (string, float)[] Female = { ("f_idle_neutral_01", 0f), ("f_walk_slow_01", 0.88f), ("f_walk_neutral_01", 1.21f), ("f_walk_fast_01", 1.75f), ("f_run_slow_01", 2.6f), ("f_run_neutral_01", 3.4f), ("f_run_fast_01", 5.2f) };
        static readonly (string, float)[] Male = { ("m_idle_neutral_01", 0f), ("m_walk_slow_01", 0.81f), ("m_walk_neutral_01", 1.15f), ("m_run_neutral_01", 2.9f), ("m_run_fast_01", 5.2f) };
        static readonly (string, float)[] Drowned = { ("m_idle_drunk_01", 0f), ("m_walk_bruised", 0.72f), ("m_walk_drunk", 1.0f), ("m_run_injured", 3.4f) };

        public class Controllers { public AnimatorController defne, elif, guard, suskun, nine; }

        public static Controllers BuildControllers() => new()
        {
            defne = Controller("Defne", Female, ("Crouch", "f_crouch_idle", 1f), ("Work", "f_work_mid", 1f)),
            elif = Controller("Elif", Female, ("Crouch", "f_crouch_idle", 1f), ("Wave", "f_wave_01", 1f)),
            nine = Controller("Nine", Female, ("Talk", "m_gestic_talk_neutral_01", 0.8f), ("Wave", "f_wave_01", 0.9f), ("Work", "f_work_mid", 0.8f)),
            guard = Controller("Bekci", Male, ("LookAround", "m_idle_look_around_01", 1f), ("Radio", "m_cell_phone_talk_01", 1f), ("Talk", "m_gestic_talk_neutral_01", 1f)),
            suskun = Controller("Suskun", Drowned, ("Crouch", "m_crouch_idle", 0.6f), ("Talk", "m_gestic_talk_neutral_01", 1f), ("Wave", "f_wave_01", 1f), ("Work", "f_work_mid", 1f), ("Cheer", "m_cheer_01", 1f)),
        };

        // ------------------------------------------------------------------ beden

        public static GameObject Body(Transform parent, string fbx, string pre, AnimatorController ctrl, float height, Era era = Era.Always, string drowned = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Chars}{fbx}/{fbx}.fbx");
            var go = Object.Instantiate(src, parent);
            go.name = "Beden";
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var a = go.GetComponent<Animator>();
            a.runtimeAnimatorController = ctrl; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            go.transform.localScale = Vector3.one * (height / smr.sharedMesh.bounds.size.y / smr.transform.lossyScale.y);
            var b = smr.sharedMesh.bounds.size; float tall = Mathf.Max(b.x, b.y, b.z);
            go.transform.localScale = Vector3.one;
            a.Update(0);
            float real = a.GetBoneTransform(HumanBodyBones.Head).position.y - go.transform.position.y;
            go.transform.localScale = Vector3.one * (height * 0.875f / Mathf.Max(0.5f, real));
            smr.updateWhenOffscreen = false;
            if (drowned != null)
            {
                // Aynı iskelete iki ten: bu gece boğulmuş, hatırada canlı. Sınırı shader keser.
                var twin = Object.Instantiate(smr.gameObject, smr.transform.parent).GetComponent<SkinnedMeshRenderer>();
                twin.name = "1971"; twin.bones = smr.bones; twin.rootBone = smr.rootBone;
                twin.sharedMaterials = Set(smr, fbx, pre, Era.Past);
                smr.sharedMaterials = Set(smr, fbx, pre, Era.Now, drowned);
            }
            else smr.sharedMaterials = Set(smr, fbx, pre, era);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = parent.gameObject.layer;
            return go;
        }

        public static AudioSource Source(Transform parent, string name, Vector3 pos, float volume, float min, float max, bool loop = false, AudioClip clip = null, float spatial = 1f, bool playOnAwake = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = playOnAwake; s.volume = volume; s.spatialBlend = spatial; s.minDistance = min; s.maxDistance = max; s.loop = loop; s.clip = clip;
            s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0;
            return s;
        }

        // ------------------------------------------------------------------ konuşma

        /// <summary>Karaktere ağız verir: 3B ses kaynağı, sesle açılan çene, göz kırpma.</summary>
        public static Speaker Mouth(GameObject go, GameObject body, string name, float height, float max = 45f, float spatial = 1f)
        {
            var all = body.GetComponentsInChildren<Transform>(true);
            Transform B(string n) => all.FirstOrDefault(t => t.name.StartsWith("Bip0") && t.name.EndsWith(" " + n));     // çocuk iskeleti "Bip02" diye başlar
            return Wire.Set(go.AddComponent<Speaker>(), ("speakerName", name), ("source", Source(go.transform, "Konusma", Vector3.up * height, 1f, 7f, max, false, null, spatial)),
                ("jaw", B("MJaw")), ("lids", new[] { B("REyeBlinkTop"), B("LEyeBlinkTop") }.Where(t => t).ToArray()), ("lowerLids", new[] { B("REyeBlinkBottom"), B("LEyeBlinkBottom") }.Where(t => t).ToArray()));
        }

        /// <summary>Kısa laflar ve başının üstündeki konuşma balonu. <paramref name="polite"/>: hikâye anlatılırken susan havuzlar.</summary>
        static Barks Bark(GameObject go, GameObject body, Speaker mouth, Dictionary<string, SubtitleSequence> pools, string shown, float hear, params string[] polite) =>
            Wire.Set(go.AddComponent<Barks>(), ("speaker", mouth), ("bubble", UiGen.Bubble(go.transform, body.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head))), ("shownName", shown), ("hearDistance", hear),
                ("pools", pools.Select(p => new Barks.Pool { key = p.Key, lines = p.Value, polite = polite.Contains(p.Key), between = p.Key == "kurtar" }).ToArray()));

        // ------------------------------------------------------------------ Defne

        public static PlayerMotor Player(Transform parent, Vector3 at, Quaternion rot, StoryGen.Configs cfg, Controllers ctrl, UnityEngine.InputSystem.InputActionAsset actions, ObjectiveDirector objectives, StoryGen.Story story, Transform camYaw, Transform camera, out CameraRigParts parts)
        {
            var go = new GameObject("Defne") { layer = GameLayers.Player, tag = "Player" };
            go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, rot);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.66f; cc.radius = 0.27f; cc.center = new Vector3(0, 0.85f, 0); cc.slopeLimit = 47; cc.stepOffset = 0.32f; cc.skinWidth = 0.025f; cc.minMoveDistance = 0;
            var body = Body(go.transform, "Female_Adult_07", "f007", ctrl.defne, 1.7f);
            var anim = body.GetComponent<Animator>(); anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Mouth(go, body, "DEFNE", 1.5f, 40, 0.35f);
            var input = Wire.Set(go.AddComponent<PlayerInputReader>(), ("actions", actions));
            var health = Wire.Set(go.AddComponent<PlayerHealth>(), ("config", cfg.player));
            var motor = Wire.Set(go.AddComponent<PlayerMotor>(), ("config", cfg.player), ("cameraYaw", camYaw));
            var stepSrc = Source(go.transform, "Ayak", new Vector3(0, 0.1f, 0), 0.55f, 2, 18, false, null, 0.7f);
            var steps = Wire.Set(go.AddComponent<Footsteps>(), ("bank", cfg.steps), ("source", stepSrc));
            var sfx = Source(go.transform, "Ses", new Vector3(0, 1.3f, 0), 0.85f, 2, 25, false, null, 0.3f);
            // Fener
            Transform hand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            var lamp = new GameObject("Fener").transform; lamp.SetParent(hand, false);
            var middle = anim.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            lamp.position = middle ? middle.position : hand.position; lamp.rotation = Quaternion.identity;
            float inv = 1f / hand.lossyScale.x; lamp.localScale = Vector3.one * inv;
            var model = Props.Place(lamp, "Lantern_01", Vector3.zero, Quaternion.identity, 1.05f, Era.Always, Hit.None, "", GameLayers.Player);
            model.transform.localPosition = new Vector3(0, -0.29f, 0); model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one * 1.05f;
            var glass = model.GetComponentsInChildren<MeshRenderer>().First(r => r.name.Contains("glass"));
            var flameMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(flameMesh.GetComponent<Collider>());
            flameMesh.name = "Alev"; flameMesh.transform.SetParent(lamp, false); flameMesh.transform.localPosition = new Vector3(0, -0.175f, 0); flameMesh.transform.localScale = new Vector3(0.016f, 0.034f, 0.016f); flameMesh.layer = GameLayers.Player;
            var fr = flameMesh.GetComponent<MeshRenderer>(); fr.sharedMaterial = Mats.Plain("Alev", Color.black, 0.1f, 0, Era.Always, new Color(0.01f, 0.01f, 0.01f)); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = LightingGen.Punctual(lamp, "Isik", new Vector3(0, -0.17f, 0), new Color(1f, 0.62f, 0.30f), 130f, 18f, true, 0f, 1024, 0.45f);
            var lantern = Wire.Set(go.AddComponent<LanternController>(), ("config", cfg.player), ("flame", light), ("glass", fr), ("candela", 105f), ("audioSource", sfx), ("onClip", StoryGen.Clip("Sfx/lantern_on")), ("offClip", StoryGen.Clip("Sfx/lantern_off")));
            Wire.Set(go.AddComponent<PlayerInventory>(), ("config", cfg.player));
            var interactor = go.AddComponent<PlayerInteractor>();
            Wire.Set(go.AddComponent<PlayerStealth>(), ("config", cfg.player), ("chest", anim.GetBoneTransform(HumanBodyBones.Chest)), ("head", anim.GetBoneTransform(HumanBodyBones.Head)));
            // Taş
            var stone = StonePrefab();
            var rh = anim.GetBoneTransform(HumanBodyBones.RightHand);
            var arcGo = new GameObject("Yay"); arcGo.transform.SetParent(go.transform, false);
            var arc = arcGo.AddComponent<LineRenderer>(); arc.widthMultiplier = 0.02f; arc.enabled = false; arc.sharedMaterial = UnlitGlow("Yay", new Color(1f, 0.8f, 0.5f) * 5f); arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mark = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(mark.GetComponent<Collider>()); mark.name = "Dusecegi yer"; mark.transform.SetParent(go.transform, false); mark.transform.localScale = Vector3.one * 0.45f; mark.GetComponent<MeshRenderer>().sharedMaterial = UnlitGlow("Isaret", new Color(1f, 0.7f, 0.35f) * 5f, "ic_ring"); mark.SetActive(false);
            var thrower = Wire.Set(go.AddComponent<StoneThrower>(), ("config", cfg.player), ("stonePrefab", stone), ("hand", rh), ("cameraTransform", camera), ("arc", arc), ("landingMark", mark.transform), ("audioSource", sfx), ("throwClip", StoryGen.Clip("Sfx/throw")));
            // Seslenme
            var reply = Source(parent, "Elif'in cevabi", Vector3.zero, 0.9f, 3, 40);
            var trail = Trail(parent);
            var echo = Wire.Set(go.AddComponent<EchoCaller>(), ("config", cfg.player), ("objectives", objectives), ("voice", sfx), ("calls", story.calls), ("replies", story.replies), ("reply", reply), ("lullaby", StoryGen.Clip("Sfx/elif_reply")), ("trail", trail));
            Wire.Set(body.AddComponent<PlayerAnimator>(), ("motor", motor), ("lantern", lantern), ("echo", echo), ("thrower", thrower), ("interactor", interactor), ("health", health), ("lanternModel", lamp), ("cameraTransform", camera));
            parts = new CameraRigParts { motor = motor, input = input, thrower = thrower, interactor = interactor, health = health };
            return motor;
        }

        public class CameraRigParts { public PlayerMotor motor; public PlayerInputReader input; public StoneThrower thrower; public PlayerInteractor interactor; public PlayerHealth health; }

        static readonly Dictionary<string, Material> glows = new();

        public static Material UnlitGlow(string name, Color nits, string icon = null, bool additive = true)
        {
            if (glows.TryGetValue(name, out var known) && known) return known;   // aynı malzeme birçok parçacıkta ortak
            string path = Mats.Art + "Materials/fx_" + name + ".mat";
            var m = new Material(Shader.Find("HDRP/Unlit")) { name = "fx_" + name };
            HDMaterial.SetSurfaceType(m, true);
            m.SetFloat("_BlendMode", additive ? 1f : 0f);
            m.SetFloat("_DoubleSidedEnable", 1f);
            if (icon != null) m.SetTexture("_UnlitColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Mats.Art + "Ui/" + icon + ".png"));
            if (additive) m.SetTexture("_EmissiveColorMap", icon == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Mats.Art + "Ui/" + icon + ".png"));
            m.SetColor("_UnlitColor", nits);
            HDMaterial.ValidateMaterial(m);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return glows[name] = m;
        }

        static ThrownStone StonePrefab()
        {
            const string path = "Assets/Yanki/Prefabs/Tas.prefab";
            var go = Props.Place(null, "stone_01", Vector3.zero, Quaternion.identity, 0.8f, Era.Always, Hit.None, "", GameLayers.Interactable);
            go.AddComponent<SphereCollider>().radius = 0.055f;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.35f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var src = Source(go.transform, "Ses", Vector3.zero, 1f, 3, 35);
            var fx = Burst(go.transform, "Toz", "fx_smoke", new Color(0.35f, 0.32f, 0.28f, 0.7f), 14, 0.35f, 1.3f, 0.7f);
            var ts = Wire.Set(go.AddComponent<ThrownStone>(), ("hitClips", new[] { StoryGen.Clip("Sfx/stone_hit_0"), StoryGen.Clip("Sfx/stone_hit_1"), StoryGen.Clip("Sfx/stone_hit_2") }), ("audioSource", src), ("hitEffect", fx));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ThrownStone>();
        }

        static EchoTrail Trail(Transform parent)
        {
            var go = new GameObject("Isik bocekleri"); go.transform.SetParent(parent, false);
            var ps = Particles(go.transform, "Bocek", UnlitGlow("Bocek", new Color(1f, 0.62f, 0.25f) * 26f, "fx_soft"), 0.05f, 1.6f, 0.25f, 60, 0.18f, true);
            var l = LightingGen.Punctual(go.transform, "Parilti", Vector3.zero, new Color(1f, 0.65f, 0.3f), 14f, 9f, false); l.enabled = false;
            return Wire.Set(go.AddComponent<EchoTrail>(), ("moths", ps), ("glow", l));
        }

        // ------------------------------------------------------------------ parçacık

        public static ParticleSystem Particles(Transform parent, string name, Material mat, float size, float life, float speed, float rate, float radius, bool world, bool playOnAwake = false, float gravity = 0f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = playOnAwake; m.loop = true; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.4f); m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life * 1.3f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed); m.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; m.gravityModifier = gravity; m.maxParticles = 1200;
            var e = ps.emission; e.rateOverTime = rate;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = radius;
            var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) }); c.color = g;
            var n = ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 0.6f; n.scrollSpeed = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Alev karelerini parçacığın ömrü boyunca oynatır.</summary>
        public static void Flipbook(ParticleSystem ps, int columns, int rows)
        {
            var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = columns; t.numTilesY = rows; t.animation = ParticleSystemAnimationType.WholeSheet;
            t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.alignment = ParticleSystemRenderSpace.View; r.flip = new Vector3(0.5f, 0f, 0f);
            var n = ps.noise; n.strength = 0.12f;
        }

        public static ParticleSystem Burst(Transform parent, string name, string icon, Color color, int count, float size, float speed, float life)
        {
            var ps = Particles(parent, name, UnlitGlow(name, color, icon, false), size, life, speed, 0, 0.06f, true);
            var m = ps.main; m.loop = false;
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
            return ps;
        }

        // ------------------------------------------------------------------ NPC'ler

        static NavMeshAgent Agent(GameObject go, float radius, float height, int priority)
        {
            var a = go.AddComponent<NavMeshAgent>(); a.enabled = false;   // NpcBrain.Start açar
            a.radius = radius; a.height = height; a.acceleration = 9f; a.angularSpeed = 320f; a.autoBraking = true; a.avoidancePriority = priority; a.obstacleAvoidanceType = ObstacleAvoidanceType.GoodQualityObstacleAvoidance; a.baseOffset = 0;
            go.AddComponent<StuckRecovery>();
            var c = go.AddComponent<CapsuleCollider>(); c.radius = 0.27f; c.height = height; c.center = Vector3.up * height / 2;
            return a;
        }

        static NpcVoice Voice(GameObject go, AudioClip[] idle, AudioClip[] alert, AudioClip[] calm, float max) =>
            Wire.Set(go.AddComponent<NpcVoice>(), ("source", Source(go.transform, "Agiz", new Vector3(0, 1.6f, 0), 1f, 2, max)), ("idle", idle), ("alert", alert), ("calm", calm));

        public static GuardBrain Guard(Transform parent, Vector3 at, Transform[] route, Transform exit, StoryGen.Configs cfg, Controllers ctrl, int id, StoryGen.Story story)
        {
            var go = new GameObject("Bekci " + id) { layer = GameLayers.Npc }; go.transform.SetParent(parent, false); go.transform.position = at;
            var agent = Agent(go, 0.32f, 1.85f, 30 + id);
            var body = Body(go.transform, "Security_Male_01", "m171", ctrl.guard, 1.84f); var a = body.GetComponent<Animator>();
            var hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            var torch = new GameObject("El feneri").transform; torch.SetParent(hand, false); torch.localPosition = Vector3.zero; torch.rotation = Quaternion.identity;
            var k = new MeshKit(); k.Tube(Mats.Plain("ElFeneri", new Color(0.02f, 0.02f, 0.02f), 0.55f, 0.5f), new[] { new Vector3(0, 0, -0.08f), new Vector3(0, 0, 0.08f), new Vector3(0, 0, 0.10f), new Vector3(0, 0, 0.14f) }, new[] { 0.017f, 0.017f, 0.03f, 0.03f }, 10, true);
            var tm = k.Build("Govde", torch, GameLayers.Npc, "actors"); tm.transform.localScale = Vector3.one / hand.lossyScale.x;
            var light = LightingGen.Punctual(torch, "Isik", new Vector3(0, 0, 0.16f / hand.lossyScale.x), new Color(1f, 0.93f, 0.8f), 340f, 24f, true, 46f, 1024, 2.2f);
            var anim = Wire.Set(body.AddComponent<NpcAnimator>(), ("agent", agent), ("lanternArm", true), ("flashlight", torch));
            var eye = new GameObject("Goz").transform; eye.SetParent(go.transform, false); eye.localPosition = new Vector3(0, 1.66f, 0.1f);
            Wire.Set(go.AddComponent<VisionSensor>(), ("config", cfg.guard), ("eye", eye)); Wire.Set(go.AddComponent<HearingSensor>(), ("config", cfg.guard));
            Wire.Set(go.AddComponent<Footsteps>(), ("bank", cfg.steps), ("source", Source(go.transform, "Ayak", Vector3.zero, 0.8f, 2, 17)));
            var voice = Voice(go, new[] { StoryGen.Clip("Sfx/radio"), StoryGen.Clip("Sfx/radio_voice") }, new[] { StoryGen.Clip("Sfx/whistle") }, new AudioClip[0], 34);
            var brain = Wire.Set(go.AddComponent<GuardBrain>(), ("config", cfg.guard), ("body", anim), ("voice", voice), ("route", route), ("evacuation", exit), ("torch", light), ("barks", Bark(go, body, Mouth(go, body, "", 1.62f), story.guards[id % 2], "", 30, "telsiz", "vazgec")));
            UiGen.Indicator(brain, false);
            return brain;
        }

        static readonly (string fbx, string pre, string drowned, float h)[] villagers = { ("Male_Adult_02", "m003", "s1", 1.8f), ("Male_Adult_03", "m004", "s2", 1.76f), ("Female_Adult_11", "f011", "s3", 1.68f) };

        public static SuskunBrain Suskun(Transform parent, Vector3 at, float yaw, int kind, bool dormant, string pastAction, StoryGen.Configs cfg, Controllers ctrl, int id, StoryGen.Story story, string person)
        {
            var v = villagers[kind % villagers.Length];
            var go = new GameObject("Suskun " + id) { layer = GameLayers.Npc }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var agent = Agent(go, 0.3f, 1.8f, 45 + id % 40);
            var body = Body(go.transform, v.fbx, v.pre, ctrl.suskun, v.h, Era.Always, v.drowned);
            var anim = Wire.Set(body.AddComponent<NpcAnimator>(), ("agent", agent), ("lookWeight", 0.85f));
            Wire.Set(go.AddComponent<HearingSensor>(), ("config", cfg.suskun)); var eye = new GameObject("Goz").transform; eye.SetParent(go.transform, false); eye.localPosition = new Vector3(0, 1.6f, 0.1f);
            Wire.Set(go.AddComponent<VisionSensor>(), ("config", cfg.suskun), ("eye", eye));
            var steps = Wire.Set(go.AddComponent<Footsteps>(), ("bank", cfg.steps), ("source", Source(go.transform, "Ayak", Vector3.zero, 0.9f, 1.5f, 13)), ("strideWalk", 0.55f));
            Source(go.transform, "Nefes", new Vector3(0, 1.5f, 0), 0.55f, 1, 8, true, StoryGen.Clip("Sfx/suskun_breath"), 1, true);
            var g = new AudioClip[4]; for (int i = 0; i < 4; i++) g[i] = StoryGen.Clip("Sfx/suskun_groan_" + i);
            var voice = Voice(go, g, new[] { StoryGen.Clip("Sfx/suskun_scream_0"), StoryGen.Clip("Sfx/suskun_scream_1") }, new[] { StoryGen.Clip("Sfx/suskun_peace") }, 26);
            var brain = Wire.Set(go.AddComponent<SuskunBrain>(), ("config", cfg.suskun), ("body", anim), ("voice", voice), ("startDormant", dormant), ("steps", steps), ("pastAction", pastAction), ("personName", person),
                ("barks", Bark(go, body, Mouth(go, body, "", 1.55f), story.villagers[kind], "", 22, "huzur", "selam", "sohbet")));
            UiGen.Indicator(brain, true);
            return brain;
        }

        public static ElifBrain Elif(Transform parent, Vector3 at, float yaw, StoryGen.Configs cfg, Controllers ctrl, ObjectiveDirector objectives, Transform towerTop, StoryGen.Story story)
        {
            var go = new GameObject("Elif") { layer = GameLayers.Npc }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var agent = Agent(go, 0.22f, 1.3f, 70);
            var cap = go.GetComponent<CapsuleCollider>(); cap.radius = 0.24f; cap.isTrigger = true;
            var body = Body(go.transform, "Female_Child_02", "cf011", ctrl.elif, 1.32f);
            var anim = Wire.Set(body.AddComponent<NpcAnimator>(), ("agent", agent));
            var hum = Source(go.transform, "Ninni", new Vector3(0, 1f, 0), 0.75f, 2, 34, true, StoryGen.Clip("Sfx/elif_ninni"), 1, true);
            Wire.Set(go.AddComponent<Footsteps>(), ("bank", cfg.steps), ("source", Source(go.transform, "Ayak", Vector3.zero, 0.35f, 1, 10)), ("strideWalk", 0.5f));
            var voice = Voice(go, new[] { StoryGen.Clip("Sfx/elif_reply") }, new[] { StoryGen.Clip("Sfx/elif_gasp_0"), StoryGen.Clip("Sfx/elif_gasp_1") }, new AudioClip[0], 22); voice.IdleEnabled = false;
            Wire.Set(voice, ("idleGap", new Vector2(9999, 99999)));
            LightingGen.Punctual(go.transform, "Isilti", new Vector3(0, 1.1f, 0.25f), new Color(1f, 0.72f, 0.42f), 5f, 5f, false, 0, 256, 0.6f);
            return Wire.Set(go.AddComponent<ElifBrain>(), ("config", cfg.elif), ("body", anim), ("voice", voice), ("objectives", objectives), ("towerTop", towerTop), ("hum", hum), ("touch", cap),
                ("barks", Bark(go, body, Mouth(go, body, "ELİF", 1.15f), story.elifBarks, "ELİF", 26, "su", "gel")));
        }

        /// <summary>Nine: yalnız kendi lambasının 1971'inde görünür (malzemeleri geçmişe aittir).</summary>
        public static NineBrain Nine(Transform parent, int index, Vector3 at, LampPost lamp, StoryGen.Configs cfg, Controllers ctrl, ObjectiveDirector objectives, StoryGen.NineTalk talk, ElifBrain sister, Transform farewell)
        {
            var look = NineGen.Looks[index];
            var go = new GameObject($"Nine {index + 1} ({look.tag.Substring(1)} yas)") { layer = GameLayers.Npc }; go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(lamp.transform.position - at, Vector3.up)));
            var agent = Agent(go, 0.28f, look.height, 60 + index);
            var cap = go.GetComponent<CapsuleCollider>(); cap.isTrigger = true; cap.radius = 0.4f;
            var body = NineGen.Body(go.transform, look, ctrl.nine);
            var anim = Wire.Set(body.AddComponent<NpcAnimator>(), ("agent", agent), ("lookWeight", 0.8f));
            Wire.Set(go.AddComponent<Footsteps>(), ("bank", cfg.steps), ("source", Source(go.transform, "Ayak", Vector3.zero, 0.3f, 1, 9)), ("strideWalk", 0.5f));
            var mouth = Mouth(go, body, "NİNE", look.height * 0.92f, 38);
            return Wire.Set(go.AddComponent<NineBrain>(), ("config", cfg.nine), ("body", anim), ("lamp", lamp), ("objectives", objectives), ("mouth", mouth),
                ("tale", talk.tale), ("hintBlocked", talk.hintBlocked), ("hintOpen", talk.hintOpen), ("sister", sister), ("farewellSpot", farewell));
        }

        public static Boatman Riza(Transform parent, Vector3 at, float yaw, Controllers ctrl, SubtitleSequence[] talks)
        {
            var go = new GameObject("Riza Kaptan") { layer = GameLayers.Npc }; go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            var c = go.AddComponent<CapsuleCollider>(); c.height = 1.8f; c.radius = 0.3f; c.center = Vector3.up * 0.9f;
            var body = Body(go.transform, "Gardener_Male_01", "m106", ctrl.guard, 1.78f);
            Mouth(go, body, "RIZA KAPTAN", 1.6f);
            var b = Wire.Set(body.AddComponent<Boatman>(), ("talks", talks), ("animator", body.GetComponent<Animator>()));
            var hit = body.AddComponent<CapsuleCollider>(); hit.height = 1.8f; hit.radius = 0.35f; hit.center = Vector3.up * 0.9f; hit.isTrigger = true;
            return b;
        }
    }
}
