// Pecio — las nubes que flotan por encima del diorama (las referencias: nubes de algodón color melocotón, con la
// sombra rosada y lila). Luz por escalones como el resto (PecioToon) más lo que pone la altura dentro de la nube: la
// panza más oscura que la copa. Son opacas: para aparecer y desaparecer (_Fade, que CloudsView sube y baja al entrar
// en la vitrina o al tapar la barca o el buzo) se deshacen en jirones de ruido, sin ordenar transparencias, y echan
// sombra en el agua.
Shader "Pecio/Cloud"
{
    Properties
    {
        _Top ("Copa", Color) = (1, 0.93, 0.84, 1)
        _Shade ("Sombra", Color) = (0.86, 0.66, 0.72, 1)
        _Belly ("Panza", Color) = (0.62, 0.55, 0.72, 1)
        _Fade ("Visible", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "PecioUnderwater.hlsl"
        #include "PecioShadows.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Top, _Shade, _Belly;
            float _Fade;
        CBUFFER_END

        /// Umbral de una trama de 4 × 4 (Bayer) para el píxel.
        float Bayer(float2 px)
        {
            uint2 p = uint2(px) % 4u;
            const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            return (m[p.y * 4u + p.x] + 0.5) / 16.0;
        }

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float puff : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                // un vaivén muy lento, para que las nubes respiren
                float3 p = i.positionOS.xyz;
                p += i.normalOS * sin(_PecioTime * 0.6 + p.x * 1.3 + p.z * 0.9) * 0.05;
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.puff = i.color.r; // 0 en la panza, 1 en lo más alto de la nube
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float fade = _Fade;
                // se deshace en jirones (ruido del mundo), no en puntos de trama
                float3 q = i.positionWS;
                float2 qq = float2(q.x + q.y * 0.8, q.z - q.y * 0.6); // también con la altura: sin rayas verticales
                float wisp = PecioNoise(qq * 1.1 + _PecioTime * 0.05) * 0.75 + PecioNoise(qq * 3.7 + q.y) * 0.25;
                if (fade < 0.999) clip(fade - wisp);

                float3 n = normalize(i.normalWS);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float lit = PecioToon(dot(n, l.direction)) * lerp(0.6, 1.0, PecioSoftShadow(i.positionWS, l));
                float3 c = lerp(_Shade.rgb, _Top.rgb, lit);
                c = lerp(_Belly.rgb, c, smoothstep(0.05, 0.55, i.puff));
                // borde claro donde la nube se recorta contra el cielo
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                c += pow(1.0 - saturate(dot(n, V)), 3.0) * 0.18 * _Top.rgb;
                c *= l.color * 0.55 + SampleSH(n) * 0.75;
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(i.normalOS), _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                o.positionWS = w;
                return o;
            }

            // la sombra, algo más rala que la nube: deja pasar luz como una nube de verdad
            half4 frag(Varyings i) : SV_Target { clip(_Fade * 0.7 - Bayer(i.positionCS.xy)); return 0; }
            ENDHLSL
        }
    }
}
