// Pecio — definiciones de tesoros y reglas de combinación. Sin dependencias de Unity.
// Fuente: Data/Json/items.json y recipes.json (exportados del prototipo).
using System;
using System.Collections.Generic;

namespace Pecio.Data
{
    public enum ItemCategory { GoldSilver, GemsPearls, ArtAntiques, Junk }

    public sealed class ItemDef
    {
        public string Id;
        public string Name;
        public string Description;
        public int GridW = 1;
        public int GridH = 1;
        public int BaseValue;
        public float WeightKg;
        public ItemCategory Category;
        public string SetId;        // null si no forma parte de un conjunto
        public bool IsPartial;      // ánfora o carta a medio unir

        public bool IsSquare => GridW == GridH;
    }

    /// <summary>Pieza con engastes: corona (gemas) e ídolo (perlas).</summary>
    public sealed class SocketRule
    {
        public string Host;
        public string[] Accepts = Array.Empty<string>();
        public int Max;
        public double GemValueMultiplier = 1;   // cada gema montada vale base × esto
        public double FullMultiplier = 1;       // bonus al llenar todos los engastes
        public bool FullRequiresIdentical;      // ídolo: solo con dos perlas iguales
        public bool UniqueGems;                 // corona: no admite dos gemas iguales
        public string FullName;

        public bool CanHold(string id) => Array.IndexOf(Accepts, id) >= 0;
    }

    /// <summary>Conjunto de fragmentos: ánfora, carta.</summary>
    public sealed class SetRule
    {
        public string Id;
        public string[] Parts = Array.Empty<string>();
        public string PartialItem;
        public string ResultItem;
        public double PartialValueMultiplier = 1;
    }

    public sealed class ItemCatalog
    {
        readonly Dictionary<string, ItemDef> items = new Dictionary<string, ItemDef>();
        readonly Dictionary<string, SocketRule> sockets = new Dictionary<string, SocketRule>();
        readonly Dictionary<string, SetRule> sets = new Dictionary<string, SetRule>();
        readonly Dictionary<string, int> stacks = new Dictionary<string, int>();
        readonly List<ItemDef> ordered = new List<ItemDef>();

        /// <summary>Peso que suma cada gema engastada (0,1 kg en el prototipo).</summary>
        public float SocketedGemWeightKg = 0.1f;

        public IReadOnlyList<ItemDef> All => ordered;
        public IEnumerable<SocketRule> SocketRules => sockets.Values;
        public IEnumerable<SetRule> SetRules => sets.Values;

        public void Add(ItemDef d) { items.Add(d.Id, d); ordered.Add(d); }
        public void AddSocketRule(SocketRule r) => sockets.Add(r.Host, r);
        public void AddSetRule(SetRule r) => sets.Add(r.Id, r);
        public void AddStack(string itemId, int max) => stacks.Add(itemId, max);

        public ItemDef Get(string id)
        {
            if (!items.TryGetValue(id, out var d)) throw new KeyNotFoundException($"Tesoro desconocido: '{id}'");
            return d;
        }
        public bool TryGet(string id, out ItemDef d) => items.TryGetValue(id, out d);
        public SocketRule SocketRuleFor(string hostId) => sockets.TryGetValue(hostId, out var r) ? r : null;
        public SetRule SetRuleFor(string setId) => setId != null && sets.TryGetValue(setId, out var r) ? r : null;

        /// <summary>Máximo por casilla; 1 si la pieza no se apila.</summary>
        public int StackMax(string id) => stacks.TryGetValue(id, out var m) ? m : 1;
        public bool IsStackable(string id) => stacks.ContainsKey(id);
    }
}
