#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Artigo33;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Artigo33Editor
{
    /// <summary>Builds a visual-only Artigo33 character prefab from the licensed local source assets.</summary>
    public static class CharacterAssetIntegration
    {
        private const string CharacterRoot = "Assets/Artigo33/Characters";
        private const string ModelPath = CharacterRoot + "/Models/Armature.fbx";
        private const string IdlePath = CharacterRoot + "/Animations/Avatar/Stand--Idle.anim.fbx";
        private const string WalkPath = CharacterRoot + "/Animations/Avatar/Locomotion--Walk_N.anim.fbx";
        private const string RunPath = CharacterRoot + "/Animations/Avatar/Locomotion--Run_N.anim.fbx";
        private static readonly string[] LoopingLocomotionClips = { IdlePath, WalkPath, RunPath };
        private const string MaterialRoot = CharacterRoot + "/Materials";
        private const string AnimatorRoot = CharacterRoot + "/Animator";
        private const string PrefabPath = CharacterRoot + "/Prefabs/A33CharacterVisual.prefab";
        private const string SelectionScenePath = "Assets/Artigo33/Scenes/CharacterSelectionScene.unity";
        [MenuItem("Artigo33/Characters/Build visual character assets")]
        public static void BuildVisualAssets()
        {
            if (!File.Exists(ModelPath)) throw new FileNotFoundException("Character source model is missing.", ModelPath);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureFolder(MaterialRoot);
            EnsureFolder(AnimatorRoot);
            EnsureFolder(CharacterRoot + "/Prefabs");

            foreach (var clipPath in LoopingLocomotionClips) EnsureClipLoops(clipPath);
            ConfigureTextureImporters();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault(candidate => candidate.isHuman);
            var idle = LoadClip(IdlePath);
            var walk = LoadClip(WalkPath);
            var run = LoadClip(RunPath);
            if (!model) throw new InvalidOperationException("Unity did not import the Humanoid character model.");
            if (!avatar) throw new InvalidOperationException("The imported model has no valid Humanoid Avatar.");
            if (!idle || !walk || !run) throw new InvalidOperationException("One or more Humanoid locomotion clips were not imported.");

            var materials = CreateUrpMaterials();
            var controller = CreateLocomotionController(idle, walk, run);
            CreateVisualPrefab(model, avatar, controller, materials);
            ReplaceSelectionPreview();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ARTIGO33: visual-only Humanoid prefab built; source rig and locomotion clips imported. No Alteruna networking assets were used.");
        }

        private static void EnsureClipLoops(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                throw new InvalidOperationException("Animation FBX importer was not found: " + path);

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
                throw new InvalidOperationException("Animation FBX has no clips: " + path);

            bool changed = false;
            foreach (var clip in clips)
            {
                if (!clip.loopTime) { clip.loopTime = true; changed = true; }
                if (!clip.loopPose) { clip.loopPose = true; changed = true; }
            }

            if (!changed) return;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static void ConfigureTextureImporters()
        {
            foreach (var file in Directory.GetFiles(CharacterRoot + "/Textures", "*.tif", SearchOption.TopDirectoryOnly))
            {
                var path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) continue;
                var fileName = Path.GetFileNameWithoutExtension(path);
                bool normal = fileName.EndsWith("_Normal", StringComparison.Ordinal);
                bool linear = normal || fileName.EndsWith("_MetallicSmoothness", StringComparison.Ordinal);
                bool changed = importer.sRGBTexture != !linear || importer.textureType != (normal ? TextureImporterType.NormalMap : TextureImporterType.Default);
                importer.sRGBTexture = !linear;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                if (changed || normal) importer.SaveAndReimport();
            }
        }

        private static Material[] CreateUrpMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP/Lit shader is unavailable; the project render pipeline was not changed.");

            return new[]
            {
                CreateUrpMaterial("M_Artigo33_Arms", "Arms", shader),
                CreateUrpMaterial("M_Artigo33_Body", "Body", shader),
                CreateUrpMaterial("M_Artigo33_Legs", "Legs", shader)
            };
        }

        private static Material CreateUrpMaterial(string materialName, string mapPrefix, Shader shader)
        {
            string path = MaterialRoot + "/" + materialName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = shader;

            var albedo = LoadTexture("Textures/Armature_" + mapPrefix + "_AlbedoTransparency.tif");
            var normal = LoadTexture("Textures/Armature_" + mapPrefix + "_Normal.tif");
            var metallic = LoadTexture("Textures/Armature_" + mapPrefix + "_MetallicSmoothness.tif");
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.SetTexture("_MetallicGlossMap", metallic);
            material.SetFloat("_Metallic", 0.05f);
            material.SetFloat("_Smoothness", 0.25f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadTexture(string relativePath)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CharacterRoot + "/" + relativePath);
            if (!texture) throw new FileNotFoundException("Character texture is missing.", relativePath);
            return texture;
        }

        private static AnimatorController CreateLocomotionController(AnimationClip idle, AnimationClip walk, AnimationClip run)
        {
            string controllerPath = AnimatorRoot + "/A33CharacterLocomotion.controller";
            string treePath = AnimatorRoot + "/A33LocomotionBlendTree.asset";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller) AssetDatabase.DeleteAsset(controllerPath);
            if (AssetDatabase.LoadAssetAtPath<BlendTree>(treePath)) AssetDatabase.DeleteAsset(treePath);

            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            var blendTree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "MoveSpeed",
                useAutomaticThresholds = false
            };
            blendTree.AddChild(idle, 0f);
            blendTree.AddChild(walk, 0.45f);
            blendTree.AddChild(run, 1f);
            AssetDatabase.CreateAsset(blendTree, treePath);

            var state = controller.layers[0].stateMachine.AddState("Locomotion");
            state.motion = blendTree;
            controller.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void CreateVisualPrefab(GameObject model, Avatar avatar, RuntimeAnimatorController controller, Material[] materials)
        {
            var root = new GameObject("A33CharacterVisual");
            try
            {
                var modelInstance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (!modelInstance) throw new InvalidOperationException("Could not instantiate the imported character model.");
                // Make Animator overrides durable in the wrapper prefab. The source FBX remains
                // referenced for meshes and materials; only its nested prefab hierarchy is unpacked.
                PrefabUtility.UnpackPrefabInstance(modelInstance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                modelInstance.name = "Humanoid";
                modelInstance.transform.SetParent(root.transform, false);
                modelInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                foreach (var renderer in modelInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var sourceMaterials = renderer.sharedMaterials;
                    var assigned = new Material[sourceMaterials.Length];
                    for (int i = 0; i < sourceMaterials.Length; i++)
                    {
                        string sourceName = sourceMaterials[i] ? sourceMaterials[i].name : string.Empty;
                        assigned[i] = sourceName.IndexOf("Arms", StringComparison.OrdinalIgnoreCase) >= 0 ? materials[0]
                            : sourceName.IndexOf("Legs", StringComparison.OrdinalIgnoreCase) >= 0 ? materials[2]
                            : sourceName.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0 ? materials[1]
                            : i == 0 ? materials[1] : i == 1 ? materials[0] : materials[2];
                    }
                    if (assigned.Length > 0) renderer.sharedMaterials = assigned;
                }

                var animator = modelInstance.GetComponent<Animator>();
                if (!animator) animator = modelInstance.AddComponent<Animator>();
                if (!modelInstance.GetComponent<CharacterAnimationEventReceiver>())
                    modelInstance.AddComponent<CharacterAnimationEventReceiver>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                NormalizeHeight(modelInstance, CharacterScaleProfile.AdultHeightMeters);
                modelInstance.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void NormalizeHeight(GameObject model, float targetHeight)
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (bounds.size.y <= 0.001f) return;
            model.transform.localScale = Vector3.one * (targetHeight / bounds.size.y);
            renderers = model.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            model.transform.localPosition = new Vector3(0f, -bounds.min.y, 0f);
        }

        private static void ReplaceSelectionPreview()
        {
            var scene = SceneManager.GetSceneByPath(SelectionScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(SelectionScenePath, OpenSceneMode.Additive);

            try
            {
                var preview = FindInScene(scene, "PreviewAvatar");
                if (!preview) throw new InvalidOperationException("PreviewAvatar root was not found; selection scene was not changed.");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab) throw new InvalidOperationException("Visual character prefab was not created.");

                var existingVisual = preview.transform.Find("CharacterVisual");
                if (existingVisual)
                {
                    UnityEngine.Object.DestroyImmediate(existingVisual.gameObject);
                }
                else
                {
                    // First integration replaces only the original scene-authored mannequin parts.
                    for (int i = preview.transform.childCount - 1; i >= 0; i--)
                        UnityEngine.Object.DestroyImmediate(preview.transform.GetChild(i).gameObject);
                }

                var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (!instance) throw new InvalidOperationException("Could not place the character prefab in the selection scene.");
                instance.name = "CharacterVisual";
                instance.transform.SetParent(preview.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                var previewController = FindComponentInScene<CharacterPreviewController>(scene);
                if (previewController)
                {
                    var serialized = new SerializedObject(previewController);
                    serialized.FindProperty("outfitRenderers").arraySize = 0;
                    serialized.FindProperty("hairRenderers").arraySize = 0;
                    serialized.FindProperty("skinRenderers").arraySize = 0;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unity did not save the character preview scene.");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component) return component;
            }
            return null;
        }

        private static GameObject FindInScene(Scene scene, string objectName)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == objectName) return root;
                var transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (var transform in transforms)
                    if (transform.name == objectName) return transform.gameObject;
            }
            return null;
        }

        private static AnimationClip LoadClip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(clip => clip && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name)) throw new InvalidOperationException("Invalid Unity asset folder path: " + path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
