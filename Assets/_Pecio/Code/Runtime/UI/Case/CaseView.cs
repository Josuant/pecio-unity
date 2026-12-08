// Pecio — vista del maletín y de la Lonja con UI Toolkit. Dibuja el estado de CaseSession y le pasa la entrada:
// ratón y táctil (arrastrar, tocar para soltar, clic derecho para girar), teclado y mando (cursor por casillas).
// Las posiciones y tamaños de casillas y piezas se calculan aquí (geometría dinámica); todo lo demás va en Case.uss.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Pecio.Data;
using Pecio.Inventory;
using Pecio.Market;
using Pecio.UI.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class CaseView : MonoBehaviour
    {
        [SerializeField] ItemIconSet icons;
        [Tooltip("Tamaño de casilla mínimo y máximo, en píxeles de panel.")]
        [SerializeField] Vector2Int cellRange = new Vector2Int(34, 72);
        [Tooltip("Distancia en píxeles para que un toque se convierta en arrastre.")]
        [SerializeField] float dragThreshold = 6f;
        [SerializeField] float toastSeconds = 2.6f;

        /// <summary>Para el AudioDirector (FMOD).</summary>
        public event Action<CaseSfx> Sfx;
        public event Action Closed;

        public CaseSession Session { get; private set; }
        Func<int, string> noteText;
        IRandomSource rng;

        // elementos
        VisualElement root, gridArea, grid, cellsLayer, itemsLayer, ghost, cursor, heldLayer, heldElement, toastLayer;
        Label ghostLabel, title, subtitle, weightLabel, valueLabel;
        VisualElement infoItem, infoEmpty, infoIcon, infoMeta, infoSockets, sellAllBox, ordersList;
        VisualElement upgradesBody, ordersBody, debtBody, debtFill, debtActions;
        Button tabUpgrades, tabOrders, tabDebt, pay250, pay1000, payAll;
        Label debtLine, debtDone;
        readonly Dictionary<string, (Label values, VisualElement pips, Button buy, Label max)> upgradeRows = new Dictionary<string, (Label, VisualElement, Button, Label)>();
        Upgrades builtUpgrades;
        Label infoName, infoDesc, infoHint, infoNote, orderLabel, hoverHelp, emptyTitle, sellAllWarning, demandLabel, goldLabel;
        Button rotateButton, readButton, sellButton, cleanButton, discardButton, sellAllButton;

        // estado de la vista
        int cell = 56, builtCols, builtRows, builtCell;
        bool navMode;
        Vector2 lastPointer;
        ItemInstance hovered;
        ItemInstance dragItem;
        Vector2 dragStart;
        int dragPointer = -1;
        bool dragging;
        float openedAt = -1;

        /// <summary>La tecla que abrió el maletín no debe cerrarlo (main.js: e.timeStamp > openT + 30).</summary>
        bool JustOpened => Time.unscaledTime < openedAt + 0.15f;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        Dictionary<string, string> monograms = new Dictionary<string, string>();

        // ------------------------------------------------------------ conexión

        /// <summary>Conecta la vista a una sesión. noteText devuelve el texto de la nota de una botella por índice.</summary>
        public void Bind(CaseSession session, Func<int, string> noteText, IRandomSource rng)
        {
            if (Session != null) { Session.Changed -= Render; Session.Feedback -= OnFeedback; }
            Session = session; this.noteText = noteText; this.rng = rng;
            monograms = ItemMonograms.Build(session.Catalog.All);
            Session.Changed += Render;
            Session.Feedback += OnFeedback;
            if (root != null) Render();
        }

        public void Open(CaseMode mode, ItemInstance fromWorld = null)
        {
            hovered = null; navMode = false;
            openedAt = Time.unscaledTime;
            Session.Open(mode, fromWorld);
            // la cuadrícula estaba oculta (display: none) y no acepta el foco hasta que el panel se vuelve a dibujar
            grid.Focus();
            grid.schedule.Execute(() => { if (Session.IsOpen) grid.Focus(); });
        }

        public void Close()
        {
            if (Session == null || !Session.IsOpen) return;
            CancelDrag();
            Session.Close();
            Closed?.Invoke();
        }

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement.Q("caseRoot");
            gridArea = root.Q("gridArea");
            grid = root.Q("grid");
            heldLayer = root.Q("heldLayer");
            toastLayer = root.Q("toastLayer");
            title = root.Q<Label>("caseTitle"); subtitle = root.Q<Label>("caseSubtitle");
            weightLabel = root.Q<Label>("caseWeight"); valueLabel = root.Q<Label>("caseValue");
            infoItem = root.Q("infoItem"); infoEmpty = root.Q("infoEmpty");
            infoIcon = root.Q("infoIcon"); infoMeta = root.Q("infoMeta"); infoSockets = root.Q("infoSockets");
            infoName = root.Q<Label>("infoName"); infoDesc = root.Q<Label>("infoDesc"); infoHint = root.Q<Label>("infoHint");
            infoNote = root.Q<Label>("infoNote"); orderLabel = root.Q<Label>("orderLabel"); hoverHelp = root.Q<Label>("hoverHelp");
            emptyTitle = root.Q<Label>("emptyTitle"); sellAllBox = root.Q("sellAllBox"); sellAllWarning = root.Q<Label>("sellAllWarning");
            demandLabel = root.Q<Label>("demandLabel"); goldLabel = root.Q<Label>("goldLabel"); ordersList = root.Q("ordersList");
            upgradesBody = root.Q("upgradesBody"); ordersBody = root.Q("ordersBody"); debtBody = root.Q("debtBody");
            debtFill = root.Q("debtFill"); debtActions = root.Q("debtActions");
            debtLine = root.Q<Label>("debtLine"); debtDone = root.Q<Label>("debtDone");
            tabUpgrades = root.Q<Button>("tabUpgrades"); tabOrders = root.Q<Button>("tabOrders"); tabDebt = root.Q<Button>("tabDebt");
            pay250 = root.Q<Button>("pay250"); pay1000 = root.Q<Button>("pay1000"); payAll = root.Q<Button>("payAll");
            rotateButton = root.Q<Button>("rotateButton"); readButton = root.Q<Button>("readButton");
            sellButton = root.Q<Button>("sellButton"); cleanButton = root.Q<Button>("cleanButton");
            discardButton = root.Q<Button>("discardButton"); sellAllButton = root.Q<Button>("sellAllButton");

            // capas fijas de la cuadrícula: casillas, piezas, fantasma de colocación y cursor de mando
            cellsLayer = Layer("case-cells"); itemsLayer = Layer("case-items");
            ghost = new VisualElement { pickingMode = PickingMode.Ignore }; ghost.AddToClassList("case-ghost");
            ghostLabel = new Label("Combinar") { pickingMode = PickingMode.Ignore }; ghostLabel.AddToClassList("case-ghost__label");
            ghost.Add(ghostLabel);
            cursor = new VisualElement { pickingMode = PickingMode.Ignore }; cursor.AddToClassList("case-cursor");
            grid.Add(ChartOrnaments.Graticule()); grid.Add(cellsLayer); grid.Add(itemsLayer); grid.Add(ghost); grid.Add(cursor);

            // la carta náutica: letra romana, pergamino en la cuadrícula y en la ficha, filetes en el marco y el medallón
            ChartOrnaments.ApplyFont(root);
            var paper = new StyleBackground(ChartOrnaments.Parchment());
            grid.style.backgroundImage = paper;
            root.Q("infoPanel").style.backgroundImage = paper;
            root.Q("casePanel").Insert(0, ChartOrnaments.Frame());
            ChartOrnaments.Medallion(root.Q("infoMedal"));

            root.Q<Button>("closeButton").clicked += Close;
            root.Q<Button>("sortButton").clicked += () => Session?.Sort();
            rotateButton.clicked += () => Session?.Rotate();
            readButton.clicked += () => Session?.ReadNote();
            sellButton.clicked += () => Session?.SellCurrent();
            cleanButton.clicked += () => Session?.CleanCurrent(rng);
            discardButton.clicked += () => Session?.DiscardCurrent();
            sellAllButton.clicked += () => Session?.SellAll();
            root.Q<Button>("junkButton").clicked += () => Session?.SellJunk();
            tabUpgrades.clicked += () => Session?.SetTab(ShopTab.Upgrades);
            tabOrders.clicked += () => Session?.SetTab(ShopTab.Orders);
            tabDebt.clicked += () => Session?.SetTab(ShopTab.Debt);
            pay250.clicked += () => Session?.PayDebt(250);
            pay1000.clicked += () => Session?.PayDebt(1000);
            payAll.clicked += () => Session?.PayDebt();
            builtUpgrades = null; upgradeRows.Clear();

            grid.RegisterCallback<PointerDownEvent>(OnGridDown);
            root.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            root.RegisterCallback<PointerUpEvent>(OnPointerUp);
            root.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            grid.RegisterCallback<NavigationMoveEvent>(OnNavMove);
            grid.RegisterCallback<NavigationSubmitEvent>(OnNavSubmit);
            root.RegisterCallback<NavigationCancelEvent>(OnNavCancel);   // en todo el maletín: el foco puede estar en un botón
            root.RegisterCallback<KeyDownEvent>(OnKey);
            grid.RegisterCallback<PointerLeaveEvent>(_ => { if (Session?.Selected == null && hovered != null) { hovered = null; RefreshInfo(); } });

            if (Session != null) Render();
        }

        void OnDisable()
        {
            if (Session != null) { Session.Changed -= Render; Session.Feedback -= OnFeedback; }
        }

        static VisualElement Layer(string cls)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(cls);
            return e;
        }

