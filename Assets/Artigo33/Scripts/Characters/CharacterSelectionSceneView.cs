using System;
using UnityEngine;
using UnityEngine.UI;

namespace Artigo33
{
    public enum CharacterSelectionState
    {
        Initializing,
        LoadingCharacters,
        CharacterAvailable,
        NoCharacters,
        SessionExpired,
        ConnectionError,
        SelectionConfirmed
    }

    /// <summary>Serialized UGUI for character selection; contains no API logic.</summary>
    public sealed class CharacterSelectionSceneView : MonoBehaviour
    {
        [SerializeField] private Text characterName;
        [SerializeField] private Text levelValue;
        [SerializeField] private Text reputationValue;
        [SerializeField] private Text characterCounter;
        [SerializeField] private Text statusText;
        [SerializeField] private GameObject statusPanel;
        [SerializeField] private GameObject loadingIndicator;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button createButton;
        [SerializeField] private Text createButtonLabel;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Text deleteButtonLabel;
        [SerializeField] private Button deleteConfirmButton;
        [SerializeField] private Button deleteCancelButton;
        [SerializeField] private GameObject deleteConfirmation;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Text confirmButtonLabel;
        [SerializeField] private Image[] selectionPips;
        [SerializeField] private RectTransform actionPanel;
        [SerializeField] private GameObject detailPanel;

        public event Action PreviousClicked;
        public event Action NextClicked;
        public event Action ConfirmClicked;
        public event Action CreateClicked;
        public event Action DeleteClicked;
        public event Action DeleteConfirmed;
        public event Action DeleteCancelled;
        public event Action RefreshClicked;
        public event Action BackClicked;

        private CharacterSelectionState state = CharacterSelectionState.Initializing;
        private bool busy;
        private bool hasCharacter;
        private bool characterLimitReached;
        private bool deleteConfirmationVisible;
        private int characterCount;
        private Text backButtonLabel;

        private void Awake()
        {
            ApplyTheme();
            previousButton.onClick.AddListener(() => PreviousClicked?.Invoke());
            nextButton.onClick.AddListener(() => NextClicked?.Invoke());
            confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke());
            createButton.onClick.AddListener(() => CreateClicked?.Invoke());
            deleteButton.onClick.AddListener(() => DeleteClicked?.Invoke());
            deleteConfirmButton.onClick.AddListener(() => DeleteConfirmed?.Invoke());
            deleteCancelButton.onClick.AddListener(() => DeleteCancelled?.Invoke());
            refreshButton.onClick.AddListener(() => RefreshClicked?.Invoke());
            backButton.onClick.AddListener(() => BackClicked?.Invoke());
            backButtonLabel = backButton.GetComponentInChildren<Text>();
            ShowDeleteConfirmation(false);
            Render(CharacterSelectionState.Initializing, null, 0, 0, false, false);
            SetStatus("Preparando a seleção de personagens…", false);
        }

        public void ApplyTheme()
        {
            Artigo33UiTheme.ApplyCanvas(transform.root.gameObject);
            Artigo33UiTheme.StylePanel(detailPanel ? detailPanel.GetComponent<RectTransform>() : null);
            Artigo33UiTheme.StylePanel(statusPanel ? statusPanel.GetComponent<RectTransform>() : null);
            Artigo33UiTheme.StylePanel(deleteConfirmation ? deleteConfirmation.GetComponent<RectTransform>() : null);
            Artigo33UiTheme.StyleButton(previousButton);
            Artigo33UiTheme.StyleButton(nextButton);
            Artigo33UiTheme.StyleButton(confirmButton, primary: true);
            Artigo33UiTheme.StyleButton(createButton);
            Artigo33UiTheme.StyleButton(deleteButton, destructive: true);
            Artigo33UiTheme.StyleButton(deleteConfirmButton, destructive: true);
            Artigo33UiTheme.StyleButton(deleteCancelButton);
            Artigo33UiTheme.StyleButton(refreshButton);
            Artigo33UiTheme.StyleButton(backButton);
            for (int i = 0; i < selectionPips.Length; i++)
                selectionPips[i].color = i == 0 ? Artigo33UiTheme.Accent : Artigo33UiTheme.Muted;
        }

        private void OnDestroy()
        {
            previousButton.onClick.RemoveAllListeners();
            nextButton.onClick.RemoveAllListeners();
            confirmButton.onClick.RemoveAllListeners();
            createButton.onClick.RemoveAllListeners();
            deleteButton.onClick.RemoveAllListeners();
            deleteConfirmButton.onClick.RemoveAllListeners();
            deleteCancelButton.onClick.RemoveAllListeners();
            refreshButton.onClick.RemoveAllListeners();
            backButton.onClick.RemoveAllListeners();
        }

