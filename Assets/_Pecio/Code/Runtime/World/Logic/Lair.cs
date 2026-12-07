// Pecio — la Guarida del Kraken: un diorama aparte, con su propio fondo, su agua y su zócalo, en un rincón hondo y
// vacío del mar del noroeste. No se ve hasta que la vitrina se acerca; entonces sube de la mesa y, cuando las dos
// vitrinas se tocan, se funden (el cristal que las separa se abre) y la barca puede entrar. Sin Unity: dónde está, su
// relieve, cuánto falta para tocarse y cómo se aparta la vitrina principal para no meterse dentro.
using System;

namespace Pecio.World.Logic
{
    public static class Lair
    {
        /// <summary>El centro (prototipo) y la media anchura del bloque de la guarida.</summary>
        public const double X = -82, Z = 70, Half = 12;

        /// <summary>Hueco (m) entre las dos vitrinas a partir del que la guarida sube de la mesa, y a partir del que se va.</summary>
        public const double ShowGap = 22, HideGap = 30;

        /// <summary>Distancia entre las dos vitrinas a la que ya cuentan como juntas (fundidas).</summary>
        public const double FuseGap = 0.6;

        /// <summary>Lo más hondo y lo más alto de su fondo.</summary>
        public const double FloorMin = -11.5, FloorMax = -2.6;

        const double Reach = Geography.Half + Half;

        /// <summary>
        /// El hueco entre la vitrina principal (centro cx, cz) y la guarida, por el eje en que más se separan (0 o menos:
        /// se tocan o se pisan).
        /// </summary>
        public static double Gap(double cx, double cz) => Math.Max(Math.Abs(cx - X), Math.Abs(cz - Z)) - Reach;

        /// <summary>¿Está (x, z) dentro de la guarida, a «margin» de sus paredes?</summary>
        public static bool Inside(double x, double z, double margin = 0) => Math.Abs(x - X) < Half - margin && Math.Abs(z - Z) < Half - margin;

        /// <summary>De qué lado de la guarida queda el punto: 0 +x, 1 −x, 2 +z, 3 −z.</summary>
        public static int SideOf(double x, double z)
        {
            double dx = x - X, dz = z - Z;
            return Math.Abs(dx) >= Math.Abs(dz) ? (dx >= 0 ? 0 : 1) : (dz >= 0 ? 2 : 3);
        }

        /// <summary>La dirección (x, z) hacia fuera de un lado.</summary>
        public static (double X, double Z) Normal(int side) => side == 0 ? (1, 0) : side == 1 ? (-1, 0) : side == 2 ? (0, 1) : (0, -1);

        /// <summary>
        /// El centro de la vitrina principal, apartado para no pisar la guarida: si la pisa, se queda pegada a ella por el
        /// lado «side» (por donde llegó).
        /// </summary>
        public static (double X, double Z) Separate(double cx, double cz, int side)
        {
            if (Math.Abs(cx - X) >= Reach || Math.Abs(cz - Z) >= Reach) return (cx, cz);
            switch (side)
            {
                case 0: return (X + Reach, cz);
                case 1: return (X - Reach, cz);
                case 2: return (cx, Z + Reach);
                default: return (cx, Z - Reach);
            }
        }

        /// <summary>
        /// Mete (x, z) dentro de la guarida a «margin» de sus paredes, salvo por el lado abierto «open» (por donde se
        /// funde con la vitrina principal: por ahí se sale). Devuelve true si tocó pared.
        /// </summary>
        public static bool Confine(ref double x, ref double z, int open, double margin)
        {
            double lim = Half - margin;
            bool hit = false;
            if (open != 0 && x > X + lim) { x = X + lim; hit = true; }
            if (open != 1 && x < X - lim) { x = X - lim; hit = true; }
            if (open != 2 && z > Z + lim) { z = Z + lim; hit = true; }
            if (open != 3 && z < Z - lim) { z = Z - lim; hit = true; }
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
