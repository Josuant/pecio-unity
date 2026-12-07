// Pecio — lo común del agua (fx.js): las olas, las cáusticas, el parche «bajo el agua» (absorción por
// profundidad, cáusticas y color de lo hondo) y el corte de la vitrina. Los valores globales los pone WaterFx.
// Las cuentas van en coordenadas del prototipo: (x, z) de three.js = (x, −z) de Unity.
#ifndef PECIO_UNDERWATER_INCLUDED
#define PECIO_UNDERWATER_INCLUDED

float4 _PecioClip;      // centro del bloque en Unity (x, z), media anchura y si se corta (w > 0,5)
float _PecioTime;       // segundos de juego (los mismos que mueven las olas de la barca)
float _PecioCaus;       // fuerza de las cáusticas según la hora
float _PecioNight;      // 0 de día, 1 de noche
float _PecioBright;     // brillo del agua según la hora
float3 _PecioDeep;      // color de lo hondo (DEEP_BASE · brillo)
float3 _PecioSunCol;    // color del sol

float2 PecioProto(float3 positionWS) { return float2(positionWS.x, -positionWS.z); }

float PecioWave(float2 p, float t)
{
    return 0.05 * sin(p.x * 0.9 + t * 1.3) + 0.04 * sin(p.y * 1.1 - t * 1.1) + 0.025 * sin((p.x + p.y) * 1.7 + t * 2.1);
}

float PecioMod(float x, float y) { return x - y * floor(x / y); }

float PecioCaustic(float2 p, float t)
{
    float2 q = float2(PecioMod(p.x * 0.2 * 6.28318, 6.28318), PecioMod(p.y * 0.2 * 6.28318, 6.28318)) - 250.0;
    float2 i = q;
    float c = 1.0;
    const float inten = 0.005;
    [unroll] for (int n = 0; n < 4; n++)
    {
        float tt = t * 0.45 * (1.0 - (3.5 / (float)(n + 1)));
        i = q + float2(cos(tt - i.x) + sin(tt + i.y), sin(tt - i.y) + cos(tt + i.x));
        c += 1.0 / length(float2(q.x / (sin(i.x + tt) / inten), q.y / (cos(i.y + tt) / inten)));
    }
    c /= 4.0;
    c = 1.17 - pow(abs(c), 1.4);
    return clamp(pow(abs(c), 8.0), 0.0, 1.6);
}

/// Fuera de la vitrina no se dibuja (los cuatro planos de corte de fx.js).
void PecioClip(float3 positionWS)
{
    if (_PecioClip.w > 0.5)
    {
        clip(_PecioClip.z - abs(positionWS.x - _PecioClip.x));
        clip(_PecioClip.z - abs(positionWS.z - _PecioClip.y));
    }
}

/// El parche uw de fx.js: bajo la superficie, el color se tiñe de azul con la profundidad, le bailan las
/// cáusticas y al final se funde con el color de lo hondo. Con «sh» (la sombra del sol, 0–1), para el estilo de la
/// referencia anime: las cáusticas no entran en la sombra de lo que flota y la sombra se vuelve azul, no gris.
float3 PecioUnderwater(float3 c, float3 positionWS, float caus, float sh)
{
    if (positionWS.y < 0.03)
    {
        float uwd = max(0.0, -positionWS.y);
        c *= lerp(float3(1, 1, 1), float3(0.12, 0.56, 0.8), 1.0 - exp(-uwd * 0.32));
        c = lerp(c * float3(0.5, 0.78, 1.1), c, sh * 0.85 + 0.15 * (1.0 - smoothstep(0.0, 1.5, uwd)));
        float cz = PecioCaustic(PecioProto(positionWS), _PecioTime);
        c += cz * float3(0.62, 1.0, 0.92) * 0.36 * caus * _PecioCaus * exp(-uwd * 0.14) * smoothstep(0.0, 0.5, uwd) * sh;
        float k = 1.0 - exp(-uwd * 0.11);
        c = lerp(c, _PecioDeep, k * 0.88);
    }
    return c;
}

float3 PecioUnderwater(float3 c, float3 positionWS, float caus) { return PecioUnderwater(c, positionWS, caus, 1.0); }

float PecioHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

#endif
