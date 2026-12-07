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
                Assert.That(WorldDressing.Free(d.X, d.Z), Is.True, $"{d.Model} en un sitio del prototipo");
                if (WorldDressing.Trees.Contains(d.Model)) { Assert.That(h, Is.GreaterThan(-2.5), "los árboles, en tierra o en lo somero"); Assert.That(d.Y + d.Size, Is.GreaterThan(2.5), "con la copa por encima del agua"); }
                else if (d.Model == WorldDressing.FloatingRock) Assert.That(d.Y, Is.GreaterThan(1.5), "los islotes flotan");
                else Assert.That(h, Is.LessThan(-0.8), $"{d.Model}, bajo el agua");
                if (d.Model == WorldDressing.Kelp) Assert.That(d.Y + d.Size, Is.LessThan(0), "el kelp no asoma");
            }
            var models = WorldDressing.Build().Select(d => d.Model).Distinct().ToList();
            foreach (var m in WorldDressing.Trees.Concat(WorldDressing.Corals).Concat(WorldDressing.Ruins).Append(WorldDressing.Kelp).Append(WorldDressing.FloatingRock))
                Assert.That(models, Does.Contain(m), $"falta {m}");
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
