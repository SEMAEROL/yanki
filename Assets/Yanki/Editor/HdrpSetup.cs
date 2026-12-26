using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Yanki.EditorTools
{
    /// <summary>Projeyi HDRP'ye geçirir ve RTX 3060 sınıfı bir dizüstü için kalite ayarlarını yapar.</summary>
    public static class HdrpSetup
    {
        const string AssetPath = "Assets/Yanki/Settings/YankiHDRP.asset";

        [MenuItem("Yanki/Geliştirici/HDRP ayarla", priority = 120)]
        public static string Run()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            Tune(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "CSE4213";
            PlayerSettings.productName = "YANKI";
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });
            SetupLayers();
            AssetDatabase.SaveAssets();
            return "HDRP: " + GraphicsSettings.currentRenderPipeline;
        }

        /// <summary>RTX 3060 dizüstü için: su, SSR, hacimsel sis açık; DLSS / TAAU büyütme; makul gölge atlası.</summary>
        static void Tune(HDRenderPipelineAsset asset)
        {
            var so = new SerializedObject(asset);
            void Set(string path, object v)
            {
                var p = so.FindProperty("m_RenderPipelineSettings." + path);
                if (p == null) { Debug.LogWarning("HDRP ayarı bulunamadı: " + path); return; }
                switch (v)
                {
                    case bool b: p.boolValue = b; break;
                    case float f: p.floatValue = f; break;
                    case int i: p.intValue = i; break;
                }
            }
            Set("supportWater", true); Set("supportSSR", true); Set("supportShadowMask", false);
            Set("supportedLitShaderMode", 2);                       // yalnız deferred: daha az shader çeşidi
            Set("supportVolumetrics", true); Set("supportDitheringCrossFade", true);
            Set("supportDistortion", false); Set("supportTransparentBackface", false); Set("supportCustomPass", false);
            Set("colorBufferFormat", 74);
            Set("dynamicResolutionSettings.enabled", true);
            Set("dynamicResolutionSettings.enableDLSS", true);
            Set("dynamicResolutionSettings.DLSSUseOptimalSettings", false);
            Set("dynamicResolutionSettings.minPercentage", 50f);
            Set("dynamicResolutionSettings.maxPercentage", 100f);
            Set("dynamicResolutionSettings.dynResType", 1);
            Set("dynamicResolutionSettings.upsampleFilter", 3);     // TAAU (DLSS yoksa)
            Set("dynamicResolutionSettings.useMipBias", true);
            Set("lightLoopSettings.maxLightsPerClusterCell", 16);
            Set("lightLoopSettings.skyReflectionSize", 256);
            Set("hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution", 4096);
            Set("hdShadowInitParams.maxShadowRequests", 48);
            Set("postProcessSettings.m_LutSize", 32);
            Set("gpuResidentDrawerSettings.mode", 0);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
        }

        static void SetupLayers()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = so.FindProperty("layers");
            void Set(int i, string n) => layers.GetArrayElementAtIndex(i).stringValue = n;
            Set(GameLayers.Ground, "Ground"); Set(GameLayers.World, "World"); Set(GameLayers.Player, "Player");
            Set(GameLayers.Npc, "Npc"); Set(GameLayers.Interactable, "Interactable"); Set(GameLayers.Past, "Past");
            so.ApplyModifiedProperties();
        }

        public static string DumpSettings()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetPath));
            var p = so.FindProperty("m_RenderPipelineSettings");
            var end = p.GetEndProperty();
            var sb = new System.Text.StringBuilder();
            while (p.NextVisible(true) && !SerializedProperty.EqualContents(p, end))
                if (!p.hasVisibleChildren)
                    sb.AppendLine(p.propertyPath + " = " + (p.propertyType == SerializedPropertyType.Boolean ? p.boolValue.ToString() : p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum ? p.intValue.ToString() : p.propertyType == SerializedPropertyType.Float ? p.floatValue.ToString() : p.propertyType.ToString()));
            return sb.ToString();
        }
    }
}
