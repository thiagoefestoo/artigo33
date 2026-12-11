using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class LoginController
    {
        private string email = "", password = "";

        public void Draw(AuthManager auth, Func<Func<Task>, Task> run)
        {
            GUILayout.Label("Email");
            email = GUILayout.TextField(email, 254);
            GUILayout.Label("Senha");
            password = GUILayout.PasswordField(password, '•', 128);
            if (GUILayout.Button("Entrar"))
            {
                _ = run(async () =>
                {
                    await auth.Login(email, password);
                    password = "";
                    SceneLoader.Open(SceneLoader.Selection);
                });
            }
        }
    }
}
