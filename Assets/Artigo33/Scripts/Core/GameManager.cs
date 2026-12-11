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

            switch (scene.name)
            {
                case SceneLoader.Login:
                    screen = gameObject.AddComponent<MainMenuController>();
                    break;
                case SceneLoader.Selection:
                    screen = gameObject.AddComponent<CharacterSelectionController>();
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
