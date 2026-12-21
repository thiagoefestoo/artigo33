using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Artigo33;


namespace Artigo33.Tests.InventoryEquipment
{
    [DefaultExecutionOrder(-10), DisallowMultipleComponent]
    public sealed partial class PhoneInventoryTest : MonoBehaviour
    {
        [SerializeField] Animator character;
        [SerializeField] Camera view;
        [SerializeField] InventoryController inventory;
        [SerializeField] EquipmentController equipment;
        [SerializeField] ItemDefinition item;
        [SerializeField] GameObject phonePrefab;
        [SerializeField] Material phoneScreen;
        [SerializeField] Canvas screenCanvas;
        [SerializeField] PlayerCameraController gameplayCamera;
        [SerializeField] PlayerController movement;
        GameObject phone;
        Transform screen;
        public enum PhonePhase { Closed, Opening, Open, Closing }
        public PhonePhase State { get; private set; }
        // Texting While Standing: one 30 fps take, including both pocket gestures.
        const float LastFrame = 707f, HoldStart = 60f, HoldEnd = 580f;
        const float StowStart = 600f, StowEnd = 670f;
        float clipFrame, gripWeight;
        int phoneLayer;
        float yaw, pitch = 12f;
        int phonePoseLayer = -1;
        static readonly int PhoneState = Animator.StringToHash("Smartphone_TransformMask_Test.Texting While Standing");

        ShoulderPose shoulders;
        ShoulderPose.Chain arm;
        Quaternion upperPose, lowerPose, wristPose;
        bool armApplied;
        Quaternion displayRotation;
        Vector3 displayCenter;
        float displayScale;
        [System.Serializable]
        sealed class Calibration
        {
            public Vector3 position, euler;
            public HandSettings hand;
        }

        public string GripJson() => JsonUtility.ToJson(new Calibration
            { position = phoneGripOffset, euler = phoneGripEuler, hand = pose }, true);

        void ReadGrip(string json)
        {
            var grip = new Calibration { hand = new HandSettings() };
            JsonUtility.FromJsonOverwrite(json, grip);
            phoneGripOffset = grip.position;
            phoneGripEuler = grip.euler;
            pose = grip.hand ?? new HandSettings();
        }
        const string Profile = "InventoryEquipment/PhoneGrip";
        void LoadProjectGrip()
        {
            var file = Resources.Load<TextAsset>(Profile);
            if (!file) return;
            ReadGrip(file.text);
        }

        [SerializeField] Vector3 phoneGripOffset = new Vector3(0f, 0.015f, -0.018f);
        [SerializeField] Vector3 phoneGripEuler = Vector3.zero;
#if UNITY_EDITOR
        const string GripPrefs = "Artigo33.PhoneGrip.V3.";
        public void SaveProjectGrip()
        {
            CaptureThumbEdit();
            const string path = "Assets/Artigo33/Resources/" + Profile + ".json";
            System.IO.File.WriteAllText(path, GripJson());
            UnityEditor.AssetDatabase.ImportAsset(path);
            PlayerPrefs.DeleteKey(GripPrefs + "saved");
            PlayerPrefs.Save();
        }

        public void SaveGripCalibration()
        {
            CaptureThumbEdit();
            PlayerPrefs.SetString(GripPrefs + "json", GripJson());
            PlayerPrefs.SetInt(GripPrefs + "saved", 1);
            PlayerPrefs.Save();
        }

        void LoadGripCalibration()
        {
            if (!PlayerPrefs.HasKey(GripPrefs + "saved")) return;
            if (PlayerPrefs.HasKey(GripPrefs + "json"))
            {
                ReadGrip(PlayerPrefs.GetString(GripPrefs + "json"));
                return;
            }
            phoneGripOffset = new Vector3(PlayerPrefs.GetFloat(GripPrefs + "px"),
                PlayerPrefs.GetFloat(GripPrefs + "py"), PlayerPrefs.GetFloat(GripPrefs + "pz"));
            phoneGripEuler = new Vector3(PlayerPrefs.GetFloat(GripPrefs + "rx"),
                PlayerPrefs.GetFloat(GripPrefs + "ry"), PlayerPrefs.GetFloat(GripPrefs + "rz"));
        }

