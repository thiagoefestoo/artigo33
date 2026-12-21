#if UNITY_EDITOR
using Artigo33;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Artigo33Editor
{
    /// <summary>Applies the shared theme to existing serialized authentication scenes without rebuilding their layout.</summary>
    public static class ApplyArtigo33UiTheme
    {
        private const string LoginPath = "Assets/Artigo33/Scenes/LoginScene.unity";
        private const string SelectionPath = "Assets/Artigo33/Scenes/CharacterSelectionScene.unity";
        private const string CreationPath = "Assets/Artigo33/Scenes/CharacterCreationScene.unity";

        [MenuItem("ARTIGO33/UI/Sync Approved Theme to Auth Scenes %#u")]
        public static void SyncAuthScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Pare o Play Mode antes de sincronizar o tema visual.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Apply(LoginPath, static root =>
            {
                root.GetComponentInChildren<LoginSceneView>(true)?.ApplyTheme();
                EnsureAuthCamera(root.transform.root.gameObject);
            });
            Apply(SelectionPath, static root => root.GetComponentInChildren<CharacterSelectionSceneView>(true)?.ApplyTheme());
            ApplyCamera(CreationPath);
            EditorSceneManager.OpenScene(LoginPath, OpenSceneMode.Single);
            Debug.Log("ARTIGO33 approved visual theme synchronized to LoginScene and CharacterSelectionScene.");
        }

        private static void Apply(string path, System.Action<GameObject> apply)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool found = false;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<LoginSceneView>(true) == null &&
                    root.GetComponentInChildren<CharacterSelectionSceneView>(true) == null) continue;
                apply(root);
                found = true;
            }

            if (!found) throw new System.InvalidOperationException($"Theme view was not found in {path}.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.IO.IOException($"Could not save the themed scene {path}.");
        }

        private static void EnsureAuthCamera(GameObject root)
        {
            foreach (var sceneRoot in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (sceneRoot.GetComponentInChildren<Camera>(true)) return;
            var cameraObject = new GameObject("Authentication Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Artigo33UiTheme.Background;
            camera.orthographic = true;
        }

        private static void ApplyCamera(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.GetComponentInChildren<Camera>(true))
                {
                    EditorSceneManager.OpenScene(LoginPath, OpenSceneMode.Single);
                    return;
                }
            }

            EnsureAuthCamera(roots.Length == 0 ? null : roots[0]);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.IO.IOException($"Could not save the authentication camera to {path}.");
        }
    }
}
#endif