        private void Update()
        {
            bool compact = (float)Screen.width / Mathf.Max(1, Screen.height) < 1.48f;
            actionPanel.anchorMin = actionPanel.anchorMax = compact ? new Vector2(0.72f, 0.5f) : new Vector2(0.82f, 0.5f);
            detailPanel.SetActive(!compact);
        }

        public void Render(CharacterSelectionState nextState, CharacterData character, int index, int count,
            bool isBusy, bool atLimit)
        {
            state = nextState;
            busy = isBusy;
            hasCharacter = character != null;
            characterCount = count;
            characterLimitReached = atLimit;

            characterName.text = character != null ? character.name : StateTitle(nextState);
            levelValue.text = character != null ? character.level.ToString("00") : "—";
            reputationValue.text = character != null ? character.reputation.ToString("N0") : "—";
            characterCounter.text = count > 0
                ? $"PERSONAGEM {index + 1:00}  /  {count:00}"
                : nextState == CharacterSelectionState.NoCharacters ? "0 / 3 PERSONAGENS"
                    : nextState == CharacterSelectionState.SessionExpired || nextState == CharacterSelectionState.ConnectionError
                        ? "DADOS INDISPONÍVEIS" : "PERSONAGEM  /  03";

            confirmButtonLabel.text = nextState == CharacterSelectionState.SelectionConfirmed
                ? "SELEÇÃO CONFIRMADA"
                : busy ? "AGUARDE" : "ENTRAR NO MUNDO";
            createButtonLabel.text = atLimit ? "LIMITE DE 3 ATINGIDO" : "CRIAR PERSONAGEM";
            deleteButtonLabel.text = deleteConfirmationVisible ? "CONFIRME OU CANCELE" : "EXCLUIR PERSONAGEM";
            if (backButtonLabel != null)
                backButtonLabel.text = nextState == CharacterSelectionState.SessionExpired ||
                    nextState == CharacterSelectionState.ConnectionError ? "VOLTAR AO LOGIN" : "VOLTAR";

            loadingIndicator.SetActive(nextState == CharacterSelectionState.LoadingCharacters ||
                (busy && nextState != CharacterSelectionState.SelectionConfirmed));
            deleteButton.gameObject.SetActive(hasCharacter && nextState == CharacterSelectionState.CharacterAvailable);
            deleteConfirmation.SetActive(deleteConfirmationVisible && hasCharacter &&
                nextState == CharacterSelectionState.CharacterAvailable);

            for (int i = 0; i < selectionPips.Length; i++)
            {
                bool active = i < count;
                selectionPips[i].gameObject.SetActive(active);
                selectionPips[i].color = i == index ? Artigo33UiTheme.Accent : Artigo33UiTheme.Muted;
            }

            ApplyControlState();
        }

        public void SetStatus(string message, bool error)
        {
            statusText.text = message ?? string.Empty;
            statusText.color = error ? Artigo33UiTheme.Error : Artigo33UiTheme.Positive;
            statusPanel.SetActive(!string.IsNullOrWhiteSpace(message));
        }

        public void ShowDeleteConfirmation(bool show)
        {
            deleteConfirmationVisible = show;
            deleteConfirmation.SetActive(show);
            ApplyControlState();
        }

        private static string StateTitle(CharacterSelectionState current)
        {
            switch (current)
            {
                case CharacterSelectionState.Initializing: return "AGUARDANDO CONTA";
                case CharacterSelectionState.LoadingCharacters: return "CARREGANDO";
                case CharacterSelectionState.NoCharacters: return "SEM PERSONAGENS";
                case CharacterSelectionState.SessionExpired: return "SESSÃO EXPIRADA";
                case CharacterSelectionState.ConnectionError: return "INDISPONÍVEL";
                case CharacterSelectionState.SelectionConfirmed: return "SELECIONADO";
                default: return string.Empty;
            }
        }

        private void ApplyControlState()
        {
            bool available = state == CharacterSelectionState.CharacterAvailable;
            bool noCharacters = state == CharacterSelectionState.NoCharacters;
            bool canNavigateAwayDuringLoad = state == CharacterSelectionState.LoadingCharacters;

            previousButton.interactable = nextButton.interactable = !busy && available && characterCount > 1;
            confirmButton.interactable = !busy && available && hasCharacter;
            createButton.interactable = !busy && (noCharacters || available) && !characterLimitReached;
            deleteButton.interactable = !busy && available && hasCharacter && !deleteConfirmationVisible;
            deleteConfirmButton.interactable = deleteCancelButton.interactable = !busy;
            refreshButton.interactable = !busy && state != CharacterSelectionState.Initializing &&
                state != CharacterSelectionState.SessionExpired;
            backButton.interactable = !busy || canNavigateAwayDuringLoad;
        }
    }
}
