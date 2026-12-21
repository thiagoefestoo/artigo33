using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    /// <summary>Coordinates the login view with the existing API-backed AuthManager.</summary>
    public sealed class LoginSceneController : MonoBehaviour
    {
        [SerializeField] private LoginSceneView view;
        private bool busy;

        private void OnEnable()
        {
            view.SubmitClicked += Submit;
            view.ModeClicked += view.ToggleMode;
        }

        private void OnDisable()
        {
            if (view == null) return;
            view.SubmitClicked -= Submit;
            view.ModeClicked -= view.ToggleMode;
        }

        private async void Start()
        {
            view.SetBusy(true);
            view.SetStatus("Verificando sessão…", false);
            try
            {
                if (await GameManager.Instance.Auth.Restore())
                {
                    SceneLoader.Open(SceneLoader.Selection);
                    return;
                }
                view.ClearStatus();
            }
            catch (Exception error)
            {
                view.SetStatus(UserMessage(error), true);
            }
            finally
            {
                if (this != null && gameObject.activeInHierarchy) view.SetBusy(false);
            }
        }

        private async void Submit()
        {
            if (busy) return;
            string email = view.Email.Trim();
            string password = view.Password;
            string username = view.Username.Trim();
            string validation = Validate(email, username, password, view.RegisterMode);
            if (validation != null)
            {
                view.SetStatus(validation, true);
                return;
            }

            busy = true;
            view.ClearStatus();
            view.SetBusy(true);
            try
            {
                if (view.RegisterMode)
                    await GameManager.Instance.Auth.Register(email, username, password);
                else
                    await GameManager.Instance.Auth.Login(email, password);

                view.ClearPassword();
                SceneLoader.Open(SceneLoader.Selection);
            }
            catch (Exception error)
            {
                view.ClearPassword();
                view.SetStatus(UserMessage(error), true);
            }
            finally
            {
                busy = false;
                if (this != null && gameObject.activeInHierarchy) view.SetBusy(false);
            }
        }

        private static string Validate(string email, string username, string password, bool registering)
        {
            if (string.IsNullOrWhiteSpace(email) || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                return "Informe um endereço de e-mail válido.";
            if (string.IsNullOrEmpty(password)) return "Informe sua senha.";
            if (!registering) return null;
            if (username.Length < 3 || username.Length > 24)
                return "O nome de usuário deve ter entre 3 e 24 caracteres.";
            if (password.Length < 12 || password.Length > 128)
                return "A senha deve ter entre 12 e 128 caracteres.";
            return null;
        }

        private static string UserMessage(Exception error)
        {
            if (error is ApiException apiError)
            {
                if (apiError.Status == 0) return "Não foi possível conectar à API. Verifique sua conexão e tente novamente.";
                if (apiError.Status == 401) return "E-mail ou senha inválidos.";
                if (apiError.Status == 409) return "Já existe uma conta com esses dados.";
                if (apiError.Status >= 500) return "O serviço está temporariamente indisponível. Tente novamente.";
                return apiError.Message;
            }
            return "Não foi possível concluir a solicitação. Tente novamente.";
        }
    }
}
