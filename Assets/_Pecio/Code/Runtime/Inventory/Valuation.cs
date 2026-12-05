// Pecio — tasación, peso y nombre visible de una pieza (items.js · valueOf, weightOf, itemName).
using System;
using System.Collections.Generic;
using System.Linq;
using Pecio.Data;

namespace Pecio.Inventory
{
    public sealed class Valuation
    {
        readonly ItemCatalog catalog;
        public Valuation(ItemCatalog catalog) { this.catalog = catalog; }

        /// <summary>Redondeo como Math.round de JS para valores positivos (0,5 hacia arriba).</summary>
        public static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        public int ValueOf(ItemInstance it)
        {
            var d = it.Def;
            if (catalog.IsStackable(d.Id)) return d.BaseValue * it.Count;

            if (d.IsPartial)
            {
                var set = catalog.SetRuleFor(d.SetId);
                double sum = 0;
                foreach (var p in it.Parts) sum += catalog.Get(p).BaseValue;
                return Round(sum * set.PartialValueMultiplier);
            }

            var rule = catalog.SocketRuleFor(d.Id);
            if (rule != null)
            {
                double v = d.BaseValue;
                foreach (var g in it.Gems) v += catalog.Get(g).BaseValue * rule.GemValueMultiplier;
                if (HasFullBonus(it, rule)) v *= rule.FullMultiplier;
                return Round(v);
            }
            return d.BaseValue;
        }

        public static bool IsFull(ItemInstance it, SocketRule rule) => it.Gems.Count >= rule.Max;

        static bool HasFullBonus(ItemInstance it, SocketRule rule)
        {
            if (it.Gems.Count != rule.Max) return false;
            if (!rule.FullRequiresIdentical) return true;
            for (int i = 1; i < it.Gems.Count; i++) if (it.Gems[i] != it.Gems[0]) return false;
            return true;
        }

        public float WeightOf(ItemInstance it)
        {
            if (catalog.IsStackable(it.Id)) return it.Def.WeightKg * it.Count;
            return it.Def.WeightKg + it.Gems.Count * catalog.SocketedGemWeightKg;
        }

        public float TotalWeight(IEnumerable<ItemInstance> items) => items.Sum(i => WeightOf(i));
        public int TotalValue(IEnumerable<ItemInstance> items) => items.Sum(i => ValueOf(i));

        public string DisplayName(ItemInstance it)
        {
            var d = it.Def;
            if (catalog.IsStackable(d.Id))
                return it.Count > 1 ? $"{it.Count} {d.Name.ToLowerInvariant()}" : "1 doblón";   // TODO localización: singular por tabla
            var rule = catalog.SocketRuleFor(d.Id);
            if (rule != null && it.Gems.Count == rule.Max && !string.IsNullOrEmpty(rule.FullName)) return rule.FullName;
            if (d.IsPartial) return $"{d.Name} ({it.Parts.Count}/{catalog.SetRuleFor(d.SetId).Parts.Length})";
            return d.Name;
        }
    }
}
