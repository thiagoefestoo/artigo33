using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Artigo33.Tests.InventoryEquipment;

namespace Artigo33.Tests.InventoryEquipment.Editor
{
    public static class PhoneInventoryTestBuilder
    {
        const string Root = "Assets/Artigo33/Tests/InventoryEquipment/";
        const string PhoneGuid = "4b658ae02ca4e154f80cea2d74db1ef1";
        const string CharacterGuid = "691708a41642f5f47acb38d0817cf347";
        const string ScreenMaterialGuid = "8adc489959242814c928a2b16f6726b1";
        const string ResourcesRoot = "Assets/Artigo33/Resources/InventoryEquipment";
        const string PhoneControllerPath = "Assets/Artigo33/Resources/A33Locomotion78_SmartphoneTransformMaskTest.controller";

        [MenuItem("ARTIGO33/Inventory/Prepare phone inventory and test scene")]
        public static void Prepare()
        {
            EnsureRuntimeAssets();
            BuildScene();
        }

        static void EnsureRuntimeAssets()
        {
            if (!AssetDatabase.IsValidFolder(ResourcesRoot))
                AssetDatabase.CreateFolder("Assets/Artigo33/Resources", "InventoryEquipment");
            Copy("Assets/Artigo33/Tests/InventoryEquipment/PistolCompactEast.asset", ResourcesRoot + "/PistolCompactEast.asset");
            Copy("Assets/[Free] Phone/phone1k.prefab", ResourcesRoot + "/phone1k.prefab");
            Copy("Assets/[Free] Phone/fbx and materials/Screen1k.mat", ResourcesRoot + "/Screen1k.mat");
            Copy("Assets/Artigo33/Tests/Smartphone/A33Locomotion78_SmartphoneTransformMaskTest.controller", PhoneControllerPath);
            AssetDatabase.Refresh();
        }

        static void Copy(string source, string destination)
        {
            if (AssetDatabase.LoadMainAssetAtPath(destination)) return;
            if (!AssetDatabase.CopyAsset(source, destination))
                throw new System.InvalidOperationException("Could not copy " + source);
        }

        static void BuildScene()
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var stage = new GameObject("Phone Inventory Test");
            var inventory = stage.AddComponent<InventoryController>();
            var equipment = stage.AddComponent<EquipmentController>();
            var test = stage.AddComponent<PhoneInventoryTest>();
            var prefab = Load<GameObject>(CharacterGuid);
            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var rig = character.GetComponentInChildren<Animator>(true);
            rig.applyRootMotion = false;
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PhoneControllerPath);
            rig.runtimeAnimatorController = controller;
            character.transform.SetParent(stage.transform, false);
            var motor = stage.AddComponent<CharacterController>();
            motor.height = 1.8f;
            motor.center = Vector3.up * .9f;
            motor.radius = .28f;
            var movement = stage.AddComponent<PlayerController>();
            var phone = Load<GameObject>(PhoneGuid);
            var screen = Load<Material>(ScreenMaterialGuid);
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.14f);
            camera.nearClipPlane = 0.025f;
            camera.fieldOfView = 48f;
            var cameraController=cameraObject.AddComponent<PlayerCameraController>();
            movement.BindLocalCamera(camera.transform);
            cameraController.BindLocalPlayer(stage.transform,true);
            var lightObject = new GameObject("Key light", typeof(Light));
            lightObject.GetComponent<Light>().type = LightType.Directional;
            lightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "PistolCompactEast.asset");
            if (!controller || !item)
                throw new System.InvalidOperationException("Phone inventory runtime assets were not prepared.");
            test.Configure(rig,camera,inventory,equipment,item,phone,screen);
            test.BindGameplay(cameraController,movement);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name="Test floor";
            floor.transform.position=Vector3.down*.03f;
            var scenePath=Root+"PhoneInventoryTest.unity";
            EditorSceneManager.SaveScene(scene,scenePath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.CloseScene(scene,true);
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
        }

        static T Load<T>(string guid) where T:Object =>
            AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));

        static GameObject UIObject(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.transform.SetParent(parent,false);
            return go;
        }

        static Image Image(GameObject go) => go.GetComponent<Image>() ?? go.AddComponent<Image>();

        static void Rect(GameObject go,float x,float y,float width,float height)
        {
            var rect=go.GetComponent<RectTransform>();
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.pivot=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(width,height);
        }

        static Text Label(Transform parent,string value,int size,float x,float y,float width,float height)
        {
            var go=UIObject(value,parent);
            var text=go.AddComponent<Text>();
            text.text=value;
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=size;
            text.color=Color.white;
            text.alignment=TextAnchor.MiddleCenter;
            Rect(go,x,y,width,height);
            return text;
        }
    }
}
