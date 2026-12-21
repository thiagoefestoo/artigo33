using UnityEngine;

namespace Artigo33
{
    public sealed class CharacterCreationController : GameScreen
    {
        private string characterName = "";
        private readonly Appearance appearance = new();
        private bool saving;

        private void OnGUI() => DrawPanel("Criar personagem", () =>
        {
            GUILayout.Label("Nome");
            characterName = GUILayout.TextField(characterName, 32);
            GUILayout.Label($"Corpo {appearance.body}");
            appearance.body = Mathf.RoundToInt(GUILayout.HorizontalSlider(appearance.body, 0, 7));
            GUILayout.Label($"Cabelo {appearance.hair}");
            appearance.hair = Mathf.RoundToInt(GUILayout.HorizontalSlider(appearance.hair, 0, 7));
            GUILayout.Label("Cor da roupa (#RRGGBB)");
            appearance.outfitColor = GUILayout.TextField(appearance.outfitColor, 7);
            if (GUILayout.Button("Salvar personagem"))
                _ = Notice.Run(async () =>
                {
                    if (saving) return;
                    saving = true;
                    try
                    {
                        await Game.Characters.Api.Create(characterName, appearance);
                        SceneLoader.Open(SceneLoader.Selection);
                    }
                    finally { saving = false; }
                }, Expired);
            if (GUILayout.Button("Voltar")) SceneLoader.Open(SceneLoader.Selection);
        });
    }
}
