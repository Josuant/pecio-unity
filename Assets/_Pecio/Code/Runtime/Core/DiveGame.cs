// Pecio — bucle de la inmersión (main.js: frame, entrada, clickMove y avisos). Lee el teclado, el mando y el ratón,
// avanza BoatSim, DiverSim y CameraSim en ese orden, coloca las vistas y traduce los eventos a avisos del HUD.
// Todavía sin tesoros ni maletín (paso 3): la carga es un número fijo.
using System;
using Pecio.Boat;
using Pecio.Boat.Logic;
using Pecio.Camera;
using Pecio.Camera.Logic;
using Pecio.Diver;
using Pecio.Diver.Logic;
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
        [SerializeField] DiveHud hud;

        [Header("Partida (provisional, hasta tener GameState)")]
        [Tooltip("Mejoras de state.js (UPG): velas ×1 / ×1,25 / ×1,5")]
        [SerializeField, Range(0, 2)] int sailLevel;
        [Tooltip("Manguera: 8 / 11 / 14 m")]
        [SerializeField, Range(0, 2)] int hoseLevel;
        [Tooltip("Bomba de aire: 45 / 70 / 100 s")]
        [SerializeField, Range(0, 2)] int airLevel;
        [SerializeField] float cargoKg;

        static readonly double[] Sail = { 1, 1.25, 1.5 }, Hose = { 8, 11, 14 }, Air = { 45, 70, 100 };

        public BoatSim Boat { get; private set; }
        public DiverSim Diver { get; private set; }
        public CameraSim Cam { get; private set; }
        public double Time { get; private set; }
        public bool AtPort => Boat.NearDock && !Diver.InWater;

        double SailMul => Sail[sailLevel];
        double HoseLength => Hose[hoseLevel];
        double AirMax => Air[airLevel];

        // ratón: clic corto = ir allí; doble clic = con ráfaga; botón derecho arrastrado = girar la cámara
        Vector3 downPos; bool down;
        float lastClick = -1;
        bool orbiting; Vector3 orbitStart; double orbitAz, orbitEl;

        void Awake()
        {
            Boat = BoatSim.AtStart();
            Diver = new DiverSim { AirMax = AirMax, Air = AirMax };
            Cam = new CameraSim(Boat.X, Boat.Z);
        }

        void Start() => hud?.Toast("Puerto Albor. WASD o flechas para navegar, Shift para la ráfaga, Espacio para bucear.");

        void Update()
        {
            double dt = Math.Min(UnityEngine.Time.deltaTime, 0.05);
            Time += dt;
            ReadButtons();

            var move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            move = Vector2.ClampMagnitude(move, 1);
            bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton5);

            var be = Boat.Step(dt, Time, new BoatInput { X = move.x, Y = move.y, Sprint = sprint, Playing = true },
                new BoatContext { DiverAboard = !Diver.InWater, CargoKg = cargoKg, SailMultiplier = SailMul });
            var de = Diver.Step(dt, Time, new DiverInput { X = move.x, Y = move.y, Playing = true }, Cam.Az, Boat, HoseLength, cargoKg);
            Cam.Step(dt, new CameraFocus
            {
                BoatX = Boat.X, BoatZ = Boat.Z, BoatAng = Boat.Ang, BoatV = Boat.V, BoatBoost = Boat.Boost,
                DiverInWater = Diver.InWater, DiverX = Diver.X, DiverZ = Diver.Z,
            });

            Announce(be, de);
            boatView.Apply(Boat);
            diverView.Apply(Diver, Boat.Davit);
            cameraView.Apply(Cam);
            if (waterView != null) waterView.Follow(Cam.CenX, Cam.CenZ, Time);
            hud?.Show(this);
        }

        void ReadButtons()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) ToggleDive();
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

        /// <summary>Clic o toque en el diorama: la barca navega hasta allí, o el buzo camina hasta allí.</summary>
        void ClickMove(Vector3 screen, bool fast)
        {
            var ray = cameraView.Camera.ScreenPointToRay(screen);
            bool InBlock(double x, double z) => Math.Abs(x - Cam.CenX) < Geography.Half - 0.3 && Math.Abs(z - Cam.CenZ) < Geography.Half - 0.3;
            if (Diver.State == DiverState.Dive)
            {
                if (!Physics.Raycast(ray, out var hit, 400)) return;
                var (x, z) = ProtoSpace.FromUnity(hit.point);
                if (!InBlock(x, z)) return;
                if (!Diver.SetTarget(x, z, null, Boat, HoseLength)) hud?.Toast("La manguera no llega tan lejos.");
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
            if ((de & DiverEvents.LowAirWarning) != 0) hud.Toast("¡Queda poco aire! Pulsa Espacio para subir o perderás lo último que cogiste.", true);
            if ((de & DiverEvents.OutOfAir) != 0) hud.Toast("Te quedas sin aire y la tripulación te iza a bordo.", true);
        }
    }
}
