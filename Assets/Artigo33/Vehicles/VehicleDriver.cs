using UnityEngine;
using UnityEngine.InputSystem;
using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using static Artigo33.VehicleState;

namespace Artigo33
{
    // Only the local avatar requests a seat and reads input.
    [DefaultExecutionOrder(-50)]
    public sealed class VehicleDriver : MonoBehaviour
    {
        VehicleInteraction[] cars;
        VehicleInteraction active, near;
        PlayerCameraController orbit;
        PlayerController movement;
        BodyAnimation body;
        ShoulderPose pose;
        LocalPistol equipment;
        PhoneInventoryTest phone;
        CharacterController motor;
        Animator animator;
        A33MxMVisualBridge mxmVisual;
        RuntimeAnimatorController walking;
        SeatPose seatPose;
        Transform hips, socket, leftFoot, rightFoot;
        readonly RaycastHit[] cameraHits = new RaycastHit[32];
        bool riding;
        Vector3 start, outside, savedLocal, exitLocal;
        Quaternion startRot, savedRotation;
        float elapsed, yaw, pitch, armLength;
        bool visible, closing;
        string id;
        public void Bind(PlayerCameraController camera, string character)
        {
            id = character; orbit = camera;
            phone = GetComponent<PhoneInventoryTest>();
            movement = GetComponent<PlayerController>(); body = GetComponent<BodyAnimation>();
            pose = GetComponent<ShoulderPose>(); equipment = GetComponent<LocalPistol>();
            motor = GetComponent<CharacterController>(); animator = GetComponentInChildren<Animator>();
            mxmVisual = animator ? animator.GetComponent<A33MxMVisualBridge>() : null;
            seatPose = animator.gameObject.AddComponent<SeatPose>();
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            socket = animator.GetBoneTransform(HumanBodyBones.RightHand).Find("WeaponSocket_RightHand");
            cars = FindObjectsByType<VehicleInteraction>();
            foreach (var c in cars)
            {
                c.Activate();
                if (c.IsDriver) c.Car.Connect(GameManager.Instance.Api);
            }
        }
        void OnGUI()
        {
            if (!near || active || equipment.MenuOpen) return;
            var storePanel=GetComponent<StoreInteraction>();
            if (storePanel && storePanel.HasNearby) return;
            var tradePanel=GetComponent<PlayerTradeInteraction>();
            if (tradePanel && tradePanel.HasNearby) return;
            if (GameplayInput.Blocked || phone && phone.OwnsInput) return;
            using (Artigo33WorldUi.Begin())
            {
                float scale = Mathf.Clamp(Screen.height / 900f, .72f, 1.15f);
                Artigo33WorldUi.DrawPrompt(new Rect(Screen.width * .5f - 165f * scale,
                    Screen.height * .79f, 330f * scale, 54f * scale), "E", near.Label,
                    near.IsDriver ? "Entrar como motorista" : "Entrar como passageiro");
            }
        }
        void Update()
        {
            var k = Keyboard.current;
            bool blocked = GameplayInput.Blocked || equipment.MenuOpen || !Application.isFocused || k == null;
            bool request = !blocked && k.eKey.wasPressedThisFrame;
            if (riding && (!active || !active.Car || !active.Car.Owns(active.seatId))) { Release(); return; }
            if (!active)
            {
                var storagePanel=GetComponent<Artigo33.Economy.PersonalStorageInteraction>();
                if (request && !(phone && phone.OwnsInput) && storagePanel && storagePanel.HasNearby && storagePanel.TryOpen()) return;
                var storePanel = GetComponent<StoreInteraction>();
                if (request && !(phone && phone.OwnsInput) && storePanel && storePanel.HasNearby && storePanel.TryOpen()) return;
                var dropPanel = GetComponent<WorldDropInteraction>();
                if (request && !(phone && phone.OwnsInput) && dropPanel && dropPanel.HasNearby && dropPanel.TryOpen()) return;
                var tradePanel = GetComponent<PlayerTradeInteraction>();
                if (request && !(phone && phone.OwnsInput) && tradePanel && tradePanel.HasNearby && tradePanel.TryOpen()) return;
                near = null;
                if (blocked || (phone && phone.OwnsInput) || equipment.Ammo?.Reloading == true || !motor.isGrounded) return;
                float best = float.MaxValue;
                foreach (var c in cars)
                {
                    if (!c || !c.Near(transform.position) || !c.Reachable(transform)) continue;
                    float d = (transform.position - c.entry.position).sqrMagnitude;
                    if (d < best) { best = d; near = c; }
                }
                if (request && near && !pending) Request(near);
                return;
            }
            if (active.State != VEHICLE_EXITING) outside = active.exit.position;
            if (!active.isActiveAndEnabled) { Release(); return; }
            if (!blocked && k.tKey.wasPressedThisFrame)
            {
                bool driver = active.IsDriver && active.seatId == "driver";
                bool reserved = active.Car && active.Car.Owns(active.seatId);
#if DEBUG || UNITY_EDITOR
                Debug.Log($"[PoloLighting] T capturada. bloqueado={blocked}, motorista={driver}, reservaVálida={reserved}", this);
#endif
                if (!blocked && driver && reserved)
                    active.Car.RequestLights(id, GetComponent<WorldPresence>());
#if DEBUG || UNITY_EDITOR
                else Debug.Log($"[PoloLighting] Acionamento bloqueado. focoOuMenu={blocked}, motorista={driver}, reservaVálida={reserved}", this);
#endif
            }
            var limits = orbit.OrbitLimits;
            if (!blocked && Mouse.current != null)
            {
                var delta = Mouse.current.delta.ReadValue();
                float sensitivity = orbit ? orbit.CameraSensitivity : 1f;
                yaw += delta.x * active.orbitSensitivity * sensitivity;
                pitch -= delta.y * active.verticalSensitivity * sensitivity;
            }
            float elevation = Mathf.Atan2(active.height, active.distance) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, limits.x - elevation, limits.y - elevation);
            bool freeCursor = equipment.MenuOpen || GameplayInput.Editing;
            Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = freeCursor;
            elapsed += Time.deltaTime;
            float door = active.doorTime;
            switch (active.State)
            {
                case VEHICLE_RESERVED:
                    float approach = Mathf.SmoothStep(0, 1, elapsed / .5f);
                    transform.SetPositionAndRotation(Vector3.Lerp(start, active.entry.position + Vector3.up, approach),
                        Quaternion.Slerp(startRot, active.Approach, approach));
                    active.Present(approach, (elapsed - .5f) / door);
                    if (elapsed >= .5f + door)
                    {
                        walking = animator.runtimeAnimatorController;
                        savedLocal = animator.transform.localPosition; savedRotation = animator.transform.localRotation;
                        animator.runtimeAnimatorController = active.driverController;
                        animator.SetBool("RightSide", active.rightSide);
                        animator.Play("Entering Car", 0, 0);
                        Change(VEHICLE_ENTERING);
                    }
                    break;
                case VEHICLE_ENTERING:
                    active.Present(elapsed / active.enterTime, 1);
                    if (elapsed >= active.enterTime)
                    {
                        animator.CrossFadeInFixedTime("Driving", .24f, 0, 0);
                        Change(VEHICLE_OCCUPIED);
                    }
                    break;
                case VEHICLE_OCCUPIED:
                    active.Present(elapsed / door, 1 - elapsed / door);
                    if (elapsed >= door) Change(VEHICLE_DRIVING);
                    break;
                case VEHICLE_DRIVING:
                    if (!blocked && active.IsDriver && !(phone && phone.OwnsInput) &&
                        k.fKey.wasPressedThisFrame && TryGetComponent<WorldPresence>(out var world))
                        active.Car.RequestLights(id, world);
                    if (request && active.Car.Speed < active.safeSpeed &&
                        active.FindExit(transform, motor, out var landing, out _))
                    {
                        outside = landing;
                        exitLocal = active.transform.InverseTransformPoint(landing);
                        if (active.IsDriver) active.Car.Command(default, false);
                        if (Change(VEHICLE_EXITING))
                        {
                            if (TryGetComponent<WorldPresence>(out var session))
                                active.Car.RequestLights(id, session, exiting: true);
                            break;
                        }
                    }
                    if (active.IsDriver) active.Car.Command(blocked ? default : new VehicleInput
                    {
                        drive = (GameplayInput.Pressed(k.wKey) ? 1 : 0) - (GameplayInput.Pressed(k.sKey) ? 1 : 0),
                        turn = (GameplayInput.Pressed(k.dKey) ? 1 : 0) - (GameplayInput.Pressed(k.aKey) ? 1 : 0),
                        handbrake = GameplayInput.Pressed(k.spaceKey)
                    }, !blocked);
                    break;
                case VEHICLE_EXITING:
                    if (!active.IsDriver)
                    {
                        if (active.Car.Speed >= active.safeSpeed) { RecoverFailedExit(); break; }
                        outside = active.transform.TransformPoint(exitLocal);
                    }
                    float p = (elapsed - door) / active.exitTime;
                    if (p >= 0 && !closing)
                    {
                        animator.CrossFadeInFixedTime("Exiting Car", .2f, 0, 0);
                        closing = true;
                    }
                    active.Present(p, p <= 1 ? elapsed / door : 1 - (elapsed - door - active.exitTime) / door);
                    if (elapsed >= door * 2 + active.exitTime)
                    {
                        if (active.ClearExit(transform, motor, outside, out var confirmedLanding))
                        {
                            outside = confirmedLanding;
                            if (active.IsDriver) active.Car.Command(default, false);
                            if (active.Transition(id, VEHICLE_AVAILABLE)) Release();
                            else RecoverFailedExit();
                        }
                        else RecoverFailedExit();
                    }
                    break;
            }
        }
        bool Change(VehicleState next)
        {
            if (!active.Transition(id, next)) return false;
            elapsed = 0;
            return true;
        }

