// Pecio — los dioramas que se juntan: encajar y separar cajas, el agua que pasa de una a otra y el incendio.
using System;
using NUnit.Framework;
using Pecio.Dioramas.Logic;

namespace Pecio.Tests
{
    public class DioramaTests
    {
        const double Dt = 1.0 / 60;

        static DioramaTable Table(out Diorama sea, out Diorama city, out CityFire fire)
        {
            var houses = Worlds.Houses();
            var t = new DioramaTable();
            t.Boxes.Add(sea = Worlds.Sea(-22, 0));
            t.Boxes.Add(city = Worlds.City(0, 0, houses));
            fire = new CityFire(city, houses);
            return t;
        }

        static void Join(DioramaTable t, Diorama b, double x, double z) { t.Grab(b); t.Drag(x, z); t.Release(); }

        static void Run(DioramaTable t, CityFire f, double seconds, Action each = null)
        {
            for (double s = 0; s < seconds; s += Dt) { t.Step(Dt); f?.Step(Dt); each?.Invoke(); }
        }

        [Test]
        public void MarQuieto_NoSeMueve()
        {
            var t = Table(out var sea, out _, out _);
            double v = sea.Volume;
            Run(t, null, 5);
            Assert.AreEqual(v, sea.Volume, 1e-6);
            for (int c = 0; c < sea.Water.Length; c++)
                if (sea.Water[c] > 0.05) Assert.AreEqual(Worlds.SeaLevel, sea.Ground[c] + sea.Water[c], 1e-3);
        }

        [Test]
        public void Arrimar_EncajaYNoSePisan()
        {
            var t = Table(out var sea, out var city, out _);
            t.Grab(sea);
            t.Drag(-9, 2.5); // metida en la otra y torcida
            Assert.AreEqual(-Diorama.Size, sea.TargetX, 1e-9);
            Assert.AreEqual(0, sea.TargetZ, 1e-9);
            t.Drag(-13, 12); // en diagonal no encaja, pero tampoco pisa
            Assert.IsTrue(Math.Abs(sea.TargetX) >= Diorama.Size - 1e-6 || Math.Abs(sea.TargetZ) >= Diorama.Size - 1e-6);
            Assert.IsNull(city.Link[(int)Side.West], "hasta soltarla no se unen");
        }

        [TestCase(-16, 0, Side.West)]
        [TestCase(16, 0, Side.East)]
        [TestCase(0, 16, Side.North)]
        [TestCase(0, -16, Side.South)]
        public void Unir_PasaElAguaYNoSePierde(double x, double z, Side side)
        {
            var t = Table(out var sea, out var city, out _);
            Array.Clear(city.Drain, 0, city.Drain.Length); // sin desagües, el total no cambia
            double total = sea.Volume;
            Join(t, sea, x, z);
            Run(t, null, 12);
            Assert.AreSame(sea, city.Link[(int)side]);
            Assert.AreEqual(1, city.Open[(int)side], 1e-9);
            Assert.Greater(city.Volume, 20);
            Assert.AreEqual(total, sea.Volume + city.Volume + city.Cave.Volume, total * 1e-6);
        }

        [Test]
        public void Unidas_LasMallasCoincidenEnLaUnion()
        {
            var t = Table(out var sea, out var city, out _);
            Join(t, sea, -16, 0);
            Run(t, null, 4);
            for (int j = 1; j < Diorama.N; j++)
            {
                sea.Vertex(Diorama.N, j, out double ya, out double da, out _);
                city.Vertex(0, j, out double yb, out double db, out _);
                Assert.AreEqual(ya, yb, 1e-9); Assert.AreEqual(da, db, 1e-9);
            }
        }

        [Test]
        public void Separar_CierraLaPared()
        {
            var t = Table(out var sea, out var city, out _);
            int parted = 0; t.Parted += (_, __) => parted++;
            Array.Clear(city.Drain, 0, city.Drain.Length);
            Join(t, sea, -16, 0);
            Run(t, null, 3);
            t.Grab(sea);
            t.Drag(-16.5, 0);
            Assert.IsNotNull(city.Link[(int)Side.West], "un tirón flojo no la despega");
            t.Drag(-22, 0); t.Release();
            Assert.AreEqual(1, parted);
            double v = city.Volume;
            Assert.Greater(v, 5);
            Run(t, null, 5);
            Assert.AreEqual(v, city.Volume, 1e-6);
        }

        [Test]
        public void ElAguaNoSubeAUnSueloSeco()
        {
            var t = new DioramaTable();
            var d = new Diorama("escalón", 0, 0);
            for (int c = 0; c < d.Ground.Length; c++) { d.Ground[c] = c % Diorama.N < 24 ? 0 : 2; d.Water[c] = d.Ground[c] == 0 ? 1 : 0; }
            t.Boxes.Add(d);
            Run(t, null, 3);
            for (int c = 0; c < d.Water.Length; c++) if (d.Ground[c] > 1) Assert.AreEqual(0, d.Water[c], 1e-9);
        }

