#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33.Tests.MotionMatching
{
    /// <summary>Developer-only controls for the isolated comparison scene; not referenced by build scenes.</summary>
    public sealed class A33MotionMatchingPreviewHarness : MonoBehaviour
    {
        [SerializeField] PlayerController legacyPlayer;
        [SerializeField] PlayerController motionMatchingPlayer;
        [SerializeField] PlayerCameraController cameraController;
        [SerializeField] Renderer[] legacyRenderers;
        [SerializeField] Renderer[] motionMatchingRenderers;
        [SerializeField] A33MotionMatchingBridge motionMatchingBridge;
        int visibilityMode = 2; // 0 legacy, 1 Motion Matching, 2 side-by-side
        bool controlsSuspended;
        bool slowWalk;
        bool cameraCursorUnlocked = true;
        float unlockCursorAt;
        Vector2 previewInput;
        float fpsTimer;
        int fpsFrames;
        float fps;

        void Start()
        {
            if (cameraController && legacyPlayer)
                cameraController.BindLocalPlayer(legacyPlayer.transform, true);
            if (cameraController)
                cameraController.SetMenuOpen(true); // Preview controls need an actual clickable cursor.
            if (legacyPlayer && cameraController)
                legacyPlayer.BindLocalCamera(cameraController.transform);
            if (motionMatchingPlayer && cameraController)
                motionMatchingPlayer.BindLocalCamera(cameraController.transform);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f6Key.wasPressedThisFrame)
            {
                visibilityMode = (visibilityMode + 1) % 3;
                ApplyVisibility();
            }
            if (keyboard.f7Key.wasPressedThisFrame)
            {
                controlsSuspended = !controlsSuspended;
                if (legacyPlayer) legacyPlayer.SetInputSuspended(controlsSuspended);
                if (motionMatchingPlayer) motionMatchingPlayer.SetInputSuspended(controlsSuspended);
            }
            if (keyboard.f8Key.wasPressedThisFrame)
            {
                cameraCursorUnlocked = !cameraCursorUnlocked;
                if (cameraController) cameraController.SetMenuOpen(cameraCursorUnlocked);
                unlockCursorAt = 0f;
            }
            if (!cameraCursorUnlocked && unlockCursorAt > 0f && Time.unscaledTime >= unlockCursorAt)
                SetCameraCursorUnlocked(true);
            fpsFrames++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 1f)
            {
                fps = fpsFrames / fpsTimer;
                fpsFrames = 0;
                fpsTimer = 0f;
            }
        }

        void ApplyVisibility()
        {
            SetVisible(legacyRenderers, visibilityMode != 1);
            SetVisible(motionMatchingRenderers, visibilityMode != 0);
        }

        static void SetVisible(Renderer[] renderers, bool visible)
        {
            if (renderers == null) return;
            foreach (var renderer in renderers) if (renderer) renderer.enabled = visible;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, 510, 340), GUI.skin.box);
            var input = Vector2.zero;
            GUILayout.Label("ARTIGO33 — comparação Motion Matching (cena isolada)");
            GUILayout.Label("Controle clicável: segure uma direção. Também aceito WASD/Shift do teclado.");
            GUILayout.BeginHorizontal();
            if (GUILayout.RepeatButton("W / Frente")) input.y += 1f;
            if (GUILayout.RepeatButton("A / Esquerda")) input.x -= 1f;
            if (GUILayout.RepeatButton("S / Trás")) input.y -= 1f;
            if (GUILayout.RepeatButton("D / Direita")) input.x += 1f;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.RepeatButton("W+A")) input += new Vector2(-1f, 1f);
            if (GUILayout.RepeatButton("W+D")) input += new Vector2(1f, 1f);
            if (GUILayout.RepeatButton("S+A")) input += new Vector2(-1f, -1f);
            if (GUILayout.RepeatButton("S+D")) input += new Vector2(1f, -1f);
            GUILayout.EndHorizontal();
            slowWalk = GUILayout.Toggle(slowWalk, "Caminhada lenta (Shift atual)");
            bool suspendInput = GUILayout.Toggle(controlsSuspended, "Bloquear movimento local (não pausa o jogo)");
            if (suspendInput != controlsSuspended)
            {
                controlsSuspended = suspendInput;
                if (legacyPlayer) legacyPlayer.SetInputSuspended(controlsSuspended);
                if (motionMatchingPlayer) motionMatchingPlayer.SetInputSuspended(controlsSuspended);
            }
            bool stop = GUILayout.Button("Parar");
            previewInput = stop ? Vector2.zero : Vector2.ClampMagnitude(input, 1f);
            if (GUILayout.Button("Testar órbita da câmera por 2 s"))
            {
                SetCameraCursorUnlocked(false);
                unlockCursorAt = Time.unscaledTime + 2f;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Original")) SetVisibility(0);
            if (GUILayout.Button("Motion Matching")) SetVisibility(1);
            if (GUILayout.Button("Comparar")) SetVisibility(2);
            GUILayout.EndHorizontal();
            GUILayout.Label("Visível: " + (visibilityMode == 0 ? "Original" : visibilityMode == 1 ? "Motion Matching" : "Ambos"));
            GUILayout.Label("MM ativo: " + (motionMatchingBridge && motionMatchingBridge.IsActive ? "sim" : "não / fallback") +
                " | FPS aprox.: " + fps.ToString("F0"));
            GUILayout.Label("Posição / yaw — original: " + FormatPose(legacyPlayer) + " | MM: " + FormatPose(motionMatchingPlayer));
            GUILayout.Label("F7 bloqueia controles. F8 alterna cursor/câmera. Salto não existe no PlayerController atual.");
            GUILayout.EndArea();

            if (legacyPlayer) legacyPlayer.SetMotionPreviewInput(previewInput, slowWalk);
            if (motionMatchingPlayer) motionMatchingPlayer.SetMotionPreviewInput(previewInput, slowWalk);
        }

        static string FormatPose(PlayerController player) => player
            ? player.transform.position.x.ToString("F1") + ", " + player.transform.position.z.ToString("F1") +
                " / " + player.transform.eulerAngles.y.ToString("F0") + "°"
            : "—";

        void SetVisibility(int mode)
        {
            visibilityMode = mode;
            ApplyVisibility();
        }

        void SetCameraCursorUnlocked(bool unlocked)
        {
            cameraCursorUnlocked = unlocked;
            if (cameraController) cameraController.SetMenuOpen(unlocked);
        }

        public void Configure(PlayerCameraController camera, PlayerController legacy, PlayerController mm,
            Renderer[] legacyVisual, Renderer[] mmVisual, A33MotionMatchingBridge bridge)
        {
            cameraController = camera;
            legacyPlayer = legacy;
            motionMatchingPlayer = mm;
            legacyRenderers = legacyVisual;
            motionMatchingRenderers = mmVisual;
            motionMatchingBridge = bridge;
            ApplyVisibility();
        }
    }
}
#endif
