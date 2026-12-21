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
            if (Busy) GUILayout.Label("Carregando…");
            else if (!string.IsNullOrEmpty(Message)) GUILayout.Label(Message);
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
            backgroundTexture = SolidTexture(new Color(0.035f, 0.047f, 0.06f, 1f));
            panelTexture = SolidTexture(new Color(0.055f, 0.071f, 0.09f, 0.92f));
            accentTexture = SolidTexture(new Color(0.83f, 0.58f, 0.27f, 0.85f));
            buttonHoverTexture = SolidTexture(new Color(0.94f, 0.69f, 0.36f));
            buttonActiveTexture = SolidTexture(new Color(0.68f, 0.43f, 0.18f));
            inputTexture = SolidTexture(new Color(0.11f, 0.14f, 0.17f));

            panelStyle = new GUIStyle(themedSkin.box)
            {
                normal = { background = panelTexture, textColor = Color.white },
                border = new RectOffset(1, 1, 1, 1),
                padding = new RectOffset(0, 0, 0, 0)
            };
            themedSkin.box = panelStyle;

            var scale = Mathf.Clamp(Screen.height / 1080f, 0.68f, 1.15f);
            themedSkin.label = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(19f * scale),
                wordWrap = true,
                normal = { textColor = new Color(0.82f, 0.86f, 0.89f) }
            };
            themedSkin.button = new GUIStyle(themedSkin.button)
            {
                fontSize = Mathf.RoundToInt(17f * scale),
                fixedHeight = 44f * scale,
                padding = new RectOffset(12, 12, 6, 6),
                normal = { background = accentTexture, textColor = new Color(0.07f, 0.08f, 0.09f) },
                hover = { background = buttonHoverTexture, textColor = Color.black },
                active = { background = buttonActiveTexture, textColor = Color.white }
            };
            themedSkin.textField = new GUIStyle(themedSkin.textField)
            {
                fontSize = Mathf.RoundToInt(18f * scale),
                fixedHeight = 42f * scale,
                padding = new RectOffset(12, 12, 8, 8),
                normal = { textColor = Color.white, background = inputTexture }
            };

            brandStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(29f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.91f, 0.65f, 0.31f) }
            };
            eyebrowStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(12f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.50f, 0.61f, 0.69f) }
            };
            titleStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(26f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            bodyStyle = new GUIStyle(themedSkin.label)
            {
                fontSize = Mathf.RoundToInt(15f * scale),
                normal = { textColor = new Color(0.64f, 0.72f, 0.77f) }
            };
            errorStyle = new GUIStyle(bodyStyle)
            {
                normal = { textColor = new Color(1f, 0.43f, 0.35f) }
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
