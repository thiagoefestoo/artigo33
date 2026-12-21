using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Artigo33
{
    /// <summary>Presentation-only bindings for the serialized LoginScene canvas.</summary>
    public sealed class LoginSceneView : MonoBehaviour
    {
        [Header("Form")]
        [SerializeField] private InputField emailInput;
        [SerializeField] private InputField usernameInput;
        [SerializeField] private InputField passwordInput;
        [SerializeField] private Button submitButton;
        [SerializeField] private Text submitLabel;
        [SerializeField] private Button modeButton;
        [SerializeField] private Text modeLabel;
        [SerializeField] private Button passwordVisibilityButton;
        [SerializeField] private Text passwordVisibilityLabel;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text helperLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private GameObject usernameRow;
        [SerializeField] private GameObject loadingIndicator;
        [SerializeField] private RectTransform brandPanel;
        [SerializeField] private RectTransform formPanel;
        [SerializeField] private CanvasGroup brandGroup;
        [SerializeField] private Text versionLabel;
        [SerializeField] private Text buildStatusLabel;

        public event Action SubmitClicked;
        public event Action ModeClicked;

        public string Email => emailInput.text;
        public string Username => usernameInput.text;
        public string Password => passwordInput.text;
        public bool RegisterMode { get; private set; }

        private bool passwordVisible;
        private bool isBusy;
        private InputSystemUIInputModule inputModule;

        private void Awake()
        {
            // Never prefill account or password fields from serialized/local state.
            emailInput.text = string.Empty;
            usernameInput.text = string.Empty;
            passwordInput.text = string.Empty;
            ApplyBuildIdentity();
            ApplyTheme();
            submitButton.onClick.AddListener(() => SubmitClicked?.Invoke());
            modeButton.onClick.AddListener(() => ModeClicked?.Invoke());
            passwordVisibilityButton.onClick.AddListener(TogglePasswordVisibility);
            inputModule = EventSystem.current != null
                ? EventSystem.current.GetComponent<InputSystemUIInputModule>()
                : null;
            if (inputModule != null) inputModule.AssignDefaultActions();
            ClearStatus();
        }

        private void ApplyBuildIdentity()
        {
            var canvas = transform.root;
            if (!versionLabel) versionLabel = canvas.Find("Version")?.GetComponent<Text>();
            if (!buildStatusLabel) buildStatusLabel = canvas.Find("Build status")?.GetComponent<Text>();

            if (versionLabel) versionLabel.text = $"ARTIGO33  •  {Application.version}";
            if (buildStatusLabel) buildStatusLabel.text = ApiConfig.EnvironmentLabel;
        }

        public void ApplyTheme()
        {
            Artigo33UiTheme.ApplyCanvas(transform.root.gameObject);
            Artigo33UiTheme.StylePanel(formPanel);
            Artigo33UiTheme.StyleInput(emailInput);
            Artigo33UiTheme.StyleInput(usernameInput);
            Artigo33UiTheme.StyleInput(passwordInput);
            Artigo33UiTheme.StyleButton(submitButton, primary: true);
            Artigo33UiTheme.StyleButton(modeButton);
            Artigo33UiTheme.StyleButton(passwordVisibilityButton);
            var statement = brandPanel.Find("Brand statement");
            if (statement)
            {
                var rect = (RectTransform)statement;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, 130f);
                var label = statement.GetComponent<Text>();
                if (label) label.verticalOverflow = VerticalWrapMode.Overflow;
            }
            ApplyMode();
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
                ? InputField.ContentType.Standard
                : InputField.ContentType.Password;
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