        public void ResetGripCalibration()
        {
            phoneGripOffset = new Vector3(0f, 0.015f, -0.018f);
            phoneGripEuler = Vector3.zero;
            pose = new HandSettings();
            LoadProjectGrip();
            PlayerPrefs.DeleteKey(GripPrefs + "saved");
            PlayerPrefs.Save();
        }
#endif
        public bool IsOpen => State == PhonePhase.Open;
        public bool OwnsInput => !remote && State != PhonePhase.Closed;
        public bool MenuBlocked { get; set; }
        PhoneScreen shell;
        public string CurrentPage => shell?.Page;

        public bool Ready { get; private set; }

        public void Configure(Animator rig, Camera camera, InventoryController owner,
            EquipmentController gear, ItemDefinition definition, GameObject phoneModel,
            Material screenMaterial)
        {
            character = rig;
            view = camera;
            inventory = owner;
            equipment = gear;
            item = definition;
            phonePrefab = phoneModel;
            phoneScreen = screenMaterial;
        }

        public void BindGameplay(PlayerCameraController cameraController, PlayerController playerMovement)
        {
            boundAtRuntime = Application.isPlaying;
            gameplayCamera = cameraController;
            movement = playerMovement;
        }

        bool boundAtRuntime;
        bool remote;
        float phaseSeconds;

        // A remote presenter supplies only the public phase and its age, never UI data.
        internal void PresentRemote(Animator rig, PhonePhase phase, float age)
        {
            if (!remote && (Ready || inventory || movement || view)) return;
            remote = true;
            character = rig;
            phaseSeconds = Mathf.Max(0,age);
            if (phase != State) anchorReady = false;
            State = phase;
            if (Ready) ApplyRemotePhase();
        }

        void ApplyRemotePhase()
        {
            bool visible = State != PhonePhase.Closed;
            if (shoulders) shoulders.PhoneOpen = visible;
            phone.SetActive(visible);
            if (!visible) { RestorePose(); SetPoseWeight(0); return; }
            float frame = phaseSeconds * 30f;
            if (State == PhonePhase.Opening) frame = Mathf.Min(frame,HoldStart);
            else if (State == PhonePhase.Open) frame = HoldStart + Mathf.Repeat(frame,HoldEnd-HoldStart);
            else frame = Mathf.Min(StowEnd,StowStart+frame);
            StartSegment(frame);
            gripWeight = State == PhonePhase.Closing
                ? 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(StowStart,650,frame))
                : Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,HoldStart,frame));
            SetPoseWeight(Mathf.Clamp01(frame/8f)*Mathf.InverseLerp(StowEnd,660,frame));
        }

        void Start()
        {
            if (remote)
            {
                phonePrefab = Resources.Load<GameObject>("InventoryEquipment/phone1k");
                phoneScreen = Resources.Load<Material>("InventoryEquipment/Screen1k");
            }
            if (!character || !character.isHuman || !phonePrefab || !phoneScreen ||
                (!remote && (!view || !inventory || !equipment || !item)))
            {
                Debug.LogError("Phone inventory test is missing a required reference.", this);
                return;
            }
            // Editor bindings on the saved test scene do not retain runtime targets.
            if (!boundAtRuntime && gameplayCamera && movement)
            {
                movement.BindLocalCamera(view.transform);
                gameplayCamera.BindLocalPlayer(movement.transform, true);
            }
            var phoneBone = character.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!phoneBone || !character.GetBoneTransform(HumanBodyBones.RightHand))
            {
                Debug.LogError("Both hand bones are required for phone and weapon.", this);
                return;
            }
            if (!remote) inventory.EnsureDefault(item);
            if (!remote && !equipment.Initialize(inventory, character))
            {
                Debug.LogError("Could not initialize the inventory equipment controllers.", this);
                return;
            }
            phonePoseLayer = ResolvePhonePoseLayer();
            if (phonePoseLayer >= 0) character.SetLayerWeight(phonePoseLayer, 0f);
            shoulders = character.GetComponentInParent<ShoulderPose>();
            LoadProjectGrip();
#if UNITY_EDITOR
            if (!remote) LoadGripCalibration();
