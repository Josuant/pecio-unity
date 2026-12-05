using System.Linq;
using NUnit.Framework;
using Pecio.UI.Logic;

namespace Pecio.Tests
{
    public class ItemMonogramsTests
    {
        [Test]
        public void NingunaInicialSeRepiteEnElCatalogoReal()
        {
            var labels = ItemMonograms.Build(new TestWorld(6, 5).Catalog.All);
            var repes = labels.GroupBy(kv => kv.Value.ToLowerInvariant()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.That(repes, Is.Empty);
            Assert.That(labels.Values.All(v => v.Length <= 4), Is.True, string.Join(", ", labels.Values));
        }

        [Test]
        public void PreferidasYDesempates()
        {
            Assert.That(ItemMonograms.Candidates("Perla negra")[0], Is.EqualTo("PN"));
            Assert.That(ItemMonograms.Candidates("Doblones")[0], Is.EqualTo("Do"));
            Assert.That(ItemMonograms.Candidates("Trozo de carta (II)")[0], Is.EqualTo("TC2"));
            var l = ItemMonograms.Build(new[]
            {
                new Pecio.Data.ItemDef { Id = "a", Name = "Corona del Rey Ahogado" },
                new Pecio.Data.ItemDef { Id = "b", Name = "Cofre del Rey Ahogado" },
                new Pecio.Data.ItemDef { Id = "c", Name = "Cuello de ánfora" },
                new Pecio.Data.ItemDef { Id = "d", Name = "Cuerpo de ánfora" },
            });
            Assert.That((l["a"], l["b"], l["c"], l["d"]), Is.EqualTo(("Cor", "Cof", "Cuel", "Cuer")));
        }
    }
}
