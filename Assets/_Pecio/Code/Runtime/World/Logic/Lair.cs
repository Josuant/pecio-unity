// Pecio — la Guarida del Kraken: un diorama aparte, con su propio fondo, su agua y su zócalo, en un rincón hondo y
// vacío del mar del noroeste. No se ve hasta que la vitrina se acerca; entonces sube de la mesa y, cuando las dos
// vitrinas se tocan, se funden de verdad: se solapan y forman un solo diorama (dentro del bloque de la guarida solo
// se dibuja la guarida; fuera, el mundo; y las paredes de cada una que caen dentro de la otra desaparecen). Sin Unity:
// dónde está, su relieve, cuánto falta para tocarse y sus paredes para la barca durante el combate.
using System;

namespace Pecio.World.Logic
{
    public static class Lair
    {
        /// <summary>El centro (prototipo) y la media anchura del bloque de la guarida (tan grande como la vitrina).</summary>
        public const double X = -78, Z = 64, Half = 17;

        /// <summary>Hueco (m) entre las dos vitrinas a partir del que la guarida sube de la mesa, y a partir del que se va.</summary>
        public const double ShowGap = 22, HideGap = 30;

        /// <summary>Lo más hondo y lo más alto de su fondo.</summary>
        public const double FloorMin = -11.5, FloorMax = -2.6;

        const double Reach = Geography.Half + Half;

        /// <summary>
        /// El hueco entre la vitrina principal (centro cx, cz) y la guarida, por el eje en que más se separan (0 o menos:
        /// se tocan o se solapan, es decir, están fundidas).
        /// </summary>
        public static double Gap(double cx, double cz) => Math.Max(Math.Abs(cx - X), Math.Abs(cz - Z)) - Reach;

        /// <summary>¿Está (x, z) dentro de la guarida, a «margin» de sus paredes?</summary>
        public static bool Inside(double x, double z, double margin = 0) => Math.Abs(x - X) < Half - margin && Math.Abs(z - Z) < Half - margin;

        /// <summary>Mete (x, z) dentro de la guarida a «margin» de sus paredes. Devuelve true si tocó pared.</summary>
        public static bool Confine(ref double x, ref double z, double margin)
        {
            double lim = Half - margin;
            bool hit = false;
            if (x > X + lim) { x = X + lim; hit = true; }
            if (x < X - lim) { x = X - lim; hit = true; }
            if (z > Z + lim) { z = Z + lim; hit = true; }
            if (z < Z - lim) { z = Z - lim; hit = true; }
            return hit;
        }

        /// <summary>
        /// El fondo de la guarida (solo se ve: la barca navega sobre el mar de siempre, que ahí es hondo): una sima en
        /// el centro, de donde sale el kraken, rodeada de lomas de roca que suben hacia las paredes.
        /// </summary>
        public static double Floor(double x, double z)
        {
            double u = (x - X) / Half, v = (z - Z) / Half;
            double r = Math.Sqrt(u * u + v * v), a = Math.Atan2(v, u);
            double pit = -11.5 + 5.5 * Smooth(0.08, 0.55, r);                       // la sima
            double rim = 3.2 * Smooth(0.6, 1.05, Math.Max(Math.Abs(u), Math.Abs(v))) // las lomas junto a las paredes
                         * (0.55 + 0.45 * Geography.VNoise(x * 0.35 + 40, z * 0.35 - 12));
            double crags = (Geography.VNoise(x * 0.6 - 3, z * 0.6 + 9) - 0.5) * 1.4 + Math.Sin(a * 5 + r * 4) * 0.35 * r;
            return Math.Max(FloorMin, Math.Min(FloorMax, pit + rim + crags));
        }

        static double Smooth(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }
    }
}
