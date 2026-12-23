using UnityEngine;

namespace Artigo33
{
    /// <summary>
    /// Persistent additive arm-pose trim on the shared character visual prefab.
    /// The Animator/MxM evaluates first; this applies local bone offsets afterward.
    /// Zero offsets preserve the authored animation exactly.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(32000)]
    public sealed class A33ManualArmPose : MonoBehaviour
    {
        [Header("Additive local bone rotations (degrees)")]
        [SerializeField] bool correctionsEnabled = true;
        [SerializeField] Vector3 leftShoulder;
        [SerializeField] Vector3 leftUpperArm;
        [SerializeField] Vector3 leftForearm;
        [SerializeField] Vector3 rightShoulder;
        [SerializeField] Vector3 rightUpperArm;
        [SerializeField] Vector3 rightForearm;

        Animator rig;
        struct AppliedPose { public bool valid; public Quaternion offset, result; }
        AppliedPose lShoulder, lUpperArm, lForearm, rShoulder, rUpperArm, rForearm;

        public bool CorrectionsEnabled { get => correctionsEnabled; set => correctionsEnabled = value; }
        public Vector3 LeftShoulder { get => leftShoulder; set => leftShoulder = value; }
        public Vector3 LeftUpperArm { get => leftUpperArm; set => leftUpperArm = value; }
        public Vector3 LeftForearm { get => leftForearm; set => leftForearm = value; }
        public Vector3 RightShoulder { get => rightShoulder; set => rightShoulder = value; }
        public Vector3 RightUpperArm { get => rightUpperArm; set => rightUpperArm = value; }
        public Vector3 RightForearm { get => rightForearm; set => rightForearm = value; }

        void OnEnable() => ResolveRig();

        void OnValidate()
        {
            if (!Application.isPlaying) return;
            var instances = FindObjectsByType<A33ManualArmPose>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var instance in instances)
            {
                if (!instance || instance == this) continue;
                instance.CopySettingsFrom(this);
                instance.ApplyPoseNow();
            }
        }

        void CopySettingsFrom(A33ManualArmPose source)
        {
            correctionsEnabled = source.correctionsEnabled;
            leftShoulder = source.leftShoulder;
            leftUpperArm = source.leftUpperArm;
            leftForearm = source.leftForearm;
            rightShoulder = source.rightShoulder;
            rightUpperArm = source.rightUpperArm;
            rightForearm = source.rightForearm;
        }

        void ResolveRig()
        {
            if (!rig) rig = GetComponentInChildren<Animator>(true);
        }

        void LateUpdate()
        {
            if (Application.isPlaying) ApplyPoseNow();
        }

        /// <summary>Called after Animator, MxM and BodyAnimation have evaluated.</summary>
        public void ApplyPoseNow()
        {
            ResolveRig();
            if (!rig || !rig.isHuman) return;
            Apply(HumanBodyBones.LeftShoulder, correctionsEnabled ? leftShoulder : Vector3.zero, ref lShoulder);
            Apply(HumanBodyBones.LeftUpperArm, correctionsEnabled ? leftUpperArm : Vector3.zero, ref lUpperArm);
            Apply(HumanBodyBones.LeftLowerArm, correctionsEnabled ? leftForearm : Vector3.zero, ref lForearm);
            Apply(HumanBodyBones.RightShoulder, correctionsEnabled ? rightShoulder : Vector3.zero, ref rShoulder);
            Apply(HumanBodyBones.RightUpperArm, correctionsEnabled ? rightUpperArm : Vector3.zero, ref rUpperArm);
            Apply(HumanBodyBones.RightLowerArm, correctionsEnabled ? rightForearm : Vector3.zero, ref rForearm);
        }

        void Apply(HumanBodyBones bone, Vector3 degrees, ref AppliedPose applied)
        {
            var transform = rig.GetBoneTransform(bone);
            if (!transform) return;
            var current = transform.localRotation;
            // Animator culling can leave the previous frame's pose in place. Remove
            // our last additive correction only when that exact corrected pose is
            // still present; otherwise Animator/MxM has supplied a fresh base pose.
            var basePose = applied.valid && Quaternion.Angle(current, applied.result) < 0.01f
                ? current * Quaternion.Inverse(applied.offset) : current;
            var offset = Quaternion.Euler(degrees);
            transform.localRotation = basePose * offset;
            applied.valid = degrees.sqrMagnitude > 0.000001f;
            applied.offset = offset;
            applied.result = transform.localRotation;
        }
    }
}
