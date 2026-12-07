// Pecio — la superficie del agua (fx.js: waterSurface): casi transparente en lo somero y más opaca en lo hondo,
// reflejo de Fresnel, destellos del sol, chispas que titilan (verdes de noche), espuma en la orilla y el borde
// blanco donde la vitrina corta el agua. Las olas las mueve WaterView; aquí solo se recalcula su normal.
// Para el estilo de la referencia anime, lo de debajo se ve a través del agua y se deforma con las olas: se lee la
// imagen de la escena (lo opaco ya lleva su azul por profundidad) un poco desplazada según la normal, más cuanto más
// agua hay delante, salvo donde ese punto desplazado queda por encima del agua (no se cuela el casco de la barca).
Shader "Pecio/Water"
{
    Properties
    {
        _Shallow ("Somero", Color) = (0.04, 0.44, 0.58, 1)
        _DeepWater ("Hondo", Color) = (0.004, 0.06, 0.1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "PecioUnderwater.hlsl"

            TEXTURE2D(_PecioHeight); SAMPLER(sampler_PecioHeight);
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow;
                float4 _DeepWater;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            /// Distancia a la cámara a lo largo de la vista de un valor del búfer de profundidad (también en ortográfica).
            float EyeDepth(float raw)
            {
                if (unity_OrthoParams.w > 0.5)
                {
                #if UNITY_REVERSED_Z
                    raw = 1.0 - raw;
                #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                float2 p = PecioProto(w);
                const float e = 0.12;
                float h = PecioWave(p, _PecioTime);
                float hx = PecioWave(p + float2(e, 0), _PecioTime), hz = PecioWave(p + float2(0, e), _PecioTime);
                float3 nProto = normalize(float3(-(hx - h) / e * 2.0, 1.0, -(hz - h) / e * 2.0));
                o.normalWS = float3(nProto.x, nProto.y, -nProto.z);
                o.positionWS = w;
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                PecioClip(i.positionWS);
                float3 w = i.positionWS;
                float2 p = PecioProto(w);
                float t = _PecioTime;
                float ground = SAMPLE_TEXTURE2D(_PecioHeight, sampler_PecioHeight, (p + 120.5) / 241.0).r;
                float d = max(0.0, w.y - ground);
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(w));
                float fres = pow(1.0 - max(dot(N, V), 0.0), 4.0);
                float3 col = lerp(_Shallow.rgb, _DeepWater.rgb, smoothstep(0.5, 10.0, d)) * _PecioBright;
                float a = lerp(0.02, 0.24, smoothstep(1.5, 12.0, d));
                float3 L = GetMainLight().direction;
                float3 H = normalize(L + V);
                float sp = pow(max(dot(N, H), 0.0), 900.0) * 0.9 * step(0.72, PecioHash(floor(p * 14.0) + floor(t * 3.0)));
                float r = PecioHash(floor(p * 5.0));
                float tw = step(0.986, r) * pow(max(0.0, sin(t * 2.4 + r * 60.0)), 10.0);
                float foam = smoothstep(0.6, 0.0, d) * (0.55 + 0.45 * sin(d * 26.0 - t * 2.4 + PecioHash(floor(p * 3.0)) * 6.0));
                foam = saturate(foam);
                float rim = 0;
                if (_PecioClip.w > 0.5)
                {
                    float edge = _PecioClip.z - max(abs(w.x - _PecioClip.x), abs(w.z - _PecioClip.y));
                    rim = smoothstep(0.12, 0.0, edge);
                }
                float3 c = col + _PecioSunCol * (sp + tw * 1.4) * _PecioBright + float3(0.25, 1.0, 0.85) * tw * _PecioNight * 1.5;
                c = lerp(c, 0.96 * max(_PecioBright, 0.35), foam * 0.85);
                c += rim * 0.55 * max(_PecioBright, 0.4);
                float alpha = saturate(a + fres * 0.22 + sp * 0.5 + foam * 0.85 + rim * 0.6 + tw * 0.7);
                // lo de debajo, deformado por las olas
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float surf = -TransformWorldToView(w).z;
                float thick = EyeDepth(SampleSceneDepth(suv)) - surf;
                float3 nV = TransformWorldToViewDir(N);
                float2 ruv = suv + nV.xy * 0.035 * saturate(thick / 3.0);
                if (EyeDepth(SampleSceneDepth(ruv)) < surf) ruv = suv;
                float3 under = SampleSceneColor(ruv);
                return half4(lerp(under, c, alpha), 1.0);
            }
            ENDHLSL
        }
    }
}
