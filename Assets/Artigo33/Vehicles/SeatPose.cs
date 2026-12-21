using UnityEngine;
using static Artigo33.VehicleState;

namespace Artigo33
{
    // Runs only on the driver controller's IK pass. Goals relative to the animated
    // pelvis keep retargeted limbs in the cabin before the final seat alignment.
    [RequireComponent(typeof(Animator))]
    public sealed class SeatPose : MonoBehaviour
    {
        Animator animator;
        VehicleInteraction vehicle;
        void Awake() => animator = GetComponent<Animator>();
        bool remote;
        public void Bind(VehicleInteraction car, bool remoteSeat = false)
        {
            vehicle = car;
            remote = remoteSeat;
        }

        void OnAnimatorIK(int layer)
        {
            if (!vehicle || layer != 0) return;
            float p = vehicle.Phase;
            float weight = remote ? 1f : vehicle.State switch
            {
                VEHICLE_ENTERING => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.44f, .82f, p)),
                VEHICLE_EXITING => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, .46f, p)),
                VEHICLE_OCCUPIED or VEHICLE_DRIVING => 1,
                _ => 0
            };
            if (weight <= 0) return;
            var pelvis = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            void Goal(AvatarIKGoal bone, Vector3 point, float strength)
            {
                animator.SetIKPositionWeight(bone, weight * strength);
                animator.SetIKPosition(bone, pelvis + vehicle.transform.TransformVector(point - vehicle.seat.localPosition));
            }
            if (!vehicle.IsDriver)
            {
                void Rest(AvatarIKGoal bone, float x, float y, float z)
                {
                    animator.SetIKPositionWeight(bone, weight * .9f);
                    animator.SetIKPosition(bone, pelvis + vehicle.seat.rotation * new Vector3(x, y, z));
                }
                Rest(AvatarIKGoal.LeftFoot, -.15f, -.32f, .43f);
                Rest(AvatarIKGoal.RightFoot, .15f, -.32f, .43f);
                Rest(AvatarIKGoal.LeftHand, -.16f, .09f, .29f);
                Rest(AvatarIKGoal.RightHand, .16f, .09f, .29f);
                return;
            }
            Goal(AvatarIKGoal.LeftFoot, vehicle.leftFoot, 1);
            Goal(AvatarIKGoal.RightFoot, vehicle.rightFoot, 1);
            var turn = Quaternion.AngleAxis(-vehicle.Car.Steering, Vector3.forward);
            Goal(AvatarIKGoal.LeftHand, vehicle.wheelCenter + turn * new Vector3(-.15f, .055f, 0), .88f);
            Goal(AvatarIKGoal.RightHand, vehicle.wheelCenter + turn * new Vector3(.15f, .055f, 0), .88f);
        }
    }
}