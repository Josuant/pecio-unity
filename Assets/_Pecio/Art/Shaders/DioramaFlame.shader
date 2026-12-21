// Pecio — las llamas del incendio: tarjetas que miran a la cámara con una llama dibujada a escalones (rojo, naranja,
// amarillo), como en el anime. En cada vértice, la posición es el pie de la llama, uv la esquina (x −1..1, y 0..1) y uv2
// su tamaño (x) y su desfase (y). _Strength (0 a 1) la hace crecer o apagarse.
Shader "Pecio/DioramaFlame"
{
    Properties
    {
        _Strength ("Fuerza", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" }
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
                float _Strength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 card : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float phase : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                float s = i.card.x * (0.35 + 0.65 * _Strength) * step(0.001, _Strength);
                float3 right = UNITY_MATRIX_V[0].xyz;
                float sway = sin(_PecioTime * 3.1 + i.card.y * 7.0) * 0.12 * i.uv.y;
                w += right * (i.uv.x * 0.62 + sway) * s + float3(0, i.uv.y * 1.7 * s, 0);
                w += UNITY_MATRIX_V[2].xyz * 0.35; // un poco hacia la cámara, para no hundirse en el tejado
                o.positionCS = TransformWorldToHClip(w);
                o.uv = i.uv;
                o.phase = i.card.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _PecioTime;
                float2 q = float2(i.uv.x, i.uv.y);
                float n = PecioNoise(float2(q.x * 2.2 + i.phase * 13.0, q.y * 2.6 - t * 2.6)) * 0.65
                        + PecioNoise(float2(q.x * 5.0 - i.phase * 7.0, q.y * 5.0 - t * 4.2)) * 0.35;
                q.x += (n - 0.5) * 0.7 * q.y;
                // el cuerpo: ancho abajo, en punta arriba, y mordido por el ruido
                float body = 1.0 - abs(q.x) / max(0.02, 0.85 * sqrt(saturate(1.0 - q.y)) * smoothstep(-0.12, 0.2, q.y));
                float f = body * 0.75 + (n - 0.45) * 0.9 - q.y * 0.25;
                clip(f - 0.05);
                float3 c = float3(1.5, 0.2, 0.03);
                c = lerp(c, float3(2.4, 0.75, 0.08), step(0.2, f));
                c = lerp(c, float3(2.8, 1.5, 0.22), step(0.42, f));
                return half4(c, 0.94);
            }
            ENDHLSL
        }
    }
}
