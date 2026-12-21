// Pecio — los tesoros del fondo y la partida de buceo. La colocación se compara con el prototipo
// (Golden/golden_dive.json · treasures, que genera Tools/golden_dive.mjs ejecutando validSpot, holeSpot y
// spawnCommon de main.js con la misma semilla); coger, excavar, perder y atracar se prueban a mano.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pecio.Boat.Logic;
using Pecio.Core.Logic;
using Pecio.Data;
using Pecio.Data.Json;
using Pecio.Diver.Logic;
using Pecio.Inventory;
using Pecio.Treasure.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class TreasureTests
    {
        // el mundo del prototipo, sin los troncos y las ruinas de después (Obstacles): se compara con lo que él grabó
        [SetUp] public void MundoDelPrototipo() => Pecio.World.Logic.Obstacles.Enabled = false;
        [TearDown] public void MundoDeAhora() => Pecio.World.Logic.Obstacles.Enabled = true;

        static JObject golden;
        static JToken G => (golden ??= JObject.Parse(File.ReadAllText(Path.Combine(TestPaths.PecioRoot, "Code", "Tests", "EditMode", "Golden", "golden_dive.json"))))["treasures"];
        static string Json(string name) => File.ReadAllText(Path.Combine(TestPaths.JsonDir, name));
        static SeabedLootConfig Loot => CatalogJson.LoadSeabedLoot(Json("loot.json"));
        static List<TreasurePlacement> Placements => CatalogJson.LoadPlacements(Json("placements.json"));

        /// <summary>La lista de main.js, con sus coordenadas exactas (placements.json las redondea a centímetros).</summary>
        static List<TreasurePlacement> GoldenPlacements() =>
            G["hand"].Select(h => new TreasurePlacement { Id = (string)h["id"], X = (double)h["x"], Z = (double)h["z"], Buried = (bool)h["buried"], NoteIndex = (int)h["note"] })
            .Concat(G["hole"].Select(h => new TreasurePlacement { Id = (string)h["id"], InBlueHole = true, HoleAngle = (double)h["angle"], HoleLedge = (int)h["ledge"], Buried = (bool)h["buried"] }))
            .ToList();

        [Test]
        public void ManoDelColoso()
        {
            Assert.That(Geography.StatueHand.X, Is.EqualTo((double)G["statueHand"]["x"]).Within(1e-9));
            Assert.That(Geography.StatueHand.Z, Is.EqualTo((double)G["statueHand"]["z"]).Within(1e-9));
        }

        [Test]
        public void SitioValido()
        {
            foreach (var p in G["probes"])
            {
                var (x, z) = TreasureField.ValidSpot((double)p["x"], (double)p["z"]);
                Assert.That(x, Is.EqualTo((double)p["vx"]).Within(1e-9), $"x de ({p["x"]}, {p["z"]})");
                Assert.That(z, Is.EqualTo((double)p["vz"]).Within(1e-9), $"z de ({p["x"]}, {p["z"]})");
            }
        }

        /// <summary>El fondo del principio, pieza a pieza: mismo sitio, giro, fase, montículo y orden que en el prototipo.</summary>
        [Test]
        public void ColocacionComoElPrototipo()
        {
            var field = new TreasureField(new ProtoRandom(12345));
            field.Populate(GoldenPlacements(), Loot);
            foreach (var r in G["respawned"])
                Assert.That(field.SpawnCommon(Loot, (double)r["awayX"], (double)r["awayZ"]) != null, Is.EqualTo((bool)r["made"]));

            var want = G["spawned"].ToList();
            Assert.That(field.Items.Count, Is.EqualTo(want.Count));
            for (int i = 0; i < want.Count; i++)
            {
                var w = want[i]; var it = field.Items[i]; string at = $"#{i} {w["id"]}";
                Assert.That(it.Id, Is.EqualTo((string)w["id"]), at);
                Assert.That(it.X, Is.EqualTo((double)w["x"]).Within(1e-9), at + " x");
                Assert.That(it.Z, Is.EqualTo((double)w["z"]).Within(1e-9), at + " z");
                Assert.That(it.Y, Is.EqualTo((double)w["y"]).Within(1e-5), at + " y");
                Assert.That(it.Rotation, Is.EqualTo((double)w["rot"]).Within(1e-9), at + " giro");
                Assert.That(it.Phase, Is.EqualTo((double)w["ph"]).Within(1e-9), at + " fase");
                Assert.That((it.Buried, it.Hidden, it.Common), Is.EqualTo(((bool)w["buried"], (bool)w["hidden"], (bool)w["common"])), at);
            }
            Assert.That(field.Chest.Id, Is.EqualTo("cofre"));
            Assert.That(field.Chest.Hidden && field.Chest.Buried, Is.True);
        }

        /// <summary>placements.json (lo que carga el juego) es la lista de main.js, salvo el redondeo a centímetros.</summary>
        [Test]
        public void PlacementsJsonCoincide()
        {
            var want = GoldenPlacements(); var got = Placements;
            Assert.That(got.Count, Is.EqualTo(want.Count));
            for (int i = 0; i < want.Count; i++)
            {
                Assert.That((got[i].Id, got[i].Buried, got[i].NoteIndex, got[i].InBlueHole, got[i].HoleLedge), Is.EqualTo((want[i].Id, want[i].Buried, want[i].NoteIndex, want[i].InBlueHole, want[i].HoleLedge)), $"#{i}");
                Assert.That(got[i].X, Is.EqualTo(want[i].X).Within(0.006), $"#{i} x");
                Assert.That(got[i].Z, Is.EqualTo(want[i].Z).Within(0.006), $"#{i} z");
                Assert.That(got[i].HoleAngle, Is.EqualTo(want[i].HoleAngle).Within(1e-12), $"#{i} ángulo");
            }
            // el rubí descansa en la mano del Coloso aunque el JSON redondee su posición
            var field = new TreasureField(new ProtoRandom());
            field.Populate(got, Loot);
            var rubi = field.Items.First(i => i.Id == "rubi");
            Assert.That(rubi.Y, Is.EqualTo(Geography.StatueHandY));
        }

        [Test]
        public void ReponerSueltos()
        {
            var loot = Loot;
            var field = new TreasureField(new ProtoRandom());
            field.Populate(Placements, loot);
            Assert.That(field.CommonCount, Is.EqualTo(loot.MaxAlive));
            Assert.That(field.StepRespawn(0.1, loot, 0, 0), Is.Null, "están todos: no repone");
            Assert.That(field.RespawnTimer, Is.EqualTo(loot.RespawnSeconds));

            field.Remove(field.Items.First(i => i.Common));
            Assert.That(field.RespawnTimer, Is.EqualTo(TreasureField.RespawnAfterPickup), "coger uno adelanta el siguiente");
            Assert.That(field.StepRespawn(9.9, loot, 0, 0), Is.Null);
            var n = field.StepRespawn(0.2, loot, 0, 0);
            Assert.That(n, Is.Not.Null);
            Assert.That(n.Common, Is.True);
            Assert.That(PMath.Hypot(n.X, n.Z), Is.GreaterThan(20), "lejos de la barca");
        }

        // ---------------------------------------------------------------- la partida

        static Expedition NewExpedition(int cols = 6, int rows = 5)
        {
            var t = new TestWorld();
            return new Expedition(t.Catalog, t.MarketConfig, Loot, Placements, cols, rows);
        }

        static DiverSim DiverAt(double x, double z) => new DiverSim { State = DiverState.Dive, X = x, Y = Seabed.HeightAt(x, z), Z = z };

        [Test]
        public void CogerAlMaletin()
        {
            var e = NewExpedition();
            var corona = e.Field.Items.First(i => i.Id == "corona");
            var d = DiverAt(corona.X + 0.5, corona.Z);
            Assert.That(e.Interact(d, BoatSim.AtStart()), Is.EqualTo(InteractResult.PickedUp));
            var o = e.LastPickup;
            Assert.That(o.Stored && o.IsNew && o.Gold, Is.True);
            Assert.That(o.Toast, Does.StartWith("Nuevo en tu catálogo: Corona del Rey Ahogado · 450"));
            Assert.That(e.Grid.Contains(o.Item), Is.True);
            Assert.That(e.Field.Contains(corona), Is.False);
            Assert.That(d.PickedThisDive, Is.EqualTo(new object[] { o.Item }));
            Assert.That(e.CargoKg, Is.EqualTo(1.2).Within(1e-6));

            // un rubí combina con la corona: el aviso lo dice
            var rubi = e.Field.Spawn("rubi", d.X, d.Z);
            var o2 = e.Pickup(rubi, d);
            Assert.That(o2.Mate, Is.SameAs(o.Item));
            Assert.That(o2.Toast, Does.EndWith("Combina con Corona del Rey Ahogado en el maletín (Tab)"));

            var o3 = e.Pickup(e.Field.Spawn("rubi", d.X, d.Z), d);
            Assert.That(o3.IsNew, Is.False);
            Assert.That(o3.Toast, Does.StartWith("Guardado: Rubí"));
        }

        [Test]
        public void NoCabe()
        {
            var e = NewExpedition(2, 2);
            var d = DiverAt(-36, -24);
            Assert.That(e.Pickup(e.Field.Spawn("corona", d.X, d.Z), d).Stored, Is.True);
            var o = e.Pickup(e.Field.Spawn("perla", d.X, d.Z), d);
            Assert.That(o.Stored, Is.False);
            Assert.That(o.Toast, Is.Null);
            Assert.That(e.Grid.Contains(o.Item), Is.False);
            Assert.That(d.PickedThisDive.Last(), Is.SameAs(o.Item));
        }

        [Test]
        public void BotellaConNota()
        {
            var e = NewExpedition();
            var b = e.Field.Items.First(i => i.Id == "botella" && !i.Common);
            Assert.That(b.NoteIndex, Is.EqualTo(0));
            var o = e.Pickup(b, DiverAt(b.X, b.Z));
            Assert.That(o.Item.NoteIndex, Is.EqualTo(0));
        }

        [Test]
        public void ExcavarManteniendo()
        {
            var e = NewExpedition();
            var mound = e.Field.Items.First(i => i.Buried && !i.Hidden);
            var d = DiverAt(mound.X, mound.Z);
            Assert.That(e.Prompt(d, BoatSim.AtStart()), Is.EqualTo("E (mantener) · Excavar el montículo"));
            Assert.That(e.Interact(d, BoatSim.AtStart()), Is.EqualTo(InteractResult.DigStarted));
            for (int i = 0; i < 30; i++) Assert.That(e.StepDig(1 / 60.0, true, d), Is.Null);
            Assert.That(mound.MoundScale, Is.LessThan(1));
            Assert.That(e.StepDig(1 / 60.0, false, d), Is.Null, "soltar E corta");
            Assert.That(e.Field.Digging, Is.Null);

            e.Interact(d, BoatSim.AtStart());
            WorldItem done = null;
            for (int i = 0; i < 80 && done == null; i++) done = e.StepDig(1 / 60.0, true, d);
            Assert.That(done, Is.SameAs(mound));
            Assert.That(mound.Buried, Is.False);
            Assert.That(e.Field.DigTime, Is.GreaterThanOrEqualTo(TreasureField.DigSeconds));
            Assert.That(e.Interact(d, BoatSim.AtStart()), Is.EqualTo(InteractResult.PickedUp));
        }

        [Test]
        public void ExcavarAlLlegarTocando()
        {
            var e = NewExpedition();
            var mound = e.Field.Items.First(i => i.Buried && !i.Hidden);
            var d = DiverAt(mound.X + 0.3, mound.Z);
            Assert.That(e.Reached(mound, d), Is.EqualTo(InteractResult.DigStarted));
            WorldItem done = null;
            for (int i = 0; i < 80 && done == null; i++) done = e.StepDig(1 / 60.0, false, d);
            Assert.That(done, Is.SameAs(mound), "tocado en la pantalla: no hace falta mantener E");
            Assert.That(e.Reached(mound, DiverAt(mound.X + 3, mound.Z)), Is.EqualTo(InteractResult.None), "demasiado lejos");
        }

        [Test]
        public void SinAirePierdeLoUltimo()
        {
            var e = NewExpedition();
            var d = DiverAt(-36, -24);
            var a = e.Pickup(e.Field.Spawn("perla", d.X, d.Z), d).Item;
            var b = e.Pickup(e.Field.Spawn("brujula", d.X, d.Z), d).Item;
            var lost = d.ForcedAscent();
            Assert.That(lost, Is.SameAs(b));
            string msg = e.LoseOnAscent(lost, d, "Te quedas sin aire y la tripulación te iza a bordo.");
            Assert.That(msg, Is.EqualTo("Te quedas sin aire y la tripulación te iza a bordo. Pierdes Brújula de latón en el fondo."));
            Assert.That(e.Grid.Contains(b), Is.False);
            Assert.That(e.Grid.Contains(a), Is.True);
            var back = e.Field.Items.Last();
            Assert.That(back.Instance, Is.SameAs(b), "vuelve la misma pieza");
            Assert.That(e.LoseOnAscent(null, d, "Sin nada."), Is.EqualTo("Sin nada."));

            // al recogerla otra vez es la misma (no una nueva)
            Assert.That(e.Pickup(back, d).Item, Is.SameAs(b));
        }

        [Test]
        public void SinAireEnLaSimulacion()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart(); boat.X = -36; boat.Z = -24; boat.V = 0;
            var d = new DiverSim();
            Assert.That(d.Toggle(boat, 45), Is.EqualTo(DiveToggleResult.Started));
            DiverEvents ev = 0; double t = 0;
            while ((ev & DiverEvents.Landed) == 0) ev = d.Step(0.05, t += 0.05, default, 0, boat, 8, 0);
            var item = e.Pickup(e.Field.Spawn("perla", d.X, d.Z), d).Item;
            while ((ev & DiverEvents.OutOfAir) == 0) ev = d.Step(0.05, t += 0.05, default, 0, boat, 8, 0);
            Assert.That(d.LostOnAscent, Is.SameAs(item));
        }

        [Test]
        public void DevolverAlMar()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            var it = e.Factory.Create("doblones", 3);
            var wi = e.DropToWorld(it, new DiverSim(), boat);
            Assert.That(wi.Instance, Is.SameAs(it));
            Assert.That(PMath.Hypot(wi.X - boat.X, wi.Z - boat.Z), Is.LessThan(13), "junto a la barca (o el fondo válido más cercano)");
        }

        [Test]
        public void LaCartaDescubreElCofre()
        {
            var e = NewExpedition();
            Assert.That(e.Field.Chest.Hidden, Is.True);
            Assert.That(e.Field.Nearest(e.Field.Chest.X, e.Field.Chest.Z, 0.01), Is.Null, "oculto: no se coge");
            Assert.That(e.EarnFlag("corona"), Is.Null);
            Assert.That(e.EarnFlag("carta"), Does.Contain("La Garganta"));
            Assert.That(e.Field.Chest.Hidden, Is.False);
            Assert.That(e.EarnFlag("carta"), Is.Null, "solo una vez");
        }

        [Test]
        public void AtracarEnLaLonja()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart(); var d = new DiverSim();
            Assert.That(Expedition.AtPort(boat, d), Is.True, "la barca sale junto al muelle");
            Assert.That(e.Prompt(d, boat), Is.EqualTo("E · Atracar en la Lonja"));
            boat.V = 2;
            Assert.That(e.Interact(d, boat), Is.EqualTo(InteractResult.TooFastToDock));
            Assert.That(Expedition.CaseOpensAsShop(boat, d), Is.False);
            boat.V = 0.8;
            Assert.That(e.Interact(d, boat), Is.EqualTo(InteractResult.OpenShop));
            Assert.That(boat.V, Is.EqualTo(0));
            Assert.That(Expedition.CaseOpensAsShop(boat, d), Is.True);

            boat.X = -36; boat.Z = -24;
            Assert.That(Expedition.AtPort(boat, d), Is.False);
            Assert.That(e.Interact(d, boat), Is.EqualTo(InteractResult.None));
            Assert.That(e.Purse.Gold, Is.EqualTo(e.Market.Config.StartGold));
        }
    }
}
