using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Artigo33
{
    /// <summary>Presentation-only bindings for the serialized LoginScene canvas.</summary>
    public sealed class LoginSceneView : MonoBehaviour
    {
        [Header("Form")]
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField usernameInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button submitButton;
        [SerializeField] private TMP_Text submitLabel;
        [SerializeField] private Button modeButton;
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private Button passwordVisibilityButton;
        [SerializeField] private TMP_Text passwordVisibilityLabel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text helperLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private GameObject usernameRow;
        [SerializeField] private GameObject loadingIndicator;
        [SerializeField] private RectTransform brandPanel;
        [SerializeField] private RectTransform formPanel;
        [SerializeField] private CanvasGroup brandGroup;
        [SerializeField] private TMP_Text versionLabel;
        [SerializeField] private TMP_Text buildStatusLabel;

        public event Action SubmitClicked;
        public event Action ModeClicked;

        public string Email => emailInput.text;
        public string Username => usernameInput.text;
        public string Password => passwordInput.text;
        public bool RegisterMode { get; private set; }

        private bool passwordVisible;
        private bool isBusy;
        private InputSystemUIInputModule inputModule;
        private TMP_FontAsset sdfFont;

        private void Awake()
        {
            // Never prefill account or password fields from serialized/local state.
            emailInput.text = string.Empty;
            usernameInput.text = string.Empty;
            passwordInput.text = string.Empty;
            ApplyBuildIdentity();
            ApplyTheme();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            LogLoginRenderDiagnostics();
#endif
            submitButton.onClick.AddListener(() => SubmitClicked?.Invoke());
            modeButton.onClick.AddListener(() => ModeClicked?.Invoke());
            passwordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            inputModule = EventSystem.current != null
                ? EventSystem.current.GetComponent<InputSystemUIInputModule>()
                : null;
            if (inputModule != null) inputModule.AssignDefaultActions();
            ClearStatus();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void LogLoginRenderDiagnostics()
        {
            var display = Display.main;
            var canvas = transform.root.GetComponentInChildren<Canvas>(true);
            var camera = Camera.main;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            string quality = QualitySettings.names.Length == 0
                ? "unknown"
                : QualitySettings.names[Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, QualitySettings.names.Length - 1)];
            Debug.Log($"[A33LoginRender] display={display.systemWidth}x{display.systemHeight}; " +
                $"screen={Screen.width}x{Screen.height}; currentMode={Screen.fullScreenMode}; " +
                $"currentResolution={Screen.currentResolution.width}x{Screen.currentResolution.height}; " +
                $"dpi={Screen.dpi:0.##}; canvasMode={(canvas ? canvas.renderMode.ToString() : "missing")}; " +
                $"canvasScale={(canvas ? canvas.scaleFactor : 0):0.####}; " +
                $"canvasPixelPerfect={(canvas && canvas.pixelPerfect)}; " +
                $"canvasCameraTargetTexture={(canvas && canvas.worldCamera && canvas.worldCamera.targetTexture != null)}; " +
                $"mainCameraTargetTexture={(camera && camera.targetTexture != null)}; " +
                $"dynamicResolution={(camera && camera.allowDynamicResolution)}; " +
                $"quality={quality}; urpRenderScale={(pipeline ? pipeline.renderScale : 0):0.####}; " +
                $"dpiScale={QualitySettings.resolutionScalingFixedDPIFactor:0.####}; " +
                $"graphics={SystemInfo.graphicsDeviceType}");
        }
#endif

        private void ApplyBuildIdentity()
        {
            var canvas = transform.root;
            if (!versionLabel) versionLabel = canvas.Find("Version")?.GetComponent<TMP_Text>();
            if (!buildStatusLabel) buildStatusLabel = canvas.Find("Build status")?.GetComponent<TMP_Text>();

            if (versionLabel) versionLabel.text = $"ARTIGO33  •  {Application.version}";
            if (buildStatusLabel) buildStatusLabel.text = ApiConfig.EnvironmentLabel;
        }

        public void ApplyTheme()
        {
            Artigo33UiTheme.ApplyCanvas(transform.root.gameObject);
            Artigo33UiTheme.StylePanel(formPanel);
            sdfFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ??
                TMP_Settings.defaultFontAsset;
            foreach (var label in transform.root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (sdfFont) label.font = sdfFont;
                string name = label.name.ToLowerInvariant();
                label.color = name.Contains("underline") ? Artigo33UiTheme.Accent :
                    name.Contains("placeholder") || name.Contains("helper") || name.Contains("description") ||
                    name.Contains("eyebrow") || name.Contains("caption")
                        ? Artigo33UiTheme.Muted : Artigo33UiTheme.Text;
            }
            StyleInput(emailInput);
            StyleInput(usernameInput);
            StyleInput(passwordInput);
            Artigo33UiTheme.StyleButton(submitButton, primary: true);
            Artigo33UiTheme.StyleButton(modeButton);
            Artigo33UiTheme.StyleButton(passwordVisibilityButton);
            // Keep the approved high-contrast white, bold CTA label over the orange button.
            submitLabel.color = Artigo33UiTheme.Text;
            submitLabel.fontStyle = FontStyles.Bold;
            modeLabel.color = Artigo33UiTheme.Text;
            passwordVisibilityLabel.color = Artigo33UiTheme.Text;
            var statement = brandPanel.GetComponentsInChildren<TMP_Text>(true)
                .FirstOrDefault(label => label.name == "Brand statement");
            if (statement)
            {
                var rect = statement.rectTransform;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, 130f);
                statement.overflowMode = TextOverflowModes.Overflow;
                // The legacy UGUI label used lineSpacing=3. TMP's line spacing is additive,
                // so use paragraph spacing in font units to retain the original visual gap.
                statement.paragraphSpacing = 230f;
                statement.fontStyle = FontStyles.Bold;
            }
            ApplyMode();
        }

        private void StyleInput(TMP_InputField input)
        {
            if (!input) return;
            if (input.GetComponent<Image>()) input.GetComponent<Image>().color = Artigo33UiTheme.Input;
            if (input.textComponent)
            {
                input.textComponent.color = Artigo33UiTheme.Text;
                if (sdfFont) input.textComponent.font = sdfFont;
            }
            if (input.placeholder is TMP_Text placeholder)
            {
                placeholder.color = Artigo33UiTheme.Muted;
                if (sdfFont) placeholder.font = sdfFont;
            }
            input.caretColor = Artigo33UiTheme.AccentSoft;
            input.selectionColor = new Color(Artigo33UiTheme.Accent.r, Artigo33UiTheme.Accent.g,
                Artigo33UiTheme.Accent.b, .38f);
        }

        private void OnDestroy()
        {
            submitButton.onClick.RemoveAllListeners();
            modeButton.onClick.RemoveAllListeners();
            passwordVisibilityButton.onClick.RemoveAllListeners();
            if (inputModule != null) inputModule.UnassignActions();
        }

        private void Update() => ApplyResponsiveLayout();

        public void ToggleMode()
        {
            RegisterMode = !RegisterMode;
            passwordInput.text = string.Empty;
            ClearStatus();
            ApplyMode();
        }

        public void SetBusy(bool busy)
        {
            isBusy = busy;
            emailInput.interactable = !busy;
            UpdateUsernameInteractivity();
            passwordInput.interactable = !busy;
            submitButton.interactable = !busy;
            modeButton.interactable = !busy;
            passwordVisibilityButton.interactable = !busy;
            loadingIndicator.SetActive(busy);
            submitLabel.text = busy ? "AGUARDE" : RegisterMode ? "CRIAR CONTA" : "ENTRAR";
        }

        public void SetStatus(string message, bool isError)
        {
            statusLabel.text = message ?? string.Empty;
            statusLabel.color = isError ? Artigo33UiTheme.Error : Artigo33UiTheme.Positive;
            statusLabel.transform.parent.gameObject.SetActive(!string.IsNullOrWhiteSpace(message));
        }

        public void ClearStatus() => SetStatus(string.Empty, false);

        public void ClearPassword() => passwordInput.text = string.Empty;

        private void TogglePasswordVisibility()
        {
            passwordVisible = !passwordVisible;
            passwordInput.contentType = passwordVisible
                ? TMP_InputField.ContentType.Standard
                : TMP_InputField.ContentType.Password;
            passwordInput.ForceLabelUpdate();
            passwordVisibilityLabel.text = passwordVisible ? "OCULTAR" : "MOSTRAR";
            passwordInput.ActivateInputField();
        }

        private void UpdateUsernameInteractivity() =>
            usernameInput.interactable = RegisterMode && !isBusy;

        private void ApplyMode()
        {
            UpdateUsernameInteractivity();
            usernameRow.SetActive(RegisterMode);
            titleLabel.text = RegisterMode ? "Crie sua conta" : "Acesse sua conta";
            helperLabel.text = RegisterMode
                ? "Seu acesso ao universo ARTIGO33 começa aqui."
                : "Entre para continuar sua jornada no universo online.";
            submitLabel.text = RegisterMode ? "CRIAR CONTA" : "ENTRAR";
            modeLabel.text = RegisterMode ? "JÁ TENHO UMA CONTA  ·  ENTRAR" : "NOVO POR AQUI?  ·  CRIAR CONTA";
        }

        private void ApplyResponsiveLayout()
        {
            // At narrow aspect ratios, center the form and hide the decorative brand panel.
            bool compact = (float)Screen.width / Mathf.Max(1, Screen.height) < 1.48f;
            brandGroup.alpha = compact ? 0f : 1f;
            brandGroup.interactable = !compact;
            brandGroup.blocksRaycasts = !compact;
            formPanel.anchorMin = compact ? new Vector2(0.5f, 0.5f) : new Vector2(0.73f, 0.5f);
            formPanel.anchorMax = formPanel.anchorMin;
            formPanel.anchoredPosition = Vector2.zero;
            brandPanel.gameObject.SetActive(!compact);
        }
    }
}
