Shader "Artigo33/HUD/World Minimap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "black" {}
        _Dark ("Land shadows", Color) = (0.06,0.1,0.13,1)
        _Light ("Land highlights", Color) = (0.53,0.64,0.65,1)
        _Indicator ("Player", Color) = (1,1,1,1)
        _North ("North", Color) = (0.42,0.95,0.93,1)
        _Vital ("Health", Color) = (0.21,0.87,0.46,1)
        _Radius ("Radius", Float) = 16
        _Unit ("Scale", Float) = 1
        _Layout ("Layout", Vector) = (336,189,10,5)
        _Heading ("North and origin", Vector) = (0,1,0,0)
        _Span ("View height", Float) = 46
        _Health ("Confirmed health fraction", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Dark, _Light, _Indicator, _North, _Vital;
                float4 _Layout, _Heading;
                float _Radius, _Unit, _Span, _Health;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }

            float rounded(float2 p, float2 halfSize, float r)
            {
                float2 q = abs(p) - halfSize + r;
                return length(max(q,0)) + min(max(q.x,q.y),0) - r;
            }

            float stroke(float2 p, float2 a, float2 b)
            {
                float2 d = b-a;
                return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 size = _Layout.xy;
                float2 px = i.uv * float2(size.x, size.y + _Layout.z);
                half3 ink = _Dark.rgb * .38;
                if (px.y < _Layout.z)
                {
                    float2 halfBar = float2(size.x, _Layout.w) * .5;
                    float edge = rounded(px - halfBar, halfBar, halfBar.y);
                    // Keep a clean continuous track while health data is unavailable.
                    float fill = _Health < 0 ? 0 : step(i.uv.x, _Health);
                    return half4(lerp(ink, _Vital.rgb, fill), saturate(.5-edge));
                }

                float2 uv = (px - float2(0,_Layout.z)) / size;
                float2 p = (uv-.5)*size;
                float edge = rounded(p, size*.5, _Radius);
                half3 sampleRGB = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                half lum = dot(sampleRGB, half3(.2126,.7152,.0722));
                half3 rgb = lerp(_Dark.rgb, _Light.rgb, saturate(sqrt(lum)*.92));
                rgb += (sampleRGB-lum)*.15;

                float2 n = _Heading.xy;
                rgb *= 1-.22*dot(uv-.5,uv-.5);
                rgb = lerp(ink,rgb,saturate(-edge-1.4*_Unit));
                rgb = lerp(rgb,_Light.rgb,.58*saturate(edge+1.3));

                float2 q = p/_Unit;
                float distanceToEdge = min((size.x*.5/_Unit-19)/max(abs(n.x),.001),
                                           (size.y*.5/_Unit-19)/max(abs(n.y),.001));
                float2 badge = q-n*distanceToEdge;
                float disc = length(badge);
                rgb = lerp(rgb,ink,saturate((11.5-disc)*_Unit));
                float letter = min(abs(abs(badge.x)-3.1),stroke(badge,float2(-3.1,4.2),float2(3.1,-4.2)));
                rgb = lerp(rgb,_Indicator.rgb,saturate((1.45-letter)*_Unit)*saturate((5-abs(badge.y))*_Unit));
                float tick = stroke(badge,n*10,n*14);
                rgb = lerp(rgb,_North.rgb,saturate((2-tick)*_Unit));

                // Outlined, forward-facing player chevron.
                float arrow = max((abs(q.x)*2.18+q.y-12)*.418, -q.y-4-abs(q.x)*.49);
                rgb = lerp(rgb,ink,saturate((2.5-arrow)*_Unit));
                rgb = lerp(rgb,_Indicator.rgb,saturate(.5-arrow*_Unit));
                return half4(rgb,saturate(.5-edge));
            }
            ENDHLSL
        }
    }
}
