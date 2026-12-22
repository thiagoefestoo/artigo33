using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;

namespace Artigo33
{
    [DisallowMultipleComponent, DefaultExecutionOrder(250)]
    public sealed class BodyAnimation : MonoBehaviour
    {
        static readonly int MoveX = Animator.StringToHash("MoveX");
        static readonly int MoveY = Animator.StringToHash("MoveY");
        static readonly int Speed = Animator.StringToHash("MoveSpeed");
        static readonly int Sector = Animator.StringToHash("Longitudinal");
        static readonly int Aiming = Animator.StringToHash("IsAiming");
        static readonly int Equipped = Animator.StringToHash("IsEquipped");
        static readonly int Reloading = Animator.StringToHash("IsReloading");
        static readonly int ShotSequence = Animator.StringToHash("ShotSequence");
        static readonly int LookPitch = Animator.StringToHash("LookPitch");
        Animator avatar;
        A33MotionMatchingBridge motionMatchingBridge;
        A33MxMVisualBridge mxmBridge;
        LocalPistol source;
        Transform socket;
        int handLayer, headLayer;
        float pitch;
        bool local;
        PhoneInventoryTest remotePhone;
        ShoulderPose remotePose;
        GameObject remotePistol;
        uint remoteShot;
        bool receivedShot;
        PlayerCameraController nameTagView;

        // Only the session's confirmed remote spawn/snapshot should supply this identity.
        public void BindRemote(Animator rig, PlayerCameraController view, string characterId, string characterName)
        {
            Bind(rig);
            if (!avatar || !view) return;
            nameTagView = view;
            view.RegisterNameTag(transform, avatar.GetBoneTransform(HumanBodyBones.Head), characterId, characterName);
        }

        void ClearNameTag()
        {
            if (nameTagView) nameTagView.UnregisterNameTag(transform);
            nameTagView = null;
        }

        public void BindLocal(Animator target)
        {
            Bind(target);
            local = true;
            if (isActiveAndEnabled) Connect();
        }

        public void Bind(Animator target)
        {
            ClearNameTag();
            Disconnect();
            if (remotePhone) { remotePhone.enabled=false; Destroy(remotePhone); }
            remotePhone = null;
            remotePose = null;
            remotePistol = null;
            local = false;
            receivedShot = false;
            headLayer = handLayer = -1;
            avatar = target;
            if (!avatar || !avatar.isHuman) { avatar = null; return; }
            mxmBridge = avatar.GetComponent<A33MxMVisualBridge>();
            motionMatchingBridge = avatar.GetComponent<A33MotionMatchingBridge>();
            var controller = Resources.Load<RuntimeAnimatorController>("A33Locomotion78");
            if (!controller)
            {
                Debug.LogWarning("A33Locomotion78 ausente. Usando A33Locomotion76H.", this);
                controller = Resources.Load<RuntimeAnimatorController>("A33Locomotion76H");
            }
            if (!controller) { avatar = null; return; }
            avatar.runtimeAnimatorController = controller;
            var phoneController = Resources.Load<RuntimeAnimatorController>("A33Locomotion78_SmartphoneTransformMaskTest");
            if (phoneController) avatar.runtimeAnimatorController = phoneController;
            socket = avatar.GetBoneTransform(HumanBodyBones.RightHand)?.Find("WeaponSocket_RightHand");
            handLayer = avatar.GetLayerIndex("RightHandGunPose_Test");
            headLayer = avatar.GetLayerIndex("HeadLook78");
            int phoneLayer = avatar.GetLayerIndex("Smartphone_TransformMask_Test");
            if (phoneLayer >= 0) avatar.SetLayerWeight(phoneLayer, 0f);
        }

        /// <summary>The avatar currently driven by this local or remote body presenter.</summary>
        public Animator VisualAnimator => avatar;
        public bool IsLocal => local;
        public bool VisualMxMActive => mxmBridge && mxmBridge.IsActive;

        // HUD creates the local equipment after binding the camera, before Start.
        void Start() => Connect();
        void OnEnable() => Connect();
        void OnDisable()
        {
            ClearNameTag();
            Disconnect();
        }

        void Connect()
        {
            if (!local || source || !TryGetComponent(out source)) return;
            source.PredictedShot += OnShot;
            source.PredictedReload += OnReload;
        }

        void Disconnect()
        {
            if (!source) return;
            source.PredictedShot -= OnShot;
            source.PredictedReload -= OnReload;
            source = null;
        }

        void OnShot(uint sequence, Vector3 origin, Vector3 end, bool hit) => PresentShot(sequence);
        void OnReload(uint sequence) => PresentEquipment(source.Equipped, source.Ammo?.Reloading == true);

