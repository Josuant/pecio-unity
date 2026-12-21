// Pecio — la selva que pasa de una caja a otra. Cada celda tiene su verdor (Diorama.Plant, 0 a 1), que se extiende a las
// de al lado, también a las de la caja unida, tanto más deprisa cuanta más humedad haya. El agua honda lo ahoga, el
// fuego lo quema y deja ceniza, donde no brota nada durante un rato.
//
// En la ciudad las lianas trepan por las casas: las que las tienen se van curando y aguantan mejor el agua, pero arden:
// por ellas el fuego va de casa en casa, y de la ciudad a la selva y al revés. También atascan las alcantarillas
// (DioramaTable) y hacen brotar antes el oasis (Oasis).
using System;
using System.Collections.Generic;

namespace Pecio.Dioramas.Logic
{
    public sealed class Flora
    {
        /// <summary>Lo que crece por segundo con toda la humedad, y el verdor desde el que una celda contagia a la de al lado.</summary>
        public const double Grow = 0.4, Seed = 0.35;
        /// <summary>Con más agua que esta se ahoga, y a qué ritmo.</summary>
        public const double DrownDepth = 0.25, DrownRate = 0.12;
        /// <summary>Lo que tarda en quemarse una celda llena, en prender al lado de otra que arde y en irse la ceniza (s).</summary>
        public const double BurnTime = 8, CatchTime = 2.6, AshTime = 30;
        /// <summary>Agua que apaga las plantas, lo que tarda en secarse el suelo mojado y en curarse una casa (s).</summary>
        public const double WetDepth = 0.04, DryTime = 60, HealTime = 60;
        const double H = 0.1;

        readonly List<Diorama> boxes;
        readonly CityFire city;
        readonly Dictionary<Building, int[]> rings = new Dictionary<Building, int[]>();
        double left;

        public Flora(List<Diorama> boxes, CityFire city)
        {
            this.boxes = boxes; this.city = city;
            foreach (var b in city.Buildings) rings[b] = city.Ring(b);
        }

        /// <summary>Lo húmedo que está el suelo de una celda (0 a 1): lo suyo, lo mojado hace poco o la arena que ha bebido.</summary>
        public static double Moisture(Diorama b, int c) =>
            Math.Min(1, Math.Max(b.Moist[c], Math.Max(b.Damp[c], b.Capacity[c] > 0 ? 2.5 * b.Soaked[c] / b.Capacity[c] : 0)));

        /// <summary>El verdor medio de una caja (0 a 1), contando solo donde puede haberlo de primeras.</summary>
        public static double Cover(Diorama b)
        {
            double s = 0, n = 0;
            for (int c = 0; c < b.Plant.Length; c++) if (!b.Solid[c] && b.Moist[c] > 0) { s += b.Plant[c]; n++; }
            return n > 0 ? s / n : 0;
        }

        /// <summary>Cuántas celdas con plantas están ardiendo.</summary>
        public static int Burning(Diorama b) { int n = 0; foreach (double f in b.PlantFire) if (f > 0) n++; return n; }

        public void Step(double dt)
        {
            for (left += dt; left >= H; left -= H)
            {
                foreach (var b in boxes) Live(b);
                Houses();
            }
        }

        void Live(Diorama b)
        {
            const int N = Diorama.N;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int c = Diorama.At(i, j);
                    if (b.Solid[c]) continue;
                    double water = b.Water[c], p = b.Plant[c];
                    b.Damp[c] = water > 0.02 ? 1 : Math.Max(0, b.Damp[c] - H / DryTime);
                    b.Ash[c] = Math.Max(0, b.Ash[c] - H / AshTime);
                    double near = 0; int burning = 0;
                    Look(b, i - 1, j, ref near, ref burning); Look(b, i + 1, j, ref near, ref burning);
                    Look(b, i, j - 1, ref near, ref burning); Look(b, i, j + 1, ref near, ref burning);

                    if (b.PlantFire[c] > 0)
                    {
                        if (water > WetDepth) b.PlantFire[c] = Math.Max(0, b.PlantFire[c] - 2 * H);
                        else
                        {
                            b.PlantFire[c] = Math.Min(1, b.PlantFire[c] + H);
                            p = Math.Max(0, p - H / BurnTime);
                            if (p <= 0) { b.PlantFire[c] = 0; b.Ash[c] = 1; }
                        }
                        b.PlantHeat[c] = 0; b.Plant[c] = p;
                        continue;
                    }
                    double m = Moisture(b, c);
                    if (p > 0.2 && water <= WetDepth)
                    {
                        // lo húmedo tarda más en prender
                        b.PlantHeat[c] = burning > 0 ? b.PlantHeat[c] + H / CatchTime * burning * (1 - 0.35 * m) : Math.Max(0, b.PlantHeat[c] - H / 6);
                        if (b.PlantHeat[c] >= 1) { b.PlantFire[c] = 0.1; continue; }
                    }
                    else b.PlantHeat[c] = 0;

                    if (water > DrownDepth) p -= H * DrownRate;
                    else if (Math.Max(p, near) > Seed && b.Ash[c] <= 0) p += H * Grow * m;
                    b.Plant[c] = Math.Max(0, Math.Min(1, p));
                }
        }

        static void Look(Diorama b, int i, int j, ref double near, ref int burning)
        {
            if (!b.Neighbour(i, j, out var o, out int c) || o.Solid[c]) return;
            near = Math.Max(near, o.Plant[c]);
            if (o.PlantFire[c] > 0.3) burning++;
        }

        void Houses()
        {
            var box = city.Box;
            foreach (var b in city.Buildings)
            {
                var ring = rings[b];
                double green = 0; int burning = 0;
                foreach (int c in ring)
                {
                    green += box.Plant[c];
                    if (box.PlantFire[c] > 0.3) burning++;
                    else if (b.Fire > 0.5 && box.Plant[c] > 0.2 && box.Water[c] <= WetDepth)
                    {
                        box.PlantHeat[c] += H / CatchTime * b.Fire * 0.7;
                        if (box.PlantHeat[c] >= 1) box.PlantFire[c] = 0.1;
                    }
                }
                b.Vines = ring.Length > 0 ? green / ring.Length : 0;
                if (burning > 0) city.Scorch(b, H * 0.6 * Math.Min(1, 3.0 * burning / ring.Length));
                if (b.Vines < 0.4 || b.Fire > 0 || b.Lost) continue;
                b.Burn = Math.Max(0, b.Burn - H / HealTime * b.Vines);
                if (b.Depth <= CityFire.FloodDepth) b.Flood = Math.Max(0, b.Flood - H / HealTime * b.Vines);
            }
        }
    }
}
