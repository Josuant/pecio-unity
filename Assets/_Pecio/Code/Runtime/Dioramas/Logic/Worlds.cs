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

        public static Diorama Sea(double x, double z)
        {
            var d = new Diorama("Mar", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                    d.Ground[Diorama.At(i, j)] = SeaFloor(Diorama.Center(i), Diorama.Center(j));
            d.Fill(SeaLevel);
            return d;
        }

        /// <summary>El fondo del mar: dunas de arena y un islote que asoma.</summary>
        public static double SeaFloor(double x, double z)
        {
            double g = 0.42 + 0.1 * Math.Sin(x * 0.7 + 0.6) + 0.09 * Math.Sin(z * 0.9 - x * 0.3) + 0.05 * Math.Sin(x * 1.9 + z * 1.4);
            double r = Math.Sqrt((x + 3.6) * (x + 3.6) + (z - 3.4) * (z - 3.4));
            r *= 1 + 0.12 * Math.Sin(Math.Atan2(z - 3.4, x + 3.6) * 3 + 0.8);
            double k = Math.Max(0, 1 - r / 3.9);
            return g + 2.75 * k * k * (3 - 2 * k);
        }

        public static Diorama City(double x, double z, IReadOnlyList<Building> buildings)
        {
            var d = new Diorama("Ciudad", x, z);
            for (int j = 0; j < Diorama.N; j++)
                for (int i = 0; i < Diorama.N; i++)
                {
                    double lx = Diorama.Center(i), lz = Diorama.Center(j);
                    d.Ground[Diorama.At(i, j)] = Street(lx, lz);
                    foreach (var b in buildings)
                        if (Math.Abs(lx - b.X) < b.W / 2 && Math.Abs(lz - b.Z) < b.D / 2) d.Solid[Diorama.At(i, j)] = true;
                }
            for (int k = 0; k < Sewers.GetLength(0); k++)
            {
                int i = Math.Min(Diorama.Index(Sewers[k, 0]), Diorama.N - 2), j = Diorama.Index(Sewers[k, 1]);
                for (int dj = 0; dj < 2; dj++) for (int di = 0; di < 2; di++) d.Drain[Diorama.At(i + di, j + dj)] = SewerRate;
            }
            return d;
        }

        /// <summary>Lo que se bebe cada metro cuadrado de arena, en metros de agua.</summary>
        public const double SandCapacity = 0.36;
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
            return d;
        }

        /// <summary>
        /// El suelo del desierto: más bajo que las calles, para que la ciudad se vacíe en él por cualquier lado, con una
        /// hondonada en medio y las dunas en las esquinas, donde no cierran el paso.
        /// </summary>
        public static double Sand(double x, double z)
        {
            double Bump(double cx, double cz, double r, double h) => h * Math.Exp(-((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (r * r));
            return 0.6 + 0.025 * Math.Sin(x * 2.3 + z * 1.1) + 0.02 * Math.Sin(z * 2.9 - x * 0.8)
                - Bump(BasinX, BasinZ, 3.6, 0.42) + Bump(-6.4, 6.6, 2.6, 1.5) + Bump(6.6, 6.2, 2.9, 1.25) + Bump(6.9, -6.9, 1.9, 0.6) + Bump(-6.9, -6.6, 1.7, 0.45);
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
            double[] hs = { 2.3, 3.0, 2.6, 2.1, 2.7, 4.6, 2.2, 2.9, 2.4, 0, 2.7, 2.2, 2.0, 2.6, 2.1, 2.5 };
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
