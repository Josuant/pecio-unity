// Pecio — lo que pasa en la pantalla del maletín, sin depender de Unity (items.js · interfaz del maletín y Lonja).
// La vista (CaseView) solo dibuja este estado y le pasa lo que hace el jugador: puntero, cursor de mando, botones.
using System;
using System.Collections.Generic;
using System.Linq;
using Pecio.Data;
using Pecio.Inventory;
using Pecio.Market;

namespace Pecio.UI.Logic
{
    public enum CaseMode { View, Pickup, Shop }

    public enum DropKind { None, Out, Place, Combine, Block }

    /// <summary>Dónde caería la pieza de la mano: hueco (X, Y, W, H) y, si combina, con qué.</summary>
    public readonly struct DropPreview
    {
        public readonly DropKind Kind;
        public readonly int X, Y, W, H;
        public readonly ItemInstance Target;
        public DropPreview(DropKind kind, int x = 0, int y = 0, int w = 0, int h = 0, ItemInstance target = null)
        { Kind = kind; X = x; Y = y; W = w; H = h; Target = target; }
    }

    public enum CaseSfx { None, Click, Place, Combine, Coin, Sell, Deny, Upgrade }

    /// <summary>Pestañas de la Lonja (items.js: tab 'up' | 'ord' | 'debt'). Se abre en Mejoras, como en el prototipo.</summary>
    public enum ShopTab { Upgrades, Orders, Debt }
    public enum ToastTone { Info, Gold, Bad }

    public readonly struct CaseFeedback
    {
        public readonly CaseSfx Sfx;
        public readonly string Toast;   // null: sin mensaje
        public readonly ToastTone Tone;
        public readonly bool Shake;     // la cuadrícula tiembla (rechazo)
        public CaseFeedback(CaseSfx sfx, string toast = null, ToastTone tone = ToastTone.Info, bool shake = false)
        { Sfx = sfx; Toast = toast; Tone = tone; Shake = shake; }
    }

    public sealed class CaseSession
    {
        public readonly ItemCatalog Catalog;
        public readonly InventoryGrid Grid;
        public readonly Valuation Valuation;
        public readonly CombineSystem Combine;
        public readonly MarketService Market;
        public readonly Purse Purse;

        /// <summary>Piezas que valen esto o más piden confirmación antes de devolverlas al mar.</summary>
        public int DiscardConfirmValue = 150;

        public bool IsOpen { get; private set; }
        public CaseMode Mode { get; private set; }
        public ItemInstance Held { get; private set; }
        public ItemInstance Selected { get; private set; }
        /// <summary>Cursor de mando y teclado (casilla). Con una pieza en la mano, es su esquina superior izquierda.</summary>
        public int CursorX { get; private set; }
        public int CursorY { get; private set; }
        public bool SellAllArmed { get; private set; }
        public ItemInstance DiscardArmed { get; private set; }
        public ShopTab Tab { get; private set; } = ShopTab.Upgrades;
        /// <summary>Las mejoras que vende la Lonja. Sin ellas (null), la pestaña sale vacía.</summary>
        public Upgrades Upgrades;
        /// <summary>Ya se saldó la deuda (S.won): el aviso de victoria sale una sola vez.</summary>
        public bool DebtCleared { get; private set; }

        // de dónde salió la pieza de la mano, para devolverla
        bool heldFromWorld;
        int originX, originY;
        bool originRotated;

