#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Artigo33.EditorTools
{
    /// <summary>One-time, layout-preserving conversion of the login canvas to SDF text.</summary>
    public static class LoginSdfMigration
    {
        private const string ScenePath = "Assets/Artigo33/Scenes/LoginScene.unity";
        private const string FontPath = "Assets/Artigo33/Tests/InventoryEquipment/PhoneUI/TMP/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("ARTIGO33/Build/Convert login text to SDF")]
        public static void ConvertLoginTextToSdf()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var view = UnityEngine.Object.FindFirstObjectByType<LoginSceneView>(FindObjectsInactive.Include);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (!view || !font) throw new InvalidOperationException("LoginScene or its LiberationSans SDF font is missing.");

            var root = view.transform.root;
            var legacyTexts = root.GetComponentsInChildren<Text>(true).ToArray();
            var converted = new Dictionary<Text, TextMeshProUGUI>();
            foreach (var legacy in legacyTexts)
            {
                var sourceRect = (RectTransform)legacy.transform;
                var sdfObject = new GameObject(legacy.gameObject.name + " SDF", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(sdfObject, "Convert login text to SDF");
                var sdfRect = (RectTransform)sdfObject.transform;
                sdfRect.SetParent(sourceRect.parent, false);
                sdfRect.anchorMin = sourceRect.anchorMin;
                sdfRect.anchorMax = sourceRect.anchorMax;
                sdfRect.anchoredPosition3D = sourceRect.anchoredPosition3D;
                sdfRect.sizeDelta = sourceRect.sizeDelta;
                sdfRect.pivot = sourceRect.pivot;
                sdfRect.localRotation = sourceRect.localRotation;
                sdfRect.localScale = sourceRect.localScale;
                sdfRect.SetSiblingIndex(sourceRect.GetSiblingIndex() + 1);
                sdfObject.layer = legacy.gameObject.layer;
                sdfObject.tag = legacy.gameObject.tag;
                sdfObject.name = legacy.gameObject.name;
                var sdf = sdfObject.GetComponent<TextMeshProUGUI>();
                CopyText(legacy, sdf, font);
                converted.Add(legacy, sdf);
            }

            var inputBindings = new Dictionary<string, TMP_InputField>
            {
                ["emailInput"] = ConvertInput(root, "Email input", converted),
                ["usernameInput"] = ConvertInput(root, "Username input", converted),
                ["passwordInput"] = ConvertInput(root, "Password input", converted)
            };
            var textBindings = new Dictionary<string, string>
            {
                ["submitLabel"] = "Submit label", ["modeLabel"] = "Mode label",
                ["passwordVisibilityLabel"] = "Authentication card/Password visibility/Label", ["titleLabel"] = "Form title",
                ["helperLabel"] = "Form helper", ["statusLabel"] = "Status text",
                ["versionLabel"] = "Version", ["buildStatusLabel"] = "Build status"
            };

            var serialized = new SerializedObject(view);
            foreach (var pair in inputBindings)
                serialized.FindProperty(pair.Key).objectReferenceValue = pair.Value;
            foreach (var pair in textBindings)
            {
                var source = legacyTexts.FirstOrDefault(text => text.name == pair.Value ||
                    RelativePath(root, text.transform) == pair.Value);
                if (source == null || !converted.TryGetValue(source, out var target))
                    throw new InvalidOperationException($"Text field '{pair.Key}' could not be bound to its SDF component.");
                serialized.FindProperty(pair.Key).objectReferenceValue = target;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (var old in converted.Keys) Undo.DestroyObjectImmediate(old);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the converted LoginScene.");
            Debug.Log($"Login SDF conversion complete: {legacyTexts.Length} text components and 3 input fields; layout RectTransforms retained.");
        }

        [MenuItem("ARTIGO33/Build/Validate login SDF")]
        public static void ValidateLoginSdf()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var view = roots.SelectMany(root => root.GetComponentsInChildren<LoginSceneView>(true)).FirstOrDefault();
            if (!view) throw new InvalidOperationException("LoginSceneView is missing.");
            var serialized = new SerializedObject(view);
            foreach (string field in new[] { "emailInput", "usernameInput", "passwordInput" })
                if (serialized.FindProperty(field).objectReferenceValue is not TMP_InputField)
                    throw new InvalidOperationException($"Login input '{field}' was not migrated to TMP_InputField.");
            foreach (string field in new[] { "submitLabel", "modeLabel", "passwordVisibilityLabel", "titleLabel",
                         "helperLabel", "statusLabel", "versionLabel", "buildStatusLabel" })
                if (serialized.FindProperty(field).objectReferenceValue is not TMP_Text)
                    throw new InvalidOperationException($"Login label '{field}' was not migrated to TMP.");
            var canvas = view.GetComponentInParent<Canvas>();
            var scaler = canvas ? canvas.GetComponent<CanvasScaler>() : null;
            if (!canvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay || !canvas.pixelPerfect || !scaler ||
                scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                scaler.referenceResolution != new Vector2(1920, 1080))
                throw new InvalidOperationException("Login canvas rendering mode or reference dimensions changed unexpectedly.");
            if (roots.SelectMany(root => root.GetComponentsInChildren<Text>(true)).Any())
                throw new InvalidOperationException("Legacy UGUI Text remains in LoginScene.");
            var underline = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(item => item.name == "Brand underline").Select(item => item.GetComponent<Image>())
                .FirstOrDefault(image => image != null);
            if (!underline || underline.raycastTarget || underline.rectTransform.sizeDelta.y < 3f ||
                underline.rectTransform.sizeDelta.y > 5f ||
                ColorUtility.ToHtmlStringRGB(underline.color) != "FF683B")
                throw new InvalidOperationException("Brand underline must be a 4 px non-interactive UI Image in #FF683B.");
            var statement = roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
                .FirstOrDefault(label => label.name == "Brand statement");
            if (!statement || statement.paragraphSpacing < 200f || statement.fontStyle != FontStyles.Bold)
                throw new InvalidOperationException("Brand statement spacing or bold weight regressed.");
            var submitLabel = serialized.FindProperty("submitLabel").objectReferenceValue as TMP_Text;
            if (!submitLabel || submitLabel.fontStyle != FontStyles.Bold ||
                ColorUtility.ToHtmlStringRGB(submitLabel.color) != "F4F4F0")
                throw new InvalidOperationException("Submit label must remain bold and white.");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (!font) throw new InvalidOperationException("SDF atlas is missing.");
            var glyphs = new[] { 'A', (char)0x00E7, (char)0x00E3, (char)0x00C1, (char)0x00E9, (char)0x00ED, (char)0x00F3, (char)0x00FA, (char)0x2022, (char)0x00B7 }
                .Select(character => (uint)character).ToHashSet();
            var availableGlyphs = font.characterTable.Select(character => character.unicode).ToHashSet();
            var missingGlyphs = glyphs.Except(availableGlyphs).Select(codePoint => $"U+{codePoint:X4}").ToArray();
            if (missingGlyphs.Length > 0)
                throw new InvalidOperationException("SDF atlas is missing login glyphs: " + string.Join(",", missingGlyphs));
            var cameras = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).ToArray();
            if (cameras.Any(camera => camera.targetTexture != null || camera.allowDynamicResolution))
                throw new InvalidOperationException("Login camera renders through a texture or dynamic resolution.");
            Debug.Log($"Login SDF scene validated: display-independent Canvas Overlay; scale reference {scaler.referenceResolution}; " +
                $"font atlas={font.atlasWidth}x{font.atlasHeight}; sampling={font.faceInfo.pointSize}; text components={roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true)).Count()}; cameras={cameras.Length}.");
        }

        [MenuItem("ARTIGO33/Build/Restore approved login details")]
        public static void RestoreApprovedLoginDetails()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var underlineText = roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
                .SingleOrDefault(label => label.name == "Brand underline");
            if (!underlineText) throw new InvalidOperationException("The SDF underline text was not found uniquely.");
            var rect = underlineText.rectTransform;
            rect.sizeDelta = new Vector2(590f, 4f);
            var target = underlineText.gameObject;
            Undo.DestroyObjectImmediate(underlineText);
            var image = Undo.AddComponent<Image>(target);
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = new Color(1f, 104f / 255f, 59f / 255f, 1f);
            image.raycastTarget = false;

            var statement = roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
                .SingleOrDefault(label => label.name == "Brand statement");
            if (!statement) throw new InvalidOperationException("The brand statement was not found uniquely.");
            statement.paragraphSpacing = 230f;
            statement.fontStyle = FontStyles.Bold;
            var view = roots.SelectMany(root => root.GetComponentsInChildren<LoginSceneView>(true)).Single();
            var serialized = new SerializedObject(view);
            var submit = serialized.FindProperty("submitLabel").objectReferenceValue as TMP_Text;
            if (!submit) throw new InvalidOperationException("The submit label binding is missing.");
            submit.color = new Color(244f / 255f, 244f / 255f, 240f / 255f, 1f);
            submit.fontStyle = FontStyles.Bold;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save LoginScene.");
            Debug.Log("Restored approved login underline, brand line spacing, and white bold submit label while retaining SDF text.");
        }

        private static TMP_InputField ConvertInput(Transform root, string objectName,
            IReadOnlyDictionary<Text, TextMeshProUGUI> converted)
        {
            var gameObject = Find(root, objectName).gameObject;
            var old = gameObject.GetComponent<InputField>();
            if (!old || !converted.TryGetValue(old.textComponent, out var text))
                throw new InvalidOperationException($"Input field '{objectName}' is incomplete.");
            TMP_Text placeholder = old.placeholder is Text oldPlaceholder && converted.TryGetValue(oldPlaceholder, out var convertedPlaceholder)
                ? convertedPlaceholder : null;
            string value = old.text;
            var contentName = old.contentType.ToString();
            var lineName = old.lineType.ToString();
            int characterLimit = old.characterLimit;
            bool readOnly = old.readOnly;
            Color caretColor = old.caretColor;
            Color selectionColor = old.selectionColor;
            var targetGraphic = old.targetGraphic;
            var transition = old.transition;
            var colors = old.colors;
            var navigation = old.navigation;
            bool interactable = old.interactable;
            Undo.DestroyObjectImmediate(old);
            var input = Undo.AddComponent<TMP_InputField>(gameObject);
            input.textComponent = text;
            input.placeholder = placeholder;
            input.text = value;
            input.contentType = Enum.TryParse(contentName, out TMP_InputField.ContentType contentType)
                ? contentType : TMP_InputField.ContentType.Standard;
            input.lineType = Enum.TryParse(lineName, out TMP_InputField.LineType lineType)
                ? lineType : TMP_InputField.LineType.SingleLine;
            input.characterLimit = characterLimit;
            input.readOnly = readOnly;
            input.caretColor = caretColor;
            input.selectionColor = selectionColor;
            input.targetGraphic = targetGraphic;
            input.transition = transition;
            input.colors = colors;
            input.navigation = navigation;
            input.interactable = interactable;
            return input;
        }

        private static void CopyText(Text source, TextMeshProUGUI target, TMP_FontAsset font)
        {
            target.text = source.text;
            target.font = font;
            target.fontSize = source.fontSize;
            target.fontStyle = source.fontStyle switch
            {
                FontStyle.Bold => FontStyles.Bold,
                FontStyle.Italic => FontStyles.Italic,
                FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
                _ => FontStyles.Normal
            };
            target.color = source.color;
            target.alignment = source.alignment switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Midline,
                TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
                TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
                _ => TextAlignmentOptions.TopLeft
            };
            target.textWrappingMode = source.horizontalOverflow == HorizontalWrapMode.Wrap
                ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            target.overflowMode = source.verticalOverflow == VerticalWrapMode.Overflow
                ? TextOverflowModes.Overflow : TextOverflowModes.Truncate;
            target.raycastTarget = source.raycastTarget;
            target.maskable = source.maskable;
            target.enableAutoSizing = source.resizeTextForBestFit;
            if (source.resizeTextForBestFit)
            {
                target.fontSizeMin = source.resizeTextMinSize;
                target.fontSizeMax = source.resizeTextMaxSize;
            }
        }

        private static Transform Find(Transform root, string name)
        {
            var byPath = root.Find(name);
            if (byPath) return byPath;
            var result = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            return result ? result : throw new InvalidOperationException($"Login object '{name}' was not found.");
        }

        private static string RelativePath(Transform root, Transform item)
        {
            var parts = new Stack<string>();
            for (var current = item; current && current != root; current = current.parent) parts.Push(current.name);
            return string.Join("/", parts);
        }
    }
}
#endif
