using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class CharacterSelectionController : GameScreen
    {
        private CharacterData[] characters = Array.Empty<CharacterData>();
        private string pendingDelete;
        private bool loaded;

        private void Start() => _ = Notice.Run(Load, Expired);

        private async Task Load()
        {
            characters = await Game.Characters.Api.List();
            loaded = true;
        }

        private void OnGUI() => DrawPanel("Selecionar personagem", () =>
        {
            foreach (var character in characters)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"{character.name} · Nível {character.level}"))
                    _ = Notice.Run(async () =>
                    {
                        await Game.Characters.Select(character.id);
                        SceneLoader.Open(SceneLoader.World);
                    }, Expired);
                if (GUILayout.Button("Excluir", GUILayout.Width(85))) pendingDelete = character.id;
                GUILayout.EndHorizontal();
                if (pendingDelete != character.id) continue;
                if (GUILayout.Button($"Confirmar exclusão de {character.name}"))
                    _ = Notice.Run(async () =>
                    {
                        await Game.Characters.Api.Delete(character.id);
                        pendingDelete = null;
                        await Load();
                    }, Expired);
                if (GUILayout.Button("Cancelar")) pendingDelete = null;
            }
            if (loaded && characters.Length < 3 && GUILayout.Button("Criar personagem")) SceneLoader.Open(SceneLoader.Creation);
            if (GUILayout.Button("Atualizar")) _ = Notice.Run(Load, Expired);
            if (GUILayout.Button("Sair da conta"))
                _ = Notice.Run(async () => { await Game.Auth.Logout(); Expired(); });
        });
    }
}
