using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Vadiyi matematikle biçimlendirir: göl tabanı, çamur düzlüğü, dere, köy terasları, kule tepesi ve yamaçlar.
    /// Yükseklik ve katman haritası (splat) aynı fonksiyonlardan gelir.
    /// </summary>
    public static class TerrainGen
    {
        public struct Pad { public Vector2 c; public float yaw, hx, hz, y, fade; }

        /// <summary>Zemin shader'ındaki katman sırası.</summary>
        public static readonly string[] Layers = { "brown_mud", "mud_cracked_dry_riverbed_002", "river_small_rocks", "rocky_terrain_02", "cobblestone_floor_08", "leaves_forest_ground", "grass_path_2" };
        public const float LakeLevel = -1.0f;
        public static readonly List<Pad> Pads = new();
        public static readonly List<(Vector2[] line, float width)> Streets = new();

        static readonly Vector2[] profile =
        {
            new(-240, -14), new(-150, -7.5f), new(-112, -3.4f), new(-98, -1.9f), new(-88, -0.75f), new(-78, -0.35f), new(-60, -0.15f), new(-42, 0.55f), new(-24, 1.2f),
            new(-10, 1.9f), new(10, 2.25f), new(33, 2.8f), new(36.5f, 3.0f), new(39f, 5.3f), new(60, 6.1f), new(78, 7.0f), new(92, 9.0f), new(112, 9.4f), new(126, 13), new(160, 34), new(260, 70)
        };

        static float Profile(float z)
        {
            for (int i = 1; i < profile.Length; i++)
                if (z <= profile[i].x)
                    return Mathf.Lerp(profile[i - 1].y, profile[i].y, Mathf.InverseLerp(profile[i - 1].x, profile[i].x, z));
            return profile[^1].y;
        }

        public static float Noise(float x, float z, float f, float seed) => Mathf.PerlinNoise(x * f + seed + 500f, z * f + seed * 1.7f + 500f) * 2f - 1f;
        static float Fbm(float x, float z, float f, float seed) => Noise(x, z, f, seed) * 0.55f + Noise(x, z, f * 2.1f, seed + 7) * 0.28f + Noise(x, z, f * 4.3f, seed + 13) * 0.17f;
        static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static float StreamZ(float x) => -32f + 2.6f * Mathf.Sin(x * 0.055f) * Smooth(4f, 22f, Mathf.Abs(x));

        public static float Height(float x, float z)
        {
            float y = Profile(z);
            // Yukarı mahallenin sokağı basamaksız bir rampadır; geri kalan yer istinat duvarıyla kesilir.
            float gate = 1f - Smooth(3.2f, 4.6f, Mathf.Abs(x - 6f));
            float ramp = Mathf.Lerp(2.6f, 5.7f, Smooth(27f, 50f, z));
            if (z > 27f && z < 50f) y = Mathf.Lerp(y, ramp, gate);
            bool village = z > -24f && z < 118f;
            float rough = village ? 0.10f : z > -88f ? 0.42f : 0.6f;
            y += Fbm(x, z, 0.045f, 3f) * rough * 1.6f + Fbm(x, z, 0.22f, 9f) * rough * 0.35f;
            if (z < -36f && z > -90f)   // su çekilirken açılan oluklar
            {
                float g = Mathf.Abs(Noise(x + 6f * Noise(x, z, 0.05f, 21f), z * 0.35f, 0.10f, 31f));
                y -= Mathf.Clamp01(1f - g * 7f) * 0.45f;
            }
            float ds = (z - StreamZ(x)) / 4.1f;
            y = Mathf.Lerp(y, -2.75f, Mathf.Exp(-ds * ds * ds * ds) * (0.9f + 0.1f * Noise(x, z, 0.3f, 5f)));
            // Yamaçlar
            float half = 63f + 6f * Noise(0f, z, 0.03f, 41f);
            float side = Mathf.Abs(x) - half;
            if (side > 0f) y = Cliff(y, side, x, z);
            if (z > 118f) y = Cliff(y, z - 118f, z + 300f, x, false);
            foreach (var p in Pads)
            {
                float a = -p.yaw * Mathf.Deg2Rad;
                Vector2 d = new Vector2(x, z) - p.c;
                float lx = Mathf.Abs(d.x * Mathf.Cos(a) + d.y * Mathf.Sin(a)) - p.hx, lz = Mathf.Abs(-d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a)) - p.hz;
                float o = Mathf.Max(lx, lz);
                if (o < p.fade) y = Mathf.Lerp(p.y, y, Smooth(0f, p.fade, o));
            }
            return y;
        }

        /// <summary>
        /// Yamacın aşınmış yüzü: aşağı doğru inen sel yarıkları, aralarında sırtlar ve yatay kaya katmanları.
        /// "across" yamaç boyunca, "side" yamacın eteğinden içeriye doğru ölçülür.
        /// </summary>
        static float Cliff(float y, float side, float x, float across, bool raise = true)
        {
            if (raise) y += Mathf.Min(side * side * 0.055f, side * 0.95f);
            float s = x > 0f ? 0f : 200f, grow = Smooth(0f, 16f, side);
            y += Noise(across, x, 0.021f, 51f + s) * Mathf.Min(side * 0.30f, 9f);                         // büyük sırtlar
            float warp = 5f * Noise(across, x, 0.045f, 53f + s) + 1.6f * Noise(across, x, 0.16f, 57f + s);
            float g1 = Mathf.Abs(Noise(across + warp, side * 0.16f, 0.052f, 55f + s)), g2 = Mathf.Abs(Noise(across + warp * 1.5f, side * 0.2f, 0.15f, 59f + s));
            y -= Mathf.Pow(1f - Mathf.Clamp01(g1 * 1.9f), 2.2f) * 6.5f * grow + Mathf.Pow(1f - Mathf.Clamp01(g2 * 1.8f), 2f) * 1.8f * grow;
            const float layer = 3.4f;                                                                     // kaya katmanları: basamak basamak
            float v = (y + 1.3f * Noise(across, x, 0.03f, 63f)) / layer, f = v - Mathf.Floor(v);
            float hard = Smooth(6f, 16f, side) * Mathf.Clamp01(0.55f + Noise(across, x, 0.05f, 67f));
            y += (Smooth(0.28f, 0.72f, f) - f) * layer * 0.8f * hard;
            return y + Fbm(across, x, 0.24f, 69f) * 0.55f * grow;
        }

        public static Vector3 At(float x, float z, float up = 0f) => new(x, Height(x, z) + up, z);
        public static Vector3 Normal(float x, float z, float e = 0.35f)
        {
            return new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)).normalized;
        }

        public static void AddPad(float x, float z, float yaw, float w, float d, float fade = 2f, float? y = null) =>
            Pads.Add(new Pad { c = new Vector2(x, z), yaw = yaw, hx = w * 0.5f, hz = d * 0.5f, y = y ?? Height(x, z), fade = fade });

        static float StreetWeight(float x, float z)
        {
            float best = 0f;
            var p = new Vector2(x, z);
            foreach (var (line, width) in Streets)
                for (int i = 1; i < line.Length; i++)
                {
                    Vector2 a = line[i - 1], ab = line[i] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    float d = Vector2.Distance(p, a + ab * t);
                    best = Mathf.Max(best, 1f - Smooth(width * 0.5f - 0.3f, width * 0.5f + 0.7f, d + Noise(x, z, 0.5f, 61f) * 0.35f));
                }
            return best;
        }

        public static bool OnStreet(float x, float z) => StreetWeight(x, z) > 0.5f || Vector2.Distance(new Vector2(x, z), new Vector2(0f, 5f)) < 12.5f;

        static Color Splat(float x, float z)
        {
            float y = Height(x, z);
            float square = 1f - Smooth(12f, 14.5f, Vector2.Distance(new Vector2(x, z), new Vector2(0f, 5f)));
            float street = Mathf.Max(StreetWeight(x, z), square);
            float shore = Mathf.Clamp01(1f - Mathf.Abs(y - LakeLevel) / 0.7f);
            float cracked = Mathf.Clamp01(0.5f + Noise(x, z, 0.06f, 71f) * 1.3f) * Smooth(-0.6f, 0.3f, y);
            float gravel = Mathf.Clamp01(shore * 0.75f + Mathf.Clamp01(Noise(x, z, 0.11f, 81f) - 0.25f) * 1.3f);
            float puddle = Mathf.Clamp01(0.33f + Noise(x, z, 0.13f, 91f) * 0.42f + Noise(x, z, 0.4f, 95f) * 0.12f - (z > 40f ? 0.12f : 0f));
            float flat = (1f - Smooth(56f, 68f, Mathf.Abs(x))) * (1f - Smooth(114f, 124f, z));   // yamaçta su birikmez, çamur çatlamaz
            return new Color(cracked * flat, gravel * flat, street, puddle * flat);
        }

        // ------------------------------------------------------------------ üretim

        public static Material BuildAssets()
        {
            const int n = 1024;
            var rect = new Rect(-90f, -130f, 180f, 260f);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    px[j * n + i] = Splat(rect.x + (i + 0.5f) / n * rect.width, rect.y + (j + 0.5f) / n * rect.height);
            tex.SetPixels(px);
            string sp = Mats.Art + "Meshes/ground_splat.png";
            File.WriteAllBytes(sp, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(sp);
            var ti = (TextureImporter)AssetImporter.GetAtPath(sp);
            ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true;
            ti.SaveAndReimport();

            var m = Mats.NewLit();
            m.SetFloat("_Smoothness", 0.4f);
            HDValidate(m);
            m.shader = Shader.Find("Yanki/Ground");
            var assets = ScriptableObject.CreateInstance<GroundTextures>();
            assets.baseColor = Pack(Layers, "_BC", "ground_bc");
            assets.normal = Pack(Layers, "_N", "ground_n");
            assets.mask = Pack(Layers, "_M", "ground_m");
            assets.splat = AssetDatabase.LoadAssetAtPath<Texture2D>(sp);
            assets.rect = new Vector4(rect.x, rect.y, 1f / rect.width, 1f / rect.height);
            AssetDatabase.CreateAsset(assets, "Assets/Yanki/Data/GroundTextures.asset");
            const string mp = "Assets/Yanki/Art/Materials/Ground.mat";
            AssetDatabase.DeleteAsset(mp);
            AssetDatabase.CreateAsset(m, mp);
            return m;
        }

        static void HDValidate(Material m) => UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m);

        // 2k dokuların 1k mip'inden başlayarak doku dizisi oluşturur.
        static Texture2DArray Pack(string[] names, string suffix, string file)
        {
            Texture2DArray arr = null;
            for (int i = 0; i < names.Length; i++)
            {
                string p = Mats.Art + "Textures/" + names[i] + suffix;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(p + ".png");
                int skip = t.width > 1024 ? 1 : 0;
                arr ??= new Texture2DArray(t.width >> skip, t.height >> skip, names.Length, t.graphicsFormat, UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain, t.mipmapCount - skip)
                    { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                for (int mip = 0; mip < arr.mipmapCount; mip++)
                    arr.SetPixelData(t.GetPixelData<byte>(mip + skip), mip, i);
            }
            arr.Apply(false, true);
            string path = $"Assets/Yanki/Art/Meshes/{file}.asset";
            AssetDatabase.CreateAsset(arr, path);
            return arr;
        }

        public static void BuildMesh(Transform parent, Material mat)
        {
            List<float> Axis(float lo, float hi, float step, float outer)
            {
                var l = new List<float>();
                for (float v = lo; v <= hi + 0.001f; v += step) l.Add(v);
                float s = step;
                for (float v = hi; v < hi + outer;) { s = Mathf.Min(s * 1.05f, 3.2f); v += s; l.Add(v); }
                s = step;
                for (float v = lo; v > lo - outer;) { s = Mathf.Min(s * 1.05f, 3.2f); v -= s; l.Insert(0, v); }
                return l;
            }
            var xs = Axis(-72f, 72f, 0.6f, 150f);
            var zs = Axis(-114f, 122f, 0.6f, 130f);
            static float Step(List<float> a, int i) => i + 1 < a.Count ? a[i + 1] - a[i] : a[i] - a[i - 1];   // normal, köşe aralığıyla aynı ölçekte olmalı
            const int chunk = 64;
            for (int cz = 0; cz < zs.Count - 1; cz += chunk)
                for (int cx = 0; cx < xs.Count - 1; cx += chunk)
                {
                    int w = Mathf.Min(chunk, xs.Count - 1 - cx), h = Mathf.Min(chunk, zs.Count - 1 - cz);
                    var v = new Vector3[(w + 1) * (h + 1)];
                    var n = new Vector3[v.Length];
                    var uv = new Vector2[v.Length];
                    for (int j = 0; j <= h; j++)
                        for (int i = 0; i <= w; i++)
                        {
                            float x = xs[cx + i], z = zs[cz + j];
                            int k = j * (w + 1) + i;
                            v[k] = At(x, z); n[k] = Normal(x, z, Mathf.Max(0.35f, 0.55f * Mathf.Max(Step(xs, cx + i), Step(zs, cz + j)))); uv[k] = new Vector2(x, z);
                        }
                    var t = new int[w * h * 6];
                    int q = 0;
                    for (int j = 0; j < h; j++)
                        for (int i = 0; i < w; i++)
                        {
                            int a = j * (w + 1) + i;
                            t[q++] = a; t[q++] = a + w + 1; t[q++] = a + w + 2; t[q++] = a; t[q++] = a + w + 2; t[q++] = a + 1;
                        }
                    var mesh = new Mesh { name = $"Zemin_{cx}_{cz}" };
                    mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.triangles = t;
                    mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    MeshKit.Store(mesh, "ground");
                    var go = new GameObject(mesh.name) { layer = GameLayers.Ground, isStatic = true };
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
        }
    }
}
