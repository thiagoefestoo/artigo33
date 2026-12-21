using UnityEditor;
using UnityEngine;

namespace Artigo33.Tests.Smartphone
{
    internal sealed class SmartphoneLoopImporter : AssetPostprocessor
    {
        const string Target = "Assets/Artigo33/Tests/Smartphone/SourceAnimation/TextingWhileStanding_HumanoidTest.fbx";
        void OnPreprocessAnimation()
        {
            if (assetPath != Target) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.clipAnimations;
            if (clips.Length == 0) clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = true;
                clip.loopPose = true;
            }
            if (clips.Length > 0) importer.clipAnimations = clips;
        }
        [InitializeOnLoadMethod]
        static void ApplyOnce()
        {
            EditorApplication.delayCall += () =>
            {
                var importer = AssetImporter.GetAtPath(Target) as ModelImporter;
                if (!importer) return;
                var clips = importer.clipAnimations;
                if (clips.Length == 0) clips = importer.defaultClipAnimations;
                if (clips.Length == 0) return;
                bool changed = false;
                foreach (var clip in clips)
                {
                    if (!clip.loopTime || !clip.loopPose) changed = true;
                    clip.loopTime = true;
                    clip.loopPose = true;
                }
                if (!changed) return;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            };
        }
    }
}
