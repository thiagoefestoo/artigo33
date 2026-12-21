using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Artigo33
{
    /// <summary>
    /// Drives the scene-authored 3D preview mannequin. The mannequin is a visual placeholder;
    /// character identity and appearance continue to come only from the authenticated API.
    /// </summary>
    public sealed class CharacterPreviewController : MonoBehaviour
    {
        [SerializeField] private Transform avatarRoot;
        [SerializeField] private Renderer[] outfitRenderers;
        [SerializeField] private Renderer[] hairRenderers;
        [SerializeField] private Renderer[] skinRenderers;
        [SerializeField, Min(0f)] private float idleRotationDegreesPerSecond = 8f;
        [SerializeField, Min(0f)] private float dragSensitivity = 0.32f;

        private bool dragging;
        private static readonly Color DefaultOutfit = new(0.15f, 0.25f, 0.34f);

        private void Awake()
        {
            // The imported walk/run clips contain OnFootstep events. The character audio system
            // is not part of this preview yet, so receive them locally to avoid missing-event errors.
            var animator = avatarRoot ? avatarRoot.GetComponentInChildren<Animator>(true) : null;
            if (animator && !animator.GetComponent<CharacterAnimationEventReceiver>())
                animator.gameObject.AddComponent<CharacterAnimationEventReceiver>();
        }

        public void Show(CharacterData character)
        {
            if (!avatarRoot) return;
            avatarRoot.gameObject.SetActive(character != null);
            if (character == null) return;

            var appearance = character.appearance;
            var outfit = DefaultOutfit;
            if (appearance != null && !string.IsNullOrWhiteSpace(appearance.outfitColor) &&
                ColorUtility.TryParseHtmlString(appearance.outfitColor, out var parsed))
                outfit = parsed;

            SetColor(outfitRenderers, outfit);
            SetColor(hairRenderers, ResolveHairColor(appearance != null ? appearance.hair : 0));
            SetColor(skinRenderers, ResolveSkinColor(appearance != null ? appearance.body : 0));
        }

        // Kept so the legacy, no longer scene-bound IMGUI controller still compiles.
        // CharacterSelectionScene now renders the preview through its scene camera.
        public void Draw(Rect rect) { }

        private void Update()
        {
            if (!avatarRoot) return;

            if (GameplayInput.Blocked) { dragging = false; return; }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                    dragging = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();

                if (dragging && mouse.leftButton.isPressed)
                    avatarRoot.Rotate(Vector3.up, -mouse.delta.ReadValue().x * dragSensitivity, Space.World);

                if (mouse.leftButton.wasReleasedThisFrame) dragging = false;
            }

            if (!dragging && idleRotationDegreesPerSecond > 0f)
                avatarRoot.Rotate(Vector3.up, idleRotationDegreesPerSecond * Time.deltaTime, Space.World);
        }

        private static void SetColor(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            foreach (var renderer in renderers)
            {
                if (!renderer) continue;
                // Renderer.material creates a per-preview instance and leaves project assets untouched.
                var material = renderer.material;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            }
        }

        private static Color ResolveHairColor(int variant)
        {
            Color[] palette =
            {
                new(0.12f, 0.08f, 0.06f), new(0.28f, 0.15f, 0.08f), new(0.65f, 0.47f, 0.22f),
                new(0.08f, 0.08f, 0.09f), new(0.42f, 0.29f, 0.18f), new(0.42f, 0.43f, 0.44f)
            };
            return palette[Mathf.Abs(variant) % palette.Length];
        }

        private static Color ResolveSkinColor(int variant)
        {
            Color[] palette =
            {
                new(0.73f, 0.54f, 0.43f), new(0.55f, 0.36f, 0.27f), new(0.84f, 0.68f, 0.55f),
                new(0.36f, 0.23f, 0.18f), new(0.64f, 0.43f, 0.31f), new(0.48f, 0.32f, 0.24f)
            };
            return palette[Mathf.Abs(variant) % palette.Length];
        }
    }
}
