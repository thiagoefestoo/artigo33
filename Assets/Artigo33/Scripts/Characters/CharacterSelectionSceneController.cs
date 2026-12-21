using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    /// <summary>Owns API-backed character selection while the view remains presentation-only.</summary>
    public sealed class CharacterSelectionSceneController : MonoBehaviour
    {
        private static readonly TimeSpan CharacterLoadDeadline = TimeSpan.FromSeconds(20);

        [SerializeField] private CharacterSelectionSceneView view;
        [SerializeField] private CharacterPreviewController preview;

        private CharacterData[] characters = Array.Empty<CharacterData>();
        private int selectedIndex;
        private CharacterSelectionState state = CharacterSelectionState.Initializing;
        private bool busy;
        private string pendingDeleteId;

        private void OnEnable()
        {
            view.PreviousClicked += Previous;
            view.NextClicked += Next;
            view.ConfirmClicked += Confirm;
            view.CreateClicked += Create;
            view.DeleteClicked += RequestDelete;
            view.DeleteConfirmed += Delete;
            view.DeleteCancelled += CancelDelete;
            view.RefreshClicked += Refresh;
            view.BackClicked += ReturnToLogin;
        }

        private void OnDisable()
        {
            if (view == null) return;
            view.PreviousClicked -= Previous;
            view.NextClicked -= Next;
            view.ConfirmClicked -= Confirm;
            view.CreateClicked -= Create;
            view.DeleteClicked -= RequestDelete;
            view.DeleteConfirmed -= Delete;
            view.DeleteCancelled -= CancelDelete;
            view.RefreshClicked -= Refresh;
            view.BackClicked -= ReturnToLogin;
        }

        private async void Start()
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("Artigo33.AnimationPreview.Active", false)) return;
#endif
            // Only a character returned by the server may show the selection preview.
            preview.Show(null);
            Render();
            await LoadCharacters();
        }

        private async Task LoadCharacters()
        {
            if (busy) return;
            busy = true;
            pendingDeleteId = null;
            view.ShowDeleteConfirmation(false);
            state = CharacterSelectionState.LoadingCharacters;
            view.SetStatus("CARREGANDO PERSONAGENS DA CONTA…", false);
            Render();

            try
            {
                characters = await FetchCharactersWithDeadline();
                if (!this) return;
                selectedIndex = characters.Length == 0 ? 0 : Mathf.Clamp(selectedIndex, 0, characters.Length - 1);
                state = characters.Length == 0
                    ? CharacterSelectionState.NoCharacters
                    : CharacterSelectionState.CharacterAvailable;
                view.SetStatus(characters.Length == 0
                    ? "Você ainda não possui um personagem"
                    : string.Empty, false);
                UpdatePreview();
            }
            catch (ApiException error) when (error.Status == 401)
            {
                if (!this) return;
                ExpireSession();
            }
            catch (Exception error)
            {
                if (!this) return;
                characters = Array.Empty<CharacterData>();
                state = CharacterSelectionState.ConnectionError;
                view.SetStatus(UserMessage(error), true);
                UpdatePreview();
            }
            finally
            {
                busy = false;
                if (this && view) Render();
            }
        }

        private async Task<CharacterData[]> FetchCharactersWithDeadline()
        {
            var request = GameManager.Instance.Characters.Api.List();
            var timeout = Task.Delay(CharacterLoadDeadline);
            var completed = await Task.WhenAny(request, timeout);
            if (completed != request)
            {
                // The UnityWebRequest has its own transport timeout. Observe any late fault and
                // discard a late response so it cannot replace the visible error state.
                _ = request.ContinueWith(task => { _ = task.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
                throw new TimeoutException("O tempo limite para carregar os personagens foi excedido.");
            }

            return await request;
        }

        private void Previous()
        {
            if (busy || state != CharacterSelectionState.CharacterAvailable || characters.Length < 2) return;
            selectedIndex = (selectedIndex - 1 + characters.Length) % characters.Length;
            pendingDeleteId = null;
            view.SetStatus(string.Empty, false);
            UpdatePreview();
            Render();
        }

        private void Next()
        {
            if (busy || state != CharacterSelectionState.CharacterAvailable || characters.Length < 2) return;
            selectedIndex = (selectedIndex + 1) % characters.Length;
            pendingDeleteId = null;
            view.SetStatus(string.Empty, false);
            UpdatePreview();
            Render();
        }

        private async void Confirm()
        {
            var character = Current;
            if (busy || state != CharacterSelectionState.CharacterAvailable || character == null) return;

            busy = true;
            view.SetStatus("CONFIRMANDO PERSONAGEM NO SERVIDOR…", false);
            Render();
            try
            {
                await GameManager.Instance.Characters.Select(character.id);
                if (!this) return;
                var selected = GameManager.Instance.Characters.Selected;
                if (selected == null || !string.Equals(selected.id, character.id, StringComparison.Ordinal))
                    throw new ApiException(502, "A API não confirmou o personagem selecionado.");

                state = CharacterSelectionState.SelectionConfirmed;
                view.SetStatus("Personagem confirmado. Entrando no mundo…", false);
                Render();
                await Task.Delay(450);
                if (this) SceneLoader.Open(SceneLoader.World);
            }
            catch (ApiException error) when (error.Status == 401)
            {
                if (!this) return;
                busy = false;
                ExpireSession();
                Render();
            }
            catch (Exception error)
            {
                if (!this) return;
                busy = false;
                state = error is ApiException apiError && apiError.Status == 0
                    ? CharacterSelectionState.ConnectionError
                    : CharacterSelectionState.CharacterAvailable;
                view.SetStatus(UserMessage(error), true);
                Render();
            }
            finally
            {
                if (this && view && state == CharacterSelectionState.SelectionConfirmed)
                    busy = false;
            }
        }

        private void Create()
        {
            if (busy || (state != CharacterSelectionState.NoCharacters && state != CharacterSelectionState.CharacterAvailable) ||
                characters.Length >= 3) return;
            SceneLoader.Open(SceneLoader.Creation);
        }

        private void RequestDelete()
        {
            var character = Current;
            if (busy || state != CharacterSelectionState.CharacterAvailable || character == null) return;
            pendingDeleteId = character.id;
            view.SetStatus($"Excluir {character.name}? Esta ação não pode ser desfeita.", true);
            view.ShowDeleteConfirmation(true);
        }

        private async void Delete()
        {
            if (busy || string.IsNullOrEmpty(pendingDeleteId)) return;
            string id = pendingDeleteId;
            view.ShowDeleteConfirmation(false);
            await Run(async () =>
            {
                await GameManager.Instance.Characters.Api.Delete(id);
                characters = await FetchCharactersWithDeadline();
                selectedIndex = characters.Length == 0 ? 0 : Mathf.Clamp(selectedIndex, 0, characters.Length - 1);
                state = characters.Length == 0 ? CharacterSelectionState.NoCharacters : CharacterSelectionState.CharacterAvailable;
                pendingDeleteId = null;
                UpdatePreview();
                view.SetStatus(characters.Length == 0
                    ? "Sua conta ainda não possui personagens. Você pode criar até 3."
                    : "Personagem excluído.", false);
            }, "EXCLUINDO PERSONAGEM…");
        }

        private void CancelDelete()
        {
            pendingDeleteId = null;
            view.ShowDeleteConfirmation(false);
            view.SetStatus(string.Empty, false);
            Render();
        }

        private async void Refresh() => await LoadCharacters();

        private void ReturnToLogin()
        {
            if (busy && state != CharacterSelectionState.LoadingCharacters) return;

            var auth = GameManager.Instance.Auth;
            var logout = state == CharacterSelectionState.SessionExpired || state == CharacterSelectionState.LoadingCharacters
                ? null
                : auth.Logout();
            auth.ClearLocalSession();
            GameManager.Instance.Characters.Clear();
            SceneLoader.Open(SceneLoader.Login);
            if (logout != null) _ = ObserveLogout(logout);
        }

        private static async Task ObserveLogout(Task logout)
        {
            try { await logout; }
            catch (Exception error) { Debug.LogWarning("Logout remoto indisponível: " + error.GetType().Name); }
        }

        private async Task Run(Func<Task> action, string message)
        {
            if (busy) return;
            busy = true;
            view.SetStatus(message, false);
            Render();
            try { await action(); }
            catch (ApiException error) when (error.Status == 401)
            {
                if (this) ExpireSession();
            }
            catch (Exception error)
            {
                if (!this) return;
                state = error is ApiException apiError && apiError.Status == 0
                    ? CharacterSelectionState.ConnectionError
                    : state == CharacterSelectionState.NoCharacters
                        ? CharacterSelectionState.NoCharacters
                        : CharacterSelectionState.CharacterAvailable;
                view.SetStatus(UserMessage(error), true);
            }
            finally
            {
                busy = false;
                if (this && view) Render();
            }
        }

        private void ExpireSession()
        {
            GameManager.Instance.Auth.ClearLocalSession();
            GameManager.Instance.Characters.Clear();
            characters = Array.Empty<CharacterData>();
            pendingDeleteId = null;
            selectedIndex = 0;
            view.ShowDeleteConfirmation(false);
            state = CharacterSelectionState.SessionExpired;
            view.SetStatus("Sua sessão expirou. Volte ao login para entrar novamente.", true);
            UpdatePreview();
        }

        private void Render()
        {
            var character = state == CharacterSelectionState.CharacterAvailable ||
                state == CharacterSelectionState.SelectionConfirmed ||
                (state == CharacterSelectionState.ConnectionError && characters.Length > 0) ? Current : null;
            view.Render(state, character, selectedIndex, characters.Length, busy,
                state == CharacterSelectionState.CharacterAvailable && characters.Length >= 3);
        }

        private void UpdatePreview() => preview.Show(state == CharacterSelectionState.CharacterAvailable ? Current : null);

        private CharacterData Current => characters.Length > 0 && selectedIndex >= 0 && selectedIndex < characters.Length
            ? characters[selectedIndex]
            : null;

        private static string UserMessage(Exception error)
        {
            if (error is TimeoutException)
                return "O carregamento excedeu o tempo limite. Verifique a conexão e tente novamente.";
            if (error is ApiException apiError)
            {
                if (apiError.Status == 0) return "Não foi possível conectar à API. Verifique a conexão e tente novamente.";
                if (apiError.Status == 401) return "Sua sessão expirou. Volte ao login para entrar novamente.";
                if (apiError.Status == 409) return "A operação não pode ser concluída com o estado atual do personagem.";
                if (apiError.Status >= 500) return "O serviço está temporariamente indisponível. Tente novamente.";
                return apiError.Message;
            }
            return "Não foi possível concluir a solicitação. Tente novamente.";
        }
    }
}
