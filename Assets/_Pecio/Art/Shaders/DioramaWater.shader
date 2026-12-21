// Pecio — el agua que corre de un diorama a otro. La malla la rehace BoxView cada fotograma con lo que dice la
// simulación (DioramaTable): la altura en los vértices y, en uv, el agua que hay (x) y lo deprisa que corre (y).
// Primer uso (_Side 0), la superficie: lo de debajo se ve deformado y teñido según cuánta agua hay delante, con
// cáusticas, espuma en las orillas y donde corre deprisa. Segundo (_Side 1), el corte contra el cristal: uv.x es
// cuánto hay por debajo de la superficie.
Shader "Pecio/DioramaWater"
{
    Properties
    {
        _Shallow ("Somero", Color) = (0.06, 0.5, 0.52, 1)
        _DeepWater ("Hondo", Color) = (0.01, 0.13, 0.22, 1)
        [Toggle] _Side ("Es el corte", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "PecioUnderwater.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow;
                float4 _DeepWater;
                float _Side;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 wave : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            float Ripple(float2 p, float t)
            {
                float2 a = float2(p.x * 0.866 + p.y * 0.5, -p.x * 0.5 + p.y * 0.866);
                float2 b = float2(p.x * 0.5 - p.y * 0.866, p.x * 0.866 + p.y * 0.5);
                return PecioNoise(float2(a.x * 1.4, a.y * 3.6) + float2(t * 0.4, t * 0.15)) * 0.6
                     + PecioNoise(float2(b.x * 2.6, b.y * 5.6) - float2(t * 0.3, -t * 0.45)) * 0.4;
            }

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
                // el oleaje pequeño, solo donde hay agua para él (wave.x: el agua que hay; igual en la superficie y en el corte)
                w.y += PecioWave(w.xz * 1.6, _PecioTime) * 0.45 * saturate(i.wave.x * 1.2) * i.wave.y;
                o.positionWS = w;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 w = i.positionWS;
                float t = _PecioTime;
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float surf = -TransformWorldToView(w).z;
                Light l = GetMainLight(TransformWorldToShadowCoord(w));
                float sh = l.shadowAttenuation;

                if (_Side > 0.5)
                {
                    float3 back = SampleSceneColor(suv);
                    float thick = clamp(EyeDepth(SampleSceneDepth(suv)) - surf, 0.0, 22.0);
                    float3 body = lerp(_Shallow.rgb, _DeepWater.rgb, smoothstep(0.0, 9.0, i.uv.x + thick * 0.15)) * 0.95;
                    float3 c = lerp(back, body, 0.22 + 0.74 * (1.0 - exp(-thick * 0.17)));
                    c = lerp(c, float3(0.8, 0.98, 0.95), smoothstep(0.07, 0.03, i.uv.x) * 0.75); // la línea del agua en el cristal
                    return half4(c, 1);
                }

                float d = i.uv.x, speed = i.uv.y;
                clip(d - 0.012);
                const float e = 0.05;
                float2 p = w.xz;
                float h0 = Ripple(p, t), hx = Ripple(p + float2(e, 0), t), hz = Ripple(p + float2(0, e), t);
                float3 N = normalize(normalize(i.normalWS) + float3(-(hx - h0), 0.0, -(hz - h0)) / e * 0.035);
                float3 V = normalize(GetWorldSpaceViewDir(w));

                // lo de debajo, deformado; nunca algo que quede por encima del agua
                float raw0 = SampleSceneDepth(suv);
                float thick0 = max(0.0, EyeDepth(raw0) - surf);
                float2 ruv = suv + TransformWorldToViewDir(N - float3(0, 1, 0)).xy * 0.05 * saturate(thick0);
                float raw = SampleSceneDepth(ruv);
                float3 under = ComputeWorldSpacePosition(ruv, raw, UNITY_MATRIX_I_VP);
                if (EyeDepth(raw) < surf || under.y > w.y - 0.02) { ruv = suv; raw = raw0; under = ComputeWorldSpacePosition(suv, raw0, UNITY_MATRIX_I_VP); }
                float3 bed = SampleSceneColor(ruv);
                // la mirada que sale por la pared del fondo vería la mesa y su sombra: ahí, arena (1: BoxView.Plinth)
                float wall = smoothstep(1.0, 0.9, under.y);
                bed = lerp(bed, float3(0.85, 0.66, 0.4), wall);
                // el agua que atraviesa la mirada; contra la pared del fondo, la que habría con el suelo llano (sin escalón)
                float slant = d / max(0.3, V.y);
                float thick = lerp(min(max(0.0, EyeDepth(raw) - surf), slant * 1.3 + 0.05), slant, wall);

                bed += bed * PecioCaustic(under.xz * 1.5, t) * 0.75 * saturate(thick * 1.5) * exp(-thick * 0.3) * sh;
                // a partir de unos metros deja de cerrarse: del fondo hondo se adivina la forma
                float3 T = exp(-3.4 * (1.0 - exp(-thick / 3.4)) * float3(1.5, 0.62, 0.55));
                float3 body = lerp(_Shallow.rgb, _DeepWater.rgb, smoothstep(0.4, 11.0, thick)) * (0.55 + 0.45 * sh);
                float3 c = bed * T + body * (1.0 - T);

                float3 H = normalize(l.direction + V);
                float ndh = saturate(dot(N, H));
                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                c = lerp(c, float3(0.75, 0.88, 0.9), fres * 0.35);
                c += l.color * smoothstep(0.5, 0.56, pow(ndh, 90.0)) * 0.3 * sh;
                c += l.color * pow(ndh, 700.0) * step(0.6, PecioHash(floor(p * 12.0) + floor(t * 3.0))) * 1.2 * sh;

                // espuma: en la orilla y donde el agua corre, a manchas de borde limpio
                float fn = PecioNoise(p * 4.5 + float2(t * 0.9, -t * 0.7)) * 0.6 + PecioNoise(p * 10.0 - float2(t * 1.3, t * 0.8)) * 0.4;
                float shore = smoothstep(0.1, 0.012, d) * 0.55;
                float rush = smoothstep(0.9, 3.2, speed) * 0.75;
                float foam = smoothstep(0.9, 0.95, fn + max(shore, rush) * 0.75);
                c = lerp(c, l.color * (0.5 + 0.35 * sh), foam * 0.85);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
