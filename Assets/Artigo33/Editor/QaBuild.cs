#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Artigo33.EditorTools
{
    public static class QaBuild
    {
        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.36 — MxM Client A and B")]
        public static void BuildMxMQaPair1036()
        {
            if (Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM") != "1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");

            var previousVersion = PlayerSettings.bundleVersion;
            var previousProduct = PlayerSettings.productName;
            try
            {
                PlayerSettings.bundleVersion = "1.0.36";
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone, BuildTarget.StandaloneWindows64))
                    throw new BuildFailedException("Could not switch active build target to Windows x64.");
                var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
                if (scenes.Length == 0 || scenes.Any(scene => !File.Exists(scene)))
                    throw new BuildFailedException("Enabled scene list is incomplete.");

                string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
                PlayerSettings.productName = "ARTIGO33 QA Client A";
                BuildOne(root, scenes, "Builds/LocalQA/UnityQA-1.0.36-MxM/Artigo33.exe", "ARTIGO33 QA Client A");
                PlayerSettings.productName = "ARTIGO33 QA Client B";
                BuildOne(root, scenes, "Builds/LocalQA/UnityQA-1.0.36-MxM-ClientB/Artigo33.exe", "ARTIGO33 QA Client B");
            }
            finally
            {
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.productName = previousProduct;
            }
        }

        static void BuildOne(string root, string[] scenes, string relativeOutput, string label)
        {
            string output = Path.Combine(root, relativeOutput);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development | BuildOptions.CompressWithLz4HC
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(label + " build failed: " + report.summary.result);
            UnityEngine.Debug.Log($"{label} 1.0.36 built: {report.summary.totalSize} bytes, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.35 — World Vertical")]
        public static void BuildVerticalQa1035()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            var previousVersion=PlayerSettings.bundleVersion;
            try
            {
                PlayerSettings.bundleVersion="1.0.35";
                if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                    throw new BuildFailedException("Could not switch active target to Windows x64.");
                var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
                if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene)))
                    throw new BuildFailedException("Enabled scene list is incomplete.");
                string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
                string output=Path.Combine(root,"Builds/LocalQA/UnityQA-1.0.35-WorldVertical/Artigo33.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development|BuildOptions.CompressWithLz4HC});
                if(report.summary.result!=BuildResult.Succeeded)
                    throw new BuildFailedException("QA vertical-sync build failed: "+report.summary.result);
                UnityEngine.Debug.Log($"Artigo33 isolated QA 1.0.35 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
            }
            finally { PlayerSettings.bundleVersion=previousVersion; }
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.35 — World Vertical Client B (isolated session)")]
        public static void BuildVerticalQa1035ClientB()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            var previousVersion=PlayerSettings.bundleVersion;
            var previousProduct=PlayerSettings.productName;
            try
            {
                PlayerSettings.bundleVersion="1.0.35";
                PlayerSettings.productName="ARTIGO33 QA Client B";
                if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                    throw new BuildFailedException("Could not switch active target to Windows x64.");
                var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
                if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene)))
                    throw new BuildFailedException("Enabled scene list is incomplete.");
                string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
                string output=Path.Combine(root,"Builds/LocalQA/UnityQA-1.0.35-WorldVertical-ClientB/Artigo33.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development|BuildOptions.CompressWithLz4HC});
                if(report.summary.result!=BuildResult.Succeeded)
                    throw new BuildFailedException("Isolated QA client B build failed: "+report.summary.result);
                UnityEngine.Debug.Log($"Artigo33 isolated QA 1.0.35 client B built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
            }
            finally
            {
                PlayerSettings.bundleVersion=previousVersion;
                PlayerSettings.productName=previousProduct;
            }
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.33")]
        public static void Build1033()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.33";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene)))throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.33/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development|BuildOptions.CompressWithLz4HC});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.33 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.32")]
        public static void Build1032()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.32";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.32/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.32 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.31")]
        public static void Build1031()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.31";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.31/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.31 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.30")]
        public static void Build1030()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.30";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.30/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.30 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.29")]
        public static void Build1029()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.29";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.29/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.29 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.28")]
        public static void Build1028()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.28";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.28/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.28 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.27")]
        public static void Build1027()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.27";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.27/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.27 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.26")]
        public static void Build1026()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.26";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.26/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.26 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.25")]
        public static void Build1025()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.25";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.25/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.25 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        [MenuItem("ARTIGO33/Build/QA Windows x64 1.0.23")]
        public static void Build1023()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.23";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.23/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.23 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }

        public static void Build1022()
        {
            if(Environment.GetEnvironmentVariable("ARTIGO33_QA_BUILD_CONFIRM")!="1")
                throw new BuildFailedException("QA build requires explicit local ARTIGO33_QA_BUILD_CONFIRM=1.");
            PlayerSettings.bundleVersion="1.0.22";
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Standalone,BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Could not switch active target to Windows x64.");
            var scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray();
            if(scenes.Length==0||scenes.Any(scene=>!File.Exists(scene))) throw new BuildFailedException("Enabled scene list is incomplete.");
            string root=Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string output=Path.Combine(root,"Builds/LauncherStable/Test/UnityQA-1.0.22/Artigo33.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=scenes,locationPathName=output,target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development|BuildOptions.CompressWithLz4HC
            });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("QA build failed: "+report.summary.result);
            UnityEngine.Debug.Log($"Artigo33 QA 1.0.22 built: {report.summary.totalSize} bytes, scenes={scenes.Length}, output={output}");
        }
    }
}
#endif