#if PECIO_INPUT_SYSTEM
        // Botones del mando que no tienen evento de navegación: X gira, Y es la acción principal de la ficha.
        void Update()
        {
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null || Session == null || !Session.IsOpen) return;
            if (pad.buttonWest.wasPressedThisFrame) { navMode = true; Session.Rotate(); }
            if (pad.buttonNorth.wasPressedThisFrame) { navMode = true; PrimaryAction(); }
        }
#endif

        /// <summary>Acción principal de la ficha: vender en la Lonja, devolver al mar fuera de ella.</summary>
        public void PrimaryAction()
        {
            if (Session.CanClean) Session.CleanCurrent(rng);
            else if (Session.CanSell) Session.SellCurrent();
            else if (Session.CanDiscard) Session.DiscardCurrent();
        }

        // ------------------------------------------------------------ tamaño de casilla

        void Layout()
        {
            if (Session == null) return;
            var r = root.contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            int c = FitCell();
            if (c > 0 && c != cell) { cell = c; Render(); }
        }

        /// <summary>El tamaño de casilla que cabe en la pantalla, o 0 si aún no hay medidas.</summary>
        int FitCell()
        {
            var r = root.contentRect;
            if (r.width <= 0 || r.height <= 0 || float.IsNaN(r.width)) return 0;
            bool shop = Session.Mode == CaseMode.Shop;
            float side = 322 + 26 + (shop ? 300 + 47 : 0) + 72 + 48;   // ficha, Lonja, márgenes del panel y de la pantalla
            float availW = r.width - side, availH = r.height - 48 - 66 - 104;
            return Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(availW / Session.Grid.Cols, availH / Session.Grid.Rows)), cellRange.x, cellRange.y);
        }

        // ------------------------------------------------------------ dibujar

        void Render()
        {
            if (root == null || Session == null) return;
            var s = Session;
            root.EnableInClassList("case-screen--hidden", !s.IsOpen);
            if (!s.IsOpen) { heldLayer.Clear(); heldElement = null; return; }
            root.EnableInClassList("case-screen--shop", s.Mode == CaseMode.Shop);

            title.text = s.Mode == CaseMode.Shop ? "La Lonja de Puerto Albor" : s.Mode == CaseMode.Pickup ? "No cabe en el maletín" : "Maletín";
            subtitle.text = s.Mode == CaseMode.Pickup && s.Held != null
                ? $"{s.Valuation.DisplayName(s.Held)}. Haz sitio: muévelo, combínalo, devuelve algo al mar o deja esta pieza en el fondo."
                : s.Mode == CaseMode.Shop ? "Vende, mejora tu equipo, cumple encargos y paga la deuda."
                : "Ordena tus tesoros. Las piezas combinadas valen más que por separado.";
            var all = s.Held != null ? s.Grid.Items.Append(s.Held) : s.Grid.Items;
            weightLabel.text = $"Carga {Kg(s.Valuation.TotalWeight(all))} kg";
            valueLabel.text = $"Tasación {CaseSession.Gold(s.Valuation.TotalValue(all))} doblones";

            BuildGrid();
            BuildItems();
            BuildHeld();
            UpdateGhostAndCursor();
            RefreshInfo();
            RefreshShop();
        }

        void BuildGrid()
        {
            var g = Session.Grid;
            if (builtCols != g.Cols || builtRows != g.Rows) { int c = FitCell(); if (c > 0) cell = c; } // el maletín creció
            gridArea.style.width = g.Cols * cell + 2;
            gridArea.style.height = g.Rows * cell + 2;
            grid.style.width = g.Cols * cell + 2;
            grid.style.height = g.Rows * cell + 2;
            if (builtCols == g.Cols && builtRows == g.Rows && builtCell == cell) return;
            builtCols = g.Cols; builtRows = g.Rows; builtCell = cell;
            cellsLayer.Clear();
            for (int y = 0; y < g.Rows; y++)
                for (int x = 0; x < g.Cols; x++)
                {
                    var c = new VisualElement { pickingMode = PickingMode.Ignore };
                    c.AddToClassList("case-cell");
                    Place(c, x, y, 1, 1);
                    cellsLayer.Add(c);
                }
        }

        void BuildItems()
        {
            itemsLayer.Clear();
            foreach (var it in Session.Grid.Items)
            {
                var e = ItemElement(it);
                e.AddToClassList("case-item");
                e.EnableInClassList("case-item--selected", it == Session.Selected);
                e.pickingMode = PickingMode.Position;
                Place(e, it.X, it.Y, it.FootW, it.FootH);
                itemsLayer.Add(e);
            }
        }

        /// <summary>Icono (o bloque provisional) con su insignia; el tamaño del icono es el de la pieza sin girar.</summary>
        VisualElement ItemElement(ItemInstance it)
        {
            var e = new VisualElement { userData = it };
            float ow = it.FootW * cell, oh = it.FootH * cell, iw = it.Def.GridW * cell, ih = it.Def.GridH * cell;
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("case-item__icon");
            icon.style.width = iw; icon.style.height = ih;
            icon.style.left = (ow - iw) / 2; icon.style.top = (oh - ih) / 2;
            if (it.Rotated) icon.style.rotate = new Rotate(new Angle(90, AngleUnit.Degree));
            var sprite = icons != null ? icons.Get(it.Id) : null;
            if (sprite != null) icon.style.backgroundImage = new StyleBackground(sprite);
            else
            {
                var ph = new Label(monograms.TryGetValue(it.Id, out var mono) ? mono : "?") { pickingMode = PickingMode.Ignore };
                ph.AddToClassList("case-item__placeholder");
                ph.AddToClassList(CategoryClass(it.Def.Category));
                icon.Add(ph);
            }
            e.Add(icon);

            string badge = null;
            if (Session.Catalog.IsStackable(it.Id)) badge = "×" + it.Count;
            else if (it.Gems.Count > 0) badge = $"{it.Gems.Count}/{Session.Catalog.SocketRuleFor(it.Id).Max}";
            if (badge != null)
            {
                var b = new Label(badge) { pickingMode = PickingMode.Ignore };
                b.AddToClassList("case-item__badge");
                e.Add(b);
            }
            return e;
        }

        void BuildHeld()
        {
            heldLayer.Clear(); heldElement = null;
            var h = Session.Held;
            if (h == null) return;
            heldElement = ItemElement(h);
            heldElement.AddToClassList("held-item");
            heldElement.pickingMode = PickingMode.Ignore;
            heldElement.usageHints = UsageHints.DynamicTransform;
            heldElement.style.width = h.FootW * cell; heldElement.style.height = h.FootH * cell;
            heldLayer.Add(heldElement);
        }

        void UpdateGhostAndCursor()
        {
            var s = Session;
            DropPreview p;
            if (s.Held == null) p = new DropPreview(DropKind.None);
            else if (navMode) p = s.PreviewCursor();
            else { var g = ToGrid(lastPointer); p = s.PreviewPointer(g.x, g.y); }

            bool show = p.Kind == DropKind.Place || p.Kind == DropKind.Block || p.Kind == DropKind.Combine;
            ghost.EnableInClassList("hidden", !show);
            ghost.EnableInClassList("case-ghost--ok", p.Kind == DropKind.Place);
            ghost.EnableInClassList("case-ghost--no", p.Kind == DropKind.Block);
            ghost.EnableInClassList("case-ghost--combine", p.Kind == DropKind.Combine);
            ghostLabel.EnableInClassList("hidden", p.Kind != DropKind.Combine);
            if (show) Place(ghost, p.X, p.Y, p.W, p.H);

            // la pieza de la mano: sigue al puntero, o se apoya en el cursor con mando
            if (heldElement != null)
            {
                Vector2 at;
                if (navMode) at = heldLayer.WorldToLocal(grid.LocalToWorld(new Vector2(s.CursorX * cell, s.CursorY * cell)));
                else at = heldLayer.WorldToLocal(lastPointer) - new Vector2(s.Held.FootW * cell, s.Held.FootH * cell) / 2;
                heldElement.style.translate = new Translate(at.x, at.y);
            }

            bool showCursor = navMode && s.Held == null;
            cursor.EnableInClassList("hidden", !showCursor);
            if (showCursor)
            {
                var sel = s.Selected;
                if (sel != null) Place(cursor, sel.X, sel.Y, sel.FootW, sel.FootH);
                else Place(cursor, s.CursorX, s.CursorY, 1, 1);
            }
        }

        void Place(VisualElement e, int x, int y, int w, int h)
        {
            e.style.left = x * cell; e.style.top = y * cell;
            e.style.width = w * cell; e.style.height = h * cell;
        }

        // ------------------------------------------------------------ ficha

        void RefreshInfo()
        {
            var s = Session;
            var it = s.Current ?? hovered;
            bool interactive = s.Current != null;
            infoItem.EnableInClassList("hidden", it == null);
            infoEmpty.EnableInClassList("hidden", it != null);

            if (it == null)
            {
                emptyTitle.text = s.Mode == CaseMode.Shop ? "Lonja de Puerto Albor" : "Tu maletín";
                bool shopItems = s.Mode == CaseMode.Shop && s.Grid.Items.Count > 0;
                sellAllBox.EnableInClassList("hidden", !shopItems);
                if (shopItems)
                {
                    int total = s.Market.PreviewSellAll(s.Grid);
                    sellAllButton.text = s.SellAllArmed ? $"Confirmar: {s.Grid.Items.Count} piezas por {CaseSession.Gold(total)}" : $"Vender todo · {CaseSession.Gold(total)}";
                    sellAllButton.EnableInClassList("btn--gold", s.SellAllArmed);
                    int comb = s.SellAllArmed ? s.CombinableCount : 0;
                    sellAllWarning.text = comb > 0 ? $"Ojo: {comb} de esas piezas aún se pueden combinar y valdrían más." : "";
                    sellAllWarning.EnableInClassList("hidden", comb == 0);
                }
                return;
            }

            var d = it.Def;
            var sprite = icons != null ? icons.Get(it.Id) : null;
            infoIcon.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
            infoName.text = s.Valuation.DisplayName(it);

            infoMeta.Clear();
            foreach (var m in new[] { $"Tasación {CaseSession.Gold(s.Valuation.ValueOf(it))}", $"{Kg(s.Valuation.WeightOf(it))} kg", $"{d.GridW}×{d.GridH}", CaseSession.CategoryName(d.Category) })
            {
                var l = new Label(m); l.AddToClassList("info-meta__item"); infoMeta.Add(l);
            }
            infoDesc.text = d.Description;

            var rule = s.Catalog.SocketRuleFor(it.Id);
            infoSockets.Clear();
            infoSockets.EnableInClassList("hidden", rule == null);
            if (rule != null)
            {
                for (int k = 0; k < rule.Max; k++)
                {
                    var dot = new VisualElement(); dot.AddToClassList("socket");
                    if (k < it.Gems.Count) dot.AddToClassList("socket--" + it.Gems[k]);
                    infoSockets.Add(dot);
                }
                var l = new Label($"{it.Gems.Count}/{rule.Max} engastes"); l.AddToClassList("info-sockets__label"); infoSockets.Add(l);
            }

            var hint = s.CombineHint(it);
            infoHint.text = hint != null ? $"Combina con {hint}." : "";
            infoHint.EnableInClassList("hidden", hint == null);

            bool showNote = it.Id == "botella" && it.Read;
            infoNote.EnableInClassList("hidden", !showNote);
            if (showNote) infoNote.text = it.NoteIndex >= 0 && noteText != null ? noteText(it.NoteIndex) : "Dentro solo hay arena húmeda y el dibujo de un barco. Bonito, pero no vale nada.";

            root.Q("infoActions").EnableInClassList("hidden", !interactive);
            hoverHelp.EnableInClassList("hidden", interactive);
            rotateButton.EnableInClassList("hidden", d.IsSquare);
            readButton.EnableInClassList("hidden", !s.CanRead);
            cleanButton.EnableInClassList("hidden", !s.CanClean);
            cleanButton.text = $"Limpiar · {s.Market.Config.CleaningCost}";
            discardButton.EnableInClassList("hidden", !s.CanDiscard);
            discardButton.text = s.DiscardArmed == it ? "¿Seguro? Pulsa otra vez" : "Devolver al mar";
            discardButton.EnableInClassList("btn--armed", s.DiscardArmed == it);

            sellButton.EnableInClassList("hidden", !s.CanSell);
            orderLabel.EnableInClassList("hidden", true);
            if (interactive && s.CanSell)
            {
                var q = s.Market.Quote(it);
                sellButton.text = $"Vender · {CaseSession.Gold(q.Price)}";
                if (q.Order != null) { orderLabel.text = $"Encargo de {q.Order.Client}: ×{Mult(q.Order.PriceMultiplier)}"; orderLabel.EnableInClassList("hidden", false); }
                else if (q.DemandApplied) { orderLabel.text = $"Demanda del día: ×{Mult(s.Market.Config.DemandMultiplier)}"; orderLabel.EnableInClassList("hidden", false); }
            }
        }

        void RefreshShop()
        {
            var s = Session;
            if (s.Mode != CaseMode.Shop) return;
            foreach (var (b, t) in new[] { (tabUpgrades, ShopTab.Upgrades), (tabOrders, ShopTab.Orders), (tabDebt, ShopTab.Debt) })
                b.EnableInClassList("shop-tab--on", s.Tab == t);
            upgradesBody.EnableInClassList("shop-body--on", s.Tab == ShopTab.Upgrades);
            ordersBody.EnableInClassList("shop-body--on", s.Tab == ShopTab.Orders);
            debtBody.EnableInClassList("shop-body--on", s.Tab == ShopTab.Debt);
            RefreshUpgrades();
            RefreshDebt();
            demandLabel.text = $"Demanda de hoy: {CaseSession.CategoryName(s.Market.Demand).ToLowerInvariant()} se paga ×{Mult(s.Market.Config.DemandMultiplier)}.";
            ordersList.Clear();
            if (s.Market.ActiveOrders.Count == 0)
            {
                var l = new Label("Has cumplido todos los encargos de hoy. Mañana habrá más.");
                l.AddToClassList("info-text"); l.AddToClassList("info-muted");
                ordersList.Add(l);
            }
            foreach (var id in s.Market.ActiveOrders)
            {
                var o = s.Market.Config.Order(id);
                if (o == null) continue;
                var row = new VisualElement(); row.AddToClassList("order-row");
                var text = new VisualElement(); text.AddToClassList("order-row__text");
                var n = new Label(o.Name); n.AddToClassList("order-row__name");
                var c = new Label(o.Client); c.AddToClassList("order-row__client");
                text.Add(n); text.Add(c);
                var m = new Label("×" + Mult(o.PriceMultiplier)); m.AddToClassList("order-row__mult");
                row.Add(text); row.Add(m);
                ordersList.Add(row);
            }
            goldLabel.text = $"Tu oro: {CaseSession.Gold(s.Purse.Gold)} · Deuda: {CaseSession.Gold(s.Purse.Debt)}";
        }

        /// <summary>Las filas de mejoras se montan una vez (para no perder el foco del mando) y luego solo se actualizan.</summary>
        void RefreshUpgrades()
        {
            var ups = Session.Upgrades;
            if (ups != builtUpgrades)
            {
                builtUpgrades = ups; upgradeRows.Clear(); upgradesBody.Clear();
                if (ups == null) { var l = new Label("Hoy no hay mejoras a la venta."); l.AddToClassList("info-text"); l.AddToClassList("info-muted"); upgradesBody.Add(l); }
                else foreach (var d in ups.Defs)
                {
                    string id = d.Id;
                    var row = new VisualElement(); row.AddToClassList("up-row");
                    var text = new VisualElement(); text.AddToClassList("up-row__text");
                    var head = new VisualElement(); head.AddToClassList("up-row__head");
                    var name = new Label(d.Name); name.AddToClassList("up-row__name");
                    var pips = new VisualElement(); pips.AddToClassList("pips");
                    head.Add(name); head.Add(pips);
                    var desc = new Label(d.Description); desc.AddToClassList("up-row__desc");
                    var values = new Label(); values.AddToClassList("up-row__values");
                    text.Add(head); text.Add(desc); text.Add(values);
                    var buy = new Button(() => Session?.BuyUpgrade(id)); buy.AddToClassList("btn"); buy.AddToClassList("btn--small");
                    var max = new Label("Al máximo"); max.AddToClassList("up-row__max");
                    row.Add(text); row.Add(buy); row.Add(max);
                    upgradesBody.Add(row);
                    upgradeRows[id] = (values, pips, buy, max);
                }
            }
            if (ups == null) return;
            foreach (var d in ups.Defs)
            {
                var (values, pips, buy, max) = upgradeRows[d.Id];
                int lv = ups.Level(d.Id);
                if (pips.childCount != d.Levels.Length)
                {
                    pips.Clear();
                    for (int i = 0; i < d.Levels.Length; i++) { var p = new VisualElement(); p.AddToClassList("pip"); pips.Add(p); }
                }
                for (int i = 0; i < pips.childCount; i++) pips[i].EnableInClassList("pip--on", i <= lv);
                values.text = ups.Progress(d.Id);
                bool atMax = ups.IsMax(d.Id), can = ups.CanBuy(d.Id, Session.Purse);
                buy.EnableInClassList("hidden", atMax);
                max.EnableInClassList("hidden", !atMax);
                if (!atMax) buy.text = CaseSession.Gold(ups.NextCost(d.Id));
                buy.EnableInClassList("btn--gold", can);
                buy.SetEnabled(can);
            }
        }

        void RefreshDebt()
        {
            var s = Session;
            int debt = s.Purse.Debt, gold = s.Purse.Gold;
            debtFill.style.width = Length.Percent((float)s.DebtPaidFraction * 100);
            debtLine.text = $"{CaseSession.Gold(debt)} doblones pendientes";
            debtActions.EnableInClassList("hidden", debt <= 0);
            debtDone.EnableInClassList("hidden", debt > 0);
            void Pay(Button b, int v) { b.text = $"Pagar {CaseSession.Gold(Math.Min(v, Math.Max(debt, 0)))}"; b.SetEnabled(gold >= Math.Min(v, debt)); }
            Pay(pay250, 250); Pay(pay1000, 1000);
            payAll.SetEnabled(gold > 0);
        }

        // ------------------------------------------------------------ ratón y táctil

        Vector2 ToGrid(Vector2 panelPos)
        {
            var p = grid.WorldToLocal(panelPos);
            return new Vector2(p.x / cell, p.y / cell);
        }

        void OnGridDown(PointerDownEvent e)
        {
            if (Session == null) return;
            navMode = false;
            lastPointer = e.position;
            var g = ToGrid(e.position);
            grid.Focus();
            if (e.button == 1) { Session.Rotate(); e.StopPropagation(); return; }
            if (e.button != 0) return;

            if (Session.Held != null) { Session.DropAtPointer(g.x, g.y); e.StopPropagation(); return; }   // tocar para soltar

            var it = Session.Grid.ItemAt(Mathf.FloorToInt(g.x), Mathf.FloorToInt(g.y));
            Session.Select(it);
            if (it == null) return;
            // Sin CapturePointer: capturar aquí dejaba la entrada del panel atascada en Unity 6.3 (no llegaba el soltar ni
            // ningún clic posterior, ni siquiera a los botones). Probablemente porque Session.Select acaba de redibujar las
            // piezas y quitar la que recibió este evento. No hace falta: el panel cubre la pantalla y root recibe el soltar.
            dragItem = it; dragStart = e.position; dragPointer = e.pointerId; dragging = false;
            e.StopPropagation();
        }

        void OnPointerMove(PointerMoveEvent e)
        {
            if (Session == null || !Session.IsOpen) return;
            lastPointer = e.position;
            if (navMode && e.deltaPosition.sqrMagnitude > 0.5f) { navMode = false; UpdateGhostAndCursor(); }

            if (dragItem != null && !dragging && e.pointerId == dragPointer &&
                ((Vector2)e.position - dragStart).magnitude > dragThreshold && Session.Grid.Contains(dragItem))
            {
                dragging = true;
                Session.PickUp(dragItem);   // dispara Render
            }

            if (Session.Held != null) { UpdateGhostAndCursor(); return; }

            if (Session.Selected == null)
            {
                var g = ToGrid(e.position);
                var it = Session.Grid.ItemAt(Mathf.FloorToInt(g.x), Mathf.FloorToInt(g.y));
                if (g.x < 0 || g.y < 0) it = null;
                if (it != hovered) { hovered = it; RefreshInfo(); }
            }
        }

        void OnPointerUp(PointerUpEvent e)
        {
            if (dragItem == null || e.pointerId != dragPointer) return;
            if (dragging && Session.Held != null)
            {
                var g = ToGrid(e.position);
                if (!Session.DropAtPointer(g.x, g.y)) Session.ReturnHeld();
            }
            dragItem = null; dragPointer = -1; dragging = false;
        }

        void CancelDrag()
        {
            dragItem = null; dragPointer = -1; dragging = false;
        }

        // ------------------------------------------------------------ teclado y mando

        void OnNavMove(NavigationMoveEvent e)
        {
            if (Session == null) return;
            navMode = true;
            switch (e.direction)
            {
                case NavigationMoveEvent.Direction.Left: Session.MoveCursor(-1, 0); break;
                case NavigationMoveEvent.Direction.Right: Session.MoveCursor(1, 0); break;
                case NavigationMoveEvent.Direction.Up: Session.MoveCursor(0, -1); break;
                case NavigationMoveEvent.Direction.Down: Session.MoveCursor(0, 1); break;
                default: return;   // Tab / Shift+Tab: deja que el foco pase a los botones
            }
            e.StopPropagation();
            grid.focusController?.IgnoreEvent(e);
        }

        void OnNavSubmit(NavigationSubmitEvent e)
        {
            if (Session == null) return;
            navMode = true;
            Session.Confirm();
            e.StopPropagation();
        }

        void OnNavCancel(NavigationCancelEvent e)
        {
            if (Session == null) return;
            if (!Session.Cancel() && !JustOpened) Close();
            e.StopPropagation();
        }

        void OnKey(KeyDownEvent e)
        {
            if (Session == null) return;
            if (e.keyCode == KeyCode.R) { Session.Rotate(); e.StopPropagation(); }
            else if (e.keyCode == KeyCode.I) { if (!JustOpened) Close(); e.StopPropagation(); }   // Tab no: pasa el foco a los botones
        }

        // ------------------------------------------------------------ avisos

        void OnFeedback(CaseFeedback f)
        {
            if (f.Sfx != CaseSfx.None) Sfx?.Invoke(f.Sfx);
            if (f.Shake)
            {
                grid.AddToClassList("grid--shake");
                grid.schedule.Execute(() => grid.RemoveFromClassList("grid--shake")).ExecuteLater(90);
            }
            if (string.IsNullOrEmpty(f.Toast)) return;
            var t = new Label(f.Toast) { pickingMode = PickingMode.Ignore };
            t.AddToClassList("toast");
            if (f.Tone == ToastTone.Gold) t.AddToClassList("toast--gold");
            if (f.Tone == ToastTone.Bad) t.AddToClassList("toast--bad");
            toastLayer.Add(t);
            while (toastLayer.childCount > 3) toastLayer.RemoveAt(0);
            long ms = (long)(toastSeconds * 1000);
            t.schedule.Execute(() => t.AddToClassList("toast--out")).ExecuteLater(ms);
            t.schedule.Execute(() => t.RemoveFromHierarchy()).ExecuteLater(ms + 350);
        }

        // ------------------------------------------------------------ textos

        static string Kg(float v) => v.ToString("0.0", Inv).Replace('.', ',');
        static string Mult(double m) => m.ToString("0.##", Inv).Replace('.', ',');

        static string CategoryClass(ItemCategory c)
        {
            switch (c)
            {
                case ItemCategory.GoldSilver: return "cat-gold";
                case ItemCategory.GemsPearls: return "cat-gems";
                case ItemCategory.ArtAntiques: return "cat-art";
                default: return "cat-junk";
            }
        }
    }
}
