using UnityEngine;
using static Artigo33.VehicleState;
namespace Artigo33
{
    [RequireComponent(typeof(VehicleController))]
    public sealed class VehicleInteraction : MonoBehaviour
    {
        public Transform seat, entry, exit, focus;
        public Vector3 leftFoot = new(-.5f, .26f, .41f), rightFoot = new(-.21f, .26f, .46f);
        public Vector3 wheelCenter = new(-.345f, .875f, .32f);
        public string seatId = "driver";
        public bool rightSide;
        public Transform[] doorPanels;
        Quaternion[] closed;
        public string Label => seatId switch
        {
            "driver" => "Motorista",
            "front-right" => "Passageiro dianteiro",
            "rear-left" => "Traseiro esquerdo",
            "rear-right" => "Traseiro direito",
            _ => seatId
        };
        public bool IsDriver => seatId == "driver";
        public Quaternion Approach => entry.rotation * Quaternion.Euler(0, rightSide ? -90 : 90, 0);
        Vector3 PanelCenter => IsDriver ? transform.TransformPoint(-1.33f, .82f, .15f)
            : entry.position + transform.TransformVector(rightSide ? -.19f : .19f, .82f, .5f);
        public RuntimeAnimatorController driverController;
        public float enterTime, exitTime, range = 1.6f, safeSpeed = .45f, doorTime = .58f;
        [Header("Camera")]
        [Min(.1f)] public float distance = 4.41f;
        public float height = 2.1f;
        [Min(0)] public float orbitSensitivity = .13f, verticalSensitivity = .10f, orbitSmoothing = 7f;
        public VehicleController Car { get; private set; }
        public VehicleState State { get; private set; } = VEHICLE_IDLE;
        public string Driver { get; private set; }
        public float Phase { get; private set; }
        void Awake()
        {
            Car = GetComponent<VehicleController>();
            if (doorPanels != null) closed = System.Array.ConvertAll(doorPanels, t => t ? t.localRotation : Quaternion.identity);
        }
        public void Activate()
        {
            if (State != VEHICLE_IDLE) return;
            if (IsDriver) Car.ActivateLocalPrototype();
            State = VEHICLE_AVAILABLE;
        }
        public bool Near(Vector3 position)
        {
            var delta = entry.position - position;
            return isActiveAndEnabled && State == VEHICLE_AVAILABLE && Car.Available(seatId) && Car.Speed < safeSpeed &&
                Mathf.Abs(delta.y) < 1.6f && Vector3.ProjectOnPlane(delta, Vector3.up).magnitude < range;
        }
        bool External(Collider c, Transform player) => c && !c.isTrigger &&
            c.transform != player && !c.transform.IsChildOf(player) && !IsVehicleCollider(c);
        readonly Collider[] overlaps = new Collider[48];
        readonly RaycastHit[] groundHits = new RaycastHit[24];

        public bool FindExit(Transform player, CharacterController motor, out Vector3 landing, out int pointIndex)
        {
            if (!IsDriver)
            {
                pointIndex = 0;
                return ClearExit(player, motor, exit.position, out landing);
            }
            // Start at the authored driver door marker. Alternatives stay on the same side
            // of the car and move rearward, clear of the sill and front bodywork.
            Vector3[] candidates = {
                exit.position,
                transform.TransformPoint(-1.72f, 0f, -0.62f),
                transform.TransformPoint(-1.82f, 0f, -0.12f),
                transform.TransformPoint(-1.72f, 0f, 0.42f)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (!ClearExit(player, motor, candidates[i], out landing)) continue;
                pointIndex = i;
                return true;
            }
            landing = default;
            pointIndex = -1;
            return false;
        }

        bool IsVehicleCollider(Collider collider)
        {
            if (!collider || collider.isTrigger) return false;
            return collider.transform == transform || collider.transform.IsChildOf(transform);
        }

        public bool Clear(Transform player, CharacterController motor, Vector3 point, out Vector3 ground)
        {
            return Clear(player, motor, point, false, out ground);
        }

        public bool ClearExit(Transform player, CharacterController motor, Vector3 point, out Vector3 ground)
        {
            return Clear(player, motor, point, true, out ground);
        }

