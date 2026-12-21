using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class CharacterSelectionController : GameScreen
    {
        private CharacterData[] characters = Array.Empty<CharacterData>();
        private CharacterData previewCharacter;
        private CharacterPreviewController preview;
        private string pendingDelete;
        private bool loaded;

        private void Start()
        {
            preview = gameObject.AddComponent<CharacterPreviewController>();
            _ = Notice.Run(Load, Expired);
        }

        private async Task Load()
        {
            loaded = false;
            characters = await Game.Characters.Api.List() ?? Array.Empty<CharacterData>();
            loaded = true;

            if (previewCharacter == null || Array.Find(characters, item => item.id == previewCharacter.id) == null)
                previewCharacter = characters.Length > 0 ? characters[0] : null;

            if (preview) preview.Show(previewCharacter);
        }

        private void OnGUI()
        {
            DrawPanel("Selecione seu personagem", DrawCharacterList, true);

            var previewRect = new Rect(Screen.width * 0.51f, Screen.height * 0.10f,
                Screen.width * 0.44f, Screen.height * 0.79f);
            if (preview) preview.Draw(previewRect);
        }

        private void DrawCharacterList()
        {
            if (!loaded && !Notice.Busy)
                GUILayout.Label("Carregando personagens da sua conta...");

            foreach (var character in characters)
            {
                if (character == null) continue;

                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button($"{character.name}  |  Level {character.level}"))
                {
                    previewCharacter = character;
                    if (preview) preview.Show(character);
                }
                if (GUILayout.Button("Jogar", GUILayout.Width(88f)))
                    _ = Notice.Run(async () =>
                    {
                        await Game.Characters.Select(character.id);
                        SceneLoader.Open(SceneLoader.World);
                    }, Expired);
                GUILayout.EndHorizontal();

                GUILayout.Label($"Reputacao  {character.reputation}");
                if (pendingDelete != character.id)
                {
                    if (GUILayout.Button("Excluir personagem")) pendingDelete = character.id;
                }
                else
                {
                    GUILayout.Label($"Excluir {character.name}? Esta acao nao pode ser desfeita.");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Confirmar exclusao"))
                        _ = Notice.Run(async () =>
                        {
                            await Game.Characters.Api.Delete(character.id);
                            pendingDelete = null;
                            await Load();
                        }, Expired);
                    if (GUILayout.Button("Cancelar")) pendingDelete = null;
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }

            if (loaded && characters.Length == 0)
                GUILayout.Label("Sua conta ainda nao possui personagens.");

            if (loaded && characters.Length < 3 && GUILayout.Button("Criar personagem"))
                SceneLoader.Open(SceneLoader.Creation);
            else if (loaded && characters.Length >= 3)
                GUILayout.Label("Limite de tres personagens atingido.");

            if (GUILayout.Button("Atualizar lista")) _ = Notice.Run(Load, Expired);
            if (GUILayout.Button("Sair da conta"))
                _ = Notice.Run(async () => { await Game.Auth.Logout(); Expired(); });
        }

        protected override void OnDestroy()
        {
            if (preview) Destroy(preview);
            base.OnDestroy();
        }
    }
}