        [Test]
        public void SinAgua_ElFuegoSePropagaYQuema()
        {
            Table(out _, out _, out var f);
            f.Ignite(1);
            for (int k = 0; k < 60 * 60; k++) f.Step(Dt);
            Assert.Greater(f.Burning, 2);
            for (int k = 0; k < 60 * 400; k++) f.Step(Dt);
            Assert.Less(f.Standing, 5);
        }

        /// <summary>Una partida: unir el mar por un lado durante «hold» segundos, separarlo y esperar.</summary>
        static (CityFire Fire, string Line) Play(double x, double z, double hold)
        {
            var t = Table(out var sea, out var city, out var f);
            f.Ignite(1); f.Ignite(2);
            Run(t, f, 15); // lo que se tarda en entender qué pasa
            double peak = 0, low = 0;
            Join(t, sea, x, z);
            Run(t, f, hold, () => { foreach (var b in f.Buildings) if (b.Base > 1) peak = Math.Max(peak, b.Depth); else low = Math.Max(low, b.Depth); });
            if (hold < 100) { t.Grab(sea); t.Drag(x * 1.5, z * 1.5); t.Release(); }
            for (int k = 0; k < 120 && f.State == CityState.Burning; k++) Run(t, f, 1); // hasta que se decida
            return (f, $"({x},{z}) {hold} s: {f.State}, en pie {f.Standing}/{f.Buildings.Count}, ardiendo {f.Burning}, agua arriba {peak:F2} abajo {low:F2}, quedan {city.Volume:F0} m3 en la ciudad y {sea.Volume:F0} en el mar, alcantarilla {city.Cave.Full:P0}");
        }

        [Test]
        public void ElDilema()
        {
            var sides = new[] { (0.0, 16.0), (-16.0, 0.0), (0.0, -16.0) };
            var holds = new[] { 2.0, 4, 8, 15, 30, 100 };
            var r = new (CityFire Fire, string Line)[sides.Length * holds.Length];
            // cada partida es independiente: a la vez, con la mitad de los núcleos
            var opt = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
            System.Threading.Tasks.Parallel.For(0, r.Length, opt, k => r[k] = Play(sides[k / holds.Length].Item1, sides[k / holds.Length].Item2, holds[k % holds.Length]));
            foreach (var p in r) TestContext.WriteLine(p.Line);
            CityFire At(int side, double hold) => r[side * holds.Length + Array.IndexOf(holds, hold)].Fire;
            // por el barrio alto, un rato corto lo salva todo; dejarlo unido inunda el bajo
            Assert.AreEqual(15, At(0, 8).Standing); Assert.AreEqual(CityState.Saved, At(0, 8).State);
            Assert.Less(At(0, 100).Standing, 15);
            // por el bajo, un momento no llega arriba y mucho rato lo inunda
            Assert.Less(At(2, 2).Standing, 12);
            Assert.Less(At(2, 30).Standing, 12);
        }

        /// <summary>La mesa con los tres mundos: apagar con el mar y vaciar la ciudad en el desierto.</summary>
        static (CityFire Fire, Oasis Oasis, string Line) Three(double seaX, double seaZ, double hold, double desertX, double desertZ, bool chain)
        {
            var t = Table(out var sea, out var city, out var f);
            var desert = Worlds.Desert(22, 0);
            t.Boxes.Add(desert);
            var oasis = new Oasis(desert);
            f.Ignite(1); f.Ignite(2);
            void Go(double s) => Run(t, f, s, () => oasis.Step(Dt));
            Go(10);
            if (chain) { Join(t, desert, desertX, desertZ); Go(3); }
            Join(t, sea, seaX, seaZ); Go(hold);
            Join(t, sea, seaX * 1.5, seaZ * 1.5); Go(3);
            if (!chain) Join(t, desert, desertX, desertZ);
            double spent = 0;
            for (; spent < 90 && !(f.State == CityState.Saved && f.Flooding == 0 && oasis.Flowered); spent++) Go(1);
            return (f, oasis, $"mar ({seaX},{seaZ}) {hold} s, desierto ({desertX},{desertZ}) {(chain ? "en cadena" : "después")}: {f.State} en pie {f.Standing}, florecido {oasis.Bloom:P0} a los {spent} s, bebida {Sum(desert.Soaked):F0} m3, charca {desert.Volume:F0} m3, ciudad {city.Volume:F0} m3, alcantarilla {city.Cave.Full:P0}, caverna {desert.Cave.Volume:F0} m3 y ha dado {desert.Cave.Given:F0}");
        }

        static double Sum(double[] a) { double s = 0; foreach (double v in a) s += v; return s * Diorama.CellArea; }

