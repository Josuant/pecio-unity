// Pecio — el entorno de estudio para los reflejos (fx.js: makeEnv). Una esfera oscura de 20 m, de #15120f abajo a
// #4a4640 arriba, y tres paneles de luz cálida que miran al centro: el principal arriba a la izquierda, uno de relleno
// más flojo y una tira larga en el techo. Aquí solo se dice qué color se ve en cada dirección; el editor lo hornea en
// un cubemap. Coordenadas y colores del prototipo (lineales, sin tope: los paneles pasan de 1).
using System;

namespace Pecio.World.Logic
{
    public static class StudioEnv
    {
        public const double SphereRadius = 20;

        public readonly struct Panel
        {
            public readonly double W, H, X, Y, Z, I;
            public Panel(double w, double h, double x, double y, double z, double i) { W = w; H = h; X = x; Y = y; Z = z; I = i; }
        }

        /// <summary>panel(9, 5, −10, 14, 6, 1,6) · panel(8, 4, 12, 8, −8, 0,6) · panel(22, 1,5, 0, 19, 0, 0,8).</summary>
        public static readonly Panel[] Panels =
        {
            new Panel(9, 5, -10, 14, 6, 1.6),
            new Panel(8, 4, 12, 8, -8, 0.6),
            new Panel(22, 1.5, 0, 19, 0, 0.8),
        };

        static readonly double[] Lo = Linear(0x15, 0x12, 0x0f), Hi = Linear(0x4a, 0x46, 0x40);

        static double[] Linear(int r, int g, int b) => new[] { SrgbToLinear(r / 255.0), SrgbToLinear(g / 255.0), SrgbToLinear(b / 255.0) };

        public static double SrgbToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        /// <summary>El color que se ve desde el centro mirando hacia (dx, dy, dz) (no hace falta que sea unitaria).</summary>
        public static (double R, double G, double B) Radiance(double dx, double dy, double dz, double gain = 1)
        {
            double len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            dx /= len; dy /= len; dz /= len;
            double best = SphereRadius, bi = -1;
            foreach (var p in Panels)
            {
                double t = Hit(p, dx, dy, dz);
                if (t > 0 && t < best) { best = t; bi = p.I; }
            }
            if (bi >= 0) return (bi * gain, bi * 0.97 * gain, bi * 0.92 * gain);
            double k = (dy + 1) / 2;
            return ((Lo[0] + (Hi[0] - Lo[0]) * k) * gain, (Lo[1] + (Hi[1] - Lo[1]) * k) * gain, (Lo[2] + (Hi[2] - Lo[2]) * k) * gain);
        }

        /// <summary>
        /// Distancia a la que el rayo toca el panel, o −1. El panel mira al centro como Object3D.lookAt de three: su eje
        /// z hacia el centro, x = arriba × z (si z es vertical, three lo tuerce un poco y x queda en +x), y = z × x.
        /// </summary>
        static double Hit(Panel p, double dx, double dy, double dz)
        {
            double pl = Math.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z);
            double zx = -p.X / pl, zy = -p.Y / pl, zz = -p.Z / pl;
            double dn = -(dx * zx + dy * zy + dz * zz); // el rayo va hacia el panel si avanza contra su z
            if (dn <= 1e-9) return -1;
            double t = pl / dn;
            double hx = dx * t - p.X, hy = dy * t - p.Y, hz = dz * t - p.Z;
            // x = (0, 1, 0) × z = (zz, 0, −zx)
            double xx = zz, xy = 0, xz = -zx;
            double xl = Math.Sqrt(xx * xx + xz * xz);
            if (xl < 1e-6) { xx = 1; xz = 0; xl = 1; }
            xx /= xl; xz /= xl;
            // y = z × x
            double yx = zy * xz - zz * xy, yy = zz * xx - zx * xz, yz = zx * xy - zy * xx;
            double u = hx * xx + hy * xy + hz * xz, v = hx * yx + hy * yy + hz * yz;
            return Math.Abs(u) <= p.W / 2 && Math.Abs(v) <= p.H / 2 ? t : -1;
        }
    }
}