        bool Clear(Transform player, CharacterController motor, Vector3 point, bool ignoreCurrentVehicle, out Vector3 ground)
        {
            ground = default;
            // The controller remains disabled while seated, but its configured dimensions
            // are still used to validate the exit capsule.
            if (!player || !motor) return false;
            float radius = Mathf.Max(.05f, motor.radius * Mathf.Max(player.lossyScale.x, player.lossyScale.z));
            float height = Mathf.Max(radius * 2f, motor.height * player.lossyScale.y);
            Vector3 origin = point + Vector3.up * .65f;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, 1.3f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Vector3 floor = default;
            for (int i = 0; i < hitCount; i++)
            {
                var hit = groundHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(player) || IsVehicleCollider(hit.collider)) continue;
                if (hit.distance >= nearest) continue;
                if (hit.normal.y < .78f || Mathf.Abs(hit.point.y - point.y) > .32f) return false;
                nearest = hit.distance;
                floor = hit.point;
            }
            if (float.IsInfinity(nearest)) return false;

            // Entry reservation ignores only this vehicle's colliders; exit validation
            // keeps the default strict behavior and includes them.
            Vector3 center = floor + Vector3.up * (height * .5f + .03f);
            float capsuleRadius = Mathf.Max(.01f, radius - .025f);
            Vector3 bottom = center + Vector3.down * (height * .5f - capsuleRadius);
            Vector3 top = center + Vector3.up * (height * .5f - capsuleRadius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, capsuleRadius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = overlaps[i];
                if (!c || c.transform.IsChildOf(player) || c.isTrigger) continue;
                if (ignoreCurrentVehicle && IsVehicleCollider(c)) continue;
                return false;
            }

            // The open door's swept panel and the approach path must also be clear.
            var panelCenter = PanelCenter;
            var panelCount = Physics.OverlapBoxNonAlloc(panelCenter, new Vector3(.57f, .68f, .85f), overlaps,
                transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < panelCount; i++)
            {
                var c = overlaps[i];
                if (!c || c.transform.IsChildOf(player) || c.isTrigger) continue;
                if (ignoreCurrentVehicle && IsVehicleCollider(c)) continue;
                var driverDoor = Car ? Car.door : null;
                if (IsVehicleCollider(c) && (!driverDoor || (c.transform != driverDoor && !c.transform.IsChildOf(driverDoor)))) return false;
                if (!IsVehicleCollider(c)) return false;
            }
            ground = floor;
            return true;
        }

