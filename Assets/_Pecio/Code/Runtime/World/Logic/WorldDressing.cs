// Pecio — lo que viste el mundo más allá del prototipo, para el ambiente de las referencias (anime pintado: canales
// turquesa, árboles rosas y ocres, islotes de roca que flotan, ruinas hundidas cubiertas de verde, koi, nubes color
// melocotón). Sin Unity: dónde va cada pieza (por el relieve, con su propio azar y siempre igual), cómo derivan las nubes
// y cómo nadan las tortugas y los koi de paso. No toca la partida: no estorba a la barca ni al buzo, solo se ve.
using System;
using System.Collections.Generic;

namespace Pecio.World.Logic
{
    /// <summary>Una pieza del decorado nuevo: qué modelo, dónde (prototipo; y es la base), giro, lo que mide y si flota.</summary>
    public struct Dressing
    {
        public string Model;
        public double X, Y, Z, Yaw, Size;
        /// <summary>El tamaño es el alto (árboles, kelp) o el lado más largo (ruinas, corales, islotes).</summary>
        public bool ByHeight;
    }

    public static class WorldDressing
    {
        public static readonly string[] Trees = { "CerezoRosa", "ArceNaranja", "CopaDorada" };
        public static readonly string[] Corals = { "CoralRojo", "CoralCerebro", "AbanicoMar" };
        public static readonly string[] Ruins = { "ColumnaRota", "ArcoCaido", "Escalinata", "MuroVentana", "CabezaEstatua" };
        public const string Kelp = "Kelp", FloatingRock = "RocaArbol";

        const double Step = 3.2;

        /// <summary>Lejos del puerto, del Pozo Azul, del Coloso y del pecio: ahí manda el prototipo.</summary>
        public static bool Free(double x, double z)
        {
            static bool Near((double X, double Z) c, double x, double z, double r) => (x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) < r * r;
            return !Near(Geography.PortCenter, x, z, 16) && !Near((Geography.Hole.X, Geography.Hole.Z), x, z, 15)
                && !Near((Geography.Statue.X, Geography.Statue.Z), x, z, 10) && !Near((Geography.Wreck.X, Geography.Wreck.Z), x, z, 7)
                && !Near((Geography.Start.X, Geography.Start.Z), x, z, 6) && Math.Abs(x) < Geography.Edge - 4 && Math.Abs(z) < Geography.Edge - 4;
        }

        static double R(int i, int j, int k) => Geography.Hash2((int)(Geography.Hash2(i + 911, j - 377) * 1e9) + k * 7919, k * 104729 + 31);

