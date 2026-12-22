#if UNITY_EDITOR
using System;
using System.Linq;
using MxM;
using UnityEditor;
using UnityEngine;

namespace Artigo33.EditorTools
{
    /// <summary>Explicit, reversible setup for the MxM QA candidate on the existing visual rig.</summary>
    public static class A33MxMSetup
    {
        const string PrefabPath = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";
        const string DataPath = "Assets/Plugins/MotionMatching/Demo/Data/MotionMatching/MocapAnimData.asset";
        const string MaskPath = "Assets/Artigo33/Characters/MotionMatching/Generated/A33MxMUpperBody.mask";

        [MenuItem("ARTIGO33/Movimento/Motion Matching/Configurar MxM 2.3.2 no rig atual (QA)")]
        public static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Pare o Play Mode antes de preparar o MxM.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var data = AssetDatabase.LoadAssetAtPath<MxMAnimData>(DataPath);
            if (!prefab || !data || data.Poses == null || data.Poses.Length == 0 ||
                data.Clips == null || data.Clips.Length == 0 || data.PosePredictionTimes == null ||
                data.PosePredictionTimes.Length < 3)
                throw new InvalidOperationException("O prefab ARTIGO33 ou o banco MxM de demonstração não está completo.");

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var animator = root.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.avatar || !animator.avatar.isHuman)
                    throw new InvalidOperationException("O rig visual atual não possui Avatar Humanoid válido.");

                var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
                if (!mask)
                {
                    mask = new AvatarMask { name = "A33MxMUpperBody" };
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, false);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
                    mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
                    AssetDatabase.CreateAsset(mask, MaskPath);
                }

                var mxm = animator.GetComponent<MxMAnimator>() ?? animator.gameObject.AddComponent<MxMAnimator>();
                var trajectory = animator.GetComponent<MxMTrajectoryGenerator>() ?? animator.gameObject.AddComponent<MxMTrajectoryGenerator>();
                var bridge = animator.GetComponent<A33MxMVisualBridge>() ?? animator.gameObject.AddComponent<A33MxMVisualBridge>();

                var mxmSerialized = new SerializedObject(mxm);
                var dataArray = mxmSerialized.FindProperty("m_animData");
                dataArray.arraySize = 1;
                dataArray.GetArrayElementAtIndex(0).objectReferenceValue = data;
                mxmSerialized.FindProperty("m_rootMotionMode").intValue = (int)EMxMRootMotion.Off;
                mxmSerialized.FindProperty("m_angularWarpType").intValue = (int)EAngularErrorWarp.Off;
                mxmSerialized.FindProperty("m_animationRoot").objectReferenceValue = animator.transform;
                mxmSerialized.FindProperty("m_animatorControllerMask").objectReferenceValue = mask;
                mxmSerialized.FindProperty("m_animControllerLayer").intValue = 1;
                mxmSerialized.FindProperty("m_updateInterval").floatValue = 0.033f;
                mxmSerialized.FindProperty("m_maxMixCount").intValue = 4;
                mxmSerialized.FindProperty("m_debugGoal").boolValue = false;
                mxmSerialized.FindProperty("m_debugChosenTrajectory").boolValue = false;
                mxmSerialized.ApplyModifiedPropertiesWithoutUndo();

                var trajectorySerialized = new SerializedObject(trajectory);
                trajectorySerialized.FindProperty("m_customInput").boolValue = true;
                trajectorySerialized.FindProperty("m_maxSpeed").floatValue = 5f;
                trajectorySerialized.FindProperty("m_controlMode").intValue = 0;
                trajectorySerialized.FindProperty("m_trajectoryMode").intValue = 0;
                trajectorySerialized.FindProperty("m_mxmInputProfile").objectReferenceValue = null;
                trajectorySerialized.ApplyModifiedPropertiesWithoutUndo();

                var bridgeSerialized = new SerializedObject(bridge);
                bridgeSerialized.FindProperty("useMotionMatching").boolValue = true;
                bridgeSerialized.FindProperty("maxSpeed").floatValue = 5f;
                bridgeSerialized.FindProperty("motionAnimator").objectReferenceValue = mxm;
                bridgeSerialized.FindProperty("trajectory").objectReferenceValue = trajectory;
                bridgeSerialized.FindProperty("targetAnimator").objectReferenceValue = animator;
                bridgeSerialized.FindProperty("upperBodyControllerMask").objectReferenceValue = mask;
                bridgeSerialized.ApplyModifiedPropertiesWithoutUndo();

                // Only MxM owns the experimental locomotion graph. The original controller
                // remains on the Animator as MxM's masked upper-body layer and full fallback.
                mxm.enabled = false;
                trajectory.enabled = false;
                animator.applyRootMotion = false;
                foreach (var oldDreaw in animator.GetComponents<MotionMatching.Gameplay.MotionMatchingComponent>())
                    oldDreaw.enabled = false;
                foreach (var oldTrajectory in animator.GetComponents<MotionMatching.Gameplay.TrajectoryMaker>())
                    oldTrajectory.enabled = false;

                EditorUtility.SetDirty(animator.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                var names = data.Clips.Where(c => c).Select(c => c.name).Distinct().ToArray();
                Debug.Log($"A33 MxM QA setup prepared. Humanoid clips={names.Length}, poses={data.Poses.Length}, root motion=Off; original controller remains fallback.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
#endif
