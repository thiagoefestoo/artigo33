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
        private const string Version = "1.0.34";
        private const string ProductionApi = "https://artigo33.onrender.com";

        [MenuItem("ARTIGO33/Build/Production Windows x64 1.0.34")]
        public static void BuildWindowsX64()
        {
            var endpoint = ApiConfig.ConfiguredAddress(false);
            if (!string.Equals(endpoint, ProductionApi, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Production API resource does not match the approved Render endpoint.");

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");

            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0 || scenes.Any(scene => !File.Exists(scene)))
                throw new BuildFailedException("Enabled scene list is incomplete.");

            PlayerSettings.bundleVersion = Version;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;

            var root = Directory.GetParent(Application.dataPath)!.FullName;
            var output = Path.Combine(root, "Builds", "Production", $"UnityProduction-{Version}", "Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.CompressWithLz4HC
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Production build failed: " + report.summary.result);
            if ((report.summary.options & BuildOptions.Development) != 0)
                throw new BuildFailedException("Production build unexpectedly contains Development Build.");

            Debug.Log($"ARTIGO33 Production {Version} built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }
    }
}
#endif
