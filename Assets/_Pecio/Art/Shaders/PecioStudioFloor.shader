// Pecio — la mesa del estudio (main.js: floorMat). Un plano mate color lino iluminado por el sol y la luz ambiente,
// con dos oscurecimientos del prototipo: la sombra suave del zócalo (una caja redondeada desplazada hacia donde cae
// la luz) y el fundido a oscuro lejos del bloque. No recibe sombras. Las cuentas van en coordenadas del prototipo.
Shader "Pecio/StudioFloor"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.66, 0.59, 0.5, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
        CBUFFER_END
        float2 _PecioStudioCen; // centro del bloque en coordenadas del prototipo (x, z)
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                Light l = GetMainLight();
                float3 lit = l.color * saturate(dot(n, l.direction)) + SampleSH(n);
            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; li++)
                {
                    Light a = GetAdditionalLight(li, i.positionWS);
                    lit += a.color * a.distanceAttenuation * saturate(dot(n, a.direction));
                }
            #endif
                float3 c = _BaseColor.rgb * lit;
                float2 fw = float2(i.positionWS.x, -i.positionWS.z);
                // la sombra del zócalo: distancia a una caja de 36,4 m desplazada (1,6, −1,1)
                float2 pq = abs(fw - _PecioStudioCen - float2(1.6, -1.1)) - 18.2;
                float sd = length(max(pq, 0.0)) + min(max(pq.x, pq.y), 0.0);
                c *= lerp(0.42, 1.0, smoothstep(-1.5, 4.5, sd));
                // lejos del bloque la mesa se apaga
                float fd = length(fw - _PecioStudioCen - float2(4.0, -3.0));
                c *= lerp(1.0, 0.28, smoothstep(22.0, 70.0, fd));
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