        public bool Clear(Transform player, Transform point, out Vector3 ground)
        {
            // Use the real controller dimensions even while it is disabled in the vehicle.
            var motor = player ? player.GetComponent<CharacterController>() : null;
            if (motor) return Clear(player, motor, point.position, out ground);
            ground = point.position;
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(ground + Vector3.up * .6f, Vector3.down, 1.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!External(hit.collider, player) || hit.distance >= nearest) continue;
                if (hit.normal.y < .78f || Mathf.Abs(hit.point.y - point.position.y) > .32f) return false;
                nearest = hit.distance; ground = hit.point;
            }
            if (float.IsInfinity(nearest)) return false;
            foreach (var c in Physics.OverlapCapsule(ground + Vector3.up * .55f, ground + Vector3.up * 1.54f, .51f, ~0, QueryTriggerInteraction.Ignore))
                if (External(c, player)) return false;
            // Swept space of the hinged panel and the path between the sill and the ground marker.
            foreach (var c in Physics.OverlapBox(PanelCenter, new Vector3(.57f, .68f, .85f),
                transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (External(c, player)) return false;
            return true;
        }

        bool ClearEntry(Transform player, Transform point, out Vector3 ground)
        {
            var motor = player ? player.GetComponent<CharacterController>() : null;
            if (motor && motor.enabled)
                return Clear(player, motor, point.position, true, out ground);

            return Clear(player, point, out ground);
        }
        public bool Reachable(Transform player)
        {
            var path = entry.position + Vector3.up - player.position;
            foreach (var hit in Physics.SphereCastAll(player.position, .38f, path.normalized, path.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player)) return false;
            return true;
        }
        public bool Reserve(string driver, Transform player)
        {
            if (!Car.Owns(seatId) || string.IsNullOrEmpty(driver) || Driver != null || !Near(player.position) || !Reachable(player) || !ClearEntry(player, entry, out _)) return false;
            Driver = driver; State = VEHICLE_RESERVED; Phase = 0; return true;
        }
#if DEVELOPMENT_BUILD
        internal string QaReserveBlocker(string driver, Transform player)
        {
            if (!Car.Owns(seatId)) return "server-lease-not-held";
            if (string.IsNullOrEmpty(driver)) return "character-id-empty";
            if (Driver != null) return "local-seat-occupied";
            if (!Near(player.position)) return "local-proximity";
            if (!Reachable(player)) return "entry-path-blocked";
            if (!ClearEntry(player, entry, out _)) return "door-or-landing-clearance";
            return "clear";
        }
#endif
        public bool Transition(string driver, VehicleState next)
        {
            if (Driver == null || driver != Driver) return false;
            bool valid = State switch
            {
                VEHICLE_RESERVED => next == VEHICLE_ENTERING,
                VEHICLE_ENTERING => next == VEHICLE_OCCUPIED,
                VEHICLE_OCCUPIED => next == VEHICLE_DRIVING,
                VEHICLE_DRIVING => next == VEHICLE_EXITING && Car.Speed < safeSpeed,
                VEHICLE_EXITING => next == VEHICLE_AVAILABLE,
                _ => false
            };
            if (!valid) return false;
            State = next; Phase = 0;
            if (next == VEHICLE_AVAILABLE) Driver = null;
            return true;
        }

        public bool CancelExit(string driver)
        {
            if (string.IsNullOrEmpty(driver) || Driver != driver || State != VEHICLE_EXITING || !Car) return false;
            if (IsDriver) Car.Command(default, false);
            State = VEHICLE_DRIVING;
            Phase = 0;
            Present(0, 0);
            return true;
        }
        public void Present(float phase, float door)
        {
            Phase = Mathf.Clamp01(phase);
            float fraction = Mathf.SmoothStep(0, 1, door);
            if (IsDriver) { if (Car.door) Car.SetDoor(fraction); return; }
            if (closed == null) return;
            var swing = Quaternion.AngleAxis((rightSide ? -1 : 1) * Car.openAngle * fraction, transform.up);
            for (int i = 0; i < closed.Length; i++)
            {
                var panel = doorPanels[i];
                if (panel) panel.rotation = swing * panel.parent.rotation * closed[i];
            }
        }
        public VehicleSnapshot Snapshot() => new VehicleSnapshot
        {
            vehicle = Car.vehicleId,
            driver = Driver,
            seat = seatId,
            state = State,
            position = transform.position,
            rotation = transform.rotation,
            velocity = Car.Body.linearVelocity,
            angularVelocity = Car.Body.angularVelocity,
            steering = Car.Steering,
            door = IsDriver ? Car.DoorFraction : 0,
            phase = Phase
        };
        public void ReleaseLocal(string driver)
        {
            if (Driver != driver || !Car) return;
            if (IsDriver) Car.Command(default, false);
            Present(0, 0);
            Driver = null;
            State = isActiveAndEnabled ? VEHICLE_AVAILABLE : VEHICLE_DISABLED;
        }
        Transform remote, remoteHips;
        internal Transform RemoteVisual => remote;
        internal void ShowRemote(GameObject visual)
        {
            if (!visual || !isActiveAndEnabled)
            {
                if (remote) Destroy(remote.gameObject);
                remote = remoteHips = null;
                return;
            }
            if (remote) return;
            // Use only the presentation prefab. No local input, controllers or camera.
            remote = Instantiate(visual, seat, false).transform;
            remote.localRotation = Quaternion.Euler(0, 180, 0);
            var rig = remote.GetComponentInChildren<Animator>();
            rig.runtimeAnimatorController = driverController;
            rig.SetBool("RightSide", rightSide);
            rig.Play("Driving", 0, 0);
            remoteHips = rig.GetBoneTransform(HumanBodyBones.Hips);
            rig.gameObject.AddComponent<SeatPose>().Bind(this, true);
        }
        void LateUpdate()
        {
            if (remote && remoteHips) remote.position += seat.position - remoteHips.position;
        }
        void OnDisable()
        {
            ShowRemote(null);
            if (Car) { if (IsDriver) Car.Command(default, false); Present(0, 0); }
            Driver = null; State = VEHICLE_DISABLED;
        }
        void OnEnable()
        {
            if (State == VEHICLE_DISABLED) State = VEHICLE_AVAILABLE;
        }
    }
}
