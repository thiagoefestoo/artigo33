Shader "Artigo33/Polo/Rear Segments"
{
    Properties
    {
        [HDR] _EmissionColor ("Emission", Color) = (1, 0, 0, 1)
        _LensOffset ("Lens offset (m)", Range(0, 0.01)) = 0.006
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Cull Off
        ZWrite On
        ZTest LEqual
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _EmissionColor;
                float _LensOffset;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                // Glow Red contains only the six strips. Local -Y points through the lens.
                float3 positionWS = TransformObjectToWorld(positionOS);
                positionWS += TransformObjectToWorldDir(float3(0, -1, 0)) * _LensOffset;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(half3(_EmissionColor.rgb), input.fog), 1);
            }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
