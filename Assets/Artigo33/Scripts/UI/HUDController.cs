using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed class HUDController : GameScreen
    {
        private ProgressionData progression;
        private WalletData wallet;
        private GameObject player;
        private Material clothing;

        private void Start()
        {
            if (Game.Characters.Selected == null) SceneLoader.Open(SceneLoader.Selection);
            else _ = Notice.Run(Refresh, Expired);
        }

        private async Task Refresh()
        {
            await Game.Characters.Reload();
            var character = Game.Characters.Selected;
            var progressTask = Game.Progression.Load(character.id);
            var walletTask = Game.Progression.LoadWallet(character.id);
            await Task.WhenAll(progressTask, walletTask);
            progression = await progressTask;
            wallet = await walletTask;
            if (!player) Spawn(character.appearance);
        }

        private void Spawn(Appearance appearance)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Terreno de teste";
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            player = new GameObject("Personagem");
            player.transform.position = new Vector3(0, 1, 0);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(player.transform, false);
            Destroy(body.GetComponent<Collider>());
            if (appearance != null)
            {
                body.transform.localScale = new Vector3(0.8f + appearance.body * 0.025f, 1f, 0.8f + appearance.body * 0.025f);
                var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cap.transform.SetParent(player.transform, false);
                cap.transform.localPosition = new Vector3(0, 0.86f, 0);
                cap.transform.localScale = Vector3.one * (0.25f + appearance.hair * 0.022f);
                Destroy(cap.GetComponent<Collider>());
                if (ColorUtility.TryParseHtmlString(appearance.outfitColor, out var color))
                {
                    clothing = body.GetComponent<Renderer>().material;
                    clothing.color = color;
                }
            }
            player.AddComponent<PlayerController>();
            var camera = Camera.main;
            if (!camera)
            {
                var cameraObject = new GameObject("Câmera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.gameObject.AddComponent<PlayerCameraController>().Target = player.transform;
        }

        private void OnDestroy()
        {
            if (clothing) Destroy(clothing);
        }

        private void OnGUI() => DrawPanel(Game.Characters.Selected?.name ?? "Mundo", () =>
        {
            if (progression != null && wallet != null)
            {
                GUILayout.Label($"Nível {progression.level} · Saldo {wallet.money:N0}");
                XPBarController.Draw(progression);
                GUILayout.Label("WASD para movimentar");
            }
            if (GUILayout.Button("Atualizar dados")) _ = Notice.Run(Refresh, Expired);
            if (GUILayout.Button("Voltar aos personagens")) SceneLoader.Open(SceneLoader.Selection);
        });
    }
}
