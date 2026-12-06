// Pecio — bucle de la inmersión (main.js: frame, entrada, clickMove, interact y avisos). Lee el teclado, el mando
// y el ratón, avanza BoatSim, DiverSim y CameraSim en ese orden, deja a Expedition coger, excavar, perder y atracar,
// abre el maletín (o la Lonja en el puerto) y traduce los eventos a avisos del HUD.
using System;
using Pecio.Boat;
using Pecio.Boat.Logic;
using Pecio.Camera;
using Pecio.Camera.Logic;
using Pecio.Core.Logic;
using Pecio.Data.Unity;
using Pecio.Diver;
using Pecio.Diver.Logic;
using Pecio.Inventory;
using Pecio.Market;
using Pecio.Treasure;
using Pecio.UI;
using Pecio.UI.Logic;
using Pecio.World;
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.Core
{
    public sealed class DiveGame : MonoBehaviour
    {
        [Header("Escena")]
        [SerializeField] BoatView boatView;
        [SerializeField] DiverView diverView;
        [SerializeField] DioramaCamera cameraView;
        [SerializeField] WaterView waterView;
        [SerializeField] TreasureView treasureView;
        [SerializeField] CaseView caseView;
        [SerializeField] DiveHud hud;

        [Header("Datos")]
        [SerializeField] PecioJsonData data;
        [Tooltip("Semilla del azar: dónde salen los tesoros sueltos y los encargos del día.")]
        [SerializeField] int seed = 12345;

        [Header("Partida (provisional, hasta tener GameState)")]
        [Tooltip("Mejoras de state.js (UPG): velas ×1 / ×1,25 / ×1,5")]
        [SerializeField, Range(0, 2)] int sailLevel;
        [Tooltip("Manguera: 8 / 11 / 14 m")]
        [SerializeField, Range(0, 2)] int hoseLevel;
        [Tooltip("Bomba de aire: 45 / 70 / 100 s")]
        [SerializeField, Range(0, 2)] int airLevel;
        [Tooltip("Maletín de cuero: 6×5, 8×5, 8×6, 10×6")]
        [SerializeField] Vector2Int caseSize = new Vector2Int(6, 5);

        static readonly double[] Sail = { 1, 1.25, 1.5 }, Hose = { 8, 11, 14 }, Air = { 45, 70, 100 };
        const string OutOfAir = "Te quedas sin aire y la tripulación te iza a bordo.";

        public BoatSim Boat { get; private set; }
        public DiverSim Diver { get; private set; }
        public CameraSim Cam { get; private set; }
        public Expedition Expedition { get; private set; }
        public CaseSession Case { get; private set; }
        public double Time { get; private set; }
        public bool AtPort => Expedition.AtPort(Boat, Diver);
        public bool CaseOpen => Case != null && Case.IsOpen;

        double SailMul => Sail[sailLevel];
        double HoseLength => Hose[hoseLevel];
        double AirMax => Air[airLevel];

        // ratón: clic corto = ir allí; doble clic = con ráfaga; botón derecho arrastrado = girar la cámara
        Vector3 downPos; bool down;
        float lastClick = -1;
        bool orbiting; Vector3 orbitStart; double orbitAz, orbitEl;
        int caseClosedFrame = -10;
        string[] notes;
        SystemRandomSource marketRandom;

        void Awake()
        {
            Boat = BoatSim.AtStart();
            Diver = new DiverSim { AirMax = AirMax, Air = AirMax };
            Cam = new CameraSim(Boat.X, Boat.Z);

            var catalog = data.LoadCatalog();
            notes = data.LoadLoreNotes();
            Expedition = new Expedition(catalog, data.LoadMarket(), data.LoadSeabedLoot(), data.LoadPlacements(), caseSize.x, caseSize.y, seed);
            marketRandom = new SystemRandomSource(seed);
            Expedition.Market.NewDay(marketRandom);

            Case = new CaseSession(catalog, Expedition.Grid, Expedition.Valuation, Expedition.Combine, Expedition.Market, Expedition.Purse);
            Case.DroppedToWorld += it => Expedition.DropToWorld(it, Diver, Boat);
            Case.Discovered += it => Expedition.Found.Add(it.Id);
            Case.FlagEarned += f => hud?.Toast(Expedition.EarnFlag(f), ToastTone.Gold);
            if (caseView != null)
            {
                caseView.Bind(Case, i => i >= 0 && i < notes.Length ? notes[i] : null, marketRandom);
                caseView.Closed += () => caseClosedFrame = UnityEngine.Time.frameCount;
            }
            treasureView?.Bind(Expedition.Field, catalog);
        }

        void Start()
        {
            hud?.Toast("Puerto Albor. WASD o flechas para navegar, Shift para la ráfaga, Espacio para bucear.");
            hud?.Toast($"El astillero Medusa espera {CaseSession.Gold(Expedition.Purse.Debt)} doblones. Busca destellos en el fondo y vende en la Lonja.");
        }

        void Update()
        {
            double dt = Math.Min(UnityEngine.Time.deltaTime, 0.05);
            Time += dt;

            // con el maletín abierto la partida se para (main.js: S.mode === 'case'); la cámara sigue
            if (!CaseOpen)
            {
                ReadButtons();
                if (!CaseOpen) Simulate(dt);
            }
            Cam.Step(dt, new CameraFocus
            {
                BoatX = Boat.X, BoatZ = Boat.Z, BoatAng = Boat.Ang, BoatV = Boat.V, BoatBoost = Boat.Boost,
                DiverInWater = Diver.InWater, DiverX = Diver.X, DiverZ = Diver.Z,
            });

            boatView.Apply(Boat);
            diverView.Apply(Diver, Boat.Davit);
            cameraView.Apply(Cam);
            if (waterView != null) waterView.Follow(Cam.CenX, Cam.CenZ, Time);
            treasureView?.Tick(Time, Cam.CenX, Cam.CenZ);
            hud?.Show(this);
        }

        void Simulate(double dt)
        {
            var move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            move = Vector2.ClampMagnitude(move, 1);
            bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton5);
            double cargo = Expedition.CargoKg;

            var be = Boat.Step(dt, Time, new BoatInput { X = move.x, Y = move.y, Sprint = sprint, Playing = true },
                new BoatContext { DiverAboard = !Diver.InWater, CargoKg = cargo, SailMultiplier = SailMul });
            var de = Diver.Step(dt, Time, new DiverInput { X = move.x, Y = move.y, Playing = true }, Cam.Az, Boat, HoseLength, cargo);

            Announce(be, de);
            if ((de & DiverEvents.ReachedItem) != 0) Handle(Expedition.Reached(Diver.ReachedItem, Diver));
            if (CaseOpen) return;
            Expedition.StepDig(dt, InteractHeld, Diver);
            Expedition.Field.StepRespawn(dt, Expedition.Loot, Boat.X, Boat.Z);
        }

        static bool InteractHeld => Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.JoystickButton2);

        void ReadButtons()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) ToggleDive();
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton2)) Handle(Expedition.Interact(Diver, Boat));
            if ((Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.JoystickButton6))
                && UnityEngine.Time.frameCount > caseClosedFrame + 1)
                OpenCase(Expedition.CaseOpensAsShop(Boat, Diver) ? CaseMode.Shop : CaseMode.View);
            if (CaseOpen) return;
            if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.JoystickButton4)) Cam.Rotate(-1);
            if (Input.GetKeyDown(KeyCode.X)) Cam.Rotate(1);
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton3))
            {
                Cam.ToggleView();
                hud?.Toast(Cam.Cen ? "Vista cenital: la carta náutica" : "Vista diorama");
            }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0) Cam.Wheel(-wheel); // rueda hacia ti = alejar, como deltaY > 0 en el navegador

            if (Input.GetMouseButtonDown(1)) { orbiting = true; orbitStart = Input.mousePosition; orbitAz = Cam.AzT; orbitEl = Cam.ElT; }
            if (orbiting)
            {
                var d = Input.mousePosition - orbitStart;
                Cam.Orbit(orbitAz, orbitEl, d.x, -d.y);
                if (Input.GetMouseButtonUp(1)) orbiting = false;
            }

            if (Input.GetMouseButtonDown(0)) { down = true; downPos = Input.mousePosition; }
            if (Input.GetMouseButtonUp(0) && down)
            {
                down = false;
                if ((Input.mousePosition - downPos).magnitude < 8)
                {
                    bool dbl = UnityEngine.Time.unscaledTime - lastClick < 0.33f;
                    lastClick = UnityEngine.Time.unscaledTime;
                    ClickMove(Input.mousePosition, dbl);
                }
            }
        }

        void ToggleDive()
        {
            switch (Diver.Toggle(Boat, AirMax))
            {
                case DiveToggleResult.TooFast: hud?.Toast("Frena para echar el ancla."); break;
                case DiveToggleResult.TooShallow: hud?.Toast("Aquí hay muy poco fondo para bucear."); break;
            }
        }

        void Handle(InteractResult r)
        {
            switch (r)
            {
                case InteractResult.PickedUp:
                    var o = Expedition.LastPickup;
                    if (o.Stored) hud?.Toast(o.Toast, o.Gold ? ToastTone.Gold : ToastTone.Info);
                    else OpenCase(CaseMode.Pickup, o.Item);
                    break;
                case InteractResult.OpenShop: OpenCase(CaseMode.Shop); break;
                case InteractResult.TooFastToDock: hud?.Toast("Frena para atracar."); break;
            }
        }

        void OpenCase(CaseMode mode, ItemInstance fromWorld = null)
        {
            if (caseView == null || CaseOpen) return;
            Expedition.Field.CancelDig();
            down = false; orbiting = false;
            caseView.Open(mode, fromWorld);
        }

        /// <summary>Clic o toque en el diorama: la barca navega hasta allí, o el buzo camina hasta allí (o hasta el tesoro).</summary>
        void ClickMove(Vector3 screen, bool fast)
        {
            var ray = cameraView.Camera.ScreenPointToRay(screen);
            bool InBlock(double x, double z) => Math.Abs(x - Cam.CenX) < Geography.Half - 0.3 && Math.Abs(z - Cam.CenZ) < Geography.Half - 0.3;
            if (Diver.State == DiverState.Dive)
            {
                if (!Physics.Raycast(ray, out var hit, 400)) return;
                var (x, z) = ProtoSpace.FromUnity(hit.point);
                if (!InBlock(x, z)) return;
                var it = Expedition.Field.Nearest(x, z, Treasure.Logic.TreasureField.TapRadius);
                if (it != null) { x = it.X; z = it.Z; }
                if (!Diver.SetTarget(x, z, it, Boat, HoseLength)) hud?.Toast("La manguera no llega tan lejos.");
            }
            else if (Diver.State == DiverState.Boat)
            {
                if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float dist)) return;
                var (x, z) = ProtoSpace.FromUnity(ray.GetPoint(dist));
                if (!InBlock(x, z)) return;
                if (!Boat.SetTarget(x, z, fast)) hud?.Toast("Ahí no hay agua para la barca.");
            }
        }

        void Announce(BoatEvents be, DiverEvents de)
        {
            if (hud == null) return;
            if ((be & BoatEvents.Grounded) != 0) hud.Toast("¡Encallas! Da marcha atrás (S).");
            if ((be & BoatEvents.HitEdge) != 0) hud.Toast("Más allá, el diorama termina.");
            if ((de & DiverEvents.LowAirWarning) != 0) hud.Toast("¡Queda poco aire! Pulsa Espacio para subir o perderás lo último que cogiste.", ToastTone.Bad);
            if ((de & DiverEvents.OutOfAir) != 0) hud.Toast(Expedition.LoseOnAscent(Diver.LostOnAscent, Diver, OutOfAir), ToastTone.Bad);
        }
    }
}
