using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Windows sürümünün ayarlarını yapar ve Build/YANKI.exe dosyasını üretir.</summary>
    public static class BuildTool
    {
        const string Output = "Build/YANKI.exe";

        [MenuItem("Yanki/Geliştirici/Windows sürümünü al", priority = 101)]
        public static void Build()
        {
            int missing = MissingMeshes();
            if (missing > 0) { Debug.LogError($"Windows sürümü alınmadı: sahnede {missing} nesnenin modeli eksik. Git'ten Assets/Yanki/Art/Meshes klasörünü geri getir."); return; }
            Configure();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC
            });
            Debug.Log($"Windows sürümü: {report.summary.result}, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime:mm\\:ss}");
        }

        /// <summary>Köyün modelleri silinmişse oyun yalnız gölden ibaret kalır; böyle bir sürüm hiç çıkmasın.</summary>
        static int MissingMeshes()
        {
            EditorSceneManager.OpenScene(LevelBuilder.ScenePath);
            return Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(f => !f.sharedMesh)
                 + Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c => !c.sharedMesh);
        }

        public static void Configure()
        {
            PlayerSettings.productName = "YANKI";
            PlayerSettings.bundleVersion = "1.1.1";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;           // odak gidince GameManager duraklatır
            PlayerSettings.SplashScreen.show = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Yanki/Art/Ui/app_icon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
        }
    }
}
