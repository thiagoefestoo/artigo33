using UnityEngine;
using UnityEngine.UI;

namespace Artigo33
{
    /// <summary>Shared presentation palette for the Artigo33 pre-world screens.</summary>
    public static class Artigo33UiTheme
    {
        public static readonly Color Background = Hex("#121317");
        public static readonly Color Panel = Hex("#202126");
        public static readonly Color Card = Hex("#272930");
        public static readonly Color Input = Hex("#272930");
        public static readonly Color Border = Hex("#3A3C44");
        public static readonly Color Accent = Hex("#FF683B");
        public static readonly Color AccentSoft = Hex("#FF9164");
        public static readonly Color AccentPressed = Hex("#C74324");
        public static readonly Color AccentDisabled = Hex("#4A3430");
        public static readonly Color Text = Hex("#F4F4F0");
        public static readonly Color Muted = Hex("#ABB0BC");
        public static readonly Color Positive = Hex("#63C98A");
        public static readonly Color Error = Hex("#FF7E76");
        public static readonly Color Warning = Hex("#F2C46D");
        public static readonly Color SecondaryHover = Hex("#3B3D45");
        public const string RuntimeFontResource = "LegacyRuntime.ttf";
        public const string ItemIconResourcePath = "InventoryIcons/";
        public const float SpaceExtraSmall = 4f;
        public const float SpaceSmall = 8f;
        public const float SpaceMedium = 12f;
        public const float SpaceLarge = 20f;
        public const float RadiusSmall = 8f;
        public const float RadiusMedium = 14f;
        public const float RadiusLarge = 22f;

        public static void ApplyCanvas(GameObject root)
        {
            if (!root) return;
            foreach (var label in root.GetComponentsInChildren<Text>(true))
            {
                string name = label.name.ToLowerInvariant();
                label.color = name.Contains("underline") ? Accent :
                    name.Contains("placeholder") || name.Contains("helper") ||
                    name.Contains("description") || name.Contains("eyebrow") || name.Contains("caption")
                    ? Muted : Text;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                string name = image.name.ToLowerInvariant();
                Color color = image.color;
                if (name.Contains("panel"))
                {
                    Color panel = Panel;
                    panel.a = color.a;
                    image.color = panel;
                }
                else if (name.Contains("tile"))
                {
                    Color tile = Input;
                    tile.a = color.a;
                    image.color = tile;
                }
                else if (color.b > color.r * 1.2f && color.b > color.g * 1.03f && color.b > .08f)
                {
                    float alpha = color.a;
                    float brightness = Mathf.Max(color.r, color.g, color.b);
                    Color replacement = brightness > .62f ? AccentSoft :
                        brightness > .3f ? Accent : Panel;
                    replacement.a = alpha;
                    image.color = replacement;
                }
            }
        }

        public static void StyleInput(InputField input)
        {
            if (!input) return;
            if (input.GetComponent<Image>()) input.GetComponent<Image>().color = Input;
            if (input.textComponent)
            {
                input.textComponent.color = Text;
                input.textComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (input.placeholder is Text placeholder)
            {
                placeholder.color = Muted;
                placeholder.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            input.caretColor = AccentSoft;
            input.selectionColor = new Color(Accent.r, Accent.g, Accent.b, .38f);
        }

        public static void StylePanel(RectTransform panel)
        {
            if (panel && panel.GetComponent<Image>()) panel.GetComponent<Image>().color = Panel;
        }

        public static void StyleButton(Button button, bool primary = false, bool destructive = false)
        {
            if (!button) return;
            var image = button.targetGraphic as Image;
            if (image) image.color = destructive ? Error : primary ? Accent : Input;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, .82f);
            colors.pressedColor = new Color(.78f, .78f, .78f, 1f);
            colors.selectedColor = new Color(1f, 1f, 1f, .9f);
            colors.disabledColor = new Color(.55f, .55f, .55f, .5f);
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>(true);
            if (label)
            {
                label.color = primary || destructive ? Background : Text;
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }
    }
}
