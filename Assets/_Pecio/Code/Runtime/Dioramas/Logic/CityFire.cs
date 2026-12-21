// Pecio — el incendio de la ciudad. Cada casa puede arder, quemarse, contagiar a las de cerca e inundarse. El agua que
// moja su pie la apaga; si la cubre demasiado y mucho rato, la estropea igual que el fuego. La partida acaba cuando ya
// no queda nada que arda ni casa con el agua al cuello.
using System;
using System.Collections.Generic;

namespace Pecio.Dioramas.Logic
{
    public sealed class Building
    {
        public readonly double X, Z, W, D, H, Base;
        public readonly bool Tower;
        /// <summary>Fuerza del fuego, lo quemada que está y lo estropeada por el agua (0 a 1), y el agua a su pie.</summary>
        public double Fire, Burn, Flood, Depth;
        /// <summary>Lo cubierta de lianas que está (0 a 1; lo lleva Flora).</summary>
        public double Vines;
        /// <summary>El calor que le llega de las vecinas: con 1, prende.</summary>
        public double Heat;
        public bool Lost => Burn >= 1 || Flood >= 1;

        public Building(double x, double z, double w, double d, double h, double ground, bool tower)
        { X = x; Z = z; W = w; D = d; H = h; Base = ground; Tower = tower; }
    }

    public enum CityState { Burning, Saved, Ruined }

    public sealed class CityFire
    {
        public const double Grow = 0.09, BurnRate = 1 / 75.0, HeatRate = 1 / 20.0, Reach = 4.5;
        /// <summary>Desde qué agua se apaga el fuego y a qué ritmo; desde cuál se inunda la casa y en cuánto se pierde.</summary>
        public const double WetDepth = 0.05, Douse = 0.45, FloodDepth = 0.85, FloodRate = 1 / 22.0;
        /// <summary>Cuánto tiene que durar la calma para darla por buena.</summary>
        public const double CalmTime = 2.5;

        public readonly Diorama Box;
        public readonly List<Building> Buildings;
        public CityState State { get; private set; } = CityState.Burning;
        public double Time { get; private set; }

        public event Action<Building> Ignited, Doused, Collapsed;
        double calm;

        public CityFire(Diorama box, List<Building> buildings) { Box = box; Buildings = buildings; }

        public void Ignite(int n, double fire = 0.35) { Buildings[n].Fire = fire; Ignited?.Invoke(Buildings[n]); }

        public int Burning { get { int n = 0; foreach (var b in Buildings) if (b.Fire > 0) n++; return n; } }
        public int Flooding { get { int n = 0; foreach (var b in Buildings) if (!b.Lost && b.Depth > FloodDepth) n++; return n; } }
        public int Standing { get { int n = 0; foreach (var b in Buildings) if (!b.Lost) n++; return n; } }

        public void Step(double dt)
        {
            Time += dt;
            foreach (var b in Buildings)
            {
                b.Depth = DepthAround(b);
                bool wasLost = b.Lost;
                if (b.Fire > 0)
                {
                    if (b.Depth > WetDepth) b.Fire -= dt * Douse * Math.Min(1.5, 0.4 + b.Depth * 2);
                    else if (!b.Lost) b.Fire = Math.Min(1, b.Fire + dt * Grow);
                    else b.Fire -= dt * 0.12; // ya no queda qué quemar
                    if (!b.Lost) b.Burn = Math.Min(1, b.Burn + dt * BurnRate * Math.Max(0, b.Fire));
                    if (b.Fire <= 0) { b.Fire = 0; b.Heat = 0; Doused?.Invoke(b); }
                }
                if (b.Depth > FloodDepth) b.Flood = Math.Min(1, b.Flood + dt * FloodRate * (1 - 0.6 * b.Vines));
                if (b.Lost && !wasLost) Collapsed?.Invoke(b);
            }
            foreach (var a in Buildings)
            {
                if (a.Fire < 0.6) continue;
                foreach (var b in Buildings)
                {
                    if (b.Fire > 0 || b.Lost || b.Depth > WetDepth) continue;
                    double near = 1 - Gap(a, b) / Reach; // al otro lado de la avenida llega mucho menos calor
                    if (near <= 0) continue;
                    b.Heat += dt * HeatRate * a.Fire * near;
                    if (b.Heat < 1) continue;
                    b.Fire = 0.2; Ignited?.Invoke(b);
                }
            }
            calm = Burning == 0 && Flooding == 0 ? calm + dt : 0;
            if (State == CityState.Burning && calm >= CalmTime) State = Standing > 0 ? CityState.Saved : CityState.Ruined;
        }

        public static double Gap(Building a, Building b)
        {
            double dx = Math.Max(0, Math.Abs(a.X - b.X) - (a.W + b.W) / 2), dz = Math.Max(0, Math.Abs(a.Z - b.Z) - (a.D + b.D) / 2);
            return Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>El calor de las lianas que arden a su pie.</summary>
        public void Scorch(Building b, double heat)
        {
            if (b.Fire > 0 || b.Lost || b.Depth > WetDepth) return;
            b.Heat += heat;
            if (b.Heat < 1) return;
            b.Fire = 0.2; Ignited?.Invoke(b);
        }

        /// <summary>El agua media en la fila de celdas que rodea la casa.</summary>
        double DepthAround(Building b)
        {
            if (!rings.TryGetValue(b, out var ring)) rings[b] = ring = Ring(b);
            double s = 0;
            foreach (int c in ring) s += Box.Water[c];
            return ring.Length > 0 ? s / ring.Length : 0;
        }

        readonly Dictionary<Building, int[]> rings = new Dictionary<Building, int[]>();

        /// <summary>Las celdas de calle que rodean la casa.</summary>
        internal int[] Ring(Building b)
        {
            const double m = Diorama.Cell;
            int i0 = Diorama.Index(b.X - b.W / 2 - m), i1 = Diorama.Index(b.X + b.W / 2 + m), j0 = Diorama.Index(b.Z - b.D / 2 - m), j1 = Diorama.Index(b.Z + b.D / 2 + m);
            var ring = new List<int>();
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int c = Diorama.At(i, j);
                    if (!Box.Solid[c]) ring.Add(c);
                }
            return ring.ToArray();
        }
    }
}
