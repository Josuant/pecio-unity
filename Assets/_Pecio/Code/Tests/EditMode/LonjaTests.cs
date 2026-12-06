// Pecio — la Lonja (mejoras y deuda), el reloj del día, las botellas a la deriva, el sonar y la boya del cofre.
// Los valores salen de state.js (UPG), items.js (shopClick), main.js (frame, DAY, catchBottle, sonar) y los JSON.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pecio.Boat.Logic;
using Pecio.Core.Logic;
using Pecio.Data;
using Pecio.Data.Json;
using Pecio.Diver.Logic;
using Pecio.Market;
using Pecio.Treasure.Logic;
using Pecio.UI.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class LonjaTests
    {
        static string Json(string name) => File.ReadAllText(Path.Combine(TestPaths.JsonDir, name));
        static List<UpgradeDef> UpgradeDefs => CatalogJson.LoadUpgrades(Json("upgrades.json"));
        static DriftBottleConfig BottleConfig => CatalogJson.LoadDriftBottles(Json("loot.json"), Json("texts.json"));

        static Expedition NewExpedition()
        {
            var t = new TestWorld();
            return new Expedition(t.Catalog, t.MarketConfig, CatalogJson.LoadSeabedLoot(Json("loot.json")), CatalogJson.LoadPlacements(Json("placements.json")),
                upgrades: UpgradeDefs, bottles: BottleConfig);
        }

        static CaseSession ShopFor(Expedition e)
        {
            var s = new CaseSession(e.Catalog, e.Grid, e.Valuation, e.Combine, e.Market, e.Purse) { Upgrades = e.Upgrades };
            s.Open(CaseMode.Shop);
            return s;
        }

        sealed class FixedRandom : IRandomSource
        {
            public double NextDouble() => 0;
            public int NextInt(int maxExclusive) => 0;
        }

        // ---------------------------------------------------------------- mejoras

        [Test]
        public void MejorasDelPrototipo()
        {
            var ups = new Upgrades(UpgradeDefs);
            Assert.That(ups.Defs.Select(d => d.Id), Is.EqualTo(new[] { "case", "hose", "air", "sonar", "sail" }));
            Assert.That(ups.CaseSize, Is.EqualTo((6, 5)));
            Assert.That((ups.HoseLength, ups.AirSeconds, ups.SailMultiplier, ups.HasSonar), Is.EqualTo((8.0, 45.0, 1.0, false)));
            Assert.That(ups.NextCost("case"), Is.EqualTo(400));
            Assert.That(ups.Progress("case"), Is.EqualTo("6×5 → 8×5"));
            Assert.That(ups.Progress("hose"), Is.EqualTo("8 m → 11 m"));
            Assert.That(ups.Progress("air"), Is.EqualTo("45 s → 70 s"));
            Assert.That(ups.Progress("sonar"), Is.EqualTo("No → Instalado"));
            Assert.That(ups.Progress("sail"), Is.EqualTo("×1 → ×1,25"));

            var purse = new Purse { Gold = 2000 };
            Assert.That(ups.TryBuy("sonar", purse), Is.True);
            Assert.That((purse.Gold, ups.HasSonar, ups.IsMax("sonar"), ups.NextCost("sonar")), Is.EqualTo((1500, true, true, -1)));
            Assert.That(ups.Progress("sonar"), Is.EqualTo("Instalado"));
            Assert.That(ups.TryBuy("sonar", purse), Is.False, "ya al máximo");
            Assert.That(ups.TryBuy("hose", purse) && ups.TryBuy("hose", purse), Is.True);
            Assert.That((purse.Gold, ups.HoseLength), Is.EqualTo((450, 14.0)));
            Assert.That(ups.TryBuy("sail", purse), Is.True, "450 justos");
            Assert.That((purse.Gold, ups.SailMultiplier), Is.EqualTo((0, 1.25)));
            Assert.That(ups.TryBuy("sail", purse), Is.False, "el siguiente nivel cuesta 1.000");
        }

        [Test]
        public void ComprarEnLaLonja()
        {
            var e = NewExpedition();
            var s = ShopFor(e);
            var said = new List<CaseFeedback>(); s.Feedback += said.Add;
            string bought = null; s.UpgradeBought += id => bought = id;

            Assert.That(s.Tab, Is.EqualTo(ShopTab.Upgrades), "la Lonja abre en Mejoras");
            e.Purse.Gold = 300;
            s.BuyUpgrade("case");
            Assert.That(said.Last().Sfx, Is.EqualTo(CaseSfx.Deny));
            Assert.That(said.Last().Toast, Is.EqualTo("Te faltan 100 doblones."));
            Assert.That((e.Purse.Gold, e.Grid.Cols), Is.EqualTo((300, 6)));

            e.Purse.Gold = 1000;
            var t = new TestWorld();
            e.Grid.TryPlace(t.Make("lingote"), 4, 4, false);
            s.BuyUpgrade("case");
            Assert.That((e.Purse.Gold, e.Grid.Cols, e.Grid.Rows), Is.EqualTo((600, 8, 5)));
            Assert.That(e.Grid.Items.Count, Is.EqualTo(1), "al crecer no se pierde nada");
            Assert.That(bought, Is.EqualTo("case"));
            Assert.That(said.Last().Toast, Is.EqualTo("Maletín de cuero mejorado."));
            Assert.That(said.Last().Sfx, Is.EqualTo(CaseSfx.Upgrade));

            s.BuyUpgrade("air");
            Assert.That(e.AirSeconds, Is.EqualTo(70));
            s.Close();
            s.BuyUpgrade("sail");
            Assert.That(e.SailMultiplier, Is.EqualTo(1), "fuera de la Lonja no se compra");
        }

        [Test]
        public void ElMaletinSeAbreConLaMejoraComprada()
        {
            var t = new TestWorld();
            var defs = UpgradeDefs;
            var e = new Expedition(t.Catalog, t.MarketConfig, CatalogJson.LoadSeabedLoot(Json("loot.json")), CatalogJson.LoadPlacements(Json("placements.json")),
                caseCols: 3, caseRows: 3, upgrades: defs);
            Assert.That((e.Grid.Cols, e.Grid.Rows), Is.EqualTo((6, 5)), "con mejoras manda el nivel del maletín");
            e.Upgrades.SetLevel("case", 3);
            e.ApplyUpgrades();
            Assert.That((e.Grid.Cols, e.Grid.Rows), Is.EqualTo((10, 6)));
        }

        // ---------------------------------------------------------------- deuda

        [Test]
        public void PagarLaDeuda()
        {
            var e = NewExpedition();
            var s = ShopFor(e);
            int settled = 0; s.DebtSettled += () => settled++;
            var said = new List<CaseFeedback>(); s.Feedback += said.Add;
            Assert.That((e.Purse.Gold, e.Purse.Debt), Is.EqualTo((e.Market.Config.StartGold, 6000)));

            e.Purse.Gold = 1300;
            s.PayDebt(250);
            Assert.That((e.Purse.Gold, e.Purse.Debt), Is.EqualTo((1050, 5750)));
            Assert.That(said.Last().Toast, Is.EqualTo("Pagas 250 al astillero Medusa. Quedan 5.750."));
            s.PayDebt(1000);
            Assert.That((e.Purse.Gold, e.Purse.Debt), Is.EqualTo((50, 4750)));
            s.PayDebt(1000);
            Assert.That((e.Purse.Gold, e.Purse.Debt), Is.EqualTo((0, 4700)), "paga lo que tiene");
            s.PayDebt();
            Assert.That(said.Last().Sfx, Is.EqualTo(CaseSfx.Deny));
            Assert.That(s.DebtPaidFraction, Is.EqualTo(1300.0 / 6000).Within(1e-9));

            e.Purse.Gold = 9000;
            s.PayDebt();
            Assert.That((e.Purse.Gold, e.Purse.Debt), Is.EqualTo((4300, 0)), "todo lo posible: solo lo que se debe");
            Assert.That((settled, s.DebtCleared), Is.EqualTo((1, true)));
            s.PayDebt();
            Assert.That(settled, Is.EqualTo(1), "el recibo final sale una vez");
        }

        // ---------------------------------------------------------------- el día

        [Test]
        public void RelojDelDia()
        {
            var c = new DayClock();
            Assert.That((c.Day, c.Clock, c.Text), Is.EqualTo((1, 0.36, "Día 1 · 08:38")));
            Assert.That(c.IsNight, Is.False);
            Assert.That(c.Step(420 * 0.55), Is.False);
            Assert.That(c.IsNight, Is.True, "a las 21:50 ya es de noche");
            Assert.That(c.Step(420 * 0.1), Is.True, "amanece");
            Assert.That(c.Day, Is.EqualTo(2));
            Assert.That(c.Clock, Is.EqualTo(0.01).Within(1e-9));
            Assert.That(c.IsNight, Is.True, "las 00:14 también");
        }

        [Test]
        public void LuzDelDia()
        {
            var noon = DayClock.Sample(0.5);
            Assert.That((noon.KeyR, noon.KeyG, noon.KeyB), Is.EqualTo((1.0, 1.0, 1.0)));
            Assert.That((noon.KeyIntensity, noon.SkyIntensity, noon.Night, noon.Bright, noon.Caustics), Is.EqualTo((5.0, 0.45, 0.0, 1.05, 1.15)));
            var midnight = DayClock.Sample(0);
            Assert.That((midnight.KeyIntensity, midnight.Night), Is.EqualTo((1.3, 1.0)));
            // a medio camino entre dos filas, la mezcla es suave (smoothstep): 0,5 → 0,5
            var dusk = DayClock.Sample(0.74);
            Assert.That(dusk.KeyIntensity, Is.EqualTo((8.6 + 6.0) / 2 * 0.5).Within(1e-9));
            Assert.That(DayClock.Sample(0.71).KeyIntensity, Is.GreaterThan(dusk.KeyIntensity));
        }

        [Test]
        public void AmaneceConEncargosNuevos()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            var diver = new DiverSim();
            e.Market.SetDay(ItemCategory.ArtAntiques, new string[0]);
            var ev = e.StepWorld(420 * 0.63, boat, diver, boat.X, boat.Z, new FixedRandom());
            Assert.That(ev.NewDay, Is.False);
            ev = e.StepWorld(420 * 0.02, boat, diver, boat.X, boat.Z, new FixedRandom());
            Assert.That(ev.NewDay, Is.True);
            Assert.That(e.Clock.Day, Is.EqualTo(2));
            Assert.That(e.Market.ActiveOrders.Count, Is.EqualTo(e.Market.Config.OrdersPerDay));
        }

        // ---------------------------------------------------------------- botellas

        [Test]
        public void BotellasJson()
        {
            var b = BottleConfig;
            Assert.That((b.Alive, b.SpawnMin, b.SpawnMax, b.DriftSpeed, b.PickupRadius, b.MapChance), Is.EqualTo((3, 30.0, 75.0, 0.35, 2.6, 0.72)));
            Assert.That((b.MapMin, b.MapMax, b.BuriedChance, b.GoldMin, b.GoldMax), Is.EqualTo((14.0, 45.0, 0.6, 40, 120)));
            Assert.That(b.MapTreasures, Has.Length.EqualTo(9));
            Assert.That(b.Notes, Has.Length.EqualTo(5));
        }

        [Test]
        public void SiempreFlotanTresLejosDeLaBarca()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            e.Bottles.Step(0.016, boat.X, boat.Z, true, boat.X, boat.Z, out _);
            Assert.That(e.Bottles.Bottles.Count, Is.EqualTo(3));
            foreach (var b in e.Bottles.Bottles)
            {
                double d = PMath.Hypot(b.X - boat.X, b.Z - boat.Z);
                Assert.That(d, Is.InRange(30.0, 75.0));
                Assert.That(Seabed.HeightAt(b.X, b.Z), Is.LessThan(BottleField.SpawnDeeper));
                Assert.That(Geography.HoleR(b.X, b.Z), Is.GreaterThan(BottleField.HoleClearance));
                Assert.That(PMath.Hypot(b.Dx, b.Dz), Is.EqualTo(0.35).Within(1e-9));
            }
            // a la deriva: se mueven a su velocidad
            var first = e.Bottles.Bottles[0]; double x0 = first.X, dx0 = first.Dx;
            e.Bottles.Step(1, boat.X, boat.Z, true, boat.X, boat.Z, out _);
            Assert.That(first.X, Is.EqualTo(x0 + dx0).Within(1e-9));
        }

        [Test]
        public void RecogerUnaBotella()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            e.Bottles.Step(0.016, boat.X, boat.Z, true, 999, 999, out _);
            var b = e.Bottles.Bottles[0];
            b.Dx = b.Dz = 0;
            // con el buzo abajo no se recoge
            Assert.That(e.Bottles.Step(0.016, b.X, b.Z, false, 999, 999, out _), Is.Null);
            int gold = e.Purse.Gold, items = e.Field.Items.Count;
            var diver = new DiverSim();
            boat.X = b.X; boat.Z = b.Z;
            var ev = e.StepWorld(0.016, boat, diver, 999, 999, new FixedRandom());
            Assert.That(ev.Bottle, Is.Not.Null);
            Assert.That(e.Bottles.Caught, Is.EqualTo(1));
            Assert.That(e.Bottles.Bottles, Does.Not.Contain(b));
            if (ev.Bottle.Treasure != null)
            {
                var wi = ev.Bottle.Treasure;
                Assert.That(e.Field.Items.Count, Is.EqualTo(items + 1));
                Assert.That(wi.FromBottle, Is.True);
                Assert.That(BottleConfig.MapTreasures, Does.Contain(wi.Id));
                Assert.That(e.Bottles.Marks.Single().Item, Is.SameAs(wi));
                Assert.That(ev.Bottle.Toast, Does.StartWith("Una botella con un mapa: «").And.EndWith("Hay una ✕ nueva en tu carta."));
                Assert.That(e.Purse.Gold, Is.EqualTo(gold));
                // al cogerlo, la ✕ se borra
                e.Field.Remove(wi);
                e.Bottles.Step(0.016, boat.X, boat.Z, false, 999, 999, out _);
                Assert.That(e.Bottles.Marks, Is.Empty);
            }
            else
            {
                Assert.That(e.Purse.Gold, Is.EqualTo(gold + ev.Bottle.Gold));
                Assert.That(ev.Bottle.Gold % 10, Is.EqualTo(0));
                Assert.That(ev.Bottle.Gold, Is.InRange(40, 120));
            }
        }

        [Test]
        public void MapaOMonedas()
        {
            int maps = 0, coins = 0;
            var e = NewExpedition();
            for (int i = 0; i < 200; i++)
            {
                var c = e.Bottles.Open(new DriftBottle { X = -20, Z = 40 });
                if (c.Treasure != null)
                {
                    maps++;
                    double d = PMath.Hypot(c.Treasure.X + 20, c.Treasure.Z - 40);
                    Assert.That(d, Is.LessThan(45 + 12.5), "cerca de la botella (ValidSpot puede moverlo un poco)");
                }
                else
                {
                    coins++;
                    Assert.That(c.Toast, Is.EqualTo($"Dentro de la botella, unas monedas: +{c.Gold} doblones."));
                }
            }
            Assert.That(maps, Is.InRange(120, 170), "un 72 % trae mapa");
            Assert.That(coins, Is.EqualTo(200 - maps));
        }

        [Test]
        public void PrimeraBotellaALaVista()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            e.Bottles.Step(0.016, boat.X, boat.Z, true, 999, 999, out bool sighted);
            Assert.That(sighted, Is.False);
            var b = e.Bottles.Bottles[0];
            e.Bottles.Step(0.016, boat.X, boat.Z, true, b.X, b.Z, out sighted);
            Assert.That(sighted && e.Bottles.Seen, Is.True);
            e.Bottles.Step(0.016, boat.X, boat.Z, true, b.X, b.Z, out sighted);
            Assert.That(sighted, Is.False, "solo una vez");
        }

        // ---------------------------------------------------------------- sonar y boya

        [Test]
        public void Sonar()
        {
            var e = NewExpedition();
            var boat = BoatSim.AtStart();
            var diver = new DiverSim();
            Assert.That(e.Sonar(diver, boat), Is.EqualTo("Necesitas el sonar de latón (Lonja)."));

            e.Upgrades.SetLevel("sonar", 1);
            var near = e.Field.Items.Where(i => !i.Hidden && PMath.Hypot(i.X - boat.X, i.Z - boat.Z) < 26).ToList();
            string msg = e.Sonar(diver, boat);
            Assert.That(msg, Is.EqualTo(near.Count == 0 ? "Silencio en el sonar." : $"El sonar devuelve {near.Count} eco{(near.Count > 1 ? "s" : "")}."));
            Assert.That(near.All(i => i.Sonar == TreasureField.SonarEcho), Is.True);
            Assert.That((e.SonarX, e.SonarZ, e.SonarAge, e.SonarWait), Is.EqualTo((boat.X, boat.Z, 0.0, 6.0)));
            Assert.That(e.Sonar(diver, boat), Is.Null, "recargando");

            e.StepWorld(6, boat, diver, boat.X, boat.Z, new FixedRandom());
            Assert.That(e.SonarWait, Is.EqualTo(0));
            Assert.That(near.All(i => i.Sonar == TreasureField.SonarEcho - 6), Is.True, "el eco se apaga");
            Assert.That(e.Sonar(diver, boat), Is.Not.Null);
        }

        [Test]
        public void ElSonarNoDelataElCofreEscondido()
        {
            var e = NewExpedition();
            var chest = e.Field.Chest;
            Assert.That(e.Field.Ping(chest.X, chest.Z), Is.GreaterThanOrEqualTo(0));
            Assert.That(chest.Sonar, Is.EqualTo(0));
            Assert.That(e.MapRevealed, Is.False);
            e.EarnFlag("carta");
            Assert.That(e.MapRevealed, Is.True);
            e.Field.Ping(chest.X, chest.Z);
            Assert.That(chest.Sonar, Is.GreaterThan(0));
        }

        [Test]
        public void BoyaRojaSobreElCofre()
        {
            var (x, z) = Geography.ChestBuoy;
            Assert.That(x, Is.EqualTo(19.5));
            Assert.That(z, Is.EqualTo(Geography.TrenchLine(18) + 1.5));
            var port = Geography.PortBuoys;
            Assert.That(port, Has.Length.EqualTo(2));
            Assert.That(port[0], Is.EqualTo((Geography.DockPoint.X - 3.5, Geography.DockPoint.Z + 2.5)));
        }

        [Test]
        public void ContarInmersiones()
        {
            var e = NewExpedition();
            e.CountDive(); e.CountDive();
            Assert.That(e.Dives, Is.EqualTo(2));
        }
    }
}
