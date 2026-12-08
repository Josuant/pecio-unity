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

float PecioHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float PecioNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = PecioHash(i), b = PecioHash(i + float2(1, 0)), c = PecioHash(i + float2(0, 1)), d = PecioHash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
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

float4 _PecioClip2;     // la guarida del kraken (Lair), otro diorama: centro en Unity (x, z), media anchura y si se ve (w > 0,5)

/// Lo del mundo no se dibuja dentro de la guarida del kraken (ni en su borde: al fundirse, el cristal de la vitrina
/// que la toca se abre).
void PecioLairCut(float3 positionWS)
{
    if (_PecioClip2.w > 0.5)
        clip(max(abs(positionWS.x - _PecioClip2.x), abs(positionWS.z - _PecioClip2.y)) - _PecioClip2.z - 0.05);
}

/// Las paredes de la vitrina principal (cortes de tierra y de agua) solo se abren donde quedan de verdad dentro de la
/// guarida: si coinciden en el mismo plano con una pared de la guarida, se queda la de la vitrina (la de la guarida
/// se abre, PecioMainCut), y así nunca se abren las dos y queda un hueco.
void PecioLairCutWall(float3 positionWS)
{
    if (_PecioClip2.w > 0.5)
        clip(max(abs(positionWS.x - _PecioClip2.x), abs(positionWS.z - _PecioClip2.y)) - _PecioClip2.z + 0.05);
}

/// Lo de la guarida (materiales con PECIO_LAIR) solo dentro de su bloque, y nada si no se ve.
void PecioLairClip(float3 positionWS)
{
    clip(_PecioClip2.w - 0.5);
    clip(_PecioClip2.z + 0.01 - abs(positionWS.x - _PecioClip2.x));
    clip(_PecioClip2.z + 0.01 - abs(positionWS.z - _PecioClip2.y));
}

/// ¿Está dentro de la vitrina principal (con un margen, para que las paredes que coinciden también se abran)?
bool PecioInMain(float3 positionWS)
{
    return _PecioClip.w > 0.5 && max(abs(positionWS.x - _PecioClip.x), abs(positionWS.z - _PecioClip.y)) < _PecioClip.z + 0.05;
}

/// Las paredes de la guarida no se dibujan dentro de la vitrina principal: al fundirse, se abren.
void PecioMainCut(float3 positionWS) { if (PecioInMain(positionWS)) clip(-1); }

/// Fuera de la vitrina no se dibuja (los cuatro planos de corte de fx.js); lo de la guarida, fuera de la suya.
void PecioClip(float3 positionWS)
{
#if defined(PECIO_LAIR)
    PecioLairClip(positionWS);
#else
    if (_PecioClip.w > 0.5)
    {
        clip(_PecioClip.z - abs(positionWS.x - _PecioClip.x));
        clip(_PecioClip.z - abs(positionWS.z - _PecioClip.y));
    }
    PecioLairCut(positionWS);
#endif
}

float4 _PecioFocus;     // lo que se juega (la barca o el buzo), en Unity; w > 0,5 si hay

/// La mirilla: lo que queda por encima de lo que se juega y más cerca de la cámara (copas de árboles, ruinas altas) se
/// abre en un círculo de trama alrededor, para no tapar nunca la barca ni al buzo. «pixel»: SV_POSITION.xy.
void PecioPeek(float3 positionWS, float2 pixel)
{
    if (_PecioFocus.w < 0.5 || positionWS.y < _PecioFocus.y + 1.2) return;
    float3 fv = TransformWorldToView(_PecioFocus.xyz), mv = TransformWorldToView(positionWS);
    if (mv.z < fv.z) return; // detrás de la barca: no la tapa
    float4 a = TransformWorldToHClip(positionWS), f = TransformWorldToHClip(_PecioFocus.xyz);
    float2 d = (a.xy / a.w - f.xy / f.w) * float2(_ScreenParams.x / _ScreenParams.y, 1.0) * 0.5;
    float noise = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
    clip(smoothstep(0.12, 0.24, length(d)) - noise * 0.999);
}

/// El parche uw de fx.js: bajo la superficie, el color se tiñe de azul con la profundidad, le bailan las
/// cáusticas y al final se funde con el color de lo hondo. Con «sh» (la sombra del sol, 0–1), para el estilo de la
/// referencia anime: las cáusticas no entran en la sombra de lo que flota y la sombra se vuelve azul, no gris.
float3 PecioUnderwater(float3 c, float3 positionWS, float caus, float sh)
{
    if (positionWS.y < 0.03)
    {
        float uwd = max(0.0, -positionWS.y);
        // turquesa en lo somero y verde azulado oscuro en lo hondo (las referencias): el agua se nota más profunda
        c *= lerp(float3(1, 1, 1), float3(0.1, 0.62, 0.7), 1.0 - exp(-uwd * 0.38));
        c = lerp(c * float3(0.5, 0.78, 1.1), c, sh * 0.85 + 0.15 * (1.0 - smoothstep(0.0, 1.5, uwd)));
        float cz = PecioCaustic(PecioProto(positionWS), _PecioTime);
        c += cz * float3(0.62, 1.0, 0.92) * 0.36 * caus * _PecioCaus * exp(-uwd * 0.14) * smoothstep(0.0, 0.5, uwd) * sh;
        float k = 1.0 - exp(-uwd * 0.15);
        c = lerp(c, _PecioDeep, k * 0.93);
    }
    return c;
}

float3 PecioUnderwater(float3 c, float3 positionWS, float caus) { return PecioUnderwater(c, positionWS, caus, 1.0); }


/// El musgo de lo hundido (estilo de la referencia anime: los tejados de la ciudad hundida cubiertos de verde a
/// manchas). Sobre el color propio (antes de la luz): en las caras que miran hacia arriba y a partir de medio metro
/// bajo el agua, manchas de musgo de borde limpio en dos tonos, y en todas las caras unas motas oscuras (lapas,
/// verdín). «amount» (0–1) dice cuánto musgo admite la pieza: la roca entera, el coral poco, la hierba nada.
float3 PecioMoss(float3 albedo, float3 positionWS, float3 normalWS, float amount)
{
    float uwd = -positionWS.y;
    if (amount <= 0.0 || uwd < 0.4) return albedo;
    float deep = smoothstep(0.4, 1.6, uwd) * amount;
    float2 p = PecioProto(positionWS) + positionWS.y * float2(0.7, -0.4);
    float n = PecioNoise(p * 0.8) * 0.6 + PecioNoise(p * 2.7 + 17.0) * 0.4;
    float up = saturate((normalWS.y - 0.3) / 0.45);
    float mask = smoothstep(0.55, 0.6, n + up * 0.2) * up * deep;
    float3 moss = lerp(float3(0.09, 0.25, 0.14), float3(0.2, 0.37, 0.17), step(0.66, n));
    albedo = lerp(albedo, moss, mask * 0.85);
    float dots = smoothstep(0.74, 0.78, PecioNoise(p * 7.0 + 41.0)) * deep;
    return albedo * (1.0 - dots * 0.25);
}

#endif
