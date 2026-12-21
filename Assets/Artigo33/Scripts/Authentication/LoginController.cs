using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class LoginController
    {
        private string email = "";
        private string password = "";

        public void Draw(AuthManager auth, Func<Func<Task>, Task> run)
        {
            GUILayout.Label("E-mail da conta");
            email = GUILayout.TextField(email, 254);
            GUILayout.Space(10f);
            GUILayout.Label("Senha");
            password = GUILayout.PasswordField(password, '\u2022', 128);
            GUILayout.Space(16f);
            GUILayout.Label("A API atual autentica por e-mail. A senha nao e gravada neste dispositivo.");
            GUILayout.Space(12f);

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
