using System;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;

namespace Artigo33
{
    /// <summary>Non-pausing local system menu. Multiplayer simulation continues while it is open.</summary>
    public sealed class WorldSystemMenu : MonoBehaviour
    {
        enum Page { Main, Settings }
        enum SettingsPage { Video, Graphics, Audio, Controls, Gameplay }
        enum Confirmation { None, Selection, Disconnect, Quit }

        PlayerController movement;
        PlayerCameraController cameraController;
        PhoneInventoryTest phone;
        LocalPistol pistol;
        WorldPresence presence;
        Page page;
        SettingsPage settingsPage;
        Confirmation confirmation;
        Resolution[] resolutions = Array.Empty<Resolution>();
        int resolutionIndex;
        float masterVolume;
        int fpsIndex;
        static readonly int[] FpsOptions = { 30, 60, 90, 120, 144, 0 };
        static readonly string[] FpsLabels = { "30", "60", "90", "120", "144", "Sem limite" };
        static Texture2D shade;
        static Texture2D panel;
        bool open;
        bool busy;

        public bool IsOpen => open;

        public void Bind(PlayerController player, PlayerCameraController camera, PhoneInventoryTest handset,
            LocalPistol weapon, WorldPresence world)
        {
            movement = player;
            cameraController = camera;
            phone = handset;
            pistol = weapon;
            presence = world;
            resolutions = Screen.resolutions ?? Array.Empty<Resolution>();
            resolutionIndex = FindCurrentResolution();
            ApplySavedVideoSettings();
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("A33.Settings.MasterVolume", AudioListener.volume));
            AudioListener.volume = masterVolume;
            fpsIndex = Mathf.Clamp(PlayerPrefs.GetInt("A33.Settings.FpsIndex", 1), 0, FpsOptions.Length - 1);
            ApplyFps();
        }

        public void Open()
        {
            if (open || !movement) return;
            open = true;
            page = Page.Main;
            confirmation = Confirmation.None;
            GameplayInput.SetSystemMenuOpen(true);
            movement.SetInputSuspended(true);
            if (phone) phone.MenuBlocked = true;
            if (pistol) pistol.MenuOpen = true;
            if (cameraController) cameraController.SetMenuOpen(true);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            confirmation = Confirmation.None;
            GameplayInput.SetSystemMenuOpen(false);
            if (movement) movement.SetInputSuspended(false);
            if (phone) phone.MenuBlocked = false;
            if (pistol) pistol.MenuOpen = false;
            if (cameraController) cameraController.SetMenuOpen(false);
        }

        private void OnDestroy() => Close();

