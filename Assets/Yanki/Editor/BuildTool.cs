using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>Windows sürümünün ayarlarını yapar ve Build/YANKI.exe dosyasını üretir.</summary>
    public static class BuildTool
    {
        const string Output = "Build/YANKI.exe";

        [MenuItem("Yanki/3 - Windows sürümünü al")]
        public static void Build()
        {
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

        public static void Configure()
        {
            PlayerSettings.productName = "YANKI";
            PlayerSettings.bundleVersion = "1.0.0";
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
