// Pecio — la barca, el buzo y el relieve contra el prototipo: Golden/golden_dive.json lo genera
// Tools/golden_dive.mjs ejecutando el código de main.js. Cada recorrido se repite aquí con el mismo guion
// (mismos dt, entradas y acciones) y se compara el estado fotograma a fotograma.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pecio.Boat.Logic;
using Pecio.Camera.Logic;
using Pecio.Diver.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class DiveGoldenTests
    {
        // el mundo del prototipo, sin los troncos y las ruinas de después (Obstacles): se compara con lo que él grabó
        [SetUp] public void MundoDelPrototipo() => Pecio.World.Logic.Obstacles.Enabled = false;
        [TearDown] public void MundoDeAhora() => Pecio.World.Logic.Obstacles.Enabled = true;

        const double Tol = 1e-7;
        static JObject golden;
        static JObject Golden => golden ??= JObject.Parse(File.ReadAllText(Path.Combine(TestPaths.PecioRoot, "Code", "Tests", "EditMode", "Golden", "golden_dive.json")));

        static IEnumerable<TestCaseData> Runs() => Golden["runs"].Select(r => new TestCaseData(r).SetName("Recorrido " + (string)r["name"]));

        [Test]
        public void SalidaYMuelle()
        {
            Assert.That(Geography.Start.X, Is.EqualTo((double)Golden["start"]["x"]).Within(Tol));
            Assert.That(Geography.Start.Z, Is.EqualTo((double)Golden["start"]["z"]).Within(Tol));
            Assert.That(Geography.Start.Ang, Is.EqualTo((double)Golden["start"]["ang"]).Within(Tol));
            Assert.That(Geography.DockPoint.X, Is.EqualTo((double)Golden["dock"]["x"]).Within(Tol));
            Assert.That(Geography.DockPoint.Z, Is.EqualTo((double)Golden["dock"]["z"]).Within(Tol));
        }

        /// <summary>Los datos exportados (world.json) y la geografía del código son la misma.</summary>
        [Test]
        public void WorldJsonCoincide()
        {
            var w = JObject.Parse(File.ReadAllText(Path.Combine(TestPaths.JsonDir, "world.json")));
            Assert.That((int)w["edge"], Is.EqualTo(Geography.Edge));
            Assert.That((int)w["mapSize"], Is.EqualTo(Geography.WH * 2));
            var sites = w["sites"].ToDictionary(x => (string)x["id"]);
            Assert.That(sites.Keys, Is.EquivalentTo(Geography.Sites.Select(x => x.Id)));
            foreach (var s in Geography.Sites)
                Assert.That(((double)sites[s.Id]["x"], (double)sites[s.Id]["z"], (double)sites[s.Id]["r"], (string)sites[s.Id]["name"]), Is.EqualTo((s.X, s.Z, s.R, s.Name)), s.Id);
            var islands = w["islands"].Select(i => ((double)i["x"], (double)i["z"], (double)i["r"], (double)i["h"])).ToList();
            Assert.That(islands, Is.EqualTo(Geography.Islands.Select(i => (i.X, i.Z, i.R, i.H)).ToList()));
            Assert.That(w["blueHoleLedges"].Select(l => ((double)l["radius"], (double)l["depth"])), Is.EqualTo(Geography.HoleLedges));
            Assert.That((double)w["dock"]["x"], Is.EqualTo(Geography.DockPoint.X).Within(1e-12));
            Assert.That((double)w["dock"]["z"], Is.EqualTo(Geography.DockPoint.Z).Within(1e-12));
        }

        [Test]
        public void Ruido()
        {
            foreach (var c in Golden["noise"])
            {
                double x = (double)c["x"], y = (double)c["y"];
                Assert.That(Geography.Hash2((int)Math.Floor(x), (int)Math.Floor(y)), Is.EqualTo((double)c["hash"]), $"hash ({x}, {y})");
                Assert.That(Geography.VNoise(x, y), Is.EqualTo((double)c["vnoise"]).Within(1e-12), $"vnoise ({x}, {y})");
                Assert.That(Geography.Fbm(x, y), Is.EqualTo((double)c["fbm"]).Within(1e-12), $"fbm ({x}, {y})");
            }
        }

        [Test]
        public void Relieve()
        {
            foreach (var c in Golden["terrain"])
            {
                double x = (double)c["x"], z = (double)c["z"];
                Assert.That(Geography.Height(x, z), Is.EqualTo((double)c["height"]).Within(1e-9), $"height ({x}, {z})");
                // la rejilla es float, como el Float32Array del prototipo
                Assert.That(Seabed.HeightAt(x, z), Is.EqualTo((double)c["hAt"]).Within(1e-5), $"hAt ({x}, {z})");
            }
        }

        [Test]
        public void Olas()
        {
            foreach (var c in Golden["waves"])
                Assert.That(Waves.Height((double)c["x"], (double)c["z"], (double)c["t"]), Is.EqualTo((double)c["h"]).Within(1e-12));
        }

        [TestCaseSource(nameof(Runs))]
        public void Recorrido(JToken run)
        {
            var ups = Golden["upgrades"];
            int Up(string k) => run["ups"][k] != null ? (int)run["ups"][k] : 0;
            double sail = (double)ups["sail"][Up("sail")], hose = (double)ups["hose"][Up("hose")], airMax = (double)ups["air"][Up("air")];
            double cargo = (double)run["cargoKg"];

            var boat = BoatSim.AtStart();
            var diver = new DiverSim();
            var cam = new CameraSim(boat.X, boat.Z);
            double t = 0;
            int f = 0;
            var frames = run["frames"].ToDictionary(x => (int)x["f"]);
            int compared = 0;

            foreach (var s in run["steps"])
            {
                switch ((string)s["action"])
                {
                    case "dive":
                    {
                        var res = diver.Toggle(boat, airMax);
                        var jsEvents = s["events"].Select(e => (string)e).ToList();
                        var expected = jsEvents.Any(e => e.StartsWith("toast:Frena")) ? DiveToggleResult.TooFast
                            : jsEvents.Any(e => e.StartsWith("toast:Aquí hay muy poco fondo")) ? DiveToggleResult.TooShallow
                            : jsEvents.Contains("tel:dive_start") ? DiveToggleResult.Started
                            : jsEvents.Contains("sfx:bubble") ? DiveToggleResult.Ascending : DiveToggleResult.None;
                        Assert.That(res, Is.EqualTo(expected), $"{run["name"]}: Espacio en el fotograma {f}");
                        AssertDiver(s["diver"], diver, $"tras Espacio en el fotograma {f}");
                        break;
                    }
                    case "boatGoto":
                        boat.Target = new BoatTarget((double)s["x"], (double)s["z"], s["fast"] != null && (bool)s["fast"]);
                        break;
                    case "diverGoto":
                    {
                        double x = (double)s["x"], z = (double)s["z"];
                        diver.Target = new DiverTarget(x, z, null, PMath.Hypot(x - diver.X, z - diver.Z) / 1.6 + 1.5);
                        break;
                    }
                    case "camAz":
                        cam.Az = cam.AzT = (double)s["az"];
                        break;
                    case "camRotate":
                        cam.Rotate((int)s["dir"]);
                        break;
                    case "camView":
                        cam.ToggleView();
                        break;
                    case "camWheel":
                        cam.Wheel((double)s["deltaY"]);
                        break;
                    case "teleport":
                        if (s["x"] != null) boat.X = (double)s["x"];
                        if (s["z"] != null) boat.Z = (double)s["z"];
                        if (s["ang"] != null) boat.Ang = (double)s["ang"];
                        if (s["v"] != null) boat.V = (double)s["v"];
                        break;
                    case "hold":
                    {
                        double dt = (double)s["dt"];
                        var bin = new BoatInput { X = (double)s["x"], Y = (double)s["y"], Sprint = (bool)s["shift"], Playing = true };
                        var din = new DiverInput { X = (double)s["x"], Y = (double)s["y"], Playing = true };
                        for (long n = (long)Math.Round((double)s["secs"] / dt); n > 0; n--)
                        {
                            t += dt;
                            var be = boat.Step(dt, t, bin, new BoatContext { DiverAboard = diver.State == DiverState.Boat, CargoKg = cargo, SailMultiplier = sail });
                            var de = diver.Step(dt, t, din, cam.Az, boat, hose, cargo);
                            cam.Step(dt, new CameraFocus
                            {
                                BoatX = boat.X, BoatZ = boat.Z, BoatAng = boat.Ang, BoatV = boat.V, BoatBoost = boat.Boost,
                                DiverInWater = diver.InWater, DiverX = diver.X, DiverZ = diver.Z,
                            });
                            f++;
                            if (!frames.TryGetValue(f, out var fr))
                            {
                                Assert.That(Mapped(be, de), Is.Empty, $"{run["name"]}: eventos de más en el fotograma {f}");
                                continue;
                            }
                            string at = $"fotograma {f}";
                            AssertBoat(fr["boat"], boat, at);
                            AssertDiver(fr["diver"], diver, at);
                            AssertCamera(fr["camera"], cam, at);
                            var jsEv = fr["events"].Select(e => Map((string)e)).Where(e => e != null).OrderBy(e => e, StringComparer.Ordinal).ToList();
                            Assert.That(Mapped(be, de), Is.EqualTo(jsEv), $"{run["name"]}: eventos en el {at}");
                            compared++;
                        }
                        break;
                    }
                }
            }
            Assert.That(compared, Is.EqualTo(frames.Count));
        }

        static void AssertBoat(JToken b, BoatSim s, string at)
        {
            void N(string k, double v) => Assert.That(v, Is.EqualTo((double)b[k]).Within(Tol), $"barca.{k} en el {at}");
            N("x", s.X); N("z", s.Z); N("ang", s.Ang); N("v", s.V); N("y", s.Y); N("roll", s.Roll); N("pitch", s.Pitch);
            N("bump", s.Bump); N("gust", s.Gust); N("gustCd", s.GustCd); N("boost", s.Boost);
            Assert.That(s.Tired, Is.EqualTo((bool)b["tired"]), $"barca.tired en el {at}");
            Assert.That(s.Target != null, Is.EqualTo((bool)b["goto"]), $"barca.goto en el {at}");
        }

        static void AssertCamera(JToken c, CameraSim s, string at)
        {
            void N(string k, double v) => Assert.That(v, Is.EqualTo((double)c[k]).Within(Tol), $"cámara.{k} en el {at}");
            N("az", s.Az); N("el", s.El); N("zoom", s.Zoom); N("cut", s.Cut); N("dz", s.Dz); N("deep", s.Deep);
            N("cenX", s.CenX); N("cenZ", s.CenZ); N("baseY", s.BaseY); N("baseT", s.BaseT);
            var p = s.Position; N("px", p.X); N("py", p.Y); N("pz", p.Z);
            N("half", s.HalfHeight(16.0 / 9));
        }

        static void AssertDiver(JToken d, DiverSim s, string at)
        {
            Assert.That(s.State.ToString().ToLowerInvariant(), Is.EqualTo((string)d["st"]), $"buzo.st en el {at}");
            void N(string k, double v) => Assert.That(v, Is.EqualTo((double)d[k]).Within(Tol), $"buzo.{k} en el {at}");
            N("x", s.X); N("y", s.Y); N("z", s.Z); N("air", s.Air); N("walk", s.Walk); N("yaw", s.Yaw);
            Assert.That(s.Warned, Is.EqualTo((bool)d["warned"]), $"buzo.warned en el {at}");
            Assert.That(s.Target != null, Is.EqualTo((bool)d["goto"]), $"buzo.goto en el {at}");
        }

        /// <summary>Eventos del prototipo (sonidos, telemetría y avisos) que corresponden a eventos de la lógica.</summary>
        static string Map(string e) =>
            e == "sfx:bump" ? "Grounded"
            : e.StartsWith("toast:Más allá") ? "HitEdge"
            : e == "tel:gust" ? "GustStarted"
            : e == "tel:dive_end" ? "Surfaced"
            : e.StartsWith("toast:Te quedas sin aire") ? "OutOfAir"
            : e.StartsWith("toast:¡Queda poco aire") ? "LowAirWarning"
            : e == "sfx:warn" ? "AirAlarm"
            : null;

        static List<string> Mapped(BoatEvents be, DiverEvents de)
        {
            var l = new List<string>();
            foreach (BoatEvents v in Enum.GetValues(typeof(BoatEvents))) if (v != BoatEvents.None && be.HasFlag(v)) l.Add(v.ToString());
            foreach (DiverEvents v in Enum.GetValues(typeof(DiverEvents)))
                if (v != DiverEvents.None && v != DiverEvents.Landed && v != DiverEvents.ReachedItem && de.HasFlag(v)) l.Add(v.ToString());
            l.Sort(StringComparer.Ordinal);
            return l;
        }
    }
}
