using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Artigo33.Tests.Smartphone
{
    /// <summary>Builds an isolated Humanoid-retargeting test from copies/assets in this folder.</summary>
    public static class SmartphoneRetargetTestBuilder
    {
        const string Root = "Assets/Artigo33/Tests/Smartphone";
        const string CopyPath = Root + "/SourceAnimation/TextingWhileStanding_HumanoidTest.fbx";
        const string CharacterPath = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";
        const string SourceControllerPath = "Assets/Artigo33/Resources/A33Locomotion78.controller";
        const string FullBodyControllerPath = Root + "/TextingWhileStanding_FullBodyTest.controller";
        const string HumanoidMaskedControllerPath = Root + "/A33Locomotion78_SmartphoneHumanoidMaskTest.controller";
        const string TransformMaskedControllerPath = Root + "/A33Locomotion78_SmartphoneTransformMaskTest.controller";
        const string HumanoidMaskPath = Root + "/Smartphone_UpperBody_HumanoidBodyParts_Test.mask";
        const string TransformMaskPath = Root + "/Smartphone_UpperBody_TransformPaths_Test.mask";
        const string ScenePath = Root + "/SmartphoneRetargetTest.unity";
        const string ReportPath = Root + "/HumanoidRetargetTestReport.txt";

        [MenuItem("ARTIGO33/Tests/Smartphone/Configurar cópia Humanoid e montar teste")]
        public static void ConfigureCopyAndBuild()
        {
            if (!File.Exists(CopyPath))
            {
                EditorUtility.DisplayDialog("Teste de retargeting", $"Cópia FBX ausente:\n{CopyPath}", "OK");
                return;
            }

            var importer = AssetImporter.GetAtPath(CopyPath) as ModelImporter;
            if (!importer)
            {
                EditorUtility.DisplayDialog("Teste de retargeting", "O Unity ainda não reconheceu a cópia como ModelImporter. Aguarde a importação e tente novamente.", "OK");
                return;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            EditorApplication.delayCall += ValidateAndBuild;
        }

        [MenuItem("ARTIGO33/Tests/Smartphone/Abrir cena do teste")]
        public static void OpenTestScene()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Teste de retargeting", "A cena ainda não foi gerada. Execute primeiro ‘Configurar cópia Humanoid e montar teste’. ", "OK");
                return;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void ValidateAndBuild()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ValidateAndBuild;
                return;
            }

            var report = new StringBuilder();
            report.AppendLine("ARTIGO33 — Smartphone Humanoid Retarget Test");
            report.AppendLine($"Unity Editor: {Application.unityVersion}");
            report.AppendLine($"Test FBX: {CopyPath}");
            report.AppendLine("Original FBX was not modified.");

            var importer = AssetImporter.GetAtPath(CopyPath) as ModelImporter;
            if (!importer)
            {
                report.AppendLine("RESULT: test copy ModelImporter unavailable after reimport.");
                SaveReport(report);
                return;
            }

            var imported = AssetDatabase.LoadAllAssetsAtPath(CopyPath);
            var sourceAvatar = imported.OfType<Avatar>().FirstOrDefault(a => a && a.isValid && a.isHuman);
            var clips = imported.OfType<AnimationClip>().Where(c => c && c.length > 0f).ToArray();
            var clip = clips.FirstOrDefault(c => c.name.IndexOf("Texting", StringComparison.OrdinalIgnoreCase) >= 0)
                       ?? clips.FirstOrDefault();

            report.AppendLine($"Importer type: {importer.animationType}");
            report.AppendLine($"Avatar setup: {importer.avatarSetup}");
            report.AppendLine($"Avatar generated: {(sourceAvatar ? sourceAvatar.name : "none")}");
            report.AppendLine($"Avatar IsValid: {(sourceAvatar && sourceAvatar.isValid)}");
            report.AppendLine($"Avatar IsHuman: {(sourceAvatar && sourceAvatar.isHuman)}");
            report.AppendLine("Importer warnings/errors: check the Unity Console and the copied FBX Rig Inspector; ModelImporter exposes the generated HumanDescription here, but no public rig-diagnostic string was read.");
            report.AppendLine("Imported clips:");
            foreach (var candidate in clips)
                report.AppendLine($"- {candidate.name}; length={candidate.length:F3}s; frameRate={candidate.frameRate:F2}");

            var humanBones = importer.humanDescription.human ?? Array.Empty<HumanBone>();
            report.AppendLine($"Mapped human bones in test Avatar: {humanBones.Length}");
            var mappedNames = humanBones.Select(b => b.humanName).ToHashSet(StringComparer.Ordinal);
            foreach (var required in new[] { "Hips", "Spine", "Chest", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightUpperArm", "RightLowerArm", "RightHand" })
                report.AppendLine($"Human bone {required}: {(mappedNames.Contains(required) ? "mapped" : "not mapped")}");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            Avatar targetAvatar = null;
            if (prefab)
            {
                var contents = PrefabUtility.LoadPrefabContents(CharacterPath);
                try
                {
                    var targetAnimator = contents.GetComponentInChildren<Animator>(true);
                    if (targetAnimator) targetAvatar = targetAnimator.avatar;
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }
            report.AppendLine($"ARTIGO33 Avatar: {(targetAvatar ? targetAvatar.name : "none")}");
            report.AppendLine($"ARTIGO33 Avatar IsValid: {(targetAvatar && targetAvatar.isValid)}");
            report.AppendLine($"ARTIGO33 Avatar IsHuman: {(targetAvatar && targetAvatar.isHuman)}");

            if (clip)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                report.AppendLine($"Unity imported float-curve bindings: {bindings.Length}");
                report.AppendLine("Imported binding paths:");
                foreach (var path in bindings.Select(b => b.path).Distinct().OrderBy(p => p, StringComparer.Ordinal))
                    report.AppendLine("- " + (string.IsNullOrEmpty(path) ? "<Avatar/root>" : path));
            }

            bool valid = sourceAvatar && sourceAvatar.isValid && sourceAvatar.isHuman && clip &&
                         targetAvatar && targetAvatar.isValid && targetAvatar.isHuman;
            if (!valid)
            {
                report.AppendLine("RESULT: stopped before building the scene because a valid source Humanoid Avatar, clip, or ARTIGO33 Humanoid Avatar is missing.");
                SaveReport(report);
                Debug.LogError("Smartphone retarget test stopped. Read HumanoidRetargetTestReport.txt for importer evidence.");
                EditorUtility.DisplayDialog("Retargeting não validado", "O teste foi interrompido com segurança: o Avatar Humanoid de origem, o clip ou o Avatar ARTIGO33 não passou na validação. Consulte HumanoidRetargetTestReport.txt.", "OK");
                return;
            }

            if (new[] { FullBodyControllerPath, HumanoidMaskedControllerPath, TransformMaskedControllerPath,
                        HumanoidMaskPath, TransformMaskPath, ScenePath }.Any(File.Exists))
            {
                report.AppendLine("RESULT: build skipped; one or more test outputs already exist. Existing files were not overwritten.");
                SaveReport(report);
                EditorUtility.DisplayDialog("Arquivos de teste existentes", "Há saídas do teste no diretório. Nenhum arquivo foi sobrescrito. Revise a pasta Smartphone antes de executar novamente.", "OK");
                return;
            }

            if (!prefab || !AssetDatabase.LoadAssetAtPath<AnimatorController>(SourceControllerPath))
            {
                report.AppendLine("RESULT: build skipped; character prefab or A33Locomotion78 was not found.");
                SaveReport(report);
                return;
            }

            var humanoidMask = CreateHumanoidBodyPartsMask();
            AssetDatabase.CreateAsset(humanoidMask, HumanoidMaskPath);
            var transformMask = CreateTransformMask();
            AssetDatabase.CreateAsset(transformMask, TransformMaskPath);
            var fullBody = CreateSingleClipController(FullBodyControllerPath, clip);
            if (!AssetDatabase.CopyAsset(SourceControllerPath, HumanoidMaskedControllerPath) ||
                !AssetDatabase.CopyAsset(SourceControllerPath, TransformMaskedControllerPath))
            {
                report.AppendLine("RESULT: failed to copy A33Locomotion78 into the test folder; original controller remains untouched.");
                SaveReport(report);
                return;
            }

            var humanoidMasked = AssetDatabase.LoadAssetAtPath<AnimatorController>(HumanoidMaskedControllerPath);
            var transformMasked = AssetDatabase.LoadAssetAtPath<AnimatorController>(TransformMaskedControllerPath);
            AddMaskedPoseLayer(humanoidMasked, humanoidMask, clip, "Smartphone_HumanoidMask_Test");
            AddMaskedPoseLayer(transformMasked, transformMask, clip, "Smartphone_TransformMask_Test");
            AssetDatabase.SaveAssets();

            BuildScene(prefab, targetAvatar, fullBody, humanoidMasked, transformMasked);
            report.AppendLine("RESULT: test scene, isolated controllers, and two alternative Avatar Masks created.");
            report.AppendLine("Full-body instance has Apply Root Motion enabled for observation.");
            report.AppendLine("The other instances use test-only copies of A33Locomotion78, one with Humanoid body-part masking and one with a transform-path mask beginning at the mapped Spine bone.");
            report.AppendLine("The transform-path mask excludes the Hips branch and its leg descendants; the Humanoid Body part may include the pelvis and is retained as a comparison case.");
            SaveReport(report);
            EditorUtility.DisplayDialog("Teste preparado", "A cena SmartphoneRetargetTest foi criada e aberta. Ela compara reprodução full-body, máscara Humanoid e máscara por caminho de Transform. As instâncias usam o Avatar original do personagem.", "OK");
        }

        static AvatarMask CreateHumanoidBodyPartsMask()
        {
            var mask = new AvatarMask { name = "Smartphone_UpperBody_HumanoidBodyParts_Test" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
            return mask;
        }

        static AvatarMask CreateTransformMask()
        {
            var contents = PrefabUtility.LoadPrefabContents(CharacterPath);
            try
            {
                var animator = contents.GetComponentInChildren<Animator>(true);
                var spine = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
                if (!spine) throw new InvalidOperationException("Não foi possível localizar o osso Humanoid Spine para a máscara de teste.");
                var mask = new AvatarMask { name = "Smartphone_UpperBody_TransformPaths_Test" };
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                    mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                mask.AddTransformPath(spine, true);
                return mask;
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static AnimatorController CreateSingleClipController(string path, AnimationClip clip)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var layer = controller.layers[0];
            var state = layer.stateMachine.AddState("Texting While Standing");
            state.motion = clip;
            layer.stateMachine.defaultState = state;
            controller.layers = new[] { layer };
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static void AddMaskedPoseLayer(AnimatorController controller, AvatarMask mask, AnimationClip clip, string layerName)
        {
            controller.AddLayer(layerName);
            var layers = controller.layers;
            int index = layers.Length - 1;
            var layer = layers[index];
            layer.avatarMask = mask;
            layer.defaultWeight = 1f;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var state = layer.stateMachine.AddState("Texting While Standing");
            state.motion = clip;
            layer.stateMachine.defaultState = state;
            layers[index] = layer;
            controller.layers = layers;
            EditorUtility.SetDirty(controller);
        }

        static void BuildScene(GameObject prefab, Avatar avatar, AnimatorController fullBody,
            AnimatorController humanoidMasked, AnimatorController transformMasked)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Test floor";
            floor.transform.position = new Vector3(0f, -0.03f, 0f);
            floor.transform.localScale = new Vector3(1.2f, 1f, 1.2f);

            var left = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            var middle = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            var right = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            left.name = "Retarget_FullBody_RootMotion";
            middle.name = "Retarget_HumanoidBodyPartMask";
            right.name = "Retarget_TransformPathMask";
            left.transform.position = new Vector3(-2.3f, 0f, 0f);
            middle.transform.position = Vector3.zero;
            right.transform.position = new Vector3(2.3f, 0f, 0f);
            ConfigureAnimator(left, avatar, fullBody, true);
            ConfigureAnimator(middle, avatar, humanoidMasked, false);
            ConfigureAnimator(right, avatar, transformMasked, false);

            var lightObject = new GameObject("Key light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            var cameraObject = new GameObject("Retarget test camera", typeof(Camera), typeof(SmartphoneTestCamera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            cameraObject.GetComponent<SmartphoneTestCamera>().Configure(Vector3.up, 9.5f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        static void ConfigureAnimator(GameObject character, Avatar avatar, RuntimeAnimatorController controller, bool rootMotion)
        {
            var animator = character.GetComponentInChildren<Animator>(true);
            if (!animator) throw new InvalidOperationException($"Animator ausente em {character.name}.");
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = rootMotion;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        static void SaveReport(StringBuilder report)
        {
            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();
            Debug.Log($"Smartphone retarget report saved: {ReportPath}\n{report}");
        }
    }
}
