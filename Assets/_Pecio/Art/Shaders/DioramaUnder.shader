// Pecio — el agua del subsuelo en los cortes de tierra. La malla (Cutaway.*Water) tiene la forma de todos los huecos, y
// aquí se ve solo hasta _Level. El color de vértice dice qué es cada cara: rojo, la humedad que sube por la arena
// (_Damp); verde, un pozo o el suelo de una galería por donde además corre agua hacia un lado (_Fall: este, norte,
// oeste, sur); azul, un pozo de la calle (_Drip).
Shader "Pecio/DioramaUnder"
{
    Properties
    {
        _Level ("Altura del agua", Float) = -10
        _Damp ("Humedad", Range(0, 1)) = 0
        _Drip ("Lo que baja de la calle", Range(0, 1)) = 0
        _Fall ("Lo que corre por cada lado", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }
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
            #include "PecioUnderwater.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Fall;
                float _Level, _Damp, _Drip;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float4 color : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.p = i.positionOS.xyz;
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.p;
                float t = _PecioTime;
                bool alongX = abs(p.z) > abs(p.x); // en las caras norte y sur, lo largo es x
                float u = alongX ? p.x : p.z;
                if (i.color.r > 0.5)
                {
                    // la humedad: sube a lenguas, más por el centro
                    float top = lerp(-5.0, 1.2, _Damp) + 0.35 * sin(u * 1.9) + 0.2 * sin(u * 4.3 + 1.0) - u * u * 0.05;
                    float a = smoothstep(top + 0.05, top - 0.25, p.y) * smoothstep(6.2, 4.5, abs(u)) * step(0.01, _Damp);
                    return half4(0.12, 0.055, 0.03, a * 0.5);
                }
                float surf = _Level + 0.025 * sin(u * 5.0 + t * 2.0) + 0.015 * sin(u * 9.0 - t * 3.1);
                float under = surf - p.y;
                if (under > 0)
                {
                    float3 col = lerp(float3(0.045, 0.36, 0.38), float3(0.012, 0.13, 0.19), saturate(under / 2.4));
                    col = lerp(col, float3(0.55, 0.85, 0.8), smoothstep(0.075, 0.045, under));
                    return half4(col, 0.88);
                }
                float run = i.color.g > 0.5 ? (alongX ? (u > 0 ? _Fall.x : _Fall.z) : (u > 0 ? _Fall.y : _Fall.w)) : i.color.b > 0.5 ? _Drip : 0;
                clip(run - 0.02);
                // el chorro: hebras que bajan
                float n = PecioNoise(float2(u * 14.0, p.y * 2.2 + t * 6.0));
                float3 fall = lerp(float3(0.1, 0.5, 0.52), float3(0.75, 0.93, 0.9), smoothstep(0.5, 0.75, n));
                return half4(fall, saturate(run * 2.0) * (0.6 + 0.35 * n));
            }
            ENDHLSL
        }
    }
}
