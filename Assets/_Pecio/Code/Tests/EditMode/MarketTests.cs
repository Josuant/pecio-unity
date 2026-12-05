using System.Linq;
using NUnit.Framework;
using Pecio.Data;
using Pecio.Market;

namespace Pecio.Tests
{
    public class MarketTests
    {
        [Test]
        public void LaDemandaDelDiaMultiplicaPor1_3()
        {
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.GoldSilver, new string[0]);
            var q = w.Market.Quote(w.Make("lingote"));
            Assert.That(q.Price, Is.EqualTo(338)); // 260 × 1,3
            Assert.That(q.DemandApplied, Is.True);
        }

        [Test]
        public void SeAplicaElMejorEncargoYDemandaALaVez()
        {
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.GoldSilver, new[] { "corona", "gema" });
            var q = w.Market.Quote(w.Make("corona", gems: new[] { "rubi", "zafiro" }));
            Assert.That(q.Order.Id, Is.EqualTo("corona"));
            Assert.That(q.Price, Is.EqualTo((int)System.Math.Round(975 * 1.3 * 1.35, System.MidpointRounding.AwayFromZero)));
        }

        [Test]
        public void ElEncargoDeCoronaPideDosGemas()
        {
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.Junk, new[] { "corona" });
            Assert.That(w.Market.Quote(w.Make("corona", gems: new[] { "rubi" })).Order, Is.Null);
        }

        [Test]
        public void VenderCumpleElEncargoUnaSolaVez()
        {
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.Junk, new[] { "negra" });
            var a = w.Put("perla_negra", 0, 0);
            var b = w.Put("perla_negra", 1, 0);
            var purse = new Purse();
            var qa = w.Market.Sell(a, w.Grid, purse);
            var qb = w.Market.Sell(b, w.Grid, purse);
            Assert.That(qa.Price, Is.EqualTo(512)); // 320 × 1,6
            Assert.That(qb.Price, Is.EqualTo(320));
            Assert.That(purse.Gold, Is.EqualTo(832));
            Assert.That(purse.Sold, Is.EqualTo(2));
            Assert.That(w.Market.ActiveOrders, Is.Empty);
            Assert.That(w.Grid.Items, Is.Empty);
        }

        [Test]
        public void LaVistaPreviaDeVenderTodoCoincideConLoQueSeCobra()
        {
            // En el prototipo la vista previa contaba el encargo dos veces (512 + 512). Aquí se corrige.
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.Junk, new[] { "negra" });
            w.Put("perla_negra", 0, 0);
            w.Put("perla_negra", 1, 0);
            int preview = w.Market.PreviewSellAll(w.Grid);
            Assert.That(w.Market.ActiveOrders.Count, Is.EqualTo(1), "la vista previa no consume encargos");
            var purse = new Purse();
            Assert.That(w.Market.SellAll(w.Grid, purse), Is.EqualTo(preview));
            Assert.That(preview, Is.EqualTo(832));
        }

        [Test]
        public void VenderChatarraNoTocaLasConcreciones()
        {
            var w = new TestWorld();
            w.Market.SetDay(ItemCategory.GoldSilver, new string[0]);
            w.Put("bota", 0, 0);
            w.Put("botella", 1, 0);
            var conc = w.Put("concrecion", 2, 0);
            w.Put("perla", 4, 0);
            var purse = new Purse();
            Assert.That(w.Market.SellJunk(w.Grid, purse), Is.EqualTo(15)); // 3 + 12
            Assert.That(w.Grid.Items.Select(i => i.Id), Is.EquivalentTo(new[] { "concrecion", "perla" }));
            Assert.That(w.Grid.Contains(conc), Is.True);
            Assert.That(purse.Sold, Is.EqualTo(0));
        }

        [TestCase(0.00, "doblones", 3)]
        [TestCase(0.29, "doblones", 3)]
        [TestCase(0.30, "perla", 1)]
        [TestCase(0.70, "brujula", 1)]
        [TestCase(0.85, "perla_negra", 1)]
        [TestCase(0.95, "bota", 1)]
        public void LimpiarUnaConcrecion(double roll, string expected, int count)
        {
            var w = new TestWorld();
            var purse = new Purse { Gold = 100 };
            Assert.That(w.Market.TryClean(w.Make("concrecion"), purse, new FixedRandom(new[] { roll }), out var found), Is.True);
            Assert.That(found.Id, Is.EqualTo(expected));
            Assert.That(found.Count, Is.EqualTo(count));
            Assert.That(purse.Gold, Is.EqualTo(60));
        }

        [Test]
        public void LaGemaDeLaConcrecionSeEligeAlAzar()
        {
            var w = new TestWorld();
            var purse = new Purse { Gold = 100 };
            w.Market.TryClean(w.Make("concrecion"), purse, new FixedRandom(new[] { 0.5 }, new[] { 2 }), out var found);
            Assert.That(found.Id, Is.EqualTo("esmeralda"));
        }

        [Test]
        public void SinOroNoSeLimpia()
        {
            var w = new TestWorld();
            var purse = new Purse { Gold = 39 };
            Assert.That(w.Market.TryClean(w.Make("concrecion"), purse, new FixedRandom(), out var found), Is.False);
            Assert.That(found, Is.Null);
            Assert.That(purse.Gold, Is.EqualTo(39));
        }

        [Test]
        public void UnDiaNuevoTraeTresEncargosDistintos()
        {
            var w = new TestWorld();
            w.Market.NewDay(new SystemRandomSource(7));
            Assert.That(w.Market.ActiveOrders.Count, Is.EqualTo(3));
            Assert.That(w.Market.ActiveOrders.Distinct().Count(), Is.EqualTo(3));
            Assert.That(w.MarketConfig.DemandCategories, Does.Contain(w.Market.Demand));
        }

        [Test]
        public void PagarLaDeudaConElOroQueHay()
        {
            var purse = new Purse { Gold = 700, Debt = 6000 };
            Assert.That(MarketService.PayDebt(purse, 1000), Is.EqualTo(700));
            Assert.That((purse.Gold, purse.Debt), Is.EqualTo((0, 5300)));
            purse.Gold = 9000;
            Assert.That(MarketService.PayDebt(purse, int.MaxValue), Is.EqualTo(5300));
            Assert.That(purse.Debt, Is.EqualTo(0));
            Assert.That(MarketService.PayDebt(purse, 100), Is.EqualTo(0));
        }

        [Test]
        public void LaConfiguracionSaleDelJson()
        {
            var w = new TestWorld();
            Assert.That(w.MarketConfig.Orders.Count, Is.EqualTo(9));
            Assert.That(w.MarketConfig.CleaningCost, Is.EqualTo(40));
            Assert.That((w.MarketConfig.StartGold, w.MarketConfig.Debt), Is.EqualTo((120, 6000)));
            Assert.That(w.MarketConfig.CleaningLoot.Sum(e => e.Probability), Is.EqualTo(1.0).Within(1e-9));
        }
    }
}
