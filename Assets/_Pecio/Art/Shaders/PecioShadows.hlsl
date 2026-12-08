// Pecio — la sombra del sol bajo el agua (estilo de la referencia anime: la barca y lo que flota dibujan su sombra en
// el fondo, y cuanto más hondo cae, más blanda, porque el agua esparce la luz). Ocho muestras del mapa de sombras
// repartidas en el plano perpendicular al sol, en un círculo que crece con la profundidad. Cada muestra se acerca al
// sol tanto como el radio, para que las cuestas del fondo no se hagan sombra a sí mismas. Bajo el agua nunca es del
// todo negra (de un 30 % a un 60 % de luz, según lo hondo). Por encima del agua, la sombra de URP tal cual. Hay que incluir antes Lighting.hlsl.
#ifndef PECIO_SHADOWS_INCLUDED
#define PECIO_SHADOWS_INCLUDED

float PecioSoftShadow(float3 positionWS, Light l)
{
    float uwd = max(0.0, -positionWS.y);
    if (uwd < 0.05) return l.shadowAttenuation;
    float3 L = l.direction;
    float3 t = normalize(cross(L, abs(L.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0)));
    float3 b = cross(L, t);
    float r = min(0.3 + uwd * 0.16, 2.2);
    const float2 k[8] =
    {
        float2(-0.613, 0.617), float2(0.170, -0.040), float2(-0.299, 0.792), float2(0.645, 0.493),
        float2(-0.651, -0.718), float2(0.421, 0.027), float2(-0.817, -0.271), float2(0.977, -0.108)
    };
    float s = 0.0;
    [unroll] for (int j = 0; j < 8; j++)
    {
        float3 p = positionWS + (t * k[j].x + b * k[j].y) * r + L * r;
        s += MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
    }
    // y más clara: el agua esparce la luz y la sombra de la barca no parece otra barca en el fondo
    return lerp(s / 8.0, 1.0, 0.3 + saturate(uwd / 20.0) * 0.3);
}

/// La luz del sol por escalones (estilo anime: sombras propias de forma plana, no un degradado). Tres tonos con el
/// borde apenas suavizado: de espaldas al sol, de lado y de cara. «x» es el coseno entre la normal y el sol.
float PecioToon(float x)
{
    return smoothstep(0.0, 0.05, x) * 0.5 + smoothstep(0.42, 0.47, x) * 0.5;
}

#endif
