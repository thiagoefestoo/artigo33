using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace Artigo33
{
    /// <summary>
    /// Local third-person camera. A gameplay/session owner must explicitly bind the local player;
    /// remote players can never become this camera's target through scene-wide discovery.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed partial class PlayerCameraController : MonoBehaviour
    {
        [Header("Exploration")]
        [SerializeField, Min(1f)] private float explorationDistance = 3.85f;
        [SerializeField, Min(0f)] private float explorationHeight = 1.65f;
        [SerializeField, Min(0f)] private float explorationShoulderOffset = 0.15f;
        [SerializeField, Range(20f, 100f)] private float explorationFieldOfView = 60f;

        [Header("Aim")]
        [SerializeField, Min(0.5f)] private float aimDistance = 2.6f;
        [SerializeField] private float aimShoulderOffset = 0.55f;
        [SerializeField, Min(0f)] private float aimHeight = 1.55f;
        [SerializeField, Range(20f, 100f)] private float aimFieldOfView = 48f;
        [SerializeField] private bool showAimReticle = true;

        [Header("Input and smoothing")]
        [SerializeField, Min(0f)] private float horizontalSensitivity = 0.12f;
        [SerializeField, Min(0f)] private float verticalSensitivity = 0.10f;
        private const string SensitivityPreference = "A33.Settings.CameraSensitivity";
        private float sensitivityMultiplier = 1f;
        [SerializeField, Min(0f)] private float zoomSensitivity = 0.8f;
        [SerializeField, Min(0f)] private float transitionSpeed = 12f;
        [SerializeField] private Vector2 verticalRotationLimits = new(-25f, 65f);

        [Header("Collision")]
        [SerializeField] private LayerMask collisionLayers = ~0;
        [SerializeField, Min(0.05f)] private float collisionRadius = 0.22f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.12f;
        [SerializeField, Min(0.1f)] private float collisionRecoverySpeed = 8f;

        private readonly RaycastHit[] collisionHits = new RaycastHit[24];
        private Camera controlledCamera;
        private Transform target;
        private CharacterController motor;
        private bool snapToTarget;
        private bool menuOpen;
        internal Vector2 OrbitLimits => verticalRotationLimits;
        private float yaw;
        private float pitch = 12f;
        private float currentDistance;
        private float fovVelocity;
        private bool aiming;
        private bool cursorCaptured;
        private Transform phoneScreen;
        private bool phoneView;
        private float phoneBlend = 1f, phoneStartFov;
        private Vector3 phoneStartOffset;
        private Quaternion phoneStartRotation;
        private GameObject reticleRoot;
        private Sprite reticleSprite;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisibility;
        private float shotShakeUntil;
        private bool shotShakeRendered;
        private Vector3 preShotRenderPosition;
        private Quaternion preShotRenderRotation;

        public void PresentShot()
        {
            if (target && !menuOpen && !phoneView) shotShakeUntil = Time.unscaledTime + 0.065f;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginShotRender;
            RenderPipelineManager.endCameraRendering += EndShotRender;
        }

        private void OnDisable()
        {
            if (shotShakeRendered) RestoreShotRender();
            RenderPipelineManager.beginCameraRendering -= BeginShotRender;
            RenderPipelineManager.endCameraRendering -= EndShotRender;
            target = null;
            aiming = false;
            RestoreCursor();
            if (reticleRoot) reticleRoot.SetActive(false);
        }

        private void BeginShotRender(ScriptableRenderContext context, Camera camera)
        {
            if (!target || menuOpen || phoneView || camera != controlledCamera || Time.unscaledTime >= shotShakeUntil) return;
            preShotRenderPosition = transform.position;
            preShotRenderRotation = transform.rotation;
            shotShakeRendered = true;
            float remaining = Mathf.Clamp01((shotShakeUntil - Time.unscaledTime) / 0.065f);
            float phase = (shotShakeUntil - Time.unscaledTime) * 165f;
            transform.position += transform.right * (Mathf.Sin(phase) * 0.005635f * remaining);
            transform.rotation = preShotRenderRotation * Quaternion.Euler(-0.3542f * remaining, 0f, Mathf.Sin(phase) * 0.1288f * remaining);
        }

        private void EndShotRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera == controlledCamera && shotShakeRendered) RestoreShotRender();
        }

        private void RestoreShotRender()
        {
            transform.SetPositionAndRotation(preShotRenderPosition, preShotRenderRotation);
            shotShakeRendered = false;
        }

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            currentDistance = explorationDistance;
            sensitivityMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityPreference, 1f), .25f, 3f);
        }

        public float CameraSensitivity => sensitivityMultiplier;

        public void SetCameraSensitivity(float value)
        {
            sensitivityMultiplier = Mathf.Clamp(value, .25f, 3f);
            PlayerPrefs.SetFloat(SensitivityPreference, sensitivityMultiplier);
            PlayerPrefs.Save();
        }

        /// <summary>Bind only after the session/gameplay layer identifies the owned local player.</summary>
        public void BindLocalPlayer(Transform playerRoot, bool isLocalPlayer, bool smoothReturn = false)
        {
            if (!isLocalPlayer || !playerRoot) return;

            target = playerRoot;
            motor = playerRoot.GetComponent<CharacterController>();
            snapToTarget = !smoothReturn;
            menuOpen = false;
            fovVelocity = 0f;
            yaw = playerRoot.eulerAngles.y;
            pitch = Mathf.Clamp(pitch, verticalRotationLimits.x, verticalRotationLimits.y);
            aiming = false;
            currentDistance = smoothReturn ? Vector3.Distance(transform.position, playerRoot.position) : explorationDistance;
            controlledCamera = controlledCamera ? controlledCamera : GetComponent<Camera>();
            if (controlledCamera) controlledCamera.fieldOfView = explorationFieldOfView;
            if (!cursorCaptured)
            {
                previousCursorLock = Cursor.lockState;
                previousCursorVisibility = Cursor.visible;
                cursorCaptured = true;
            }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetReticleVisible(false);
        }

        public void SetMenuOpen(bool open)
        {
            if (!target) return;
            menuOpen = open;
            aiming = false;
            SetReticleVisible(false);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        public void SetPhoneView(Transform screen, bool open)
        {
            if (!target) return;
            if (phoneView != open)
            {
                phoneStartOffset = transform.position - target.position;
                phoneStartRotation = transform.rotation;
                phoneStartFov = controlledCamera.fieldOfView;
                phoneBlend = 0f;
            }
            if (phoneView && !open) snapToTarget = true;
            phoneScreen = open ? screen : null;
            phoneView = open && screen;
            aiming = false;
            SetReticleVisible(false);
            Cursor.lockState = phoneView ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = phoneView;
        }

        private void BlendPhoneView(float endFov)
        {
            if (phoneBlend >= 1f) return;
            phoneBlend = Mathf.Min(1f, phoneBlend + Time.deltaTime / .22f);
            float t = Mathf.SmoothStep(0f, 1f, phoneBlend);
            transform.SetPositionAndRotation(
                Vector3.Lerp(target.position + phoneStartOffset, transform.position, t),
                Quaternion.Slerp(phoneStartRotation, transform.rotation, t));
            controlledCamera.fieldOfView = Mathf.Lerp(phoneStartFov, endFov, t);
            fovVelocity = 0;
        }

        public void UnbindLocalPlayer(Transform playerRoot)
        {
            if (target && playerRoot && target != playerRoot) return;
            target = null;
            aiming = false;
            SetReticleVisible(false);
            RestoreCursor();
        }

        private void OnDestroy()
        {
            if (reticleSprite) Destroy(reticleSprite);
            if (reticleRoot) Destroy(reticleRoot);
        }

        private void LateUpdate()
        {
            if (!target)
            {
                if (reticleRoot) reticleRoot.SetActive(false);
                RestoreCursor();
                return;
            }

            if (!controlledCamera) controlledCamera = GetComponent<Camera>();
            if (phoneView && phoneScreen)
            {
                transform.SetPositionAndRotation(phoneScreen.position - phoneScreen.forward * .26f,
                    phoneScreen.rotation);
                if (controlledCamera) controlledCamera.fieldOfView = 34f;
                BlendPhoneView(34f);
                return;
            }
            if (!menuOpen) ReadInput();

            float desiredDistance = aiming ? aimDistance : explorationDistance;
            // The HUD capsule has its pivot at the centre. Heights are measured from the feet.
            Vector3 focus = target.position;
            if (motor && motor.enabled) focus.y = motor.bounds.min.y;
            focus.y += aiming ? aimHeight : explorationHeight;
            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = orbit * Vector3.right;
            Vector3 offset = right * (aiming ? aimShoulderOffset : explorationShoulderOffset)
                + orbit * Vector3.back * desiredDistance;
            float smoothing = snapToTarget || transitionSpeed <= 0f ? 1f : 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);
            // Check the actual smoothed path, including the lateral shoulder offset.
            Vector3 arm = Vector3.Lerp(transform.position - focus, offset, smoothing);
            float length = arm.magnitude;
            Vector3 direction = arm.normalized;
            float safeDistance = ResolveCollisionDistance(focus, direction, length);
            currentDistance = snapToTarget ? safeDistance :
                Mathf.Min(safeDistance, currentDistance + collisionRecoverySpeed * Time.deltaTime);
            transform.position = focus + direction * currentDistance;
            transform.rotation = Quaternion.Slerp(transform.rotation, orbit, smoothing);
            snapToTarget = false;

            if (controlledCamera)
                controlledCamera.fieldOfView = Mathf.SmoothDamp(
                    controlledCamera.fieldOfView,
                    aiming ? aimFieldOfView : explorationFieldOfView,
                    ref fovVelocity,
                    transitionSpeed > 0f ? 1f / transitionSpeed : 0f);

            if (phoneBlend < 1f)
            {
                BlendPhoneView(explorationFieldOfView);
                snapToTarget = phoneBlend < 1f;
            }
            SetReticleVisible(aiming && showAimReticle);
        }

        private void ReadInput()
        {
            var mouse = GameplayInput.Blocked ? null : Mouse.current;
            if (mouse == null)
            {
                aiming = false;
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * horizontalSensitivity * sensitivityMultiplier;
            pitch = Mathf.Clamp(pitch - delta.y * verticalSensitivity * sensitivityMultiplier,
                verticalRotationLimits.x, verticalRotationLimits.y);

            aiming = GameplayInput.Pressed(mouse.rightButton);

            if (!aiming)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    explorationDistance = Mathf.Clamp(explorationDistance - scroll * zoomSensitivity * 0.01f, 1.75f, 9f);
            }
        }

        private float ResolveCollisionDistance(Vector3 origin, Vector3 direction, float desiredDistance)
        {
            int count = Physics.SphereCastNonAlloc(
                origin,
                collisionRadius,
                direction,
                collisionHits,
                desiredDistance,
                collisionLayers,
                QueryTriggerInteraction.Ignore);

            float closest = desiredDistance;
            for (int i = 0; i < count; i++)
            {
                var hit = collisionHits[i];
                if (!hit.collider || hit.collider.transform == target || hit.collider.transform.IsChildOf(target)) continue;
                closest = Mathf.Min(closest, Mathf.Max(0f, hit.distance - collisionPadding));
            }
            return closest;
        }

        private void SetReticleVisible(bool visible)
        {
            if (visible && !reticleRoot) CreateReticle();
            if (reticleRoot) reticleRoot.SetActive(visible);
        }

        private void CreateReticle()
        {
            reticleRoot = new GameObject("A33AimReticle", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = reticleRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = reticleRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            reticleSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            CreateReticleBar(reticleRoot.transform, "Vertical", new Vector2(2f, 12f));
            CreateReticleBar(reticleRoot.transform, "Horizontal", new Vector2(12f, 2f));
        }

        private void CreateReticleBar(Transform parent, string objectName, Vector2 size)
        {
            var bar = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bar.transform.SetParent(parent, false);
            var rect = (RectTransform)bar.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            var image = bar.GetComponent<Image>();
            image.sprite = reticleSprite;
            image.color = new Color(0.82f, 0.92f, 1f, 0.88f);
            image.raycastTarget = false;
        }

        private void RestoreCursor()
        {
            if (!cursorCaptured) return;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisibility;
            cursorCaptured = false;
        }
    }
}
