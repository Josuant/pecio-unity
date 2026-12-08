// Pecio — lo que rodea a la partida: que balance.json diga lo mismo que el código, el registro de la sesión y su
// informe (telemetry.js), el modo foto de la cámara (togglePhoto) y el sintetizador de sonido (audio.js).
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pecio.Audio.Logic;
using Pecio.Boat.Logic;
using Pecio.Camera.Logic;
using Pecio.Core.Logic;
using Pecio.Data.Json;
using Pecio.Diver.Logic;
using Pecio.Treasure.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class SesionTests
    {
        static string Json(string name) => File.ReadAllText(Path.Combine(TestPaths.JsonDir, name));

        // ---------------------------------------------------------------- balance.json

        [Test]
        public void BalanceJsonCoincideConElCodigo()
        {
            var b = JObject.Parse(Json("balance.json"));
            double D(string path) => b.SelectToken(path).Value<double>();

            Assert.That(D("boat.maxSpeed"), Is.EqualTo(BoatSim.MaxSpeed));
            Assert.That(D("boat.accel"), Is.EqualTo(BoatSim.Accel));
            Assert.That(D("boat.brake"), Is.EqualTo(BoatSim.Brake));
            Assert.That(D("boat.drag"), Is.EqualTo(BoatSim.Drag));
            Assert.That(D("boat.reverseMax"), Is.EqualTo(BoatSim.ReverseMax));
            Assert.That(D("boat.loadFullKg"), Is.EqualTo(BoatSim.LoadFullKg));
            Assert.That(D("boat.loadSpeedPenalty"), Is.EqualTo(BoatSim.LoadSpeedPenalty));
            Assert.That(D("boat.groundedDepth"), Is.EqualTo(BoatSim.HullGround));

            Assert.That(D("gust.speedMultiplier"), Is.EqualTo(1 + BoatSim.GustSpeed).Within(1e-12));
            Assert.That(D("gust.accelMultiplier"), Is.EqualTo(1 + BoatSim.GustAccel).Within(1e-12));
            Assert.That(D("gust.drainSeconds"), Is.EqualTo(BoatSim.GustDrain));
            Assert.That(D("gust.rechargeSeconds"), Is.EqualTo(BoatSim.GustRecharge));
            Assert.That(D("gust.rechargeDelay"), Is.EqualTo(BoatSim.GustDelay));
            Assert.That(D("gust.reenableAt"), Is.EqualTo(BoatSim.GustReenable));

            Assert.That(D("diver.walkSpeed"), Is.EqualTo(DiverSim.WalkSpeed));
            Assert.That(D("diver.loadSpeedPenalty"), Is.EqualTo(DiverSim.LoadSpeedPenalty));
            Assert.That(D("diver.descentSpeed"), Is.EqualTo(DiverSim.DescentSpeed));
            Assert.That(D("diver.ascentSpeed"), Is.EqualTo(DiverSim.AscentSpeed));
            Assert.That(D("diver.digSeconds"), Is.EqualTo(TreasureField.DigSeconds));
            Assert.That(D("diver.pickupRadius"), Is.EqualTo(DiverSim.TargetItemRadius));

            Assert.That(D("air.baseSeconds"), Is.EqualTo(new Market.Upgrades(CatalogJson.LoadUpgrades(Json("upgrades.json"))).AirSeconds));
            Assert.That(D("air.lowWarning"), Is.EqualTo(DiverSim.LowAirWarning));
            Assert.That(D("air.alarm"), Is.EqualTo(DiverSim.AirAlarm));

            Assert.That(D("hazards.serpentBiteAirLoss"), Is.EqualTo(0.35), "Expedition.StepCreatures");
            Assert.That(D("hazards.serpentCooldown"), Is.EqualTo(SerpentSim.BiteCooldown));
            Assert.That(D("sonar.cooldown"), Is.EqualTo(Expedition.SonarCooldown));

            Assert.That(D("dayNight.dayLengthSeconds"), Is.EqualTo(DayClock.DayLengthSeconds));
            Assert.That(D("dayNight.startClock"), Is.EqualTo(DayClock.StartClock));
            Assert.That(D("dayNight.nightBefore"), Is.EqualTo(DayClock.NightBefore));
            Assert.That(D("dayNight.nightAfter"), Is.EqualTo(DayClock.NightAfter));

            Assert.That(b.SelectToken("inventory.startGrid").Values<int>(), Is.EqualTo(new[] { 6, 5 }));
            Assert.That(D("camera.blockSize"), Is.EqualTo(Geography.Win));
            Assert.That(D("camera.edge"), Is.EqualTo(Geography.Edge));
        }

        // ---------------------------------------------------------------- telemetría

        [Test]
        public void RegistroDeLaSesion()
        {
            int day = 1; string hour = "08:38";
            var tel = new Telemetry(() => day, () => hour);
            tel.Log("start");
            tel.Advance(12.34);
            var e = tel.Log("dive_start", ("depth", 3.2), ("z", "reef"));
            Assert.That((e.T, e.Day, e.Hour, e.Type), Is.EqualTo((12.3, 1, "08:38", "dive_start")));
            Assert.That(e["z"], Is.EqualTo("reef"));
            tel.Advance(20);
            tel.Log("pickup", ("id", "rubi"), ("z", "reef"));
            tel.Log("pickup", ("id", "perla"), ("z", "reef"), ("bm", 1));
            Assert.That(tel.DiveSeconds, Is.EqualTo(20));
            tel.Log("dive_end", ("dur", tel.DiveSeconds), ("n", 2), ("why", "up"));
            tel.Log("dive_start", ("depth", 5.0), ("z", "open"));
            tel.Advance(30);
            tel.Log("dive_end", ("dur", tel.DiveSeconds), ("n", 0), ("why", "air"));

            tel.Log("case_open", ("m", "shop"));
            tel.Advance(10);
            tel.Log("sell", ("id", "rubi"), ("price", 300), ("order", "o1"), ("demand", false));
            tel.Log("sell", ("id", "perla"), ("price", 120), ("order", null), ("demand", true));
            tel.Log("upgrade", ("k", "hose"), ("lvl", 1), ("cost", 300));
            tel.Log("pay", ("v", 100));
            tel.Log("case_close");
            tel.Log("zone", ("z", "Puerto Albor"));
            tel.Log("zone", ("z", "Mar abierto"));
            tel.Log("zone", ("z", "Puerto Albor"));
            tel.Log("bite"); tel.Log("gust"); tel.Log("gust");
            tel.Log("bottle", ("r", "gold"), ("g", 60));

            // una pausa larga
            tel.Advance(20);
            tel.Input();
            tel.Advance(1);
            tel.Input();

            day = 2;
            var s = tel.Report(2, 500, 3900, false);
            Assert.That(s.Inmersiones, Is.EqualTo(2));
            Assert.That(s.DuracionMediaInmersion, Is.EqualTo(25));
            Assert.That((s.SinAire, s.InmersionesVacias), Is.EqualTo((1, 1)));
            Assert.That((s.Recogidos, s.MapasDeBotellaEncontrados), Is.EqualTo((2, 1)));
            Assert.That((s.Ventas, s.EncargosCumplidos, s.GanadoEnVentas), Is.EqualTo((2, 1, 420)));
            Assert.That(s.DeudaPagada, Is.EqualTo(100));
            Assert.That(s.Mejoras, Is.EqualTo(new[] { "hose1" }));
            Assert.That(s.ZonasVisitadas, Is.EqualTo(new[] { "Puerto Albor", "Mar abierto" }));
            Assert.That((s.Mordiscos, s.Rafagas, s.Botellas), Is.EqualTo((1, 2, 1)));
            Assert.That(s.TiempoEnMaletin, Is.EqualTo(10));
            Assert.That((s.PausasLargas, s.TiempoParado), Is.EqualTo((1, 92)), "el primer toque llega a los 92 s; el segundo, al segundo");
            Assert.That(s.PrimeraInmersion, Is.EqualTo(12.3));
            Assert.That(s.PrimeraCombinacion, Is.Null);

            var text = Telemetry.ReportText(s);
            Assert.That(text, Does.StartWith("Sesión de 1:33 · día 2 · deuda pendiente 3900"));
            Assert.That(text, Does.Contain("primera combinación —"));
            Assert.That(text, Does.Contain("2 inmersiones (media 25 s, 1 sin aire, 1 vacías) · 1 mordiscos"));
            Assert.That(text, Does.Contain("Mejoras: hose1 · zonas: Puerto Albor, Mar abierto"));

            var json = JObject.Parse(tel.ReportJson(s));
            Assert.That(json["resumen"]["inmersiones"].Value<int>(), Is.EqualTo(2));
            Assert.That(json["resumen"]["primera_combinacion"].Type, Is.EqualTo(JTokenType.Null));
            Assert.That(json["resumen"]["gano"].Value<bool>(), Is.False);
            Assert.That(json["eventos"].Count(), Is.EqualTo(tel.Events.Count));
            Assert.That(json["eventos"][1]["depth"].Value<double>(), Is.EqualTo(3.2));
            Assert.That(json["eventos"].First(x => (string)x["type"] == "sell")["order"].Value<string>(), Is.EqualTo("o1"));
        }

        [Test]
        public void OroCadaMinuto()
        {
            var tel = new Telemetry();
            Assert.That(tel.StepSnapshot(30, 100, 5000, 0), Is.False);
            tel.Advance(60);
            Assert.That(tel.StepSnapshot(30, 120, 5000, 40), Is.True);
            Assert.That(tel.Snapshots.Single().Gold, Is.EqualTo(120));
            Assert.That(Telemetry.Mmss(75), Is.EqualTo("1:15"));
            Assert.That(Telemetry.Mmss(null), Is.EqualTo("—"));
        }

        [Test]
        public void LaPartidaLlevaSuRegistro()
        {
            var t = new TestWorld();
            var e = new Expedition(t.Catalog, t.MarketConfig, CatalogJson.LoadSeabedLoot(Json("loot.json")), CatalogJson.LoadPlacements(Json("placements.json")),
                upgrades: CatalogJson.LoadUpgrades(Json("upgrades.json")));
            var boat = BoatSim.AtStart();
            var d = new DiverSim { State = DiverState.Dive };
            e.CountDive(boat);
            e.Pickup(e.Field.Spawn("rubi", d.X, d.Z), d);
            d.Why = AscentReason.Air;
            e.EndDive(d);
            var types = e.Tel.Events.Select(x => x.Type).ToArray();
            Assert.That(types, Is.EqualTo(new[] { "dive_start", "pickup", "dive_end" }));
            Assert.That(e.Tel.Events[0].Hour, Is.EqualTo("08:38"));
            Assert.That(e.Tel.Events[2]["n"], Is.EqualTo(1));
            Assert.That(e.Tel.Events[2]["why"], Is.EqualTo("air"));
        }

        // ---------------------------------------------------------------- modo foto

        [Test]
        public void ModoFoto()
        {
            var c = new CameraSim(0, 0);
            c.TogglePhoto();
            Assert.That(c.Photo, Is.True);
            c.PhotoDrag(c.AzT, c.ElT, 200, -500);
            Assert.That(c.ElT, Is.EqualTo(CameraSim.PhotoElevationMin), "baja más que al orbitar jugando");
            Assert.That(c.Cen, Is.False, "girar en foto no cambia de vista");
            c.TogglePhoto();
            Assert.That(c.Photo, Is.False);
            Assert.That(c.ElT, Is.EqualTo(CameraSim.ElevationDiorama));
            double q = (c.AzT - Math.PI / 4) / (Math.PI / 2);
            Assert.That(q, Is.EqualTo(Math.Round(q)).Within(1e-9), "vuelve a un cuarto de vuelta");
            Assert.That(c.AzT, Is.EqualTo(Math.PI / 4 - Math.PI / 2).Within(1e-9), "200 px a la derecha: 1,2 rad, el cuarto más cercano es el anterior");
        }

        // ---------------------------------------------------------------- postproceso

        [Test]
        public void TiltShiftYExposicion()
        {
            var c = new CameraSim(0, 0);
            Assert.That(c.El, Is.EqualTo(CameraSim.ElevationDiorama));
            Assert.That(c.TiltBlur, Is.EqualTo(8), "en diorama, todo el desenfoque");
            Assert.That(c.TiltBand, Is.EqualTo(0.12));
            c.TogglePhoto();
            Assert.That(c.TiltBlur, Is.EqualTo(8 * 1.3).Within(1e-9), "en foto, un 30 % más");
            c.TogglePhoto();
            c.El = CameraSim.ElevationChart;
            Assert.That(c.TiltBlur, Is.EqualTo(2), "desde arriba, casi nítido");
            Assert.That(c.TiltBand, Is.EqualTo(0.3));
            Assert.That(CameraSim.Exposure(0), Is.EqualTo(0.75));
            Assert.That(CameraSim.Exposure(1), Is.EqualTo(0.95).Within(1e-12));
        }

        // ---------------------------------------------------------------- sonido

        static float Peak(float[] b) => b.Max(Math.Abs);

        [Test]
        public void ElSintetizadorSuena()
        {
            var s = new Synth(48000, 3);
            var buf = new float[4800 * 2];
            s.Render(buf, 2);
            Assert.That(s.Now, Is.EqualTo(0.1).Within(1e-9));
            Assert.That(Peak(buf), Is.GreaterThan(0), "el mar suena siempre");
            Assert.That(buf.All(x => !float.IsNaN(x) && x >= -1 && x <= 1), Is.True);
            Assert.That(buf[0], Is.EqualTo(buf[1]), "mono en los dos canales");

            foreach (Sfx fx in Enum.GetValues(typeof(Sfx))) s.Play(fx);
            Assert.That(s.VoiceCount, Is.GreaterThan(17));
            for (int i = 0; i < 40; i++) s.Render(buf, 2); // 4 s: todos los efectos acaban
            Assert.That(buf.All(x => !float.IsNaN(x)), Is.True);
            Assert.That(s.VoiceCount, Is.EqualTo(0));

            Assert.That(s.ToggleMute(), Is.True);
            s.Play(Sfx.Bell);
            Assert.That(s.VoiceCount, Is.EqualTo(0), "en silencio no se programan efectos");
            s.Render(buf, 2);
            Assert.That(Peak(buf), Is.EqualTo(0));
            Assert.That(s.ToggleMute(), Is.False);
        }

        [Test]
        public void ConCancionGrabadaElSecuenciadorCalla()
        {
            var s = new Synth(48000, 5) { ExternalMusic = true };
            var buf = new float[4800];
            s.SetMood(new Mood());
            s.Render(buf, 1);
            Assert.That(s.VoiceCount, Is.EqualTo(0), "ni acordes ni notas: la melodía es la canción");
            s.SetMood(new Mood { Under = true, Depth = 20 });
            s.Render(buf, 1);
            Assert.That(s.DronePlaying, Is.True, "el bordón de lo hondo sigue");
        }

        [Test]
        public void MusicaGenerativa()
        {
            var s = new Synth(48000, 5);
            var buf = new float[4800];
            s.SetMood(new Mood());
            Assert.That(s.MusicPlaying, Is.True);
            s.Render(buf, 1);
            Assert.That(s.VoiceCount, Is.GreaterThanOrEqualTo(10), "el primer acorde: cinco notas, dos voces cada una");
            Assert.That(s.DronePlaying, Is.False);
            s.SetMood(new Mood { Under = true, Depth = 20 });
            s.Render(buf, 1);
            Assert.That(s.DronePlaying, Is.True, "el bordón de lo hondo");
            s.SetMood(new Mood { Under = true, Depth = 5 });
            s.Render(buf, 1);
            Assert.That(s.DronePlaying, Is.False);
            for (int i = 0; i < 100; i++) s.Render(buf, 1);
            Assert.That(buf.All(x => !float.IsNaN(x) && Math.Abs(x) <= 1), Is.True);
            Assert.That(Synth.Mtof(69), Is.EqualTo(440));
            Assert.That(Synth.Mtof(81), Is.EqualTo(880).Within(1e-9));
        }

        [Test]
        public void FiltroComoWebAudio()
        {
            // paso bajo a 500 Hz: deja pasar 50 Hz y apaga 8 kHz
            double Gain(double f)
            {
                var q = new Biquad(Biquad.Kind.LowPass, 48000, 500, 0);
                double peak = 0;
                for (int i = 0; i < 48000; i++)
                {
                    double y = q.Process(Math.Sin(2 * Math.PI * f * i / 48000));
                    if (i > 24000) peak = Math.Max(peak, Math.Abs(y));
                }
                return peak;
            }
            Assert.That(Gain(50), Is.EqualTo(1).Within(0.02));
            Assert.That(Gain(8000), Is.LessThan(0.01));

            var g = new Glide(0, 0.5);
            g.To(1, 0.5);
            for (int i = 0; i < 500; i++) g.Step(0.001);
            Assert.That(g.Value, Is.EqualTo(1 - Math.Exp(-1)).Within(1e-9), "setTargetAtTime: 63 % en una constante de tiempo");
        }
    }
}
