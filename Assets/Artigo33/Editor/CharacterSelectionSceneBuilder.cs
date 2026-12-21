#if UNITY_EDITOR
using Artigo33;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Artigo33Editor
{
    /// <summary>Builds the scene-authored 3D blockout stage and responsive UGUI interface.</summary>
    public static class CharacterSelectionSceneBuilder
    {
        private static Font font;
        private static Material concrete;
        private static Material outfit;
        private static Material hair;
        private static Material skin;
        private static Material warmAccent;
        private static readonly Color Ink = Artigo33UiTheme.Background;
        private static readonly Color Card = Artigo33UiTheme.Panel;
        private static readonly Color Muted = Artigo33UiTheme.Muted;
        private static readonly Color Accent = Artigo33UiTheme.Accent;
        private static readonly Color AccentSoft = Artigo33UiTheme.AccentSoft;

        [MenuItem("ARTIGO33/UI/Rebuild Character Selection Scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Artigo33/Scenes/CharacterSelectionScene.unity", OpenSceneMode.Single);
            string[] generatedRoots = { "SelectionCamera", "UrbanPreviewStage", "PreviewAvatar", "PreviewRig", "SelectionCanvas", "EventSystem" };
            foreach (var root in scene.GetRootGameObjects())
            {
                string existingName = root.name;
                foreach (var name in generatedRoots)
                {
                    if (existingName != name) continue;
                    Object.DestroyImmediate(root);
                    break;
                }
            }

            EnsureMaterialFolder();
            concrete = MaterialAsset("Assets/Artigo33/Materials/Selection/UrbanConcrete.mat", Artigo33UiTheme.Input, 0.22f, 0.16f);
            outfit = MaterialAsset("Assets/Artigo33/Materials/Selection/PlaceholderOutfit.mat", Artigo33UiTheme.Panel, 0.08f, 0.24f);
            hair = MaterialAsset("Assets/Artigo33/Materials/Selection/PlaceholderHair.mat", Hex("201712"), 0.03f, 0.3f);
            skin = MaterialAsset("Assets/Artigo33/Materials/Selection/PlaceholderSkin.mat", Hex("B98568"), 0f, 0.32f);
            warmAccent = MaterialAsset("Assets/Artigo33/Materials/Selection/CityAccent.mat", Hex("7A351F"), 0.1f, 0.24f, true);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Artigo33UiTheme.Panel;
            RenderSettings.ambientIntensity = 0.55f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Artigo33UiTheme.Background;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;

            BuildStage();
            var rig = new GameObject("PreviewRig");
            var preview = rig.AddComponent<CharacterPreviewController>();
            var avatar = BuildAvatar();
            Assign(preview, "avatarRoot", avatar.transform);
            AssignArray(preview, "outfitRenderers", avatar.GetComponentsInChildren<Renderer>(), 0, 3, 4, 5, 6);
            AssignArray(preview, "hairRenderers", avatar.GetComponentsInChildren<Renderer>(), 2);
            AssignArray(preview, "skinRenderers", avatar.GetComponentsInChildren<Renderer>(), 1);

            BuildCanvas(preview);
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ARTIGO33 CharacterSelectionScene UGUI and 3D preview serialized successfully.");
        }

        private static void BuildStage()
        {
            var stage = new GameObject("UrbanPreviewStage");
            var cameraGo = new GameObject("SelectionCamera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.48f, -6.4f);
            cameraGo.transform.LookAt(new Vector3(0f, 1.18f, 0.2f));
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Artigo33UiTheme.Background;
            camera.fieldOfView = 36f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.allowHDR = true;

            Cube("Ground", stage.transform, new Vector3(0f, -0.24f, 4f), new Vector3(28f, 0.35f, 32f), concrete);
            Cube("Display plinth", stage.transform, new Vector3(0f, -0.035f, 0.2f), new Vector3(1.65f, 0.12f, 1.4f), warmAccent);
            Cube("Rear skyline A", stage.transform, new Vector3(-7.3f, 3.4f, 13f), new Vector3(3.4f, 7.2f, 1.2f), concrete);
            Cube("Rear skyline B", stage.transform, new Vector3(-3.4f, 2.6f, 15f), new Vector3(3.0f, 5.5f, 1.2f), concrete);
            Cube("Rear skyline C", stage.transform, new Vector3(4.2f, 3.0f, 14f), new Vector3(3.5f, 6.4f, 1.2f), concrete);
            Cube("Rear skyline D", stage.transform, new Vector3(7.5f, 4.0f, 16f), new Vector3(3.0f, 8.2f, 1.2f), concrete);
            Cube("Left alley wall", stage.transform, new Vector3(-5.6f, 1.55f, 3.6f), new Vector3(1.1f, 3.5f, 12f), concrete);
            Cube("Right alley wall", stage.transform, new Vector3(5.8f, 2.0f, 4.2f), new Vector3(1.0f, 4.4f, 11f), concrete);
            Cube("Warm light strip left", stage.transform, new Vector3(-4.98f, 2.5f, 0.4f), new Vector3(0.035f, 2.5f, 0.08f), warmAccent);
            Cube("Warm light strip right", stage.transform, new Vector3(5.28f, 2.9f, 1.5f), new Vector3(0.035f, 3.0f, 0.08f), warmAccent);

            for (int i = 0; i < 5; i++)
            {
                float y = 1.25f + i * 0.82f;
                Cube("Window glow left " + i, stage.transform, new Vector3(-7.3f, y, 12.36f), new Vector3(0.38f, 0.16f, 0.035f), warmAccent);
                Cube("Window glow right " + i, stage.transform, new Vector3(7.5f, y + 0.4f, 15.36f), new Vector3(0.38f, 0.16f, 0.035f), warmAccent);
            }

            var keyGo = new GameObject("Cinematic Key Light");
            keyGo.transform.SetParent(stage.transform, false);
            keyGo.transform.rotation = Quaternion.Euler(34f, -28f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.25f;
            key.color = Artigo33UiTheme.Text;
            key.shadows = LightShadows.Soft;

            PointLight(stage.transform, "Warm Rim Light", new Vector3(2.7f, 2.5f, 1.5f), Artigo33UiTheme.Accent, 22f, 1.35f);
            PointLight(stage.transform, "Warm Fill Light", new Vector3(-2.8f, 2.0f, 0.6f), Artigo33UiTheme.AccentSoft, 17f, 1.1f);
            PointLight(stage.transform, "Camera Side Fill Light", new Vector3(0f, 2.8f, -2.3f), Artigo33UiTheme.Text, 14f, 1.2f);
        }

        private static GameObject BuildAvatar()
        {
            var root = new GameObject("PreviewAvatar");
            root.transform.position = new Vector3(0f, 0f, 0.18f);
            Part(PrimitiveType.Capsule, "Torso", root.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.48f, 0.62f, 0.31f), outfit);
            Part(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, 2.16f, 0f), new Vector3(0.39f, 0.43f, 0.35f), skin);
            Part(PrimitiveType.Sphere, "Hair", root.transform, new Vector3(0f, 2.38f, 0.015f), new Vector3(0.405f, 0.19f, 0.365f), hair);
            Part(PrimitiveType.Capsule, "Left arm", root.transform, new Vector3(-0.34f, 1.39f, 0f), new Vector3(0.19f, 0.46f, 0.19f), outfit);
            Part(PrimitiveType.Capsule, "Right arm", root.transform, new Vector3(0.34f, 1.39f, 0f), new Vector3(0.19f, 0.46f, 0.19f), outfit);
            Part(PrimitiveType.Capsule, "Left leg", root.transform, new Vector3(-0.17f, 0.62f, 0f), new Vector3(0.18f, 0.61f, 0.19f), outfit);
            Part(PrimitiveType.Capsule, "Right leg", root.transform, new Vector3(0.17f, 0.62f, 0f), new Vector3(0.18f, 0.61f, 0.19f), outfit);
            Part(PrimitiveType.Cube, "Preview chest insignia", root.transform, new Vector3(0.17f, 1.52f, -0.17f), new Vector3(0.07f, 0.16f, 0.035f), warmAccent);
            return root;
        }

        private static void BuildCanvas(CharacterPreviewController preview)
        {
            var canvasGo = new GameObject("SelectionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Label("Brand", canvasGo.transform, "ARTIGO33", 23, Color.white, FontStyle.Bold, new Vector2(0.055f, 0.945f), new Vector2(310, 36), TextAnchor.MiddleLeft, true);
            Label("Section name", canvasGo.transform, "SELEÇÃO DE PERSONAGEM", 10, AccentSoft, FontStyle.Bold, new Vector2(0.055f, 0.908f), new Vector2(350, 24), TextAnchor.MiddleLeft, true);
            Label("World status", canvasGo.transform, "CIDADE  /  UNIVERSO ONLINE", 10, Muted, FontStyle.Bold, new Vector2(0.81f, 0.944f), new Vector2(310, 30), TextAnchor.MiddleRight, true);

            var detail = Panel("Character detail panel", canvasGo.transform, new Color(Card.r, Card.g, Card.b, 0.88f), new Vector2(0.055f, 0.18f), new Vector2(0.055f, 0.18f), new Vector2(0, 0), new Vector2(470, 158));
            detail.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            Label("Detail eyebrow", detail.transform, "SEU PRÓXIMO CAPÍTULO", 10, AccentSoft, FontStyle.Bold, new Vector2(0, 47), new Vector2(420, 22), TextAnchor.MiddleLeft);
            Label("Detail line", detail.transform, "Explore livremente. Encontre sua própria rota.", 14, Artigo33UiTheme.Text, FontStyle.Normal, new Vector2(0, 9), new Vector2(420, 42), TextAnchor.MiddleLeft);
            Label("Preview disclaimer", detail.transform, "MODELO 3D DE PRÉ-VISUALIZAÇÃO", 9, Muted, FontStyle.Bold, new Vector2(0, -48), new Vector2(420, 24), TextAnchor.MiddleLeft);

            var actionPanel = Panel("Character actions panel", canvasGo.transform, Card, new Vector2(0.82f, 0.5f), new Vector2(0.82f, 0.5f), Vector2.zero, new Vector2(470, 755));
            Label("Action eyebrow", actionPanel.transform, "PERSONAGEM SELECIONADO", 10, AccentSoft, FontStyle.Bold, new Vector2(0, 325), new Vector2(410, 24), TextAnchor.MiddleLeft);
            var counter = Label("Character counter", actionPanel.transform, "PERSONAGEM  /  03", 10, Muted, FontStyle.Bold, new Vector2(0, 290), new Vector2(410, 24), TextAnchor.MiddleLeft);
            var name = Label("Character name", actionPanel.transform, "AGUARDANDO CONTA", 30, Color.white, FontStyle.Bold, new Vector2(0, 234), new Vector2(410, 54), TextAnchor.MiddleLeft);
            Panel("Header separator", actionPanel.transform, new Color32(48, 49, 55, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(410, 1));

            StatTile(actionPanel.transform, "LEVEL", new Vector2(-103, 126));
            StatTile(actionPanel.transform, "REPUTAÇÃO", new Vector2(103, 126));
            var levelValue = Label("Level value", actionPanel.transform, "—", 26, Color.white, FontStyle.Bold, new Vector2(-103, 115), new Vector2(160, 38), TextAnchor.MiddleCenter);
            var reputationValue = Label("Reputation value", actionPanel.transform, "—", 22, Color.white, FontStyle.Bold, new Vector2(103, 115), new Vector2(160, 38), TextAnchor.MiddleCenter);

            var create = Button("Create character", actionPanel.transform, "CRIAR PERSONAGEM", new Vector2(0, 30), new Vector2(410, 50), Artigo33UiTheme.Input, Artigo33UiTheme.Text, 12);
            var createText = create.GetComponentInChildren<Text>();
            var delete = Button("Delete character", actionPanel.transform, "EXCLUIR PERSONAGEM", new Vector2(0, -30), new Vector2(410, 42), new Color(0, 0, 0, 0), Artigo33UiTheme.Error, 10);
            var deleteText = delete.GetComponentInChildren<Text>();

            var deleteConfirm = Panel("Delete confirmation", actionPanel.transform, new Color32(35, 25, 28, 250), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -105), new Vector2(410, 126));
            Label("Delete warning", deleteConfirm.transform, "Excluir este personagem?\nEsta ação não pode ser desfeita.", 12, Artigo33UiTheme.Error, FontStyle.Normal, new Vector2(0, 27), new Vector2(380, 50), TextAnchor.MiddleCenter);
            var confirmDelete = Button("Confirm delete", deleteConfirm.transform, "EXCLUIR", new Vector2(-94, -35), new Vector2(150, 38), new Color32(133, 51, 54, 255), Color.white, 10);
            var cancelDelete = Button("Cancel delete", deleteConfirm.transform, "CANCELAR", new Vector2(94, -35), new Vector2(150, 38), Artigo33UiTheme.Input, Artigo33UiTheme.Text, 10);
            deleteConfirm.SetActive(false);

            var confirm = Button("Confirm selection", actionPanel.transform, "", new Vector2(0, -230), new Vector2(410, 58), Accent, Color.white, 14);
            var confirmText = Label("Confirm selection label", confirm.transform, "ENTRAR NO MUNDO", 13, Color.white, FontStyle.Bold, Vector2.zero, new Vector2(400, 54), TextAnchor.MiddleCenter);
            Stretch(confirmText.rectTransform);
            var refresh = Button("Refresh", actionPanel.transform, "ATUALIZAR", new Vector2(-105, -310), new Vector2(200, 42), Artigo33UiTheme.Input, Artigo33UiTheme.Text, 10);
            var back = Button("Back", actionPanel.transform, "VOLTAR", new Vector2(105, -310), new Vector2(200, 42), Artigo33UiTheme.Input, Artigo33UiTheme.Text, 10);

            var previous = Button("Previous character", canvasGo.transform, "‹", new Vector2(-82, -386), new Vector2(54, 54), new Color32(39, 41, 48, 220), Artigo33UiTheme.Text, 32);
            var next = Button("Next character", canvasGo.transform, "›", new Vector2(82, -386), new Vector2(54, 54), new Color32(39, 41, 48, 220), Artigo33UiTheme.Text, 32);
            var pips = new Image[3];
            for (int i = 0; i < pips.Length; i++)
            {
                var pip = Panel("Character pip " + (i + 1), canvasGo.transform, i == 0 ? AccentSoft : Muted, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 22f, -433f), new Vector2(10, 10));
                pip.GetComponent<Image>().raycastTarget = false;
                pips[i] = pip.GetComponent<Image>();
            }

            var statusPanel = Panel("Selection status panel", canvasGo.transform, new Color32(32, 33, 38, 245), new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(820, 56));
            var statusText = Label("Selection status text", statusPanel.transform, "", 14, Color.white, FontStyle.Normal, Vector2.zero, new Vector2(780, 50), TextAnchor.MiddleCenter);
            var loading = new GameObject("Selection loading indicator", typeof(RectTransform), typeof(Image), typeof(LoadingSpinner));
            loading.transform.SetParent(statusPanel.transform, false);
            var loadingRect = loading.GetComponent<RectTransform>();
            loadingRect.anchorMin = loadingRect.anchorMax = new Vector2(0.97f, 0.5f);
            loadingRect.sizeDelta = new Vector2(18, 18);
            var loadingImage = loading.GetComponent<Image>();
            loadingImage.color = AccentSoft;
            loadingImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            loadingImage.type = Image.Type.Filled;
            loadingImage.fillMethod = Image.FillMethod.Radial360;
            loadingImage.fillAmount = 0.78f;
            loading.SetActive(false);

            var canvasView = canvasGo.AddComponent<CharacterSelectionSceneView>();
            Assign(canvasView, "characterName", name);
            Assign(canvasView, "levelValue", levelValue);
            Assign(canvasView, "reputationValue", reputationValue);
            Assign(canvasView, "characterCounter", counter);
            Assign(canvasView, "statusText", statusText);
            Assign(canvasView, "statusPanel", statusPanel);
            Assign(canvasView, "loadingIndicator", loading);
            Assign(canvasView, "previousButton", previous);
            Assign(canvasView, "nextButton", next);
            Assign(canvasView, "confirmButton", confirm);
            Assign(canvasView, "createButton", create);
            Assign(canvasView, "createButtonLabel", createText);
            Assign(canvasView, "deleteButton", delete);
            Assign(canvasView, "deleteButtonLabel", deleteText);
            Assign(canvasView, "deleteConfirmButton", confirmDelete);
            Assign(canvasView, "deleteCancelButton", cancelDelete);
            Assign(canvasView, "deleteConfirmation", deleteConfirm);
            Assign(canvasView, "refreshButton", refresh);
            Assign(canvasView, "backButton", back);
            Assign(canvasView, "confirmButtonLabel", confirmText);
            AssignArray(canvasView, "selectionPips", pips);
            Assign(canvasView, "actionPanel", actionPanel.GetComponent<RectTransform>());
            Assign(canvasView, "detailPanel", detail);

            var controller = canvasGo.AddComponent<CharacterSelectionSceneController>();
            Assign(controller, "view", canvasView);
            Assign(controller, "preview", preview);

            ValidateReference(canvasView, "characterName", name);
            ValidateReference(canvasView, "levelValue", levelValue);
            ValidateReference(canvasView, "reputationValue", reputationValue);
            ValidateReference(canvasView, "statusPanel", statusPanel);
            ValidateReference(canvasView, "loadingIndicator", loading);
            ValidateReference(controller, "view", canvasView);
            ValidateReference(controller, "preview", preview);
            var previewAvatar = (Transform)new SerializedObject(preview).FindProperty("avatarRoot").objectReferenceValue;
            ValidateReference(preview, "avatarRoot", previewAvatar);
            if (!previewAvatar || previewAvatar.GetComponentsInChildren<Renderer>().Length < 7)
                throw new System.InvalidOperationException("O manequim de pré-visualização está incompleto.");
        }

        private static void StatTile(Transform parent, string title, Vector2 position)
        {
            var tile = Panel(title + " tile", parent, Artigo33UiTheme.Input, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(190, 96));
            Label(title + " label", tile.transform, title, 9, Muted, FontStyle.Bold, new Vector2(0, 20), new Vector2(170, 20), TextAnchor.MiddleCenter);
        }

        private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        private static void PointLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
        }

        private static GameObject Panel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (anchorMin == anchorMax)
            {
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }
            else { rect.offsetMin = position; rect.offsetMax = -position; }
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Button Button(string name, Transform parent, string labelText, Vector2 position, Vector2 size, Color background, Color foreground, int fontSize)
        {
            var go = Panel(name, parent, background, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, AccentSoft, 0.24f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.18f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(Artigo33UiTheme.Input.r, Artigo33UiTheme.Input.g, Artigo33UiTheme.Input.b, 0.82f);
            button.colors = colors;
            var label = Label("Label", go.transform, labelText, fontSize, foreground, FontStyle.Bold, Vector2.zero, size, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            return button;
        }

        private static Text Label(string name, Transform parent, string value, int size, Color color, FontStyle style,
            Vector2 position, Vector2 dimensions, TextAnchor alignment, bool normalizedAnchor = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            if (normalizedAnchor)
            {
                rect.anchorMin = rect.anchorMax = position;
                rect.pivot = new Vector2(alignment == TextAnchor.MiddleRight ? 1 : 0, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = dimensions;
            }
            else SetCentered(rect, position, dimensions);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.lineSpacing = 1.1f;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCentered(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void EnsureMaterialFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Artigo33/Materials")) AssetDatabase.CreateFolder("Assets/Artigo33", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Artigo33/Materials/Selection")) AssetDatabase.CreateFolder("Assets/Artigo33/Materials", "Selection");
        }

        private static Material MaterialAsset(string path, Color color, float metallic, float smoothness, bool emission = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new MissingReferenceException("URP/Lit shader indisponível para a cena de seleção.");
            var material = new Material(shader) { color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 1.6f);
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Assign(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ValidateReference(Object target, string property, Object expected)
        {
            var serialized = new SerializedObject(target);
            var actual = serialized.FindProperty(property).objectReferenceValue;
            if (actual != expected)
                throw new System.InvalidOperationException($"Referência {target.name}.{property} não foi serializada corretamente.");
        }

        private static void AssignArray(Object target, string property, Object[] all, params int[] indices)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(property);
            array.arraySize = indices.Length;
            for (int i = 0; i < indices.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = all[indices[i]];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray(Object target, string property, Image[] values)
        {
            var serialized = new SerializedObject(target);
            var array = serialized.FindProperty(property);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}
#endif
