using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33.Tests.Smartphone
{
    /// <summary>
    /// Runtime inspection controls for SmartphoneRetargetTest.unity.
    /// F1-F3 select a retarget variant; 1-5 select a camera framing.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SmartphoneTestCamera : MonoBehaviour
    {
        enum Framing
        {
            FrontBody,
            SideBody,
            LeftHand,
            RightHand,
            ArmsAndTorso
        }

        [Serializable]
        sealed class CharacterVariant
        {
            public string name;
            public Transform root;
            public Animator animator;
            public string issue;
        }

        static readonly string[] VariantNames =
        {
            "Retarget_FullBody_RootMotion",
            "Retarget_HumanoidBodyPartMask",
            "Retarget_TransformPathMask"
        };

        [Header("Inspection camera")]
        [SerializeField, Min(0f)] float smoothing = 7f;
        [SerializeField, Min(0.1f)] float fullBodyDistance = 9.5f;
        [SerializeField, Min(0.1f)] float handDistance = 0.72f;
        [SerializeField, Min(0.1f)] float torsoDistance = 2.7f;
        [SerializeField, Range(20f, 70f)] float inspectionFieldOfView = 38f;

        readonly List<CharacterVariant> variants = new List<CharacterVariant>(3);
        Camera targetCamera;
        Transform fallbackFocus;
        int selectedVariant;
        Framing framing = Framing.FrontBody;
        string runtimeIssue;

        public void Configure(Vector3 target, float cameraDistance)
        {
            // Kept for the existing test-scene builder. The target is only a safe
            // fallback while the three real Animator instances are discovered.
            if (!fallbackFocus)
            {
                var focusObject = new GameObject("Retarget inspection fallback focus");
                fallbackFocus = focusObject.transform;
            }

            fallbackFocus.position = target;
            fullBodyDistance = Mathf.Max(0.1f, cameraDistance);
            transform.position = target + Vector3.up * 1.2f + Vector3.back * fullBodyDistance;
            transform.rotation = Quaternion.LookRotation(target + Vector3.up - transform.position, Vector3.up);
        }

        void Awake()
        {
            targetCamera = GetComponent<Camera>();
            if (targetCamera)
            {
                targetCamera.nearClipPlane = Mathf.Min(targetCamera.nearClipPlane, 0.03f);
                targetCamera.fieldOfView = inspectionFieldOfView;
            }
            DiscoverVariants();
        }

        void LateUpdate()
        {
            ReadInspectionInput();
            if (variants.Count == 0)
                DiscoverVariants();

            var variant = GetSelectedVariant();
            if (variant == null || !variant.root)
            {
                runtimeIssue = "Não foi encontrada a instância da variante selecionada.";
                FollowFallback();
                return;
            }

            if (!variant.animator || !variant.animator.isHuman || !variant.animator.avatar || !variant.animator.avatar.isValid)
            {
                runtimeIssue = variant.issue ?? "Animator Humanoid válido não encontrado.";
                FollowFallback();
                return;
            }

            runtimeIssue = null;
            if (!TryGetFraming(variant, out var target, out var desiredPosition, out var handLabel, out var issue))
            {
                runtimeIssue = issue;
                FollowFallback();
                return;
            }

            if (!string.IsNullOrEmpty(issue))
                runtimeIssue = issue;

            var desiredRotation = Quaternion.LookRotation(target - desiredPosition, Vector3.up);
            float blend = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
            if (targetCamera)
                targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, inspectionFieldOfView, blend);

            if (framing == Framing.LeftHand || framing == Framing.RightHand)
                runtimeIssue = AppendIssue(runtimeIssue, $"Inspeção: {handLabel}; confira visualmente os dedos e articulações.");
        }

        void ReadInspectionInput()
        {
            var keyboard = Keyboard.current;
            if (GameplayInput.Blocked || keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame) SelectVariant(0);
            else if (keyboard.f2Key.wasPressedThisFrame) SelectVariant(1);
            else if (keyboard.f3Key.wasPressedThisFrame) SelectVariant(2);

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) framing = Framing.FrontBody;
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) framing = Framing.SideBody;
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) framing = Framing.LeftHand;
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) framing = Framing.RightHand;
            else if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) framing = Framing.ArmsAndTorso;
        }

        void SelectVariant(int index)
        {
            selectedVariant = Mathf.Clamp(index, 0, VariantNames.Length - 1);
        }

        void DiscoverVariants()
        {
            variants.Clear();
            var animators = FindObjectsByType<Animator>(FindObjectsInactive.Include);
            foreach (string variantName in VariantNames)
            {
                var entry = new CharacterVariant { name = variantName };
                foreach (var animator in animators)
                {
                    if (!animator) continue;
                    Transform matchingRoot = animator.transform;
                    while (matchingRoot && matchingRoot.name != variantName)
                        matchingRoot = matchingRoot.parent;
                    if (!matchingRoot) continue;

                    entry.root = matchingRoot;
                    entry.animator = animator;
                    if (!animator.isHuman || !animator.avatar || !animator.avatar.isValid)
                        entry.issue = $"{variantName}: Animator sem Avatar Humanoid válido.";
                    break;
                }

                if (!entry.root)
                    entry.issue = $"Instância ausente na cena: {variantName}.";
                variants.Add(entry);
            }
        }

        CharacterVariant GetSelectedVariant()
        {
            return selectedVariant >= 0 && selectedVariant < variants.Count ? variants[selectedVariant] : null;
        }

        bool TryGetFraming(CharacterVariant variant, out Vector3 target, out Vector3 cameraPosition,
            out string handLabel, out string issue)
        {
            var animator = variant.animator;
            var root = variant.root;
            var hips = GetBone(animator, HumanBodyBones.Hips);
            var chest = GetBone(animator, HumanBodyBones.Chest) ?? GetBone(animator, HumanBodyBones.UpperChest)
                        ?? GetBone(animator, HumanBodyBones.Spine);
            var basis = animator.transform;
            handLabel = null;
            issue = null;

            switch (framing)
            {
                case Framing.FrontBody:
                {
                    var body = hips ? hips.position : root.position + Vector3.up;
                    target = body + Vector3.up * 0.65f;
                    cameraPosition = target + basis.forward * fullBodyDistance + Vector3.up * 0.45f;
                    if (!hips) issue = "HumanBodyBones.Hips indisponível; enquadramento usa a raiz.";
                    return true;
                }
                case Framing.SideBody:
                {
                    var body = hips ? hips.position : root.position + Vector3.up;
                    target = body + Vector3.up * 0.65f;
                    cameraPosition = target + basis.right * fullBodyDistance + Vector3.up * 0.45f;
                    if (!hips) issue = "HumanBodyBones.Hips indisponível; enquadramento usa a raiz.";
                    return true;
                }
                case Framing.LeftHand:
                    return HandFraming(animator, basis, HumanBodyBones.LeftHand, HumanBodyBones.LeftIndexProximal,
                        "mão esquerda", out target, out cameraPosition, out handLabel, out issue);
                case Framing.RightHand:
                    return HandFraming(animator, basis, HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal,
                        "mão direita", out target, out cameraPosition, out handLabel, out issue);
                case Framing.ArmsAndTorso:
                {
                    if (!chest)
                    {
                        target = cameraPosition = default;
                        issue = "HumanBodyBones.Chest/UpperChest/Spine indisponível.";
                        return false;
                    }
                    target = chest.position;
                    cameraPosition = target + basis.forward * torsoDistance + Vector3.up * 0.18f;
                    return true;
                }
                default:
                    target = cameraPosition = default;
                    issue = "Modo de câmera desconhecido.";
                    return false;
            }
        }

        bool HandFraming(Animator animator, Transform basis, HumanBodyBones handBone, HumanBodyBones fingerBone,
            string label, out Vector3 target, out Vector3 cameraPosition, out string handLabel, out string issue)
        {
            var hand = GetBone(animator, handBone);
            var finger = GetBone(animator, fingerBone);
            handLabel = label;
            issue = null;
            if (!hand)
            {
                target = cameraPosition = default;
                issue = $"{handBone} não está mapeado no Avatar desta variante.";
                return false;
            }

            // Focus at the hand, with a small bias toward the index-finger joints
            // so the close view includes the hand and finger articulation.
            target = hand.position;
            if (finger)
                target = Vector3.Lerp(target, finger.position, 0.22f);
            else
                issue = $"{fingerBone} não está mapeado; o close acompanha a mão, sem referência do dedo indicador.";

            cameraPosition = target + basis.forward * handDistance + basis.up * 0.10f;
            return true;
        }

        static Transform GetBone(Animator animator, HumanBodyBones bone)
        {
            if (!animator || !animator.isHuman) return null;
            try { return animator.GetBoneTransform(bone); }
            catch (InvalidOperationException) { return null; }
        }

        void FollowFallback()
        {
            if (!fallbackFocus) return;
            var target = fallbackFocus.position + Vector3.up;
            var desiredPosition = target + Vector3.back * fullBodyDistance;
            float blend = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(target - transform.position, Vector3.up), blend);
        }

        void OnGUI()
        {
            var variant = GetSelectedVariant();
            string variantName = variant != null ? variant.name : "Aguardando instâncias";
            string cameraName = framing switch
            {
                Framing.FrontBody => "1 — Corpo inteiro frontal",
                Framing.SideBody => "2 — Corpo inteiro lateral",
                Framing.LeftHand => "3 — Close mão esquerda",
                Framing.RightHand => "4 — Close mão direita",
                _ => "5 — Braços e tronco"
            };

            var rect = new Rect(12f, 12f, Mathf.Min(560f, Screen.width - 24f), runtimeIssue == null ? 66f : 100f);
            GUI.Box(rect, GUIContent.none);
            GUILayout.BeginArea(new Rect(rect.x + 10f, rect.y + 7f, rect.width - 20f, rect.height - 12f));
            GUILayout.Label($"{variantName}  |  {cameraName}");
            GUILayout.Label("F1/F2/F3: variante     1-5: enquadramento");
            if (!string.IsNullOrEmpty(runtimeIssue))
                GUILayout.Label(runtimeIssue);
            GUILayout.EndArea();
        }

        static string AppendIssue(string current, string next)
        {
            return string.IsNullOrEmpty(current) ? next : current + "\n" + next;
        }
    }
}
