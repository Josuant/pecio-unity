// Pecio — el decorado del mundo (world.js: vcMat y los materiales de buildScatter; fx.js: uw). Como Pecio/Ground con
// colores de vértice, más lo que el decorado necesita: dibujarse por instancias (el arrecife es un InstancedMesh en el
// prototipo), cada instancia con su color (setColorAt, que multiplica el de los vértices), el vaivén de la hierba
// (SWAY de world.js: en espacio del objeto, con la fase según dónde está la instancia) y un brillo propio (los tubos
// del fondo y las monedas). Recorta a la vitrina en todos los pases y bajo el agua lleva el parche de fx.js.
// Bajo el agua, además, el musgo de lo hundido (PecioMoss): cuánto admite cada pieza va en el alfa del color de la
// instancia (DecorView lo pone por tipo) y del vértice, por _Moss. La luz del sol va por escalones (PecioToon).
Shader "Pecio/Decor"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Brillo (lineal)", Color) = (0, 0, 0, 0)
        _Sway ("Vaivén (hierba)", Float) = 0
        _Moss ("Musgo bajo el agua", Range(0, 1)) = 1
        _Caustics ("Cáusticas", Float) = 1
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

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _EmissionColor;
            float _Sway;
            float _Moss;
            float _Caustics;
            float _Cull;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(PecioDecorProps)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstColor)
        UNITY_INSTANCING_BUFFER_END(PecioDecorProps)

        float4 InstColor()
        {
        #if defined(UNITY_INSTANCING_ENABLED)
            return UNITY_ACCESS_INSTANCED_PROP(PecioDecorProps, _InstColor);
        #else
            return float4(1, 1, 1, 1);
        #endif
        }

        // SWAY de world.js. Con la z de Unity invertida: la z del prototipo es −z, en el objeto y en el mundo.
        float3 SwayOS(float3 p)
        {
            if (_Sway < 0.5) return p;
            float3 t = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            float ph = t.x * 0.7 - t.z * 0.5;
            float yy = p.y * p.y;
            p.x += sin(_PecioTime * 1.4 + ph) * 0.16 * yy;
            p.z -= cos(_PecioTime * 1.1 + ph) * 0.1 * yy;
            return p;
        }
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(SwayOS(i.positionOS.xyz));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color * InstColor() * _BaseColor;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                PecioClip(i.positionWS);
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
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
                float3 albedo = PecioMoss(i.color.rgb, i.positionWS, n, i.color.a * _Moss);
                float3 c = albedo * lit + _EmissionColor.rgb;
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
                float3 w = TransformObjectToWorld(SwayOS(i.positionOS.xyz));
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

            half4 frag(Varyings i) : SV_Target { PecioClip(i.positionWS); return 0; }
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
                o.positionWS = TransformObjectToWorld(SwayOS(i.positionOS.xyz));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half frag(Varyings i) : SV_Target { PecioClip(i.positionWS); return i.positionCS.z; }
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
                o.positionWS = TransformObjectToWorld(SwayOS(i.positionOS.xyz));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                PecioClip(i.positionWS);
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
