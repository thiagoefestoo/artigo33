using MotionMatching.Gameplay;
using UnityEngine;

namespace Artigo33
{
    /// <summary>
    /// Experimental visual-animation adapter. It consumes the same normalized body-space
    /// velocity supplied to BodyAnimation; it never moves or predicts the gameplay root.
    /// Motion Matching remains opt-in on the visual Animator and falls back to Mecanim when
    /// its controller/data are absent.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class A33MotionMatchingBridge : MonoBehaviour
    {
        [SerializeField, Tooltip("Editor-only experiment switch. Keep off until a compatible Motion Matching dataset is assigned.")]
        bool useMotionMatching;
        [SerializeField, Min(0.1f)] float locomotionMaxSpeed = 5f;
        [SerializeField] MotionMatchingComponent motionMatching;
        [SerializeField] TrajectoryMaker trajectoryMaker;

        Animator targetAnimator;
        bool warnedMissingSetup;

        public bool IsActive => useMotionMatching && motionMatching && trajectoryMaker &&
            motionMatching.IsInitialized && motionMatching.motionMatchingController && targetAnimator && targetAnimator.isHuman;

        void Awake() => ResolveReferences();

        void OnValidate()
        {
            if (!motionMatching) motionMatching = GetComponentInChildren<MotionMatchingComponent>(true);
            if (!trajectoryMaker) trajectoryMaker = GetComponentInChildren<TrajectoryMaker>(true);
            if (!targetAnimator) targetAnimator = motionMatching ? motionMatching.GetComponent<Animator>() : GetComponentInChildren<Animator>(true);
            if (trajectoryMaker) trajectoryMaker.ConfigureArtigo33(locomotionMaxSpeed, false);
        }

        void ResolveReferences()
        {
            if (!motionMatching) motionMatching = GetComponentInChildren<MotionMatchingComponent>(true);
            if (!trajectoryMaker) trajectoryMaker = GetComponentInChildren<TrajectoryMaker>(true);
            if (!targetAnimator) targetAnimator = motionMatching ? motionMatching.GetComponent<Animator>() : GetComponentInChildren<Animator>(true);
            if (trajectoryMaker) trajectoryMaker.ConfigureArtigo33(locomotionMaxSpeed, false);
        }

        /// <summary>Feeds locomotion only. The vector is the body-space, normalized velocity already used by ARTIGO33.</summary>
        public bool Present(Vector2 normalizedBodyVelocity, Transform actorFrame)
        {
            if (useMotionMatching && motionMatching && trajectoryMaker && motionMatching.motionMatchingController && targetAnimator && targetAnimator.isHuman)
            {
                trajectoryMaker.ConfigureArtigo33(locomotionMaxSpeed, false);
                motionMatching.enabled = true;
                if (!motionMatching.IsInitialized && !motionMatching.InitializeMotionMatching())
                    return false;
            }
            if (!IsActive)
            {
                if (useMotionMatching && !warnedMissingSetup)
                {
                    warnedMissingSetup = true;
                    Debug.LogWarning("ARTIGO33 Motion Matching is selected but its Animator, controller dataset or trajectory setup is incomplete; the original locomotion remains active.", this);
                }
                return false;
            }

            Vector3 bodyDirection = new Vector3(normalizedBodyVelocity.x, 0f, normalizedBodyVelocity.y);
            Vector3 worldDirection = actorFrame ? actorFrame.TransformDirection(bodyDirection) : transform.TransformDirection(bodyDirection);
            trajectoryMaker.Input = worldDirection.sqrMagnitude > 0.0001f ? worldDirection.normalized * normalizedBodyVelocity.magnitude : Vector3.zero;
            trajectoryMaker.StrafeDirection = transform.forward;
            return true;
        }

        public void Clear() { if (trajectoryMaker) trajectoryMaker.Input = Vector3.zero; }
    }
}
