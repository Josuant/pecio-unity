// Pecio — el decorado del mundo: las geometrías de three portadas (ProtoGeometry) y lo que monta world.js
// (buildScatter y buildDecor) con el mismo azar.
using System;
using System.Linq;
using NUnit.Framework;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class DecoradoTests
    {
        static WorldDecor.Result decor;
        static WorldDecor.Result Decor => decor ??= WorldDecor.Build();

        /// <summary>Cada triángulo gira en sentido antihorario visto desde donde apunta su normal (cara delantera de three).</summary>
        static void CarasHaciaFuera(Geo g0, string name)
        {
            var g = g0.NonIndexed();
            for (int t = 0; t < g.P.Count; t += 3)
            {
                var face = V3.Cross(g.P[t + 1] - g.P[t], g.P[t + 2] - g.P[t]);
                if (face.Length < 1e-12) continue;
                var n = g.N[t] + g.N[t + 1] + g.N[t + 2];
                Assert.That(V3.Dot(face, n), Is.GreaterThan(0), $"{name}: triángulo {t / 3} del revés");
            }
        }

        [Test]
        public void GeometriasComoThree()
        {
            Assert.That(Shapes.Box(1, 2, 3).Count, Is.EqualTo(36));
            Assert.That(Shapes.Cylinder(1, 1, 1, 8).Count, Is.EqualTo(9 * 2 + 2 * (8 + 9)));
            Assert.That(Shapes.Cylinder(1, 1, 1, 8).I.Count, Is.EqualTo(8 * 6 + 2 * 8 * 3));
            Assert.That(Shapes.Cone(1, 1, 8).I.Count, Is.EqualTo(8 * 3 + 8 * 3), "sin triángulos degenerados en la punta");
            Assert.That(Shapes.Sphere(1, 8, 6).Count, Is.EqualTo(9 * 7));
            Assert.That(Shapes.Icosahedron(1, 0).Count, Is.EqualTo(60));
            Assert.That(Shapes.Icosahedron(1, 2).Count, Is.EqualTo(20 * 9 * 3));
            Assert.That(Shapes.Dodecahedron(1, 0).Count, Is.EqualTo(108));
            Assert.That(Shapes.Torus(1, 0.2, 4, 8).Count, Is.EqualTo(5 * 9));
            Assert.That(Shapes.Plane(1, 1, 1, 4).Count, Is.EqualTo(2 * 5));

            CarasHaciaFuera(Shapes.Box(1, 2, 3), "caja");
            CarasHaciaFuera(Shapes.Cylinder(0.5, 1, 2, 9), "cilindro");
            CarasHaciaFuera(Shapes.Cone(1, 2, 4), "cono");
            CarasHaciaFuera(Shapes.Sphere(1, 12, 8), "esfera");
            CarasHaciaFuera(Shapes.Capsule(0.3, 1, 4, 8), "cápsula");
            CarasHaciaFuera(Shapes.Torus(1, 0.2, 6, 12), "toro");
            CarasHaciaFuera(Shapes.Icosahedron(1, 1), "icosaedro");
            CarasHaciaFuera(Shapes.Dodecahedron(1, 0), "dodecaedro");
            CarasHaciaFuera(Shapes.Plane(1, 1), "plano");

            // las normales salen de la forma y miden 1
            foreach (var g in new[] { Shapes.Sphere(2, 10, 6), Shapes.Icosahedron(1, 2), Shapes.Box(1, 1, 1) })
                for (int i = 0; i < g.Count; i++)
                {
                    Assert.That(g.N[i].Length, Is.EqualTo(1).Within(1e-9));
                    Assert.That(V3.Dot(g.N[i], g.P[i]), Is.GreaterThan(0));
                }
        }

        [Test]
        public void MatricesYNormales()
        {
            // T de world.js: escala, luego giro, luego posición
            var m = Mat.Compose(1, 2, 3, 0, Math.PI / 2, 0, 2);
            var p = m.Point(new V3(1, 0, 0));
            Assert.That(p.X, Is.EqualTo(1).Within(1e-9));
            Assert.That(p.Z, Is.EqualTo(1).Within(1e-9), "girar +x en y lleva a −z");
            // una escala desigual tuerce las normales como la inversa traspuesta
            var s = Mat.Compose(0, 0, 0, 0, 0, 0, 1, 4, 1);
            var n = s.Normal(new V3(1, 1, 0).Normalized);
            Assert.That(n.X, Is.GreaterThan(n.Y * 3.9));
            // un espejo no da la vuelta a las normales
            Assert.That(Mat.Compose(0, 0, 0, 0, 0, 0, -1, 1, 1).Normal(new V3(1, 0, 0)).X, Is.EqualTo(-1).Within(1e-9));
            // a · b: primero b
            var ab = Mat.Compose(5, 0, 0) * Mat.Compose(0, 0, 0, 0, 0, 0, 2);
            Assert.That(ab.Point(new V3(1, 0, 0)).X, Is.EqualTo(7).Within(1e-9));
        }

        [Test]
        public void ColoresLineales()
        {
            var c = Col.Hex("#ffffff");
            Assert.That(c.X, Is.EqualTo(1).Within(1e-9));
            Assert.That(Col.Hex("#808080").X, Is.EqualTo(0.2158).Within(1e-3), "sRGB 0,5 → lineal 0,216");
        }

        [Test]
        public void ElFondoReparteSusPiezas()
        {
            var kinds = Decor.Scatter;
            Assert.That(kinds.Select(k => k.Name), Is.EqualTo(new[] { "brain", "plate", "branch", "grass", "anem", "rock", "tube" }));
            foreach (var k in kinds)
            {
                Assert.That(k.Items.Count, Is.GreaterThan(30), k.Name);
                foreach (var it in k.Items)
                {
                    Assert.That(Math.Abs(it.X) <= 112 && Math.Abs(it.Z) <= 112, k.Name);
                    Assert.That(it.Y, Is.LessThan(-0.9), $"{k.Name}: bajo el agua");
                    Assert.That(it.ColorIndex, Is.InRange(0, k.Colors.Length - 1));
                    Assert.That(it.ScaleY, Is.InRange(0.85, 1.15));
                    Assert.That(Math.Abs(it.RotX) <= 0.125 && Math.Abs(it.RotZ) <= 0.125);
                }
            }
            var grass = kinds.First(k => k.Name == "grass");
            Assert.That(grass.Sway && !grass.CastShadow && grass.DoubleSided);
            Assert.That(grass.Items.All(it => -Seabed.HeightAt(it.X, it.Z) is >= 1.4 and <= 7.5), "hierba entre 1,4 y 7,5 m");
            var tube = kinds.First(k => k.Name == "tube");
            Assert.That(tube.Glow);
            Assert.That(tube.Items.All(it => -Seabed.HeightAt(it.X, it.Z) > 9), "los tubos, en lo hondo (pozo o garganta)");
            // mismo azar, mismo fondo
            var again = WorldDecor.Build();
            Assert.That(again.Scatter[0].Items.Count, Is.EqualTo(kinds[0].Items.Count));
            Assert.That(again.Scatter[0].Items[7].X, Is.EqualTo(kinds[0].Items[7].X));
            Assert.That(again.Coins.P[5].X, Is.EqualTo(Decor.Coins.P[5].X));
        }

        static (double X, double Z) Centro(Merged m) => (m.P.Average(p => p.X), m.P.Average(p => p.Z));

        [Test]
        public void LosDecoradosEnSuSitio()
        {
            var d = Decor;
            foreach (var m in new[] { d.Port, d.Ruins, d.Statue, d.Wreck, d.Coins })
            {
                Assert.That(m.Count % 3, Is.EqualTo(0));
                Assert.That(m.N.Count, Is.EqualTo(m.Count));
                Assert.That(m.C.Count, Is.EqualTo(m.Count));
            }
            var s = Centro(d.Statue);
            Assert.That(PMath.Hypot(s.X - Geography.Statue.X, s.Z - Geography.Statue.Z), Is.LessThan(4), "el Coloso");
            var w = Centro(d.Wreck);
            Assert.That(PMath.Hypot(w.X - Geography.Wreck.X, w.Z - Geography.Wreck.Z), Is.LessThan(3), "La Garza de Plata");
            var r = Centro(d.Ruins);
            Assert.That(PMath.Hypot(r.X - Geography.Ruins.X, r.Z - Geography.Ruins.Z), Is.LessThan(3), "las columnas");
            var c = Centro(d.Coins);
            Assert.That(PMath.Hypot(c.X - 38.4, c.Z + 27.5), Is.LessThan(1.5), "las monedas");
            Assert.That(d.Coins.Count, Is.EqualTo(70 * Shapes.Cylinder(0.16, 0.16, 0.04, 10).I.Count));
            // la torre del faro va con el puerto: hay vértices rojos de la torre alrededor del faro
            Assert.That(d.Port.P.Any(p => PMath.Hypot(p.X - Lighthouse.X, p.Z - Lighthouse.Z) < 0.5 && p.Y > Lighthouse.BaseY + 3.5));
            // el muelle a 0,72 m sobre el agua
            Assert.That(d.Port.P.Any(p => Math.Abs(p.Y - 0.76) < 1e-6));
            // musgo: el Coloso tiene vértices verdosos (más verde que rojo) arriba
            Assert.That(Enumerable.Range(0, d.Statue.Count).Count(i => d.Statue.C[i].Y > d.Statue.C[i].X * 1.2), Is.GreaterThan(100));
        }
    }
}
