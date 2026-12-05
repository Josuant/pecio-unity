// Pecio — la Lonja: demanda del día, encargos, precios, vender, limpiar concreciones y pagar la deuda
// (items.js · newDay, priceOf, sellOne, act('sellall' | 'clean'), shopClick pay/junk).
using System;
using System.Collections.Generic;
using System.Linq;
using Pecio.Data;
using Pecio.Inventory;

namespace Pecio.Market
{
    /// <summary>Azar inyectable: en el juego, System.Random con semilla; en las pruebas, valores fijos.</summary>
    public interface IRandomSource
    {
        double NextDouble();
        int NextInt(int maxExclusive);
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random rng;
        public SystemRandomSource(int seed) { rng = new Random(seed); }
        public double NextDouble() => rng.NextDouble();
        public int NextInt(int maxExclusive) => rng.Next(maxExclusive);
    }

    /// <summary>Bolsa del jugador. En el juego vive dentro de GameState.</summary>
    public sealed class Purse
    {
        public int Gold;
        public int Debt;
        public int Earned;
        public int Sold;
    }

    public readonly struct PriceQuote
    {
        public readonly int Price;
        public readonly OrderDef Order;     // encargo que se cumple, o null
        public readonly bool DemandApplied; // la categoría es la demanda del día
        public PriceQuote(int price, OrderDef order, bool demand) { Price = price; Order = order; DemandApplied = demand; }
    }

    public sealed class MarketService
    {
        readonly MarketConfig cfg;
        readonly Valuation valuation;
        readonly ItemFactory factory;
        readonly List<string> activeOrders = new List<string>();

        public ItemCategory Demand { get; private set; }
        public IReadOnlyList<string> ActiveOrders => activeOrders;
        public MarketConfig Config => cfg;

        public MarketService(MarketConfig cfg, Valuation valuation, ItemFactory factory)
        {
            this.cfg = cfg; this.valuation = valuation; this.factory = factory;
        }

        /// <summary>Nuevo día: una categoría en demanda y N encargos distintos al azar.</summary>
        public void NewDay(IRandomSource rng)
        {
            Demand = cfg.DemandCategories[rng.NextInt(cfg.DemandCategories.Length)];
            var pool = cfg.Orders.Select(o => o.Id).ToList();
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.NextInt(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); } // Fisher-Yates
            activeOrders.Clear();
            activeOrders.AddRange(pool.Take(cfg.OrdersPerDay));
        }

        /// <summary>Fija el día a mano (pruebas, guardado).</summary>
        public void SetDay(ItemCategory demand, IEnumerable<string> orders)
        {
            Demand = demand;
            activeOrders.Clear();
            activeOrders.AddRange(orders);
        }

        public static bool Matches(OrderDef o, ItemInstance it) =>
            Array.IndexOf(o.ItemIds, it.Id) >= 0 && it.Gems.Count >= o.MinGems && (o.MinCount == 0 || it.Count >= o.MinCount);

        public PriceQuote Quote(ItemInstance it) => Quote(it, activeOrders);

        PriceQuote Quote(ItemInstance it, IReadOnlyList<string> orders)
        {
            bool demand = it.Def.Category == Demand;
            double m = demand ? cfg.DemandMultiplier : 1;
            OrderDef best = null;
            foreach (var id in orders)
            {
                var o = cfg.Order(id);
                if (o != null && Matches(o, it) && (best == null || o.PriceMultiplier > best.PriceMultiplier)) best = o;
            }
            if (best != null) m *= best.PriceMultiplier;
            return new PriceQuote(Valuation.Round(valuation.ValueOf(it) * m), best, demand);
        }

        /// <summary>Vende una pieza del maletín (o de la mano: entonces no está en la cuadrícula). Cumple el encargo si lo hay.</summary>
        public PriceQuote Sell(ItemInstance it, InventoryGrid grid, Purse purse)
        {
            var q = Quote(it);
            purse.Gold += q.Price; purse.Earned += q.Price; purse.Sold++;
            if (q.Order != null) activeOrders.Remove(q.Order.Id);
            grid.Remove(it);
            return q;
        }

        /// <summary>Lo que darán por todo el maletín, contando que cada encargo solo se cumple una vez.</summary>
        public int PreviewSellAll(InventoryGrid grid)
        {
            var orders = activeOrders.ToList();
            int total = 0;
            foreach (var it in grid.Items)
            {
                var q = Quote(it, orders);
                total += q.Price;
                if (q.Order != null) orders.Remove(q.Order.Id);
            }
            return total;
        }

        public int SellAll(InventoryGrid grid, Purse purse)
        {
            int total = 0;
            foreach (var it in grid.Items.ToList()) total += Sell(it, grid, purse).Price;
            return total;
        }

        /// <summary>Vende la chatarra (menos las concreciones, que se pueden limpiar). Como en el prototipo, no cuenta como piezas vendidas.</summary>
        public int SellJunk(InventoryGrid grid, Purse purse)
        {
            int sum = 0;
            foreach (var it in grid.Items.Where(i => i.Def.Category == ItemCategory.Junk && i.Id != cfg.CleaningItem).ToList())
            {
                sum += Quote(it).Price;
                grid.Remove(it);
            }
            purse.Gold += sum; purse.Earned += sum;
            return sum;
        }

        /// <summary>
        /// Limpia una concreción: cobra y devuelve lo que había dentro. No la quita del maletín ni coloca el resultado:
        /// eso lo hace el llamador (en el prototipo ocupa el hueco de la concreción si cabe).
        /// </summary>
        public bool TryClean(ItemInstance concretion, Purse purse, IRandomSource rng, out ItemInstance found)
        {
            found = null;
            if (concretion.Id != cfg.CleaningItem || purse.Gold < cfg.CleaningCost) return false;
            purse.Gold -= cfg.CleaningCost;

            double r = rng.NextDouble(), acc = 0;
            var pick = cfg.CleaningLoot[cfg.CleaningLoot.Count - 1];
            foreach (var e in cfg.CleaningLoot)
            {
                acc += e.Probability;
                if (r < acc) { pick = e; break; }
            }
            var id = pick.Ids.Length == 1 ? pick.Ids[0] : pick.Ids[rng.NextInt(pick.Ids.Length)];
            found = factory.Create(id, pick.Count);
            return true;
        }

        /// <summary>Paga hasta «amount» de la deuda con el oro que haya. Devuelve lo pagado.</summary>
        public static int PayDebt(Purse purse, int amount)
        {
            int v = Math.Min(amount, Math.Min(purse.Debt, purse.Gold));
            if (v <= 0) return 0;
            purse.Gold -= v; purse.Debt -= v;
            return v;
        }
    }
}
