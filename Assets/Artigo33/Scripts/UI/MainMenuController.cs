using UnityEngine;

namespace Artigo33
{
    public sealed class MainMenuController : GameScreen
    {
        private readonly LoginController login = new();
        private readonly RegisterController register = new();
        private bool registering;

        private void Start() => _ = Notice.Run(async () =>
        {
            if (await Game.Auth.Restore()) SceneLoader.Open(SceneLoader.Selection);
        });

        private void OnGUI() => DrawPanel(registering ? "ARTIGO33 · Criar conta" : "ARTIGO33 · Entrar", () =>
        {
            if (registering) register.Draw(Game.Auth, action => Notice.Run(action));
            else login.Draw(Game.Auth, action => Notice.Run(action));
            if (GUILayout.Button(registering ? "Voltar ao login" : "Criar uma conta")) registering = !registering;
        });
    }
}
