using UnityEngine;
using UnityEngine.SceneManagement;

namespace Artigo33
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public AuthManager Auth { get; private set; }
        public CharacterManager Characters { get; private set; }
        public ProgressionManager Progression { get; private set; }
        internal ApiClient Api { get; private set; }

        private MonoBehaviour screen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (!Instance) new GameObject("ARTIGO33").AddComponent<GameManager>();
        }

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            var tokens = new TokenManager();
            var api = new ApiClient(tokens);
            Api = api;
            Auth = new AuthManager(tokens, new AuthApiClient(api));
            Characters = new CharacterManager(new CharacterApiClient(api));
            Progression = new ProgressionManager(api);
            SceneManager.sceneLoaded += ConfigureScene;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= ConfigureScene;

        private void ConfigureScene(Scene scene, LoadSceneMode mode)
        {
            if (screen)
            {
                screen.enabled = false;
                Destroy(screen);
            }

            if ((scene.name is SceneLoader.Selection or SceneLoader.Creation or SceneLoader.World) &&
                (Auth == null || !Auth.HasSession))
            {
                Characters?.Clear();
                SceneLoader.Open(SceneLoader.Login);
                return;
            }

            switch (scene.name)
            {
                case SceneLoader.Login:
                    // LoginScene has a serialized UGUI view and its own controller.
                    // Keep MainMenuController available for compatibility with other scenes.
                    screen = null;
                    break;
                case SceneLoader.Selection:
                    // CharacterSelectionScene has its own serialized UGUI controller.
                    screen = null;
                    break;
                case SceneLoader.Creation:
                    screen = gameObject.AddComponent<CharacterCreationController>();
                    break;
                case SceneLoader.World:
                    screen = gameObject.AddComponent<HUDController>();
                    break;
            }
        }
    }
}
