using System;
using System.Collections;
using UnityEngine;

namespace Artigo33
{
    [DisallowMultipleComponent, RequireComponent(typeof(VehicleController))]
    public sealed class PoloLighting : MonoBehaviour
    {
        [Serializable]
        sealed class Surface
        {
            public MeshRenderer target;
            public Texture2D display;
            public Color color = Color.white;
            [Min(0)] public float intensity = 1;

            Material original;
            MaterialPropertyBlock saved, lit;
            static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
            static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
            static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");
            static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

            public void Switch(Material material, bool on)
            {
                if (!target || !material) return;
                if (!on)
                {
                    target.sharedMaterial = original;
                    target.SetPropertyBlock(saved.isEmpty ? null : saved);
                    return;
                }
                // The DRL and plate share the FBX material. Override only the selected mesh.
                original = target.sharedMaterial;
                saved ??= new MaterialPropertyBlock();
                target.GetPropertyBlock(saved);
                lit ??= new MaterialPropertyBlock();
                lit.SetColor(BaseColor, display ? Color.white : color);
                lit.SetTexture(BaseMap, display ? display : Texture2D.whiteTexture);
                lit.SetTexture(EmissionMap, display ? display : Texture2D.whiteTexture);
                lit.SetVector(EmissionColor, (Vector4)(color.linear * intensity));
                target.sharedMaterial = material;
                target.SetPropertyBlock(lit);
            }
        }

        [Header("Faróis e superfícies emissivas")]
        [SerializeField] Light leftBeam, rightBeam;
        [SerializeField] Material emissive;
        [SerializeField] Material rearEmission;
        [SerializeField] Surface headlights, taillights, dashboard, multimedia;
        [Header("Luz de cortesia")]
        [SerializeField] Light ceiling;
        [SerializeField, Min(0)] float duration = 4f;
        [SerializeField, Min(.01f)] float fade = .8f;
        bool roadOn;
        float ceilingIntensity;
        double doorStart;
        Coroutine dimming;

        void Awake()
        {
            if (ceiling) ceilingIntensity = ceiling.intensity;
        }

        // The server supplies elapsed time even to a new observer. Local time only interpolates the fade.
        internal void Present(bool on, float doorAge)
        {
            if (on != roadOn)
            {
                roadOn = on;
                if (leftBeam) leftBeam.enabled = on;
                if (rightBeam) rightBeam.enabled = on;
                headlights.Switch(emissive, on);
                taillights.Switch(rearEmission ? rearEmission : emissive, on);
                dashboard.Switch(emissive, on);
                multimedia.Switch(emissive, on);
#if DEBUG || UNITY_EDITOR
                Debug.Log($"[PoloLighting] Estado aplicado. ligado={on}, farolEsquerdo={leftBeam && leftBeam.enabled}, farolDireito={rightBeam && rightBeam.enabled}, emissãoURP={emissive && emissive.shader}", this);
#endif
            }
            if (!ceiling) return;
            if (doorAge < 0 || doorAge >= duration + fade)
            {
                if (dimming != null)
                {
                    StopCoroutine(dimming);
                    FinishFade();
                }
                return;
            }
            doorStart = Time.unscaledTimeAsDouble - doorAge;
            dimming ??= StartCoroutine(FadeCeiling());
        }

        IEnumerator FadeCeiling()
        {
            ceiling.enabled = true;
            while (true)
            {
                float time = (float)(Time.unscaledTimeAsDouble - doorStart);
                if (time >= duration + fade) break;
                ceiling.intensity = ceilingIntensity * (1f - Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(duration, duration + fade, time)));
                yield return null;
            }
            FinishFade();
        }

        void FinishFade()
        {
            ceiling.enabled = false;
            ceiling.intensity = ceilingIntensity;
            dimming = null;
        }

        void OnDisable() => Present(false, -1);
    }
}
