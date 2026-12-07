// Pecio — los troncos y las ruinas estorban: la barca no los atraviesa, el buzo resbala alrededor y ningún tesoro cae dentro.
using System.Linq;
using NUnit.Framework;
using Pecio.Boat.Logic;
using Pecio.Treasure.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class ObstaclesTests
    {
        static Obstacle Tree() => Obstacles.All.First(o => WorldDressing.Trees.Contains(o.Model) && o.Model != "Manglar");
        static Obstacle Long() => Obstacles.All.First(o => o.Half > 0);

        [Test]
        public void ArbolesYRuinasEstorban()
        {
            var models = Obstacles.All.Select(o => o.Model).Distinct().ToList();
            foreach (var m in WorldDressing.Trees.Concat(WorldDressing.Ruins)) Assert.That(models, Does.Contain(m), $"falta {m}");
            Assert.That(models, Does.Not.Contain(WorldDressing.Kelp));
            Assert.That(models, Does.Not.Contain(WorldDressing.Hand), "a la mano hay que poder subirse a por el rubí");
            foreach (var o in Obstacles.All) Assert.That(o.R, Is.GreaterThan(0.1).And.LessThan(3.5), o.Model);
        }

        [Test]
        public void ElPuertoYLaSalidaQuedanLibres()
        {
            Assert.That(Obstacles.Blocks(Geography.Start.X, Geography.Start.Z, 3), Is.False);
            Assert.That(Obstacles.Blocks(Geography.PortCenter.X, Geography.PortCenter.Z, 10), Is.False);
        }

        [Test]
        public void EmpujarSacaDelEstorbo()
        {
            foreach (var o in new[] { Tree(), Long() })
            {
                double x = o.X + 0.05, z = o.Z - 0.03;
                Assert.That(Obstacles.Blocks(x, z, 0.3), Is.True);
                Assert.That(Obstacles.PushOut(ref x, ref z, 0.3), Is.True);
                Assert.That(Obstacles.Depth(x, z, 0.3), Is.LessThan(1e-6), o.Model);
            }
            // lo alargado estorba a lo largo de su eje y no tanto de lado
            var l = Long();
            Assert.That(Obstacles.Blocks(l.X + l.Ax * l.Half, l.Z + l.Az * l.Half, 0.1), Is.True);
            Assert.That(Obstacles.Blocks(l.X - l.Az * (l.R + 0.5), l.Z + l.Ax * (l.R + 0.5), 0.1), Is.False);
        }

        [Test]
        public void LaBarcaPasaSobreLoHundidoYNoPorLoQueAsoma()
        {
            var t = Tree();
            Assert.That(Obstacles.Blocks(t.X, t.Z, BoatSim.HullRadius, Obstacles.BoatDraft), Is.True, "un árbol siempre asoma");
            var sunk = Obstacles.All.Where(o => o.Top < Obstacles.BoatDraft).ToList();
            if (sunk.Count > 0) Assert.That(Obstacles.Blocks(sunk[0].X, sunk[0].Z, BoatSim.HullRadius, Obstacles.BoatDraft), Is.False);
            Assert.That(Obstacles.Blocks(t.X, t.Z, 0.3), Is.True, "el buzo sí choca abajo");
        }

        [Test]
        public void LaBarcaChocaConUnTronco()
        {
            // un tronco con agua de sobra alrededor: la barca va derecha hacia él desde 8 m
            var t = Obstacles.All.First(o => WorldDressing.Trees.Contains(o.Model) && o.Model != "Manglar"
                && Enumerable.Range(0, 9).All(k => Seabed.HeightAt(o.X, o.Z - k) < -2 && !Obstacles.Blocks(o.X, o.Z - 2 - k, 1, Obstacles.BoatDraft)));
            var b = new BoatSim(t.X, t.Z - 8, 0);
            bool bumped = false;
            for (int i = 0; i < 600; i++)
            {
                var ev = b.Step(1 / 60.0, i / 60.0, new BoatInput { Y = 1, Playing = true }, new BoatContext { DiverAboard = true, SailMultiplier = 1 });
                bumped |= (ev & BoatEvents.Struck) != 0;
                Assert.That(Obstacles.Depth(b.X, b.Z, BoatSim.HullRadius, Obstacles.BoatDraft), Is.LessThan(1e-6), "no se mete en el tronco");
            }
            Assert.That(bumped, Is.True, "y se nota el golpe");
            Assert.That(b.Z, Is.LessThan(t.Z), "no lo atraviesa");
        }

        [Test]
        public void NingunTesoroCaeDentro()
        {
            foreach (var o in Obstacles.All.Where(o => Seabed.HeightAt(o.X, o.Z) < TreasureField.ValidBelow).Take(40))
            {
                var (x, z) = TreasureField.ValidSpot(o.X, o.Z);
                Assert.That(Obstacles.Blocks(x, z, TreasureField.ClearOfObstacles - 1e-6), Is.False, o.Model);
            }
        }
    }
}
