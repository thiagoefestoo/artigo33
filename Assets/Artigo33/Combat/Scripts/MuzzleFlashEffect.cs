using UnityEngine;
using UnityEngine.Rendering;

namespace Artigo33.Combat
{
    [DisallowMultipleComponent]
    public sealed class MuzzleFlashEffect : MonoBehaviour
    {
        ParticleSystem burst;
        ParticleSystemRenderer burstRenderer;

        public void Configure()
        {
            if (burst) return;
            var child = transform.Find("A33MuzzleFlash");
            if (!child)
            {
                child = new GameObject("A33MuzzleFlash").transform;
                child.SetParent(transform, false);
                child.localPosition = Vector3.forward * .025f;
            }
            if (!child.TryGetComponent(out burst)) burst = child.gameObject.AddComponent<ParticleSystem>();
            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = .07f;
            main.startLifetime = .07f;
            main.startSpeed = 0f;
            main.startSize = .36f;
            main.maxParticles = 2;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = burst.emission;
            emission.enabled = false;
            var shape = burst.shape;
            shape.enabled = false;
            burstRenderer = child.GetComponent<ParticleSystemRenderer>();
            if (burstRenderer)
            {
                burstRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                burstRenderer.alignment = ParticleSystemRenderSpace.View;
                burstRenderer.shadowCastingMode = ShadowCastingMode.Off;
                burstRenderer.receiveShadows = false;
                if (!burstRenderer.sharedMaterial)
                {
                    var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (particleShader)
                    {
                        var material = new Material(particleShader) { name = "A33 Muzzle Flash (Runtime)" };
                        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
                        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                        if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        material.renderQueue = (int)RenderQueue.Transparent;
                        burstRenderer.sharedMaterial = material;
                    }
                    else burstRenderer.sharedMaterial = Resources.GetBuiltinResource<Material>("Default-Particle.mat");
                }
            }
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void Trigger()
        {
            if (!burst) Configure();
            if (!burst) return;
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var outer = new ParticleSystem.EmitParams
            {
                startLifetime = .065f,
                startSize = .36f,
                startColor = new Color(1f, .55f, .16f, .72f)
            };
            var core = new ParticleSystem.EmitParams
            {
                startLifetime = .045f,
                startSize = .18f,
                startColor = new Color(1f, .90f, .62f, .98f)
            };
            burst.Emit(outer, 1);
            burst.Emit(core, 1);
        }

        void OnDestroy()
        {
            if (burstRenderer && burstRenderer.sharedMaterial && burstRenderer.sharedMaterial.name == "A33 Muzzle Flash (Runtime)")
                Destroy(burstRenderer.sharedMaterial);
        }
    }
}
