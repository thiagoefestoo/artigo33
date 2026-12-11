using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class RegisterController
    {
        private string email = "", username = "", password = "";

        public void Draw(AuthManager auth, Func<Func<Task>, Task> run)
        {
            GUILayout.Label("Email");
            email = GUILayout.TextField(email, 254);
            GUILayout.Label("Nome de usuário");
            username = GUILayout.TextField(username, 24);
            GUILayout.Label("Senha (mínimo de 12 caracteres)");
            password = GUILayout.PasswordField(password, '•', 128);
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
