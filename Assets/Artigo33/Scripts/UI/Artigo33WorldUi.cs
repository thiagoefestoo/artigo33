using System;
using System.Collections.Generic;
using UnityEngine;

namespace Artigo33
{
    /// <summary>Shared IMGUI styles and interaction prompts for interfaces rendered over the world.</summary>
    internal static class Artigo33WorldUi
    {
        static GUISkin skin;
        static Texture2D panelTexture, cardTexture, accentTexture, accentHoverTexture, accentPressedTexture;
        static Texture2D secondaryTexture, secondaryHoverTexture, dangerTexture, keyTexture;
        static GUIStyle panelStyle, cardStyle, primaryButton, secondaryButton, dangerButton, keyStyle;
        static GUIStyle promptText, promptSubtext, titleStyle, statusStyle, errorStyle, positiveStyle;
        static float lastScale;

        internal readonly struct Scope : IDisposable
        {
            readonly GUISkin previous;
            readonly Color background, content, color;
            internal Scope(GUISkin previous)
            {
                this.previous = previous;
                background = GUI.backgroundColor;
                content = GUI.contentColor;
                color = GUI.color;
            }
            public void Dispose()
            {
                GUI.skin = previous;
                GUI.backgroundColor = background;
                GUI.contentColor = content;
                GUI.color = color;
            }
        }

        internal static Scope Begin()
        {
            Ensure();
            RefreshScale();
            var scope = new Scope(GUI.skin);
            GUI.skin = skin;
            GUI.backgroundColor = Color.white;
            GUI.contentColor = Artigo33UiTheme.Text;
            GUI.color = Color.white;
            return scope;
        }

        internal static GUIStyle Panel => panelStyle;
        internal static GUIStyle Card => cardStyle;
        internal static GUIStyle Title => titleStyle;
        internal static GUIStyle Status => statusStyle;
        internal static GUIStyle Positive => positiveStyle;
        internal static GUIStyle Key => keyStyle;
        internal static GUIStyle Primary => primaryButton;
        internal static GUIStyle Secondary => secondaryButton;
        internal static GUIStyle Danger => dangerButton;

        internal static bool Button(string text, bool primary = false, bool destructive = false,
            bool enabled = true, params GUILayoutOption[] options)
        {
            var previous = GUI.enabled;
            var previousColor = GUI.color;
            GUI.enabled = previous && enabled;
            if (!enabled) GUI.color = new Color(.58f, .60f, .63f, 1f);
            try { return GUILayout.Button(text, destructive ? dangerButton : primary ? primaryButton : secondaryButton, options); }
            finally { GUI.enabled = previous; GUI.color = previousColor; }
        }

        internal static void DrawOverlay(Color color)
        {
            Ensure();
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        internal static void DrawPanel(Rect rect)
        {
            Ensure();
            GUI.Box(rect, GUIContent.none, panelStyle);
        }

        internal static void DrawPrompt(Rect rect, string key, string title, string subtitle = null)
        {
            Ensure();
            GUI.Box(rect, GUIContent.none, cardStyle);
            float scale = Mathf.Clamp(Screen.height / 900f, .68f, 1.25f);
            float keyWidth = Mathf.Clamp(42f * scale, 31f, 54f);
            var keyRect = new Rect(rect.x + 10f * scale, rect.y + 8f * scale, keyWidth, rect.height - 16f * scale);
            GUI.Box(keyRect, key, keyStyle);
            float textX = keyRect.xMax + 11f * scale;
            float available = Mathf.Max(70f, rect.xMax - textX - 9f * scale);
            var titleRect = new Rect(textX, rect.y + (subtitle == null ? 0 : 3f * scale), available,
                subtitle == null ? rect.height : rect.height * .56f);
            GUI.Label(titleRect, title, promptText);
            if (!string.IsNullOrEmpty(subtitle))
                GUI.Label(new Rect(textX, rect.y + rect.height * .53f, available, rect.height * .40f), subtitle, promptSubtext);
        }

        internal static void DrawStatus(Rect rect, string text, bool error = false)
        {
            Ensure();
            GUI.Box(rect, GUIContent.none, cardStyle);
            GUI.Label(new Rect(rect.x + 12, rect.y + 4, rect.width - 24, rect.height - 8), text,
                error ? errorStyle : statusStyle);
        }

        internal static void DrawInlineStatus(string text, bool error)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            using (Begin())
            {
                GUILayout.BeginHorizontal(cardStyle);
                GUILayout.Label(error ? "!" : "✓", error ? errorStyle : positiveStyle,
                    GUILayout.Width(24), GUILayout.MinHeight(24));
                GUILayout.Label(text, error ? errorStyle : statusStyle, GUILayout.ExpandWidth(true));
                GUILayout.EndHorizontal();
            }
        }

