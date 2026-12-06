// Pecio — el mundo alrededor de la barca: zonas y lugares descubiertos, la carta con su niebla y su alfiler, la
// bitácora, los animales (la serpiente muerde) y los efectos pequeños. Los valores salen de main.js (zoneAt,
// updateZone, updateCreatures, updatePools), chart.js, items.js (renderLog) y models.js (Serpent, Fishes, Birds).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pecio.Boat.Logic;
using Pecio.Core.Logic;
using Pecio.Data.Json;
using Pecio.Diver.Logic;
using Pecio.Inventory;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class MundoTests
    {
        static string Json(string name) => File.ReadAllText(Path.Combine(TestPaths.JsonDir, name));

        static Expedition NewExpedition()
        {
            var t = new TestWorld();
            return new Expedition(t.Catalog, t.MarketConfig, CatalogJson.LoadSeabedLoot(Json("loot.json")), CatalogJson.LoadPlacements(Json("placements.json")),
                upgrades: CatalogJson.LoadUpgrades(Json("upgrades.json")));
        }

        // ---------------------------------------------------------------- zonas

        [Test]
        public void ZonasDelMapa()
        {
            foreach (var s in new[] { Geography.Port, Geography.Statue, Geography.Wreck, Geography.Koi, Geography.Ruins, Geography.Hole })
                Assert.That(Zones.At(s.X, s.Z), Is.EqualTo(s.Id), s.Name);
            Assert.That(Zones.At(5, Geography.TrenchLine(5)), Is.EqualTo("trench"), "el fondo de La Garganta");
            Assert.That(Zones.Name("reef"), Is.EqualTo("Arrecife de Nácar"));
            Assert.That(Zones.Name("open"), Is.EqualTo("Mar abierto"));
            Assert.That(Zones.Name("koi"), Is.EqualTo("Laguna de los Guardianes"));
            Assert.That(Zones.IsSite("reef"), Is.False);
            Assert.That(Zones.Plate(-12.4, 3.6), Does.EndWith("m de fondo · N 4 · O 12"));
            Assert.That(Zones.Plate(7, -20), Does.EndWith("· S 20 · E 7"));
        }

        // ---------------------------------------------------------------- el faro

        [Test]
        public void FaroDePuertoAlbor()
        {
            Assert.That(Lighthouse.X, Is.EqualTo(13.2).Within(1e-9));
            Assert.That(Lighthouse.Z, Is.EqualTo(15.6).Within(1e-9));
            Assert.That(Lighthouse.BaseY, Is.GreaterThan(0), "en tierra, en la isla del puerto");
            Assert.That(Zones.At(Lighthouse.X, Lighthouse.Z), Is.EqualTo("port"));
            Assert.That(Lighthouse.BeamOpacity(0), Is.EqualTo(0), "de día no hay haz");
            Assert.That(Lighthouse.BeamOpacity(1), Is.EqualTo(0.22).Within(1e-12));
            Assert.That(Lighthouse.LampGlow(0), Is.EqualTo(1.5));
            Assert.That(Lighthouse.LampGlow(1), Is.EqualTo(5.5));
            Assert.That(Lighthouse.BeamAngle(10), Is.EqualTo(6).Within(1e-12), "0,6 rad/s");
        }

        // ---------------------------------------------------------------- entorno de los reflejos

        [Test]
        public void EntornoDeEstudio()
        {
            // mirando a cada panel se ve su luz, algo cálida
            foreach (var p in StudioEnv.Panels)
            {
                var c = StudioEnv.Radiance(p.X, p.Y, p.Z);
                Assert.That(c.R, Is.EqualTo(p.I).Within(1e-9));
                Assert.That(c.B, Is.EqualTo(p.I * 0.92).Within(1e-9));
            }
            // el principal tiene 9 × 5 m (y está inclinado hacia el centro)
            var key = StudioEnv.Panels[0];
            Assert.That(StudioEnv.Radiance(key.X, key.Y + 2.4, key.Z).R, Is.EqualTo(1.6), "dentro, 2,4 m por encima");
            Assert.That(StudioEnv.Radiance(key.X, key.Y + 10, key.Z).R, Is.LessThan(0.1), "fuera, 10 m por encima");
            // la tira del techo: a lo largo de x (1,5 m en z); sus puntas, a más de 20 m, quedan tapadas por la esfera
            Assert.That(StudioEnv.Radiance(5, 19, 0).R, Is.EqualTo(0.8));
            Assert.That(StudioEnv.Radiance(10, 19, 0).R, Is.LessThan(0.1), "fuera de la esfera");
            Assert.That(StudioEnv.Radiance(0, 19, 1.5).R, Is.LessThan(0.1));
            // la esfera: oscura abajo, menos oscura arriba (los colores de three, en lineal)
            var down = StudioEnv.Radiance(0, -1, 0); var side = StudioEnv.Radiance(0, 0, 1);
            Assert.That(down.R, Is.EqualTo(StudioEnv.SrgbToLinear(0x15 / 255.0)).Within(1e-9));
            Assert.That(side.R, Is.GreaterThan(down.R));
            Assert.That(StudioEnv.Radiance(0, -1, 0, 2.6).R, Is.EqualTo(down.R * 2.6).Within(1e-9), "la ganancia lo escala todo");
        }

        [Test]
        public void DescubrirLugares()
        {
            var z = new ZoneTracker();
            var port = Geography.Port; var statue = Geography.Statue;
            Assert.That(z.Step(0.5, 1, port.X, port.Z, out var d), Is.True);
            Assert.That(d, Is.Null, "en los primeros segundos no se anuncia (el puerto de salida)");
            Assert.That(z.Discovered, Has.Member("port"));
            Assert.That(z.Step(0.1, 1.1, statue.X, statue.Z, out d), Is.False, "solo mira cada 0,4 s");
            Assert.That(z.Step(0.4, 10, statue.X, statue.Z, out d), Is.True);
            Assert.That((z.Current, d), Is.EqualTo(("statue", "statue")));
            Assert.That(z.Step(0.4, 11, statue.X, statue.Z, out d), Is.False);
            Assert.That(z.Step(0.4, 12, port.X, port.Z, out d) && d == null, Is.True, "volver a un lugar ya visto no lo anuncia");
        }

        // ---------------------------------------------------------------- carta

        [Test]
        public void LaCartaEmpiezaConNiebla()
        {
            var e = NewExpedition();
            Assert.That(e.Chart.FogAt(Geography.Start.X, Geography.Start.Z), Is.EqualTo(0), "la salida está descubierta");
            Assert.That(e.Chart.FogAt(Geography.Port.X, Geography.Port.Z), Is.EqualTo(0), "el puerto también");
            Assert.That(e.Chart.FogAt(100, 100), Is.EqualTo(1));

            var c = new ChartMap();
            c.Reveal(0, 0, 10);
            Assert.That(c.FogAt(0, 0), Is.EqualTo(0));
            Assert.That(c.FogAt(20, 0), Is.EqualTo(1));
            Assert.That(c.FogAt(8, 0), Is.GreaterThan(0).And.LessThan(1), "el borde se difumina");
            Assert.That(c.FogAt(-500, 0), Is.EqualTo(1), "fuera de la carta");

            // navegar descubre alrededor de la barca cada 0,264 s
            Assert.That(c.FogAt(60, 60), Is.EqualTo(1));
            c.Step(0.3, 60, 60);
            Assert.That(c.FogAt(60, 60), Is.EqualTo(0));
        }

        [Test]
        public void AlfilerDeRumbo()
        {
            var c = new ChartMap();
            c.TogglePin(30, -20);
            Assert.That(c.Pin, Is.EqualTo((30.0, -20.0)));
            c.TogglePin(32, -21);
            Assert.That(c.Pin, Is.Null, "tocar cerca lo quita");
            c.TogglePin(30, -20);
            Assert.That(c.Step(0.01, 0, 0), Is.False);
            Assert.That(c.Step(0.01, 27, -18), Is.True, "a menos de 5 m se llega");
            Assert.That(c.Pin, Is.Null);
        }

        [Test]
        public void CuentasDeLaCarta()
        {
            var p = ChartMap.FullPoint(12, -30, 482);
            var w = ChartMap.FullToWorld(p.X, p.Y, 482);
            Assert.That(w.X, Is.EqualTo(12).Within(1e-9));
            Assert.That(w.Z, Is.EqualTo(-30).Within(1e-9));

            // carta pequeña sin girar: el norte (z negativa) queda arriba
            var n = ChartMap.MiniPoint(0, -10, 0, 0, 0, 80);
            Assert.That(n.X, Is.EqualTo(80).Within(1e-9));
            Assert.That(n.Y, Is.LessThan(80));
            var far = ChartMap.ClampToEdge(ChartMap.MiniPoint(500, 0, 0, 0, 0, 80), 80, 8, out bool outside);
            Assert.That(outside, Is.True);
            Assert.That(far.X, Is.EqualTo(152).Within(1e-9));
            Assert.That(ChartMap.MiniNorth(0, 80), Is.EqualTo((80.0, 12.0)));
        }

        // ---------------------------------------------------------------- bitácora

        [Test]
        public void Bitacora()
        {
            var e = NewExpedition();
            var notes = new[] { "primera", "segunda" };
            var log = Logbook.Build(e, notes);
            Assert.That(log.Goals.Count, Is.EqualTo(6));
            Assert.That(log.Goals.All(g => !g.Done), Is.True);
            Assert.That(log.Sites.Select(s => s.Text), Is.All.EqualTo("¿…?"));
            Assert.That(log.Sites.Count, Is.EqualTo(6), "el Pozo Azul no sale");
            Assert.That(log.FoundCount, Is.EqualTo(0));
            Assert.That(log.Catalog.All(c => c.Caption == "¿?"), Is.True);
            Assert.That(log.Notes, Is.Empty);

            e.Zones.Step(1, 1, Geography.Port.X, Geography.Port.Z, out _);
            var first = log.Catalog[0].Def.Id;
            e.Found.Add(first);
            e.NotesRead.Add(1);
            e.Purse.Debt = 0;
            log = Logbook.Build(e, notes);
            Assert.That(log.Goals[0].Done, Is.True, "deuda saldada");
            Assert.That(log.Sites[0].Text, Is.EqualTo("Puerto Albor"));
            Assert.That(log.FoundCount, Is.EqualTo(1));
            Assert.That(log.Catalog[0].Caption, Is.EqualTo(log.Catalog[0].Def.Name));
            Assert.That(log.Notes, Is.EqualTo(new[] { "segunda" }));
            Assert.That(log.Catalog.Any(c => c.Def.IsPartial), Is.False, "los trozos no salen en el catálogo");
        }

        // ---------------------------------------------------------------- animales

        [Test]
        public void SerpientePatrullaLaFosa()
        {
            var s = new SerpentSim();
            Assert.That((s.HeadX, s.HeadY, s.HeadZ), Is.EqualTo((0.0, -10.0, Geography.TrenchLine(0))));
            Assert.That(s.X[29], Is.EqualTo(-29 * SerpentSim.Spacing).Within(1e-9));
            double x0 = s.HeadX, z0 = s.HeadZ;
            s.Step(1, null);
            Assert.That(s.Chase, Is.False);
            Assert.That(Math.Sqrt(Math.Pow(s.HeadX - x0, 2) + Math.Pow(s.HeadZ - z0, 2)), Is.LessThanOrEqualTo(SerpentSim.PatrolSpeed + 1e-9));
            for (int i = 1; i < SerpentSim.Segments; i++)
            {
                // en planta no se estira (en altura sí un poco: el fondo levanta los segmentos, como en el prototipo)
                double l = Math.Sqrt(Math.Pow(s.X[i] - s.X[i - 1], 2) + Math.Pow(s.Z[i] - s.Z[i - 1], 2));
                Assert.That(l, Is.LessThanOrEqualTo(SerpentSim.Spacing + 1e-9), "la cadena no se estira");
            }

            // un buzo a 5 m de la cabeza, en la fosa: lo persigue
            s.Step(0.016, (s.HeadX + 5, s.HeadY, s.HeadZ));
            Assert.That(s.Chase, Is.True);
            Assert.That(s.Jaw, Is.LessThan(-0.2), "boca abierta");
            // lejos de la fosa, no
            s.Step(0.016, (s.HeadX + 5, s.HeadY, s.HeadZ + 13));
            Assert.That(s.Chase, Is.False);
        }

        [Test]
        public void LaSerpienteMuerde()
        {
            var e = NewExpedition();
            var diver = new DiverSim { State = DiverState.Dive, Air = 45, AirMax = 45 };
            var s = e.Serpent;
            diver.X = s.HeadX + 1; diver.Y = s.HeadY - 0.5; diver.Z = s.HeadZ;
            var pick = e.Pickup(e.Field.Spawn("rubi", diver.X, diver.Z), diver);
            Assert.That(pick.Stored, Is.True);

            var ev = e.StepCreatures(0.1, diver);
            Assert.That(ev.Growl && ev.Bitten, Is.True);
            Assert.That(e.Bites, Is.EqualTo(1));
            Assert.That(diver.Air, Is.EqualTo(45 - 45 * 0.35).Within(1e-9));
            Assert.That(Math.Sqrt(diver.Vx * diver.Vx + diver.Vz * diver.Vz), Is.EqualTo(6).Within(1e-9), "sale despedido");
            Assert.That(diver.Vx, Is.GreaterThan(0), "lejos de la cabeza");
            Assert.That(diver.Bite, Is.EqualTo(0.9).Within(1e-9));
            Assert.That(ev.Toast, Does.StartWith("¡La serpiente te embiste! Se te cae "));
            Assert.That(e.Grid.Contains(pick.Item), Is.False);
            Assert.That(ev.Dropped, Is.Not.Null);
            Assert.That(ev.Dropped.X, Is.EqualTo(diver.X + 3).Within(1e-9), "cae a 3 m");
            Assert.That(diver.PickedThisDive, Is.Empty);
            Assert.That(e.Danger, Is.GreaterThan(0));

            // descansa: ni persigue ni vuelve a morder
            ev = e.StepCreatures(0.1, diver);
            Assert.That(ev.Bitten || e.Serpent.Chase, Is.False);
            Assert.That(e.Bites, Is.EqualTo(1));

            // sin nada que perder, solo aire
            var e2 = NewExpedition();
            var d2 = new DiverSim { State = DiverState.Dive, Air = 45, AirMax = 45 };
            d2.X = e2.Serpent.HeadX + 1; d2.Y = e2.Serpent.HeadY - 0.5; d2.Z = e2.Serpent.HeadZ;
            Assert.That(e2.StepCreatures(0.1, d2).Toast, Is.EqualTo("¡La serpiente te embiste! Pierdes aire."));

            // a bordo no hay peligro
            var e3 = NewExpedition();
            var aboard = new DiverSim();
            Assert.That(e3.StepCreatures(0.1, aboard).Bitten, Is.False);
            Assert.That(e3.ScreenDanger(aboard), Is.EqualTo(0));
        }

        [Test]
        public void PocoAireTiñeDeRojo()
        {
            var e = NewExpedition();
            var d = new DiverSim { State = DiverState.Dive, Air = 5, AirMax = 45 };
            Assert.That(e.ScreenDanger(d), Is.EqualTo(0.25).Within(1e-9), "t = 0: 0,25 + 0,2·sen 0");
            d.Air = 20;
            Assert.That(e.ScreenDanger(d), Is.EqualTo(0));
        }

        [Test]
        public void KoiPecesYGaviotas()
        {
            var k = Koi.Pose(0, 0);
            Assert.That(k.X, Is.EqualTo(Geography.Koi.X + 9.5).Within(1e-9));
            Assert.That(k.Z, Is.EqualTo(Geography.Koi.Z).Within(1e-9));
            Assert.That(k.Y, Is.EqualTo(-3.4).Within(1e-9));
            Assert.That(k.Yaw, Is.EqualTo(-Math.PI / 2).Within(1e-9), "nada en círculo hacia +z");
            var k1 = Koi.Pose(1, 0);
            Assert.That(Math.Sqrt(Math.Pow(k1.X - Geography.Koi.X, 2) + Math.Pow((k1.Z - Geography.Koi.Z) / 0.85, 2)), Is.EqualTo(6.5).Within(1e-9));

            var fish = new FishSchools();
            Assert.That(fish.Count, Is.EqualTo(130));
            fish.Step(10, null);
            for (int i = 0; i < fish.Count; i++)
            {
                var c = FishSchools.Center(FishSchools.SchoolOf(i), 10);
                var p = fish.Fish[i];
                Assert.That(Math.Abs(p.X - c.X), Is.LessThanOrEqualTo(2.6 * 1.6 + 1e-9));
                Assert.That(p.Y, Is.LessThanOrEqualTo(-1.2 + 0.6 + 0.15 + 1e-9), "bajo el agua");
            }
            var target = fish.Fish[3];
            fish.Step(10, (target.X + 0.5, target.Z));
            var moved = fish.Fish[3];
            Assert.That(Math.Sqrt(Math.Pow(moved.X - target.X - 0.5, 2) + Math.Pow(moved.Z - target.Z, 2)), Is.EqualTo(FishSchools.ScareRadius).Within(1e-9), "se aparta del buzo");

            var birds = new Birds();
            birds.Step(5);
            for (int i = 0; i < Birds.Count; i++)
            {
                var b = birds.Bird[i];
                var c = Birds.Centers[i % Birds.Centers.Length];
                Assert.That(b.Y, Is.InRange(3.1, 6.4));
                Assert.That(Math.Sqrt(Math.Pow(b.X - c.X, 2) + Math.Pow(b.Z - c.Z, 2)), Is.LessThanOrEqualTo(13 + 1e-9));
                Assert.That(Math.Abs(birds.Flap[i]), Is.LessThanOrEqualTo(0.55 + 1e-9));
            }
        }

        // ---------------------------------------------------------------- efectos

        [Test]
        public void EstelaBurbujasYToque()
        {
            var fx = new Effects();
            var boat = new BoatSim(0, 0, 0) { V = 2 };
            var diver = new DiverSim();
            fx.Step(0.016, boat, diver);
            Assert.That(fx.Foam.AliveCount, Is.EqualTo(2), "una mancha a cada lado de la popa");
            fx.Step(0.016, boat, diver);
            Assert.That(fx.Foam.AliveCount, Is.EqualTo(2), "cada 0,045 s");
            var p = fx.Foam.P[0];
            Assert.That(p.Z, Is.LessThan(0), "detrás de la barca (rumbo 0 mira a +z)");
            Assert.That(Effects.FoamScale(p), Is.GreaterThan(0));
            for (int i = 0; i < 120; i++) fx.Step(0.016, new BoatSim(0, 0, 0), diver);
            Assert.That(fx.Foam.AliveCount, Is.EqualTo(0), "la espuma dura 1,7 s");

            // ráfaga: espuma a proa también
            var fast = new BoatSim(0, 0, 0) { V = 4, Boost = 0.5 };
            var fx2 = new Effects();
            fx2.Step(0.016, fast, diver);
            Assert.That(fx2.Foam.AliveCount, Is.EqualTo(4));

            // burbujas del buzo: suben y se apagan al llegar arriba
            var fx3 = new Effects();
            var down = new DiverSim { State = DiverState.Dive, X = 1, Y = -2, Z = 1 };
            fx3.Step(0.016, new BoatSim(0, 0, 0), down);
            Assert.That(fx3.Bubbles.AliveCount, Is.EqualTo(1));
            var b = fx3.Bubbles.P[0];
            Assert.That(b.Y, Is.GreaterThan(-2 + 0.9));
            down.State = DiverState.Boat;
            for (int i = 0; i < 100; i++) fx3.Step(0.016, new BoatSim(0, 0, 0), down);
            Assert.That(fx3.Bubbles.AliveCount, Is.EqualTo(0));

            // anillo del toque
            fx.Tap(3, 0.12, 4);
            Assert.That(fx.TapOpacity, Is.EqualTo(0.9).Within(1e-9));
            fx.Step(0.5, new BoatSim(0, 0, 0), diver);
            Assert.That(fx.TapOpacity, Is.EqualTo(0.35).Within(1e-9));
            Assert.That(fx.TapScale, Is.EqualTo(1.3).Within(1e-9));
            fx.Step(1, new BoatSim(0, 0, 0), diver);
            Assert.That(fx.TapOpacity, Is.EqualTo(0));

            // chapoteo de una botella
            var fx4 = new Effects();
            fx4.Splash(10, 10);
            Assert.That(fx4.Foam.AliveCount, Is.EqualTo(10));
        }
    }
}
