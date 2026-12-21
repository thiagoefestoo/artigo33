using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class NotificationController
    {
        public bool Busy { get; private set; }
        public string Message { get; private set; }

        public async Task Run(Func<Task> action, Action onExpired = null)
        {
            if (Busy) return;
            Busy = true;
            Message = null;
            try { await action(); }
            catch (ApiException error) when (error.Status == 401 && onExpired != null) { onExpired(); }
            catch (Exception error) { Message = error.Message; }
            finally { Busy = false; }
        }

        public void Draw()
        {
            if (Busy) Artigo33WorldUi.DrawInlineStatus("Carregando…", false);
            else if (!string.IsNullOrEmpty(Message)) Artigo33WorldUi.DrawInlineStatus(Message, true);
        }
    }

    public abstract class GameScreen : MonoBehaviour
    {
        protected readonly NotificationController Notice = new();
        protected GameManager Game => GameManager.Instance;

        private GUISkin themedSkin;
        private Texture2D backgroundTexture;
        private Texture2D panelTexture;
        private Texture2D accentTexture;
        private Texture2D buttonHoverTexture;
        private Texture2D buttonActiveTexture;
        private Texture2D inputTexture;
        private GUIStyle panelStyle;
        private GUIStyle brandStyle;
        private GUIStyle eyebrowStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle errorStyle;
        private GUIStyle secondaryButtonStyle;

        protected bool SecondaryButton(string label) => GUILayout.Button(label, secondaryButtonStyle);

        protected void Expired()
        {
            Game.Characters.Clear();
            SceneLoader.Open(SceneLoader.Login);
        }

        protected void DrawPanel(string title, Action content, bool leftAligned = false)
        {
            EnsureTheme();

            var previousSkin = GUI.skin;
            var previousEnabled = GUI.enabled;
            var previousColor = GUI.color;
            var scale = Mathf.Clamp(Screen.height / 1080f, 0.68f, 1.15f);
            var width = Mathf.Min(560f * scale, Screen.width - 32f);
            var height = Screen.height - 40f * scale;
            var x = leftAligned ? 32f * scale : (Screen.width - width) * 0.5f;
            var panel = new Rect(x, 20f * scale, width, height);

            try
            {
                GUI.skin = themedSkin;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), backgroundTexture);
                GUI.DrawTexture(new Rect(0, 0, Screen.width * 0.48f, Screen.height), panelTexture);
                GUI.DrawTexture(new Rect(0, 0, 6f * scale, Screen.height), accentTexture);
                GUI.DrawTexture(new Rect(Screen.width * 0.52f, Screen.height * 0.08f, 1f, Screen.height * 0.84f), accentTexture);
                GUI.Box(panel, GUIContent.none, panelStyle);

                GUILayout.BeginArea(new Rect(panel.x + 28f * scale, panel.y + 24f * scale,
                    panel.width - 56f * scale, panel.height - 48f * scale));
                GUILayout.Label("ARTIGO33", brandStyle, GUILayout.Height(34f * scale));
                GUILayout.Label("ACESSO AO UNIVERSO", eyebrowStyle, GUILayout.Height(22f * scale));
                GUILayout.Space(12f * scale);
                GUILayout.Label(title, titleStyle, GUILayout.MinHeight(34f * scale));
                GUILayout.Space(14f * scale);

                if (Notice.Busy)
                    GUILayout.Label("Conectando ao servidor seguro...", bodyStyle);
                else if (!string.IsNullOrEmpty(Notice.Message))
                    GUILayout.Label(Notice.Message, errorStyle);

                GUI.enabled = !Notice.Busy;
                content();
                GUI.enabled = previousEnabled;
                GUILayout.EndArea();
            }
            finally
            {
                GUI.enabled = previousEnabled;
                GUI.color = previousColor;
                GUI.skin = previousSkin;
            }
        }

        private void EnsureTheme()
        {
            if (themedSkin) return;

            themedSkin = Instantiate(GUI.skin);
            backgroundTexture = SolidTexture(Artigo33UiTheme.Background);
            panelTexture = SolidTexture(new Color(Artigo33UiTheme.Panel.r, Artigo33UiTheme.Panel.g,
                Artigo33UiTheme.Panel.b, 0.96f));
            accentTexture = SolidTexture(new Color(Artigo33UiTheme.Accent.r, Artigo33UiTheme.Accent.g,
                Artigo33UiTheme.Accent.b, 0.96f));
            buttonHoverTexture = SolidTexture(Artigo33UiTheme.AccentSoft);
            buttonActiveTexture = SolidTexture(new Color(.78f, .29f, .15f));
            inputTexture = SolidTexture(Artigo33UiTheme.Input);

            panelStyle = new GUIStyle(themedSkin.box)
            {
                normal = { background = panelTexture, textColor = Artigo33UiTheme.Text },
                border = new RectOffset(1, 1, 1, 1),
                padding = new RectOffset(0, 0, 0, 0)
            };
            themedSkin.box = panelStyle;

            var scale = Mathf.Clamp(Screen.height / 1080f, 0.68f, 1.15f);
            themedSkin.label = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(19f * scale),
                wordWrap = true,
                normal = { textColor = Artigo33UiTheme.Muted }
            };
            themedSkin.button = new GUIStyle(themedSkin.button)
            {
                fontSize = Mathf.RoundToInt(17f * scale),
                fixedHeight = 44f * scale,
                padding = new RectOffset(12, 12, 6, 6),
                normal = { background = accentTexture, textColor = Artigo33UiTheme.Background },
                hover = { background = buttonHoverTexture, textColor = Artigo33UiTheme.Background },
                active = { background = buttonActiveTexture, textColor = Artigo33UiTheme.Text }
            };
            secondaryButtonStyle = new GUIStyle(themedSkin.button)
            {
                normal = { background = inputTexture, textColor = Artigo33UiTheme.Text },
                hover = { background = buttonHoverTexture, textColor = Artigo33UiTheme.Background },
                active = { background = buttonActiveTexture, textColor = Artigo33UiTheme.Text }
            };
            themedSkin.textField = new GUIStyle(themedSkin.textField)
            {
                fontSize = Mathf.RoundToInt(18f * scale),
                fixedHeight = 42f * scale,
                padding = new RectOffset(12, 12, 8, 8),
                normal = { textColor = Artigo33UiTheme.Text, background = inputTexture }
            };

            brandStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(29f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Artigo33UiTheme.Accent }
            };
            eyebrowStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(12f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Artigo33UiTheme.Muted }
            };
            titleStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(26f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Artigo33UiTheme.Text }
            };
            bodyStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(15f * scale),
                normal = { textColor = Artigo33UiTheme.Muted }
            };
            errorStyle = new GUIStyle(bodyStyle)
            {
                normal = { textColor = Artigo33UiTheme.Error }
            };
        }

        private static Texture2D SolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = "ARTIGO33 UI color"
            };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        protected virtual void OnDestroy()
        {
            if (themedSkin) Destroy(themedSkin);
            if (backgroundTexture) Destroy(backgroundTexture);
            if (panelTexture) Destroy(panelTexture);
            if (accentTexture) Destroy(accentTexture);
            if (buttonHoverTexture) Destroy(buttonHoverTexture);
            if (buttonActiveTexture) Destroy(buttonActiveTexture);
            if (inputTexture) Destroy(inputTexture);
        }
    }
}
