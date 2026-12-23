#if UNITY_EDITOR
using Artigo33;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Artigo33Editor
{
    [CustomEditor(typeof(A33ManualArmPose))]
    public sealed class A33ArmPoseWorkbenchInspector : Editor
    {
        const string PrefabPath = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";
        const string IdlePath = "Assets/Artigo33/Characters/Animations/Avatar/Stand--Idle.anim.fbx";
        const string WalkPath = "Assets/Artigo33/Characters/Animations/Avatar/Locomotion--Walk_N.anim.fbx";
        const string RunPath = "Assets/Artigo33/Characters/Animations/Avatar/Locomotion--Run_N.anim.fbx";
        static AnimationClip previewClip;
        static float normalizedTime;
        static bool previewing;
        static bool playing;
        static double lastTick;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("Offsets aditivos aplicados depois do Animator/MxM e do BodyAnimation. Os seis valores começam em zero. O mesmo prefab é instanciado para o jogador local e para jogadores remotos.", MessageType.Info);
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            if (Application.isPlaying && previewing) StopPreview();
            if (!Application.isPlaying)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Prévia de animação", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Idle")) StartPreview(IdlePath, "Idle");
                    if (GUILayout.Button("Walk")) StartPreview(WalkPath, "Walk_N");
                    if (GUILayout.Button("Run")) StartPreview(RunPath, "Run_N");
                    if (GUILayout.Button("Parar")) StopPreview();
                }
                if (previewing)
                {
                    if (GUILayout.Button(playing ? "Pausar prévia" : "Reproduzir prévia"))
                    {
                        playing = !playing;
                        lastTick = EditorApplication.timeSinceStartup;
                    }
                    normalizedTime = EditorGUILayout.Slider("Tempo da animação", normalizedTime, 0f, 1f);
                    Sample();
                }
                EditorGUILayout.HelpBox("No Play Mode, ajuste a instância real e observe Idle/Walk/Run movendo o personagem. Fora do Play Mode, os botões amostram os clipes existentes.", MessageType.None);
            }
            if (Application.isPlaying && GUILayout.Button("Salvar ajustes no Prefab"))
                SaveRuntimePoseToPrefab((A33ManualArmPose)target);
        }

        static void SaveRuntimePoseToPrefab(A33ManualArmPose source)
        {
            if (!source) return;
            var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var destination = contents.GetComponent<A33ManualArmPose>();
                if (!destination)
                {
                    Debug.LogError("O prefab de gameplay não contém A33ManualArmPose.");
                    return;
                }
                destination.CorrectionsEnabled = source.CorrectionsEnabled;
                destination.LeftShoulder = source.LeftShoulder;
                destination.LeftUpperArm = source.LeftUpperArm;
                destination.LeftForearm = source.LeftForearm;
                destination.RightShoulder = source.RightShoulder;
                destination.RightUpperArm = source.RightUpperArm;
                destination.RightForearm = source.RightForearm;
                EditorUtility.SetDirty(destination);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                Debug.Log("A33ManualArmPose: ajustes salvos no prefab compartilhado. As instâncias locais e remotas em runtime receberam os valores durante a edição.");
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        static void StartPreview(string path, string nameHint)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var item in clips)
                if (item is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    previewClip = clip;
                    break;
                }
            if (!previewClip) { Debug.LogError($"Clipo de prévia não encontrado: {path}"); return; }
            previewing = true;
            playing = true;
            normalizedTime = nameHint == "Idle" ? 0f : 0.2f;
            lastTick = EditorApplication.timeSinceStartup;
            EditorApplication.update -= TickPreview;
            EditorApplication.update += TickPreview;
            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            Sample();
        }

        static void TickPreview()
        {
            if (!previewing || !playing || !previewClip) return;
            var now = EditorApplication.timeSinceStartup;
            normalizedTime = Mathf.Repeat(normalizedTime + (float)(now - lastTick) / Mathf.Max(0.01f, previewClip.length), 1f);
            lastTick = now;
            Sample();
        }

        static void Sample()
        {
            var pose = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<A33ManualArmPose>() : null;
            if (!pose || !previewClip) return;
            var root = pose.transform.root.gameObject;
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(root, previewClip, normalizedTime * previewClip.length);
            AnimationMode.EndSampling();
            pose.ApplyPoseNow();
            SceneView.RepaintAll();
        }

        static void StopPreview()
        {
            previewing = false;
            playing = false;
            EditorApplication.update -= TickPreview;
            previewClip = null;
            if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
            SceneView.RepaintAll();
        }

        [MenuItem("ARTIGO33/Personagem/Ajustar postura dos braços")]
        public static void OpenGameplayCharacter()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) { Debug.LogError($"Prefab de gameplay não encontrado: {PrefabPath}"); return; }
            if (!prefab.GetComponent<A33ManualArmPose>())
            {
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    Undo.AddComponent<A33ManualArmPose>(contents);
                    PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                AssetDatabase.ImportAsset(PrefabPath);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }

            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            AssetDatabase.OpenAsset(prefab);
            EditorApplication.delayCall += FrameCharacter;
        }

        static void FrameCharacter()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || stage.assetPath != PrefabPath) return;
            var root = stage.prefabContentsRoot;
            Selection.activeGameObject = root;
            var view = SceneView.lastActiveSceneView;
            if (!view) return;
            var renderer = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var center = renderer ? renderer.bounds.center : root.transform.position + Vector3.up;
            view.pivot = center;
            view.rotation = Quaternion.Euler(0f, 180f, 0f);
            view.size = 2.2f;
            view.orthographic = false;
            view.sceneLighting = true;
            view.showGrid = false;
            view.Repaint();
            EditorApplication.delayCall += () =>
            {
                if (stage != PrefabStageUtility.GetCurrentPrefabStage()) return;
                Selection.activeGameObject = stage.prefabContentsRoot;
                SceneView.lastActiveSceneView?.Repaint();
            };
        }
    }
}
#endif
