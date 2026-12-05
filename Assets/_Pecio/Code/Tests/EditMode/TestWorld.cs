// Pecio — utilidades de prueba: carga los JSON reales del proyecto y monta los servicios.
using System;
using System.IO;
using Pecio.Data;
using Pecio.Data.Json;
using Pecio.Inventory;
using Pecio.Market;

namespace Pecio.Tests
{
    public static class TestPaths
    {
        /// <summary>Sube desde el directorio actual (en Unity, la raíz del proyecto) hasta encontrar Assets/_Pecio.</summary>
        public static string PecioRoot
        {
            get
            {
                foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                    for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                    {
                        var p = Path.Combine(d.FullName, "Assets", "_Pecio");
                        if (Directory.Exists(p)) return p;
                    }
                throw new DirectoryNotFoundException("No encuentro Assets/_Pecio desde " + Directory.GetCurrentDirectory());
            }
        }
        public static string JsonDir => Path.Combine(PecioRoot, "Data", "Json");
        public static string GoldenFile => Path.Combine(PecioRoot, "Code", "Tests", "EditMode", "Golden", "golden_case.json");
    }

    /// <summary>Todo lo necesario para una prueba, recién cargado (sin estado compartido entre pruebas).</summary>
    public sealed class TestWorld
    {
        static ItemCatalog cachedCatalog;
        static MarketConfig cachedMarket;

        public readonly ItemCatalog Catalog;
        public readonly MarketConfig MarketConfig;
        public readonly ItemFactory Factory;
        public readonly Valuation Valuation;
        public readonly CombineSystem Combine;
        public readonly MarketService Market;
        public readonly InventoryGrid Grid;

        public TestWorld(int cols = 6, int rows = 5)
        {
            if (cachedCatalog == null) (cachedCatalog, cachedMarket) = CatalogJson.LoadFolder(TestPaths.JsonDir);
            Catalog = cachedCatalog;          // solo lectura: se puede compartir
            MarketConfig = cachedMarket;
            Factory = new ItemFactory(Catalog);
            Valuation = new Valuation(Catalog);
            Combine = new CombineSystem(Catalog, Factory);
            Market = new MarketService(MarketConfig, Valuation, Factory);
            Grid = new InventoryGrid(cols, rows);
        }

        public ItemInstance Make(string id, int count = 1, string[] gems = null, string[] parts = null) => Factory.Create(id, count, gems, parts);

        public ItemInstance Put(string id, int x, int y, bool rotated = false, int count = 1, string[] gems = null)
        {
            var it = Make(id, count, gems);
            if (!Grid.TryPlace(it, x, y, rotated)) throw new InvalidOperationException($"{id} no cabe en ({x},{y})");
            return it;
        }
    }

    /// <summary>Azar con valores fijos, para pruebas deterministas.</summary>
    public sealed class FixedRandom : IRandomSource
    {
        readonly double[] doubles; readonly int[] ints; int di, ii;
        public FixedRandom(double[] doubles = null, int[] ints = null) { this.doubles = doubles ?? new[] { 0.0 }; this.ints = ints ?? new[] { 0 }; }
        public double NextDouble() => doubles[di++ % doubles.Length];
        public int NextInt(int maxExclusive) => ints[ii++ % ints.Length] % maxExclusive;
    }
}
