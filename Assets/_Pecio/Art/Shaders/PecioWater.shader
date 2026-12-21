// Pecio — la superficie del agua (fx.js: waterSurface): casi transparente en lo somero y más opaca en lo hondo,
// reflejo de Fresnel, destellos del sol, chispas que titilan (verdes de noche), espuma en la orilla y el borde
// blanco donde la vitrina corta el agua. Las olas las mueve WaterView; aquí solo se recalcula su normal.
// Para el estilo de la referencia anime, lo de debajo se ve a través del agua y se deforma con las olas: se lee la
// imagen de la escena (lo opaco ya lleva su azul por profundidad) un poco desplazada según la normal, más cuanto más
// agua hay delante, salvo donde ese punto desplazado queda por encima del agua (no se cuela el casco de la barca).
// Encima, el rizado fino a pinceladas (dos capas de ruido estirado que se desplazan) con vetas claras donde mira al
// sol, y las ondas de la barca (Wake: anillos que se abren desde la proa); donde se suman varias (la V de la
// estela) sale la cresta blanca de corte limpio; cada anillo suelto, solo una línea tenue.
Shader "Pecio/Water"
{
    Properties
    {
        _Shallow ("Somero", Color) = (0.03, 0.5, 0.52, 1)
        _DeepWater ("Hondo", Color) = (0.002, 0.05, 0.065, 1)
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
            #pragma multi_compile_local _ PECIO_LAIR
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

            float4 _PecioWake[24];   // ondas de la barca: x, z del prototipo, cuándo nacieron, fuerza (Wake.cs)

            /// El rizado fino: dos capas de ruido estiradas y giradas, como pinceladas, que se desplazan sin repetirse.
            float Ripple(float2 p, float t)
            {
                float2 a = float2(p.x * 0.866 + p.y * 0.5, -p.x * 0.5 + p.y * 0.866);
                float2 b = float2(p.x * 0.5 - p.y * 0.866, p.x * 0.866 + p.y * 0.5);
                return PecioNoise(float2(a.x * 0.9, a.y * 2.6) + float2(t * 0.31, t * 0.12)) * 0.6
                     + PecioNoise(float2(b.x * 1.7, b.y * 4.2) - float2(t * 0.23, -t * 0.37)) * 0.4;
            }

            /// Las ondas de la barca: cada una, un anillo que se abre a 1,7 m/s y se apaga en 3,2 s (Wake.Speed, Wake.Life).
            float WakeH(float2 p, float t, out float crest)
            {
                float h = 0.0;
                crest = 0.0;
                [loop] for (int j = 0; j < 24; j++)
                {
                    float4 e = _PecioWake[j];
                    float age = t - e.z;
                    if (age <= 0.0 || age >= 3.2) continue;
                    float d = length(p - e.xy) - (0.3 + age * 1.7);
                    float fade = 1.0 - age / 3.2;
                    h += cos(d * 8.0) * exp(-d * d * 5.0) * fade * fade * e.w;
                }
                crest = h;   // la cresta blanca solo donde se suman varias (la V de la estela), no en cada anillo
                return h;
            }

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
            #if defined(PECIO_LAIR)
                // la guarida tiene su propio fondo, hondo, que hacia las paredes vuelve a ser el de fuera (Lair.Edge)
                float lairEdge = max(abs(w.x - _PecioClip2.x), abs(w.z - _PecioClip2.y)) / max(_PecioClip2.z, 1e-3);
                ground = lerp(-9.0, ground, smoothstep(0.6, 1.0, lairEdge));
            #endif
                float d = max(0.0, w.y - ground);
                // rizado fino y ondas de la barca, sobre la normal de las olas (derivadas en x y z del prototipo)
                const float e = 0.05;
                float crest, cx, cz;
                float h0 = Ripple(p, t) * 0.035 + WakeH(p, t, crest) * 0.07;
                float hx = Ripple(p + float2(e, 0), t) * 0.035 + WakeH(p + float2(e, 0), t, cx) * 0.07;
                float hz = Ripple(p + float2(0, e), t) * 0.035 + WakeH(p + float2(0, e), t, cz) * 0.07;
                float3 N = normalize(normalize(i.normalWS) + float3(-(hx - h0) / e, 0.0, (hz - h0) / e));
                float3 V = normalize(GetWorldSpaceViewDir(w));
                float fres = pow(1.0 - max(dot(N, V), 0.0), 4.0);
                float3 col = lerp(_Shallow.rgb, _DeepWater.rgb, smoothstep(0.5, 10.0, d)) * _PecioBright;
                float a = lerp(0.03, 0.42, smoothstep(1.0, 11.0, d)); // lo hondo se ve más oscuro y más lejos
                float3 L = GetMainLight().direction;
                float3 H = normalize(L + V);
                float sp = pow(max(dot(N, H), 0.0), 900.0) * 0.9 * step(0.72, PecioHash(floor(p * 14.0) + floor(t * 3.0)));
                float r = PecioHash(floor(p * 5.0));
                float tw = step(0.986, r) * pow(max(0.0, sin(t * 2.4 + r * 60.0)), 10.0);
                float foam = smoothstep(0.6, 0.0, d) * (0.55 + 0.45 * sin(d * 26.0 - t * 2.4 + PecioHash(floor(p * 3.0)) * 6.0));
                foam = saturate(foam);
                float rim = 0;
            #if defined(PECIO_LAIR)
                float4 box = _PecioClip2;
            #else
                float4 box = _PecioClip;
            #endif
                if (box.w > 0.5)
                {
                    float edge = box.z - max(abs(w.x - box.x), abs(w.z - box.y));
                    rim = smoothstep(0.12, 0.0, edge);
                }
            #if defined(PECIO_LAIR)
                if (PecioInMain(w)) rim = 0; // donde se funde con la vitrina, el agua sigue sin borde
            #endif
                float streak = smoothstep(0.5, 0.56, pow(max(dot(N, H), 0.0), 60.0)) * 0.22;
                float wakeLine = smoothstep(0.32, 0.45, crest) * 0.35 + smoothstep(0.9, 1.05, crest) * 0.65;
                float3 c = col + _PecioSunCol * streak * _PecioBright + _PecioSunCol * (sp + tw * 1.4) * _PecioBright + float3(0.25, 1.0, 0.85) * tw * _PecioNight * 1.5;
                c = lerp(c, 0.96 * max(_PecioBright, 0.35), foam * 0.85);
                c += rim * 0.55 * max(_PecioBright, 0.4);
                c = lerp(c, 0.92 * max(_PecioBright, 0.35), wakeLine * 0.55);
                float alpha = saturate(a + fres * 0.22 + sp * 0.5 + foam * 0.85 + rim * 0.6 + tw * 0.7 + streak + wakeLine * 0.7);
                // lo de debajo, deformado por las olas
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float surf = -TransformWorldToView(w).z;
                float thick = EyeDepth(SampleSceneDepth(suv)) - surf;
                float3 nV = TransformWorldToViewDir(N - float3(0, 1, 0)); // solo lo que se inclina: con el agua quieta, nada se mueve de sitio
                float2 ruv = suv + nV.xy * 0.035 * saturate(thick / 3.0);
                // lo que se lee desplazado tiene que estar bajo el agua: ni delante de ella ni por encima (la barca, al
                // fondo de la pantalla, puede estar más lejos que el agua de delante y aun así fuera: salía repetida)
                float rawR = SampleSceneDepth(ruv);
                float3 pr = ComputeWorldSpacePosition(ruv, rawR, UNITY_MATRIX_I_VP);
                if (EyeDepth(rawR) < surf || pr.y > w.y - 0.05) ruv = suv;
                float3 under = SampleSceneColor(ruv);
                return half4(lerp(under, c, alpha), 1.0);
            }
            ENDHLSL
        }
    }
}
