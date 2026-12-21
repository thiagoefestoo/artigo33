using UnityEngine;
using UnityEngine.UI;

namespace Artigo33
{
    /// <summary>Shared presentation palette for the Artigo33 pre-world screens.</summary>
    internal static class Artigo33UiTheme
    {
        internal static readonly Color Background = Hex("#121317");
        internal static readonly Color Panel = Hex("#202126");
        internal static readonly Color Input = Hex("#272930");
        internal static readonly Color Accent = Hex("#FF683B");
        internal static readonly Color AccentSoft = Hex("#FF9164");
        internal static readonly Color Text = Hex("#F4F4F0");
        internal static readonly Color Muted = Hex("#ABB0BC");
        internal static readonly Color Positive = Hex("#63C98A");
        internal static readonly Color Error = Hex("#FF7E76");

        internal static void ApplyCanvas(GameObject root)
        {
            if (!root) return;
            foreach (var label in root.GetComponentsInChildren<Text>(true))
            {
                string name = label.name.ToLowerInvariant();
                label.color = name.Contains("underline") ? Accent :
                    name.Contains("placeholder") || name.Contains("helper") ||
                    name.Contains("description") || name.Contains("eyebrow") || name.Contains("caption")
                    ? Muted : Text;
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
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

        internal static void StyleInput(InputField input)
        {
            if (!input) return;
            if (input.GetComponent<Image>()) input.GetComponent<Image>().color = Input;
            if (input.textComponent)
            {
                input.textComponent.color = Text;
                input.textComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (input.placeholder is Text placeholder)
            {
                placeholder.color = Muted;
                placeholder.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            input.caretColor = AccentSoft;
            input.selectionColor = new Color(Accent.r, Accent.g, Accent.b, .38f);
        }

        internal static void StylePanel(RectTransform panel)
        {
            if (panel && panel.GetComponent<Image>()) panel.GetComponent<Image>().color = Panel;
        }

        internal static void StyleButton(Button button, bool primary = false, bool destructive = false)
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
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
        }

        private static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }
    }
}
