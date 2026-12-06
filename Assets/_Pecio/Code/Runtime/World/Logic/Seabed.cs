// Pecio — el relieve del fondo (world.js: hash2, vnoise, fbm, height, HG, hAt) y las olas (fx.js: waveJS).
// Es la misma función que el prototipo: mismas islas, fosa, Pozo Azul y bordes. hAt da la altura exacta de la
// malla del terreno (rejilla de 1 m guardada en float, igual que el Float32Array del prototipo).
using System;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    public readonly struct Island
    {
        public readonly double X, Z, R, H;
        public Island(double x, double z, double r, double h) { X = x; Z = z; R = r; H = h; }
    }

    public readonly struct Site
    {
        public readonly string Id, Name;
        public readonly double X, Z, R;
        public Site(string id, double x, double z, double r, string name) { Id = id; X = x; Z = z; R = r; Name = name; }
    }

    public static class Geography
    {
        /// <summary>Lado del bloque de diorama visible, su mitad, base, medio mapa, celdas de la rejilla y borde navegable.</summary>
        public const int Win = 34, Half = 17, Base = -13, WH = 120, GN = 241, Edge = 104;

        public static readonly Island[] Islands =
        {
            new Island(10, 12, 9, 1.8),   // Puerto Albor
            new Island(58, 44, 6, 1.2),   // Isla de las Columnas
            new Island(-72, -4, 5, 1.4),
            new Island(-18, 72, 4.5, 1.0),
            new Island(72, -58, 3, 0.8),
        };

        public static readonly Site Port = new Site("port", 4, 6, 22, "Puerto Albor");
        public static readonly Site Statue = new Site("statue", -36, -34, 16, "El Coloso Dormido");
        public static readonly Site Wreck = new Site("wreck", 40, -30, 14, "La Garza de Plata");
        public static readonly Site Koi = new Site("koi", -48, 38, 16, "Laguna de los Guardianes");
        public static readonly Site Ruins = new Site("ruins", 58, 44, 14, "Isla de las Columnas");
        public static readonly Site Trench = new Site("trench", 5, -70, 0, "La Garganta");
        public static readonly Site Hole = new Site("hole", 78, 2, 13, "El Pozo Azul");
        public static readonly Site[] Sites = { Port, Statue, Wreck, Koi, Ruins, Trench, Hole };

        /// <summary>Repisas del Pozo Azul: radio efectivo → profundidad.</summary>
        public static readonly (double Radius, double Depth)[] HoleLedges = { (2.6, -32), (4.6, -25), (6.6, -18), (8.6, -11) };

        /// <summary>Centro de la isla del puerto, punto de atraque y salida de la barca (world.js: PORT, DOCK_PT, START).</summary>
        public static readonly (double X, double Z) PortCenter = (10, 12);
        public static readonly (double X, double Z) DockPoint;
        public static readonly (double X, double Z, double Ang) Start;

        static Geography()
        {
            // new THREE.Vector2(-0.67, -0.74).normalize()
            double len = Math.Sqrt(-0.67 * -0.67 + -0.74 * -0.74), dx = -0.67 / len, dz = -0.74 / len;
            DockPoint = (PortCenter.X + dx * 15, PortCenter.Z + dz * 15);
            Start = (PortCenter.X + dx * 17.5, PortCenter.Z + dz * 17.5, Math.Atan2(dx, dz));
        }

        /// <summary>Las boyas del puerto, a los lados del muelle (world.js: addBuoy).</summary>
        public static (double X, double Z)[] PortBuoys => new[] { (DockPoint.X - 3.5, DockPoint.Z + 2.5), (DockPoint.X + 2.5, DockPoint.Z - 3.5) };
        /// <summary>La boya roja sobre el cofre de La Garganta: aparece al unir la carta (world.js: xBuoy).</summary>
        public static (double X, double Z) ChestBuoy => (18 + 1.5, TrenchLine(18) + 1.5);

        public static double HoleR(double x, double z)
        {
            double d = Hypot(x - Hole.X, z - Hole.Z), a = Math.Atan2(z - Hole.Z, x - Hole.X);
            return d + 0.9 * Math.Sin(a * 3 + d * 0.25);
        }

        /// <summary>La mano abierta del Coloso (world.js: STATUE_HAND), donde descansa el rubí, y su altura (main.js: STATUE_HAND_Y).</summary>
        public static readonly (double X, double Z) StatueHand = StatueLocal(5.6, -1.2);
        public const double StatueHandY = -7 + 0.3;

        static (double X, double Z) StatueLocal(double lx, double lz)
        {
            const double sx = -36, sz = -34, yaw = 0.6;
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            return (sx + lx * c + lz * s, sz - lx * s + lz * c);
        }

        public static double TrenchLine(double x) => -70 + 9 * Math.Sin(x * 0.05);
        public static bool InTrench(double x, double z) => x > -62 && x < 72 && Math.Abs(z - TrenchLine(x)) < 11;

        // ---------- ruido ----------

        public static double Hash2(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (int)((uint)(h ^ (int)((uint)h >> 13)) * 1274126177u);
                h ^= (int)((uint)h >> 16);
                return (uint)h / 4294967296.0;
            }
        }

        public static double VNoise(double x, double y)
        {
            double xi = Math.Floor(x), yi = Math.Floor(y), xf = x - xi, yf = y - yi;
            double u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
            int ix = ToInt32(xi), iy = ToInt32(yi);
            double a = Hash2(ix, iy), b = Hash2(ix + 1, iy), c = Hash2(ix, iy + 1), d = Hash2(ix + 1, iy + 1);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        public static double Fbm(double x, double y, int octaves = 5)
        {
            double s = 0, a = 0.5, f = 1, n = 0;
            for (int i = 0; i < octaves; i++) { s += a * VNoise(x * f, y * f); n += a; f *= 2.03; a *= 0.5; }
            return s / n;
        }

        /// <summary>x | 0 de JavaScript para enteros representables (los valores del mapa caben de sobra).</summary>
        static int ToInt32(double v) => unchecked((int)(long)v);

        // ---------- relieve ----------

        /// <summary>Altura del fondo en (x, z): negativa bajo el agua, positiva en tierra. Entre −33 y 4.</summary>
        public static double Height(double x, double z)
        {
            double h = -5.6 + (Fbm(x * 0.03 + 11, z * 0.03 - 7) - 0.5) * 7.5;
            h += (Fbm(x * 0.17 + 40, z * 0.17) - 0.5) * 1.1;

            void Flat(Site s, double r, double y)
            {
                double d = Hypot(x - s.X, z - s.Z);
                double k = 1 - Smooth(r * 0.5, r, d);
                h = Lerp(h, y + (Fbm(x * 0.2, z * 0.2) - 0.5) * 0.8, k);
            }
            Flat(Statue, 17, -7); Flat(Wreck, 15, -8.4); Flat(Koi, 16, -6.2);

            if (x > -75 && x < 85)
            {
                double dz = Math.Abs(z - TrenchLine(x));
                double k = (1 - Smooth(5, 14, dz)) * Smooth(-72, -52, x) * (1 - Smooth(62, 82, x));
                h = Lerp(h, -12.2 + Fbm(x * 0.1, z * 0.1) * 1.2, k);
            }

            foreach (var I in Islands)
            {
                double d = Hypot(x - I.X, z - I.Z);
                double shelf = 1 - Smooth(I.R * 1.1, I.R * 2.7, d);
                if (shelf > 0) h = Lerp(h, Math.Max(h, -2.0 + (Fbm(x * 0.3, z * 0.3) - 0.5) * 1.4), shelf);
                double q = d / I.R;
                double top = I.H * (1 - q * q) + (d < I.R ? (Fbm(x * 0.25 + 3, z * 0.25) - 0.5) * 0.6 : 0);
                h = Math.Max(h, top);
            }

            if (Hypot(x - Hole.X, z - Hole.Z) < 15)
            {
                double r = HoleR(x, z);
                double? y = null;
                foreach (var (R, Y) in HoleLedges) if (r < R) { y = Y + (Fbm(x * 0.5, z * 0.5) - 0.5) * 0.5; break; }
                if (y == null) y = Lerp(-11, h, Smooth(8.6, 13.5, r));
                h = Math.Min(h, y.Value);
            }

            double e = Math.Max(Math.Abs(x), Math.Abs(z));
            h = Lerp(h, -12, Smooth(Edge - 6, WH, e));
            return Clamp(h, -33, 4);
        }
    }

    /// <summary>La rejilla de alturas (1 m) y la altura exacta de la malla del terreno en cualquier punto.</summary>
    public static class Seabed
    {
        const int GN = Geography.GN, WH = Geography.WH;
        static float[] grid;

        /// <summary>Alturas de la rejilla, fila a fila: [iz · GN + ix] es (ix − 120, iz − 120). Se calcula la primera vez.</summary>
        public static float[] Grid
        {
            get
            {
                if (grid != null) return grid;
                var g = new float[GN * GN];
                for (int iz = 0; iz < GN; iz++)
                    for (int ix = 0; ix < GN; ix++) g[iz * GN + ix] = (float)Geography.Height(ix - WH, iz - WH);
                return grid = g;
            }
        }

        /// <summary>hAt: altura de la malla (misma triangulación que el terreno).</summary>
        public static double HeightAt(double x, double z)
        {
            var g = Grid;
            double fx0 = PMath.Clamp(x + WH, 0, GN - 1.001), fz0 = PMath.Clamp(z + WH, 0, GN - 1.001);
            int ix = (int)fx0, iz = (int)fz0;
            double fx = fx0 - ix, fz = fz0 - iz;
            double a = g[iz * GN + ix], d = g[iz * GN + ix + 1], b = g[(iz + 1) * GN + ix], c = g[(iz + 1) * GN + ix + 1];
            return fx + fz <= 1 ? a + (d - a) * fx + (b - a) * fz : c + (b - c) * (1 - fx) + (d - c) * (1 - fz);
        }

        /// <summary>Profundidad del agua en (x, z): positiva bajo el agua.</summary>
        public static double DepthAt(double x, double z) => -HeightAt(x, z);
    }

    /// <summary>Altura de la superficie del mar (fx.js: waveJS; es la misma ola que dibuja el shader del agua).</summary>
    public static class Waves
    {
        public static double Height(double x, double z, double t) =>
            0.05 * Math.Sin(x * 0.9 + t * 1.3) + 0.04 * Math.Sin(z * 1.1 - t * 1.1) + 0.025 * Math.Sin((x + z) * 1.7 + t * 2.1);
    }
}