        [Test]
        public void ElDesierto_SeBebeLaInundacionYFlorece()
        {
            var r = new (CityFire Fire, Oasis Oasis, string Line)[6];
            var opt = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
            System.Threading.Tasks.Parallel.For(0, r.Length, opt, k => r[k] =
                k == 0 ? Three(-16, 0, 3, 16, 0, false) : k == 1 ? Three(-16, 0, 8, 16, 0, false) : k == 2 ? Three(-16, 0, 15, 16, 0, true)
                : k == 3 ? Three(0, 16, 8, 0, -16, false) : k == 4 ? Three(0, 16, 25, 0, -16, true) : Three(-16, 0, 40, 16, 0, true));
            foreach (var p in r) TestContext.WriteLine(p.Line);
            Assert.IsFalse(r[0].Oasis.Flowered, "con un sorbo no basta");
            Assert.IsTrue(r[4].Oasis.Flowered); Assert.AreEqual(15, r[4].Fire.Standing);
        }

        [Test]
        public void LaArena_BebeSinPerderAguaNiPasarse()
        {
            var t = Table(out var sea, out _, out _);
            var desert = Worlds.Desert(22, 0);
            t.Boxes.Clear(); t.Boxes.Add(sea); t.Boxes.Add(desert);
            double total = sea.Volume + desert.Cave.Volume;
            Join(t, sea, 6, 0);
            Run(t, null, 25);
            Assert.AreEqual(total, sea.Volume + desert.Volume + Sum(desert.Soaked) + desert.Cave.Volume, total * 1e-6);
            for (int c = 0; c < desert.Soaked.Length; c++) Assert.LessOrEqual(desert.Soaked[c], desert.Capacity[c] + 1e-12);
            Assert.Greater(desert.Volume, 1, "saturada la arena, queda una charca");
        }

        [Test]
        public void Alcantarilla_SeLlenaYDejaDeTragar()
        {
            var t = Table(out _, out var city, out _);
            for (int c = 0; c < city.Water.Length; c++) if (!city.Solid[c] && city.Ground[c] < 1) city.Water[c] = 0.6;
            double total = city.Volume;
            Run(t, null, 10);
            double early = city.Cave.Volume;
            Assert.Greater(early, 1.5);
            Run(t, null, 400);
            Assert.AreEqual(total, city.Volume + city.Cave.Volume, total * 1e-6, "lo que traga no se pierde");
            Assert.AreEqual(1, city.Cave.Full, 1e-9);
            Assert.Greater(city.Volume, 3, "llena la alcantarilla, la calle se queda con agua");
            Assert.AreEqual(0, city.Cave.Street, 0.01);
        }

        [Test]
        public void Alcantarilla_ConElMarEncimaDevuelveElAguaALaCalle()
        {
            var t = Table(out _, out var city, out _);
            city.Cave.Volume = city.Cave.VolumeAt(2.2);
            t.Step(Dt);
            Assert.Less(city.Cave.Street, 0);
            Assert.Greater(city.Volume, 0);
        }

        [Test]
        public void Subsuelo_LaCiudadVaciaSuAlcantarillaEnElDesiertoYBrotaDesdeAbajo()
        {
            var t = Table(out var sea, out var city, out _);
            var desert = Worlds.Desert(22, 0);
            t.Boxes.Remove(sea); t.Boxes.Add(desert);
            city.Cave.Volume = city.Cave.Room; // la calle, seca
            double total = city.Cave.Volume + desert.Cave.Volume;
            var oasis = new Oasis(desert);
            Join(t, desert, 16, 0);
            Run(t, null, 90, () => oasis.Step(Dt));
            TestContext.WriteLine($"alcantarilla {city.Cave.Volume:F1} m3, caverna {desert.Cave.Volume:F1} m3, dado {desert.Cave.Given:F1} m3, florecido {oasis.Bloom:P0}");
            Assert.AreEqual(total, city.Cave.Volume + desert.Cave.Volume + Sum(desert.Soaked) + city.Volume + desert.Volume, total * 1e-6);
            Assert.Less(city.Cave.Full, 0.3);
            Assert.Greater(oasis.Bloom, 0.05);
            Assert.IsFalse(oasis.Flowered, "por debajo ayuda, pero no basta");
            int basin = Diorama.At(Diorama.Index(Worlds.BasinX), Diorama.Index(Worlds.BasinZ));
            Assert.Greater(oasis.Grown[basin], 0.9);
        }

        [Test]
        public void Subsuelo_SeparadasNoPasaNada()
        {
            var t = Table(out _, out var city, out _);
            city.Cave.Volume = 20;
            Run(t, null, 5);
            Assert.AreEqual(20, city.Cave.Volume, 1e-9);
        }

        [Test]
        public void Barca_LaLlevaLaCorriente()
        {
            var t = Table(out var sea, out var city, out _);
            var boat = new Floater(sea, 5.5, -1, 0);
            Join(t, sea, -16, 0);
            bool crossed = false;
            Run(t, null, 20, () => { boat.Step(Dt); crossed |= boat.Box == city; });
            TestContext.WriteLine($"barca en {boat.Box.Name} ({boat.X:F1}, {boat.Z:F1}, y {boat.Y:F2}), cruzó: {crossed}");
            Assert.IsFalse(double.IsNaN(boat.X + boat.Z + boat.Y));
            Assert.LessOrEqual(Math.Max(Math.Abs(boat.X), Math.Abs(boat.Z)), Diorama.Half);
        }
    }
}
