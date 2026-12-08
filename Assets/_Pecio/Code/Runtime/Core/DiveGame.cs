// Pecio — bucle de la inmersión (main.js: frame, entrada, clickMove, interact y avisos). Lee el teclado, el mando
// y el ratón, avanza BoatSim, DiverSim y CameraSim en ese orden, deja a Expedition coger, excavar, perder, atracar,
// el reloj del día, las botellas y el sonar, abre el maletín (o la Lonja en el puerto) y traduce los eventos a
// avisos del HUD. Al saldar la deuda enseña el recibo final.
using System;
using Pecio.Audio;
using Pecio.Audio.Logic;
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
        static readonly int FocusId = Shader.PropertyToID("_PecioFocus");

        [SerializeField] BoatView boatView;
        [SerializeField] DiverView diverView;
        [SerializeField] DioramaCamera cameraView;
        [SerializeField] WaterView waterView;
        [SerializeField] TreasureView treasureView;
        [SerializeField] CaseView caseView;
        [SerializeField] BottleView bottleView;
        [SerializeField] BuoyView buoyView;
        [SerializeField] DayLightView dayLight;
        [SerializeField] CreaturesView creaturesView;
        [SerializeField] EffectsView effectsView;
        [SerializeField] AudioDirector sound;
        [SerializeField] VitrinaView vitrina;
        [Tooltip("La mesa y el zócalo de nogal: acompañan a la vitrina.")]
        [SerializeField] StudioView studio;
        [Tooltip("La placa de latón con el nombre de la zona, en la cara del zócalo que mira a la cámara.")]
        [SerializeField] PlaqueView plaque;
        [Tooltip("El faro de Puerto Albor: su linterna y el haz que gira de noche.")]
        [SerializeField] LighthouseView lighthouse;
        [Tooltip("El decorado del mundo: arrecife, puerto, columnas, Coloso y pecio.")]
        [SerializeField] DecorView decor;
        [Tooltip("Árboles, islotes que flotan, ruinas, corales, kelp y nadadores de Meshy (WorldDressing).")]
        [SerializeField] DressingView dressing;
        [Tooltip("Las nubes por encima del diorama.")]
        [SerializeField] CloudsView clouds;
        [Tooltip("La Guarida del Kraken: otro diorama que sube de la mesa al acercarse y se funde con la vitrina.")]
        [SerializeField] LairView lair;
        [Tooltip("El kraken, lo que vuela y el cañón de la barca.")]
        [SerializeField] KrakenView krakenView;
        [Tooltip("Cortar el mundo en el bloque del diorama, como la vitrina del prototipo.")]
        [SerializeField] bool clipToVitrina = true;
        [SerializeField] ChartView chartView;
        [SerializeField] LogbookView logbookView;
        [SerializeField] DiveHud hud;

        [Header("Datos")]
        [SerializeField] PecioJsonData data;
        [Tooltip("Semilla del azar: dónde salen los tesoros sueltos y los encargos del día.")]
        [SerializeField] int seed = 12345;

        [Header("Pruebas")]
        [Tooltip("Doblones de más al empezar, para probar las mejoras y la deuda sin bucear tanto.")]
        [SerializeField] int extraGold;
        [Tooltip("Hora al empezar (0 medianoche, 0,5 mediodía; el juego empieza a las 0,36). Para ver la noche y el faro sin esperar.")]
        [SerializeField, Range(0, 1)] float startClock = (float)DayClock.StartClock;

        const string OutOfAir = "Te quedas sin aire y la tripulación te iza a bordo.";

        public BoatSim Boat { get; private set; }
        public DiverSim Diver { get; private set; }
        public CameraSim Cam { get; private set; }
        public Expedition Expedition { get; private set; }
        /// <summary>Espuma, burbujas y el anillo del toque (solo se ven; no cambian la partida).</summary>
        public readonly Effects Fx = new Effects();
        /// <summary>Las ondas de la barca en la superficie (para Pecio/Water).</summary>
        public readonly Wake Wake = new Wake();
        public CaseSession Case { get; private set; }
        /// <summary>El combate con el kraken de la guarida.</summary>
        public KrakenFight Kraken { get; private set; }
        /// <summary>La barca está en la guarida del kraken, ya fundida con la vitrina.</summary>
        public bool InLair => lairShown && Lair.Inside(Boat.X, Boat.Z);
        public double Time { get; private set; }
        public bool AtPort => Expedition.AtPort(Boat, Diver);
        public bool CaseOpen => Case != null && Case.IsOpen;

        public bool ChartOpen => chartView != null && chartView.FullOpen;
        public bool LogOpen => logbookView != null && logbookView.IsOpen;
        public bool Paused => CaseOpen || ChartOpen || LogOpen || (hud != null && hud.WinShown);

        double SailMul => Expedition.SailMultiplier;
        double HoseLength => Expedition.HoseLength;
        double AirMax => Expedition.AirSeconds;

        // ratón: clic corto = ir allí; doble clic = con ráfaga; botón derecho arrastrado = girar la cámara
        Vector3 downPos; bool down;
        float lastClick = -1;
        bool orbiting; Vector3 orbitStart; double orbitAz, orbitEl;
        int caseClosedFrame = -10;
        string[] notes;
        SystemRandomSource marketRandom;
        float winAt = -1, holeHintAt = -1;

        // la guarida del kraken: por qué lado se junta con la vitrina, si se ve, si están fundidas y el centro de la
        // vitrina principal (el de la cámara, apartado para no meterse en la guarida)
        bool uiHidden;
        bool lairShown, lairFused, lairSeen, firePressed;
        double vitX, vitZ;

        void Awake()
        {
            Boat = BoatSim.AtStart();
            Cam = new CameraSim(Boat.X, Boat.Z);
            vitX = Boat.X; vitZ = Boat.Z;
            Kraken = new KrakenFight(seed);

            var catalog = data.LoadCatalog();
            notes = data.LoadLoreNotes();
            Expedition = new Expedition(catalog, data.LoadMarket(), data.LoadSeabedLoot(), data.LoadPlacements(), seed: seed,
                upgrades: data.upgrades != null ? data.LoadUpgrades() : null, bottles: data.LoadDriftBottles());
            Expedition.Purse.Gold += extraGold;
            if (Math.Abs(startClock - DayClock.StartClock) > 1e-4) Expedition.Clock.Clock = startClock;
            Diver = new DiverSim { AirMax = AirMax, Air = AirMax };
            marketRandom = new SystemRandomSource(seed);
            Expedition.Market.NewDay(marketRandom);

            Case = new CaseSession(catalog, Expedition.Grid, Expedition.Valuation, Expedition.Combine, Expedition.Market, Expedition.Purse)
            {
                Upgrades = Expedition.Upgrades,
            };
            Case.DroppedToWorld += it => Expedition.DropToWorld(it, Diver, Boat);
            Case.Discovered += it => Expedition.Found.Add(it.Id);
            Case.FlagEarned += f => { var msg = Expedition.EarnFlag(f); if (msg != null) { hud?.Toast(msg, ToastTone.Gold); Sound(Sfx.Bell); } };
            Case.UpgradeBought += OnUpgrade;
            Case.NoteRead += i => Expedition.NotesRead.Add(i);
            Case.DebtSettled += () => winAt = UnityEngine.Time.unscaledTime + 0.5f; // bus.win, medio segundo después
            var tel = Expedition.Tel;
            Case.Sold += (it, q) => tel.Log("sell", ("id", it.Id), ("price", q.Price), ("order", q.Order?.Id), ("demand", q.DemandApplied));
            Case.Combined += it => tel.Log("combine", ("id", it.Id), ("v", Expedition.Valuation.ValueOf(it)));
            Case.Cleaned += _ => tel.Log("clean");
            Case.Discarded += it => tel.Log("drop", ("id", it.Id));
            Case.UpgradeBought += id => tel.Log("upgrade", ("k", id), ("lvl", Expedition.Upgrades.Level(id)),
                ("cost", Expedition.Upgrades.Def(id).Costs[Expedition.Upgrades.Level(id) - 1]));
            Case.DebtPaid += v => tel.Log("pay", ("v", v));
            if (caseView != null)
            {
                caseView.Bind(Case, i => i >= 0 && i < notes.Length ? notes[i] : null, marketRandom);
                caseView.Sfx += s => { var m = CaseSound(s); if (m.HasValue) Sound(m.Value); };
                caseView.Closed += () => { caseClosedFrame = UnityEngine.Time.frameCount; Expedition.Tel.Log("case_close"); };
            }
            treasureView?.Bind(Expedition.Field, catalog);
            bottleView?.Bind(Expedition.Bottles);
            chartView?.Bind(Expedition.Chart);
            if (chartView != null) chartView.PinChanged += () => Sound(Sfx.Click);
            if (logbookView != null)
            {
                logbookView.ReportRequested += ShowReport;
                logbookView.CopyRequested += () => { GUIUtility.systemCopyBuffer = lastReportJson ?? ""; return "Copiado"; };
            }
        }

        string lastReportJson;

        /// <summary>El informe de la sesión (telemetry.js: reportText): lo enseña, lo guarda en JSON y lo deja listo para copiar.</summary>
        void ShowReport()
        {
            var tel = Expedition.Tel;
            var sum = tel.Report(Expedition.Clock.Day, Expedition.Purse.Gold, Expedition.Purse.Debt, Case.DebtCleared);
            lastReportJson = tel.ReportJson(sum);
            string note;
            try
            {
                var dir = System.IO.Path.Combine(Application.persistentDataPath, "Informes");
                System.IO.Directory.CreateDirectory(dir);
                var path = System.IO.Path.Combine(dir, $"pecio_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                System.IO.File.WriteAllText(path, lastReportJson);
                note = $"Guardado en {path}";
            }
            catch (Exception e) { note = $"No se pudo guardar: {e.Message}"; }
            logbookView.ShowReport(Telemetry.ReportText(sum), note);
        }

        void OnUpgrade(string id)
        {
            Expedition.ApplyUpgrades();
            // la bomba nueva ya cuenta a bordo; abajo, en la próxima inmersión
            if (!Diver.InWater) { Diver.AirMax = AirMax; Diver.Air = AirMax; }
        }

        void Start()
        {
            Expedition.Tel.Log("start");
            Sound(Sfx.Bell);
            hud?.Toast("Puerto Albor. WASD o flechas para navegar, Shift para la ráfaga, Espacio para bucear.");
            hud?.Toast($"El astillero Medusa espera {CaseSession.Gold(Expedition.Purse.Debt)} doblones. Busca destellos en el fondo y vende en la Lonja.");
        }

        void Update()
        {
            double dt = Math.Min(UnityEngine.Time.deltaTime, 0.05);
            Time += dt;
            var tel = Expedition.Tel;
            tel.Advance(UnityEngine.Time.unscaledDeltaTime);
            if (Input.anyKeyDown) tel.Input();
            tel.StepSnapshot(UnityEngine.Time.unscaledDeltaTime, Expedition.Purse.Gold, Expedition.Purse.Debt, Expedition.CaseValue);

            if (winAt >= 0 && UnityEngine.Time.unscaledTime >= winAt) ShowWin();

            // con el maletín abierto o el recibo final la partida se para (main.js: S.mode 'case' | 'win'); la cámara sigue
            if (hud != null && hud.WinShown)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton0))
                    hud.HideWin();
            }
            else if (LogOpen)
            {
                if (logbookView.ReportOpen) { if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) logbookView.CloseReport(); }
                else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.JoystickButton1)) logbookView.Close();
            }
            else if (Cam.Photo)
            {
                // el mundo sigue (se puede navegar), pero sin HUD ni acciones; arrastrar gira la cámara libremente
                if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) TogglePhoto();
                else if (Input.GetKeyDown(KeyCode.U)) ToggleUi();
                else
                {
                    if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) { orbiting = true; orbitStart = Input.mousePosition; orbitAz = Cam.AzT; orbitEl = Cam.ElT; }
                    if (orbiting)
                    {
                        var d = Input.mousePosition - orbitStart;
                        Cam.PhotoDrag(orbitAz, orbitEl, d.x, -d.y);
                        if (Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1)) orbiting = false;
                    }
                    float wheel = Input.mouseScrollDelta.y;
                    if (wheel != 0) Cam.Wheel(-wheel);
                    Simulate(dt);
                }
            }
            else if (ChartOpen)
            {
                if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7)) chartView.CloseFull();
            }
            else if (!CaseOpen)
            {
                ReadButtons();
                if (!Paused) Simulate(dt);
            }
            // en la guarida, la cámara mira casi a su centro, para ver al kraken y a la barca a la vez
            bool inLair = Lair.Inside(Boat.X, Boat.Z);
            Cam.FloorHint = lairShown ? Lair.FloorMin : 0;
            Cam.Step(dt, new CameraFocus
            {
                BoatX = inLair ? Lair.X * 0.6 + Boat.X * 0.4 : Boat.X, BoatZ = inLair ? Lair.Z * 0.6 + Boat.Z * 0.4 : Boat.Z,
                BoatAng = Boat.Ang, BoatV = inLair ? 0 : Boat.V, BoatBoost = Boat.Boost,
                DiverInWater = Diver.InWater, DiverX = Diver.X, DiverZ = Diver.Z,
            });
            StepLair(inLair, dt);

            boatView.Apply(Boat);
            Shake(boatView.transform);
            diverView.Apply(Diver, Boat.Davit);
            cameraView.Apply(Cam);
            if (waterView != null) waterView.Follow(vitX, vitZ, Time);
            var light = Expedition.Clock.Light;
            dayLight?.Apply(light);
            if (cameraView.Post != null) cameraView.Post.Apply(Cam, light.Bright);
            WaterFx.Apply(Time, light, vitX, vitZ, clipToVitrina);
            WaterFx.SetWake(Wake);
            if (vitrina != null && clipToVitrina) vitrina.Tick(vitX, vitZ, Time, Cam.BaseY);
            if (studio != null) studio.gameObject.SetActive(clipToVitrina);
            if (studio != null && clipToVitrina) studio.Tick(vitX, vitZ, Cam.BaseY);
            if (plaque != null && clipToVitrina)
            {
                string zone = Expedition.Zones.Current == "" ? Zones.At(Boat.X, Boat.Z) : Expedition.Zones.Current;
                plaque.Tick(vitX, vitZ, Cam.BaseY, Cam.Az, zone, Boat.X, Boat.Z);
            }
            treasureView?.Tick(Time, vitX, vitZ, light.Night);
            treasureView?.TickSonar(Time, Expedition.SonarX, Expedition.SonarZ, Expedition.SonarAge, Expedition.SonarRingSeconds);
            bottleView?.Tick(Time, vitX, vitZ);
            Fx.Step(dt, Boat, Diver, !Paused);
            if (Fx.BubbleSound) Sound(Sfx.Bubble);
            if (sound != null)
            {
                sound.Wind(Paused ? 0 : Boat.Boost);
                sound.Under(Diver.InWater);
                sound.SetMood(new Mood
                {
                    Under = Diver.InWater, Depth = Diver.InWater ? -Diver.Y : 0, Night = Expedition.Clock.IsNight,
                    Speed = System.Math.Abs(Boat.V) / BoatSim.MaxSpeed, LowAir = Diver.InWater && Diver.Air < Diver.AirMax * DiverSim.LowAirWarning,
                    Threat = lairShown && !Kraken.Defeated ? Math.Max(0, Math.Min(1, 1 - Lair.Gap(vitX, vitZ) / Lair.ShowGap)) : 0,
                    Combat = Kraken.Engaged,
                });
            }
            if (Input.GetKeyDown(KeyCode.N) && sound != null) hud?.Toast(sound.ToggleMute() ? "Sonido apagado (N)" : "Sonido encendido (N)");
            effectsView?.Tick(Fx, Diver, Time, vitX, vitZ, cameraView.Camera, Diver.Air < Diver.AirMax * 0.25);
            creaturesView?.Tick(Expedition.Serpent, Expedition.Fish, Expedition.Birds, Expedition.Time, vitX, vitZ, light.Night);
            chartView?.Tick(new ChartView.Frame
            {
                BoatX = Boat.X, BoatZ = Boat.Z, BoatAng = Boat.Ang, Az = Cam.Az, CenX = vitX, CenZ = vitZ, Time = Time,
                Bottles = Expedition.Bottles.Bottles, Marks = Expedition.Bottles.Marks, Sites = Expedition.Zones.Discovered,
            });
            if (hud != null)
            {
                var tag = Paused ? default : Expedition.PortTagFor(Boat, Diver, vitX, vitZ);
                hud.SetPortTag(tag.Show ? ProtoSpace.ToUnity(tag.X, tag.Y, tag.Z) : (Vector3?)null, cameraView.Camera, tag.Text);
            }
            buoyView?.Tick(Time, Expedition.MapRevealed, vitX, vitZ);
            if (lighthouse != null) lighthouse.Tick(Time, light.Night, vitX, vitZ);
            if (decor != null) decor.Tick(vitX, vitZ, clipToVitrina);
            // lo que se juega: las nubes se apartan y el decorado alto abre una mirilla (PecioPeek) para no taparlo
            Vector3 focus = Diver.InWater ? diverView.transform.position : boatView.transform.position;
            Shader.SetGlobalVector(FocusId, new Vector4(focus.x, focus.y, focus.z, 1));
            dressing?.Tick(Time, vitX, vitZ, clipToVitrina);
            clouds?.Tick(Time, vitX, vitZ, clipToVitrina, focus, cameraView.Camera, lairShown);
            hud?.SetDanger(Paused ? 0 : Expedition.ScreenDanger(Diver));
            lair?.Tick(lairShown, Time, Cam.BaseY, (float)dt);
            krakenView?.Tick(Kraken, lairShown, boatView.transform, Time);
            hud?.SetKraken(Kraken.Engaged, Kraken.HpFraction, Kraken.Hull, 1 - Kraken.ReloadLeft / KrakenFight.Reload);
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

            Wake.Step(dt, Time, Boat.X, Boat.Z, Boat.Ang, Boat.V, BoatSim.MaxSpeed);
            Announce(be, de);
            StepKraken(dt);
            if ((de & DiverEvents.ReachedItem) != 0) Handle(Expedition.Reached(Diver.ReachedItem, Diver));
            if (CaseOpen) return;
            if (Expedition.StepDig(dt, InteractHeld && !Cam.Photo, Diver) != null) Sound(Sfx.Pick);
            else if (Expedition.Field.Digging != null && UnityEngine.Random.value < dt * 8) Sound(Sfx.Dig);
            var we = Expedition.StepWorld(dt, Boat, Diver, vitX, vitZ, marketRandom);
            var ce = Expedition.StepCreatures(dt, Diver);
            if (hud == null) return;
            if (ce.Growl) Sound(Sfx.Growl);
            if (ce.Bitten) Sound(Sfx.Bite);
            if (ce.Toast != null) hud.Toast(ce.Toast, ToastTone.Bad);
            if (we.NewDay) hud.Toast($"Amanece el día {Expedition.Clock.Day}. La Lonja tiene encargos nuevos.");
            if (we.BottleSighted) hud.Toast("Eso que flota y hace ondas es una botella: pasa por encima con la barca, sin bucear.", ToastTone.Gold);
            if (we.Bottle != null) { Sound(Sfx.Splash); Sound(we.Bottle.Treasure != null ? Sfx.Pick : Sfx.Coin); Fx.Splash(we.Bottle.Bottle.X, we.Bottle.Bottle.Z); hud.Toast(we.Bottle.Toast, ToastTone.Gold); }
            if (we.Discovered != null)
            {
                hud.Toast($"Descubierto: {Zones.Name(we.Discovered)}", ToastTone.Gold);
                Sound(Sfx.Bell);
                if (we.Discovered == Geography.Hole.Id) holeHintAt = UnityEngine.Time.unscaledTime + 1.8f;
            }
            if (we.PinReached) { hud.Toast("Has llegado al rumbo que marcaste."); Sound(Sfx.Bell); }
            if (holeHintAt > 0 && UnityEngine.Time.unscaledTime >= holeHintAt) { holeHintAt = -1; hud.Toast(ZoneTracker.HoleHint); }
        }

        void Sound(Sfx s) { if (sound != null) sound.Play(s); }

        /// <summary>
        /// La guarida del kraken: decide si se ve (sube de la mesa) y si ya está fundida con la vitrina principal (se
        /// solapan: los shaders recortan una dentro de la otra y forman un solo diorama, así que la barca entra sin más).
        /// </summary>
        void StepLair(bool inLair, double dt)
        {
            vitX = Cam.CenX; vitZ = Cam.CenZ;
            if (!clipToVitrina) { lairShown = lairFused = false; return; }
            (vitX, vitZ) = Lair.Align(vitX, vitZ);
            double gap = Lair.Gap(vitX, vitZ);
            lairShown = lairShown ? gap < Lair.HideGap : gap < Lair.ShowGap;
            lairFused = lairShown && gap <= 0 && lair != null && lair.Appear > 0.95f;
            if (lairShown && !lairSeen && hud != null)
            {
                lairSeen = true;
                hud.Toast(Kraken.Defeated ? "La Guarida del Kraken, en calma." : "Otra vitrina sube de la mesa… y algo enorme se mueve en su sima.", ToastTone.Bad);
                Sound(Sfx.Growl);
            }
            if (!lairShown && gap > Lair.HideGap + 20) lairSeen = false;
        }

        /// <summary>El combate: las paredes de la guarida, el cañón, lo que lanza el kraken y lo que pasa.</summary>
        void StepKraken(double dt)
        {
            bool inLair = Lair.Inside(Boat.X, Boat.Z);
            if (inLair && lairShown)
            {
                // los empujones (embestidas, latigazos, chocar con él) desplazan la barca y la frenan
                double x = Boat.X + Kraken.KnockX * dt, z = Boat.Z + Kraken.KnockZ * dt;
                if (Kraken.Jolt > 0.3) Boat.V *= Math.Exp(-4 * dt);
                bool body = Kraken.PushOut(ref x, ref z);
                // mientras se pelea, la guarida entera es la arena: no se sale hasta vencer (o hundirse)
                bool wall = Kraken.Engaged && Lair.Confine(ref x, ref z, KrakenFight.WallMargin);
                Boat.X = x; Boat.Z = z;
                if (body || wall)
                {
                    if (Math.Abs(Boat.V) > 0.8) { Boat.Bump = 1; Sound(Sfx.Bump); }
                    Boat.V *= -0.3;
                    if (wall) { Kraken.KnockX *= -0.4; Kraken.KnockZ *= -0.4; }
                }
            }
            double vx = Math.Sin(Boat.Ang) * Boat.V, vz = Math.Cos(Boat.Ang) * Boat.V;
            var ke = Kraken.Step(dt, Boat.X, Boat.Z, vx, vz, inLair && lairFused && !Diver.InWater, firePressed && !Diver.InWater);
            firePressed = false;
            if (ke == KrakenEvents.None) return;
            var tel = Expedition.Tel;
            if ((ke & KrakenEvents.Woke) != 0)
            {
                Sound(Sfx.Roar);
                hud?.Toast("¡El Kraken del Abismo! Esquiva los aros del agua y dispara con Espacio o F.", ToastTone.Bad);
                tel.Log("kraken_start");
            }
            if ((ke & KrakenEvents.Surfaced) != 0) Sound(Sfx.Splash);
            if ((ke & KrakenEvents.Threw) != 0) Sound(Sfx.Throw);
            if ((ke & KrakenEvents.Fired) != 0) { Sound(Sfx.Cannon); Fx.Splash(Boat.X + Math.Sin(Kraken.AimAng) * 1.2, Boat.Z + Math.Cos(Kraken.AimAng) * 1.2); }
            if ((ke & KrakenEvents.Reloading) != 0) Sound(Sfx.Click);
            if ((ke & KrakenEvents.Splash) != 0) { Fx.Splash(Kraken.SplashX, Kraken.SplashZ); Sound(Sfx.Splash); }
            if ((ke & KrakenEvents.Slam) != 0) Sound(Sfx.Bump);
            if ((ke & KrakenEvents.Hit) != 0) Sound(Sfx.Hit);
            if ((ke & KrakenEvents.BoatHit) != 0) { Sound(Sfx.Crack); Boat.Bump = 1; krakenView?.Burst(KrakenBurst.BoatHit, Boat.X, Boat.Z); }
            if ((ke & KrakenEvents.Rammed) != 0)
            {
                Sound(Sfx.Roar); Sound(Sfx.Splash);
                krakenView?.Burst(KrakenBurst.Geyser, Kraken.X, Kraken.Z);
            }
            if ((ke & KrakenEvents.Hit) != 0) krakenView?.Burst(KrakenBurst.KrakenHit, Kraken.X, Kraken.Z);
            if ((ke & KrakenEvents.Splash) != 0) krakenView?.Burst(KrakenBurst.Splash, Kraken.SplashX, Kraken.SplashZ);
            if ((ke & KrakenEvents.Surfaced) != 0) krakenView?.Burst(KrakenBurst.Splash, Kraken.X, Kraken.Z);
            if ((ke & KrakenEvents.Fired) != 0) krakenView?.Burst(KrakenBurst.Muzzle, Boat.X + Math.Sin(Kraken.AimAng) * 1.4, Boat.Z + Math.Cos(Kraken.AimAng) * 1.4);
            if ((ke & KrakenEvents.Dived) != 0) Sound(Sfx.Bubble);
            if ((ke & KrakenEvents.Defeated) != 0)
            {
                Sound(Sfx.Roar); Sound(Sfx.Bell);
                Expedition.Purse.Gold += KrakenFight.Reward;
                hud?.Toast($"¡Has vencido al Kraken del Abismo! En su sima brillan {KrakenFight.Reward} doblones.", ToastTone.Gold);
                Sound(Sfx.Coin);
                tel.Log("kraken_win");
            }
            if ((ke & KrakenEvents.Fled) != 0)
            {
                hud?.Toast("El kraken se hunde en su sima a lamerse las heridas.");
                tel.Log("kraken_flee");
            }
            if ((ke & KrakenEvents.Sunk) != 0)
            {
                hud?.Toast("La barca hace aguas: la tripulación rema de vuelta a Puerto Albor.", ToastTone.Bad);
                tel.Log("kraken_sunk");
                Boat = BoatSim.AtStart();
                Cam.CenX = Boat.X; Cam.CenZ = Boat.Z;
            }
        }

        /// <summary>
        /// La barca golpeada: salta y se ladea hacia donde la empujan, con un temblor que se apaga (Kraken.Jolt).
        /// </summary>
        void Shake(Transform t)
        {
            double j = Kraken.Jolt;
            if (j <= 0.001) return;
            double kx = Kraken.KnockX, kz = Kraken.KnockZ, k = Math.Sqrt(kx * kx + kz * kz);
            var dir = k > 1e-3 ? new Vector3((float)(kx / k), 0, (float)(-kz / k)) : Vector3.forward;
            float e = (float)(j * j);
            float hop = e * 1.4f * Mathf.Abs(Mathf.Sin((float)(1 - j) * 7f));
            float tilt = e * 24f + (float)j * 7f * Mathf.Sin((float)Time * 26f);
            t.position += Vector3.up * hop;
            t.rotation = Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, dir)) * t.rotation;
        }

        /// <summary>Los sonidos del maletín (items.js: bus.sfx).</summary>
        static Sfx? CaseSound(CaseSfx s)
        {
            switch (s)
            {
                case CaseSfx.Click: return Sfx.Click;
                case CaseSfx.Place: return Sfx.Place;
                case CaseSfx.Combine: return Sfx.Combine;
                case CaseSfx.Coin: return Sfx.Coin;
                case CaseSfx.Sell: return Sfx.Sell;
                case CaseSfx.Deny: return Sfx.Deny;
                case CaseSfx.Upgrade: return Sfx.Upgrade;
                default: return null;
            }
        }

        /// <summary>P: modo foto (main.js: togglePhoto).</summary>
        void TogglePhoto()
        {
            Cam.TogglePhoto();
            down = false; orbiting = false;
            hud?.SetPhoto(Cam.Photo);
            chartView?.SetMiniVisible(!Cam.Photo && !uiHidden);
            Expedition.Tel.Log(Cam.Photo ? "photo_on" : "photo_off");
        }

        /// <summary>U: esconde o enseña toda la interfaz (el HUD y la carta pequeña); el juego sigue igual.</summary>
        void ToggleUi()
        {
            uiHidden = !uiHidden;
            hud?.SetHidden(uiHidden);
            chartView?.SetMiniVisible(!uiHidden && !Cam.Photo);
            Sound(Sfx.Click);
        }

        void ShowWin()
        {
            winAt = -1;
            Expedition.Tel.Log("win");
            if (CaseOpen) caseView.Close();
            down = false; orbiting = false;
            var p = Expedition.Purse;
            Sound(Sfx.Bell);
            hud?.ShowWin(Expedition.Clock.Day, Expedition.Dives, p.Sold, p.Earned);
        }

        static bool InteractHeld => Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.JoystickButton2);

        void ReadButtons()
        {
            // en la guarida, Espacio es el cañón (ahí no se bucea); F, siempre
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
            {
                if (lairShown && Lair.Inside(Boat.X, Boat.Z) && !Diver.InWater) firePressed = true;
                else ToggleDive();
            }
            if (Input.GetKeyDown(KeyCode.F)) firePressed = true;
#if UNITY_EDITOR
            // para probar: F9 lleva la barca cerca de la guarida del kraken, mirando hacia ella
            if (Input.GetKeyDown(KeyCode.F9) && !Diver.InWater)
            {
                Boat = new BoatSim(Lair.X + Lair.Half + 14, Lair.Z, -Math.PI / 2);
                Cam.CenX = Boat.X; Cam.CenZ = Boat.Z;
            }
#endif
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton2)) Handle(Expedition.Interact(Diver, Boat));
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                var msg = Expedition.Sonar(Diver, Boat);
                if (msg != null && Expedition.SonarAge == 0) Sound(Sfx.Ping);
                hud?.Toast(msg);
            }
            if (Input.GetKeyDown(KeyCode.P)) { TogglePhoto(); return; }
            if (Input.GetKeyDown(KeyCode.U)) { ToggleUi(); return; }
            if ((Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.JoystickButton7)) && chartView != null) { down = false; orbiting = false; chartView.OpenFull(); Expedition.Tel.Log("map"); Sound(Sfx.Click); return; }
            if ((Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.H)) && logbookView != null) { down = false; orbiting = false; logbookView.Open(Logbook.Build(Expedition, notes)); Sound(Sfx.Click); return; }
            if ((Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.JoystickButton6))
                && UnityEngine.Time.frameCount > caseClosedFrame + 1)
                OpenCase(Expedition.CaseOpensAsShop(Boat, Diver) ? CaseMode.Shop : CaseMode.View);
            if (CaseOpen) return;
            if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.JoystickButton4)) Cam.Rotate(-1);
            if (Input.GetKeyDown(KeyCode.X)) Cam.Rotate(1);
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.JoystickButton3))
            {
                Cam.ToggleView();
                Sound(Sfx.Click);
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

            // los clics sobre la carta son de la carta, no mueven la barca
            if (Input.GetMouseButtonDown(0) && !(chartView != null && chartView.IsOver(Input.mousePosition))) { down = true; downPos = Input.mousePosition; }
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
                case DiveToggleResult.Started: Expedition.CountDive(Boat); Sound(Sfx.Splash); break;
                case DiveToggleResult.Ascending: Sound(Sfx.Bubble); break;
                case DiveToggleResult.TooFast: hud?.Toast("Frena para echar el ancla."); Sound(Sfx.Deny); break;
                case DiveToggleResult.TooShallow: hud?.Toast("Aquí hay muy poco fondo para bucear."); Sound(Sfx.Deny); break;
            }
        }

        void Handle(InteractResult r)
        {
            switch (r)
            {
                case InteractResult.PickedUp:
                    Sound(Sfx.Pick);
                    var o = Expedition.LastPickup;
                    if (o.Stored) hud?.Toast(o.Toast, o.Gold ? ToastTone.Gold : ToastTone.Info);
                    else OpenCase(CaseMode.Pickup, o.Item);
                    break;
                case InteractResult.OpenShop: OpenCase(CaseMode.Shop); Sound(Sfx.Bell); break;
                case InteractResult.TooFastToDock: hud?.Toast("Frena para atracar."); break;
            }
        }

        void OpenCase(CaseMode mode, ItemInstance fromWorld = null)
        {
            if (caseView == null || CaseOpen) return;
            Expedition.Field.CancelDig();
            down = false; orbiting = false;
            caseView.Open(mode, fromWorld);
            Expedition.Tel.Log("case_open", ("m", mode == CaseMode.Shop ? "shop" : mode == CaseMode.Pickup ? "pickup" : "view"));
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
                Fx.Tap(Diver.Target.X, Seabed.HeightAt(Diver.Target.X, Diver.Target.Z) + 0.08, Diver.Target.Z);
            }
            else if (Diver.State == DiverState.Boat)
            {
                if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float dist)) return;
                var (x, z) = ProtoSpace.FromUnity(ray.GetPoint(dist));
                if (!InBlock(x, z)) return;
                if (!Boat.SetTarget(x, z, fast)) { hud?.Toast("Ahí no hay agua para la barca."); return; }
                Fx.Tap(x, 0.12, z);
            }
        }

        void Announce(BoatEvents be, DiverEvents de)
        {
            if ((de & DiverEvents.Surfaced) != 0) { Expedition.EndDive(Diver); Sound(Sfx.Splash); }
            if ((be & (BoatEvents.Grounded | BoatEvents.Struck)) != 0) Sound(Sfx.Bump);
            if ((de & DiverEvents.AirAlarm) != 0) Sound(Sfx.Warn);
            if ((be & BoatEvents.GustStarted) != 0) Expedition.Tel.Log("gust");
            if (hud == null) return;
            // encallar y chocar ya se notan (golpe y sonido): sin aviso
            if ((be & BoatEvents.HitEdge) != 0) hud.Toast("Más allá, el diorama termina.");
            if ((de & DiverEvents.LowAirWarning) != 0) hud.Toast("¡Queda poco aire! Pulsa Espacio para subir o perderás lo último que cogiste.", ToastTone.Bad);
            if ((de & DiverEvents.OutOfAir) != 0) hud.Toast(Expedition.LoseOnAscent(Diver.LostOnAscent, Diver, OutOfAir), ToastTone.Bad);
        }
    }
}