        static void Ensure()
        {
            if (skin) return;
            skin = UnityEngine.Object.Instantiate(GUI.skin);
            skin.name = "ARTIGO33 World UI (runtime)";
            skin.font = Resources.GetBuiltinResource<Font>(Artigo33UiTheme.RuntimeFontResource);
            float scale = Mathf.Clamp(Screen.height / 900f, .68f, 1.25f);
            panelTexture = Rounded(Artigo33UiTheme.Panel);
            cardTexture = Rounded(Artigo33UiTheme.Card);
            accentTexture = Rounded(Artigo33UiTheme.Accent);
            accentHoverTexture = Rounded(Artigo33UiTheme.AccentSoft);
            accentPressedTexture = Rounded(Artigo33UiTheme.AccentPressed);
            secondaryTexture = Rounded(Artigo33UiTheme.Input);
            secondaryHoverTexture = Rounded(Artigo33UiTheme.SecondaryHover);
            dangerTexture = Rounded(Artigo33UiTheme.Error);
            keyTexture = Rounded(Artigo33UiTheme.Accent);

            panelStyle = new GUIStyle(skin.box) { normal = { background = panelTexture, textColor = Artigo33UiTheme.Text }, padding = new RectOffset(14, 14, 12, 12), border = new RectOffset(8, 8, 8, 8) };
            cardStyle = new GUIStyle(skin.box) { normal = { background = cardTexture, textColor = Artigo33UiTheme.Text }, padding = new RectOffset(12, 12, 10, 10), border = new RectOffset(8, 8, 8, 8) };
            skin.box = panelStyle;
            skin.window = new GUIStyle(panelStyle);
            skin.label = new GUIStyle(skin.label) { font = skin.font, fontSize = Mathf.RoundToInt(15 * scale), wordWrap = true, normal = { textColor = Artigo33UiTheme.Text } };
            skin.button = MakeButton(secondaryTexture, secondaryHoverTexture, accentPressedTexture, Artigo33UiTheme.Text, scale);
            skin.toggle = new GUIStyle(skin.toggle) { font = skin.font, fontSize = Mathf.RoundToInt(15 * scale), normal = { textColor = Artigo33UiTheme.Text }, onNormal = { textColor = Artigo33UiTheme.AccentSoft } };
            skin.textField = new GUIStyle(skin.textField) { font = skin.font, fontSize = Mathf.RoundToInt(15 * scale), fixedHeight = 38 * scale, normal = { background = cardTexture, textColor = Artigo33UiTheme.Text }, padding = new RectOffset(10, 10, 7, 7) };

            primaryButton = MakeButton(accentTexture, accentHoverTexture, accentPressedTexture, Artigo33UiTheme.Background, scale);
            secondaryButton = MakeButton(secondaryTexture, secondaryHoverTexture, accentPressedTexture, Artigo33UiTheme.Text, scale);
            dangerButton = MakeButton(dangerTexture, Rounded(new Color(1f, .52f, .48f)), Rounded(new Color(.66f, .16f, .16f)), Artigo33UiTheme.Background, scale);
            keyStyle = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(17 * scale), fontStyle = FontStyle.Bold, normal = { background = keyTexture, textColor = Artigo33UiTheme.Background }, border = new RectOffset(8, 8, 8, 8), padding = new RectOffset(3, 3, 0, 0) };
            promptText = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(16 * scale), fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = Artigo33UiTheme.Text } };
            promptSubtext = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(12 * scale), wordWrap = true, normal = { textColor = Artigo33UiTheme.Muted } };
            titleStyle = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(24 * scale), fontStyle = FontStyle.Bold, normal = { textColor = Artigo33UiTheme.Text } };
            statusStyle = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(13 * scale), wordWrap = true, normal = { textColor = Artigo33UiTheme.Muted } };
            errorStyle = new GUIStyle(statusStyle) { normal = { textColor = Artigo33UiTheme.Error } };
            positiveStyle = new GUIStyle(statusStyle) { fontStyle = FontStyle.Bold, normal = { textColor = Artigo33UiTheme.Positive } };
            var namedButton = new GUIStyle(secondaryButton) { name = "Button" };
            var styles = new List<GUIStyle>(skin.customStyles ?? Array.Empty<GUIStyle>()) { namedButton };
            skin.customStyles = styles.ToArray();
        }

        static void RefreshScale()
        {
            float scale = Mathf.Clamp(Screen.height / 900f, .68f, 1.25f);
            if (Mathf.Abs(scale - lastScale) < .01f) return;
            lastScale = scale;
            if (skin) { skin.label.fontSize = Mathf.RoundToInt(15 * scale); skin.textField.fontSize = Mathf.RoundToInt(15 * scale); skin.textField.fixedHeight = 38 * scale; }
            if (primaryButton != null) primaryButton.fontSize = secondaryButton.fontSize = dangerButton.fontSize = Mathf.RoundToInt(14 * scale);
            if (primaryButton != null) primaryButton.fixedHeight = secondaryButton.fixedHeight = dangerButton.fixedHeight = 42 * scale;
            if (keyStyle != null) keyStyle.fontSize = Mathf.RoundToInt(17 * scale);
            if (promptText != null) promptText.fontSize = Mathf.RoundToInt(16 * scale);
            if (promptSubtext != null) promptSubtext.fontSize = Mathf.RoundToInt(12 * scale);
            if (titleStyle != null) titleStyle.fontSize = Mathf.RoundToInt(24 * scale);
            if (statusStyle != null) errorStyle.fontSize = statusStyle.fontSize = Mathf.RoundToInt(13 * scale);
            if (positiveStyle != null) positiveStyle.fontSize = Mathf.RoundToInt(13 * scale);
        }

        static GUIStyle MakeButton(Texture2D normal, Texture2D hover, Texture2D active, Color text, float scale) =>
            new GUIStyle(GUI.skin.button)
            {
                font = Resources.GetBuiltinResource<Font>(Artigo33UiTheme.RuntimeFontResource),
                fontSize = Mathf.RoundToInt(14 * scale), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter, wordWrap = true,
                fixedHeight = 42 * scale, padding = new RectOffset(9, 9, 5, 5),
                border = new RectOffset(8, 8, 8, 8),
                normal = { background = normal, textColor = text },
                hover = { background = hover, textColor = text },
                active = { background = active, textColor = Artigo33UiTheme.Text },
                focused = { background = hover, textColor = text },
                onNormal = { background = normal, textColor = text },
                onHover = { background = hover, textColor = text },
                onActive = { background = active, textColor = Artigo33UiTheme.Text },
                onFocused = { background = hover, textColor = text }
            };

        static Texture2D Rounded(Color color)
        {
            const int size = 32;
            const float radius = 7f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ARTIGO33 rounded world UI",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x < radius ? radius : x >= size - radius ? size - radius - 1 : x;
                float cy = y < radius ? radius : y >= size - radius ? size - radius - 1 : y;
                bool corner = (x < radius || x >= size - radius) && (y < radius || y >= size - radius);
                float distance = corner ? Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) : 0;
                var pixel = color;
                pixel.a *= corner ? Mathf.Clamp01(radius + .5f - distance) : 1f;
                pixels[y * size + x] = pixel;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
