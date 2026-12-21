// Pecio — los mundos del prototipo: el mar, la ciudad y el desierto. Aquí se levanta el terreno de cada caja y se dice
// dónde va cada casa; lo que arde y lo que se inunda lo lleva CityFire.
//
// La ciudad tiene dos barrios: el alto (al fondo, z > TerraceZ), donde empieza el fuego, y el bajo, delante. Los une la
// escalera de la avenida. De ahí sale el dilema: para que el agua llegue arriba desde el barrio bajo hay que inundarlo;
// por el lado alto llega enseguida, y luego cae al de abajo.
using System;
using System.Collections.Generic;

namespace Pecio.Dioramas.Logic
{
    public static class Worlds
    {
        public const double SeaLevel = 2.4, LowStreet = 0.75, HighStreet = 1.55, TerraceZ = 0.6, AvenueHalf = 1.0;
        /// <summary>Lo que se llevan las alcantarillas del barrio bajo, en m/s por celda.</summary>
        public const double SewerRate = 0.15;
        /// <summary>Dónde están las alcantarillas (x, z): cada una ocupa dos por dos celdas.</summary>
        public static readonly double[,] Sewers = { { -0.17, -3.0 }, { -0.17, -6.9 }, { -7.5, -4.0 }, { 7.17, -4.0 } };

        /// <summary>El centro de la plaza (el hueco de la fila de detrás del barrio bajo).</summary>
        public const double PlazaX = -2.6, PlazaZ = -2.1;

        /// <summary>Dónde empieza cada caja en la mesa: mar, ciudad, desierto y selva. Dejan libre el hueco de detrás de la ciudad.</summary>
        public static readonly double[,] Start = { { -21, -3.5 }, { 0, 0 }, { 21, 3.5 }, { -21, 20 } };

