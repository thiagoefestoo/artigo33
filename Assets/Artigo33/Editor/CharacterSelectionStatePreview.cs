#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Artigo33.EditorTools
{
    /// <summary>Editor-only visual QA states. Preview data never enters CharacterManager or the API.</summary>
    internal static class CharacterSelectionStatePreview
    {
        private const string LocalOnlyNotice = "PRÉVIA LOCAL ISOLADA — NÃO É UMA RESPOSTA DA API";

        [MenuItem("ARTIGO33/QA/Seleção/Abrir cena")]
        private static void OpenSelectionScene() =>
            EditorSceneManager.OpenScene("Assets/Artigo33/Scenes/CharacterSelectionScene.unity", OpenSceneMode.Single);

        [MenuItem("ARTIGO33/QA/Seleção/Prévia: carregando")]
        private static void PreviewLoading() => Render(CharacterSelectionState.LoadingCharacters, null, 0,
            "CARREGANDO PERSONAGENS DA CONTA…", false);

        [MenuItem("ARTIGO33/QA/Seleção/Prévia: sem personagens")]
        private static void PreviewNoCharacters() => Render(CharacterSelectionState.NoCharacters, null, 0,
            "Sua conta ainda não possui personagens. Crie um para começar.\n" + LocalOnlyNotice, false);

        [MenuItem("ARTIGO33/QA/Seleção/Prévia: personagem disponível")]
        private static void PreviewCharacterAvailable()
        {
            var localPreviewOnly = new CharacterData
            {
                id = "LOCAL-QA-ONLY",
                name = "PRÉVIA LOCAL",
                level = 7,
                reputation = 1234
            };
            Render(CharacterSelectionState.CharacterAvailable, localPreviewOnly, 1,
                LocalOnlyNotice, false);
        }

        [MenuItem("ARTIGO33/QA/Seleção/Prévia: seleção confirmada")]
        private static void PreviewSelectionConfirmed()
        {
            var localPreviewOnly = new CharacterData
            {
                id = "LOCAL-QA-ONLY",
                name = "PRÉVIA LOCAL",
                level = 7,
                reputation = 1234
            };
            Render(CharacterSelectionState.SelectionConfirmed, localPreviewOnly, 1,
                "Personagem confirmado. Entrando no mundo…\n" + LocalOnlyNotice, false);
        }

        [MenuItem("ARTIGO33/QA/Seleção/Prévia: erro de conexão")]
        private static void PreviewConnectionError() => Render(CharacterSelectionState.ConnectionError, null, 0,
            "Não foi possível carregar os personagens.\n" + LocalOnlyNotice, true);

        private static void Render(CharacterSelectionState state, CharacterData previewCharacter, int count,
            string message, bool isError)
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("Entre no Play Mode antes de aplicar uma prévia local da seleção.");
                return;
            }

            var view = Object.FindAnyObjectByType<CharacterSelectionSceneView>();
            if (view == null)
            {
                Debug.LogWarning("CharacterSelectionSceneView não está carregada.");
                return;
            }

            view.Render(state, previewCharacter, 0, count,
                state == CharacterSelectionState.LoadingCharacters || state == CharacterSelectionState.SelectionConfirmed,
                false);
            view.SetStatus(message, isError);
            Debug.Log("Prévia visual local aplicada; nenhuma resposta foi enviada ou recebida da API.");
        }
    }
}
#endif
