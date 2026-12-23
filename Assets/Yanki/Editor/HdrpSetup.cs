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

        [MenuItem("Yanki/1 - HDRP ayarla")]
        public static string Run()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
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
