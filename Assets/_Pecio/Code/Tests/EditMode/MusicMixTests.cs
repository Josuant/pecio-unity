// Pecio — la canción por capas: qué instrumentos suenan en cada momento.
using NUnit.Framework;
using Pecio.Audio.Logic;

namespace Pecio.Tests
{
    public class MusicMixTests
    {
        static double[] G(Mood m) { var g = new double[MusicMix.Count]; MusicMix.Gains(m, g); return g; }
        static double Of(double[] g, Stem s) => g[(int)s];

        [Test]
        public void CadaArchivoEsSuInstrumento()
        {
            Assert.That(MusicMix.StemOf("0 Drums"), Is.EqualTo(Stem.Drums));
            Assert.That(MusicMix.StemOf("1 Bass"), Is.EqualTo(Stem.Bass));
            Assert.That(MusicMix.StemOf("2 Guitar"), Is.EqualTo(Stem.Guitar));
            Assert.That(MusicMix.StemOf("3 Keyboard"), Is.EqualTo(Stem.Keyboard));
            Assert.That(MusicMix.StemOf("4 Percussion"), Is.EqualTo(Stem.Percussion));
            Assert.That(MusicMix.StemOf("5 Strings"), Is.EqualTo(Stem.Strings));
            Assert.That(MusicMix.StemOf("6 Synth"), Is.EqualTo(Stem.Synth));
            Assert.That(MusicMix.StemOf("7 Woodwinds"), Is.EqualTo(Stem.Woodwinds));
            Assert.That(MusicMix.StemOf("Coros"), Is.EqualTo(Stem.Other));
        }

        [Test]
        public void ParadoEsTranquiloYLaBateriaEntraConLaRafaga()
        {
            var calm = G(new Mood()); var sail = G(new Mood { Speed = 0.7 }); var fast = G(new Mood { Speed = 1.2 });
            Assert.That(Of(calm, Stem.Drums), Is.EqualTo(0));
            Assert.That(Of(calm, Stem.Guitar), Is.EqualTo(1));
            Assert.That(Of(sail, Stem.Drums), Is.EqualTo(0), "navegando sin ráfaga, aún sin batería");
            Assert.That(Of(sail, Stem.Percussion), Is.GreaterThan(Of(calm, Stem.Percussion)));
            Assert.That(Of(sail, Stem.Bass), Is.GreaterThan(Of(calm, Stem.Bass)));
            Assert.That(Of(fast, Stem.Drums), Is.EqualTo(1));
        }

        [Test]
        public void DeNocheSeVaLaBateriaYSubeElSinte()
        {
            var day = G(new Mood { Speed = 1.2 }); var night = G(new Mood { Speed = 1.2, Night = true });
            Assert.That(Of(night, Stem.Drums), Is.EqualTo(0));
            Assert.That(Of(night, Stem.Synth), Is.GreaterThan(Of(day, Stem.Synth)));
            Assert.That(Of(night, Stem.Woodwinds), Is.LessThan(Of(day, Stem.Woodwinds)));
            Assert.That(MusicMix.Cutoff(new Mood { Night = true }), Is.LessThan(MusicMix.Cutoff(new Mood())));
        }

        [Test]
        public void BajoElAguaSeApagaYEnLoHondoMas()
        {
            var under = G(new Mood { Under = true, Depth = 3, Speed = 1 }); var deep = G(new Mood { Under = true, Depth = 20 });
            Assert.That(Of(under, Stem.Drums), Is.EqualTo(0));
            Assert.That(Of(under, Stem.Guitar), Is.EqualTo(0));
            Assert.That(Of(under, Stem.Synth), Is.EqualTo(1));
            Assert.That(Of(deep, Stem.Keyboard), Is.LessThan(Of(under, Stem.Keyboard)));
            Assert.That(MusicMix.Cutoff(new Mood { Under = true, Depth = 3 }), Is.LessThan(2000));
            Assert.That(MusicMix.Cutoff(new Mood { Under = true, Depth = 20 }), Is.LessThan(MusicMix.Cutoff(new Mood { Under = true, Depth = 3 })));
            Assert.That(Of(G(new Mood { Under = true, Depth = 3, LowAir = true }), Stem.Percussion), Is.GreaterThan(0.5), "con poco aire, la percusión aprieta");
        }

        [Test]
        public void SiempreSuenaAlgoYNadaSeSale()
        {
            foreach (bool under in new[] { false, true })
                foreach (bool night in new[] { false, true })
                    for (double sp = 0; sp <= 1.4; sp += 0.2)
                        for (double d = 0; d <= 24; d += 6)
                        {
                            var g = G(new Mood { Under = under, Night = night, Speed = sp, Depth = d });
                            double sum = 0;
                            foreach (double v in g) { Assert.That(v, Is.InRange(0, 1.1)); sum += v; }
                            Assert.That(sum - g[(int)Stem.Other], Is.GreaterThan(1.5), "no se queda en silencio");
                        }
        }

        [Test]
        public void CercaDelKrakenSeVaLaMelodiaYEnElCombateCallaLaCancion()
        {
            var calm = G(new Mood { Speed = 0.7 }); var near = G(new Mood { Speed = 0.7, Threat = 1 });
            Assert.That(Of(near, Stem.Woodwinds), Is.LessThan(Of(calm, Stem.Woodwinds) * 0.2));
            Assert.That(Of(near, Stem.Bass), Is.EqualTo(Of(calm, Stem.Bass)), "el pulso se queda");
            Assert.That(Of(near, Stem.Percussion), Is.GreaterThan(Of(calm, Stem.Percussion)));
            var fight = G(new Mood { Speed = 1, Combat = true });
            foreach (var g in fight) Assert.That(g, Is.EqualTo(0));
            Assert.That(MusicMix.CombatGain(new Mood { Combat = true }), Is.EqualTo(1));
            Assert.That(MusicMix.CombatGain(new Mood()), Is.EqualTo(0));
        }
    }
}
