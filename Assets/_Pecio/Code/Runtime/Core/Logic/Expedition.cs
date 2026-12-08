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
        /// <summary>La barca entró en otra zona (la placa cambia).</summary>
        public bool ZoneChanged;
        /// <summary>Un lugar que se acaba de descubrir (id de Geography.Sites), o null.</summary>
        public string Discovered;
        /// <summary>Llegaste al rumbo marcado en la carta.</summary>
        public bool PinReached;
    }

    /// <summary>Lo que hicieron los animales en un fotograma.</summary>
    public struct CreatureEvents
    {
        /// <summary>La serpiente empieza a perseguir (gruñido y aviso, una vez por persecución).</summary>
        public bool Growl;
        /// <summary>La serpiente embistió al buzo.</summary>
        public bool Bitten;
        /// <summary>Lo que se le cayó al buzo con el mordisco (ya en el fondo), o null.</summary>
        public WorldItem Dropped;
        /// <summary>Aviso para el HUD (en rojo), o null.</summary>
        public string Toast;
    }

    /// <summary>La etiqueta «Lonja» que flota sobre el muelle, o en el borde del diorama si el muelle queda fuera.</summary>
    public struct PortTag
    {
        public bool Show;
        /// <summary>Dónde va, en coordenadas del prototipo.</summary>
        public double X, Y, Z;
        public string Text;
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
        /// <summary>Notas de las botellas que ya has leído (S.notes), por índice.</summary>
        public readonly SortedSet<int> NotesRead = new SortedSet<int>();
        public readonly Upgrades Upgrades;
        public readonly DayClock Clock = new DayClock();
        public readonly BottleField Bottles;
        public readonly ZoneTracker Zones = new ZoneTracker();
        public readonly ChartMap Chart = new ChartMap();
        public readonly SerpentSim Serpent = new SerpentSim();
        /// <summary>El registro de la sesión de pruebas (TEL).</summary>
        public readonly Telemetry Tel;
        public readonly FishSchools Fish = new FishSchools();
        public readonly Birds Birds = new Birds();
        /// <summary>Lo cerca que está la serpiente cuando persigue, de 0 a 1 (main.js: danger; tiñe de rojo la pantalla).</summary>
        public double Danger { get; private set; }
        /// <summary>Mordiscos de la partida (S.stats.bites).</summary>
        public int Bites { get; private set; }
        /// <summary>Segundos de juego (main.js: T).</summary>
        public double Time { get; private set; }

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
            Tel = new Telemetry(() => Clock.Day, () => $"{Clock.Hour:00}:{Clock.Minute:00}");
            Chart.Reveal(Geography.Start.X, Geography.Start.Z, ChartMap.StartRadius);
            Chart.Reveal(Geography.PortCenter.X, Geography.PortCenter.Z, ChartMap.PortRadius);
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
            if (wi.FromBottle) Tel.Log("pickup", ("id", wi.Id), ("z", Zones.Current), ("bm", 1));
            else Tel.Log("pickup", ("id", wi.Id), ("z", Zones.Current));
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
        public void CountDive(BoatSim boat = null)
        {
            Dives++;
            double depth = boat == null ? 0 : Math.Floor(Seabed.DepthAt(boat.X, boat.Z) * 10 + 0.5) / 10;
            Tel.Log("dive_start", ("depth", depth), ("z", Zones.Current));
        }

        /// <summary>El buzo vuelve a bordo: cuánto duró, cuántas piezas trajo y por qué subió.</summary>
        public void EndDive(DiverSim diver) =>
            Tel.Log("dive_end", ("dur", Tel.DiveSeconds), ("n", diver.PickedThisDive.Count), ("why", diver.Why == AscentReason.Air ? "air" : "up"));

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
            Time += dt;
            if (Clock.Step(dt)) { Market.NewDay(marketRandom); ev.NewDay = true; Tel.Log("day"); }
            ev.Bottle = Bottles.Step(dt, boat.X, boat.Z, diver.State == DiverState.Boat, cenX, cenZ, out ev.BottleSighted);
            if (ev.Bottle != null && ev.Bottle.Treasure == null) { Purse.Gold += ev.Bottle.Gold; Tel.Log("bottle", ("r", "gold"), ("g", ev.Bottle.Gold)); }
            if (ev.Bottle?.Treasure != null) Tel.Log("bottle", ("r", "map"), ("id", ev.Bottle.Treasure.Id));
            if (ev.Bottle?.Treasure != null) Chart.Reveal(ev.Bottle.Treasure.X, ev.Bottle.Treasure.Z, 10);
            ev.ZoneChanged = Zones.Step(dt, Time, boat.X, boat.Z, out ev.Discovered);
            if (ev.ZoneChanged) Tel.Log("zone", ("z", World.Logic.Zones.Name(Zones.Current)));
            ev.PinReached = Chart.Step(dt, boat.X, boat.Z);
            SonarWait = Math.Max(0, SonarWait - dt); SonarAge += dt;
            Field.StepSonar(dt);
            Field.StepRespawn(dt, Loot, boat.X, boat.Z);
            return ev;
        }

        /// <summary>
        /// Un fotograma de los animales (main.js: updateCreatures): la serpiente persigue y muerde al buzo que baja a
        /// La Garganta; los peces se apartan de él. Un mordisco quita un 35 % del aire, empuja al buzo y le hace soltar
        /// lo último que cogió, que cae al fondo a 3 m.
        /// </summary>
        public CreatureEvents StepCreatures(double dt, DiverSim diver)
        {
            var ev = new CreatureEvents();
            bool down = diver.State == DiverState.Dive;
            (double X, double Y, double Z)? dpos = down ? (diver.X, diver.Y + 0.5, diver.Z) : ((double, double, double)?)null;
            Serpent.Step(dt, dpos);
            double close = down ? Serpent.Dist(diver.X, diver.Y + 0.5, diver.Z) : 99;
            Danger = Damp(Danger, Serpent.Chase ? Clamp(1 - close / 10, 0.2, 1) : 0, 3, dt);
            if (Serpent.Chase && !Serpent.Warned)
            {
                Serpent.Warned = true; ev.Growl = true;
                ev.Toast = "Algo largo se mueve en la oscuridad de La Garganta…";
            }
            if (!Serpent.Chase) Serpent.Warned = false;
            if (down && close < SerpentSim.BiteRange && Serpent.Cool <= 0)
            {
                var (ux, uz) = Serpent.Bite(diver.X, diver.Z);
                Bites++; ev.Bitten = true; Tel.Log("bite");
                diver.Air -= AirSeconds * 0.35;
                diver.Bite = 1; diver.Vx = ux * 6; diver.Vz = uz * 6;
                object lost = null;
                if (diver.PickedThisDive.Count > 0) { lost = diver.PickedThisDive[diver.PickedThisDive.Count - 1]; diver.PickedThisDive.RemoveAt(diver.PickedThisDive.Count - 1); }
                if (lost is ItemInstance it && Grid.Contains(it))
                {
                    Grid.Remove(it);
                    ev.Dropped = Field.Spawn(it.Id, diver.X + ux * 3, diver.Z + uz * 3, note: it.NoteIndex, instance: it);
                    ev.Toast = $"¡La serpiente te embiste! Se te cae {Valuation.DisplayName(it)}.";
                }
                else ev.Toast = "¡La serpiente te embiste! Pierdes aire.";
            }
            diver.Bite = Math.Max(0, diver.Bite - dt);
            Fish.Step(Time, down ? (diver.X, diver.Z) : ((double, double)?)null);
            Birds.Step(Time);
            return ev;
        }

        /// <summary>Rojo en los bordes de la pantalla (main.js: uDanger): la serpiente cerca, o el aire por debajo del 20 % (latiendo).</summary>
        public double ScreenDanger(DiverSim diver) =>
            Danger + (diver.State == DiverState.Dive && diver.Air < AirSeconds * 0.2 ? 0.25 + 0.2 * Math.Sin(Time * 6) : 0);

        /// <summary>La etiqueta de la Lonja (main.js: updatePortTag): con el buzo a bordo, fuera del puerto, y si el muelle se ve o llevas algo que vender.</summary>
        public PortTag PortTagFor(BoatSim boat, DiverSim diver, double cenX, double cenZ)
        {
            var d = Geography.DockPoint;
            double dx = d.X - cenX, dz = d.Z - cenZ, m = Math.Max(Math.Abs(dx), Math.Abs(dz));
            bool inside = m < Geography.Half - 1;
            var t = new PortTag { Show = diver.State == DiverState.Boat && !AtPort(boat, diver) && (inside || Grid.Items.Count > 0) };
            if (!t.Show) return t;
            if (inside) { t.X = d.X; t.Y = 2.4; t.Z = d.Z; t.Text = "Lonja · atraca aquí"; }
            else
            {
                t.X = cenX + dx * (Geography.Half - 0.6) / m; t.Y = 1.6; t.Z = cenZ + dz * (Geography.Half - 0.6) / m;
                t.Text = $"Lonja · {Math.Floor(DistanceToDock(boat) + 0.5):0} m"; // Math.round de JS
            }
            return t;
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
