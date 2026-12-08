// Pecio — lo que estorba del decorado nuevo: los troncos de los árboles que salen del mar y las ruinas grandes. Sin
// Unity. Cada pieza de WorldDressing que estorba deja una «cápsula» en planta (un tramo con radio: un círculo para un
// tronco o una torre, alargada para la columnata y el templo) y la altura a la que llega. La barca choca con lo que
// asoma del agua; el buzo, con todo lo que pisa el fondo. Los tesoros no caen dentro (TreasureField.ValidSpot).
// Las medidas salen de los modelos (fracciones del tamaño de la pieza).
using System;
using System.Collections.Generic;

namespace Pecio.World.Logic
{
    /// <summary>Un estorbo en planta: el tramo (X, Z) ± (Ax, Az) · Half con radio R, que llega hasta la altura Top.</summary>
    public struct Obstacle
    {
        public string Model;
        public double X, Z, Ax, Az, Half, R, Top;

        /// <summary>Distancia en planta de (x, z) al tramo, y el punto del tramo más cercano.</summary>
        public double Distance(double x, double z, out double px, out double pz)
        {
            double t = Half <= 0 ? 0 : Math.Max(-Half, Math.Min(Half, (x - X) * Ax + (z - Z) * Az));
            px = X + Ax * t; pz = Z + Az * t;
            return Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz));
        }
    }

    public static class Obstacles
    {
        /// <summary>Por modelo: radio, medio largo y alto, como fracción del tamaño de la pieza (0 de largo: redondo).</summary>
        static readonly Dictionary<string, (double R, double Half, double Top)> Shapes = new Dictionary<string, (double, double, double)>
        {
            // árboles (el tamaño es el alto): solo el tronco; la copa no estorba
            ["CerezoReal"] = (0.06, 0, 1), ["ArceReal"] = (0.05, 0, 1), ["DoradoReal"] = (0.05, 0, 1),
            ["Manglar"] = (0.17, 0, 1), // las raíces abren mucho
            // ruinas (el tamaño es el lado más largo)
            ["ColumnaGrande"] = (0.12, 0, 1), ["Torre"] = (0.24, 0, 1),
            ["Columnata"] = (0.17, 0.33, 0.87), ["Templo"] = (0.19, 0.31, 0.94),
        };

        /// <summary>Lo que asoma por encima de esto estorba a la barca (su quilla).</summary>
        public const double BoatDraft = -0.35;

        /// <summary>
        /// Apagado, nada estorba: el mundo del prototipo tal cual, para las pruebas que repiten sus recorridos grabados.
        /// </summary>
        public static bool Enabled = true;

        const double Cell = 12;
        static List<Obstacle> all;
        static Dictionary<long, List<int>> grid;

        /// <summary>Todos los estorbos del mundo, siempre los mismos.</summary>
        public static IReadOnlyList<Obstacle> All { get { Ensure(); return all; } }

        /// <summary>El estorbo de una pieza del decorado, si estorba.</summary>
        public static bool TryMake(Dressing d, out Obstacle o)
        {
            o = default;
            if (d.Model == null || !Shapes.TryGetValue(d.Model, out var s)) return false;
            // el lado largo del modelo es su eje Z de Unity; girado «Yaw» y con la z del prototipo al revés
            o = new Obstacle
            {
                Model = d.Model, X = d.X, Z = d.Z, Ax = Math.Sin(d.Yaw), Az = -Math.Cos(d.Yaw),
                Half = s.Half * d.Size, R = s.R * d.Size, Top = d.Y + s.Top * d.Size,
            };
            return true;
        }

        static void Ensure()
        {
            if (all != null) return;
            var list = new List<Obstacle>();
            var g = new Dictionary<long, List<int>>();
            foreach (var d in WorldDressing.Build())
            {
                if (!TryMake(d, out var o)) continue;
                int idx = list.Count; list.Add(o);
                double reach = o.Half + o.R + 2.5; // con el margen de quien pregunta (barca, buzo, tesoro)
                for (int i = Key1(o.X - reach); i <= Key1(o.X + reach); i++)
                    for (int j = Key1(o.Z - reach); j <= Key1(o.Z + reach); j++)
                    {
                        long k = Key(i, j);
                        if (!g.TryGetValue(k, out var cell)) g[k] = cell = new List<int>();
                        cell.Add(idx);
                    }
            }
            grid = g; all = list;
        }

        static int Key1(double v) => (int)Math.Floor(v / Cell);
        static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        /// <summary>
        /// Cuánto se mete un círculo de radio «radius» en (x, z) dentro del estorbo que más lo pisa (0 o menos: libre).
        /// Solo cuentan los que llegan por encima de «above» (la barca pasa sobre lo hundido).
        /// </summary>
        public static double Depth(double x, double z, double radius, double above = double.NegativeInfinity)
        {
            if (!Enabled) return 0;
            Ensure();
            double worst = 0;
            if (!grid.TryGetValue(Key(Key1(x), Key1(z)), out var cell)) return 0;
            foreach (int idx in cell)
            {
                var o = all[idx];
                if (o.Top <= above) continue;
                double pen = o.R + radius - o.Distance(x, z, out _, out _);
                if (pen > worst) worst = pen;
            }
            return worst;
        }

        /// <summary>¿Pisa algún estorbo un círculo de radio «radius» en (x, z)?</summary>
        public static bool Blocks(double x, double z, double radius, double above = double.NegativeInfinity) => Depth(x, z, radius, above) > 0;

        /// <summary>
        /// Saca (x, z) de los estorbos que pisa, empujándolo hacia fuera (así quien anda resbala alrededor). Devuelve
        /// true si tocó alguno.
        /// </summary>
        public static bool PushOut(ref double x, ref double z, double radius, double above = double.NegativeInfinity)
        {
            if (!Enabled) return false;
            Ensure();
            bool touched = false;
            for (int pass = 0; pass < 3; pass++)
            {
                if (!grid.TryGetValue(Key(Key1(x), Key1(z)), out var cell)) break;
                bool moved = false;
                foreach (int idx in cell)
                {
                    var o = all[idx];
                    if (o.Top <= above) continue;
                    double d = o.Distance(x, z, out double px, out double pz), pen = o.R + radius - d;
                    if (pen <= 0) continue;
                    double nx = x - px, nz = z - pz;
                    if (d < 1e-6) { nx = -o.Az; nz = o.Ax; d = 1; } // justo en el eje: hacia un lado
                    x += nx / d * pen; z += nz / d * pen;
                    moved = touched = true;
                }
                if (!moved) break;
            }
            return touched;
        }
    }
}
