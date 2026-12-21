using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class RegisterController
    {
        private string email = "";
        private string username = "";
        private string password = "";

        public void Draw(AuthManager auth, Func<Func<Task>, Task> run)
        {
            GUILayout.Label("E-mail");
            email = GUILayout.TextField(email, 254);
            GUILayout.Space(8f);
            GUILayout.Label("Nome de usuario");
            username = GUILayout.TextField(username, 24);
            GUILayout.Space(8f);
            GUILayout.Label("Senha (minimo de 12 caracteres)");
            password = GUILayout.PasswordField(password, '\u2022', 128);
            GUILayout.Space(12f);
            GUILayout.Label("A senha e enviada a API por HTTPS e nao e salva localmente.");

            if (GUILayout.Button("Criar conta"))
            {
                _ = run(async () =>
                {
                    await auth.Register(email, username, password);
                    password = "";
                    SceneLoader.Open(SceneLoader.Selection);
                });
            }
        }
    }
}
