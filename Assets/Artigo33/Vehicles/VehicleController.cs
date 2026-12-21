using UnityEngine;
namespace Artigo33
{
    public enum VehicleState
    {
        VEHICLE_IDLE, VEHICLE_AVAILABLE, VEHICLE_RESERVED, VEHICLE_ENTERING,
        VEHICLE_OCCUPIED, VEHICLE_DRIVING, VEHICLE_EXITING, VEHICLE_DISABLED
    }

    public struct VehicleInput { public float drive, turn; public bool handbrake; }
    public struct VehicleSnapshot
    {
        public string vehicle, driver, seat;
        public VehicleState state;
        public Vector3 position, velocity, angularVelocity;
        public Quaternion rotation;
        public float steering, door, phase;
    }
    // Transport boundary only. Network ownership must be granted on the server.
    public interface IVehicleAuthority
    {
        void RequestSeat(string vehicle, string seat, bool enter);
        void Submit(string vehicle, uint tick, VehicleInput input);
        event System.Action<VehicleSnapshot> Received;
    }

    [RequireComponent(typeof(Rigidbody))]
    public sealed partial class VehicleController : MonoBehaviour
    {
        public string vehicleId;
        public WheelCollider[] wheels;
        public Transform[] visuals;
        public Vector3 massCenter = new(0, .39f, 0);
        [Min(0)] public float torque = 520, brakes = 1800;
        [Min(1)] public float maxSpeed = 32, reverseSpeed = 9, maxAngle = 31, steeringRate = 95;
        public Transform door;
        public float openAngle = 64;
        public Rigidbody Body { get; private set; }
        public float Speed => following && target != null ? target.speed : Body.linearVelocity.magnitude;
        public float Steering { get; private set; }
        public float DoorFraction { get; private set; }
        VehicleInput input;
        float throttle;
        bool driving;
        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.centerOfMass = massCenter;
            Body.isKinematic = true; // terrain is built only after character selection
        }
        public void ActivateLocalPrototype()
        {
            Body.isKinematic = false;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            wheels[0].ConfigureVehicleSubsteps(5, 10, 5);
        }
        public void Command(VehicleInput command, bool active)
        {
            if (active && !Owns("driver")) return;
            input = command;
            driving = active;
        }
        public void SetDoor(float fraction)
        {
            DoorFraction = Mathf.Clamp01(fraction);
            door.localRotation = Quaternion.Euler(0, openAngle * DoorFraction, 0);
        }
        void FixedUpdate()
        {
            if (Body.isKinematic) return;
            if (driving && !Owns("driver")) Command(default, false);
            float v = Vector3.Dot(Body.linearVelocity, transform.forward);
            float axis = driving ? Mathf.Clamp(input.drive, -1, 1) : 0;
            bool stop = axis * v < -.25f;
            throttle = Mathf.MoveTowards(throttle, stop ? 0 : axis, Time.fixedDeltaTime * 2.5f);
            if (axis * throttle <= 0) throttle = 0;
            float limit = axis < 0 ? reverseSpeed : maxSpeed;
            float power = torque * throttle * Mathf.Clamp01((limit - Mathf.Abs(v)) / 3);
            float angle = maxAngle * Mathf.Lerp(1, .27f, Mathf.Abs(v) / maxSpeed);
            Steering = Mathf.MoveTowards(Steering, driving ? input.turn * angle : 0, steeringRate * Time.fixedDeltaTime);
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                bool front = i < 2;
                w.steerAngle = front ? Steering : 0;
                w.motorTorque = front && !input.handbrake ? power : 0;
                w.brakeTorque = !driving || stop || (!front && input.handbrake) ? brakes : axis == 0 ? 55 : 0;
                var f = w.sidewaysFriction;
                f.stiffness = !front && input.handbrake ? .68f : 1.18f;
                w.sidewaysFriction = f;
            }
        }
        void LateUpdate()
        {
            if (Body.isKinematic) return;
            for (int i = 0; i < wheels.Length; i++)
            {
                wheels[i].GetWorldPose(out var pos, out var rot);
                visuals[i].SetPositionAndRotation(pos, rot);
            }
        }
    }
}