using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        private const float RunSpeed = 5f;
        private const float WalkRatio = 0.45f;
        private const float TurnDegreesPerSecond = 720f;
        private BodyAnimation body;
        private CharacterController motor;
        private Transform localCamera;
        private float fallingSpeed;
        private bool inputSuspended, phoneOpen;
        private Quaternion walkingView;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private bool previewInputOverride;
        private Vector2 previewInput;
        private bool previewSlowWalk;
#endif
        internal bool WorldReady { get; set; } = true;
        internal Vector3 PredictedStep { get; private set; }
        internal bool WorldAim { get; private set; }
        internal Quaternion WorldLook => phoneOpen ? walkingView : localCamera.rotation;

        public void SetPhoneOpen(bool open)
        {
            if (open && localCamera) walkingView = localCamera.rotation;
            phoneOpen = open;
        }

        private void Awake() => motor = GetComponent<CharacterController>();

        // HUD binds only the local player, after parenting the shared visual.
        public void BindLocalCamera(Transform cameraTransform)
        {
            localCamera = cameraTransform;
            if (!localCamera) return;
            if (!TryGetComponent(out body)) body = gameObject.AddComponent<BodyAnimation>();
            body.BindLocal(GetComponentInChildren<Animator>(true));
        }

        public void SetInputSuspended(bool suspended) => inputSuspended = suspended;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Isolated Motion Matching preview only. It feeds the same CharacterController path
        // without changing network/session input or adding a player-facing control.
        public void SetMotionPreviewInput(Vector2 input, bool slowWalk)
        {
            previewInputOverride = true;
            previewInput = Vector2.ClampMagnitude(input, 1f);
            previewSlowWalk = slowWalk;
        }
#endif

        private void Update()
        {
            PredictedStep = Vector3.zero;
            WorldAim = false;
            if (inputSuspended || !localCamera || !motor || !motor.enabled) return;
            if (!WorldReady)
            {
                if (body) body.PresentMotion(Vector2.zero, false, 0, 0, WalkRatio);
                return;
            }
            var keyboard = GameplayInput.Blocked ? null : Keyboard.current;
            var input = Vector2.zero;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewInputOverride)
            {
                input = previewInput;
                keyboard = null;
            }
            else
#endif
            if (keyboard != null)
            {
                input.x = (GameplayInput.Pressed(keyboard.dKey) ? 1f : 0f) - (GameplayInput.Pressed(keyboard.aKey) ? 1f : 0f);
                input.y = (GameplayInput.Pressed(keyboard.wKey) ? 1f : 0f) - (GameplayInput.Pressed(keyboard.sKey) ? 1f : 0f);
            }

            var rotation = phoneOpen ? walkingView : localCamera.rotation;
            var forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.000001f)
                forward = Vector3.Cross(rotation * Vector3.right, Vector3.up);
            forward.Normalize();
            var move = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            bool aiming = GameplayInput.Pressed(Mouse.current?.rightButton) && Cursor.lockState == CursorLockMode.Locked;
            fallingSpeed = motor.isGrounded ? -2f : fallingSpeed - 18f * Time.deltaTime;
            bool slowWalk = keyboard != null && GameplayInput.Pressed(keyboard.leftShiftKey);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewInputOverride) slowWalk = previewSlowWalk;
#endif
            float speed = slowWalk ? RunSpeed * WalkRatio : RunSpeed;
            motor.Move((move.normalized * speed + Vector3.up * fallingSpeed) * Time.deltaTime);
            // Network prediction carries the controller's actual vertical displacement as
            // well as planar movement; visual locomotion below remains planar.
            PredictedStep = motor.velocity * Time.deltaTime;
            WorldAim = aiming;
            UpdateLocomotion(Vector3.ProjectOnPlane(motor.velocity, Vector3.up), aiming, forward);
        }

        private void UpdateLocomotion(Vector3 planarVelocity, bool aiming, Vector3 aimForward)
        {
            var facing = aiming ? aimForward : planarVelocity;
            if (facing.sqrMagnitude > 0.0025f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(facing, Vector3.up), TurnDegreesPerSecond * Time.deltaTime);

            if (body)
            {
                var local = transform.InverseTransformDirection(planarVelocity);
                var velocity = Vector2.ClampMagnitude(new Vector2(local.x, local.z) / RunSpeed, 1f);
                float alignment = Vector3.Dot(planarVelocity.normalized, aimForward);
                float pitch = Mathf.Asin(Mathf.Clamp(((phoneOpen ? walkingView : localCamera.rotation) * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg;
                body.PresentMotion(velocity, aiming, alignment, pitch, WalkRatio);
            }
        }
    }
}
