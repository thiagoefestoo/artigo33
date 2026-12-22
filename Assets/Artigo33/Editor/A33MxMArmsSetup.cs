#if UNITY_EDITOR
using System;
using System.IO;
using MxM;
using UnityEditor;
using UnityEngine;

namespace Artigo33.EditorTools
{
    /// <summary>Sets MxM to lower-body visual locomotion, leaving ARTIGO33's arm cycles in Mecanim.</summary>
    [InitializeOnLoad]
    public static class A33MxMArmsSetup
    {
        const string MaskPath = "Assets/Artigo33/Characters/MotionMatching/Generated/A33MxMLocomotion.mask";
        const string PrefabPath = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";

        static A33MxMArmsSetup()
        {
            EditorApplication.delayCall += ConsumeLocalRequest;
        }

        static void ConsumeLocalRequest()
        {
            string request = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Library/A33MxMArmsSetup.request");
            if (!File.Exists(request)) return;
            File.Delete(request);
            Apply();
        }

        [MenuItem("ARTIGO33/Motion Matching/Apply ARTIGO33 lower-body layer mask")]
        public static void Apply()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (!mask)
            {
                mask = new AvatarMask { name = "A33MxMLocomotion" };
                AssetDatabase.CreateAsset(mask, MaskPath);
            }

            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, true);
            EditorUtility.SetDirty(mask);

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var mxm = root.GetComponentInChildren<MxMAnimator>(true);
                if (!mxm) throw new InvalidOperationException("MxMAnimator not found on A33CharacterVisual.");
                var serialized = new SerializedObject(mxm);
                var maskProperty = serialized.FindProperty("m_animatorControllerMask");
                if (maskProperty == null) throw new InvalidOperationException("MxM Animator layer mask property is missing.");
                maskProperty.objectReferenceValue = mask;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[A33MxM] MxM now drives torso/legs only; ARTIGO33 Animator retains arms and head.");
        }
    }
}
#endif
