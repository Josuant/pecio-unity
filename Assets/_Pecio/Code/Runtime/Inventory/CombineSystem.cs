// Pecio — combinar piezas: apilar doblones, engastar gemas y perlas, unir fragmentos (items.js · combo, doCombine).
// Convención: «held» es la pieza que el jugador lleva en la mano (fuera de la cuadrícula) y «target» la que está en
// la cuadrícula y sobre la que la suelta.
using System.Linq;
using Pecio.Data;

namespace Pecio.Inventory
{
    public enum CombineKind { None, Stack, SocketIntoTarget, SocketIntoHeld, Set }

    public enum CombineDenial { None, NotCombinable, GemAlreadySet, NoFreeSocket, NoRoomForResult }

    public sealed class CombineResult
    {
        public CombineKind Kind;
        public CombineDenial Denial;
        /// <summary>Lo que queda en la mano después (resto de una pila, o el anfitrión si se engastó en él). Null si nada.</summary>
        public ItemInstance Held;
        /// <summary>La pieza que cambió o se creó (la pila, el anfitrión con la gema, la pieza unida).</summary>
        public ItemInstance Result;
        /// <summary>Se completó algo: corona o ídolo con todos los engastes, o el conjunto entero.</summary>
        public bool Completed;
        /// <summary>Gema o fragmento usado (para avisos y telemetría).</summary>
        public string Consumed;

        public bool Ok => Denial == CombineDenial.None;
    }

    public sealed class CombineSystem
    {
        readonly ItemCatalog catalog;
        readonly ItemFactory factory;

        public CombineSystem(ItemCatalog catalog, ItemFactory factory) { this.catalog = catalog; this.factory = factory; }

        /// <summary>Qué pasaría al soltar «held» sobre «target». No comprueba engastes llenos ni repetidos: eso lo dice TryCombine.</summary>
        public CombineKind Check(ItemInstance held, ItemInstance target)
        {
            if (held.Id == target.Id && catalog.IsStackable(held.Id))
                return target.Count < catalog.StackMax(target.Id) ? CombineKind.Stack : CombineKind.None;

            var tr = catalog.SocketRuleFor(target.Id);
            if (tr != null && tr.CanHold(held.Id)) return CombineKind.SocketIntoTarget;
            var hr = catalog.SocketRuleFor(held.Id);
            if (hr != null && hr.CanHold(target.Id)) return CombineKind.SocketIntoHeld;

            var hs = held.Def.SetId;
            if (hs != null && hs == target.Def.SetId && !held.PartsOrSelf.Intersect(target.PartsOrSelf).Any()) return CombineKind.Set;
            return CombineKind.None;
        }

        /// <summary>¿Hay alguna pieza en el maletín con la que esta se pueda combinar? (aviso de «Vender todo»).</summary>
        public bool HasPartnerIn(InventoryGrid grid, ItemInstance it) =>
            grid.Items.Any(o => o != it && (Check(it, o) != CombineKind.None || Check(o, it) != CombineKind.None));

        public CombineResult TryCombine(ItemInstance held, ItemInstance target, InventoryGrid grid)
        {
            var kind = Check(held, target);
            var res = new CombineResult { Kind = kind, Held = held };
            switch (kind)
            {
                case CombineKind.Stack:
                {
                    int max = catalog.StackMax(target.Id), total = held.Count + target.Count;
                    target.Count = total < max ? total : max;
                    int rest = total - target.Count;
                    if (rest > 0) held.Count = rest; else res.Held = null;
                    res.Result = target;
                    res.Completed = target.Count == max;
                    return res;
                }
                case CombineKind.SocketIntoTarget:
                case CombineKind.SocketIntoHeld:
                {
                    bool intoTarget = kind == CombineKind.SocketIntoTarget;
                    var host = intoTarget ? target : held;
                    var gem = intoTarget ? held : target;
                    var rule = catalog.SocketRuleFor(host.Id);
                    if (rule.UniqueGems && host.Gems.Contains(gem.Id)) return Deny(res, CombineDenial.GemAlreadySet);
                    if (host.Gems.Count >= rule.Max) return Deny(res, CombineDenial.NoFreeSocket);

                    host.Gems.Add(gem.Id);
                    if (intoTarget) res.Held = null;      // la gema que llevabas queda montada
                    else grid.Remove(gem);                // la gema estaba en el maletín
                    res.Result = host;
                    res.Consumed = gem.Id;
                    res.Completed = host.Gems.Count == rule.Max;
                    return res;
                }
                case CombineKind.Set:
                {
                    var set = catalog.SetRuleFor(held.Def.SetId);
                    var parts = held.PartsOrSelf.Concat(target.PartsOrSelf).ToList();
                    bool full = parts.Count == set.Parts.Length;
                    var made = full ? factory.Create(set.ResultItem) : factory.Create(set.PartialItem, parts: parts);

                    int x = target.X, y = target.Y; bool r = target.Rotated;
                    grid.Remove(target);
                    made.Rotated = r;
                    bool placed = grid.TryPlace(made, x, y, r) || grid.TryPlace(made, x, y, !r) || grid.AutoPlace(made);
                    if (!placed)
                    {
                        grid.TryPlace(target, x, y, r);   // vuelve a su sitio: lo acabamos de quitar
                        return Deny(res, CombineDenial.NoRoomForResult);
                    }
                    res.Held = null;
                    res.Result = made;
                    res.Consumed = held.Id;
                    res.Completed = full;
                    return res;
                }
                default:
                    return Deny(res, CombineDenial.NotCombinable);
            }
        }

        static CombineResult Deny(CombineResult r, CombineDenial why) { r.Denial = why; return r; }
    }
}
