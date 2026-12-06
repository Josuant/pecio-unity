// Pecio — la partida de buceo sin Unity: el maletín, la bolsa, la Lonja y las mejoras junto con los tesoros del
// fondo, las botellas a la deriva, el sonar y el reloj del día (main.js: interact, pickup, forcedAscent,
// bus.dropToWorld, bus.onCarta, sonar, catchBottle, frame → newDay, updatePrompt y S.atPort).
// DiveGame lee el teclado y dibuja; lo que pasa al coger, excavar, perder, atracar o navegar se decide aquí.
using System;
using System.Collections.Generic;
using Pecio.Boat.Logic;
using Pecio.Data;
using Pecio.Diver.Logic;
using Pecio.Inventory;
using Pecio.Market;
using Pecio.Treasure.Logic;
using Pecio.UI.Logic;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Core.Logic
{
    public enum InteractResult
    {
        None,
        /// <summary>Lo cogió: mira LastPickup.</summary>
        PickedUp,
        /// <summary>Empieza a excavar un montículo (hay que mantener E).</summary>
        DigStarted,
        /// <summary>Atraca en la Lonja: abrir el maletín en modo tienda.</summary>
        OpenShop,
        /// <summary>«Frena para atracar.»</summary>
        TooFastToDock,
    }

    /// <summary>Qué pasó al coger un tesoro del fondo.</summary>
    public sealed class PickupOutcome
    {
        public ItemInstance Item;
        /// <summary>Cupo en el maletín. Si no, el juego abre el maletín en modo recogida con la pieza en la mano.</summary>
        public bool Stored;
        public bool IsNew;
        /// <summary>Una pieza del maletín con la que se puede combinar, o null.</summary>
        public ItemInstance Mate;
        /// <summary>Aviso para el HUD (null si no cupo) y si va en dorado.</summary>
        public string Toast;
        public bool Gold;
    }

    /// <summary>Lo que pasó en el mundo en un fotograma (fuera del buzo y la barca).</summary>
    public struct WorldEvents
    {
        /// <summary>Amaneció un día nuevo: la Lonja ya tiene encargos nuevos.</summary>
        public bool NewDay;
        /// <summary>La primera botella entró en el bloque del diorama.</summary>
        public bool BottleSighted;
        /// <summary>La barca recogió una botella (ya cobrada o con su tesoro en el fondo), o null.</summary>
        public BottleCatch Bottle;
    }

    public sealed class Expedition
    {
        /// <summary>A menos de esto del muelle y con el buzo a bordo, estás en el puerto.</summary>
        public const double PortRadius = 5;
        /// <summary>Más rápido que esto no se atraca ni se abre la Lonja.</summary>
        public const double MaxDockSpeed = 1.2;
        /// <summary>Segundos entre pulsos del sonar (balance.json: sonar.cooldown) y lo que dura el anillo.</summary>
        public const double SonarCooldown = 6, SonarRingSeconds = 2.6;

        public readonly ItemCatalog Catalog;
        public readonly ItemFactory Factory;
        public readonly InventoryGrid Grid;
        public readonly Valuation Valuation;
        public readonly CombineSystem Combine;
        public readonly MarketService Market;
        public readonly Purse Purse;
        public readonly TreasureField Field;
        public readonly SeabedLootConfig Loot;
        public readonly ProtoRandom Random;
        /// <summary>Tesoros que ya están en el catálogo de la bitácora (S.found).</summary>
        public readonly HashSet<string> Found = new HashSet<string>();
        /// <summary>Logros (S.flags): "corona", "idolo", "anfora", "carta".</summary>
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly Upgrades Upgrades;
        public readonly DayClock Clock = new DayClock();
        public readonly BottleField Bottles;

        public PickupOutcome LastPickup { get; private set; }
        /// <summary>Se unió la carta: el cofre está a la vista y la boya roja flota encima (S.mapRevealed).</summary>
        public bool MapRevealed { get; private set; }
        /// <summary>Inmersiones de la partida (S.stats.dives).</summary>
        public int Dives { get; private set; }

        /// <summary>Sonar: segundos hasta el siguiente pulso, desde el último y dónde fue.</summary>
        public double SonarWait { get; private set; }
        public double SonarAge { get; private set; } = 9;
        public double SonarX { get; private set; }
        public double SonarZ { get; private set; }

        /// <param name="caseCols">Tamaño del maletín si no hay mejoras; con ellas manda la mejora del maletín.</param>
        public Expedition(ItemCatalog catalog, MarketConfig market, SeabedLootConfig loot, IEnumerable<TreasurePlacement> placements,
            int caseCols = 6, int caseRows = 5, int seed = 12345, IEnumerable<UpgradeDef> upgrades = null, DriftBottleConfig bottles = null)
        {
            Catalog = catalog;
            Factory = new ItemFactory(catalog);
            Upgrades = new Upgrades(upgrades);
            if (upgrades != null) (caseCols, caseRows) = Upgrades.CaseSize;
            Grid = new InventoryGrid(caseCols, caseRows);
            Valuation = new Valuation(catalog);
            Combine = new CombineSystem(catalog, Factory);
            Market = new MarketService(market, Valuation, Factory);
            Purse = new Purse { Gold = market.StartGold, Debt = market.Debt };
            Loot = loot;
            Random = new ProtoRandom(seed);
            Field = new TreasureField(Random);
            Field.Populate(placements, loot);
            Bottles = new BottleField(bottles, Field, Random);
        }

        /// <summary>Lo que pesa el maletín: frena la barca y al buzo.</summary>
        public double CargoKg => Valuation.TotalWeight(Grid.Items);
        public int CaseValue => Valuation.TotalValue(Grid.Items);

        // lo que dan las mejoras (state.js: upVal)
        public double HoseLength => Upgrades.HoseLength;
        public double AirSeconds => Upgrades.AirSeconds;
        public double SailMultiplier => Upgrades.SailMultiplier;
        public bool HasSonar => Upgrades.HasSonar;

        public static bool AtPort(BoatSim boat, DiverSim diver) =>
            !diver.InWater && Hypot(boat.X - Geography.DockPoint.X, boat.Z - Geography.DockPoint.Z) < PortRadius;

        public static double DistanceToDock(BoatSim boat) => Hypot(Geography.DockPoint.X - boat.X, Geography.DockPoint.Z - boat.Z);

        // ---------------------------------------------------------------- acciones

        /// <summary>E: en el fondo, coger o empezar a excavar lo que tiene delante; en el puerto, atracar.</summary>
        public InteractResult Interact(DiverSim diver, BoatSim boat)
        {
            if (diver.State == DiverState.Dive)
            {
                var it = Field.Nearest(diver.X, diver.Z);
                if (it == null) return InteractResult.None;
                if (it.Buried) { Field.StartDig(it, auto: false); return InteractResult.DigStarted; }
                Pickup(it, diver);
                return InteractResult.PickedUp;
            }
            if (diver.State == DiverState.Boat && AtPort(boat, diver))
            {
                if (Math.Abs(boat.V) > MaxDockSpeed) return InteractResult.TooFastToDock;
                boat.V = 0;
                return InteractResult.OpenShop;
            }
            return InteractResult.None;
        }

        /// <summary>¿El maletín se abre como Lonja? (Tab en el puerto, parado y a bordo.)</summary>
        public static bool CaseOpensAsShop(BoatSim boat, DiverSim diver) => AtPort(boat, diver) && Math.Abs(boat.V) < MaxDockSpeed;

        /// <summary>El buzo llegó al tesoro que se tocó en la pantalla: excavarlo solo o cogerlo.</summary>
        public InteractResult Reached(object target, DiverSim diver)
        {
            if (!(target is WorldItem it) || !Field.Contains(it) || Hypot(it.X - diver.X, it.Z - diver.Z) >= TreasureField.ReachRadius)
                return InteractResult.None;
            if (it.Buried) { Field.StartDig(it, auto: true); return InteractResult.DigStarted; }
            Pickup(it, diver);
            return InteractResult.PickedUp;
        }

        /// <summary>Coge un tesoro del fondo: al maletín si cabe; si no, el juego abre el maletín en modo recogida.</summary>
        public PickupOutcome Pickup(WorldItem wi, DiverSim diver)
        {
            Field.Remove(wi);
            var inst = wi.Instance as ItemInstance;
            if (inst == null) { inst = Factory.Create(wi.Id); inst.NoteIndex = wi.NoteIndex; }
            bool isNew = Found.Add(wi.Id);
            diver.PickedThisDive.Add(inst);

            var o = new PickupOutcome { Item = inst, IsNew = isNew };
            if (Grid.AutoPlace(inst))
            {
                o.Stored = true;
                foreach (var other in Grid.Items)
                    if (other != inst && (Combine.Check(inst, other) != CombineKind.None || Combine.Check(other, inst) != CombineKind.None)) { o.Mate = other; break; }
                string name = Valuation.DisplayName(inst);
                o.Toast = $"{(isNew ? "Nuevo en tu catálogo: " : "Guardado: ")}{name} · {CaseSession.Gold(Valuation.ValueOf(inst))}"
                          + (o.Mate != null ? $". Combina con {Valuation.DisplayName(o.Mate)} en el maletín (Tab)" : "");
                o.Gold = isNew || o.Mate != null;
            }
            LastPickup = o;
            return o;
        }

        /// <summary>Un fotograma de excavar; devuelve el tesoro cuando queda al descubierto.</summary>
        public WorldItem StepDig(double dt, bool holding, DiverSim diver) =>
            Field.StepDig(dt, holding, diver.State == DiverState.Dive, diver.X, diver.Z);

        /// <summary>
        /// Al quedarse sin aire se pierde lo último que cogió: sale del maletín y vuelve al fondo donde está el buzo.
        /// Devuelve el aviso completo.
        /// </summary>
        public string LoseOnAscent(object lost, DiverSim diver, string reason)
        {
            if (lost is ItemInstance it && Grid.Contains(it))
            {
                Grid.Remove(it);
                Field.Spawn(it.Id, diver.X, diver.Z, note: it.NoteIndex, instance: it);
                return $"{reason} Pierdes {Valuation.DisplayName(it)} en el fondo.";
            }
            return reason;
        }

        /// <summary>Devolver al mar desde el maletín (o lo que no cupo al cerrar): cae junto al buzo o junto a la barca.</summary>
        public WorldItem DropToWorld(ItemInstance it, DiverSim diver, BoatSim boat)
        {
            double x, z;
            if (diver.State == DiverState.Dive) { x = diver.X + Random.Range(-0.6, 0.6); z = diver.Z + Random.Range(-0.6, 0.6); }
            else { x = boat.X + Random.Range(-1.5, 1.5); z = boat.Z + Random.Range(-1.5, 1.5); }
            return Field.Spawn(it.Id, x, z, note: it.NoteIndex, instance: it);
        }

        /// <summary>Un logro del maletín. Con la carta unida aparece el cofre: devuelve el aviso, o null.</summary>
        public string EarnFlag(string flag)
        {
            if (!Flags.Add(flag) || flag != "carta" || Field.Chest == null) return null;
            Field.Reveal(Field.Chest);
            MapRevealed = true;
            return "La carta señala una X sobre La Garganta. Una boya roja marca el lugar.";
        }

        /// <summary>El buzo empieza a bajar: una inmersión más.</summary>
        public void CountDive() => Dives++;

        /// <summary>
        /// Q: un pulso del sonar desde la barca (o desde el buzo, si está abajo). Hace latir los tesoros cercanos.
        /// Devuelve el aviso, o null si aún se está recargando.
        /// </summary>
        public string Sonar(DiverSim diver, BoatSim boat)
        {
            if (!HasSonar) return "Necesitas el sonar de latón (Lonja).";
            if (SonarWait > 0) return null;
            SonarWait = SonarCooldown; SonarAge = 0;
            bool aboard = diver.State == DiverState.Boat;
            SonarX = aboard ? boat.X : diver.X; SonarZ = aboard ? boat.Z : diver.Z;
            int n = Field.Ping(SonarX, SonarZ);
            return n > 0 ? $"El sonar devuelve {n} eco{(n > 1 ? "s" : "")}." : "Silencio en el sonar.";
        }

        /// <summary>
        /// Un fotograma del mundo mientras se juega: el reloj (y los encargos del día nuevo), las botellas, el sonar y
        /// la reposición de tesoros sueltos. cenX, cenZ: el centro del bloque del diorama.
        /// </summary>
        public WorldEvents StepWorld(double dt, BoatSim boat, DiverSim diver, double cenX, double cenZ, IRandomSource marketRandom)
        {
            var ev = new WorldEvents();
            if (Clock.Step(dt)) { Market.NewDay(marketRandom); ev.NewDay = true; }
            ev.Bottle = Bottles.Step(dt, boat.X, boat.Z, diver.State == DiverState.Boat, cenX, cenZ, out ev.BottleSighted);
            if (ev.Bottle != null && ev.Bottle.Treasure == null) Purse.Gold += ev.Bottle.Gold;
            SonarWait = Math.Max(0, SonarWait - dt); SonarAge += dt;
            Field.StepSonar(dt);
            Field.StepRespawn(dt, Loot, boat.X, boat.Z);
            return ev;
        }

        /// <summary>Después de comprar una mejora: el maletín crece (lo demás se lee al usarlo).</summary>
        public void ApplyUpgrades()
        {
            var (c, r) = Upgrades.CaseSize;
            if (c != Grid.Cols || r != Grid.Rows) Grid.Resize(Math.Max(c, Grid.Cols), Math.Max(r, Grid.Rows));
        }

        // ---------------------------------------------------------------- textos

        /// <summary>La línea de ayuda de abajo (main.js: updatePrompt).</summary>
        public string Prompt(DiverSim diver, BoatSim boat)
        {
            if (diver.State == DiverState.Dive)
            {
                if (Field.Digging != null) return $"Excavando… {(int)Math.Round(Field.DigProgress * 100)} %";
                var it = Field.Nearest(diver.X, diver.Z);
                if (it != null) return it.Buried ? "E (mantener) · Excavar el montículo" : $"E · Recoger {Catalog.Get(it.Id).Name}";
                return "Espacio · Subir al barco · busca destellos en el fondo";
            }
            if (diver.State == DiverState.Boat)
            {
                if (AtPort(boat, diver)) return "E · Atracar en la Lonja";
                if (Seabed.DepthAt(boat.X, boat.Z) < DiverSim.MinDiveDepth) return "Muy poco fondo para bucear";
                if (Math.Abs(boat.V) > DiverSim.MaxAnchorSpeed) return "Frena (S) para fondear";
                return "Espacio · Echar el ancla y bucear";
            }
            return "";
        }
    }
}