#endif
            phone = Instantiate(phonePrefab, phoneBone, false);
            phone.name = "Inventory smartphone (test)";
            phone.SetActive(false);
            if (!MeasureDisplay(phone.GetComponent<MeshFilter>()))
            {
                Debug.LogError("Cannot locate the Screen1k surface on phone1k.", this);
                Destroy(phone);
                return;
            }
            arm = new ShoulderPose.Chain(character, HumanBodyBones.LeftUpperArm,
                HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            freeArm = new ShoulderPose.Chain(character, HumanBodyBones.RightUpperArm,
                HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            CacheFingers();
            phoneLayer = LayerMask.NameToLayer("PhoneInventoryScreen");
            if (phoneLayer < 0) phoneLayer = LayerMask.NameToLayer("UI");
            if (phoneLayer < 0) phoneLayer = 5;
            if (remote) phoneLayer = phoneBone.gameObject.layer;
            screen = phone.transform;
            foreach (var renderer in phone.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = phoneLayer;
                var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                var compatibleShader = pipeline ? pipeline.defaultMaterial?.shader : null;
                if (!compatibleShader && pipeline)
                    compatibleShader = Shader.Find("Universal Render Pipeline/Lit");
                foreach (var material in renderer.materials)
                {
                    if (!material) continue;
                    if (material.name.StartsWith("Screen"))
                    {
                        material.CopyPropertiesFromMaterial(phoneScreen);
                        if (compatibleShader) material.shader = compatibleShader;
                        material.mainTexture = null;
                        material.color = new Color(.025f, .03f, .04f);
                        continue;
                    }
                    if (!pipeline || material.shader.name != "Standard" || !compatibleShader) continue;
                    var texture = material.mainTexture;
                    material.shader = compatibleShader;
                    material.mainTexture = texture;
                    material.color = texture ? Color.white : Color.black;
                }
            }
            if (remote)
            {
                screen = new GameObject("Display plane").transform;
                screen.SetParent(phone.transform,false);
                screen.localRotation = displayRotation;
                screen.localPosition = displayCenter + displayRotation * Vector3.back * .0007f;
                Ready = true;
                ApplyRemotePhase();
                return;
            }
            var canvas = BuildScreenCanvas(screen);
            screenCanvas = canvas;
            canvas.name = "Smartphone Display";
            canvas.renderMode = RenderMode.WorldSpace;
            screen = canvas.transform;
            canvas.worldCamera = view;
            canvas.gameObject.layer = phoneLayer;
            yaw = transform.eulerAngles.y;
            Ready = true;
            phone.SetActive(false);
            SetScreen(false);
            var initialEntries = new System.Collections.Generic.List<InventoryEntry>();
            inventory.GetEntries(initialEntries);
            foreach (var entry in initialEntries)
                if (inventory.WasEquipped(entry.Item) && equipment.Equip(entry.Item)) break;
        }

        int ResolvePhonePoseLayer()
        {
            if (!character || !character.isInitialized || !character.runtimeAnimatorController)
                return -1;
            int index = character.GetLayerIndex("Smartphone_TransformMask_Test");
            return index >= 0 && index < character.layerCount ? index : -1;
        }

        void Update()
        {
            if (!Ready) return;
            if (remote)
            {
                RestorePose();
                if (State != PhonePhase.Closed)
                {
                    phaseSeconds += Time.deltaTime;
                    ApplyRemotePhase();
                }
                return;
            }
#if UNITY_EDITOR
            CaptureThumbEdit();
#endif
            var keyboard = Keyboard.current;
            bool interact = IsOpen;
            switch (State)
            {
                case PhonePhase.Closed:
                    if (!GameplayInput.Blocked && !MenuBlocked && keyboard != null && keyboard.iKey.wasPressedThisFrame &&
                        (!movement || movement.isActiveAndEnabled))
                        BeginOpening();
                    break;
                case PhonePhase.Opening:
                    AdvanceClip();
                    gripWeight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(25, HoldStart, clipFrame));
                    SetPoseWeight(Mathf.Clamp01(clipFrame / 8f));
                    if (clipFrame >= HoldStart)
                    {
                        State = PhonePhase.Open;
                        shell.ShowHome(true);
                        SetScreen(true);
                        if (gameplayCamera) gameplayCamera.SetPhoneView(screen, true);
                    }
                    break;
                case PhonePhase.Open:
                    if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    {
                        shell.ShowHome(true);
                        State = PhonePhase.Closing;
                        Withdraw();
                        SetScreen(false);
                        if (gameplayCamera)
                        {
                            gameplayCamera.SetPhoneView(screen, false);
                            gameplayCamera.SetMenuOpen(true);
                        }
                        StartSegment(StowStart);
                    }
                    else
                    {
                        AdvanceClip();
                        // Stay within the texting section even across long sessions.
                        if (clipFrame >= HoldEnd) StartSegment(HoldStart);
                    }
                    break;
                case PhonePhase.Closing:
                    AdvanceClip();
                    gripWeight = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(StowStart, 650, clipFrame));
                    SetPoseWeight(Mathf.InverseLerp(StowEnd, 660, clipFrame));
                    if (clipFrame >= StowEnd) FinishClosed();
                    break;
            }
            if (IsOpen)
            {
                shell.Tick();
                if (interact && TryGetPointerPress(out var pointerPosition) &&
                    shell.Press(pointerPosition, out var point)) BeginTouch(point);
            }
            // Hit-test against the pose rendered last frame, then release it for the Animator.
            RestorePose();
        }

        static bool TryGetPointerPress(out Vector2 position)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                position = Mouse.current.position.ReadValue();
                return true;
            }
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                position = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            position = default;
            return false;
        }

        // Screen1k includes small rear details. Use its largest triangle for the
        // display plane and increasing texture V for the top, after FBX import.
        bool MeasureDisplay(MeshFilter filter)
        {
            if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return false;
            var mesh = filter.sharedMesh;
            var renderer = filter.GetComponent<Renderer>();
            if (!renderer) return false;
            var materials = renderer.sharedMaterials;
            int slot = System.Array.IndexOf(materials, phoneScreen);
            if (slot < 0)
                slot = System.Array.FindIndex(materials,
                    material => material && material.name == "Screen1k");
            if (slot < 0 || slot >= mesh.subMeshCount) return false;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            if (uv.Length != vertices.Length) return false;
            var triangles = mesh.GetTriangles(slot);
            float largest = 0;
            Vector3 origin = default;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i+1], c = triangles[i+2];
                Vector3 ab = vertices[b] - vertices[a], ac = vertices[c] - vertices[a];
                Vector3 normal = Vector3.Cross(ab, ac);
                Vector2 u = uv[b] - uv[a], v = uv[c] - uv[a];
                float det = u.x * v.y - u.y * v.x;
                float area = normal.sqrMagnitude;
                if (float.IsNaN(area) || float.IsInfinity(area) || area <= largest || area < 1e-12f ||
                    float.IsNaN(det) || float.IsInfinity(det) || Mathf.Abs(det) < 1e-8f) continue;
                largest = normal.sqrMagnitude;
                origin = vertices[a];
                Vector3 facing = -normal.normalized;
                Vector3 up = (u.x * ac - v.x * ab) / det;
                if (up.sqrMagnitude < 1e-8f || float.IsNaN(up.sqrMagnitude) || float.IsInfinity(up.sqrMagnitude))
                    up = Vector3.ProjectOnPlane(Vector3.up, facing);
                if (up.sqrMagnitude < 1e-8f) up = Vector3.ProjectOnPlane(Vector3.right, facing);
                if (up.sqrMagnitude < 1e-8f) continue;
                displayRotation = Quaternion.LookRotation(facing, up.normalized);
            }
            if (largest == 0) return false;
            var inverse = Quaternion.Inverse(displayRotation);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (int index in triangles)
            {
                Vector3 local = inverse * (vertices[index] - origin);
                if (Mathf.Abs(local.z) < .0001f) bounds.Encapsulate(local);
            }
            displayCenter = origin + displayRotation * bounds.center;
            displayScale = .96f * Mathf.Min(bounds.size.x / 420f, bounds.size.y / 850f);
            return displayScale > 0 && !float.IsNaN(displayScale) && !float.IsInfinity(displayScale);
        }

        readonly Transform[] joints = new Transform[30];
        readonly Transform[] tips = new Transform[30];
        readonly Quaternion[] animated = new Quaternion[30];
        bool fitted;

        void CacheFingers()
        {
            // Humanoid enumerates thumb through little, three joints per digit.
            for (int i = 0; i < joints.Length; ++i)
                joints[i] = character.GetBoneTransform((HumanBodyBones)((int)HumanBodyBones.LeftThumbProximal + i));
            for (int i = 0; i < joints.Length; ++i)
            {
                if (!joints[i]) continue;
                tips[i] = i % 3 != 2 ? joints[i+1] :
                    joints[i].childCount > 0 ? joints[i].GetChild(0) : null;
            }
        }

        void RestorePose()
        {
            RestoreFreeArm();
            if (armApplied && arm.Valid)
            {
                arm.upper.localRotation = upperPose;
                arm.lower.localRotation = lowerPose;
                arm.wrist.localRotation = wristPose;
            }
            armApplied = false;
            if (!fitted) return;
            for (int i = 0; i < joints.Length; ++i)
                if (joints[i]) joints[i].localRotation = animated[i];
            fitted = false;
        }

        void FitFingers()
        {
            var inverse = Quaternion.Inverse(screen.rotation);
            fitted = true;
            for (int i = 0; i < joints.Length; ++i)
            {
                Transform joint = joints[i];
                if (!joint) continue;
                animated[i] = joint.localRotation;
                Vector3 start = inverse * (joint.position - screen.position);
                Vector3 segment = tips[i] ? tips[i].position - joint.position :
                    (joint.position - joint.parent.position) * .75f;
                float length = segment.magnitude;
                if (length < .001f) continue;
                if (i < 15)
                {
                    ShapeFinger(i, start, segment, inverse);
                    continue;
                }
                if (touching || Mathf.Abs(start.y) > .08f + length ||
                    Mathf.Abs(start.x) > .045f + length || Mathf.Abs(start.z) > .03f + length) continue;
                // Preserve the clip's bend outside the case. Along the back,
                // allow room for the case and the finger pad. Wrap at the rim.
                Vector3 end = start + inverse * segment;
                bool side = Mathf.Abs(start.x) >= .043f || start.z < 0;
                int axis = side ? 0 : 2;
                float sign = side ? Mathf.Sign(start.x) : 1f;
                float limit = side ? .043f : .016f;
                if (end[axis] * sign >= limit) continue;
                Vector3 direction = end - start;
                direction[axis] = 0;
                if (direction.sqrMagnitude < 1e-9f) direction = Vector3.up;
                float projected = Mathf.Clamp(limit - start[axis] * sign, -length, length);
                direction = direction.normalized * Mathf.Sqrt(Mathf.Max(0, length * length - projected * projected));
                direction[axis] = sign * projected;
                joint.rotation = Quaternion.FromToRotation(segment, screen.rotation * direction) * joint.rotation;
            }
        }

        void LateUpdate()
        {
            if (!Ready) return;
            if (State != PhonePhase.Closed && phone && character)
            {
                // Derive the grip from the actual hand bones, not the rig's local axes.
                var hand = character.GetBoneTransform(HumanBodyBones.LeftHand);
                var middle = character.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                var index = character.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
                var little = character.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
                var head = character.GetBoneTransform(HumanBodyBones.Head);
                if (hand && middle && index && little && head)
                {
                    var rig = character.transform;
                    Vector3 reach = rig.forward * .63f - rig.up * .30f - rig.right * .08f;
                    var grip = Quaternion.LookRotation(reach, rig.up);
                    // The left fingers run across the back, with the index above the little finger.
                    Vector3 along = middle.position - hand.position;
                    Vector3 palm = Vector3.Cross(index.position - little.position, along);
                    if (arm.Valid && palm.sqrMagnitude > 1e-9f)
                    {
                        upperPose = arm.upper.localRotation;
                        lowerPose = arm.lower.localRotation;
                        wristPose = hand.localRotation;
                        armApplied = true;
                        var wristWorld = hand.rotation;
                        var source = Quaternion.LookRotation(along, palm);
                        var tilt = Quaternion.AngleAxis(pose.wristTilt, Vector3.forward);
                        var palmFrame = grip * tilt;
                        var target = Quaternion.LookRotation(palmFrame * Vector3.right, grip * Vector3.back);
                        var anchor = SmoothedAnchor(rig, head.position + reach * arm.Length);
                        var wrist = anchor - palmFrame * Vector3.right * (along.magnitude * 1.20f)
                            - grip * Vector3.up * .025f;
                        arm.Apply(wrist, -rig.up * .55f - rig.right,
                            target * Quaternion.Inverse(source) * hand.rotation, gripWeight * pose.ik);
                        // Reconstruct the display frame from the solved wrist throughout the gesture.
                        grip = hand.rotation * Quaternion.Inverse(wristWorld) * source * Quaternion.Inverse(target) * grip;
                    }
                    Vector3 center = Vector3.LerpUnclamped(hand.position, middle.position, 1.20f)
                        + grip * new Vector3(0f, .010f, -.009f);
                    phone.transform.SetPositionAndRotation(center + grip * phoneGripOffset,
                        grip * Quaternion.Euler(phoneGripEuler) * Quaternion.Inverse(displayRotation));
                    FitFingers();
                    ApplyThumbRotations();
                    UpdateTouch();
                }
            }
            if (remote || gameplayCamera) return;
            Vector3 focus = IsOpen ? screen.position : transform.position + Vector3.up * 0.95f;
            float distance = IsOpen ? 0.29f : 3.2f;
            var direction = (IsOpen ? screen.rotation : Quaternion.identity) *
                Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;
            view.transform.position = focus + direction * distance;
            view.transform.rotation = Quaternion.LookRotation(focus - view.transform.position, Vector3.up);
        }

        void BeginOpening()
        {
            State = PhonePhase.Opening;
            equipment.SetPhoneActive(true);
            gripWeight = 0;
            anchorReady = false;
            if (shoulders) shoulders.PhoneOpen = true;
            if (movement) movement.SetPhoneOpen(true);
            if (gameplayCamera) gameplayCamera.SetMenuOpen(true);
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            phone.SetActive(true);
            StartSegment(0);
        }

        void StartSegment(float frame)
        {
            clipFrame = frame;
            phonePoseLayer = ResolvePhonePoseLayer();
            if (phonePoseLayer >= 0 && character.HasState(phonePoseLayer, PhoneState))
            {
                SetPoseWeight(frame == 0 ? .001f : 1f);
                character.Play(PhoneState, phonePoseLayer, frame / LastFrame);
            }
            else phonePoseLayer = -1;
        }

        void AdvanceClip()
        {
            if (phonePoseLayer >= 0 && character.isInitialized && character.isActiveAndEnabled)
            {
                var info = character.GetCurrentAnimatorStateInfo(phonePoseLayer);
                if (info.fullPathHash == PhoneState)
                {
                    clipFrame = info.normalizedTime * LastFrame;
                    return;
                }
            }
            // Keep the procedural grip usable if a character lacks the optional layer.
            clipFrame += Time.deltaTime * 30f;
        }

        void SetPoseWeight(float weight)
        {
            if (phonePoseLayer >= 0 && character && character.isInitialized)
                character.SetLayerWeight(phonePoseLayer, weight);
        }

        void FinishClosed()
        {
            shell?.ShowHome(true);
            State = PhonePhase.Closed;
            touching = false;
            RestorePose();
            SetPoseWeight(0);
            if (phone) phone.SetActive(false);
            SetScreen(false);
            if (shoulders) shoulders.PhoneOpen = false;
            if (equipment) equipment.SetPhoneActive(false);
            if (movement) movement.SetPhoneOpen(false);
            pitch = 12f;
            if (gameplayCamera)
            {
                gameplayCamera.SetPhoneView(screen, false);
                gameplayCamera.SetMenuOpen(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void SetScreen(bool visible)
        {
            if (!visible) shell?.CancelPress();
            if (screenCanvas) screenCanvas.gameObject.SetActive(visible);
        }

        void OnDestroy()
        {
            shell?.Dispose();
            if (remote && phone) Destroy(phone);
        }

        Canvas BuildScreenCanvas(Transform parent)
        {
            var root = new GameObject("Smartphone Display",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            root.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            root.layer = phoneLayer;
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(420,850);
            rect.localRotation = displayRotation;
            rect.localPosition = displayCenter + displayRotation * Vector3.back * .0007f;
            rect.localScale = Vector3.one * displayScale;
            shell = new PhoneScreen(canvas, inventory, equipment, GetComponent<BankApiClient>());
            return canvas;
        }

        void OnDisable()
        {
            if (remote && Ready) { State = PhonePhase.Closed; ApplyRemotePhase(); }
            if (OwnsInput) FinishClosed();
        }
    }
}