        // For the remote avatar only. Motion comes from interpolation in character space.
        public void PresentRemote(Vector2 velocity, bool aiming, float alignment, float elevation,
            float walkRatio, Quaternion look, bool pistolEquipped, bool reloading, float reloadAge,
            PhoneInventoryTest.PhonePhase phone, float phoneAge)
        {
            if (local || !avatar || !avatar.isInitialized) return;
            if (!remotePose)
            {
                if (!TryGetComponent(out remotePose)) remotePose = gameObject.AddComponent<ShoulderPose>();
                if (socket) remotePistol = socket.Find("Pistol_Compact_East.Rig")?.gameObject;
                if (socket && !remotePistol)
                {
                    var item = Resources.Load<ItemDefinition>("InventoryEquipment/PistolCompactEast");
                    if (item && item.Prefab)
                    {
                        remotePistol = Instantiate(item.Prefab, socket, false);
                        remotePistol.name = item.Prefab.name;
                        remotePistol.transform.SetLocalPositionAndRotation(item.SocketPosition, item.SocketRotation);
                    }
                }
                remotePose.BindRemote(avatar);
            }
            bool usingPhone = phone != PhoneInventoryTest.PhonePhase.Closed;
            bool armed = pistolEquipped && !usingPhone;
            remotePose.PhoneOpen = usingPhone;
            remotePose.SetRemoteLook(look);
            if (armed && reloading) remotePose.SetRemoteReload(reloadAge,
                Resources.Load<PistolConfig>("A33Pistol")?.reload?.length ?? 0f);
            if (remotePistol) remotePistol.SetActive(armed);
            if (usingPhone && !remotePhone) remotePhone=gameObject.AddComponent<PhoneInventoryTest>();
            if (remotePhone) remotePhone.PresentRemote(avatar,phone,phoneAge);
            PresentEquipment(armed,armed && reloading);
            PresentMotion(Vector2.ClampMagnitude(velocity,1f),aiming && !usingPhone,alignment,elevation,walkRatio);
        }

        // No controller triggers until compatible body clips exist.
        public void PresentShot(uint sequence)
        {
            if (!local)
            {
                if (receivedShot && unchecked((int)(sequence-remoteShot)) <= 0) return;
                receivedShot = true;
                remoteShot = sequence;
                if (TryGetComponent<ShoulderPose>(out var pose)) pose.PresentRemoteShot();
            }
            if (avatar && headLayer >= 0) avatar.SetInteger(ShotSequence, unchecked((int)sequence));
        }

        void LateUpdate()
        {
            if (!local || !avatar) return;
            bool equipped = source ? source.Equipped :
                socket && socket.childCount > 0 && socket.GetChild(0).gameObject.activeInHierarchy;
            PresentEquipment(equipped, source && source.Ammo?.Reloading == true);
        }

        public void PresentEquipment(bool equipped, bool reloading)
        {
            if (!avatar) return;
            avatar.SetBool(Equipped, equipped);
            if (headLayer >= 0) avatar.SetBool(Reloading, equipped && reloading);
            if (handLayer >= 0)
                avatar.SetLayerWeight(handLayer, Mathf.MoveTowards(avatar.GetLayerWeight(handLayer),
                    equipped ? 1f : 0f, Time.deltaTime * 8f));
        }

        // Body-relative velocity and view-relative alignment can also be supplied by a remote presenter.
        public void PresentMotion(Vector2 velocity, bool aiming, float alignment, float elevation, float walkRatio)
        {
            if (!avatar || !avatar.isActiveAndEnabled || !avatar.runtimeAnimatorController) return;
            float dt = Time.deltaTime;
            if (velocity.sqrMagnitude < 0.0001f) velocity = Vector2.zero;
            float speed = velocity.magnitude;
            bool motionMatchingActive = mxmBridge && mxmBridge.Present(velocity, transform);
            if (!motionMatchingActive && motionMatchingBridge)
                motionMatchingActive = motionMatchingBridge.Present(velocity, transform);
            // MxM owns the masked lower-body locomotion layer. Keep the ARTIGO33
            // Animator's locomotion parameters live so its unmasked upper-body clips
            // continue to provide relaxed idle and coordinated arm swing locally/remotely.
            avatar.SetFloat(MoveX, velocity.x);
            avatar.SetFloat(MoveY, velocity.y);
            avatar.SetFloat(Speed, speed, speed == 0f ? 0.045f : 0.08f, dt);
            avatar.SetBool(Aiming, aiming);

            // Missing strafe, diagonal and backward walking cycles stay neutral while facing is locked.
            float sector = speed > 0f ? 1f : 0f;
            if (aiming && speed > 0f)
            {
                const float cone = 0.9238795f; // cos(22.5 degrees)
                sector = alignment >= cone ? 1f :
                    alignment <= -cone ? -Mathf.InverseLerp(walkRatio, 1f, speed) : 0f;
            }
            avatar.SetFloat(Sector, sector, speed == 0f ? 0.045f : 0.08f, dt);
            if (headLayer < 0) return;

            // Fade through neutral before switching the one-frame head poses.
            float requested = aiming ? Mathf.Clamp(elevation, -32f, 40f) : 0f;
            pitch = Mathf.Lerp(pitch, requested, 1f - Mathf.Exp(-12f * dt));
            if (Mathf.Abs(pitch) < 0.05f && requested == 0f) pitch = 0f;
            avatar.SetFloat(LookPitch, pitch < 0f ? -1f : 1f);
            avatar.SetLayerWeight(headLayer, Mathf.Abs(pitch) / (pitch < 0f ? 32f : 40f));
        }
    }
}
