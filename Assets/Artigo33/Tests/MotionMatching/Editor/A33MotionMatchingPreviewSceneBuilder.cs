#if UNITY_EDITOR
using Artigo33.Tests.MotionMatching;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Artigo33.EditorTools
{
    public static class A33MotionMatchingPreviewSceneBuilder
    {
        const string ScenePath = "Assets/Artigo33/Tests/MotionMatching/A33MotionMatchingPreview.unity";
        const string PrefabPath = "Assets/Artigo33/Characters/Prefabs/A33CharacterVisual.prefab";

        [MenuItem("ARTIGO33/Movimento/Motion Matching/Criar cena isolada de comparação")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Motion Matching", "Pare o Play Mode antes de gerar a cena.", "OK");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) throw new System.InvalidOperationException("Prefab visual ausente: " + PrefabPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "A33MotionMatchingPreview";
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Preview Ground (test only)";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Collision Wall (test only)";
            wall.transform.SetPositionAndRotation(new Vector3(0f, 1f, 6f), Quaternion.identity);
            wall.transform.localScale = new Vector3(12f, 2f, 0.4f);

            var lightObject = new GameObject("Preview Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 250f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<PlayerCameraController>();
            cameraObject.transform.position = new Vector3(-1.5f, 2.5f, -4.8f);
            cameraObject.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

            var legacy = CreatePlayer(prefab, "Original ARTIGO33", new Vector3(-1.5f, 0f, 0f), false);
            var mm = CreatePlayer(prefab, "Motion Matching", new Vector3(1.5f, 0f, 0f), true);
            var mmBridge = mm.root.GetComponentInChildren<A33MotionMatchingBridge>(true);
            var harnessObject = new GameObject("Motion Matching Preview Controls");
            var harness = harnessObject.AddComponent<A33MotionMatchingPreviewHarness>();
            harness.Configure(cameraObject.GetComponent<PlayerCameraController>(), legacy.controller, mm.controller,
                legacy.renderers, mm.renderers, mmBridge);

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            foreach (var buildScene in buildScenes)
                if (buildScene.path == ScenePath)
                    throw new System.InvalidOperationException("A cena de comparação não pode ser incluída nas cenas de build oficial.");

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new System.InvalidOperationException("Falha ao salvar a cena de comparação.");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Motion Matching", "Cena salva fora das Build Settings. Agora abra Assets/Artigo33/Tests/MotionMatching/A33MotionMatchingPreview.unity e use Play.", "OK");
        }

        public static void OpenPreviewSceneAndPlay()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static (GameObject root, PlayerController controller, Renderer[] renderers) CreatePlayer(
            GameObject prefab, string name, Vector3 position, bool motionMatching)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            var motor = root.AddComponent<CharacterController>();
            motor.height = 1.78f;
            motor.radius = 0.3f;
            motor.center = new Vector3(0f, 0.89f, 0f);
            motor.stepOffset = 0.3f;
            motor.slopeLimit = 50f;
            var controller = root.AddComponent<PlayerController>();
            var visual = PrefabUtility.InstantiatePrefab(prefab, root.transform) as GameObject;
            if (!visual) throw new System.InvalidOperationException("Falha ao instanciar A33CharacterVisual.");
            visual.name = "A33CharacterVisual";
            var bridge = visual.GetComponentInChildren<A33MotionMatchingBridge>(true);
            if (!bridge) throw new System.InvalidOperationException("Bridge Motion Matching não está no prefab.");
            var serializedBridge = new SerializedObject(bridge);
            serializedBridge.FindProperty("useMotionMatching").boolValue = motionMatching;
            serializedBridge.ApplyModifiedPropertiesWithoutUndo();
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            return (root, controller, renderers);
        }
    }
}
#endif
