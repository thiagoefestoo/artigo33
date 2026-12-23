using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Artigo33.Combat
{
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class LocalPistol : MonoBehaviour
    {
        Camera localCamera;
        PlayerCameraController shotCamera;
        PistolView view;
        PistolConfig config;
        IWeaponState ammo;
        Vector3 impact;
        float impactUntil;
        uint sequence;
        internal bool AttackBlocked { get; set; }
        public bool MenuOpen { get; set; }
        public IWeaponState Ammo => ammo;
        public bool Equipped => view && view.Equipped && ammo != null;
        // Presentation events only. Never use a local hit as proof of damage.
        public event Action<uint, Vector3, Vector3, bool> PredictedShot;
        public event Action<uint> PredictedReload;

        public void BindLocal(Camera camera)
        {
            localCamera = camera;
            shotCamera = camera ? camera.GetComponent<PlayerCameraController>() : null;
            var avatar = GetComponentInChildren<Animator>();
            var socket = avatar && avatar.isHuman
                ? avatar.GetBoneTransform(HumanBodyBones.RightHand)?.Find("WeaponSocket_RightHand") : null;
            config = Resources.Load<PistolConfig>("A33Pistol");
            if (!socket || !camera || !config || !config.controller || !config.reload ||
                !config.shotSound || !config.reloadSound || config.capacity <= 0 ||
                config.startingReserve < 0 || config.interval <= 0 || config.range <= 0)
            {
                Debug.LogError("ARTIGO33: configuração ou referências da pistola indisponíveis.", this);
                return;
            }
            // Unity wraps the mesh and the internal rig in a same-named FBX root.
            var model = socket.Find("Pistol_Compact_East.Rig");
            if (!model)
            {
                Debug.LogError("ARTIGO33: modelo ausente no socket.", this);
                return;
            }
            if (!model.TryGetComponent(out view)) view = model.gameObject.AddComponent<PistolView>();
            if (!view.Configure(config))
            {
                Debug.LogError("ARTIGO33: hierarquia ou estados da pistola incompatíveis.", this);
                return;
            }
            ammo = new LocalAmmo(config.capacity, config.startingReserve, config.interval, config.reload.length);
        }

        void LateUpdate()
        {
            if (ammo == null) return;
            double now = Time.timeAsDouble;
            ammo.Tick(now);
            if (!localCamera || !Equipped || MenuOpen || GameplayInput.Blocked || !Application.isFocused ||
                Cursor.lockState != CursorLockMode.Locked || Time.timeScale == 0) return;
            if (Keyboard.current?.rKey.wasPressedThisFrame == true && ammo.TryReload(now))
            {
                view.Present(true);
                PredictedReload?.Invoke(++sequence);
                return;
            }
            if (AttackBlocked || Mouse.current?.leftButton.wasPressedThisFrame != true || !ammo.TryFire(now)) return;

            var ray = localCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            bool hit = Trace(ray, config.range, out var target);
            var start = view.Origin.position;
            var delta = target - start;
            // Preserve near cover even when the shoulder camera can see past it.
            if (delta.sqrMagnitude > 0.000001f &&
                Trace(new Ray(start, delta.normalized), delta.magnitude, out var obstruction))
            {
                target = obstruction;
                hit = true;
            }
            impact = target;
            impactUntil = hit ? Time.time + 0.22f : 0f;
            view.Present(false);
            shotCamera?.PresentShot();
            PredictedShot?.Invoke(++sequence, start, target, hit);
        }

        bool Trace(Ray ray, float distance, out Vector3 point)
        {
            point = ray.GetPoint(distance);
            bool found = false;
            foreach (var hit in Physics.RaycastAll(ray, distance, config.layers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance > distance || hit.collider.transform.IsChildOf(transform)) continue;
                distance = hit.distance;
                point = hit.point;
                found = true;
            }
            return found;
        }

        public void DrawImpact()
        {
            if (!localCamera || Time.time >= impactUntil || Event.current.type != EventType.Repaint) return;
            var p = localCamera.WorldToScreenPoint(impact);
            if (p.z <= 0) return;
            var previous = GUI.color;
            float fade = (impactUntil - Time.time) / 0.22f;
            GUI.color = new Color(1f, 0.72f, 0.28f, fade);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                float radius = 16f - fade * 10f;
                GUI.DrawTexture(new Rect(p.x + Mathf.Cos(angle) * radius - 1.5f,
                    Screen.height - p.y + Mathf.Sin(angle) * radius - 1.5f, 3, 3), Texture2D.whiteTexture);
            }
            GUI.color = previous;
        }
    }
}
