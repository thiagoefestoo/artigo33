using UnityEditor;
using UnityEditor.SceneManagement;

namespace Artigo33
{
    public static class PlayNeon
    {
        [MenuItem("Artigo33/Jogar pelo login")]
        public static void StartLogin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Artigo33/Scenes/LoginScene.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}
