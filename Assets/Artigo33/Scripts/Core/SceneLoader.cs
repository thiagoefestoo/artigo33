using UnityEngine.SceneManagement;

namespace Artigo33
{
    public static class SceneLoader
    {
        public const string Login = "LoginScene";
        public const string Selection = "CharacterSelectionScene";
        public const string Creation = "CharacterCreationScene";
        public const string World = "WorldScene";

        public static void Open(string scene)
        {
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
        }
    }
}
