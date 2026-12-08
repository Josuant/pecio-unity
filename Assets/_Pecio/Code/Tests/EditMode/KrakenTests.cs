// Pecio — la Guarida del Kraken (Lair) y el combate (KrakenFight).
using NUnit.Framework;
using Pecio.Core.Logic;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class KrakenTests
    {
        const double Dt = 1 / 60.0;
        static readonly (double X, double Z) In = (Lair.X + 8, Lair.Z);

        /// <summary>La barca quieta en (x, z), dentro; «fire» dispara en el primer paso.</summary>
        static KrakenEvents Run(KrakenFight k, double seconds, double x, double z, bool inside = true, bool fireOnce = false, bool fireAlways = false)
        {
            var all = KrakenEvents.None;
            int n = (int)System.Math.Round(seconds / Dt);
            for (int i = 0; i < n; i++) all |= k.Step(Dt, x, z, 0, 0, inside, fireAlways || (fireOnce && i == 0));
            return all;
        }

        /// <summary>Hasta que salga del todo.</summary>
        static void Surface(KrakenFight k, double x, double z)
        {
            for (int i = 0; i < 60 * 30 && k.Phase != KrakenPhase.Up; i++) k.Step(Dt, x, z, 0, 0, true, false);
            Assert.That(k.Phase, Is.EqualTo(KrakenPhase.Up));
        }

        [Test]
        public void LaGuaridaEsMarHondoYVacio()
        {
            for (double x = -Lair.Half; x <= Lair.Half; x += 1)
                for (double z = -Lair.Half; z <= Lair.Half; z += 1)
                {
                    Assert.That(Seabed.HeightAt(Lair.X + x, Lair.Z + z), Is.LessThan(-4.5), "la barca navega por encima sin encallar");
                    double f = Lair.Floor(Lair.X + x, Lair.Z + z);
                    Assert.That(f, Is.InRange(Lair.FloorMin, Lair.FloorMax));
                }
            foreach (var d in WorldDressing.Build())
                Assert.That(Lair.Inside(d.X, d.Z, -2), Is.False, $"{d.Model} dentro de la guarida");
            Assert.That(System.Math.Abs(Lair.X) + Lair.Half, Is.LessThan(Geography.Edge - 3));
            Assert.That(Lair.Floor(Lair.X, Lair.Z), Is.LessThan(-10), "en el centro, la sima");
        }

        [Test]
        public void LasVitrinasSeSolapanYSeFunden()
        {
            // lejos: no se toca; cerca, se ve; y al pisarla, se solapan (hueco negativo)
            Assert.That(Lair.Gap(Lair.X + 70, Lair.Z), Is.GreaterThan(Lair.HideGap));
            Assert.That(Lair.Gap(Lair.X + Geography.Half + Lair.Half + 10, Lair.Z), Is.LessThan(Lair.ShowGap));
            Assert.That(Lair.Gap(Lair.X + 20, Lair.Z + 3), Is.LessThan(0));
            Assert.That(Lair.Gap(Lair.X, Lair.Z), Is.EqualTo(-(Geography.Half + Lair.Half)).Within(1e-9));
        }

        [Test]
        public void SinCosturaEntreLasDosVitrinas()
        {
            // en las paredes, el fondo de la guarida es el del mar de fuera; en el centro, su sima
            for (double t = -Lair.Half; t <= Lair.Half; t += 2)
            {
                Assert.That(Lair.Floor(Lair.X + Lair.Half, Lair.Z + t), Is.EqualTo(Seabed.HeightAt(Lair.X + Lair.Half, Lair.Z + t)).Within(1e-9));
                Assert.That(Lair.Floor(Lair.X + t, Lair.Z - Lair.Half), Is.EqualTo(Seabed.HeightAt(Lair.X + t, Lair.Z - Lair.Half)).Within(1e-9));
            }
            Assert.That(Lair.Edge(Lair.X, Lair.Z), Is.EqualTo(0));
            // al acercarse casi en línea, la vitrina se alinea con la guarida (sin escalón) y la barca sigue dentro
            var a = Lair.Align(Lair.X + 40, Lair.Z + 6);
            Assert.That(a.Z, Is.EqualTo(Lair.Z).Within(1e-9));
            Assert.That(a.X, Is.EqualTo(Lair.X + 40));
            // lejos, o en la diagonal, no se mueve
            Assert.That(Lair.Align(Lair.X + 90, Lair.Z + 6), Is.EqualTo((Lair.X + 90, Lair.Z + 6)));
            Assert.That(Lair.Align(Lair.X + 30, Lair.Z + 30), Is.EqualTo((Lair.X + 30, Lair.Z + 30)));
            // y nunca más de lo que la deja con la barca dentro
            for (double z = -30; z <= 30; z += 0.5)
            {
                var b = Lair.Align(Lair.X + 35, Lair.Z + z);
                Assert.That(System.Math.Abs(b.Z - (Lair.Z + z)), Is.LessThanOrEqualTo(Lair.AlignMax + 1e-9));
            }
        }

        [Test]
        public void DuranteLaPeleaNoSeSaleDeLaGuarida()
        {
            double x = Lair.X + 3, z = Lair.Z;
            Assert.That(Lair.Confine(ref x, ref z, 1), Is.False);
            foreach (var (px, pz) in new[] { (20.0, 0.0), (-20.0, 0.0), (0.0, 30.0), (0.0, -30.0) })
            {
                x = Lair.X + px; z = Lair.Z + pz;
                Assert.That(Lair.Confine(ref x, ref z, 1), Is.True);
                Assert.That(Lair.Inside(x, z), Is.True);
            }
            x = Lair.X - 20; z = Lair.Z + 30;
            Lair.Confine(ref x, ref z, 1);
            Assert.That(x, Is.EqualTo(Lair.X - Lair.Half + 1).Within(1e-9));
            Assert.That(z, Is.EqualTo(Lair.Z + Lair.Half - 1).Within(1e-9));
        }

        [Test]
        public void SaleDebajoDeLaBarcaYLaEmbiste()
        {
            var k = new KrakenFight();
            var all = KrakenEvents.None;
            // la barca quieta y sin disparar: tras la segunda zambullida sale por debajo de ella
            double bx = Lair.X + 6, bz = Lair.Z - 5;
            bool warned = false;
            for (int i = 0; i < 60 * 80 && (all & KrakenEvents.Rammed) == 0; i++)
            {
                // (una velocidad de mentira hace que los erizos apunten lejos: que no se hunda antes)
                var ev = k.Step(Dt, bx, bz, 40, 0, true, false);
                if (k.Shots.Exists(s => s.Kind == ShotKind.Ram)) warned = true;
                all |= ev;
            }
            Assert.That(warned, "el remolino avisa antes");
            Assert.That(all & KrakenEvents.Rammed, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.X, Is.EqualTo(bx).Within(1e-9));
            Assert.That(k.Jolt, Is.GreaterThan(0.9));
            Assert.That(System.Math.Sqrt(k.KnockX * k.KnockX + k.KnockZ * k.KnockZ), Is.GreaterThan(8), "sale despedida");
            // el empujón se apaga solo
            Run(k, 2, bx + 6, bz);
            Assert.That(System.Math.Abs(k.KnockX) + System.Math.Abs(k.KnockZ), Is.LessThan(0.1));
            Assert.That(k.Jolt, Is.EqualTo(0));
        }

        [Test]
        public void ChocarConElKrakenEmpujaLaBarca()
        {
            var k = new KrakenFight();
            Surface(k, In.X, In.Z);
            double x = k.X + 1, z = k.Z;
            Assert.That(k.PushOut(ref x, ref z), Is.True);
            Assert.That(k.KnockX, Is.GreaterThan(1), "la aparta hacia fuera");
            Assert.That(k.Jolt, Is.GreaterThan(0));
        }

        [Test]
        public void AlEntrarSaleDeLaSimaYEmpiezaALanzar()
        {
            var k = new KrakenFight();
            Assert.That(Run(k, 1, Lair.X + 30, Lair.Z, inside: false), Is.EqualTo(KrakenEvents.None));
            Assert.That(k.Rise, Is.EqualTo(0));
            var ev = Run(k, 0.1, In.X, In.Z);
            Assert.That(ev & KrakenEvents.Woke, Is.EqualTo(KrakenEvents.Woke));
            Assert.That(k.Engaged);
            ev = Run(k, KrakenFight.RiseSeconds + 0.1, In.X, In.Z);
            Assert.That(ev & KrakenEvents.Surfaced, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Rise, Is.EqualTo(1));
            ev = Run(k, 2.0, In.X, In.Z);
            Assert.That(ev & KrakenEvents.Threw, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Shots, Has.Some.Matches<Shot>(s => s.Kind == ShotKind.Urchin));
        }

        [Test]
        public void LosErizosDanALaBarcaQuietaYNoALaQueSeAparta()
        {
            var k = new KrakenFight();
            Surface(k, In.X, In.Z);
            var ev = Run(k, 5, In.X, In.Z);
            Assert.That(ev & KrakenEvents.BoatHit, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hull, Is.LessThan(KrakenFight.MaxHull));

            // otra: espera a que lance y se aparta antes de que caiga
            var k2 = new KrakenFight();
            Surface(k2, In.X, In.Z);
            for (int i = 0; i < 60 * 4 && !k2.Shots.Exists(s => s.Kind == ShotKind.Urchin); i++) k2.Step(Dt, In.X, In.Z, 0, 0, true, false);
            Assert.That(k2.Shots.Count, Is.GreaterThan(0));
            int hull = k2.Hull;
            for (int i = 0; i < 60 * 2; i++) k2.Step(Dt, In.X, In.Z + 6, 0, 0, true, false);
            Assert.That(k2.Hull, Is.EqualTo(hull), "fuera del aro no le da");
        }

        [Test]
        public void ElCanonleDaSiEstaFueraYATiroYLuegoRecarga()
        {
            var k = new KrakenFight();
            Surface(k, In.X, In.Z);
            var ev = Run(k, 0.05, In.X, In.Z, fireOnce: true);
            Assert.That(ev & KrakenEvents.Fired, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(Run(k, 0.05, In.X, In.Z, fireOnce: true) & KrakenEvents.Reloading, Is.Not.EqualTo(KrakenEvents.None));
            ev = Run(k, 1.0, In.X, In.Z);
            Assert.That(ev & KrakenEvents.Hit, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hp, Is.EqualTo(KrakenFight.MaxHp - 1));
            Assert.That(k.Hurt, Is.GreaterThan(0));
        }

        [Test]
        public void BajoElAguaNoLeDaLaBala()
        {
            var k = new KrakenFight();
            Run(k, 0.5, In.X, In.Z); // aún saliendo
            var ev = Run(k, 1.0, In.X, In.Z, fireOnce: true);
            Assert.That(ev & KrakenEvents.Miss, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hp, Is.EqualTo(KrakenFight.MaxHp));
        }

        [Test]
        public void TrasTresGolpesSeHundeYSalePorOtroSitio()
        {
            var k = new KrakenFight();
            Surface(k, In.X, In.Z);
            double x0 = k.X, z0 = k.Z;
            var all = KrakenEvents.None;
            for (int i = 0; i < 3; i++) all |= Run(k, KrakenFight.Reload + 0.05, In.X, In.Z, fireOnce: true);
            all |= Run(k, 1.0, In.X, In.Z);
            Assert.That(all & KrakenEvents.Dived, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hp, Is.EqualTo(KrakenFight.MaxHp - 3));
            Surface(k, In.X, In.Z);
            Assert.That((k.X - x0) * (k.X - x0) + (k.Z - z0) * (k.Z - z0), Is.GreaterThan(1), "sale por otro sitio");
        }

        [Test]
        public void SeLeDerrotaACanonazosYNoVuelve()
        {
            var k = new KrakenFight();
            var all = KrakenEvents.None;
            // la barca, en medio de la guarida y moviéndose un poco para no quedarse sin casco
            for (int i = 0; i < 60 * 240 && !k.Defeated; i++)
            {
                double t = i * Dt, bx = Lair.X + System.Math.Cos(t * 0.9) * 9, bz = Lair.Z + System.Math.Sin(t * 0.9) * 9;
                all |= k.Step(Dt, bx, bz, -System.Math.Sin(t * 0.9) * 8.1, System.Math.Cos(t * 0.9) * 8.1, true, true);
            }
            Assert.That(k.Defeated, "sin derrotarlo en cuatro minutos");
            Assert.That(all & KrakenEvents.Defeated, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hp, Is.EqualTo(0));
            var ev = Run(k, 5, In.X, In.Z);
            Assert.That(ev & (KrakenEvents.Woke | KrakenEvents.Threw), Is.EqualTo(KrakenEvents.None));
            Assert.That(k.Rise, Is.EqualTo(0).Within(1e-9), "se ha hundido");
        }

        [Test]
        public void LaBarcaNoAtraviesaAlKraken()
        {
            var k = new KrakenFight();
            double x = Lair.X + 1, z = Lair.Z;
            Assert.That(k.PushOut(ref x, ref z), Is.False, "bajo el agua, se pasa por encima");
            Surface(k, In.X, In.Z);
            Assert.That(k.PushOut(ref x, ref z), Is.True);
            Assert.That(System.Math.Sqrt((x - k.X) * (x - k.X) + (z - k.Z) * (z - k.Z)), Is.EqualTo(KrakenFight.BodyRadius).Within(1e-9));
        }

        [Test]
        public void SiLaBarcaHuyeElKrakenSeRecupera()
        {
            var k = new KrakenFight();
            Surface(k, In.X, In.Z);
            Run(k, KrakenFight.Reload + 0.9, In.X, In.Z, fireOnce: true);
            Assert.That(k.Hp, Is.LessThan(KrakenFight.MaxHp));
            var ev = Run(k, 0.1, Lair.X + 20, Lair.Z, inside: false);
            Assert.That(ev & KrakenEvents.Fled, Is.Not.EqualTo(KrakenEvents.None));
            Assert.That(k.Hp, Is.EqualTo(KrakenFight.MaxHp));
            Assert.That(k.Engaged, Is.False);
        }

        [Test]
        public void SinCascoLaBarcaVuelveYTodoEmpiezaDeNuevo()
        {
            var k = new KrakenFight();
            var all = KrakenEvents.None;
            for (int i = 0; i < 60 * 120 && (all & KrakenEvents.Sunk) == 0; i++) all |= k.Step(Dt, In.X, In.Z, 0, 0, true, false);
            Assert.That(all & KrakenEvents.Sunk, Is.Not.EqualTo(KrakenEvents.None), "quieto bajo los erizos acaba sin casco");
            Assert.That(k.Hull, Is.EqualTo(KrakenFight.MaxHull));
            Assert.That(k.Hp, Is.EqualTo(KrakenFight.MaxHp));
            Assert.That(k.Engaged, Is.False);
        }
    }
}
