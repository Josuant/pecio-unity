// Pecio — las paredes de agua de la vitrina, la «resina cortada» (fx.js: waterWallMat): más azul y opaca cuanto más
// hondo, una línea clara arriba (la superficie vista de canto), los cantos de las esquinas y rayos de luz que bajan.
// Va después del agua (que ya pinta lo de debajo, opaco): si fuera antes, el agua la taparía.
// UV0: x = a lo largo de la pared (0–1), y = metros bajo la superficie (aD).
Shader "Pecio/WaterWall"
{
    Properties
    {
        _Shallow ("Somero", Color) = (0.07, 0.5, 0.62, 1)
        _DeepWater ("Hondo", Color) = (0.003, 0.04, 0.075, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-5" }

        Pass
        {
            Name "WaterWall"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_local _ PECIO_LAIR
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PecioUnderwater.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow;
                float4 _DeepWater;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 du : TEXCOORD0; float y : TEXCOORD1; float3 w : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.du = i.uv;
                o.y = w.y;
                o.w = w;
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
            #if defined(PECIO_LAIR)
                PecioLairClip(i.w);
                PecioMainCut(i.w);
            #else
                PecioLairCutWall(i.w);
            #endif
                float vU = i.du.x, vD = i.du.y;
                float t = saturate(-i.y / 12.5);
                float3 col = lerp(_Shallow.rgb * 0.8, _DeepWater.rgb * 0.6, pow(t, 0.6)) * _PecioBright;
                float a = lerp(0.08, 0.62, pow(t, 0.75)) * (front ? 1.0 : 0.45);
                float top = smoothstep(0.08, 0.0, vD);
                float edge = smoothstep(0.02, 0.0, min(vU, 1.0 - vU));
                float ray = pow(0.5 + 0.5 * sin(vU * 46.0 + sin(vU * 13.0 + _PecioTime * 0.35) * 3.0), 8.0) * (1.0 - t) * 0.18;
                col += float3(0.9, 1.0, 1.0) * (top * 0.9 + edge * 0.45 + ray) * max(_PecioBright, 0.35);
                a = max(a, top * 0.85);
                a = max(a, edge * 0.55);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
