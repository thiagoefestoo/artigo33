using Artigo33.Combat;
using UnityEngine;

namespace Artigo33
{
    // After the camera orbit and Humanoid evaluation, before LocalPistol (200).
    // One post-animation pass. Restore its inputs before the next Animator evaluation.
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class ShoulderPose : MonoBehaviour
    {
        static readonly int Aiming = Animator.StringToHash("IsAiming");
        public bool PhoneOpen { get; set; }
        Animator avatar;
        Camera view;
        LocalPistol equipment;
        static readonly int Equipped = Animator.StringToHash("IsEquipped");
        static readonly int Reloading = Animator.StringToHash("IsReloading");
        static readonly int MoveX = Animator.StringToHash("MoveX");
        static readonly int MoveY = Animator.StringToHash("MoveY");
        static readonly int Sector = Animator.StringToHash("Longitudinal");
        Chain right, left, rightLeg, leftLeg;
        Tests.InventoryEquipment.EquipmentController gear;
        float stride, freeSpeed;
        int strafeLayer = -1;
        float strafeBlend;
        Vector2 strafeDirection;
        Transform hips, spine;
        Vector3 leftPlant, rightPlant;
        bool leftPlanted, rightPlanted;

        void Start() => gear = GetComponent<Tests.InventoryEquipment.EquipmentController>();

        void SwingArms(float speed)
        {
            // Follow the opposite foot so the overlay stays in phase with the locomotion clip.
            float separation = Vector3.Dot(leftLeg.wrist.position-rightLeg.wrist.position,transform.forward);
            float follow = 1f-Mathf.Exp(-14f*Time.deltaTime);
            stride = Mathf.Lerp(stride,Mathf.Clamp(separation / Mathf.Max(.1f,leftLeg.Length*.65f),-1f,1f),follow);
            freeSpeed = Mathf.MoveTowards(freeSpeed,Mathf.Clamp01(speed),Time.deltaTime*5f);
            if (freeSpeed <= 0f) return;
            SavePose();
            float swing = stride * 9f * freeSpeed;
            var axis = transform.right;
            right.upper.rotation = Quaternion.AngleAxis(3f*freeSpeed-swing,axis)*right.upper.rotation;
            left.upper.rotation = Quaternion.AngleAxis(3f*freeSpeed+swing,axis)*left.upper.rotation;
            right.lower.rotation = Quaternion.AngleAxis(-10f*freeSpeed-swing*.25f,axis)*right.lower.rotation;
            left.lower.rotation = Quaternion.AngleAxis(-10f*freeSpeed+swing*.25f,axis)*left.lower.rotation;
        }
        Transform chest, rightShoulder, leftShoulder;
        Transform[] bones;
        Quaternion[] basePose;
        Quaternion remoteLook;
        Vector2 travel;
        float weight, stepWeight, phase;
        bool applied, remote;
        [Header("Recuo visual dos braços")]
        [SerializeField, Range(0f, 2f)] float intensidade = 1f;
        [SerializeField, Range(.5f, 2f)] float velocidade = 1f;
        [SerializeField, Range(0f, 1f)] float suavizacao = .85f;
        float recoil, kickTime;
        double reloadStart;
        float reloadDuration, reloadBlend;
        bool timedReload;
        Transform propRoot;
        Vector3 restPosition;
        Quaternion restRotation;

        // Both clocks are in scaled game time. A remote presenter can map a snapshot
        // to this timeline without reading input or replicating skeletal transforms.
        public void SetRemoteReload(float elapsed, float duration)
        {
            if (!remote || duration <= 0f) return;
            reloadStart = Time.timeAsDouble - Mathf.Clamp(elapsed, 0f, duration);
            reloadDuration = duration;
            timedReload = true;
        }

        void BeginReload(uint sequence)
        {
            reloadStart = Time.timeAsDouble;
            timedReload = true;
        }

        void Disconnect()
        {
            recoil = kickTime = 0f;
            if (!equipment) return;
            equipment.PredictedReload -= BeginReload;
            equipment.PredictedShot -= OnShot;
        }

        void OnShot(uint sequence, Vector3 origin, Vector3 target, bool hit)
        {
            if (!PhoneOpen) kickTime = .045f;
        }

        void OnEnable() => Connect();

        void Connect()
        {
            if (!equipment || remote) return;
            Disconnect();
            equipment.PredictedReload += BeginReload;
            equipment.PredictedShot += OnShot;
        }

        public void Bind(Animator target, Camera camera, LocalPistol local)
        {
            if (!target || !target.isHuman || !camera || !local)
            {
                Debug.LogWarning("Postura indisponível. Verifique o Avatar e a câmera local.", this);
                enabled = false;
                return;
            }
            Disconnect();
            var config = Resources.Load<PistolConfig>("A33Pistol");
            reloadDuration = config && config.reload ? config.reload.length : 0f;
            view = camera;
            equipment = local;
            remote = false;
            if (!TryGetComponent<ArmRecoilPass>(out var pass)) pass = gameObject.AddComponent<ArmRecoilPass>();
            pass.pose = this;
            if (isActiveAndEnabled) Connect();
            CacheRig(target);
        }

        // Remote presentation takes the same Animator parameters plus an interpolated
        // world-space gaze. It never polls a camera, input device or local combat state.
        public void BindRemote(Animator target)
        {
            Disconnect();
            if (!TryGetComponent<ArmRecoilPass>(out var pass)) pass = gameObject.AddComponent<ArmRecoilPass>();
            pass.pose = this;
            view = null;
            equipment = null;
            remote = true;
            remoteLook = transform.rotation;
            CacheRig(target);
        }

        public void SetRemoteLook(Quaternion direction) => remoteLook = direction;

        internal void PresentRemoteShot()
        {
            if (remote && !PhoneOpen) kickTime = .045f;
        }

        bool Unarmed => remote ? !avatar.GetBool(Equipped) :
            equipment && !equipment.Equipped && (!gear || !gear.Equipped);

        void CacheRig(Animator target)
        {
            Restore();
            avatar = target;
            if (!target || !target.isHuman || !target.transform.IsChildOf(transform))
            {
                enabled = false;
                return;
            }
            right = new Chain(target, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            propRoot = right.Valid ? right.wrist.Find(
                "WeaponSocket_RightHand/Pistol_Compact_East.Rig/Pistol_Compact_East.Rig/Body") : null;
            if (propRoot) propRoot.GetLocalPositionAndRotation(out restPosition, out restRotation);
            left = new Chain(target, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            rightLeg = new Chain(target, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            leftLeg = new Chain(target, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            chest = target.GetBoneTransform(HumanBodyBones.UpperChest) ?? target.GetBoneTransform(HumanBodyBones.Chest);
            rightShoulder = target.GetBoneTransform(HumanBodyBones.RightShoulder);
            leftShoulder = target.GetBoneTransform(HumanBodyBones.LeftShoulder);
            hips = target.GetBoneTransform(HumanBodyBones.Hips);
            spine = target.GetBoneTransform(HumanBodyBones.Spine);
            strafeLayer = target.GetLayerIndex("UnarmedStrafe");
            strafeBlend = 0f;
            leftPlanted = rightPlanted = false;
            bones = new[] {chest, rightShoulder, leftShoulder, right.upper, right.lower, right.wrist,
                left.upper, left.lower, left.wrist, rightLeg.upper, rightLeg.lower, rightLeg.wrist,
                leftLeg.upper, leftLeg.lower, leftLeg.wrist, hips, spine};
            basePose = new Quaternion[bones.Length];
            timedReload = false;
            reloadBlend = 0f;
            weight = stepWeight = phase = 0f;
            travel = Vector2.zero;
            enabled = right.Valid && left.Valid && chest;
            if (!enabled) Debug.LogError("ShoulderPose: mapeamento Humanoid incompleto.", this);
        }

        void Update()
        {
            Restore();
            if (strafeLayer < 0 || !avatar || !avatar.isInitialized) return;
            bool free = !PhoneOpen && Unarmed && weight <= 0f
                && (remote ? !avatar.GetBool(Reloading) : !equipment.MenuOpen && equipment.Ammo?.Reloading != true)
                && hips && spine && leftLeg.Valid && rightLeg.Valid;
            Vector2 move = new Vector2(avatar.GetFloat(MoveX),avatar.GetFloat(MoveY));
            Vector2 direction = move.normalized;
            float lateral = free && avatar.GetBool(Aiming) && move.sqrMagnitude > .0025f
                ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.70f,Mathf.Abs(direction.x))) : 0;
            if (lateral > 0)
                strafeDirection = strafeBlend == 0 ? direction :
                    Vector2.Lerp(strafeDirection,direction,1-Mathf.Exp(-15f*Time.deltaTime));
            strafeBlend = free ? Mathf.MoveTowards(strafeBlend,lateral,Time.deltaTime*8f) : 0;
            avatar.SetLayerWeight(strafeLayer,strafeBlend);
            if (strafeBlend == 0) leftPlanted = rightPlanted = false;
        }

        void AlignStride()
        {
            var rightFoot = rightLeg.wrist.position;
            var leftFoot = leftLeg.wrist.position;
            var rightRotation = rightLeg.wrist.rotation;
            var leftRotation = leftLeg.wrist.rotation;
            var upper = spine.rotation;
            float yaw = strafeDirection.x * (16f + 14f*strafeDirection.y);
            hips.rotation = Quaternion.AngleAxis(yaw*strafeBlend,transform.up)*hips.rotation;
            spine.rotation = upper;
            AlignFoot(rightLeg,rightFoot,rightRotation,leftFoot.y,1,yaw,ref rightPlanted,ref rightPlant);
            AlignFoot(leftLeg,leftFoot,leftRotation,rightFoot.y,-1,yaw,ref leftPlanted,ref leftPlant);
        }

        void AlignFoot(Chain leg, Vector3 foot, Quaternion rotation, float otherHeight,
            float side, float yaw, ref bool planted, ref Vector3 anchor)
        {
            // Reorient the existing walk/run stride, preserving its lift and contact timing.
            var local = transform.InverseTransformPoint(foot);
            float reach = Vector3.Dot(foot-hips.position,transform.forward);
            float width = leg.Length*.17f;
            float spread = Mathf.Max(width*.5f,width + side*reach*strafeDirection.x);
            local.x = side*spread;
            local.z += reach*(strafeDirection.y-1);
            var goal = transform.TransformPoint(local);
            if (foot.y-otherHeight > .025f || strafeBlend < .65f) planted = false;
            else if (!planted && foot.y <= otherHeight && strafeBlend >= .65f)
            {
                anchor = goal;
                planted = true;
            }
            if (planted)
            {
                anchor.y = goal.y;
                goal += Vector3.ClampMagnitude(anchor-goal,leg.Length*.12f);
                float gap = side*Vector3.Dot(goal-transform.position,transform.right);
                if (gap < width*.5f) goal += transform.right*(side*(width*.5f-gap));
            }
            var turn = Quaternion.AngleAxis(yaw+side*5f,transform.up);
            leg.Apply(goal,turn*transform.forward,turn*rotation,strafeBlend);
        }
        void OnDisable()
        {
            if (strafeLayer >= 0 && avatar && avatar.isInitialized) avatar.SetLayerWeight(strafeLayer,0f);
            Disconnect();
            Restore();
        }

        void Restore()
        {
            if (!applied) return;
            for (int i = 0; i < bones.Length; ++i)
                if (bones[i]) bones[i].localRotation = basePose[i];
            applied = false;
        }

        void SavePose()
        {
            for (int i = 0; i < bones.Length; ++i)
                if (bones[i]) basePose[i] = bones[i].localRotation;
            applied = true;
        }

        internal void ApplyVisualRecoil(float multiplier)
        {
            if (kickTime <= 0f && recoil <= 0f) return;
            if (!isActiveAndEnabled || PhoneOpen || !avatar || !avatar.isActiveAndEnabled ||
                (remote ? !avatar.GetBool(Equipped) || avatar.GetBool(Reloading) :
                    !view || !equipment || !equipment.Equipped || equipment.Ammo?.Reloading == true))
            {
                recoil = kickTime = 0f;
                return;
            }
            float dt = Time.deltaTime * velocidade;
            bool kick = kickTime > 0f;
            kickTime = Mathf.Max(0f, kickTime - dt);
            recoil = Mathf.MoveTowards(recoil, kick ? 1f : 0f, dt / (kick ? .045f : .17f));
            float amount = multiplier * intensidade * Mathf.Lerp(recoil, Mathf.SmoothStep(0f, 1f, recoil), suavizacao);
            if (amount <= 0f) return;
            if (!applied) SavePose();
            var frame = remote ? remoteLook : view.transform.rotation;
            var pivot = right.wrist.position;
            var offset = frame * new Vector3(0f, .008f, -.023f) * amount;
            var lift = Quaternion.AngleAxis(-4f * amount, frame * Vector3.right);
            void MoveArm(Chain arm)
            {
                var pole = arm.lower.position - arm.Start;
                arm.Apply(pivot + offset + lift * (arm.wrist.position - pivot), pole, lift * arm.wrist.rotation, 1f);
            }
            MoveArm(right);
            MoveArm(left);
            // The same short recoil envelope drives a tiny additive chest response.
            // SavePose/Restore brackets this each frame, so it cannot accumulate.
            chest.localRotation = chest.localRotation * Quaternion.Euler(-1.82f * recoil, 0f, 0f);
        }

        void LateUpdate()
        {
            if (!avatar || !avatar.isActiveAndEnabled || !right.Valid || !left.Valid || !chest) return;
            if (PhoneOpen)
            {
                freeSpeed = stride = 0f;
                weight = reloadBlend = stepWeight = 0f;
                return;
            }
            if (!remote && (!view || !equipment)) return;
            bool requested = avatar.GetBool(Aiming) && (remote ? avatar.GetBool(Equipped) : equipment.Equipped && !equipment.MenuOpen);
            bool reloading = remote ? avatar.GetBool(Reloading) : equipment.Ammo?.Reloading == true;
            // The FPS clip moves the whole prop relative to the wrist. Here the
            // wrist owns that gesture. Keep child tracks and clip events intact.
            if (propRoot && reloading)
                propRoot.SetLocalPositionAndRotation(restPosition, restRotation);
            if (!reloading) timedReload = false;
            if (reloading && !timedReload && !remote) BeginReload(0);
            float t = timedReload && reloadDuration > 0f
                ? Mathf.Clamp01((float)(Time.timeAsDouble - reloadStart) / reloadDuration) : 0f;
            bool visible = reloading && (remote ? avatar.GetBool(Equipped) : equipment.Equipped && !equipment.MenuOpen);
            float envelope = visible ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.84f, 1f, t)) : 0f;
            reloadBlend = Mathf.MoveTowards(reloadBlend, envelope, Time.deltaTime * 5f);
            float goal = requested || (visible && t < .91f) ? 1f : 0f;
            weight = Mathf.MoveTowards(weight, goal, Time.deltaTime / (goal > weight ? 0.21f : 0.18f));
            var motion = new Vector2(avatar.GetFloat(MoveX), avatar.GetFloat(MoveY));
            float magnitude = motion.magnitude;
            // Fill only the sectors in which the 7.8 blend tree returns to Idle.
            float missing = requested && magnitude > 0.05f ? 1f - Mathf.Clamp01(Mathf.Abs(avatar.GetFloat(Sector))) : 0f;
            stepWeight = Mathf.MoveTowards(stepWeight, missing, 10f * Time.deltaTime);
            if (weight <= 0f && stepWeight <= 0f)
            {
                if (Unarmed &&
                    !reloading && rightLeg.Valid && leftLeg.Valid)
                {
                    SwingArms(magnitude);
                    if (strafeBlend > 0)
                    {
                        if (!applied) SavePose();
                        AlignStride();
                    }
                }
                else freeSpeed = stride = 0f;
                return;
            }
            freeSpeed = stride = 0f;
            SavePose();
            if (stepWeight > 0f && rightLeg.Valid && leftLeg.Valid)
            {
                travel = Vector2.Lerp(travel, motion, 1f - Mathf.Exp(-18f * Time.deltaTime));
                phase = Mathf.Repeat(phase + Time.deltaTime * Mathf.Lerp(1.1f, 1.95f, magnitude), 1f);
                Step(rightLeg, phase, 1f);
                Step(leftLeg, Mathf.Repeat(phase + 0.5f, 1f), -1f);
            }
            if (weight <= 0f) return;

            // Follow the smoothed orbit. Limit yaw while the root is still turning.
            var cameraRotation = remote ? remoteLook : view.transform.rotation;
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, cameraRotation.eulerAngles.y), -50f, 50f);
            float tilt = Mathf.DeltaAngle(0f, cameraRotation.eulerAngles.x);
            var frame = Quaternion.Euler(tilt, transform.eulerAngles.y + yaw, 0f);
            float blend = Mathf.SmoothStep(0f, 1f, weight);
            chest.rotation = Quaternion.AngleAxis((7f + tilt * .22f) * blend, frame * Vector3.right)
                * Quaternion.AngleAxis((10f + yaw * .3f) * blend, Vector3.up) * chest.rotation;
            Advance(rightShoulder, right.Start, frame, blend);
            Advance(leftShoulder, left.Start, frame, blend);
            // A single solver blends an asymmetric torso gesture over locomotion.
            float gesture = Mathf.SmoothStep(0f, 1f, reloadBlend);
            float wave = Mathf.Sin(t * 2f * Mathf.PI);
            float accent = Mathf.Sin(t * Mathf.PI);
            var bodyFrame = Quaternion.Euler(6f + 5f * wave, transform.eulerAngles.y - 9f * accent, 0f);
            frame = Quaternion.Slerp(frame, bodyFrame, gesture);
            chest.rotation = Quaternion.AngleAxis(-12f * gesture * accent * blend, Vector3.up) * chest.rotation;
            var center = (right.Start + left.Start) * 0.5f;
            float span = Mathf.Min(right.Length, left.Length);
            Vector3 target = center + frame * new Vector3(0.31f, 0.15f, 0.76f) * span;
            target += frame * new Vector3(-.13f * accent, -.15f + .075f * wave, -.20f - .08f * accent) * (span * gesture);
            // Opposite hand bone axes in the imported Armature. Socket and model stay untouched.
            right.Apply(target, frame * new Vector3(0.34f, -1f, 0f),
                frame * Quaternion.Euler(-18f * gesture * accent, 0f, 12f * gesture * wave) * Quaternion.LookRotation(Vector3.down, Vector3.back), blend);
            var support = Vector3.Lerp(target, right.wrist.position, blend)
                + frame * new Vector3(-0.15f, -0.06f, 0.01f) * span;
            support += frame * new Vector3(-.11f, -.17f, -.06f) * (span * gesture * accent * accent);
            left.Apply(support, frame * new Vector3(-0.34f, -1f, 0f),
                frame * Quaternion.Euler(-10f, 20f, 8f) * Quaternion.LookRotation(Vector3.up, Vector3.forward), blend);
        }

        static void Advance(Transform shoulder, Vector3 arm, Quaternion frame, float blend)
        {
            if (!shoulder) return;
            var axis = arm - shoulder.position;
            var offset = frame * new Vector3(0f, .12f, .20f) * axis.magnitude;
            shoulder.rotation = Quaternion.FromToRotation(axis, axis + offset * blend) * shoulder.rotation;
        }

        void Step(Chain leg, float cycle, float side)
        {
            float angle = cycle * (2f * Mathf.PI);
            var stride = new Vector3(travel.x, 0f, travel.y) * (.20f * Mathf.Cos(angle));
            stride.x += .08f * Mathf.Abs(travel.x) * side;
            stride.y = Mathf.Max(0f, -Mathf.Sin(angle)) * .12f * travel.magnitude;
            leg.Apply(leg.wrist.position + transform.TransformDirection(stride),
                transform.forward + transform.right * (.15f * side), leg.wrist.rotation, stepWeight);
        }

        internal readonly struct Chain
        {
            public readonly Transform upper, lower, wrist;
            public bool Valid => upper && lower && wrist;
            public Vector3 Start => upper.position;
            public float Length => Vector3.Distance(Start, lower.position) + Vector3.Distance(lower.position, wrist.position);

            public Chain(Animator rig, HumanBodyBones a, HumanBodyBones b, HumanBodyBones c)
            {
                upper = rig.GetBoneTransform(a);
                lower = rig.GetBoneTransform(b);
                wrist = rig.GetBoneTransform(c);
            }

            public void Apply(Vector3 target, Vector3 pole, Quaternion orientation, float blend)
            {
                Vector3 first = lower.position - Start;
                float a = first.magnitude;
                float b = Vector3.Distance(lower.position, wrist.position);
                var delta = target - Start;
                if (a < 0.001f || b < 0.001f || delta.sqrMagnitude < 0.000001f) return;
                var axis = delta.normalized;
                var bend = Vector3.ProjectOnPlane(pole, axis).normalized;
                if (bend.sqrMagnitude < 0.5f) return;
                float reach = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
                float along = (a * a - b * b + reach * reach) / (2f * reach);
                var elbow = axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
                var baseUpper = upper.localRotation;
                var baseLower = lower.localRotation;
                var baseWrist = wrist.localRotation;
                upper.rotation = Quaternion.FromToRotation(first, elbow) * upper.rotation;
                lower.rotation = Quaternion.FromToRotation(wrist.position - lower.position, axis * reach - elbow) * lower.rotation;
                wrist.rotation = orientation;
                if (blend >= 1f) return;
                wrist.localRotation = Quaternion.Slerp(baseWrist, wrist.localRotation, blend);
                lower.localRotation = Quaternion.Slerp(baseLower, lower.localRotation, blend);
                upper.localRotation = Quaternion.Slerp(baseUpper, upper.localRotation, blend);
            }
        }
    }
}