        public static Diorama Sea(double x, double z)
        {
            var d = new Diorama("Mar", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                {
                    double lx = Diorama.Center(i), lz = Diorama.Center(j);
                    d.Ground[Diorama.At(i, j)] = SeaFloor(lx, lz);
                    d.Below[Diorama.At(i, j)] = SeaBelow(lx, lz);
                }
            d.Fill(SeaLevel);
            for (int c = 0; c < d.Water.Length; c++) if (d.Water[c] <= 0) d.Moist[c] = 0.7; // el islote
            return d;
        }

        /// <summary>El fondo del mar: dunas de arena y un islote que asoma.</summary>
        public static double SeaFloor(double x, double z)
        {
            double g = 0.42 + 0.1 * Math.Sin(x * 0.7 + 0.6) + 0.09 * Math.Sin(z * 0.9 - x * 0.3) + 0.05 * Math.Sin(x * 1.9 + z * 1.4);
            double k = Math.Max(0, 1 - Islet(x, z) / 3.9);
            return g + 2.75 * k * k * (3 - 2 * k);
        }

        static double Islet(double x, double z)
        {
            double r = Math.Sqrt((x + 3.6) * (x + 3.6) + (z - 3.4) * (z - 3.4));
            return r * (1 + 0.12 * Math.Sin(Math.Atan2(z - 3.4, x + 3.6) * 3 + 0.8));
        }

        /// <summary>Lo hondo del mar por debajo de ese suelo: el islote es la punta de un monte (Diorama.Below).</summary>
        public static double SeaBelow(double x, double z)
        {
            double k = Math.Max(0, Math.Min(1, (Islet(x, z) - 1.7) / 3.6));
            return k * k * (3 - 2 * k) * (5.1 + 0.4 * Math.Sin(x * 0.8 + 1) * Math.Cos(z * 0.7) + 0.2 * Math.Sin(x * 2.1 - z * 1.7));
        }

        /// <summary>El fondo del mar que se ve.</summary>
        public static double SeaBottom(double x, double z) => SeaFloor(x, z) - SeaBelow(x, z);

        public static Diorama City(double x, double z, IReadOnlyList<Building> buildings)
        {
            var d = new Diorama("Ciudad", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                {
                    double lx = Diorama.Center(i), lz = Diorama.Center(j);
                    d.Ground[Diorama.At(i, j)] = Street(lx, lz);
                    d.Moist[Diorama.At(i, j)] = 0.22; // entre las losas brota, pero despacio
                    foreach (var b in buildings)
                        if (Math.Abs(lx - b.X) < b.W / 2 && Math.Abs(lz - b.Z) < b.D / 2) d.Solid[Diorama.At(i, j)] = true;
                }
            for (int k = 0; k < Sewers.GetLength(0); k++)
            {
                int i = Math.Min(Diorama.Index(Sewers[k, 0]), Diorama.N - 2), j = Diorama.Index(Sewers[k, 1]);
                for (int dj = 0; dj < 2; dj++) for (int di = 0; di < 2; di++) d.Drain[Diorama.At(i + di, j + dj)] = SewerRate;
            }
            // la alcantarilla, la bodega y los pozos, que suben hasta la calle
            d.Cave = new Cave(-0.95, new[] { Cave.Mouth, -0.95, 13 }, new[] { -2.1, -0.5, 5 }, new[] { -0.95, 99, 1.5 });
            return d;
        }

        /// <summary>Lo que se bebe cada metro cuadrado de arena, en metros de agua.</summary>
        public const double SandCapacity = 0.36;
        /// <summary>El suelo de la caverna de debajo del desierto.</summary>
        public const double CavernFloor = -5.9;
        /// <summary>El centro de la hondonada del desierto, donde queda la charca del oasis.</summary>
        public const double BasinX = 0.6, BasinZ = -1.2;

        public static Diorama Desert(double x, double z)
        {
            var d = new Diorama("Desierto", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                {
                    int c = Diorama.At(i, j);
                    d.Ground[c] = Sand(Diorama.Center(i), Diorama.Center(j));
                    d.Capacity[c] = SandCapacity;
                }
            // la caverna, con un poco de agua, y la arena de encima, que deja menos sitio
            d.Cave = new Cave(-4.9, new[] { CavernFloor, -4.9, 26 }, new[] { -4.9, 99, 9 }) { Volume = 3, WickFrom = new double[Diorama.N * Diorama.N] };
            // la humedad sube primero a la hondonada y luego al llano; a las dunas no llega
            for (int c = 0; c < d.Ground.Length; c++)
            {
                double rise = (d.Ground[c] - 0.18) / 0.42;
                d.Cave.WickFrom[c] = rise > 1.2 ? 1e9 : CavernFloor + 0.3 + 0.5 * Math.Max(0, rise);
            }
            return d;
        }

        /// <summary>
        /// El suelo del desierto: más bajo que las calles, para que la ciudad se vacíe en él por cualquier lado, con una
        /// hondonada en medio; el farallón y las dunas, en las esquinas, donde no cierran el paso.
        /// </summary>
        public static double Sand(double x, double z)
        {
            double Bump(double cx, double cz, double r, double h) => h * Math.Exp(-((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (r * r));
            return 0.6 + 0.025 * Math.Sin(x * 2.3 + z * 1.1) + 0.02 * Math.Sin(z * 2.9 - x * 0.8)
                - Bump(BasinX, BasinZ, 3.6, 0.42) + Mesa(x, z) + Bump(6.8, 6.6, 2.7, 2.6) + Bump(6.9, -6.9, 1.9, 0.6) + Bump(-6.9, -6.6, 1.7, 0.45);
        }

        /// <summary>El farallón de roca de la esquina del desierto, en dos escalones.</summary>
        public static double Mesa(double x, double z)
        {
            double a = Math.Atan2(z - 6.9, x + 6.7), r = Math.Sqrt((x + 6.7) * (x + 6.7) + (z - 6.9) * (z - 6.9)) * (1 + 0.1 * Math.Sin(a * 5) + 0.06 * Math.Sin(a * 9 + 1));
            double Step(double from, double to) { double k = Math.Max(0, Math.Min(1, (to - r) / (to - from))); return k * k * (3 - 2 * k); }
            return 2.6 * Step(2.5, 3.2) + 2.9 * Step(1.5, 2.0) + 0.5 * Step(0, 1.4);
        }

        /// <summary>El centro del cenote de la selva y el de su pirámide, y lo que mide de lado la pirámide.</summary>
        public const double CenoteX = -3.4, CenoteZ = -2.6, TempleX = 3.8, TempleZ = 3.9, TempleSize = 6.2;

        public static Diorama Jungle(double x, double z)
        {
            var d = new Diorama("Selva", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                {
                    int c = Diorama.At(i, j);
                    double lx = Diorama.Center(i), lz = Diorama.Center(j);
                    d.Ground[c] = Loam(lx, lz);
                    d.Solid[c] = Math.Abs(lx - TempleX) < TempleSize / 2 && Math.Abs(lz - TempleZ) < TempleSize / 2;
                    if (d.Solid[c]) continue;
                    d.Water[c] = Math.Max(0, 0.95 - d.Ground[c]);
                    if (d.Water[c] > 0) continue;
                    d.Moist[c] = 1; d.Plant[c] = 1;
                }
            // la cueva del cenote, con el agua por debajo de las galerías, y las grietas hasta arriba
            d.Cave = new Cave(-1.2, new[] { CaveFloor, -1.2, 12 }, new[] { -1.2, 99, 1.5 }) { Volume = 20 };
            return d;
        }

        /// <summary>El suelo de la cueva de debajo de la selva.</summary>
        public const double CaveFloor = -5.5;

        /// <summary>El suelo de la selva: más alto que el barrio bajo, así que su cenote no se derrama, y por debajo del mar.</summary>
        public static double Loam(double x, double z)
        {
            double r = Math.Sqrt((x - CenoteX) * (x - CenoteX) + (z - CenoteZ) * (z - CenoteZ));
            r *= 1 + 0.08 * Math.Sin(Math.Atan2(z - CenoteZ, x - CenoteX) * 4 + 1);
            double k = Math.Max(0, Math.Min(1, (r - 1.7) / 0.5));
            double far = Math.Exp(-((x + 6.8) * (x + 6.8) + (z - 6.8) * (z - 6.8)) / 9);
            double g = 1.28 + 0.07 * Math.Sin(x * 1.1 + 0.4) + 0.06 * Math.Sin(z * 1.3 - x * 0.5) + 1.7 * far;
            return 0.1 + (g - 0.1) * k * k * (3 - 2 * k);
        }

        /// <summary>El suelo de la ciudad: dos terrazas y la escalera de la avenida.</summary>
        public static double Street(double x, double z)
        {
            if (Math.Abs(x) >= AvenueHalf) return z > TerraceZ ? HighStreet : LowStreet;
            // ocho peldaños de una celda, desde TerraceZ hacia delante
            double k = (z - (TerraceZ - 8 * Diorama.Cell)) / (8 * Diorama.Cell);
            k = Math.Max(0, Math.Min(1, Math.Ceiling(k * 8 - 1e-6) / 8));
            return LowStreet + (HighStreet - LowStreet) * k;
        }

        /// <summary>Las casas: cuatro columnas a los lados de la avenida, dos filas por barrio, y una plaza en vez de una.</summary>
        public static List<Building> Houses()
        {
            var list = new List<Building>();
            double[] xs = { -5.7, -2.6, 2.6, 5.7 }, zs = { 6.0, 2.7, -2.1, -5.6 };
            double[] hs = { 4.4, 5.6, 5.2, 4.1, 3.7, 5.4, 3.2, 4.6, 3.2, 0, 3.9, 2.9, 2.2, 3.1, 2.3, 3.2 };
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                {
                    int n = r * 4 + c;
                    if (hs[n] <= 0) continue; // la plaza
                    list.Add(new Building(xs[c], zs[r], c % 3 == 0 ? 2.3 : 2.0, r % 2 == 0 ? 2.3 : 2.0, hs[n],
                        zs[r] > TerraceZ ? HighStreet : LowStreet, n == 5));
                }
            return list;
        }
    }
}
