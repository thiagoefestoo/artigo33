#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Artigo33.EditorTools
{
    /// <summary>Explicit Release build entry point for the original Production client.</summary>
    public static class ProductionBuild
    {
        private const string Version = "1.0.37";
        private const string ProductionApi = "https://artigo33.onrender.com";
        private const string DevelopmentApiAsset = "Assets/Artigo33/Resources/Artigo33ApiDevelopment.asset";
        private const string QuarantinedDevelopmentApiAsset = "Assets/Artigo33/Editor/Artigo33ApiDevelopment.BuildExcluded.asset";

        [MenuItem("ARTIGO33/Build/Production Windows x64 1.0.37")]
        public static void BuildWindowsX64()
        {
            var endpoint = ApiConfig.ConfiguredAddress(false);
            if (!string.Equals(endpoint, ProductionApi, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Production API resource does not match the approved Render endpoint.");

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");

            // Ship only the four official game scenes; QA/test and sample/demo scenes stay out
            // even if somebody enables them in EditorBuildSettings.
            var approvedScenes = new[]
            {
                "Assets/Artigo33/Scenes/LoginScene.unity",
                "Assets/Artigo33/Scenes/CharacterSelectionScene.unity",
                "Assets/Artigo33/Scenes/CharacterCreationScene.unity",
                "Assets/Artigo33/Scenes/WorldScene.unity",
            };
            var enabledScenes = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                .Select(scene => scene.path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var scenes = approvedScenes.Where(enabledScenes.Contains).ToArray();
            if (scenes.Length != approvedScenes.Length || scenes.Any(scene => !File.Exists(scene)))
                throw new BuildFailedException("The four approved Production scenes are not all enabled and present.");

            PlayerSettings.bundleVersion = Version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;

            var root = Directory.GetParent(Application.dataPath)!.FullName;
            var output = Path.Combine(root, "Builds", "Production", $"UnityProduction-{Version}", "Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            if (!File.Exists(DevelopmentApiAsset) || File.Exists(QuarantinedDevelopmentApiAsset))
                throw new BuildFailedException("Development API resource cannot be safely excluded from the Production build.");
            var moveError = AssetDatabase.MoveAsset(DevelopmentApiAsset, QuarantinedDevelopmentApiAsset);
            if (!string.IsNullOrEmpty(moveError)) throw new BuildFailedException("Could not exclude the Development API resource from Production.");

            BuildReport report;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.CompressWithLz4HC
                });
            }
            finally
            {
                var restoreError = AssetDatabase.MoveAsset(QuarantinedDevelopmentApiAsset, DevelopmentApiAsset);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (!string.IsNullOrEmpty(restoreError))
                    Debug.LogError("Failed to restore the local Development API resource after Production build.");
            }

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Production build failed: " + report.summary.result);
            if ((report.summary.options & BuildOptions.Development) != 0)
                throw new BuildFailedException("Production build unexpectedly contains Development Build.");

            Debug.Log($"ARTIGO33 Production {Version} built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }
    }
}
#endif
