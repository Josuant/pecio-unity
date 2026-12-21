// Pecio — el decorado nuevo (árboles, ruinas, corales, kelp, islotes que flotan), las nubes y los nadadores de paso.
using System.Linq;
using NUnit.Framework;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class WorldDressingTests
    {
        [Test]
        public void SiempreSaleElMismoMundo()
        {
            var a = WorldDressing.Build();
            var b = WorldDressing.Build();
            Assert.That(a.Count, Is.EqualTo(b.Count));
            Assert.That(a.Select(d => (d.Model, d.X, d.Z)), Is.EqualTo(b.Select(d => (d.Model, d.X, d.Z))));
            Assert.That(a.Count, Is.GreaterThan(300), "el mundo tiene que verse lleno");
        }

        [Test]
        public void CadaCosaEnSuSitio()
        {
            foreach (var d in WorldDressing.Build())
            {
                double h = Seabed.HeightAt(d.X, d.Z);
                if (d.Model == WorldDressing.Hand) continue;
                Assert.That(WorldDressing.Free(d.X, d.Z), Is.True, $"{d.Model} en un sitio del prototipo");
                if (WorldDressing.Trees.Contains(d.Model)) { Assert.That(h, Is.GreaterThan(-14), "los árboles, hasta 14 m de fondo"); Assert.That(d.Y + d.Size, Is.GreaterThan(2.2), "con la copa fuera del agua"); Assert.That(WorldDressing.Open(d.X, d.Z), Is.True, "lejos del puerto"); }
                else if (d.Model == WorldDressing.FloatingRock) Assert.That(d.Y, Is.GreaterThan(1.5), "los islotes flotan");
                else Assert.That(h, Is.LessThan(-0.8), $"{d.Model}, bajo el agua");
                if (d.Model == WorldDressing.Kelp) Assert.That(d.Y + d.Size, Is.LessThan(0), "el kelp no asoma");
            }
            var models = WorldDressing.Build().Select(d => d.Model).Distinct().ToList();
            foreach (var m in WorldDressing.Trees.Concat(WorldDressing.Corals).Concat(WorldDressing.Ruins).Append(WorldDressing.Kelp).Append(WorldDressing.FloatingRock).Append(WorldDressing.Hand))
                Assert.That(models, Does.Contain(m), $"falta {m}");
        }

        [Test]
        public void LaManoDelColosoSujetaElRubi()
        {
            var hand = WorldDressing.Build().Single(d => d.Model == WorldDressing.Hand);
            double d = System.Math.Sqrt(System.Math.Pow(hand.X - Geography.StatueHand.X, 2) + System.Math.Pow(hand.Z - Geography.StatueHand.Z, 2));
            Assert.That(d, Is.LessThan(WorldDressing.HandLength * 0.3), "el rubí cae dentro de la mano");
            Assert.That(hand.Y, Is.EqualTo(Geography.StatueHandY), "la palma, a la altura del rubí");
            Assert.That(hand.Y - hand.Lift * WorldDressing.HandLength, Is.LessThan(Seabed.HeightAt(hand.X, hand.Z) + 4), "apoyada en el fondo, no flotando");
        }

        [Test]
        public void LasNubesDerivanYNoSeAcaban()
        {
            for (int i = 0; i < CloudField.Count; i++)
            {
                var a = CloudField.Pose(i, 0, 30, -20);
                var b = CloudField.Pose(i, 10, 30, -20);
                Assert.That(System.Math.Abs(a.X - 30), Is.LessThanOrEqualTo(CloudField.Tile / 2 + 1e-9));
                Assert.That(System.Math.Abs(b.Z + 20), Is.LessThanOrEqualTo(CloudField.Tile / 2 + 1e-9));
                Assert.That(a.Y, Is.GreaterThan(5), "por encima de los islotes que flotan");
            }
            // y ninguna nube roza una copa: la panza queda por encima del árbol más alto
            double top = WorldDressing.Build().Where(d => WorldDressing.Trees.Contains(d.Model)).Max(d => d.Y + d.Size);
            Assert.That(CloudField.MinHeight, Is.GreaterThan(top + 1));
        }

        [Test]
        public void LosNadadoresVanBajoElAgua()
        {
            for (int i = 0; i < AmbientLife.Swimmers.Length; i++)
                for (double t = 0; t < 120; t += 7)
                {
                    var p = AmbientLife.Pose(i, t);
                    Assert.That(p.Y, Is.LessThan(0));
                    if (AmbientLife.Swims(p)) Assert.That(p.Y, Is.GreaterThan(Seabed.HeightAt(p.X, p.Z)));
                }
        }
    }
}
