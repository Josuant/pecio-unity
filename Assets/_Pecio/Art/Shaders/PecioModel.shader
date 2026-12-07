// Pecio — los modelos de verdad (los de Meshy: barca, buzo, tesoros, criaturas), con el mismo aspecto que el resto
// del mundo en el estilo anime: el color de su textura (por _BaseColor y, si se pide, por el color de vértice), la luz
// del sol por escalones (PecioToon) con la sombra blanda y azul bajo el agua, un brillo de borde limpio para el metal
// y las gemas (_Specular, _Gloss; solo donde _MetalMap es blanco, si el modelo la trae), el musgo de lo hundido (_Moss) y el parche de fx.js bajo la superficie. Se recorta
// a la vitrina si _Clip está activo (la barca y el buzo no se recortan, como en el prototipo).
Shader "Pecio/Model"
{
    Properties
    {
        _BaseMap ("Textura", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _MetalMap ("Dónde es metal (blanco: brilla)", 2D) = "white" {}
        [HDR] _EmissionColor ("Brillo (lineal)", Color) = (0, 0, 0, 0)
        [Toggle] _VertexColors ("Multiplicar por el color de vértice", Float) = 0
        _Specular ("Brillo de borde limpio", Range(0, 1)) = 0
        _Gloss ("Tamaño del brillo (más, más pequeño)", Range(4, 256)) = 48
        _Moss ("Musgo bajo el agua", Range(0, 1)) = 0
        _Caustics ("Cáusticas", Float) = 1
        [Toggle] _Clip ("Recortar a la vitrina", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Caras", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "PecioUnderwater.hlsl"
        #include "PecioShadows.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MetalMap); SAMPLER(sampler_MetalMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _EmissionColor;
            float _VertexColors;
            float _Specular;
            float _Gloss;
            float _Moss;
            float _Caustics;
            float _Clip;
            float _Cull;
        CBUFFER_END

        void ModelClip(float3 positionWS) { if (_Clip > 0.5) PecioClip(positionWS); }
        // la mirilla (PecioPeek) solo en lo que es decorado (lo recortado), nunca en la barca ni el buzo, ni en la sombra
        void ModelPeek(float3 positionWS, float2 pixel) { if (_Clip > 0.5) PecioPeek(positionWS, pixel); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 color : TEXCOORD3;
                float fog : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = i.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                ModelClip(i.positionWS);
                ModelPeek(i.positionWS, i.positionCS.xy);
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                if (_VertexColors > 0.5) albedo *= i.color.rgb;
                albedo = PecioMoss(albedo, i.positionWS, n, _Moss);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float sh = PecioSoftShadow(i.positionWS, l);
                float3 lit = l.color * PecioToon(dot(n, l.direction)) * sh + SampleSH(n);
            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; li++)
                {
                    Light a = GetAdditionalLight(li, i.positionWS);
                    lit += a.color * a.distanceAttenuation * saturate(dot(n, a.direction));
                }
            #endif
                float3 c = albedo * lit + _EmissionColor.rgb;
                // el brillo del metal y las gemas, de borde limpio como en el anime
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 H = normalize(l.direction + V);
                float spec = smoothstep(0.5, 0.56, pow(saturate(dot(n, H)), _Gloss)) * _Specular;
                spec *= SAMPLE_TEXTURE2D(_MetalMap, sampler_MetalMap, i.uv).r;
                c += l.color * spec * sh;
                c = PecioUnderwater(c, i.positionWS, _Caustics, sh);
                c = MixFog(c, i.fog);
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
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 L = normalize(_LightPosition - w);
            #else
                float3 L = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(w, n, L));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                o.positionWS = w;
                return o;
            }

            half4 frag(Varyings i) : SV_Target { ModelClip(i.positionWS); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half frag(Varyings i) : SV_Target { ModelClip(i.positionWS); ModelPeek(i.positionWS, i.positionCS.xy); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                ModelClip(i.positionWS);
                ModelPeek(i.positionWS, i.positionCS.xy);
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
                return half4(PackFloat2To888(oct), 0);
            #else
                return half4(n, 0);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