        /// <summary>El estado cambió: hay que redibujar.</summary>
        public event Action Changed;
        public event Action<CaseFeedback> Feedback;
        /// <summary>La pieza vuelve al fondo del mar (devuelta o sin hueco al cerrar).</summary>
        public event Action<ItemInstance> DroppedToWorld;
        /// <summary>Logros de la bitácora: "corona", "idolo", "anfora", "carta".</summary>
        public event Action<string> FlagEarned;
        /// <summary>Pieza nueva en el catálogo (unida o sacada de una concreción).</summary>
        public event Action<ItemInstance> Discovered;
        public event Action<ItemInstance, PriceQuote> Sold;
        public event Action<int> NoteRead;
        /// <summary>Se compró una mejora (su id). El maletín ya tiene su tamaño nuevo.</summary>
        public event Action<string> UpgradeBought;
        /// <summary>La deuda llega a cero por primera vez (bus.win).</summary>
        public event Action DebtSettled;
        /// <summary>Se engastó una gema o se unieron piezas: la pieza resultante (TEL 'combine').</summary>
        public event Action<ItemInstance> Combined;
        /// <summary>Se limpió una concreción en la Lonja: lo que había dentro (TEL 'clean').</summary>
        public event Action<ItemInstance> Cleaned;
        /// <summary>Se pagó parte de la deuda: cuánto (TEL 'pay').</summary>
        public event Action<int> DebtPaid;
        /// <summary>El jugador devolvió una pieza al mar a propósito (TEL 'drop'; DroppedToWorld también avisa de lo que no cupo).</summary>
        public event Action<ItemInstance> Discarded;

        public CaseSession(ItemCatalog catalog, InventoryGrid grid, Valuation valuation, CombineSystem combine, MarketService market, Purse purse)
        {
            Catalog = catalog; Grid = grid; Valuation = valuation; Combine = combine; Market = market; Purse = purse;
        }

        /// <summary>La pieza con la que actúan los botones: la de la mano o la seleccionada.</summary>
        public ItemInstance Current => Held ?? Selected;

        // ---------------------------------------------------------------- abrir y cerrar

        /// <param name="fromWorld">Pieza recién recogida que no cabía (modo Pickup).</param>
        public void Open(CaseMode mode, ItemInstance fromWorld = null)
        {
            IsOpen = true; Mode = mode;
            Selected = null; SellAllArmed = false; DiscardArmed = null;
            Held = fromWorld; heldFromWorld = fromWorld != null;
            CursorX = 0; CursorY = 0;
            Changed?.Invoke();
        }

