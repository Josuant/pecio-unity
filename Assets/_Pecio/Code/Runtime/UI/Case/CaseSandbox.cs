// Pecio — banco de pruebas del maletín (escena Test_Inventory). Carga los JSON, llena el maletín con piezas
// que se pueden combinar y añade una barra para cambiar de modo. No va en el juego final.
using System.Collections.Generic;
using Pecio.Data;
using Pecio.Data.Unity;
using Pecio.Inventory;
using Pecio.Market;
using Pecio.UI.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.UI
{
    [RequireComponent(typeof(CaseView))]
    public sealed class CaseSandbox : MonoBehaviour
    {
        [SerializeField] PecioJsonData data;
        [SerializeField] Vector2Int caseSize = new Vector2Int(6, 5);
        [SerializeField] int seed = 7;
        [SerializeField] int startGold = 300;

        CaseView view;
        ItemFactory factory;
        SystemRandomSource rng;
        string[] notes;

        static readonly string[] Pickups = { "cofre", "mascara", "lingote", "esmeralda", "perla_negra", "anfora_cuerpo", "carta_c", "botella", "concrecion" };
        int nextPickup;

        void Start()
        {
            var catalog = data.LoadCatalog();
            var market = data.LoadMarket();
            notes = data.LoadLoreNotes();
            factory = new ItemFactory(catalog);
            rng = new SystemRandomSource(seed);
            var valuation = new Valuation(catalog);
            var shop = new MarketService(market, valuation, factory);
            shop.NewDay(rng);
            var grid = new InventoryGrid(caseSize.x, caseSize.y);
            var session = new CaseSession(catalog, grid, valuation, new CombineSystem(catalog, factory), shop,
                new Purse { Gold = startGold, Debt = market.Debt });
            if (data.upgrades != null) session.Upgrades = new Upgrades(data.LoadUpgrades());

            // un maletín con un poco de todo: combinaciones pendientes, una pila incompleta, chatarra y una botella con nota
            Put(grid, "corona", 0, 0, gems: new[] { "rubi" });
            Put(grid, "zafiro", 2, 0);
            Put(grid, "idolo", 3, 0);
            Put(grid, "perla", 4, 0);
            Put(grid, "doblones", 5, 0, count: 3);
            Put(grid, "doblones", 5, 1, count: 2);
            Put(grid, "anfora_cuello", 0, 2);
            Put(grid, "anfora_asa", 1, 2);
            Put(grid, "carta_a", 2, 2);
            Put(grid, "carta_b", 2, 3);
            var bottle = Put(grid, "botella", 4, 2);
            bottle.NoteIndex = 1;
            Put(grid, "bota", 5, 3);

            view = GetComponent<CaseView>();
            view.Bind(session, i => i >= 0 && i < notes.Length ? notes[i] : null, rng);
            view.Sfx += s => Debug.Log($"[Pecio] sfx {s}");
            session.DroppedToWorld += it => Debug.Log($"[Pecio] al fondo: {it.Id}");
            session.FlagEarned += f => Debug.Log($"[Pecio] logro: {f}");
            BuildToolbar();
            view.Open(CaseMode.View);
        }

        ItemInstance Put(InventoryGrid grid, string id, int x, int y, int count = 1, IEnumerable<string> gems = null)
        {
            var it = factory.Create(id, count, gems);
            if (!grid.TryPlace(it, x, y, false) && !grid.AutoPlace(it)) Debug.LogWarning($"[Pecio] {id} no cabe en el banco de pruebas");
            return it;
        }

        void BuildToolbar()
        {
            var bar = new VisualElement();
            bar.AddToClassList("sandbox-bar");
            bar.Add(MakeButton("Maletín", () => Reopen(CaseMode.View)));
            bar.Add(MakeButton("Lonja", () => Reopen(CaseMode.Shop)));
            bar.Add(MakeButton("Recoger pieza", () =>
            {
                var it = factory.Create(Pickups[nextPickup++ % Pickups.Length]);
                Reopen(CaseMode.Pickup, it);
            }));
            bar.Add(MakeButton("Nuevo día", () => { view.Session.Market.NewDay(rng); Reopen(view.Session.Mode); }));
            GetComponent<UIDocument>().rootVisualElement.Add(bar);
        }

        void Reopen(CaseMode mode, ItemInstance fromWorld = null)
        {
            view.Close();
            view.Open(mode, fromWorld);
        }

        static Button MakeButton(string text, System.Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            b.AddToClassList("btn--small");
            return b;
        }
    }
}