        void RecoverFailedExit()
        {
            var vehicle = active;
            if (!vehicle) return;
            if (vehicle.IsDriver) vehicle.Car.Command(default, false);
            if (!vehicle.CancelExit(id))
            {
                Debug.LogError("NÃƒÆ’Ã‚Â£o foi possÃƒÆ’Ã‚Â­vel recuperar o estado do motorista apÃƒÆ’Ã‚Â³s cancelar o desembarque.", this);
                return;
            }

            outside = vehicle.exit.position;
            elapsed = 0;
            closing = false;
            animator.CrossFadeInFixedTime("Driving", .2f, 0, 0);
        }
        bool pending;
        async void Request(VehicleInteraction target)
        {
            pending = true;
            var car = target.Car;
            try
            {
                if (!await car.Enter(id, target.seatId))
                {
#if DEVELOPMENT_BUILD
                    Debug.LogWarning("[A33MotionQA][Vehicle] server lease denied or returned empty.", this);
#endif
                    return;
                }
#if DEVELOPMENT_BUILD
                Debug.Log($"[A33MotionQA][Vehicle] server lease accepted; reserve-check={target.QaReserveBlocker(id, transform)}", this);
#endif
                if (!this || !isActiveAndEnabled || !target || near != target || equipment.MenuOpen ||
                    (phone && phone.OwnsInput) || equipment.Ammo?.Reloading == true || !motor.isGrounded || !Application.isFocused ||
                    !target.Reserve(id, transform))
                {
#if DEVELOPMENT_BUILD
                    if (target) Debug.LogWarning($"[A33MotionQA][Vehicle] local reserve rejected; focused={Application.isFocused}, nearSame={near == target}, grounded={motor && motor.isGrounded}, blocker={target.QaReserveBlocker(id, transform)}", this);
#endif
                    if (car && target) car.Leave(id, target.seatId);
                    return;
                }
                Begin();
            }
            finally { pending = false; }
        }
        void Begin()
        {
            riding = true; active = near; seatPose.Bind(active); near = null; elapsed = pitch = 0; closing = false;
            yaw = orbit.transform.eulerAngles.y;
            armLength = Vector3.Distance(orbit.transform.position, active.focus.position);
            start = transform.position; startRot = transform.rotation;
            // The seat controller replaces the character visual controller below. Stop MxM's
            // playable layer first so it cannot keep writing a stale locomotion pose over entry,
            // driving, or exit clips. BodyAnimation reactivates it after the normal release path.
            if (mxmVisual) mxmVisual.SuspendForVehicle();
            movement.enabled = pose.enabled = body.enabled = equipment.enabled = motor.enabled = false;
            if (socket) { visible = socket.gameObject.activeSelf; socket.gameObject.SetActive(false); }
            outside = start - Vector3.up;
            orbit.enabled = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
#if DEVELOPMENT_BUILD
        internal bool QaRequestNearestVehicle()
        {
            if (riding || pending || !motor || !motor.isGrounded) return false;
            VehicleInteraction candidate = null;
            float best = float.MaxValue;
            foreach (var car in cars)
            {
                if (!car || !car.Near(transform.position) || !car.Reachable(transform)) continue;
                float distance = (transform.position - car.entry.position).sqrMagnitude;
                if (distance < best) { best = distance; candidate = car; }
            }
            if (!candidate) return false;
            near = candidate;
            Request(candidate); // Exercise the normal server reservation and vehicle state path.
            return true;
        }

        internal bool QaRequestVehicleExit()
        {
            if (!riding || !active || active.State != VEHICLE_DRIVING || active.Car.Speed >= active.safeSpeed ||
                !active.FindExit(transform, motor, out var landing, out _)) return false;
            outside = landing;
            exitLocal = active.transform.InverseTransformPoint(landing);
            if (active.IsDriver) active.Car.Command(default, false);
            if (!Change(VEHICLE_EXITING)) return false;
            if (TryGetComponent<WorldPresence>(out var session)) active.Car.RequestLights(id, session, exiting: true);
            return true;
        }

        internal bool QaIsRiding => riding;
        internal bool QaIsDriving => riding && active && active.State == VEHICLE_DRIVING;
#endif
        void LateUpdate()
        {
            if (!active) return;
            var car = active.transform;
            if (active.State != VEHICLE_RESERVED)
            {
                // Anchor the retargeted pelvis once. Clip translation must not add to the vehicle path.
                float p = active.Phase;
                Vector3 target = active.seat.position;
                if (active.State == VEHICLE_ENTERING)
                    target = Vector3.Lerp(active.entry.position + Vector3.up * .96f, target,
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .78f, p)));
                if (active.State == VEHICLE_EXITING)
                    target = Vector3.Lerp(target, outside + Vector3.up * .96f,
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .61f, p)));
                // The entry source travels along +Z, across the left door in car space.
                float turn = active.State == VEHICLE_ENTERING ? 1f :
                    active.State == VEHICLE_OCCUPIED ? 1f - Mathf.Clamp01(elapsed / .24f) : 0f;
                transform.rotation = Quaternion.Slerp(active.seat.rotation, active.Approach, turn);
                if (active.State == VEHICLE_EXITING)
                    transform.rotation = Quaternion.Slerp(active.seat.rotation, active.exit.rotation,
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .61f, p)));
                if (active.State == VEHICLE_ENTERING || active.State == VEHICLE_EXITING)
                {
                    float floor = active.State == VEHICLE_ENTERING ? active.entry.position.y : outside.y;
                    float lowest = Mathf.Min(leftFoot.position.y, rightFoot.position.y);
                    target.y = Mathf.Max(target.y, floor + .12f + hips.position.y - lowest);
                }
                transform.position += target - hips.position;
            }
            var cam = orbit.transform;
            var pivot = active.focus.position;
            var offset = Quaternion.Euler(pitch, yaw, 0) * new Vector3(0, active.height, -active.distance);
            float smooth = active.orbitSmoothing <= 0 ? 1 : 1 - Mathf.Exp(-active.orbitSmoothing * Time.deltaTime);
            // Smooth in orbit space so vehicle translation never steers the camera.
            var rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(-offset), smooth);
            var arm = rotation * Vector3.back * Mathf.Lerp(armLength, offset.magnitude, smooth);
            float length = Clearance(pivot, arm, car);
            if (length < 2.55f && length < arm.magnitude)
            {
                // Raise the orbit above the roof when a wall blocks the side view.
                var high = arm.normalized + Vector3.up * 2.5f;
                var alternative = high.normalized * Mathf.Min(active.distance, 4f);
                var safe = Clearance(pivot, alternative, car);
                if (safe > length) { arm = alternative; length = safe; }
            }
            armLength = length;
            cam.position = pivot + arm.normalized * length;
            cam.rotation = Quaternion.LookRotation(-arm.normalized);
        }
        float Clearance(Vector3 pivot, Vector3 arm, Transform car)
        {
            float length = arm.magnitude;
            int count = Physics.SphereCastNonAlloc(pivot, .24f, arm.normalized, cameraHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = cameraHits[i];
                if (!hit.transform.IsChildOf(car) && !hit.transform.IsChildOf(transform))
                    length = Mathf.Min(length, Mathf.Max(.05f, hit.distance - .05f));
            }
            return length;
        }
        void OnDisable()
        {
            if (riding && gameObject.activeInHierarchy) Release();
            else if (riding) EndSeat();
        }
        void OnDestroy()
        {
            EndSeat();
            if (riding) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }
        void EndSeat(Vector3? landing = null)
        {
            if (!active) return;
            active.ReleaseLocal(id);
            if (active.Car) active.Car.Leave(id, active.seatId, landing);
        }
        void Release()
        {
            EndSeat(outside);
            seatPose.Bind(null);
            if (walking)
            {
                animator.runtimeAnimatorController = walking;
                animator.transform.SetLocalPositionAndRotation(savedLocal, savedRotation);
                animator.Rebind(); walking = null;
            }
            PlaceCharacterAtGround(outside, active ? active.exit.rotation : startRot);
            if (socket) socket.gameObject.SetActive(visible);
            motor.enabled = movement.enabled = body.enabled = pose.enabled = equipment.enabled = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            orbit.enabled = true;
            orbit.BindLocalPlayer(transform, true, true);
            orbit.SetMenuOpen(equipment.MenuOpen);
            riding = false; active = null;
        }

        void PlaceCharacterAtGround(Vector3 ground, Quaternion rotation)
        {
            transform.rotation = rotation;
            Vector3 centerOffset = transform.TransformVector(motor.center);
            float scaledHeight = motor.height * Mathf.Abs(transform.lossyScale.y);
            transform.position = ground - centerOffset + Vector3.up * (scaledHeight * .5f);
        }
    }
}
