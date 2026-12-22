#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using MotionMatching.Gameplay;
using MotionMatching.Tools;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Artigo33.EditorTools
{
    /// <summary>Rebuilds a reversible QA locomotion database from ARTIGO33-owned Humanoid clips.</summary>
    public static class A33MotionMatchingSetup
    {
        const string Root = "Assets/Artigo33/Characters/MotionMatching/Generated";
        const string VisualPrefab = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";
        static readonly string[] ClipPaths =
        {
            "Assets/Artigo33/Characters/Animations/Avatar/Stand--Idle.anim.fbx",
            "Assets/Artigo33/Characters/Animations/Avatar/Locomotion--Walk_N.anim.fbx",
            "Assets/Artigo33/Characters/Animations/Avatar/Locomotion--Run_N.anim.fbx",
            "Assets/Artigo33/Characters/Animations/Avatar/Locomotion--Run_S.anim.fbx"
        };
        static readonly float[] TrajectoryTimes = { -0.3f, -0.15f, 0f, 0.15f, 0.3f, 0.5f };

        [MenuItem("ARTIGO33/Movimento/Motion Matching/Gerar dataset QA e preparar fallback")]
        public static void Generate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Motion Matching", "Pare o Play Mode antes de gerar o dataset.", "OK");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPrefab);
            if (!prefab) throw new InvalidOperationException("Prefab visual oficial não encontrado: " + VisualPrefab);
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();

            var clips = LoadClips();
            if (clips.Count < 3) throw new InvalidOperationException("Não encontrei os clipes Humanoid esperados; nenhum asset foi configurado.");

            GameObject rig = null;
            PreparingDataPlayableGraph graph = null;
            Vector3 originalPosition = Vector3.zero;
            Quaternion originalRotation = Quaternion.identity;
            try
            {
                rig = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                var animator = rig ? rig.GetComponentInChildren<Animator>(true) : null;
                if (!animator || !animator.avatar || !animator.avatar.isHuman)
                    throw new InvalidOperationException("A33CharacterVisual não fornece Animator/Avatar Humanoid válido.");

                originalPosition = animator.transform.position;
                originalRotation = animator.transform.rotation;
                var bones = BuildBoneProfiles(animator);
                if (bones.Count < 10) throw new InvalidOperationException("O Avatar atual expôs poucos ossos para preparar poses.");

                graph = new PreparingDataPlayableGraph();
                graph.Initialize(animator.gameObject);
                var motionData = new List<MotionMatchingData>();
                foreach (var clip in clips)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("ARTIGO33 Motion Matching", "Amostrando " + clip.name, motionData.Count / (float)clips.Count))
                        throw new OperationCanceledException("Geração cancelada; assets anteriores foram mantidos.");
                    var data = MotionDataCalculator.CalculateNormalData(animator.gameObject, graph, clip,
                        bones.ToArray(), 20, clip.isLooping, animator.transform,
                        new List<float>(TrajectoryTimes), true, true);
                    data.name = clip.name + "_A33MotionMatching";
                    string path = AssetDatabase.GenerateUniqueAssetPath(Root + "/" + data.name + ".asset");
                    AssetDatabase.CreateAsset(data, path);
                    motionData.Add(data);
                    graph.ClearMainMixerInput();
                }
                animator.transform.SetPositionAndRotation(originalPosition, originalRotation);
                AssetDatabase.SaveAssets();

                var sections = ScriptableObject.CreateInstance<SectionsDependencies>();
                sections.name = "A33MotionMatchingSections";
                string sectionsPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/A33MotionMatchingSections.asset");
                AssetDatabase.CreateAsset(sections, sectionsPath);

                var group = ScriptableObject.CreateInstance<NativeMotionGroup>();
                group.name = "A33LocomotionMotionGroup";
                group.SectionsDependencies = sections;
                group.AnimationData = motionData;
                string groupPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/A33LocomotionMotionGroup.asset");
                AssetDatabase.CreateAsset(group, groupPath);
                group.UpdateFromAnimationData();
                EditorUtility.SetDirty(group);

                var controller = ScriptableObject.CreateInstance<MotionMatchingAnimator_SO>();
                controller.name = "A33MotionMatchingAnimator";
                string controllerPath = AssetDatabase.GenerateUniqueAssetPath(Root + "/A33MotionMatchingAnimator.asset");
                AssetDatabase.CreateAsset(controller, controllerPath);
                var layer = controller.AddLayer("Locomotion", null);
                layer.Index = 0;
                layer.States = new List<State_SO>();
                layer.Portals = new List<PortalToState>();
                var state = layer.AddState<MotionMatchingState_SO>();
                state.Name = "A33Locomotion";
                state.MotionData = group;
                state.TrajectoryCorrection = false;
                state.Features = new MotionMatchingStateFeatures
                {
                    updateInterval = 0.12f,
                    blendTime = 0.18f,
                    maxClipDeltaTime = 0.12f,
                    maxBlendedClipCount = 4,
                    minWeightToAchive = 0.05f
                };
                layer.SetStartState(state);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();

                ConfigureVisualPrefab(controller);
                Debug.Log($"ARTIGO33 Motion Matching QA data prepared: {motionData.Count} Humanoid clips, {bones.Count} sampled bones. Legacy locomotion remains the default.");
                EditorUtility.DisplayDialog("Motion Matching", "Dataset QA gerado e componentes preparados. A opção Motion Matching continua desativada por padrão; compare em um prefab/Play Mode isolado antes de ativá-la.", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (graph != null && graph.IsValid()) graph.Destroy();
                if (rig) UnityEngine.Object.DestroyImmediate(rig);
            }
        }

        static List<AnimationClip> LoadClips()
        {
            var result = new List<AnimationClip>();
            foreach (var path in ClipPaths)
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath(path);
                AnimationClip clip = null;
                foreach (var asset in assets)
                {
                    var candidate = asset as AnimationClip;
                    if (candidate && !candidate.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    { clip = candidate; break; }
                }
                if (!clip) Debug.LogWarning("Clip Humanoid ausente: " + path);
                else result.Add(clip);
            }
            return result;
        }

        static List<BonCalculationSettingsProfile> BuildBoneProfiles(Animator animator)
        {
            var result = new List<BonCalculationSettingsProfile>();
            var visited = new HashSet<Transform>();
            for (int index = (int)HumanBodyBones.Hips; index < (int)HumanBodyBones.LastBone; index++)
            {
                var bone = (HumanBodyBones)index;
                var transform = animator.GetBoneTransform(bone);
                if (!transform || transform == animator.transform || !visited.Add(transform)) continue;
                result.Add(new BonCalculationSettingsProfile(BoneVelocityCalculationType.GlobalToLocal, transform));
            }
            return result;
        }

        static void ConfigureVisualPrefab(MotionMatchingAnimator_SO controller)
        {
            var root = PrefabUtility.LoadPrefabContents(VisualPrefab);
            try
            {
                var animator = root.GetComponentInChildren<Animator>(true);
                if (!animator) throw new InvalidOperationException("Animator não encontrado ao preparar o prefab.");
                var trajectory = animator.GetComponent<TrajectoryMaker>() ?? animator.gameObject.AddComponent<TrajectoryMaker>();
                var rootOverride = animator.GetComponent<A33MotionMatchingRootMotionOverride>() ?? animator.gameObject.AddComponent<A33MotionMatchingRootMotionOverride>();
                var mm = animator.GetComponent<MotionMatchingComponent>() ?? animator.gameObject.AddComponent<MotionMatchingComponent>();
                var bridge = animator.GetComponent<A33MotionMatchingBridge>() ?? animator.gameObject.AddComponent<A33MotionMatchingBridge>();

                var serializedMM = new SerializedObject(mm);
                serializedMM.FindProperty("initializeOnAwake").boolValue = false;
                serializedMM.FindProperty("trajectoryCreatorOwner").objectReferenceValue = animator.gameObject;
                serializedMM.FindProperty("rootMotionOverrideGameObject").objectReferenceValue = animator.gameObject;
                serializedMM.FindProperty("mecanimAnimator").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Artigo33/Resources/A33Locomotion78_SmartphoneTransformMaskTest.controller") ??
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Artigo33/Resources/A33Locomotion78.controller");
                serializedMM.ApplyModifiedPropertiesWithoutUndo();
                mm.motionMatchingController = controller;
                mm.enabled = true; // dormant until the bridge's Inspector flag is selected

                var serializedBridge = new SerializedObject(bridge);
                serializedBridge.FindProperty("useMotionMatching").boolValue = false;
                serializedBridge.FindProperty("motionMatching").objectReferenceValue = mm;
                serializedBridge.FindProperty("trajectoryMaker").objectReferenceValue = trajectory;
                serializedBridge.FindProperty("locomotionMaxSpeed").floatValue = 5f;
                serializedBridge.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(animator.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, VisualPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
