// Pecio — el cristal de la vitrina: casi invisible, con dos reflejos en diagonal y el canto de arriba más claro.
// uv: a lo largo (x) y a lo alto (y), de 0 a 1. _Glow lo enciende un momento al encajar dos cajas.
Shader "Pecio/DioramaGlass"
{
    Properties
    {
        _Glow ("Brillo al encajar", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Glow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float s = i.uv.x * 4.8 - i.uv.y;
                float streak = smoothstep(0.02, 0.05, frac(s * 0.3)) * smoothstep(0.24, 0.2, frac(s * 0.3))
                             + smoothstep(0.3, 0.31, frac(s * 0.3)) * smoothstep(0.35, 0.34, frac(s * 0.3));
                float rim = smoothstep(0.965, 0.985, i.uv.y);
                float ends = smoothstep(0.004, 0.002, min(i.uv.x, 1.0 - i.uv.x));
                float a = 0.035 + streak * 0.05 + max(rim, ends) * 0.5 + _Glow * 0.25;
                return half4(lerp(float3(0.85, 0.95, 0.95), float3(1.6, 1.25, 0.6), _Glow), saturate(a));
            }
            ENDHLSL
        }
    }
}
