// Pecio — el decorado del mundo sin Unity (world.js: buildScatter y buildDecor). Los corales, rocas, hierbas y tubos
// del fondo repartidos por todo el mapa, y los decorados fijos: Puerto Albor (muelle, casas, el puesto de la Lonja,
// gente, palmeras y la torre del faro), las palmeras de las otras islas, la Isla de las Columnas, el Coloso Dormido,
// el pecio de La Garza de Plata y sus monedas. Mismas piezas, medidas, colores y azar (semilla 12345, en el mismo
// orden que el prototipo) que world.js. Coordenadas del prototipo; la vista las pasa a Unity.
using System;
using System.Collections.Generic;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    public static class WorldDecor
    {
        public const int Seed = 12345;

        /// <summary>Una pieza del fondo: dónde, giro, escala y cuál de los colores de su tipo.</summary>
        public struct Instance
        {
            public double X, Y, Z, RotY, S, RotX, RotZ, ScaleY;
            public int ColorIndex;
            /// <summary>La matriz de la instancia (InstancedMesh.setMatrixAt).</summary>
            public Mat Matrix => Mat.Compose(X, Y, Z, RotX, RotY, RotZ, S, S * ScaleY, S);
        }

        public sealed class ScatterKind
        {
            public string Name;
            public Geo Geo;
            public string[] Colors;
            public bool Sway, Glow, CastShadow = true, DoubleSided;
            public readonly List<Instance> Items = new List<Instance>();
        }

        public sealed class Result
        {
            public ScatterKind[] Scatter;
            public Merged Port, Ruins, Statue, Wreck, Coins;
        }

        public static Result Build()
        {
            var rnd = new ProtoRandom(Seed);
            var r = new Result { Scatter = Scatter(rnd) };
            BuildDecor(rnd, r);
            return r;
        }

        // ------------------------------------------------------------------ el fondo (buildScatter)

        static Geo BrainGeo() => Shapes.Icosahedron(0.5, 2).Jitter(0.35, 3).Scale(1, 0.7, 1).Translate(0, 0.18, 0).White();

        static Geo FromMerged(Merged m)
        {
            var g = new Geo { C = new List<V3>() };
            g.P.AddRange(m.P); g.N.AddRange(m.N); g.C.AddRange(m.C);
            return g;
        }

        static Geo PlateGeo() => FromMerged(new Merged()
            .Add(Shapes.Cylinder(0.06, 0.09, 0.6, 5), Mat.Compose(0, 0.3, 0), "#cfc7a8")
            .Add(Shapes.Cylinder(0.62, 0.5, 0.08, 11), Mat.Compose(0.05, 0.62, 0, 0.12, 0, 0.05), "#ffffff")
            .Add(Shapes.Cylinder(0.45, 0.38, 0.07, 10), Mat.Compose(-0.2, 0.36, 0.15, -0.1, 0, 0.1), "#ffffff")
            .Add(Shapes.Cylinder(0.34, 0.28, 0.06, 9), Mat.Compose(0.25, 0.2, -0.2, 0.05, 0, -0.12), "#ffffff"));

        static Geo BranchGeo()
        {
            var m = new Merged();
            for (int i = 0; i < 7; i++)
            {
                double a = i / 7.0 * 6.28, t = 0.35 + (i % 3) * 0.12;
                m.Add(Shapes.Cylinder(0.025, 0.06, 0.75, 5), Mat.Compose(Math.Cos(a) * 0.12, 0.35, Math.Sin(a) * 0.12, Math.Sin(a) * t, 0, -Math.Cos(a) * t), "#ffffff");
            }
            m.Add(Shapes.Cylinder(0.03, 0.05, 0.9, 5), Mat.Compose(0, 0.45, 0), "#ffffff");
            return FromMerged(m);
        }

        static Geo GrassGeo()
        {
            var m = new Merged();
            for (int i = 0; i < 6; i++)
            {
                var g = Shapes.Plane(0.09, 1, 1, 4).Translate(0, 0.5, 0);
                m.Add(g, Mat.Compose((i % 3 - 1) * 0.12, 0, (i / 3) * 0.14 - 0.07, 0, i * 1.1, 0, 1, 0.6 + (i % 4) * 0.18, 1), "#ffffff");
            }
            return FromMerged(m);
        }

        static Geo AnemoneGeo(ProtoRandom rnd)
        {
            var m = new Merged().Add(Shapes.Icosahedron(0.16, 0), Mat.Compose(0, 0.12, 0), "#ffffff");
            for (int i = 0; i < 16; i++)
            {
                double a = rnd.Next() * 6.28, b = rnd.Next() * 1.2;
                m.Add(Shapes.Cone(0.02, 0.34, 3), Mat.Compose(Math.Cos(a) * Math.Sin(b) * 0.16, 0.12 + Math.Cos(b) * 0.16, Math.Sin(a) * Math.Sin(b) * 0.16,
                    Math.Sin(a) * b, 0, -Math.Cos(a) * b), "#ffffff");
            }
            return FromMerged(m);
        }

        static Geo RockGeo() => Shapes.Dodecahedron(0.7, 1).Jitter(0.5, 1.6, 3).Scale(1, 0.6, 1).White();

        static Geo TubeGeo()
        {
            var m = new Merged();
            for (int i = 0; i < 5; i++)
                m.Add(Shapes.Cylinder(0.05, 0.07, 0.5 + i * 0.12, 6, 1, true), Mat.Compose((i % 3 - 1) * 0.12, 0.3, (i / 3) * 0.13, 0, 0, (i - 2) * 0.08), "#ffffff");
            return FromMerged(m);
        }

        static ScatterKind[] Scatter(ProtoRandom rnd)
        {
            ScatterKind K(string name, Geo g, params string[] cols) => new ScatterKind { Name = name, Geo = g, Colors = cols };
            var brain = K("brain", BrainGeo(), "#f1e7c9", "#cfe9df", "#bcd7ea", "#ebb9aa", "#d8c6ec", "#f3d88f", "#a6dcc9");
            var plate = K("plate", PlateGeo(), "#c9d87c", "#e8c47c", "#b9dcb8", "#d9e9a8", "#f0b28e");
            var branch = K("branch", BranchGeo(), "#f6efe0", "#e7a9b9", "#bfe5f2", "#f2c07c", "#d4b8f0");
            var grass = K("grass", GrassGeo(), "#5f9e4f", "#7fb55a", "#4b8a52", "#93b860");
            grass.Sway = true; grass.CastShadow = false; grass.DoubleSided = true;
            var anem = K("anem", AnemoneGeo(rnd), "#f3f6ee", "#e6f3f0", "#f6e9d8");
            var rock = K("rock", RockGeo(), "#8f8b80", "#7d7a72", "#9d978a", "#6f6c66");
            var tube = K("tube", TubeGeo(), "#5ff2e4", "#7fb8ff", "#b28bff");
            tube.Glow = true;
            var kinds = new[] { brain, plate, branch, grass, anem, rock, tube };

            bool Near(double x, double z, Site s) => Hypot(x - s.X, z - s.Z) < s.R;
            void Add(ScatterKind k, double x, double z, double s, double sink = 0.05) =>
                k.Items.Add(new Instance { X = x, Y = Seabed.HeightAt(x, z) - sink, Z = z, RotY = rnd.Next() * 6.28, S = s, ColorIndex = (int)(rnd.Next() * k.Colors.Length) });

            for (int i = 0; i < 14000; i++)
            {
                double x = rnd.Range(-112, 112), z = rnd.Range(-112, 112), h = Seabed.HeightAt(x, z);
                if (h > -0.9) continue;
                double d = -h, patch = Geography.Fbm(x * 0.07, z * 0.07, 3);
                double p = (0.08 + 0.55 * (1 - Smooth(2.5, 8, d))) * (Smooth(0.3, 0.62, patch) * 1.3 + 0.12);
                if (Near(x, z, Geography.Statue) || Near(x, z, Geography.Koi) || Near(x, z, Geography.Wreck)) p *= 1.5;
                if (rnd.Next() > p) continue;
                double r = rnd.Next();
                if (d > 10.5 && Near(x, z, Geography.Hole))
                {
                    if (r < 0.5) Add(tube, x, z, rnd.Range(0.7, 1.5)); else if (r < 0.75) Add(anem, x, z, rnd.Range(0.6, 1.1)); else Add(rock, x, z, rnd.Range(0.5, 1.2), 0.2);
                    continue;
                }
                if (Geography.InTrench(x, z) && d > 9)
                {
                    if (r < 0.45) Add(tube, x, z, rnd.Range(0.8, 1.6)); else Add(rock, x, z, rnd.Range(0.6, 1.8), 0.2);
                    continue;
                }
                if (d < 7.5)
                {
                    if (r < 0.3) Add(brain, x, z, rnd.Range(0.5, 1.4));
                    else if (r < 0.52) Add(plate, x, z, rnd.Range(0.7, 1.5));
                    else if (r < 0.72) Add(branch, x, z, rnd.Range(0.6, 1.3));
                    else if (r < 0.9) Add(anem, x, z, rnd.Range(0.7, 1.4));
                    else Add(rock, x, z, rnd.Range(0.4, 1.2), 0.2);
                }
                else
                {
                    if (r < 0.45) Add(rock, x, z, rnd.Range(0.6, 1.8), 0.2); else if (r < 0.7) Add(brain, x, z, rnd.Range(0.5, 1.1)); else Add(branch, x, z, rnd.Range(0.5, 1));
                }
            }
            for (int i = 0; i < 9000; i++)
            {
                double x = rnd.Range(-112, 112), z = rnd.Range(-112, 112), d = -Seabed.HeightAt(x, z);
                if (d < 1.4 || d > 7.5) continue;
                double n = Geography.Fbm(x * 0.09 + 5, z * 0.09 - 3, 3);
                if (n < 0.57 || rnd.Next() > 0.65) continue;
                Add(grass, x, z, rnd.Range(0.6, 1.3), 0.02);
            }
            // el giro y la altura de cada pieza, tipo a tipo, como al rellenar los InstancedMesh
            foreach (var k in kinds)
                for (int i = 0; i < k.Items.Count; i++)
                {
                    var it = k.Items[i];
                    it.RotX = (rnd.Next() - 0.5) * 0.25;
                    it.RotZ = (rnd.Next() - 0.5) * 0.25;
                    it.ScaleY = 0.85 + rnd.Next() * 0.3;
                    k.Items[i] = it;
                }
            return kinds;
        }

        // ------------------------------------------------------------------ los decorados (buildDecor)

        static readonly V3 DockDir = new V3(-0.67, -0.74, 0).Normalized;
        static (double X, double Z) DockA => (Geography.PortCenter.X + DockDir.X * 6, Geography.PortCenter.Z + DockDir.Y * 6);
        static (double X, double Z) DockB => (Geography.PortCenter.X + DockDir.X * 13, Geography.PortCenter.Z + DockDir.Y * 13);

        static double H(double x, double z) => Seabed.HeightAt(x, z);

        static void House(Merged P, double x, double z, double w, double d, double h, string wall, string roof, double ry)
        {
            double y = H(x, z) - 0.1;
            P.Add(Shapes.Box(w, h, d), Mat.Compose(x, y + h / 2, z, 0, ry), wall);
            P.Add(Shapes.Cone(Math.Max(w, d) * 0.78, h * 0.75, 4), Mat.Compose(x, y + h + h * 0.37, z, 0, ry + Math.PI / 4, 0, 1, 1, d / w), roof);
            P.Add(Shapes.Box(0.28, 0.5, 0.05), Mat.Compose(x + Math.Sin(ry) * (d / 2 + 0.01), y + 0.25, z + Math.Cos(ry) * (d / 2 + 0.01), 0, ry), "#5b3a26");
            P.Add(Shapes.Box(0.22, 0.22, 0.05), Mat.Compose(x + Math.Sin(ry) * (d / 2 + 0.01) + Math.Cos(ry) * 0.4, y + h * 0.6,
                z + Math.Cos(ry) * (d / 2 + 0.01) - Math.Sin(ry) * 0.4, 0, ry), "#2d4b5c");
        }

        static void Palm(Merged P, ProtoRandom rnd, double x, double z, double s = 1)
        {
            double y = H(x, z) - 0.05, px = x, py = y, pz = z, lean = rnd.Next() * 6.28, bend = 0.12 + rnd.Next() * 0.1;
            for (int i = 0; i < 6; i++)
            {
                double nx = px + Math.Cos(lean) * bend * i * 0.25 * s, nz = pz + Math.Sin(lean) * bend * i * 0.25 * s, ny = py + 0.42 * s;
                P.Add(Shapes.Cylinder(0.07 * s, 0.09 * s, 0.44 * s, 6), Mat.Compose((px + nx) / 2, (py + ny) / 2, (pz + nz) / 2,
                    Math.Sin(lean) * bend * i * 0.5, 0, -Math.Cos(lean) * bend * i * 0.5), i % 2 == 1 ? "#8a6a46" : "#7a5c3c");
                px = nx; py = ny; pz = nz;
            }
            for (int i = 0; i < 7; i++)
            {
                double a = i / 7.0 * 6.28 + rnd.Next() * 0.3;
                var g = Shapes.Plane(0.28 * s, 1.3 * s, 1, 3);
                for (int k = 0; k < g.P.Count; k++)
                {
                    var p = g.P[k];
                    double t = p.Y / (1.3 * s) + 0.5;
                    g.P[k] = new V3(p.X, p.Y, -(t * t) * 0.45 * s);
                }
                g.Translate(0, 0.65 * s, 0).ComputeNormals();
                P.Add(g, Mat.Compose(px, py, pz, 1.25, a, 0), i % 2 == 1 ? "#4f8f3a" : "#3f7d34");
            }
            P.Add(Shapes.Sphere(0.09 * s, 6, 4), Mat.Compose(px + 0.08, py - 0.06, pz), "#6b4a2a");
        }

        static void Person(Merged P, double x, double z, double ry, string shirt)
        {
            double y = H(x, z);
            P.Add(Shapes.Cylinder(0.09, 0.11, 0.38, 8), Mat.Compose(x, y + 0.19 + 0.2, z, 0, ry), shirt);
            P.Add(Shapes.Cylinder(0.1, 0.1, 0.2, 8), Mat.Compose(x, y + 0.1, z, 0, ry), "#3a3f4a");
            P.Add(Shapes.Sphere(0.09, 10, 8), Mat.Compose(x, y + 0.7, z), "#e0b18a");
            P.Add(Shapes.Cylinder(0.16, 0.16, 0.02, 12), Mat.Compose(x, y + 0.78, z), "#e9d6a0");
            P.Add(Shapes.Cylinder(0.07, 0.09, 0.08, 10), Mat.Compose(x, y + 0.83, z), "#e9d6a0");
        }

        public static string StoneColor(int i) => new[] { "#b9b3a2", "#a9a592", "#c4bdab", "#97987f", "#aaa591" }[i % 5];

        static void BuildDecor(ProtoRandom rnd, Result res)
        {
            double PX = Geography.PortCenter.X, PZ = Geography.PortCenter.Z;
            // Puerto Albor
            var P = new Merged();
            double ux = DockDir.X, uz = DockDir.Y, ang = Math.Atan2(ux, uz), mx = (DockA.X + DockB.X) / 2, mz = (DockA.Z + DockB.Z) / 2, len = 7.6;
            for (int i = 0; i < 14; i++)
            {
                double t = (i + 0.5) / 14 - 0.5;
                P.Add(Shapes.Box(1.5, 0.08, len / 14 - 0.05), Mat.Compose(mx + ux * t * len, 0.72, mz + uz * t * len, 0, ang), i % 3 != 0 ? "#b88d5e" : "#a77d50");
            }
            for (int i = 0; i <= 5; i++)
            {
                double t = i / 5.0 - 0.5;
                foreach (int sd in new[] { -1, 1 })
                {
                    double px = mx + ux * t * len + Math.Cos(ang) * 0.7 * sd, pz = mz + uz * t * len - Math.Sin(ang) * 0.7 * sd, b = H(px, pz) - 0.3, top = 0.95;
                    P.Add(Shapes.Cylinder(0.08, 0.09, top - b, 7), Mat.Compose(px, (top + b) / 2, pz), "#6b4b30");
                }
            }
            var B = DockB;
            P.Add(Shapes.Cylinder(0.2, 0.2, 0.35, 10), Mat.Compose(B.X + 0.4, 0.95, B.Z - 0.2), "#7a4a2a");
            P.Add(Shapes.Box(0.45, 0.4, 0.45), Mat.Compose(B.X - 0.3, 0.98, B.Z + 0.4, 0, 0.3), "#a37a48");
            P.Add(Shapes.Torus(0.22, 0.05, 6, 14), Mat.Compose(B.X + 0.1, 0.8, B.Z + 0.1, Math.PI / 2), "#d9c79a");
            House(P, PX - 2, PZ + 1, 1.7, 1.4, 1.2, "#f3efe6", "#c4623f", ang);
            House(P, PX + 2.6, PZ - 1.6, 1.4, 1.4, 1.0, "#f1e6d2", "#2e7c80", ang + 0.4);
            House(P, PX - 0.6, PZ - 3.4, 1.9, 1.3, 1.1, "#eef1ea", "#d29a3e", ang - 0.3);
            House(P, PX + 3.6, PZ + 2.4, 1.2, 1.1, 0.9, "#f5ede0", "#c4623f", ang + 1.2);
            // la Lonja: el puesto con su toldo a rayas
            var A = DockA;
            double sx = A.X + Math.Cos(ang) * 1.6, sz = A.Z - Math.Sin(ang) * 1.6, sy = H(sx, sz);
            P.Add(Shapes.Box(1.6, 0.6, 0.8), Mat.Compose(sx, sy + 0.3, sz, 0, ang), "#8a5a36");
            for (int i = 0; i < 6; i++)
                P.Add(Shapes.Box(0.28, 0.05, 1.1), Mat.Compose(sx + Math.Cos(ang) * (i - 2.5) * 0.28, sy + 1.25, sz - Math.Sin(ang) * (i - 2.5) * 0.28, -0.25, ang),
                    i % 2 == 1 ? "#f4efe4" : "#2e7c80");
            foreach (int k in new[] { -1, 1 })
                P.Add(Shapes.Cylinder(0.035, 0.035, 1.25, 5), Mat.Compose(sx + Math.Cos(ang) * 0.78 * k, sy + 0.62, sz - Math.Sin(ang) * 0.78 * k), "#6b4b30");
            Person(P, sx + uz * 0.8, sz - ux * 0.8 + 0.3, 0, "#c4623f");
            Person(P, B.X - ux * 1.2, B.Z - uz * 1.2, 0, "#2e7c80");
            Person(P, PX + 0.8, PZ - 0.2, 0, "#d29a3e");
            // la torre del faro (la linterna y el haz los mueve LighthouseView)
            double lx = Lighthouse.X, lz = Lighthouse.Z, ly = Lighthouse.BaseY;
            for (int i = 0; i < 5; i++)
                P.Add(Shapes.Cylinder(0.46 - i * 0.04 - 0.04, 0.46 - i * 0.04, 0.6, 14), Mat.Compose(lx, ly + 0.3 + i * 0.6, lz), i % 2 == 1 ? "#c8432f" : "#f4efe6");
            P.Add(Shapes.Cylinder(0.42, 0.42, 0.08, 14), Mat.Compose(lx, ly + 3.04, lz), "#2f3a3a");
            P.Add(Shapes.Cone(0.36, 0.45, 14), Mat.Compose(lx, ly + 3.75, lz), "#c8432f");
            for (int i = 0; i < 4; i++)
            {
                double a = i * 1.57;
                P.Add(Shapes.Cylinder(0.025, 0.025, 0.45, 4), Mat.Compose(lx + Math.Cos(a) * 0.26, ly + 3.3, lz + Math.Sin(a) * 0.26), "#2f3a3a");
            }
            foreach (var (x, z, s) in new[] { (2.0, 6.0, 1.1), (5, 3, 0.9), (15, 6, 1.2), (16, 15, 1), (6, 18, 1.15), (13, 19, 0.9), (3, 13, 1), (17, 10, 0.8) })
                Palm(P, rnd, x, z, s);
            // las otras islas
            foreach (var (x, z, s) in new[] { (-72.0, -4.0, 1.1), (-70, -7, 0.9), (-74, -2, 0.8), (-18, 72, 1), (-16, 70, 0.8), (72, -58, 0.8), (60, 47, 0.9) })
                Palm(P, rnd, x, z, s);
            Person(P, -72.5, -5.5, 0, "#5b6d79");
            res.Port = P;

            // la Isla de las Columnas
            var R = new Merged();
            double[] hs = { 2.4, 1.1, 2.4, 0.6, 2.4, 1.6, 2.4, 0.9 };
            for (int i = 0; i < 8; i++)
            {
                double a = i / 8.0 * 6.28, x = 58 + Math.Cos(a) * 3.4, z = 44 + Math.Sin(a) * 3.4, y = H(x, z) - 0.2, h = hs[i];
                R.Add(Shapes.Cylinder(0.28, 0.32, h, 10), Mat.Compose(x, y + h / 2, z), "#ece4d2");
                R.Add(Shapes.Box(0.75, 0.18, 0.75), Mat.Compose(x, y + 0.09, z), "#d9cfba");
                if (h > 2) R.Add(Shapes.Box(0.7, 0.16, 0.7), Mat.Compose(x, y + h + 0.08, z), "#d9cfba");
            }
            R.Add(Shapes.Box(3.6, 0.35, 0.7), Mat.Compose(58 + 3.4 * Math.Cos(0) * 0.7 + 1.2, 1.2 + 2.6, 44 + 1.2, 0, -0.8), "#e3dac6");
            foreach (var (x, z, r) in new[] { (52.5, 40.0, 0.8), (63, 49.5, -0.5), (55, 50, 1.3) })
                R.Add(Shapes.Cylinder(0.3, 0.3, 2.2, 10), Mat.Compose(x, H(x, z) + 0.3, z, Math.PI / 2, r, 0), "#d6cdb9");
            res.Ruins = R;

            res.Statue = Statue(rnd);
            res.Wreck = Wreck();

            // monedas sueltas en el pecio
            var coin = Shapes.Cylinder(0.16, 0.16, 0.04, 10);
            var C = new Merged();
            for (int i = 0; i < 70; i++)
            {
                double a = rnd.Next() * 6.28, r = rnd.Range(0.3, 3.5), x = 38.4 + Math.Cos(a) * r, z = -27.5 + Math.Sin(a) * r;
                double ex = rnd.Range(-0.4, 0.4), ey = rnd.Next() * 6, ez = rnd.Range(-0.4, 0.4);
                C.Add(coin, Mat.Compose(x, H(x, z) + 0.03, z, ex, ey, ez), "#e7bb4f");
            }
            res.Coins = C;
        }

        /// <summary>El Coloso Dormido: boca arriba en el fondo, mirando a la superficie, con musgo en lo alto.</summary>
        static Merged Statue(ProtoRandom rnd)
        {
            var S = new Merged();
            const double hz = 4.6, hy = 0.2;
            var head = Shapes.Sphere(1, 28, 20).Scale(2.5, 1.9, 3.1).Jitter(0.03, 1.5);
            S.Add(head, Mat.Compose(0, hy, hz), StoneColor(0));
            void F(Geo g, double x, double y, double z, double rx = 0, double ry = 0, double rz = 0, double sx = 1, double sy = double.NaN, double sz = double.NaN, string c = null) =>
                S.Add(g, Mat.Compose(x, hy + y, hz + z, rx, ry, rz, sx, sy, sz), c ?? StoneColor(2));
            F(Shapes.Cylinder(0.62, 0.62, 2.2, 3), 0, 1.75, -0.2, Math.PI / 2 - 0.12, 0, Math.PI, 1, 1, 0.8, StoneColor(1));
            F(Shapes.Sphere(0.42, 12, 8), 0, 1.62, -1.25, 0, 0, 0, 1.3, 0.7, 0.8, StoneColor(1));
            F(Shapes.Capsule(0.3, 3.0, 4, 10), 0, 1.72, 1.05, 0, 0, Math.PI / 2, 1, 1, 0.9, StoneColor(2));
            foreach (int sx in new[] { -1, 1 })
            {
                F(Shapes.Sphere(0.62, 16, 10, 0, Math.PI * 2, 0, Math.PI / 2), sx * 1.0, 1.42, 0.45, 0, 0, 0, 1.1, 0.42, 0.75, StoneColor(0));
                F(Shapes.Box(1.25, 0.06, 0.1), sx * 1.0, 1.66, 0.25, 0, sx * 0.12, 0, 1, c: "#33413a");
                F(Shapes.Sphere(0.7, 12, 8, 0, Math.PI), sx * 2.35, 0.55, 0.3, 0, sx > 0 ? Math.PI / 2 : -Math.PI / 2, 0, 0.35, 1.1, 1, StoneColor(3));
            }
            F(Shapes.Capsule(0.2, 1.0, 4, 8), 0, 1.5, -1.95, 0, 0, Math.PI / 2, 1, 1, 0.8, "#6e7d68");
            F(Shapes.Capsule(0.22, 0.9, 4, 8), 0, 1.42, -2.3, 0, 0, Math.PI / 2, 1, 1, 0.8, StoneColor(1));
            F(Shapes.Sphere(0.9, 14, 10), 0, 0.95, -2.75, 0, 0, 0, 1.2, 0.8, 0.8, StoneColor(0));
            for (int i = 0; i < 7; i++)
                F(Shapes.Capsule(0.18, 1.6, 3, 6), (i - 3) * 0.62, 1.05 - Math.Abs(i - 3) * 0.12, 2.5, -0.5, 0, 0, 1, c: i % 2 == 1 ? StoneColor(3) : StoneColor(4));
            F(Shapes.Torus(2.45, 0.24, 6, 26, Math.PI * 1.25), 0, 0.7, 1.4, -Math.PI / 2, 0, Math.PI * 0.1, 1, 1.2, 1, "#8a8f6a");
            for (int i = 0; i < 4; i++)
            {
                double a = -0.6 + i * 0.5;
                F(Shapes.Cone(0.3, 0.9, 4), Math.Sin(a) * 2.45, 0.95, 1.4 + Math.Cos(a) * 2.45, -0.4, 0, 0, 1, c: "#8a8f6a");
            }
            S.Add(Shapes.Cylinder(1.5, 1.7, 2.4, 14), Mat.Compose(0, -0.3, 1.0, Math.PI / 2, 0, 0), StoneColor(4));
            var torso = Shapes.Sphere(1, 22, 14).Scale(4.0, 1.5, 3.4).Jitter(0.05, 1.2, 5);
            S.Add(torso, Mat.Compose(0, -0.5, -2.4), StoneColor(1));
            for (int i = 0; i < 4; i++)
                S.Add(Shapes.Torus(2.6 - i * 0.25, 0.1, 5, 20, Math.PI * 0.9), Mat.Compose(0, 0.55, -1.4 - i * 0.85, -Math.PI / 2, 0, Math.PI * 0.05), "#5d6b57");
            S.Add(Shapes.Sphere(1.5, 14, 10), Mat.Compose(3.7, -0.1, -0.6, 0, 0, 0, 1, 0.75, 1.1), StoneColor(2));
            S.Add(Shapes.Sphere(1.5, 14, 10), Mat.Compose(-3.7, -0.1, -0.6, 0, 0, 0, 1, 0.75, 1.1), StoneColor(0));
            S.Add(Shapes.Cylinder(0.9, 1.0, 3.2, 10), Mat.Compose(4.6, -0.3, -2.0, Math.PI / 2, 0, 0.3), StoneColor(3));
            S.Add(Shapes.Cylinder(0.9, 1.0, 2.6, 10), Mat.Compose(-4.5, -0.5, -2.6, Math.PI / 2, 0, -0.2), StoneColor(4));
            S.Add(Shapes.Box(1.9, 0.6, 2.0), Mat.Compose(5.6, -0.15, -1.2), StoneColor(4));
            for (int i = 0; i < 4; i++) S.Add(Shapes.Capsule(0.22, 0.9, 3, 6), Mat.Compose(4.9 + i * 0.45, 0.35, -0.05, -0.9, 0, 0), StoneColor(i));
            S.Add(Shapes.Capsule(0.24, 0.7, 3, 6), Mat.Compose(6.6, 0.25, -1.4, 0, 0, -0.9), StoneColor(2));
            for (int i = 0; i < 9; i++)
            {
                var g = Shapes.Dodecahedron(0.4 + rnd.Next() * 0.7, 0);
                double x = rnd.Range(-6, 7), z = rnd.Range(-8, 9), a = rnd.Next(), b = rnd.Next(), c = rnd.Next();
                S.Add(g, Mat.Compose(x, -0.3, z, a, b, c), StoneColor(i));
            }
            // musgo: verde en lo alto, a manchas de ruido
            for (int i = 0; i < S.Count; i++)
            {
                var p = S.P[i];
                double n = Geography.Fbm(p.X * 0.6 + 3, p.Z * 0.6 + p.Y * 0.4, 3);
                double m = Smooth(0.5, 0.68, n) * Smooth(-0.5, 1.2, p.Y) * 0.7;
                var c = S.C[i];
                S.C[i] = new V3(Lerp(c.X, 0.28, m), Lerp(c.Y, 0.5, m), Lerp(c.Z, 0.2, m));
            }
            // tumbado en su sitio: (−36, −7, −34) girado 0,6
            var placed = new Merged().Add(S, Mat.Compose(-36, -7, -34, 0, 0.6, 0));
            return placed;
        }

        /// <summary>La Garza de Plata: la quilla, las cuadernas (algunas rotas), tablas sueltas, la popa, el mástil caído y un cofre abierto.</summary>
        static Merged Wreck()
        {
            var W = new Merged();
            W.Add(Shapes.Box(0.6, 0.5, 13), Mat.Compose(0, 0.25, 0), "#3f2e21");
            for (int k = 0; k < 9; k++)
            {
                double z = -5.6 + k * 1.4, r = 2.2 * (1 - (z / 6.8) * (z / 6.8) * 0.55);
                bool broken = k == 2 || k == 5 || k == 7;
                W.Add(Shapes.Torus(r, 0.15, 5, 12, Math.PI * (broken ? 0.55 : 1)), Mat.Compose(0, r + 0.2, z, 0, 0, Math.PI), k % 2 == 1 ? "#4a3626" : "#57402d");
            }
            for (int i = 0; i < 5; i++)
            {
                double a = Math.PI + 0.35 + i * 0.28;
                W.Add(Shapes.Box(0.12, 0.34, 8 - i * 0.8), Mat.Compose(Math.Cos(a) * 2.1, 2.3 + Math.Sin(a) * 2.1, -0.6 + i * 0.3, 0, 0, a), i % 2 == 1 ? "#5b4330" : "#4a3626");
            }
            W.Add(Shapes.Box(3.4, 2.2, 1.8), Mat.Compose(0, 1.5, -6.3, 0.05, 0, 0.04), "#4d3828");
            W.Add(Shapes.Box(3.2, 0.14, 4), Mat.Compose(0.2, 2.25, -3.6, 0.1, 0, -0.08), "#5f4631");
            W.Add(Shapes.Cylinder(0.18, 0.22, 9, 8), Mat.Compose(3.2, 0.35, 2.4, Math.PI / 2, 0.9, 0), "#3a2a1e");
            W.Add(Shapes.Cylinder(0.2, 0.26, 1.5, 10), Mat.Compose(-2.6, 0.25, 1.6, Math.PI / 2, 0.4, 0), "#2e3436");
            W.Add(Shapes.Cylinder(0.2, 0.26, 1.5, 10), Mat.Compose(2.9, 0.25, -2.6, Math.PI / 2, -0.7, 0), "#2e3436");
            W.Add(Shapes.Box(1.0, 0.6, 0.65), Mat.Compose(-1.8, 0.3, -4.0, 0, 0.5, 0.2), "#6e4024");
            W.Add(Shapes.Box(0.9, 0.06, 0.6), Mat.Compose(-1.8, 0.62, -4.0, -0.7, 0.5, 0.2), "#ffcf5a");
            return new Merged().Add(W, Mat.Compose(40, -8.4, -30, 0, -0.45, 0.16));
        }
    }
}
