using MotionMatching.Gameplay;
using UnityEngine;

namespace Artigo33
{
    /// <summary>Consumes upstream root-motion callbacks without moving the actor or accumulating visual offsets.</summary>
    [DisallowMultipleComponent]
    public sealed class A33MotionMatchingRootMotionOverride : MonoBehaviour, IMotionMatchingRootMotionOverride
    {
        Vector3 authoredLocalPosition;
        Quaternion authoredLocalRotation;

        void Awake()
        {
            authoredLocalPosition = transform.localPosition;
            authoredLocalRotation = transform.localRotation;
        }

        public void PerformRootMotionMovement(Vector3 ignoredWorldPosition, Quaternion ignoredWorldRotation)
        {
            // PlayerController/CharacterController and WorldPresence own the actor transform.
            // Restore the visual rig's authored offset every animation frame to prevent drift.
            transform.localPosition = authoredLocalPosition;
            transform.localRotation = authoredLocalRotation;
        }

        void OnDisable()
        {
            transform.localPosition = authoredLocalPosition;
            transform.localRotation = authoredLocalRotation;
        }
    }
}
