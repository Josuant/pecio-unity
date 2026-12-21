// Pecio — el postproceso del estudio (fx.js: Post). La escena HDR se desenfoca arriba y abajo con un tilt-shift
// separable (horizontal y luego vertical, 11 muestras gaussianas) y el pase final hace lo del prototipo: exposición,
// ACES, gamma 2,2, un 10 % más de saturación, la gradación del estilo anime (Grade), viñeta y grano. Antes de todo,
// si se pide, el filtro pictórico (Paint, el cuarto pase). El rojo de peligro (uDanger) lo pinta el HUD.
// Lo lanza StudioPostFeature; los valores los pone StudioPost en la cámara.
Shader "Hidden/Pecio/StudioPost"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float4 _PecioTilt;  // x franja nítida (centro, 0..1), y media altura de la franja, z radio máximo en píxeles
        float4 _PecioRes;   // xy tamaño del destino en píxeles
        float4 _PecioFinal; // x exposición, y viñeta, z grano, w tiempo
        float4 _PecioGrade; // x fuerza de la gradación de color (estilo anime)
        float4 _PecioPaint; // x radio del filtro pictórico en píxeles (0 = sin filtro)

        /// El filtro pictórico (Kuwahara de cuatro cuadrantes): en cada píxel mira los cuatro cuadrados que lo rodean y
        /// se queda con la media del más uniforme. Las superficies se aplanan en manchas de color, como pintadas, y los
        /// bordes siguen nítidos porque el cuadrante que cruza un borde es el menos uniforme. Los destellos se respetan.
        half4 Paint(float2 uv)
        {
            int r = (int)_PecioPaint.x;
            float2 px = 1.0 / _PecioRes.xy;
            float3 m[4] = { float3(0, 0, 0), float3(0, 0, 0), float3(0, 0, 0), float3(0, 0, 0) };
            float3 q[4] = { float3(0, 0, 0), float3(0, 0, 0), float3(0, 0, 0), float3(0, 0, 0) };
            const int2 dir[4] = { int2(-1, -1), int2(1, -1), int2(-1, 1), int2(1, 1) };
            [loop] for (int j = 0; j <= r; j++)
            {
                [loop] for (int i = 0; i <= r; i++)
                {
                    [unroll] for (int k = 0; k < 4; k++)
                    {
                        float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv + float2(i * dir[k].x, j * dir[k].y) * px, 0).rgb;
                        c = c / (1.0 + c); // en HDR, para que un destello no pese más que una mancha entera
                        m[k] += c;
                        q[k] += c * c;
                    }
                }
            }
            float n = (r + 1) * (r + 1);
            float best = 1e9;
            float3 col = 0;
            [unroll] for (int k = 0; k < 4; k++)
            {
                float3 mean = m[k] / n;
                float3 var = abs(q[k] / n - mean * mean);
                float v = var.r + var.g + var.b;
                if (v < best) { best = v; col = mean; }
            }
            // los destellos (chispas del sol, crestas) son más pequeños que el filtro: se devuelven encima, que en la
            // referencia anime son lo que da vida al agua
            float3 o = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0).rgb;
            o = o / (1.0 + o);
            float lift = dot(o - col, float3(0.299, 0.587, 0.114));
            col = lerp(col, o, smoothstep(0.08, 0.2, lift));
            col = col / max(1.0 - col, 1e-4);
            return half4(col, 1);
        }

        /// La gradación del estilo anime (en lugar de una LUT, unas pocas cuentas): el verde se va hacia el turquesa (el
        /// musgo y el agua somera), las sombras se tiñen de azul marino, las luces se enfrían apenas y un poco más de
        /// contraste. Lo cálido (la mesa, la madera, la arena) casi no cambia: solo se mueve lo que ya es verde o azul.
        float3 Grade(float3 c, float k)
        {
            float3 o = c;
            float green = max(0.0, c.g - max(c.r, c.b));
            o.b += green * 0.45;
            o.g -= green * 0.12;
            float l = dot(o, float3(0.299, 0.587, 0.114));
            float cool = saturate((o.b - o.r) * 3.0);
            o += (1.0 - l) * (1.0 - l) * float3(-0.03, -0.005, 0.045) * cool;
            o += l * l * float3(-0.015, 0.01, 0.02) * cool;
            o = lerp(o, o * o * (3.0 - 2.0 * o), 0.25);
            return lerp(c, saturate(o), k);
        }

        half4 TiltBlur(float2 uv, float2 dir)
        {
            float d = abs(uv.y - _PecioTilt.x);
            float r = smoothstep(_PecioTilt.y, _PecioTilt.y + 0.38, d) * _PecioTilt.z;
            float4 s = 0;
            float tw = 0;
            [unroll] for (int i = -5; i <= 5; i++)
            {
                float fi = i;
                float w = exp(-fi * fi / 12.0);
                s += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + dir * fi * r / 5.0 / _PecioRes.xy) * w;
                tw += w;
            }
            return s / tw;
        }

        float3 Aces(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
        ENDHLSL

        Pass
        {
            Name "TiltH"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return TiltBlur(i.texcoord, float2(1, 0)); }
            ENDHLSL
        }

        Pass
        {
            Name "TiltV"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return TiltBlur(i.texcoord, float2(0, 1)); }
            ENDHLSL
        }

        Pass
        {
            Name "Final"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb * _PecioFinal.x;
                c = pow(Aces(c), 1.0 / 2.2);
                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(l.xxx, c, 1.1);
                c = Grade(saturate(c), _PecioGrade.x);
                float2 q = uv - 0.5;
                c *= 1.0 - dot(q, q) * _PecioFinal.y;
                float g = frac(sin(dot(uv * _PecioRes.xy + frac(_PecioFinal.w) * 91.0, float2(12.9898, 78.233))) * 43758.5453);
                c += (g - 0.5) * _PecioFinal.z;
                // el prototipo deja este valor en pantalla tal cual; aquí el destino es lineal y Unity lo pasa a sRGB
                return half4(SRGBToLinear(saturate(c)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Paint"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return Paint(i.texcoord); }
            ENDHLSL
        }
    }
}
