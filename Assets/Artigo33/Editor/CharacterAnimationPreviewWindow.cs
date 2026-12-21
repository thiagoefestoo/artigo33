#if UNITY_EDITOR
using Artigo33;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Artigo33Editor
{
    /// <summary>Local Animator preview. Disables the API-backed selection controller while playing.</summary>
    public sealed class CharacterAnimationPreviewWindow : EditorWindow
    {
        private const string SessionPrefix = "Artigo33.AnimationPreview.";
        private const string PreviewActiveKey = SessionPrefix + "Active";
        private const string ScenePathKey = SessionPrefix + "ScenePath";
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static bool hooksRegistered;

        [MenuItem("Artigo33/Characters/Local animation preview")]
        private static void Open()
        {
            GetWindow<CharacterAnimationPreviewWindow>("A33 Animation Preview");
        }

        [InitializeOnLoadMethod]
        private static void RegisterPlayModeHook()
        {
            if (hooksRegistered) return;
            hooksRegistered = true;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += ReadPreviewHotkeys;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Preview local das animações Humanoid", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("O preview local ignora a inicialização de CharacterSelectionSceneController. Nenhuma chamada à API é iniciada.", MessageType.Info);

            if (!EditorApplication.isPlaying)
            {
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUILayout.Button("Iniciar preview isolado")) BeginPreview();
                }
                return;
            }

            var animator = FindPreviewAnimator();
            if (!animator)
                EditorGUILayout.HelpBox("Animator CharacterVisual não encontrado. Abra CharacterSelectionScene antes de iniciar o preview.", MessageType.Error);
            else
            {
                float speed = animator.GetFloat(MoveSpeedHash);
                EditorGUILayout.LabelField("MoveSpeed", speed.ToString("0.00"));
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("1 · Idle (0.00)")) SetSpeed(animator, 0f);
                if (GUILayout.Button("2 · Walk (0.45)")) SetSpeed(animator, 0.45f);
                if (GUILayout.Button("3 · Run (1.00)")) SetSpeed(animator, 1f);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.LabelField("Atalhos: 1 Idle · 2 Walk · 3 Run (com foco no Game View)");
            }

            if (GUILayout.Button("Encerrar preview")) EditorApplication.isPlaying = false;
        }

        private static void BeginPreview()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != "Assets/Artigo33/Scenes/CharacterSelectionScene.unity")
            {
                EditorUtility.DisplayDialog("A33 Animation Preview", "Abra CharacterSelectionScene para iniciar o preview local.", "OK");
                return;
            }

            var animator = FindPreviewAnimator();
            if (!animator || !animator.runtimeAnimatorController || !animator.avatar || !animator.avatar.isHuman)
            {
                Debug.LogError($"ARTIGO33 animation preview setup invalid. Animator={(animator ? animator.name : "missing")}; Controller={(animator && animator.runtimeAnimatorController ? animator.runtimeAnimatorController.name : "missing")}; Avatar={(animator && animator.avatar ? animator.avatar.name : "missing")}; IsHuman={(animator && animator.avatar && animator.avatar.isHuman)}");
                EditorUtility.DisplayDialog("A33 Animation Preview", "CharacterVisual precisa de Animator Controller e Avatar Humanoid válidos. Consulte o Console para identificar a referência ausente.", "OK");
                return;
            }

            SessionState.SetBool(PreviewActiveKey, true);
            SessionState.SetString(ScenePathKey, scene.path);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PreviewActiveKey, false))
            {
                // This runs in the Play Mode copy before its first frame; the Edit Mode scene is untouched.
                var scene = SceneManager.GetSceneByPath(SessionState.GetString(ScenePathKey, string.Empty));
                var selectionController = scene.IsValid() ? FindSelectionController(scene) : null;
                if (selectionController) selectionController.enabled = false;
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(PreviewActiveKey, false);
            SessionState.EraseString(ScenePathKey);
        }

        private static void ReadPreviewHotkeys()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(PreviewActiveKey, false)) return;
            var keyboard = Keyboard.current;
            var animator = FindPreviewAnimator();
            if (keyboard == null || !animator) return;

            if (keyboard.digit1Key.wasPressedThisFrame) SetSpeed(animator, 0f);
            else if (keyboard.digit2Key.wasPressedThisFrame) SetSpeed(animator, 0.45f);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetSpeed(animator, 1f);
        }

        private static void SetSpeed(Animator animator, float value)
        {
            if (!animator || !animator.isActiveAndEnabled || !animator.HasParameterOfType("MoveSpeed", AnimatorControllerParameterType.Float)) return;
            // This is an editor test control, so assign the sample value directly. SetFloat's
            // damped overload converges only while called repeatedly and made one-shot button
            // presses appear not to select Walk/Run.
            animator.SetFloat(MoveSpeedHash, value);
        }

        private static Animator FindPreviewAnimator()
        {
            var visual = GameObject.Find("CharacterVisual");
            return visual ? visual.GetComponentInChildren<Animator>(true) : null;
        }

        private static CharacterSelectionSceneController FindSelectionController(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var controller = root.GetComponentInChildren<CharacterSelectionSceneController>(true);
                if (controller) return controller;
            }
            return null;
        }
    }

    internal static class AnimatorParameterPreviewExtensions
    {
        public static bool HasParameterOfType(this Animator animator, string name, AnimatorControllerParameterType type)
        {
            foreach (var parameter in animator.parameters)
                if (parameter.name == name && parameter.type == type) return true;
            return false;
        }
    }
}
#endif
