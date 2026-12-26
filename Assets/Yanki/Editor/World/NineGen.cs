using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Nine'nin bedeni: Defne'nin başı (aynı yüz, ona benzesin diye) + hırkalı gövde tek iskelette birleşir.
    /// Basma etek ve başörtüsü burada, bedenin ölçüsü alınarak örülür ve aynı kemiklere bağlanır.
    /// </summary>
    public static class NineGen
    {
        // Beş lambada da aynı Nine: yetmiş yaşında, beyaz yazmalı, hafif kambur.
        public const float Height = 1.55f;
        const float Stoop = 20f;

        const string Dir = Mats.Art + "Characters/Nine/";
        const string Meshes = "Assets/Yanki/Art/Characters/Nine/";
        const string HeadFbx = Mats.Art + "Characters/Female_Adult_07/Female_Adult_07.fbx", BodyFbx = Mats.Art + "Characters/Female_Adult_11/Female_Adult_11.fbx";

        static Mesh head, torso, skirt, scarf;
        static Transform[] rig;                  // f007 iskeletinin kemik sırası (yalnız adları kullanılır)
        static string[] rigNames;
        static float[,] scarfR, scarfY;          // örtünün yüzey haritası; yüz açıklığı dokuya bundan işlenir
        static float faceTop, faceBottom;

        // ------------------------------------------------------------------ beden

        public static GameObject Body(Transform parent, AnimatorController ctrl, Era era = Era.Past)
        {
            Tailor();
            var go = ActorGen.Body(parent, "Female_Adult_07", "f007", ctrl, Height, era);
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = go.GetComponentsInChildren<Transform>(true).GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.First());

            smr.sharedMesh = head;
            var skin = ActorGen.Skin($"nine_head_{era}", Dir + "nine_head_color.jpg", Dir + "nine_head_normal.jpg", era, false, 0.40f, 0f);
            var hair = ActorGen.Skin($"nine_opacity_{era}", Dir + "nine_opacity_color.png", null, era, true, 0.35f, 0f);
            smr.sharedMaterials = smr.sharedMaterials.Select(m => m.name.Contains("opacity") ? hair : skin).ToArray();

            SkinnedMeshRenderer Wear(string name, Mesh mesh, string[] names, params Material[] mats)
            {
                var g = new GameObject(name) { layer = smr.gameObject.layer };
                g.transform.SetParent(smr.transform.parent, false);
                var r = g.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = mesh; r.bones = names.Select(n => bones[n]).ToArray(); r.rootBone = smr.rootBone; r.localBounds = smr.localBounds;
                r.sharedMaterials = mats; r.updateWhenOffscreen = false;
                return r;
            }
            var knit = ActorGen.Skin($"nine_body_{era}", Dir + "nine_body_color.jpg", Mats.Art + "Characters/Female_Adult_11/f011_body_normal.jpg", era, false, 0.18f, 0f);
            Wear("Hirka", torso, torsoNames, Enumerable.Repeat(knit, torso.subMeshCount).ToArray());
            Wear("Etek", skirt, rigNames, Cloth("nine_etek", Dir + "etek_BC.jpg", era, false));
            Wear("Basortusu", scarf, rigNames, Cloth("nine_yazma", ScarfTexture(), era, true));

            Wire.Set(go.AddComponent<AgedBody>(), ("stoop", Stoop), ("spine", new[] { "Bip01 Spine", "Bip01 Spine1", "Bip01 Spine2" }.Select(n => bones[n]).ToArray()), ("neck", bones["Bip01 Neck"]));
            return go;
        }

        static Material Cloth(string name, string texture, Era era, bool cutout)
        {
            var m = Mats.NewLit();
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            m.SetFloat("_Smoothness", 0.16f);
            m.SetFloat("_DoubleSidedEnable", 1f); m.SetFloat("_DoubleSidedNormalMode", 0f);
            m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", cutout ? 0.5f : 0.1f);
            return Mats.Finish(m, $"{name}_{era}", era, 0f);
        }

        // ------------------------------------------------------------------ terzi: ölçü al, dik

        struct Point { public Vector3 p; public BoneWeight w; }
        static string[] torsoNames;

        static void Tailor()
        {
            if (skirt && scarf && head && torso) return;
            foreach (var f in new[] { HeadFbx, BodyFbx })
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(f);
                if (!mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); }
            }
            var a = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(HeadFbx)); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var ra = a.GetComponentInChildren<SkinnedMeshRenderer>(); var rb = AssetDatabase.LoadAssetAtPath<GameObject>(BodyFbx).GetComponentInChildren<SkinnedMeshRenderer>();
            rig = ra.bones; rigNames = rig.Select(b => b.name).ToArray(); torsoNames = rb.bones.Select(b => b.name).ToArray();
            var index = new Dictionary<string, int>(); for (int i = 0; i < rigNames.Length; i++) index[rigNames[i]] = i;

            var points = new List<Point>();
            points.AddRange(Read(ra, m => !m.Contains("body"), ra.sharedMesh.bindposes, i => i));
            int faces = points.Count;
            points.AddRange(Read(rb, m => m.Contains("body"), rb.sharedMesh.bindposes, i => index[torsoNames[i]]));
            head = Only(ra, m => !m.Contains("body"), "nine_bas"); torso = Only(rb, m => m.Contains("body"), "nine_govde");
            skirt = Skirt("nine_etek", points.Skip(faces).ToList(), a.transform, 0.065f, 0.315f); scarf = Scarf(points, faces, a.transform);
            Object.DestroyImmediate(a);
        }

        /// <summary>Köşeleri f007 iskeletinin dinlenme pozuna yerleştirir.</summary>
        static IEnumerable<Point> Read(SkinnedMeshRenderer r, System.Func<string, bool> part, Matrix4x4[] bind, System.Func<int, int> bone)
        {
            var m = r.sharedMesh; var v = m.vertices; var w = m.boneWeights; var used = new HashSet<int>();
            for (int s = 0; s < m.subMeshCount; s++) if (part(r.sharedMaterials[s].name)) used.UnionWith(m.GetTriangles(s));
            var list = new List<Point>();
            foreach (int i in used)
            {
                var b = w[i]; Vector3 p = Vector3.zero;
                void Add(int k, float f) { if (f > 0) p += f * rig[bone(k)].localToWorldMatrix.MultiplyPoint3x4(bind[k].MultiplyPoint3x4(v[i])); }
                Add(b.boneIndex0, b.weight0); Add(b.boneIndex1, b.weight1); Add(b.boneIndex2, b.weight2); Add(b.boneIndex3, b.weight3);
                b.boneIndex0 = bone(b.boneIndex0); b.boneIndex1 = bone(b.boneIndex1); b.boneIndex2 = bone(b.boneIndex2); b.boneIndex3 = bone(b.boneIndex3);
                list.Add(new Point { p = p, w = b });
            }
            return list;
        }

        static Mesh Only(SkinnedMeshRenderer r, System.Func<string, bool> part, string name)
        {
            var m = Object.Instantiate(r.sharedMesh); m.name = name;
            for (int s = 0; s < m.subMeshCount; s++) if (!part(r.sharedMaterials[s].name)) m.SetTriangles(System.Array.Empty<int>(), s);
            return Save(m, name);
        }

        static Mesh Save(Mesh m, string name)
        {
            string p = name == Smock ? $"{Mats.Art}Characters/Female_Child_01/{name}.asset" : $"{Meshes}{name}.asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            if (old) { EditorUtility.CopySerialized(m, old); old.name = name; Object.DestroyImmediate(m); return old; }
            AssetDatabase.CreateAsset(m, p); return m;
        }

        static string bip = "Bip01 ";            // çocuk iskeletinde "Bip02 "
        static int Index(string n) => System.Array.IndexOf(rigNames, bip + n);
        static Transform Bone(string n) => rig[Index(n)];
        static float Angle(float a) => Mathf.Repeat(a + 180f, 360f) - 180f;

        /// <summary>En yakın birkaç beden köşesinin kemik ağırlıklarının ortalaması. Yüz kemikleri başa sayılır.</summary>
        static BoneWeight Blend(Vector3 p, List<Point> body, int headBone, HashSet<int> face)
        {
            var near = body.OrderBy(b => (b.p - p).sqrMagnitude).Take(9); var sum = new Dictionary<int, float>();
            foreach (var b in near)
            {
                float k = 1f / (0.004f + (b.p - p).magnitude);
                void Add(int i, float w) { if (w <= 0) return; if (face.Contains(i)) i = headBone; sum[i] = sum.GetValueOrDefault(i) + w * k; }
                Add(b.w.boneIndex0, b.w.weight0); Add(b.w.boneIndex1, b.w.weight1); Add(b.w.boneIndex2, b.w.weight2); Add(b.w.boneIndex3, b.w.weight3);
            }
            return Pack(sum);
        }

        static BoneWeight Pack(Dictionary<int, float> sum)
        {
            var top = sum.OrderByDescending(s => s.Value).Take(4).ToArray(); float total = top.Sum(s => s.Value); var w = new BoneWeight();
            if (top.Length > 0) { w.boneIndex0 = top[0].Key; w.weight0 = top[0].Value / total; } if (top.Length > 1) { w.boneIndex1 = top[1].Key; w.weight1 = top[1].Value / total; }
            if (top.Length > 2) { w.boneIndex2 = top[2].Key; w.weight2 = top[2].Value / total; } if (top.Length > 3) { w.boneIndex3 = top[3].Key; w.weight3 = top[3].Value / total; }
            return w;
        }

        static Mesh Grid(string name, int cols, int rows, System.Func<int, int, Vector3> at, System.Func<int, int, Vector2> uv, System.Func<Vector3, int, int, BoneWeight> weight, Transform root)
        {
            var v = new Vector3[(cols + 1) * (rows + 1)]; var t = new Vector2[v.Length]; var w = new BoneWeight[v.Length]; var tri = new List<int>();
            for (int c = 0; c <= cols; c++)
                for (int r = 0; r <= rows; r++)
                {
                    int i = c * (rows + 1) + r; v[i] = at(c % cols, r); t[i] = uv(c, r); w[i] = c == cols ? w[r] : weight(v[i], c, r);
                    if (c == cols || r == rows) continue;
                    int j = i + rows + 1; tri.AddRange(new[] { i, i + 1, j, j, i + 1, j + 1 });
                }
            var m = new Mesh { name = name, vertices = v, uv = t, boneWeights = w, triangles = tri.ToArray(), bindposes = rig.Select(b => b.worldToLocalMatrix * root.localToWorldMatrix).ToArray() };
            m.RecalculateNormals(); var n = m.normals;
            for (int r = 0; r <= rows; r++) { int e = cols * (rows + 1) + r; n[r] = n[e] = (n[r] + n[e]).normalized; }
            // Normaller dışarı baksın
            Vector3 mid = Vector3.zero; foreach (var p in v) mid += p / v.Length;
            float side = 0; for (int i = 0; i < v.Length; i++) { Vector3 o = v[i] - mid; o.y = 0; side += Vector3.Dot(o, n[i]); }
            if (side < 0) { for (int i = 0; i < n.Length; i++) n[i] = -n[i]; tri.Reverse(); m.triangles = tri.ToArray(); }
            m.normals = n; m.RecalculateTangents(); m.RecalculateBounds();
            return Save(m, name);
        }

        // ---------------- basma etek ve önlük

        const string Smock = "elif_onluk";

        /// <summary>Elif'in önlüğünün eteği: bedeni ayrı bir modeldir ama aynı terzi, onun ölçüsünü alıp diker.</summary>
        public static void WearSmock(GameObject body)
        {
            const string fbx = Mats.Art + "Characters/Female_Child_01/Female_Child_01.fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); if (!mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); }
            var a = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); a.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var ra = a.GetComponentInChildren<SkinnedMeshRenderer>();
            var (oldRig, oldNames) = (rig, rigNames); rig = ra.bones; rigNames = rig.Select(b => b.name).ToArray(); bip = "Bip02 ";
            var mesh = Skirt(Smock, Read(ra, m => m.Contains("body"), ra.sharedMesh.bindposes, i => i).ToList(), a.transform, Bone("L Calf").position.y - 0.015f, 0.215f, 0.04f);
            var bones = body.GetComponentsInChildren<Transform>(true).GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.First()); var smr = body.GetComponentInChildren<SkinnedMeshRenderer>();
            var go = new GameObject("Onluk") { layer = smr.gameObject.layer }; go.transform.SetParent(smr.transform.parent, false); var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = rigNames.Select(n => bones[n]).ToArray(); r.rootBone = smr.rootBone; r.localBounds = smr.localBounds; r.updateWhenOffscreen = false;
            r.sharedMaterial = Cloth("elif_onluk", Mats.Art + "Characters/Female_Child_01/onluk_BC.jpg", Era.Always, false);
            Object.DestroyImmediate(a); rig = oldRig; rigNames = oldNames; bip = "Bip01 ";
        }

        /// <summary>Belden "hem" yüksekliğine kadar açılan etek; "flare" eteğin ucundaki yarıçaptır, "tuck" belde gövdenin içine girdiği pay (metre).</summary>
        static Mesh Skirt(string name, List<Point> body, Transform root, float hem, float flare, float tuck = 0f)
        {
            const int cols = 64, rows = 26;
            float top = Bone("Spine").position.y + 0.05f; Vector3 axis = Bone("Pelvis").position; float z0 = axis.z;
            var arm = new HashSet<int>(); for (int i = 0; i < rigNames.Length; i++) if (rigNames[i].Contains("Arm") || rigNames[i].Contains("Forearm") || rigNames[i].Contains("Hand") || rigNames[i].Contains("Finger")) arm.Add(i);
            var legs = body.Where(b => !arm.Contains(b.w.boneIndex0) && b.p.y < top + 0.05f).Select(b => (b.p.y, r: new Vector2(b.p.x, b.p.z - z0).magnitude, a: Mathf.Atan2(b.p.x, b.p.z - z0) * Mathf.Rad2Deg)).ToArray();
            float Fit(float y, float a) { float m = 0.10f; foreach (var l in legs) if (Mathf.Abs(l.y - y) < 0.05f && Mathf.Abs(Angle(l.a - a)) < 13) m = Mathf.Max(m, l.r * Mathf.Cos(Angle(l.a - a) * Mathf.Deg2Rad)); return m; }
            var fit = new float[cols, rows + 1];
            for (int c = 0; c < cols; c++) for (int r = 0; r <= rows; r++) fit[c, r] = Fit(Mathf.Lerp(top, hem, r / (float)rows), c * 360f / cols);
            for (int c = 0; c < cols; c++) for (int r = 1; r <= rows; r++) fit[c, r] = Mathf.Max(fit[c, r], fit[c, r - 1]);       // kumaş aşağı doğru daralmaz
            var soft = new float[cols, rows + 1];
            for (int c = 0; c < cols; c++) for (int r = 0; r <= rows; r++) { float s = 0; for (int k = -3; k <= 3; k++) s += fit[(c + k + cols) % cols, r]; soft[c, r] = Mathf.Max(s / 7f, fit[c, r] - 0.012f); }
            Vector3 At(int c, int r)
            {
                float t = r / (float)rows, a = c * Mathf.PI * 2 / cols, open = Mathf.SmoothStep(0, 1, t);
                float fold = (Mathf.Sin(a * 13) * 0.6f + Mathf.Sin(a * 21 + 1.3f) * 0.4f) * 0.019f * open;
                float rad = Mathf.Max(soft[c, r] + 0.014f, Mathf.Lerp(soft[c, 0] + 0.012f, flare, Mathf.Pow(t, 0.85f))) + fold - tuck * (1 - Mathf.SmoothStep(0, 1, t / 0.2f));
                return new Vector3(Mathf.Sin(a) * rad, Mathf.Lerp(top, hem, t), z0 + Mathf.Cos(a) * rad * 0.97f);
            }
            int pelvis = Index("Pelvis"), spine = Index("Spine"); bool rightIsPlus = Bone("R Thigh").position.x > Bone("L Thigh").position.x; float knee = Bone("L Calf").position.y;
            BoneWeight Weight(Vector3 p, int c, int r)
            {
                float t = r / (float)rows, right = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.13f, 0.13f, p.x)); if (!rightIsPlus) right = 1 - right;
                float leg = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.08f, 0.55f, t)) * 0.72f, low = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(knee + 0.1f, 0.05f, p.y)) * 0.55f;
                var s = new Dictionary<int, float> { [pelvis] = (1 - leg) * Mathf.Clamp01(t * 6), [spine] = (1 - leg) * (1 - Mathf.Clamp01(t * 6)) };
                s[Index("R Thigh")] = leg * right * (1 - low); s[Index("L Thigh")] = leg * (1 - right) * (1 - low); s[Index("R Calf")] = leg * right * low; s[Index("L Calf")] = leg * (1 - right) * low;
                return Pack(s.Where(x => x.Value > 0.001f).ToDictionary(x => x.Key, x => x.Value));
            }
            return Grid(name, cols, rows, At, (c, r) => new Vector2(c * 4f / cols, 1 - r * 2.3f / rows), Weight, root);
        }

        // ---------------- başörtüsü

        const int SC = 90, SR = 44;
        const float FaceHalf = 0.077f, FaceArc = 0.098f;

        /// <summary>
        /// Örtü, başın ve omuzların dışbükey zarfıdır: her yön için tepeden omuza bir ip gerilir.
        /// Yüz açıklığı geometriden değil dokunun saydamlığından kesilir; kenarı böylece pürüzsüz olur.
        /// </summary>
        static Mesh Scarf(List<Point> all, int faces, Transform root)
        {
            float eye = Bone("REye").position.y, lip = Bone("MBottomLip").position.y; faceTop = eye + 0.062f; faceBottom = lip - 0.039f;
            float shoulder = Bone("L UpperArm").position.y, z0 = Bone("REye").position.z - 0.085f, mid = (faceTop + faceBottom) / 2, half = (faceTop - faceBottom) / 2;
            var arm = new HashSet<int>(); var face = new HashSet<int>(); int headBone = System.Array.IndexOf(rigNames, "Bip01 Head"); var ht = Bone("Head");
            for (int i = 0; i < rigNames.Length; i++) { if (rigNames[i].Contains("Forearm") || rigNames[i].Contains("Hand") || rigNames[i].Contains("Finger")) arm.Add(i); if (rig[i] != ht && rig[i].IsChildOf(ht)) face.Add(i); }
            var pts = all.Where(b => !arm.Contains(b.w.boneIndex0) && b.p.y > shoulder - 0.22f).ToList();
            float crown = pts.Max(b => b.p.y);
            var polar = new List<(float r, float y, float a)>();
            foreach (var b in pts)
            {
                float a = Mathf.Atan2(b.p.x, b.p.z - z0) * Mathf.Rad2Deg, r = new Vector2(b.p.x, b.p.z - z0).magnitude;
                float ex = a * Mathf.Deg2Rad * FaceArc / FaceHalf, ey = (b.p.y - mid) / half; if (ex * ex + ey * ey < 0.85f) continue;      // burun ve dudak zarfı germesin
                polar.Add((r, b.p.y, a));
            }
            scarfR = new float[SC, SR + 1]; scarfY = new float[SC, SR + 1];
            for (int c = 0; c < SC; c++)
            {
                float a = c * 360f / SC, side = Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad)); side = Mathf.Pow(side, 1.5f); float lim = Mathf.Lerp(0.30f, 0.19f, side), low = Mathf.Lerp(shoulder - 0.13f, shoulder - 0.01f, side);
                var s = polar.Where(p => Mathf.Abs(Angle(p.a - a)) < 11 && p.r < lim && p.y > low).Select(p => new Vector2(p.r * Mathf.Cos(Angle(p.a - a) * Mathf.Deg2Rad), p.y)).ToList();
                // Üst-dış dışbükey zarf: tepeden başla, hep en dıştaki noktaya dön
                var hull = new List<Vector2> { new(0, crown) }; var cur = hull[0];
                while (true)
                {
                    Vector2 best = cur; float bestAngle = -999; foreach (var p in s) { Vector2 d = p - cur; if (d.y > -0.002f || d.magnitude < 0.004f) continue; float g = Mathf.Atan2(d.y, d.x); if (d.x < -0.012f) continue; if (g > bestAngle) { bestAngle = g; best = p; } }
                    if (best == cur) break; hull.Add(best); cur = best;
                }
                if (cur.y > low) hull.Add(new Vector2(cur.x + 0.012f, low));
                float len = 0; for (int i = 1; i < hull.Count; i++) len += Vector2.Distance(hull[i - 1], hull[i]);
                for (int r = 0; r <= SR; r++) { float d = len * r / SR; Vector2 q = hull[^1]; for (int i = 1; i < hull.Count; i++) { float e = Vector2.Distance(hull[i - 1], hull[i]); if (d <= e) { q = Vector2.Lerp(hull[i - 1], hull[i], d / Mathf.Max(e, 1e-5f)); break; } d -= e; } scarfR[c, r] = q.x; scarfY[c, r] = q.y; }
            }
            for (int pass = 0; pass < 3; pass++) { scarfR = Blur(scarfR); scarfY = Blur(scarfY); }
            Vector3 At(int c, int r)
            {
                float t = r / (float)SR, a = c * Mathf.PI * 2 / SC, k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 1f, t));
                float fold = (Mathf.Sin(a * 9 + t * 3) * 0.6f + Mathf.Sin(a * 17 + 2) * 0.4f) * 0.007f * k;
                float rad = r == 0 ? 0 : scarfR[c, r] + 0.009f + fold; return new Vector3(Mathf.Sin(a) * rad, scarfY[c, r] + 0.009f * (1 - 0.4f * t), z0 + Mathf.Cos(a) * rad);
            }
            return Grid("nine_orti", SC, SR, At, (c, r) => new Vector2(c / (float)SC, 1 - r / (float)SR), (p, c, r) => Blend(p, pts, headBone, face), root);
        }

        static float[,] Blur(float[,] f)
        {
            var o = new float[SC, SR + 1];
            for (int c = 0; c < SC; c++) for (int r = 0; r <= SR; r++) { float v = f[c, r] * 2 + f[(c + 1) % SC, r] + f[(c + SC - 1) % SC, r]; float n = 4; if (r > 0) { v += f[c, r - 1]; n++; } if (r < SR) { v += f[c, r + 1]; n++; } o[c, r] = r == 0 ? f[c, r] : v / n; }
            return o;
        }

        /// <summary>Kumaş desenini örtünün üstüne serer; yüz açıklığını ve oyalı kenarları işler.</summary>
        static string ScarfTexture()
        {
            string path = Dir + "yazma_dikili_BC.png"; const int S = 1024;
            var tile = new Texture2D(2, 2); tile.LoadImage(File.ReadAllBytes(Dir + "yazma_BC.jpg")); var o = new Color[S * S];
            Color lace = new(0.36f, 0.42f, 0.60f);
            float mid = (faceTop + faceBottom) / 2, half = (faceTop - faceBottom) / 2;
            for (int x = 0; x < S; x++)
            {
                float a = x / (float)S, fc = a * SC; int c0 = (int)fc % SC, c1 = (c0 + 1) % SC; float f = fc - (int)fc, ang = Angle(a * 360f) * Mathf.Deg2Rad;
                for (int y = 0; y < S; y++)
                {
                    float t = 1 - y / (float)(S - 1), fr = t * SR; int r0 = Mathf.Min((int)fr, SR - 1); float g = fr - r0;
                    float L(float[,] m) => Mathf.Lerp(Mathf.Lerp(m[c0, r0], m[c1, r0], f), Mathf.Lerp(m[c0, r0 + 1], m[c1, r0 + 1], f), g);
                    float h = L(scarfY), ex = ang * FaceArc / FaceHalf, ey = (h - mid) / half, e = Mathf.Sqrt(ex * ex + ey * ey); bool front = Mathf.Abs(ang) < 1.6f;
                    float edge = front ? (e - 1) * 0.085f : 1, rim = (1 - t) * 0.42f;                                       // metre cinsinden kenara uzaklık
                    Color col = tile.GetPixelBilinear(a * 3f, t * 1.5f);
                    float d = Mathf.Min(edge, rim); if (d < 0.006f) col = Color.Lerp(col, lace, 0.85f); else if (d < 0.012f && Mathf.Sin((edge < rim ? Mathf.Atan2(ey, ex) * 60 : a * 380)) > 0.1f) col = Color.Lerp(col, lace, 0.8f);
                    col.a = Mathf.Clamp01(edge / 0.002f + 0.5f); o[y * S + x] = col;
                }
            }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false); tex.SetPixels(o); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex); Object.DestroyImmediate(tile);
            AssetDatabase.ImportAsset(path); return path;
        }
    }
}