        public void Draw()
        {
            if (!open) return;
            EnsureTextures();
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), shade, ScaleMode.StretchToFill);
            float scale = Mathf.Clamp(Screen.height / 900f, .72f, 1.15f);
            float width = Mathf.Min(620f * scale, Screen.width - 28f);
            float height = Mathf.Min((page == Page.Settings ? 650f : 565f) * scale, Screen.height - 28f);
            var rect = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
            GUI.DrawTexture(rect, panel, ScaleMode.StretchToFill);

            var oldColor = GUI.color;
            var oldBackground = GUI.backgroundColor;
            var oldContent = GUI.contentColor;
            try
            {
                GUI.color = Artigo33UiTheme.Text;
                GUI.backgroundColor = Artigo33UiTheme.Accent;
                GUI.contentColor = Artigo33UiTheme.Text;
                GUILayout.BeginArea(new Rect(rect.x + 30f * scale, rect.y + 22f * scale,
                    rect.width - 60f * scale, rect.height - 44f * scale));
                GUILayout.Label("ARTIGO33", HeaderStyle(scale));
                GUILayout.Label($"{Application.version}  •  {ApiConfig.EnvironmentLabel}", MutedStyle(scale));
                GUILayout.Label(ConnectionText(), MutedStyle(scale));
                GUILayout.Space(16f * scale);

                if (confirmation != Confirmation.None) DrawConfirmation(scale);
                else if (page == Page.Settings) DrawSettings(scale);
                else DrawMain(scale);
                GUILayout.EndArea();
            }
            finally
            {
                GUI.color = oldColor;
                GUI.backgroundColor = oldBackground;
                GUI.contentColor = oldContent;
            }
        }

        void DrawMain(float scale)
        {
            if (Button("Continuar jogo", scale, true)) Close();
            if (Button("Configurações", scale)) { page = Page.Settings; settingsPage = SettingsPage.Video; }
            GUILayout.Space(8f * scale);
            if (Button("Voltar à seleção de personagens", scale)) confirmation = Confirmation.Selection;
            if (Button("Desconectar", scale)) confirmation = Confirmation.Disconnect;
            if (Button("Sair do jogo", scale, false, true)) confirmation = Confirmation.Quit;
            GUILayout.FlexibleSpace();
            GUILayout.Label("A cidade e os demais jogadores continuam ativos.", MutedStyle(scale));
        }

        void DrawConfirmation(float scale)
        {
            string prompt = confirmation switch
            {
                Confirmation.Selection => "Voltar à seleção? Sua sessão da conta continuará autenticada.",
                Confirmation.Disconnect => "Desconectar e voltar ao login?",
                Confirmation.Quit => "Fechar somente o cliente Artigo33?",
                _ => string.Empty
            };
            GUILayout.Label(prompt, BodyStyle(scale));
            GUILayout.Space(18f * scale);
            if (Button(busy ? "Aguarde…" : "Confirmar", scale, confirmation != Confirmation.Quit,
                    confirmation == Confirmation.Quit, !busy)) _ = ConfirmAction();
            if (!busy && Button("Cancelar", scale)) confirmation = Confirmation.None;
        }

        async Task ConfirmAction()
        {
            if (busy) return;
            busy = true;
            var action = confirmation;
            try
            {
                if (action == Confirmation.Selection)
                {
                    Close();
                    GameManager.Instance?.Characters?.Clear();
                    SceneLoader.Open(SceneLoader.Selection);
                }
                else if (action == Confirmation.Disconnect)
                {
                    try { if (GameManager.Instance?.Auth != null) await GameManager.Instance.Auth.Logout(); }
                    catch (Exception error) { Debug.LogWarning("Logout remoto indisponível: " + error.GetType().Name); }
                    finally
                    {
                        Close();
                        GameManager.Instance?.Auth?.ClearLocalSession();
                        GameManager.Instance?.Characters?.Clear();
                        SceneLoader.Open(SceneLoader.Login);
                    }
                }
                else if (action == Confirmation.Quit)
                {
                    try
                    {
                        if (GameManager.Instance?.Auth != null) await GameManager.Instance.Auth.Logout();
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("Logout remoto indisponível ao sair: " + error.GetType().Name);
                    }
                    finally
                    {
                        GameManager.Instance?.Auth?.ClearLocalSession();
                        Close();
                        Application.Quit();
                    }
                }
            }
            finally { busy = false; }
        }

        void DrawSettings(float scale)
        {
            string[] labels = { "Vídeo", "Gráficos", "Áudio", "Controles", "Gameplay" };
            GUILayout.BeginHorizontal();
            for (int i = 0; i < labels.Length; i++)
            {
                var value = (SettingsPage)i;
                if (GUILayout.Toggle(settingsPage == value, labels[i], "Button", GUILayout.Height(34f * scale)))
                    settingsPage = value;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(16f * scale);
            switch (settingsPage)
            {
                case SettingsPage.Video: DrawVideo(scale); break;
                case SettingsPage.Graphics: DrawGraphics(scale); break;
                case SettingsPage.Audio: DrawAudio(scale); break;
                case SettingsPage.Controls: DrawControls(scale); break;
                case SettingsPage.Gameplay:
                    GUILayout.Label("Não há opções de gameplay configuráveis no cliente atualmente.", BodyStyle(scale));
                    break;
            }
            GUILayout.FlexibleSpace();
            if (Button("Voltar ao menu", scale)) page = Page.Main;
        }

        void DrawVideo(float scale)
        {
            GUILayout.Label("Resolução", BodyStyle(scale));
            GUILayout.BeginHorizontal();
            if (Button("‹", scale)) SetResolutionIndex(resolutionIndex - 1);
            string current = resolutions.Length == 0 ? $"{Screen.width} × {Screen.height}" :
                $"{resolutions[resolutionIndex].width} × {resolutions[resolutionIndex].height}";
            GUILayout.Label(current, BodyStyle(scale), GUILayout.ExpandWidth(true));
            if (Button("›", scale)) SetResolutionIndex(resolutionIndex + 1);
            GUILayout.EndHorizontal();
            bool fullscreen = Screen.fullScreenMode != FullScreenMode.Windowed;
            bool next = GUILayout.Toggle(fullscreen, "Tela cheia", "Button", GUILayout.Height(42f * scale));
            if (next != fullscreen) ApplyWindowMode(next);
        }

        void DrawGraphics(float scale)
        {
            int current = QualitySettings.GetQualityLevel();
            string quality = QualitySettings.names.Length == 0 ? "Padrão" :
                QualitySettings.names[Mathf.Clamp(current, 0, QualitySettings.names.Length - 1)];
            GUILayout.Label("Qualidade: " + quality, BodyStyle(scale));
            GUILayout.BeginHorizontal();
            if (Button("Qualidade anterior", scale)) SetQuality(QualitySettings.GetQualityLevel() - 1);
            if (Button("Próxima qualidade", scale)) SetQuality(QualitySettings.GetQualityLevel() + 1);
            GUILayout.EndHorizontal();
            int fps = GUILayout.SelectionGrid(fpsIndex, FpsLabels, 3, GUILayout.Height(66f * scale));
            if (fps != fpsIndex) { fpsIndex = fps; ApplyFps(); }
            bool vsync = QualitySettings.vSyncCount != 0;
            bool next = GUILayout.Toggle(vsync, "Sincronização vertical", "Button", GUILayout.Height(42f * scale));
            if (next != vsync)
            {
                QualitySettings.vSyncCount = next ? 1 : 0;
                PlayerPrefs.SetInt("A33.Settings.VSync", next ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        void DrawAudio(float scale)
        {
            GUILayout.Label($"Volume geral  {Mathf.RoundToInt(masterVolume * 100f)}%", BodyStyle(scale));
            float next = GUILayout.HorizontalSlider(masterVolume, 0f, 1f, GUILayout.Height(34f * scale));
            if (Math.Abs(next - masterVolume) > .005f)
            {
                masterVolume = next;
                AudioListener.volume = masterVolume;
                PlayerPrefs.SetFloat("A33.Settings.MasterVolume", masterVolume);
                PlayerPrefs.Save();
            }
            GUILayout.Label("Volume separado de efeitos e música não está disponível no mixer atual.", MutedStyle(scale));
        }

        void DrawControls(float scale)
        {
            GUILayout.Label("Sensibilidade da câmera", BodyStyle(scale));
            if (cameraController)
            {
                float value = GUILayout.HorizontalSlider(cameraController.CameraSensitivity, .25f, 3f,
                    GUILayout.Height(34f * scale));
                if (Math.Abs(value - cameraController.CameraSensitivity) > .01f)
                    cameraController.SetCameraSensitivity(value);
            }
            GUILayout.Label("Movimento: W A S D  •  celular: I  •  interação: E  •  arma: TAB", MutedStyle(scale));
            GUILayout.Label("Remapeamento de teclas não está implementado.", MutedStyle(scale));
        }

        void SetResolutionIndex(int next)
        {
            if (resolutions.Length == 0) return;
            resolutionIndex = (next + resolutions.Length) % resolutions.Length;
            var value = resolutions[resolutionIndex];
            Screen.SetResolution(value.width, value.height, Screen.fullScreenMode, value.refreshRateRatio);
            PlayerPrefs.SetInt("A33.Settings.Width", value.width);
            PlayerPrefs.SetInt("A33.Settings.Height", value.height);
            PlayerPrefs.Save();
        }

        void ApplyWindowMode(bool fullscreen)
        {
            var mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.fullScreenMode = mode;
            Screen.SetResolution(Screen.width, Screen.height, mode);
            PlayerPrefs.SetInt("A33.Settings.Fullscreen", fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        static void SetQuality(int index)
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            index = (index + count) % count;
            QualitySettings.SetQualityLevel(index, true);
            PlayerPrefs.SetInt("A33.Settings.Quality", index);
            PlayerPrefs.Save();
        }

        void ApplySavedVideoSettings()
        {
            int qualityCount = QualitySettings.names.Length;
            if (qualityCount > 0)
            {
                int quality = Mathf.Clamp(PlayerPrefs.GetInt("A33.Settings.Quality", QualitySettings.GetQualityLevel()), 0, qualityCount - 1);
                QualitySettings.SetQualityLevel(quality, true);
            }
            QualitySettings.vSyncCount = PlayerPrefs.GetInt("A33.Settings.VSync", QualitySettings.vSyncCount == 0 ? 0 : 1);
            if (resolutions.Length == 0) return;
            int width = PlayerPrefs.GetInt("A33.Settings.Width", Screen.width);
            int height = PlayerPrefs.GetInt("A33.Settings.Height", Screen.height);
            bool fullscreen = PlayerPrefs.GetInt("A33.Settings.Fullscreen", Screen.fullScreenMode == FullScreenMode.Windowed ? 0 : 1) != 0;
            for (int i = 0; i < resolutions.Length; i++)
                if (resolutions[i].width == width && resolutions[i].height == height)
                {
                    resolutionIndex = i;
                    Screen.SetResolution(width, height,
                        fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed,
                        resolutions[i].refreshRateRatio);
                    return;
                }
        }

        void ApplyFps()
        {
            Application.targetFrameRate = FpsOptions[Mathf.Clamp(fpsIndex, 0, FpsOptions.Length - 1)];
            PlayerPrefs.SetInt("A33.Settings.FpsIndex", Mathf.Clamp(fpsIndex, 0, FpsOptions.Length - 1));
            QualitySettings.vSyncCount = PlayerPrefs.GetInt("A33.Settings.VSync", QualitySettings.vSyncCount == 0 ? 0 : 1);
            PlayerPrefs.Save();
        }

        int FindCurrentResolution()
        {
            for (int i = 0; i < resolutions.Length; i++)
                if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height) return i;
            return 0;
        }

        string ConnectionText()
        {
            if (!presence) return "Conexão do mundo indisponível";
            return presence.HasWorldSnapshot ? "Conexão do mundo: conectada" : "Conexão do mundo: " + presence.ConnectionStatus;
        }

        static bool Button(string label, float scale, bool primary = false, bool destructive = false, bool enabled = true)
        {
            var oldEnabled = GUI.enabled;
            var oldBackground = GUI.backgroundColor;
            GUI.enabled = oldEnabled && enabled;
            GUI.backgroundColor = destructive ? Artigo33UiTheme.Error : primary ? Artigo33UiTheme.Accent : Artigo33UiTheme.Input;
            try { return GUILayout.Button(label, GUILayout.Height(46f * scale), GUILayout.ExpandWidth(true)); }
            finally { GUI.enabled = oldEnabled; GUI.backgroundColor = oldBackground; }
        }

        static GUIStyle HeaderStyle(float scale) => new GUIStyle(GUI.skin.label)
            { fontSize = Mathf.RoundToInt(27f * scale), fontStyle = FontStyle.Bold, normal = { textColor = Artigo33UiTheme.Accent } };
        static GUIStyle BodyStyle(float scale) => new GUIStyle(GUI.skin.label)
            { fontSize = Mathf.RoundToInt(16f * scale), wordWrap = true, normal = { textColor = Artigo33UiTheme.Text } };
        static GUIStyle MutedStyle(float scale) => new GUIStyle(GUI.skin.label)
            { fontSize = Mathf.RoundToInt(13f * scale), wordWrap = true, normal = { textColor = Artigo33UiTheme.Muted } };

        static void EnsureTextures()
        {
            if (!shade)
            {
                shade = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                shade.SetPixel(0, 0, new Color(.01f, .012f, .016f, .76f));
                shade.Apply();
                panel = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                panel.SetPixel(0, 0, Artigo33UiTheme.Panel);
                panel.Apply();
            }
        }
    }
}
