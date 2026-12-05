// Pecio — paridad con el prototipo: cada caso de golden_case.json se calculó con items.js
// (Tools/golden_cases.mjs). Si una regla cambia a propósito, se regenera el archivo y se explica en el commit.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pecio.Data;
using Pecio.Inventory;

namespace Pecio.Tests
{
    public class GoldenParityTests
    {
        static JObject golden;
        static JObject Golden => golden ??= JObject.Parse(File.ReadAllText(TestPaths.GoldenFile));

        static string Label(JToken s)
        {
            var extra = new List<string>();
            if ((int)s["count"] > 1) extra.Add("×" + (int)s["count"]);
            if (s["gems"].Any()) extra.Add("g:" + string.Join("+", s["gems"]));
            if (s["parts"].Any()) extra.Add("p:" + string.Join("+", s["parts"]));
            return (string)s["id"] + (extra.Count > 0 ? "[" + string.Join(" ", extra) + "]" : "");
        }

        static ItemInstance Build(TestWorld w, JToken s) =>
            w.Make((string)s["id"], (int)s["count"], s["gems"].Select(x => (string)x).ToArray(), s["parts"].Select(x => (string)x).ToArray());

        public static IEnumerable<TestCaseData> ValueCases() =>
            Golden["values"].Select(c => new TestCaseData(c).SetName("Valor " + Label(c["item"])));
        public static IEnumerable<TestCaseData> PriceCases() =>
            Golden["prices"].Select(c => new TestCaseData(c).SetName($"Precio {Label(c["item"])} · {(string)c["demand"]} · [{string.Join(",", c["orders"])}]"));
        public static IEnumerable<TestCaseData> ComboCases() =>
            Golden["combos"].Select(c => new TestCaseData(c).SetName($"Combinar {Label(c["held"])} sobre {Label(c["target"])}"));
        public static IEnumerable<TestCaseData> PlacementCases() =>
            Golden["placement"].Select(c => new TestCaseData(c).SetName($"Autocolocar en {(int)c["cols"]}×{(int)c["rows"]}"));

        [TestCaseSource(nameof(ValueCases))]
        public void ValorPesoYNombre(JToken c)
        {
            var w = new TestWorld();
            var it = Build(w, c["item"]);
            Assert.That(w.Valuation.ValueOf(it), Is.EqualTo((int)c["value"]), "valor");
            Assert.That(w.Valuation.WeightOf(it), Is.EqualTo((float)c["weightKg"]).Within(1e-4), "peso");
            Assert.That(w.Valuation.DisplayName(it), Is.EqualTo((string)c["name"]), "nombre");
        }

        [TestCaseSource(nameof(PriceCases))]
        public void PrecioEnLaLonja(JToken c)
        {
            var w = new TestWorld();
            w.Market.SetDay((ItemCategory)System.Enum.Parse(typeof(ItemCategory), (string)c["demand"]), c["orders"].Select(x => (string)x));
            var q = w.Market.Quote(Build(w, c["item"]));
            Assert.That(q.Price, Is.EqualTo((int)c["price"]), "precio");
            Assert.That(q.Order?.Id, Is.EqualTo((string)c["order"]), "encargo");
            Assert.That(q.DemandApplied, Is.EqualTo((bool)c["demandApplied"]), "demanda");
        }

        [TestCaseSource(nameof(ComboCases))]
        public void TipoDeCombinacion(JToken c)
        {
            var w = new TestWorld();
            var kind = w.Combine.Check(Build(w, c["held"]), Build(w, c["target"]));
            Assert.That(kind.ToString(), Is.EqualTo((string)c["kind"]));
        }

        [TestCaseSource(nameof(PlacementCases))]
        public void AutocolocacionEnOrden(JToken c)
        {
            var w = new TestWorld((int)c["cols"], (int)c["rows"]);
            foreach (var s in c["sequence"])
            {
                var it = w.Make((string)s["id"]);
                bool ok = w.Grid.AutoPlace(it);
                Assert.That(ok, Is.EqualTo((bool)s["placed"]), $"{s["id"]} colocado");
                if (!ok) continue;
                Assert.That((it.X, it.Y, it.Rotated), Is.EqualTo(((int)s["x"], (int)s["y"], (bool)s["rotated"])), $"{s["id"]} posición");
            }
        }
    }
}
