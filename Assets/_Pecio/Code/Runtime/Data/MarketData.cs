// Pecio — configuración de la Lonja. Fuente: Data/Json/market.json, recipes.json (limpieza) y loot.json.
using System;
using System.Collections.Generic;

namespace Pecio.Data
{
    public sealed class OrderDef
    {
        public string Id;
        public string Name;
        public string Client;
        public double PriceMultiplier = 1;
        public string[] ItemIds = Array.Empty<string>();
        public int MinGems;     // engastes llenos mínimos (corona, ídolo)
        public int MinCount;    // tamaño mínimo de la pila (doblones)
    }

    /// <summary>Una salida posible al limpiar una concreción. Si hay varios ids, se elige uno al azar.</summary>
    public sealed class LootEntry
    {
        public string[] Ids = Array.Empty<string>();
        public int Count = 1;
        public double Probability;
    }

    public sealed class MarketConfig
    {
        public ItemCategory[] DemandCategories = Array.Empty<ItemCategory>();
        public double DemandMultiplier = 1.3;
        public int OrdersPerDay = 3;
        public List<OrderDef> Orders = new List<OrderDef>();
        public string CleaningItem = "concrecion";
        public int CleaningCost = 40;
        public List<LootEntry> CleaningLoot = new List<LootEntry>();
        public int StartGold;
        public int Debt;

        public OrderDef Order(string id) => Orders.Find(o => o.Id == id);
    }

    /// <summary>
    /// Una mejora de la Lonja (state.js: UPG). Cada nivel es una lista de valores: uno solo (metros, segundos, ×velas,
    /// sonar 0/1) o dos para el maletín (columnas, filas). Hay un coste menos que niveles: el nivel 0 es el de salida.
    /// </summary>
    public sealed class UpgradeDef
    {
        public string Id;
        public string Name;
        public string Description;
        public double[][] Levels = Array.Empty<double[]>();
        public int[] Costs = Array.Empty<int>();

        public int MaxLevel => Levels.Length - 1;
    }
}
