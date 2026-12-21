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
    /// <summary>Creates the editable, serialized UGUI composition for LoginScene.</summary>
    public static class LoginSceneBuilder
    {
        private static readonly Color Ink = Artigo33UiTheme.Background;
        private static readonly Color Card = Artigo33UiTheme.Panel;
        private static readonly Color Field = Artigo33UiTheme.Input;
        private static readonly Color Accent = Artigo33UiTheme.Accent;
        private static readonly Color AccentSoft = Artigo33UiTheme.AccentSoft;
        private static readonly Color Muted = Artigo33UiTheme.Muted;
        private static Font font;

        [MenuItem("ARTIGO33/UI/Rebuild Login Scene")]
        public static void BuildLoginScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Artigo33/Scenes/LoginScene.unity", OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "LoginCanvas" || root.name == "EventSystem") Object.DestroyImmediate(root);
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("LoginCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var bg = Panel("Backdrop", canvasGo.transform, Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.GetComponent<Image>().raycastTarget = false;
            var atmosphere = Panel("Warm atmosphere", canvasGo.transform, new Color(Accent.r, Accent.g, Accent.b, 0.08f), new Vector2(0, 0), new Vector2(0.55f, 1), Vector2.zero, Vector2.zero);
            atmosphere.GetComponent<Image>().raycastTarget = false;

            var skyline = new GameObject("Abstract skyline", typeof(RectTransform), typeof(CanvasGroup));
            skyline.transform.SetParent(canvasGo.transform, false);
            var skylineRect = skyline.GetComponent<RectTransform>();
            skylineRect.anchorMin = new Vector2(0, 0);
            skylineRect.anchorMax = new Vector2(0.53f, 1);
            skylineRect.offsetMin = Vector2.zero;
            skylineRect.offsetMax = Vector2.zero;
            skyline.GetComponent<CanvasGroup>().alpha = 0.42f;
            AddSkyline(skyline.transform);

            var brand = Panel("Brand panel", canvasGo.transform, new Color(0, 0, 0, 0), new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f), new Vector2(0, -15), new Vector2(640, 510));
            var brandGroup = brand.AddComponent<CanvasGroup>();
            Label("World label", brand.transform, "ACESSO AO UNIVERSO ONLINE", 14, AccentSoft, FontStyle.Bold, new Vector2(0, 225), new Vector2(640, 30), TextAnchor.MiddleLeft, 2f);
            Label("Wordmark", brand.transform, "ARTIGO33", 72, Color.white, FontStyle.Bold, new Vector2(0, 130), new Vector2(650, 100), TextAnchor.MiddleLeft, 4f);
            Label("Brand underline", brand.transform, "â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”â”", 18, Accent, FontStyle.Normal, new Vector2(0, 77), new Vector2(590, 28), TextAnchor.MiddleLeft, 2f);
            Label("Brand statement", brand.transform, "UMA CIDADE.\nSEU PRÃ“XIMO CAPÃTULO.", 24, Artigo33UiTheme.Text, FontStyle.Bold, new Vector2(0, -5), new Vector2(600, 130), TextAnchor.MiddleLeft, 3f);
            brand.transform.Find("Brand statement").GetComponent<Text>().verticalOverflow = VerticalWrapMode.Overflow;
            Label("Brand description", brand.transform, "Explore, encontre outros jogadores e construa sua prÃ³pria histÃ³ria.", 17, Muted, FontStyle.Normal, new Vector2(0, -105), new Vector2(530, 70), TextAnchor.MiddleLeft, 2f);
            Label("Brand coordinates", brand.transform, "ARTIGO33  /  CIDADE COMPARTILHADA", 12, Muted, FontStyle.Bold, new Vector2(0, -217), new Vector2(520, 28), TextAnchor.MiddleLeft, 2f);

            var form = Panel("Authentication card", canvasGo.transform, Card, new Vector2(0.73f, 0.5f), new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(590, 790));
            var formImage = form.GetComponent<Image>();
            formImage.raycastTarget = false;
            AddTopAccent(form.transform);
            Label("Form eyebrow", form.transform, "CONTA ARTIGO33", 12, AccentSoft, FontStyle.Bold, new Vector2(0, 330), new Vector2(500, 22), TextAnchor.MiddleLeft, 2f);
            var title = Label("Form title", form.transform, "Acesse sua conta", 30, Color.white, FontStyle.Bold, new Vector2(0, 282), new Vector2(510, 45), TextAnchor.MiddleLeft, 2f);
            var helper = Label("Form helper", form.transform, "Entre para continuar sua jornada no universo online.", 14, Muted, FontStyle.Normal, new Vector2(0, 241), new Vector2(510, 30), TextAnchor.MiddleLeft, 2f);

            Label("Email label", form.transform, "E-MAIL", 11, Muted, FontStyle.Bold, new Vector2(0, 189), new Vector2(510, 22), TextAnchor.MiddleLeft, 2f);
            var email = Input("Email input", form.transform, "nome@exemplo.com", false, new Vector2(0, 150), new Vector2(510, 52));

            var usernameRow = new GameObject("Username row", typeof(RectTransform));
            usernameRow.transform.SetParent(form.transform, false);
            var usernameRect = usernameRow.GetComponent<RectTransform>();
            SetCentered(usernameRect, new Vector2(0, 53), new Vector2(510, 80));
            Label("Username label", usernameRow.transform, "NOME DE USUÃRIO", 11, Muted, FontStyle.Bold, new Vector2(0, 28), new Vector2(510, 22), TextAnchor.MiddleLeft, 2f);
            var username = Input("Username input", usernameRow.transform, "Como devemos chamar vocÃª?", false, new Vector2(0, -13), new Vector2(510, 52));

            Label("Password label", form.transform, "SENHA", 11, Muted, FontStyle.Bold, new Vector2(0, -26), new Vector2(510, 22), TextAnchor.MiddleLeft, 2f);
            var password = Input("Password input", form.transform, "Digite sua senha", true, new Vector2(0, -65), new Vector2(510, 52));
            var eye = Button("Password visibility", form.transform, "MOSTRAR", new Vector2(198, -65), new Vector2(96, 36), new Color(0, 0, 0, 0), AccentSoft, 10);
            eye.GetComponent<Image>().raycastTarget = true;

            var submit = Button("Primary submit", form.transform, "", new Vector2(0, -155), new Vector2(510, 58), Accent, Color.white, 15);
            var submitLabel = Label("Submit label", submit.transform, "ENTRAR", 14, Color.white, FontStyle.Bold, Vector2.zero, new Vector2(500, 54), TextAnchor.MiddleCenter, 2f);
            Label("Security note", form.transform, "Sua senha nÃ£o Ã© armazenada neste dispositivo.", 11, Muted, FontStyle.Normal, new Vector2(0, -202), new Vector2(510, 24), TextAnchor.MiddleLeft, 1f);

            var mode = Button("Account mode", form.transform, "", new Vector2(0, -257), new Vector2(510, 48), new Color(0, 0, 0, 0), AccentSoft, 10);
            var modeLabel = Label("Mode label", mode.transform, "NOVO POR AQUI?  Â·  CRIAR CONTA", 11, AccentSoft, FontStyle.Bold, Vector2.zero, new Vector2(500, 44), TextAnchor.MiddleCenter, 2f);
            var status = Panel("Status message", form.transform, new Color32(48, 24, 29, 255), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, -325), new Vector2(510, 54));
            var statusText = Label("Status text", status.transform, "", 12, Artigo33UiTheme.Error, FontStyle.Normal, Vector2.zero, new Vector2(478, 46), TextAnchor.MiddleCenter, 2f);
            status.SetActive(false);
            var loading = new GameObject("Loading indicator", typeof(RectTransform), typeof(Image));
            loading.transform.SetParent(submit.transform, false);
            var loadingRect = loading.GetComponent<RectTransform>();
            SetCentered(loadingRect, new Vector2(208, 0), new Vector2(24, 24));
            loading.GetComponent<Image>().color = Color.white;
            loading.GetComponent<Image>().sprite = BuiltinUISprite();
            loading.AddComponent<LoadingSpinner>();
            loading.SetActive(false);

            Label("Version", canvasGo.transform, "ARTIGO33  â€¢  " + Application.version, 10, Muted, FontStyle.Normal, new Vector2(0.96f, 0.035f), new Vector2(310, 24), TextAnchor.MiddleRight, 1f, true);
            Label("Build status", canvasGo.transform, "ACESSO SEGURO  /  API", 9, Muted, FontStyle.Bold, new Vector2(0.06f, 0.035f), new Vector2(320, 24), TextAnchor.MiddleLeft, 1f, true);

            EnsureEventSystem();
            EnsureAuthenticationCamera(scene);
            var view = canvasGo.AddComponent<LoginSceneView>();
            Assign(view, "emailInput", email);
            Assign(view, "usernameInput", username);
            Assign(view, "passwordInput", password);
            Assign(view, "submitButton", submit);
            Assign(view, "submitLabel", submitLabel);
            Assign(view, "modeButton", mode);
            Assign(view, "modeLabel", modeLabel);
            Assign(view, "passwordVisibilityButton", eye);
            Assign(view, "passwordVisibilityLabel", eye.GetComponentInChildren<Text>());
            Assign(view, "titleLabel", title);
            Assign(view, "helperLabel", helper);
            Assign(view, "statusLabel", statusText);
            Assign(view, "usernameRow", usernameRow);
            Assign(view, "loadingIndicator", loading);
            Assign(view, "brandPanel", brand.GetComponent<RectTransform>());
            Assign(view, "formPanel", form.GetComponent<RectTransform>());
            Assign(view, "brandGroup", brandGroup);
            var controller = canvasGo.AddComponent<LoginSceneController>();
            Assign(controller, "view", view);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("ARTIGO33 LoginScene UGUI serialized successfully.");
        }

        private static void EnsureEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static GameObject Panel(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (anchorMin == anchorMax) SetCentered(rect, position, size);
            else { rect.offsetMin = position; rect.offsetMax = -position; }
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text Label(string name, Transform parent, string text, int size, Color color, FontStyle style, Vector2 position, Vector2 dimensions, TextAnchor alignment, float spacing, bool stretchAnchor = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            if (stretchAnchor)
            {
                rect.anchorMin = position;
                rect.anchorMax = position;
                rect.pivot = new Vector2(alignment == TextAnchor.MiddleRight ? 1 : 0, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = dimensions;
            }
            else SetCentered(rect, position, dimensions);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.lineSpacing = spacing;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }

        private static InputField Input(string name, Transform parent, string placeholder, bool password, Vector2 position, Vector2 size)
        {
            var root = Panel(name, parent, Field, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            var image = root.GetComponent<Image>();
            image.color = Field;
            var target = Label("Value", root.transform, "", 14, Color.white, FontStyle.Normal, new Vector2(0, 0), new Vector2(size.x - 32, size.y - 10), TextAnchor.MiddleLeft, 1f);
            var targetRect = target.rectTransform;
            targetRect.anchorMin = new Vector2(0, 0);
            targetRect.anchorMax = new Vector2(1, 1);
            targetRect.offsetMin = new Vector2(16, 4);
            targetRect.offsetMax = new Vector2(-16, -4);
            var placeholderText = Label("Placeholder", root.transform, placeholder, 14, Muted, FontStyle.Normal, Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, 1f);
            placeholderText.rectTransform.anchorMin = new Vector2(0, 0);
            placeholderText.rectTransform.anchorMax = new Vector2(1, 1);
            placeholderText.rectTransform.offsetMin = new Vector2(16, 4);
            placeholderText.rectTransform.offsetMax = new Vector2(-16, -4);
            var input = root.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = target;
            input.placeholder = placeholderText;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = password ? 128 : 254;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.keyboardType = password ? TouchScreenKeyboardType.Default : TouchScreenKeyboardType.EmailAddress;
            return input;
        }

        private static Button Button(string name, Transform parent, string text, Vector2 position, Vector2 size, Color background, Color foreground, int fontSize)
        {
            var go = Panel(name, parent, background, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, AccentSoft, 0.25f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.2f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(background.r, background.g, background.b, 0.55f);
            button.colors = colors;
            var label = Label("Label", go.transform, text, fontSize, foreground, FontStyle.Bold, Vector2.zero, size, TextAnchor.MiddleCenter, 1f);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        private static void AddTopAccent(Transform parent)
        {
            var accent = Panel("Card accent", parent, Accent, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 3));
            accent.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
            accent.GetComponent<Image>().raycastTarget = false;
        }

        private static void AddSkyline(Transform parent)
        {
            float[] widths = { 96, 72, 120, 84, 140, 82, 108, 74, 122, 91, 130, 75 };
            float[] heights = { 270, 390, 315, 465, 345, 520, 385, 290, 440, 335, 490, 360 };
            float x = 35;
            for (int i = 0; i < widths.Length; i++)
            {
                var building = Panel("Silhouette " + i, parent, i % 2 == 0 ? Card : Ink, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, heights[i] * 0.5f), new Vector2(widths[i], heights[i]));
                building.GetComponent<RectTransform>().anchorMin = new Vector2(0, 0);
                building.GetComponent<RectTransform>().anchorMax = new Vector2(0, 0);
                building.GetComponent<RectTransform>().pivot = new Vector2(0, 0.5f);
                building.GetComponent<Image>().raycastTarget = false;
                for (int row = 0; row < 4; row++)
                {
                    var window = Panel("Window " + row, building.transform, new Color(Accent.r, Accent.g, Accent.b, 0.18f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, (row - 1.5f) * 36), new Vector2(9, 16));
                    window.GetComponent<Image>().raycastTarget = false;
                }
                x += widths[i] + 8;
            }
        }

        private static Sprite BuiltinUISprite()
        {
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            return sprite;
        }

        private static void SetCentered(RectTransform rect, Vector2 position, Vector2 dimensions)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
        }

        private static void Assign(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString("#" + html, out var color);
            return color;
        }

        private static void EnsureAuthenticationCamera(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<Camera>(true)) return;

            var cameraObject = new GameObject("Authentication Camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.orthographic = true;
        }
    }

}
#endif
