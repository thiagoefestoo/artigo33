using UnityEngine;

namespace Artigo33.Combat
{
    // The original clips bind relative to the FBX wrapper, below the hand socket.
    [DisallowMultipleComponent]
    public sealed class PistolView : MonoBehaviour
    {
        Animator animator;
        AudioSource source;
        PistolConfig config;
        Light flash;
        MuzzleFlashEffect muzzleFlash;
        bool configured;
        bool shotPending, reloadPending;
        double soundDeadline;
        [SerializeField] int shotSounds, reloadSounds;
        public Transform Origin { get; private set; }
        public bool Equipped => Origin && Origin.gameObject.activeInHierarchy;
        public bool Configured => configured;

        static Transform Child(Transform parent, string childName)
        {
            var child = parent.Find(childName);
            if (child) return child;
            child = new GameObject(childName).transform;
            child.SetParent(parent, false);
            return child;
        }

        public bool Configure(PistolConfig data)
        {
            config = data;
            var body = transform.Find("Pistol_Compact_East.Rig/Body");
            if (!body || !body.Find("Slide") || !body.Find("Hammer") || !body.Find("Trigger")
                || !body.Find("Magazine") || !body.Find("Magazine Release")) return false;
            Origin = body.Find("Attach_Muzzle");
            if (!Origin) return false;
            // Target of the original object's curves only. No IK on the avatar.
            Child(body, "HandIKLeft");
            var lamp = Child(Child(Origin, "FireSFX"), "Point Light");
            if (!lamp.TryGetComponent(out flash)) flash = lamp.gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.68f, 0.23f);
            flash.range = 2.4f;
            flash.intensity = 0f;
            if (!Origin.TryGetComponent(out muzzleFlash)) muzzleFlash = Origin.gameObject.AddComponent<MuzzleFlashEffect>();
            muzzleFlash.Configure();
            if (!TryGetComponent(out source)) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (!TryGetComponent(out animator)) animator = gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = data.controller;
            configured = animator.HasState(0, Animator.StringToHash("Base Layer.Fire"))
                && animator.HasState(0, Animator.StringToHash("Base Layer.Reload"));
            return configured;
        }

        public void Present(bool reload)
        {
            // A slow frame may skip an event before another state starts.
            FlushPending();
            shotPending = !reload;
            reloadPending = reload;
            soundDeadline = Time.timeAsDouble + (reload ? 0.4 : 0.1);
            if (!reload) muzzleFlash?.Trigger();
            animator.Play(reload ? "Base Layer.Reload" : "Base Layer.Fire", 0, 0f);
        }

        // Remote confirmed shots reuse the original weapon clip and flash without local audio.
        public void PresentRemoteShot()
        {
            if (!configured || !Equipped) return;
            muzzleFlash?.Trigger();
            animator.Play("Base Layer.Fire", 0, 0f);
        }

        void Update()
        {
            if (Time.timeAsDouble >= soundDeadline) FlushPending();
        }

        void FlushPending()
        {
            if (shotPending) PlayFireSfx();
            if (reloadPending) PlayReloadSfx();
        }

        // Original AnimationEvent names. Each accepted action consumes its gate once.
        public void PlayFireSfx()
        {
            if (!shotPending) return;
            shotPending = false;
            source.PlayOneShot(config.shotSound);
            shotSounds++;
        }

        public void PlayReloadSfx()
        {
            if (!reloadPending) return;
            reloadPending = false;
            source.PlayOneShot(config.reloadSound);
            reloadSounds++;
        }
    }
}
