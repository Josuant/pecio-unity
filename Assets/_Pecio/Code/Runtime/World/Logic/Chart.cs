// Pecio — la carta náutica (chart.js): el mapa pintado del relieve (arena, verdes, turquesas, curvas de nivel cada
// 3 m y la costa), la niebla que se levanta a medida que navegas, el rumbo marcado con un alfiler y las cuentas para
// dibujar la carta pequeña (gira con la cámara, centrada en la barca) y la grande (norte arriba). Sin Unity: la vista
// copia Pixels en una textura.
using System;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    public sealed class ChartMap
    {
        public const int N = Geography.GN, WH = Geography.WH;
        /// <summary>Diámetro de mar que cabe en la carta pequeña (unidades).</summary>
        public const double MiniSpan = 115;
        /// <summary>Cada cuánto se descubre alrededor de la barca (main.js: chartT 0,066 s × revT 4) y cuánto.</summary>
        public const double RevealEvery = 0.066 * 4, RevealRadius = 24;
        /// <summary>Al empezar: alrededor de la barca y del puerto.</summary>
        public const double StartRadius = 34, PortRadius = 22;
        /// <summary>Al llegar a menos de esto del alfiler, se quita (con una campana).</summary>
        public const double PinReach = 5;

        public static readonly (byte r, byte g, byte b) Paper = (0xd9, 0xc4, 0x9a);

        /// <summary>El mapa pintado sin niebla, RGB, fila a fila como Seabed.Grid ([iz · N + ix]).</summary>
        public readonly byte[] Base = new byte[N * N * 3];
        /// <summary>Niebla de 0 (descubierto) a 1 (papel), con su grano.</summary>
        public readonly float[] Fog = new float[N * N];
        readonly float[] grain = new float[N * N];

        /// <summary>El rumbo marcado en la carta grande, o null.</summary>
        public (double X, double Z)? Pin;
        /// <summary>La niebla cambió desde la última vez que se miró (la vista rehace la textura).</summary>
        public bool Dirty = true;
        double revealWait;

        public ChartMap(int grainSeed = 7)
        {
            Bake();
            for (int i = 0; i < Fog.Length; i++) Fog[i] = 1;
            // papel con un poco de grano (en el prototipo, 2.400 motas de 2 px con Math.random)
            var rnd = new ProtoRandom(grainSeed);
            for (int n = 0; n < 2400; n++)
            {
                int x = (int)(rnd.Next() * N), y = (int)(rnd.Next() * N); float a = (float)(rnd.Next() * 0.08);
                for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++)
                    if (x + dx < N && y + dy < N) { ref float g = ref grain[(y + dy) * N + x + dx]; g = g + a * (1 - g); }
            }
        }

        void Bake()
        {
            var hg = Seabed.Grid;
            float H(int i, int j) => hg[Math.Min(N - 1, Math.Max(0, j)) * N + Math.Min(N - 1, Math.Max(0, i))];
            int Band(double v) => (int)Math.Floor(v / 3);
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    double h = H(i, j), r, g, b;
                    if (h > 0) { double t = Math.Min(1, h / 3); r = 232 - t * 70; g = 214 - t * 40; b = 168 - t * 80; }   // tierra: arena → verde
                    else { double t = Math.Min(1, -h / 14); r = 150 - t * 120; g = 222 - t * 140; b = 214 - t * 90; } // agua: turquesa → azul
                    bool edge = h <= 0 && (Band(H(i + 1, j)) != Band(h) || Band(H(i, j + 1)) != Band(h));
                    bool coast = (h > 0) != (H(i + 1, j) > 0) || (h > 0) != (H(i, j + 1) > 0);
                    if (coast) { r = 80; g = 58; b = 40; }
                    else if (edge) { r *= 0.82; g *= 0.86; b *= 0.9; }
                    int k = (j * N + i) * 3;
                    Base[k] = (byte)r; Base[k + 1] = (byte)g; Base[k + 2] = (byte)b; // Uint8ClampedArray trunca igual
                }
        }

        /// <summary>
        /// Descubre la carta alrededor de (x, z): del todo hasta 0,55·r y difuminado hasta r (reveal: un degradado
        /// radial con destination-out).
        /// </summary>
        public void Reveal(double x, double z, double r = RevealRadius)
        {
            double cx = x + WH, cz = z + WH;
            int i0 = Math.Max(0, (int)Math.Floor(cx - r)), i1 = Math.Min(N - 1, (int)Math.Ceiling(cx + r));
            int j0 = Math.Max(0, (int)Math.Floor(cz - r)), j1 = Math.Min(N - 1, (int)Math.Ceiling(cz + r));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    double d = Hypot(i + 0.5 - cx, j + 0.5 - cz); // centro del píxel del canvas
                    if (d >= r) continue;
                    double a = d <= r * 0.55 ? 1 : 1 - (d - r * 0.55) / (r * 0.45);
                    Fog[j * N + i] *= (float)(1 - a);
                }
            Dirty = true;
        }

        /// <summary>Cuánta niebla hay en (x, z) (0 descubierto, 1 sin ver).</summary>
        public double FogAt(double x, double z)
        {
            int i = (int)Math.Floor(x + WH + 0.5), j = (int)Math.Floor(z + WH + 0.5); // la carta se dibuja medio píxel corrida
            return i < 0 || j < 0 || i >= N || j >= N ? 1 : Fog[j * N + i];
        }

        /// <summary>
        /// Un fotograma navegando: descubre alrededor de la barca cada RevealEvery segundos y quita el alfiler al
        /// llegar. Devuelve true si se llegó al alfiler.
        /// </summary>
        public bool Step(double dt, double boatX, double boatZ)
        {
            revealWait -= dt;
            if (revealWait <= 0) { revealWait = RevealEvery; Reveal(boatX, boatZ); }
            if (Pin is (double px, double pz) && Hypot(px - boatX, pz - boatZ) < PinReach) { Pin = null; return true; }
            return false;
        }

        /// <summary>Clic en la carta grande: marca el rumbo, o lo quita si se toca cerca del que había (a menos de 4).</summary>
        public void TogglePin(double x, double z)
        {
            Pin = Pin is (double px, double pz) && Hypot(px - x, pz - z) < 4 ? ((double, double)?)null : (x, z);
        }

        /// <summary>El color de un píxel ya con la niebla y el grano del papel (RGBA, para la textura).</summary>
        public void Pixel(int index, out byte r, out byte g, out byte b)
        {
            float f = Fog[index], gr = grain[index];
            int k = index * 3;
            // papel con grano: rgba(120,90,50,a) sobre #d9c49a
            double pr = Paper.r + (120 - Paper.r) * gr, pg = Paper.g + (90 - Paper.g) * gr, pb = Paper.b + (50 - Paper.b) * gr;
            r = (byte)(Base[k] + (pr - Base[k]) * f);
            g = (byte)(Base[k + 1] + (pg - Base[k + 1]) * f);
            b = (byte)(Base[k + 2] + (pb - Base[k + 2]) * f);
        }

        // ---------------------------------------------------------------- cuentas de dibujo

        /// <summary>
        /// Carta pequeña de radio «radius» px: dónde cae (x, z) si la barca está en el centro y la carta gira con la
        /// cámara (az). Y hacia abajo, como el canvas.
        /// </summary>
        public static (double X, double Y) MiniPoint(double x, double z, double boatX, double boatZ, double az, double radius)
        {
            double s = radius * 2 / MiniSpan, c = Math.Cos(az), sn = Math.Sin(az), dx = x - boatX, dz = z - boatZ;
            return (radius + s * (c * dx - sn * dz), radius + s * (sn * dx + c * dz));
        }

        /// <summary>Lo pega al borde de la carta pequeña si cae fuera (deja «margin» px). out: si estaba fuera.</summary>
        public static (double X, double Y) ClampToEdge((double X, double Y) p, double radius, double margin, out bool outside)
        {
            double dx = p.X - radius, dy = p.Y - radius, d = Hypot(dx, dy), lim = radius - margin;
            outside = d > lim;
            return outside ? (radius + dx / d * lim, radius + dy / d * lim) : p;
        }

        /// <summary>El ángulo de la flecha de la barca en la carta pequeña (radianes, como cx.rotate).</summary>
        public static double MiniBoatAngle(double boatAng, double az)
        {
            double c = Math.Cos(az), sn = Math.Sin(az);
            return Math.Atan2(c * Math.Sin(boatAng) - sn * Math.Cos(boatAng), -(sn * Math.Sin(boatAng) + c * Math.Cos(boatAng)));
        }

        /// <summary>Dónde va la N en el borde de la carta pequeña (el norte es z negativa).</summary>
        public static (double X, double Y) MiniNorth(double az, double radius) =>
            (radius + Math.Sin(az) * (radius - 12), radius - Math.Cos(az) * (radius - 12));

        /// <summary>Carta grande de «size» px, norte arriba.</summary>
        public static (double X, double Y) FullPoint(double x, double z, double size)
        {
            double s = size / N;
            return ((x + WH + 0.5) * s, (z + WH + 0.5) * s);
        }

        public static (double X, double Z) FullToWorld(double px, double py, double size)
        {
            double s = size / N;
            return (px / s - WH - 0.5, py / s - WH - 0.5);
        }
    }
}
