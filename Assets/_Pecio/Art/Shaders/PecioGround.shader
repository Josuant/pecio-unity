// Pecio — el fondo y los cortes de tierra de la vitrina (world.js: buildTerrain, Walls; fx.js: uw). Color de una
// textura (el fondo) o de los vértices (los estratos), luz del sol por escalones (PecioToon) con sombras y luz ambiente, y debajo del agua el
// parche de fx.js: azul con la profundidad, cáusticas y el color de lo hondo. Fuera de la vitrina no se dibuja.
// Los cortes de tierra (_Underwater 0) son un MeshStandardMaterial normal en el prototipo: sin parche ni corte.
// Todos los pases recortan (también la sombra y la profundidad, como clipShadows de fx.js): si no, el fondo de fuera
// del bloque, aunque no se vea, tapa los cortes de tierra y les echa sombra.
Shader "Pecio/Ground"
{
    Properties
    {
        _BaseMap ("Colores", 2D) = "white" {}
        [Toggle] _VertexColors ("Usar colores de vértice", Float) = 0
        _Caustics ("Cáusticas", Float) = 1
        _Moss ("Musgo bajo el agua", Range(0, 1)) = 0.35
        [Toggle] _Underwater ("Parche bajo el agua y corte", Float) = 1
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
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _VertexColors;
            float _Caustics;
            float _Moss;
            float _Underwater;
            float _Cull;
        CBUFFER_END

        void GroundClip(float3 positionWS)
        {
        #if defined(PECIO_LAIR)
            PecioClip(positionWS);
            if (_Underwater < 0.5) PecioMainCut(positionWS); // sus cortes de tierra se abren dentro de la vitrina
        #else
            if (_Underwater > 0.5) PecioClip(positionWS); else PecioLairCutWall(positionWS);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_local _ PECIO_LAIR
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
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
                GroundClip(i.positionWS);
                float3 albedo = _VertexColors > 0.5 ? i.color.rgb : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                // el fondo, con algo del musgo de lo hundido (estilo anime: manchas verdes en lo que no es arena somera)
                if (_Underwater > 0.5) albedo = PecioMoss(albedo, i.positionWS, n, _Moss);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                // los cortes no reciben sombra: el fondo recortado justo encima les deja rayas
                float sh = _Underwater > 0.5 ? PecioSoftShadow(i.positionWS, l) : 1.0;
                float3 lit = l.color * PecioToon(dot(n, l.direction)) * sh + SampleSH(n);
            #if defined(_ADDITIONAL_LIGHTS)
                // la luz de contra y el farol de la barca (el render es Forward: un bucle simple)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; li++)
                {
                    Light a = GetAdditionalLight(li, i.positionWS);
                    lit += a.color * a.distanceAttenuation * saturate(dot(n, a.direction));
                }
            #endif
                float3 c = albedo * lit;
                if (_Underwater > 0.5) c = PecioUnderwater(c, i.positionWS, _Caustics, sh);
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
            #pragma multi_compile_local _ PECIO_LAIR
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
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

            half4 frag(Varyings i) : SV_Target { GroundClip(i.positionWS); return 0; }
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
            #pragma multi_compile_local _ PECIO_LAIR
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half frag(Varyings i) : SV_Target { GroundClip(i.positionWS); return i.positionCS.z; }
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
            #pragma multi_compile_local _ PECIO_LAIR
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                GroundClip(i.positionWS);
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