        /// <summary>Cierra. La pieza de la mano vuelve a su sitio, busca hueco o se queda en el fondo.</summary>
        public void Close()
        {
            if (Held != null)
            {
                var it = Held; Held = null;
                if (!heldFromWorld)
                {
                    if (!Grid.TryPlace(it, originX, originY, originRotated) && !Grid.AutoPlace(it)) DroppedToWorld?.Invoke(it);
                }
                else if (Grid.AutoPlace(it)) Say(CaseSfx.Place, $"{Valuation.DisplayName(it)} guardado.");
                else { DroppedToWorld?.Invoke(it); Say(CaseSfx.Deny, "No cabía en el maletín: lo dejas en el fondo.", ToastTone.Bad); }
            }
            Selected = null; SellAllArmed = false; DiscardArmed = null;
            IsOpen = false;
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- seleccionar, coger, soltar

        public void Select(ItemInstance it)
        {
            Selected = it; SellAllArmed = false;
            if (it != null) { CursorX = it.X; CursorY = it.Y; Say(CaseSfx.Click); }
            Changed?.Invoke();
        }

        /// <summary>Saca la pieza de la cuadrícula a la mano.</summary>
        public bool PickUp(ItemInstance it)
        {
            if (Held != null || it == null || !Grid.Contains(it)) return false;
            originX = it.X; originY = it.Y; originRotated = it.Rotated; heldFromWorld = false;
            Grid.Remove(it);
            Held = it; Selected = null; SellAllArmed = false;
            CursorX = it.X; CursorY = it.Y;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Devuelve la pieza de la mano a donde estaba (soltarla fuera de la cuadrícula).</summary>
        public void ReturnHeld()
        {
            if (Held == null || heldFromWorld) return;
            var it = Held;
            if (!Grid.TryPlace(it, originX, originY, originRotated) && !Grid.AutoPlace(it)) return;
            Held = null; Selected = it;
            Changed?.Invoke();
        }

        /// <summary>Puntero en coordenadas de casilla (fracciones). La pieza va centrada en el puntero.</summary>
        public DropPreview PreviewPointer(float cx, float cy)
        {
            if (Held == null) return new DropPreview(DropKind.None);
            if (cx < 0 || cy < 0 || cx > Grid.Cols || cy > Grid.Rows) return new DropPreview(DropKind.Out);
            int gx = RoundJs(cx - Held.FootW / 2f), gy = RoundJs(cy - Held.FootH / 2f);
            return Evaluate(gx, gy, (int)Math.Floor(cx), (int)Math.Floor(cy));
        }

        /// <summary>Con mando: la pieza se coloca con su esquina en el cursor.</summary>
        public DropPreview PreviewCursor() =>
            Held == null ? new DropPreview(DropKind.None) : Evaluate(CursorX, CursorY, CursorX, CursorY);

        DropPreview Evaluate(int gx, int gy, int probeX, int probeY)
        {
            int w = Held.FootW, h = Held.FootH;
            var t = Grid.ItemAt(probeX, probeY);
            if (t != null && Combine.Check(Held, t) != CombineKind.None)
                return new DropPreview(DropKind.Combine, t.X, t.Y, t.FootW, t.FootH, t);
            if (Grid.Fits(Held, gx, gy, Held.Rotated)) return new DropPreview(DropKind.Place, gx, gy, w, h);
            return new DropPreview(DropKind.Block, Clamp(gx, 0, Grid.Cols - w), Clamp(gy, 0, Grid.Rows - h), w, h);
        }

        public bool DropAtPointer(float cx, float cy) => Apply(PreviewPointer(cx, cy));
        public bool DropAtCursor() => Apply(PreviewCursor());

        bool Apply(DropPreview p)
        {
            switch (p.Kind)
            {
                case DropKind.Place:
                    var it = Held;
                    Grid.TryPlace(it, p.X, p.Y, it.Rotated);
                    Held = null; Selected = it;
                    Say(CaseSfx.Place);
                    Changed?.Invoke();
                    return true;
                case DropKind.Combine:
                    DoCombine(Held, p.Target);
                    return true;
                case DropKind.Block:
                    Deny("No cabe ahí.");
                    return false;
                default:
                    return false;
            }
        }

        void DoCombine(ItemInstance held, ItemInstance target)
        {
            var r = Combine.TryCombine(held, target, Grid);
            if (!r.Ok)
            {
                switch (r.Denial)
                {
                    case CombineDenial.GemAlreadySet:
                    {
                        bool intoTarget = r.Kind == CombineKind.SocketIntoTarget;
                        var host = intoTarget ? target : held; var gem = intoTarget ? held : target;
                        Deny($"{host.Def.Name} ya tiene {gem.Def.Name.ToLowerInvariant()}.");
                        break;
                    }
                    case CombineDenial.NoFreeSocket: Deny("No quedan engastes libres."); break;
                    case CombineDenial.NoRoomForResult: Deny("No hay hueco para la pieza unida. Haz sitio primero."); break;
                    default: Deny("Estas piezas no se combinan."); break;
                }
                return;
            }

            Held = r.Held; Selected = r.Result;
            switch (r.Kind)
            {
                case CombineKind.Stack:
                    Say(CaseSfx.Coin);
                    break;
                case CombineKind.SocketIntoTarget:
                case CombineKind.SocketIntoHeld:
                    if (r.Completed)
                    {
                        FlagEarned?.Invoke(r.Result.Id);
                        Say(CaseSfx.Combine, r.Result.Id == "idolo" ? "El ídolo abre los ojos." : $"¡{Valuation.DisplayName(r.Result)}! Su valor se dispara.", ToastTone.Gold);
                    }
                    else Say(CaseSfx.Combine, $"{Catalog.Get(r.Consumed).Name} engastado. Tasación: {Gold(Valuation.ValueOf(r.Result))}", ToastTone.Gold);
                    Combined?.Invoke(r.Result);
                    break;
                case CombineKind.Set:
                    Discovered?.Invoke(r.Result);
                    if (r.Completed)
                    {
                        FlagEarned?.Invoke(r.Result.Id);
                        Say(CaseSfx.Combine, $"{r.Result.Def.Name}: ¡pieza completa!", ToastTone.Gold);
                    }
                    else Say(CaseSfx.Combine, "Las piezas encajan. Falta una.", ToastTone.Gold);
                    Combined?.Invoke(r.Result);
                    break;
            }
            if (Held != null) { CursorX = Clamp(CursorX, 0, Grid.Cols - Held.FootW); CursorY = Clamp(CursorY, 0, Grid.Rows - Held.FootH); }
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- girar, ordenar

        public void Rotate()
        {
            if (Held != null)
            {
                if (Held.Def.IsSquare) return;
                Held.Rotated = !Held.Rotated;
                CursorX = Clamp(CursorX, 0, Grid.Cols - Held.FootW); CursorY = Clamp(CursorY, 0, Grid.Rows - Held.FootH);
                Say(CaseSfx.Click);
                Changed?.Invoke();
                return;
            }
            if (Selected == null || Selected.Def.IsSquare) return;
            if (!Grid.TryRotateInPlace(Selected)) { Deny("No hay sitio para girarlo aquí. Arrástralo a un hueco."); return; }
            Say(CaseSfx.Click);
            Changed?.Invoke();
        }

        public void Sort()
        {
            if (Grid.SortBySize()) Say(CaseSfx.Place); else Deny("No se pudo ordenar mejor.");
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- mando y teclado

        public void MoveCursor(int dx, int dy)
        {
            int w = Held?.FootW ?? 1, h = Held?.FootH ?? 1;
            CursorX = Clamp(CursorX + dx, 0, Grid.Cols - w);
            CursorY = Clamp(CursorY + dy, 0, Grid.Rows - h);
            if (Held == null)
            {
                var it = Grid.ItemAt(CursorX, CursorY);
                if (it != Selected) { Selected = it; SellAllArmed = false; }
            }
            Changed?.Invoke();
        }

        /// <summary>Botón de aceptar: suelta lo que llevas, o coge la pieza del cursor.</summary>
        public void Confirm()
        {
            if (Held != null) { DropAtCursor(); return; }
            var it = Grid.ItemAt(CursorX, CursorY);
            if (it == null) { Select(null); return; }
            PickUp(it);
        }

        /// <summary>Botón de cancelar: devuelve la pieza de la mano. Devuelve false si no había nada que cancelar (la vista cierra).</summary>
        public bool Cancel()
        {
            if (Held == null || heldFromWorld) return false;
            ReturnHeld();
            return true;
        }

        // ---------------------------------------------------------------- acciones de la ficha

        public bool CanRead => Current != null && Current.Id == "botella" && !Current.Read;

        public void ReadNote()
        {
            var it = Current;
            if (it == null || it.Id != "botella" || it.Read) return;
            it.Read = true;
            if (it.NoteIndex >= 0) NoteRead?.Invoke(it.NoteIndex);
            Say(CaseSfx.Click);
            Changed?.Invoke();
        }

        public bool CanSell => Mode == CaseMode.Shop && Current != null;

        public void SellCurrent()
        {
            var it = Current;
            if (!CanSell) return;
            Detach(it);
            var q = Market.Sell(it, Grid, Purse);
            Sold?.Invoke(it, q);
            Say(CaseSfx.Sell, q.Order != null
                ? $"Encargo cumplido para {q.Order.Client}: +{Gold(q.Price)}"
                : $"Vendido: {Valuation.DisplayName(it)} · +{Gold(q.Price)}", ToastTone.Gold);
            Changed?.Invoke();
        }

        /// <summary>Primera llamada: pide confirmación (SellAllArmed). Segunda: vende todo.</summary>
        public void SellAll()
        {
            if (Mode != CaseMode.Shop || Grid.Items.Count == 0) return;
            if (!SellAllArmed) { SellAllArmed = true; Selected = null; Changed?.Invoke(); return; }
            var items = Grid.Items.ToList();
            int total = 0;
            foreach (var it in items) { var q = Market.Sell(it, Grid, Purse); total += q.Price; Sold?.Invoke(it, q); }
            SellAllArmed = false;
            Say(CaseSfx.Sell, $"Vendes {items.Count} piezas · +{Gold(total)}", ToastTone.Gold);
            Changed?.Invoke();
        }

        /// <summary>Cuántas piezas del maletín aún se pueden combinar con otra (aviso antes de vender todo).</summary>
        public int CombinableCount => Grid.Items.Count(i => Combine.HasPartnerIn(Grid, i));

        public void SellJunk()
        {
            if (Mode != CaseMode.Shop) return;
            int sum = Market.SellJunk(Grid, Purse);
            if (sum == 0) { Deny("No llevas chatarra."); return; }
            if (Selected != null && !Grid.Contains(Selected)) Selected = null;
            Say(CaseSfx.Coin, $"Chatarra vendida: +{Gold(sum)}", ToastTone.Gold);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- Lonja: pestañas, mejoras y deuda

        public void SetTab(ShopTab tab)
        {
            if (Tab == tab) return;
            Tab = tab;
            Say(CaseSfx.Click);
            Changed?.Invoke();
        }

        /// <summary>Compra el siguiente nivel de una mejora. La del maletín lo agranda al momento.</summary>
        public void BuyUpgrade(string id)
        {
            if (Mode != CaseMode.Shop || Upgrades == null) return;
            var d = Upgrades.Def(id);
            if (d == null || Upgrades.IsMax(id)) return;
            int cost = Upgrades.NextCost(id);
            if (!Upgrades.TryBuy(id, Purse)) { Deny($"Te faltan {Gold(cost - Purse.Gold)} doblones."); return; }
            if (id == Upgrades.Case)
            {
                var (c, r) = Upgrades.CaseSize;
                foreach (var o in Grid.Resize(c, r)) DroppedToWorld?.Invoke(o); // solo crece: no debería sobrar nada
            }
            Say(CaseSfx.Upgrade, $"{d.Name} mejorado.", ToastTone.Gold);
            UpgradeBought?.Invoke(id);
            Changed?.Invoke();
        }

        /// <summary>Paga la deuda: una cantidad fija (250, 1.000) o, con 0, todo lo posible.</summary>
        public void PayDebt(int amount = 0)
        {
            if (Mode != CaseMode.Shop || Purse.Debt <= 0) return;
            int v = MarketService.PayDebt(Purse, amount <= 0 ? int.MaxValue : amount);
            if (v <= 0) { Deny("No tienes oro para pagar."); return; }
            DebtPaid?.Invoke(v);
            Say(CaseSfx.Coin, Purse.Debt > 0 ? $"Pagas {Gold(v)} al astillero Medusa. Quedan {Gold(Purse.Debt)}." : $"Pagas {Gold(v)} al astillero Medusa.", ToastTone.Gold);
            Changed?.Invoke();
            if (Purse.Debt <= 0 && !DebtCleared) { DebtCleared = true; DebtSettled?.Invoke(); }
        }

        /// <summary>Lo pagado de la deuda inicial, de 0 a 1 (la barra de la Lonja y del HUD).</summary>
        public double DebtPaidFraction => Market.Config.Debt > 0 ? Math.Max(0, Math.Min(1, 1 - (double)Purse.Debt / Market.Config.Debt)) : 1;

        public bool CanClean => Mode == CaseMode.Shop && Current != null && Current.Id == Market.Config.CleaningItem;

        public void CleanCurrent(IRandomSource rng)
        {
            var it = Current;
            if (!CanClean) return;
            if (!Market.TryClean(it, Purse, rng, out var found)) { Deny($"No tienes {Market.Config.CleaningCost} doblones."); return; }

            bool wasHeld = it == Held; int px = it.X, py = it.Y;
            Detach(it);
            found.Rotated = false;
            if (wasHeld) Held = found;
            else if (Grid.TryPlace(found, px, py, false) || Grid.AutoPlace(found)) Selected = found;
            else { Held = found; heldFromWorld = true; }
            Discovered?.Invoke(found);
            Cleaned?.Invoke(found);

            if (found.Def.Category == ItemCategory.Junk) Say(CaseSfx.Deny, $"Dentro había… {found.Def.Name.ToLowerInvariant()}.", ToastTone.Bad);
            else Say(CaseSfx.Combine, $"¡Dentro había: {Valuation.DisplayName(found)}!", ToastTone.Gold);
            Changed?.Invoke();
        }

        public bool CanDiscard => Mode != CaseMode.Shop && Current != null;

        /// <summary>Devolver al mar. Las piezas valiosas piden pulsar dos veces (DiscardArmed).</summary>
        public void DiscardCurrent()
        {
            var it = Current;
            if (!CanDiscard) return;
            if (Valuation.ValueOf(it) >= DiscardConfirmValue && DiscardArmed != it) { DiscardArmed = it; Changed?.Invoke(); return; }
            Detach(it);
            DiscardArmed = null;
            Discarded?.Invoke(it);
            DroppedToWorld?.Invoke(it);
            Say(CaseSfx.Click, $"{Valuation.DisplayName(it)} vuelve al fondo.");
            Changed?.Invoke();
        }

        void Detach(ItemInstance it)
        {
            if (it == Held) Held = null; else Grid.Remove(it);
            if (Selected == it) Selected = null;
            if (DiscardArmed == it) DiscardArmed = null;
        }

        // ---------------------------------------------------------------- textos de la ficha

        public static string CategoryName(ItemCategory c)
        {
            switch (c)
            {
                case ItemCategory.GoldSilver: return "Oro y plata";
                case ItemCategory.GemsPearls: return "Gemas y perlas";
                case ItemCategory.ArtAntiques: return "Arte y antigüedades";
                default: return "Chatarra";
            }
        }

        /// <summary>«Combina con …», o null si la pieza no combina con nada.</summary>
        public string CombineHint(ItemInstance it)
        {
            if (Catalog.IsStackable(it.Id)) return $"otros {it.Def.Name.ToLowerInvariant()} (pila de {Catalog.StackMax(it.Id)})";
            var own = Catalog.SocketRuleFor(it.Id);
            if (own != null) return Names(own.Accepts);
            var hosts = Catalog.SocketRules.Where(r => r.CanHold(it.Id)).Select(r => Catalog.Get(r.Host).Name).ToList();
            if (hosts.Count > 0) return string.Join(" o ", hosts);
            var set = Catalog.SetRuleFor(it.Def.SetId);
            if (set != null) return Names(set.Parts.Except(it.PartsOrSelf));
            return null;
        }

        string Names(IEnumerable<string> ids)
        {
            var n = ids.Select(id => Catalog.Get(id).Name.ToLowerInvariant()).ToList();
            return n.Count <= 1 ? string.Join("", n) : string.Join(", ", n.Take(n.Count - 1)) + " o " + n[n.Count - 1];
        }

        /// <summary>1980 → «1.980».</summary>
        public static string Gold(int n)
        {
            var s = Math.Abs(n).ToString();
            for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, ".");
            return n < 0 ? "-" + s : s;
        }

        // ---------------------------------------------------------------- utilidades

        void Say(CaseSfx sfx, string toast = null, ToastTone tone = ToastTone.Info) => Feedback?.Invoke(new CaseFeedback(sfx, toast, tone));
        void Deny(string msg) => Feedback?.Invoke(new CaseFeedback(CaseSfx.Deny, msg, ToastTone.Bad, shake: true));
        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        /// <summary>Math.round de JS: medio hacia +∞.</summary>
        static int RoundJs(float v) => (int)Math.Floor(v + 0.5f);
    }
}
