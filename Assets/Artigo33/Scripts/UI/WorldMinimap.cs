using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Artigo33
{
    // Implement on the local player using the private, confirmed character snapshot.
    public interface IConfirmedHealth
    {
        bool TryGetHealth(string characterId, out float current, out float maximum);
    }

    [DisallowMultipleComponent, DefaultExecutionOrder(500)]
    public sealed class WorldMinimap : MonoBehaviour
    {
        [SerializeField] Shader mapShader;
        [Header("Layout • 1920 × 1080")]
        [SerializeField, Range(200, 640)] float width = 336;
        [SerializeField] Vector2 offset = new(34, 32);
        [SerializeField, Range(0, 32)] float radius = 16;
        [Header("Câmera ortográfica")]
        [SerializeField, Range(.4f, 4)] float zoom = 1;
        [SerializeField, Range(5, 60)] int refreshRate = 24;
        [SerializeField] LayerMask mapLayers = ~((1 << 5) | (1 << 2));
        [Header("Cores")]
        [SerializeField] Color dark, light, indicator = Color.white, north, health;

        const float Aspect = 16f / 9f;
        static readonly int Layout = Shader.PropertyToID("_Layout");
        static readonly int Heading = Shader.PropertyToID("_Heading");
        static readonly int Health = Shader.PropertyToID("_Health");
        readonly UniversalRenderPipeline.SingleCameraRequest request = new();
        HUDController hud;
        WorldPresence owner;
        string character;
        Camera overhead;
        Canvas canvas;
        RawImage image;
        Material material;
        RenderTexture texture;
        MonoBehaviour healthSource;
        double nextRender;
        bool dirty = true;

        // Routes and markers use this pixel rect and the same pose as the last rendered map.
        public Rect MapRect { get; private set; }
        public RectTransform MarkerLayer { get; private set; }

        internal void Bind(HUDController localHud, WorldPresence localPlayer, string characterId)
        {
            hud = localHud;
            owner = localPlayer;
            character = characterId;
            healthSource = owner.GetComponent<IConfirmedHealth>() as MonoBehaviour;
            dirty = true;
            nextRender = 0;
        }

        void CreateView()
        {
            var go = new GameObject("Minimapa • câmera");
            overhead = go.AddComponent<Camera>();
            overhead.enabled = false;
            overhead.orthographic = true;
            overhead.aspect = Aspect;
            overhead.nearClipPlane = .5f;
            overhead.farClipPlane = 180;
            overhead.clearFlags = CameraClearFlags.SolidColor;
            overhead.backgroundColor = Color.black;
            overhead.allowHDR = overhead.allowMSAA = false;
            var urp = overhead.GetUniversalAdditionalCameraData();
            urp.renderShadows = urp.renderPostProcessing = urp.allowXRRendering = false;
            urp.requiresColorOption = urp.requiresDepthOption = CameraOverrideOption.Off;
            urp.volumeLayerMask = 0;

            // No GraphicRaycaster, EventSystem, input or AudioListener on this local overlay.
            canvas = new GameObject("Minimapa • HUD", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            var panel = new GameObject("Mapa", typeof(RectTransform), typeof(RawImage));
            panel.transform.SetParent(canvas.transform, false);
            image = panel.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = Vector2.zero;
            material = new Material(mapShader);
            image.material = material;
            MarkerLayer = new GameObject("GPS • rotas e marcadores", typeof(RectTransform)).GetComponent<RectTransform>();
            MarkerLayer.SetParent(panel.transform, false);
            MarkerLayer.anchorMin = MarkerLayer.anchorMax = MarkerLayer.pivot = Vector2.zero;
        }

        void OnValidate() => dirty = true;

        void UpdateLayout()
        {
            var safe = Screen.safeArea;
            float scale = Mathf.Max(.68f, Mathf.Min(safe.width / 1920f, safe.height / 1080f));
            float w = Mathf.Min(width * scale, Mathf.Min(safe.width * .38f, safe.height * .56f));
            float h = w / Aspect;
            float unit = Mathf.Min(scale, w / 230f);
            float band = Mathf.Max(3, Mathf.Round(5 * unit));
            float strip = band + Mathf.Max(2, Mathf.Round(5 * unit));
            var corner = safe.min + new Vector2(
                Mathf.Clamp(offset.x * scale, 0, safe.width - w),
                Mathf.Clamp(offset.y * scale, 0, safe.height - h - strip));
            var rect = new Rect(corner.x, corner.y + strip, w, h);
            if (!dirty && rect == MapRect && texture && texture.IsCreated()) return;
            dirty = false;
            MapRect = rect;
            image.rectTransform.anchoredPosition = corner;
            image.rectTransform.sizeDelta = new Vector2(w, h + strip);
            MarkerLayer.anchoredPosition = new Vector2(0, strip);
            MarkerLayer.sizeDelta = rect.size;
            material.SetVector(Layout, new Vector4(w, h, strip, band));
            material.SetFloat("_Radius", radius * unit);
            material.SetFloat("_Unit", unit);
            material.SetColor("_Dark", dark);
            material.SetColor("_Light", light);
            material.SetColor("_Indicator", indicator);
            material.SetColor("_North", north);
            material.SetColor("_Vital", health);
            overhead.cullingMask = mapLayers & ~(1 << 5);
            overhead.orthographicSize = 23 / Mathf.Max(.1f, zoom);
            int blocks = Mathf.Clamp(Mathf.CeilToInt(w * 1.25f / 16), 12, 40);
            if (!texture || texture.width != blocks * 16 || !texture.IsCreated())
            {
                ReleaseTexture();
                texture = new RenderTexture(blocks * 16, blocks * 9, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Artigo33 • minimapa",
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false, autoGenerateMips = false
                };
                texture.Create();
                request.destination = texture;
                overhead.targetTexture = texture;
                image.texture = texture;
            }
            nextRender = 0;
        }

        void LateUpdate()
        {
            if (!owner || !owner.HasWorldSnapshot || !hud || !hud.ShowMinimap || !mapShader ||
                Screen.width < 1 || Screen.height < 1)
            {
                Hide();
                return;
            }
            if (!canvas) CreateView();
            if (!canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true);
            UpdateLayout();
            float ratio = -1;
            if (healthSource && healthSource is IConfirmedHealth source &&
                source.TryGetHealth(character, out float hp, out float max) &&
                float.IsFinite(hp) && float.IsFinite(max) && max > 0)
                ratio = Mathf.Clamp01(hp / max);
            material.SetFloat(Health, ratio);

            double now = Time.unscaledTimeAsDouble;
            if (now < nextRender) return;
            nextRender = now + 1d / Mathf.Max(1, refreshRate);
            // VehicleDriver moves and rotates this same local root after seating.
            var root = owner.transform;
            var forward = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
            overhead.transform.SetPositionAndRotation(root.position + Vector3.up * 110,
                Quaternion.LookRotation(Vector3.down, forward));
            material.SetVector(Heading, new Vector4(-forward.x, forward.z, root.position.x, root.position.z));
            material.SetFloat("_Span", overhead.orthographicSize * 2);
            RenderPipeline.SubmitRenderRequest(overhead, request);
        }

        // Bottom-left origin, in MarkerLayer coordinates. Points outside the rounded frame are rejected.
        public bool TryProject(Vector3 world, out Vector2 point)
        {
            point = default;
            if (!canvas || !canvas.gameObject.activeInHierarchy || !overhead) return false;
            var uv = overhead.WorldToViewportPoint(world);
            point = Vector2.Scale(new Vector2(uv.x, uv.y), MapRect.size);
            float r = material.GetFloat("_Radius");
            var nearest = new Vector2(Mathf.Clamp(point.x, r, MapRect.width - r),
                                      Mathf.Clamp(point.y, r, MapRect.height - r));
            return uv.z > 0 && (nearest - point).sqrMagnitude <= r * r;
        }

        void Hide()
        {
            if (canvas && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
            nextRender = 0;
        }

        void OnDisable() => Hide();

        void ReleaseTexture()
        {
            if (!texture) return;
            if (overhead) overhead.targetTexture = null;
            request.destination = null;
            texture.Release();
            Destroy(texture);
        }

        void OnDestroy()
        {
            ReleaseTexture();
            if (material) Destroy(material);
            if (canvas) Destroy(canvas.gameObject);
            if (overhead) Destroy(overhead.gameObject);
        }
    }
}