        /// <summary>Todas las piezas del mundo, siempre las mismas.</summary>
        public static List<Dressing> Build()
        {
            var list = new List<Dressing>();
            int n = (int)(Geography.Edge / Step);
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    double x = i * Step + (R(i, j, 1) - 0.5) * Step * 0.8, z = j * Step + (R(i, j, 2) - 0.5) * Step * 0.8;
                    if (!Free(x, z)) continue;
                    double h = Seabed.HeightAt(x, z), roll = R(i, j, 3), yaw = R(i, j, 4) * Math.PI * 2, s = R(i, j, 5);
                    bool ruinsIsle = Math.Abs(x - Geography.Ruins.X) < 18 && Math.Abs(z - Geography.Ruins.Z) < 18;
                    if (h > 0.6)
                    {
                        if (roll < 0.4) list.Add(new Dressing { Model = Trees[(int)(R(i, j, 6) * Trees.Length)], X = x, Y = h - 0.1, Z = z, Yaw = yaw, Size = 2.6 + s * 2.2, ByHeight = true });
                    }
                    else if (h > -2.5 && roll < 0.13)
                    {
                        // en lo somero, árboles que salen del agua y abren la copa por encima del diorama
                        list.Add(new Dressing { Model = Trees[(int)(R(i, j, 6) * Trees.Length)], X = x, Y = h - 0.1, Z = z, Yaw = yaw, Size = -h + 3 + s * 2.5, ByHeight = true });
                    }
                    else if (h < -1.5 && h > -13 && roll < (ruinsIsle ? 0.35 : 0.03))
                    {
                        string m = Ruins[(int)(R(i, j, 6) * (Ruins.Length - (ruinsIsle ? 0 : 1)))]; // la cabeza, solo en la isla
                        list.Add(new Dressing { Model = m, X = x, Y = h - 0.15, Z = z, Yaw = yaw, Size = m == "CabezaEstatua" ? 5.5 : 3 + s * 2.5 });
                    }
                    else if (h < -0.8 && h > -9 && roll < 0.42)
                        list.Add(new Dressing { Model = Corals[(int)(R(i, j, 6) * Corals.Length)], X = x, Y = h - 0.05, Z = z, Yaw = yaw, Size = 1.0 + s * 1.2 });
                    else if (h < -2 && h > -11 && roll < 0.5)
                    {
                        double top = Math.Min(-h - 0.6, 2 + s * 3); // la punta, por debajo del agua
                        if (top > 1.2) list.Add(new Dressing { Model = Kelp, X = x, Y = h - 0.05, Z = z, Yaw = yaw, Size = top, ByHeight = true });
                    }
                }
            // islotes de roca con árboles que flotan por encima del diorama (las referencias), sobre lo poco hondo
            int found = 0;
            for (int k = 0; k < 400 && found < 12; k++)
            {
                double x = (R(k, 3, 9) * 2 - 1) * (Geography.Edge - 10), z = (R(k, 5, 9) * 2 - 1) * (Geography.Edge - 10);
                double h = Seabed.HeightAt(x, z);
                if (!Free(x, z) || h > 0.3 || h < -4) continue;
                bool far = true;
                foreach (var d in list) if (d.Model == FloatingRock && (d.X - x) * (d.X - x) + (d.Z - z) * (d.Z - z) < 30 * 30) far = false;
                if (!far) continue;
                list.Add(new Dressing { Model = FloatingRock, X = x, Y = 1.8 + R(k, 7, 9) * 1.4, Z = z, Yaw = R(k, 8, 9) * Math.PI * 2, Size = 3 + R(k, 9, 9) * 2 });
                found++;
            }
            return list;
        }
    }

    /// <summary>Nubes que derivan con el viento por encima del diorama: un mosaico que se repite, así nunca se acaban.</summary>
    public static class CloudField
    {
        public const int Count = 9;
        public const double Tile = 52, WindX = 0.45, WindZ = 0.18;

        /// <summary>Centro (prototipo), alto y tamaño de la nube i en el instante t, la copia más cerca de (cx, cz).</summary>
        public static (double X, double Y, double Z, double Size, int Shape) Pose(int i, double t, double cx, double cz)
        {
            double bx = Geography.Hash2(i * 17 + 3, 41) * Tile + t * WindX, bz = Geography.Hash2(i * 23 + 5, 97) * Tile + t * WindZ;
            return (Wrap(bx, cx), 5.2 + Geography.Hash2(i, 7) * 2, Wrap(bz, cz), 1.6 + Geography.Hash2(i, 11) * 1.8, i % 5);
        }

        static double Wrap(double v, double c) => c + (((v - c) % Tile + Tile * 1.5) % Tile) - Tile / 2;
    }

    /// <summary>Tortugas y koi de paso: cada uno da vueltas despacio alrededor de su sitio, a media agua.</summary>
    public static class AmbientLife
    {
        public static readonly (string Model, double X, double Z, double R, double Speed, double Depth, double Size)[] Swimmers =
        {
            ("Tortuga", -20, 30, 7, 0.09, 2.6, 1.1), ("Tortuga", 30, -10, 9, -0.07, 3.4, 1.3), ("Tortuga", -60, -5, 8, 0.08, 3.0, 1.0),
            ("Tortuga", 62, 30, 6, -0.1, 2.4, 1.0), ("Tortuga", 12, 45, 10, 0.06, 3.2, 1.2),
            ("KoiKohaku", -30, 5, 5, 0.15, 1.8, 1.4), ("KoiAsagi", -27, 8, 4, -0.18, 2.2, 1.2), ("KoiKohaku", 35, 20, 6, 0.13, 2.0, 1.3),
            ("KoiAsagi", 50, -50, 7, -0.12, 4.5, 3.2), ("KoiKohaku", -55, 60, 8, 0.1, 5.0, 3.6), // los grandes, en lo hondo
        };

        /// <summary>¿Hay agua de sobra para nadar ahí? (si la vuelta pasa por lo somero, se esconde un rato).</summary>
        public static bool Swims(CreaturePose p) => Seabed.HeightAt(p.X, p.Z) < -1.2;

        public static CreaturePose Pose(int i, double t)
        {
            var s = Swimmers[i];
            double a = t * s.Speed + i * 1.7, tx = -Math.Sin(a) * s.Speed, tz = Math.Cos(a) * s.Speed * 0.8;
            double x = s.X + Math.Cos(a) * s.R, z = s.Z + Math.Sin(a) * s.R * 0.8;
            double floor = Seabed.HeightAt(x, z);
            return new CreaturePose
            {
                X = x, Z = z, Yaw = Math.Atan2(-tz, tx),
                Y = Math.Min(-0.5, Math.Max(floor + 0.6, -s.Depth) + Math.Sin(t * 0.5 + i) * 0.2),
            };
        }
    }
}
