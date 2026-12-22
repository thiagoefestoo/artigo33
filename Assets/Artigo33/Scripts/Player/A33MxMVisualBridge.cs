using MxM;
using UnityEngine;

namespace Artigo33
{
    /// <summary>
    /// Optional visual-only MxM driver. ARTIGO33's controller and replicated root remain the
    /// sole owners of position, vertical motion and collision. Body-space velocity becomes an
    /// MxM trajectory request; MxM root motion is always disabled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class A33MxMVisualBridge : MonoBehaviour
    {
        [SerializeField] bool useMotionMatching;
        [SerializeField, Min(0.1f)] float maxSpeed = 5f;
        [SerializeField] MxMAnimator motionAnimator;
        [SerializeField] MxMTrajectoryGenerator trajectory;
        [SerializeField] Animator targetAnimator;
        [SerializeField, Tooltip("Mask for the MxM Animator layer. Keep ARTIGO33 arms/head outside this layer so its own locomotion and interaction layers remain authoritative.")]
        AvatarMask upperBodyControllerMask;

        bool failed;
        bool warned;
        bool controllerLayerReady;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool activeLogged;
#endif

        public bool IsActive => useMotionMatching && !failed && motionAnimator && trajectory &&
            motionAnimator.IsInitialized && targetAnimator && targetAnimator.isHuman;

        void Awake() => Resolve();

        void OnValidate()
        {
            Resolve();
            if (motionAnimator) motionAnimator.enabled = false;
            if (trajectory) trajectory.enabled = false;
        }

        void Resolve()
        {
            if (!targetAnimator) targetAnimator = GetComponent<Animator>();
            if (!motionAnimator) motionAnimator = GetComponent<MxMAnimator>();
            if (!trajectory) trajectory = GetComponent<MxMTrajectoryGenerator>();
        }

        public bool Present(Vector2 bodyVelocity, Transform actorFrame)
        {
            Resolve();
            if (!useMotionMatching || failed || !motionAnimator || !trajectory || !targetAnimator ||
                !targetAnimator.isHuman || motionAnimator.AnimData == null || motionAnimator.AnimData.Length == 0 ||
                motionAnimator.AnimData[0] == null || motionAnimator.AnimData[0].Poses == null ||
                motionAnimator.AnimData[0].Poses.Length == 0 || motionAnimator.AnimData[0].PosePredictionTimes == null ||
                motionAnimator.AnimData[0].Clips == null || motionAnimator.AnimData[0].Clips.Length == 0 ||
                !upperBodyControllerMask)
            {
                DisableMxM();
                if (useMotionMatching && !warned)
                {
                    warned = true;
                    Debug.LogWarning("ARTIGO33 MxM is unavailable or its Humanoid motion data is incomplete; the original Animator remains active.", this);
                }
                return false;
            }

            // The visual Animator is retargeted by Unity; this mask keeps existing phone,
            // equipment, head and hand controller layers while MxM supplies locomotion legs.
            motionAnimator.RootMotion = EMxMRootMotion.Off;
            motionAnimator.AngularErrorWarpType = EAngularErrorWarp.Off;
            motionAnimator.AnimationRoot = targetAnimator.transform;
            targetAnimator.applyRootMotion = false;

            trajectory.ControlMode = ETrajectoryControlMode.UserInput;
            trajectory.TrajectoryMode = ETrajectoryMoveMode.Normal;
            trajectory.MaxSpeed = maxSpeed;
            trajectory.RelativeCameraTransform = actorFrame ? actorFrame : transform;
            trajectory.InputVector = new Vector3(bodyVelocity.x, 0f, bodyVelocity.y);

            if (!motionAnimator.isActiveAndEnabled)
            {
                trajectory.enabled = true;
                motionAnimator.enabled = true;
                return false; // Unity invokes MxM's Start before the next visual update.
            }

            if (!motionAnimator.IsInitialized) return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!activeLogged)
            {
                activeLogged = true;
                Debug.Log($"[A33Motion] MxM active on visual Animator '{targetAnimator.name}'; root motion off.", this);
            }
#endif
            if (!controllerLayerReady)
            {
                motionAnimator.SetControllerLayerWeight(1f);
                controllerLayerReady = true;
            }
            return IsActive;
        }

        public void Clear()
        {
            if (trajectory) trajectory.InputVector = Vector3.zero;
        }

        /// <summary>Vehicle seat clips own the visual Animator while the physical controller is suspended.</summary>
        public void SuspendForVehicle()
        {
            Clear();
            DisableMxM();
        }

        void DisableMxM()
        {
            if (trajectory)
            {
                trajectory.InputVector = Vector3.zero;
                trajectory.enabled = false;
            }
            if (motionAnimator) motionAnimator.enabled = false;
            controllerLayerReady = false;
        }
    }
}
