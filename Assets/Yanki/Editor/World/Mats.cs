using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki.EditorTools
{
    /// <summary>Bir nesnenin hangi zamanda göründüğü. Shader'daki _YankiMode ile aynı sıradadır.</summary>
    public enum Era { Always, Now, Past }

    /// <summary>Dokulardan HDRP malzemeleri üretir ve Assets/Yanki/Art/Materials altında saklar.</summary>
    public static class Mats
    {
        public const string Art = "Assets/Yanki/Art/";
        const string Folder = Art + "Materials/";
        static readonly Dictionary<string, Material> cache = new();

        // Yüzey dokusunun gerçek hayatta kapladığı kenar (metre).
        static readonly Dictionary<string, float> tile = new()
        {
            ["cobblestone_floor_08"] = 2.2f, ["stone_wall_04"] = 2.4f, ["rustic_stone_wall_02"] = 2.2f, ["old_stone_wall"] = 2.6f,
            ["mossy_stone_wall"] = 2.4f, ["plaster_stone_wall_01"] = 2.6f, ["plastered_stone_wall"] = 2.6f, ["damaged_plaster"] = 2.4f,
            ["clay_plaster"] = 2.2f, ["clay_roof_tiles_02"] = 1.9f, ["weathered_brown_planks"] = 1.7f, ["weathered_planks"] = 1.8f,
            ["old_planks_02"] = 1.7f, ["medieval_wood"] = 1.4f, ["raw_wooden_floor_01"] = 1.8f, ["bark_brown_02"] = 1.2f,
            ["rusty_metal_02"] = 1.6f, ["concrete_wall_008"] = 3f, ["monastery_stone_floor"] = 2.4f
        };

        public static void Clear() => cache.Clear();

        /// <summary>Kaplama malzemesi (UV birimi metre).</summary>
        public static Material Surface(string tex, Era era, Color? tint = null, float smoothMul = 1f, float silt = 1f, string suffix = "")
        {
            string key = $"{tex}_{era}{suffix}";
            if (cache.TryGetValue(key, out var hit) && hit) return hit;
            float t = tile.TryGetValue(tex, out var v) ? v : 2f;
            string p = Art + "Textures/" + tex;
            return cache[key] = Make(key, era, p, Vector2.one / t, tint ?? Color.white, smoothMul, silt, 1.15f, false);
        }

        /// <summary>Model malzemesi: klasördeki aynı adlı doku takımını kullanır.</summary>
        public static Material Model(string model, string material, Era era, float silt = 1f)
        {
            string key = $"{material}_{era}";
            if (cache.TryGetValue(key, out var hit) && hit) return hit;
            string dir = Art + "Models/" + model + "/";
            string p = dir + material;
            if (!HasTexture(p)) p = dir + model;
            if (!HasTexture(p))
            {
                foreach (var f in Directory.GetFiles(dir, "*_BC.*"))
                    if (!f.EndsWith(".meta")) { p = dir + Path.GetFileName(f).Split("_BC.")[0]; break; }
            }
            bool cutout = File.Exists(p + "_BC.png");
            return cache[key] = Make(key, era, p, Vector2.one, Color.white, 1f, silt, 1f, cutout);
        }

        static bool HasTexture(string p) => File.Exists(p + "_BC.jpg") || File.Exists(p + "_BC.png");
        static Texture2D Tex(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        static Texture2D Tex(string p, string end) => Tex(p + end + ".jpg") ?? Tex(p + end + ".png");

        static Material Make(string name, Era era, string texPath, Vector2 scale, Color tint, float smoothMul, float silt, float normal, bool cutout)
        {
            var m = NewLit();
            m.SetTexture("_BaseColorMap", Tex(texPath, "_BC"));
            var nrm = Tex(texPath, "_N");
            if (nrm) { m.SetTexture("_NormalMap", nrm); m.SetFloat("_NormalScale", normal); }
            var mask = Tex(texPath, "_M");
            if (mask) { m.SetTexture("_MaskMap", mask); m.SetFloat("_SmoothnessRemapMax", smoothMul); }
            m.SetTextureScale("_BaseColorMap", scale);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_AlphaCutoffEnable", era != Era.Always || cutout ? 1f : 0f);
            m.SetFloat("_AlphaCutoff", cutout ? 0.42f : 0.1f);
            if (era != Era.Always || cutout) { m.SetFloat("_DoubleSidedEnable", 1f); m.SetFloat("_DoubleSidedNormalMode", cutout ? 0f : 2f); }
            return Finish(m, name, era, silt);
        }

        /// <summary>Badana: sıvanın yalnız kabartmasını alır, düz renge boyar; hafif ışıma odaya giren güneşin yansımasıdır.</summary>
        public static Material Whitewash(string name, string relief, Color paint, Color bounce)
        {
            string key = name + "_Past";
            if (cache.TryGetValue(key, out var hit) && hit) return hit;
            float t = tile.TryGetValue(relief, out var v) ? v : 2f;
            var m = NewLit();
            m.SetColor("_BaseColor", paint);
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/" + relief + "_N.jpg"));
            m.SetFloat("_NormalScale", 0.8f);
            foreach (var map in new[] { "_BaseColorMap", "_NormalMap" }) m.SetTextureScale(map, Vector2.one / t);
            m.SetFloat("_Smoothness", 0.18f);
            SetEmissive(m, bounce);
            m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.1f);
            m.SetFloat("_DoubleSidedEnable", 1f); m.SetFloat("_DoubleSidedNormalMode", 0f);
            return cache[key] = Finish(m, key, Era.Past, 0f);
        }

        public static Material NewLit() => new(Shader.Find("HDRP/Lit")) { enableInstancing = true };

        /// <summary>
        /// Anahtar kelimeleri HDRP/Lit üzerinden doğrular, sonra zamanla kesilen kendi shader'ımıza geçirir ve diske yazar.
        /// </summary>
        public static Material Finish(Material m, string name, Era era, float silt = 1f)
        {
            HDMaterial.ValidateMaterial(m);
            if (era != Era.Always)
            {
                int queue = m.renderQueue;
                var keywords = m.shaderKeywords;
                m.shader = Shader.Find("Yanki/LitReveal");
                m.shaderKeywords = keywords;
                m.renderQueue = queue;
                m.SetFloat("_YankiMode", (float)era);
                m.SetFloat("_YankiSilt", silt);
            }
            m.name = name;
            string path = Folder + name + ".mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (old)
            {
                EditorUtility.CopySerialized(m, old);
                old.name = name;
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Tek renkli malzeme (kumaş, metal, cam ışığı...).</summary>
        public static Material Plain(string name, Color c, float smooth, float metal = 0f, Era era = Era.Always, Color? emissive = null, bool doubleSided = false, float silt = 0f)
        {
            string key = $"{name}_{era}";
            if (cache.TryGetValue(key, out var hit) && hit) return hit;
            var m = NewLit();
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emissive.HasValue) SetEmissive(m, emissive.Value);
            if (era != Era.Always) { m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.1f); }
            if (doubleSided || era != Era.Always) { m.SetFloat("_DoubleSidedEnable", 1f); m.SetFloat("_DoubleSidedNormalMode", 0f); }
            return cache[key] = Finish(m, key, era, silt);
        }

        public static void SetEmissive(Material m, Color nits)
        {
            m.SetFloat("_UseEmissiveIntensity", 0f);
            m.SetColor("_EmissiveColor", nits);
            m.SetColor("_EmissiveColorLDR", nits);
            m.SetFloat("_EmissiveExposureWeight", 1f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
    }
}
