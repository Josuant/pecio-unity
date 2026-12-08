// Pecio — las ondas de la barca en la superficie (Wake): cuándo nacen, dónde y cuánto duran.
using System;
using NUnit.Framework;
using Pecio.World.Logic;

namespace Pecio.Tests
{
    public class EstelaTests
    {
        [Test]
        public void ParadaSueltaUnAnilloDeVezEnCuando()
        {
            var w = new Wake();
            double t = 0;
            for (int i = 0; i < 60; i++) { t += 1.0 / 60; w.Step(1.0 / 60, t, 3, 4, 0, 0, 5.4); }
            Assert.That(w.Alive(t), Is.EqualTo(1), "un anillo al empezar");
            int born = Array.FindIndex(w.Born, b => b > -1);
            Assert.That(w.X[born], Is.EqualTo(3));
            Assert.That(w.Z[born], Is.EqualTo(4));
            Assert.That(w.Power[born], Is.EqualTo(Wake.IdlePower));
            for (int i = 0; i < 120; i++) { t += 1.0 / 60; w.Step(1.0 / 60, t, 3, 4, 0, 0, 5.4); }
            Assert.That(w.Alive(t), Is.EqualTo(2), "otro a los 1,6 s");
        }

        [Test]
        public void NavegandoDejaOndasEnLaProa()
        {
            var w = new Wake();
            double t = 0, x = 0;
            for (int i = 0; i < 600; i++)
            {
                t += 1.0 / 60;
                x += 5.4 / 60;
                w.Step(1.0 / 60, t, x, 0, Math.PI / 2, 5.4, 5.4);
            }
            // una cada 0,16 s, vivas 3,2 s: unas 20, sin pasar del tamaño del anillo
            Assert.That(w.Alive(t), Is.InRange(18, Wake.Count));
            int last = 0;
            for (int i = 1; i < Wake.Count; i++) if (w.Born[i] > w.Born[last]) last = i;
            Assert.That(w.X[last], Is.EqualTo(x + Wake.Bow).Within(5.4 * Wake.MoveEvery), "nace en la proa (rumbo +x), hace como mucho 0,16 s");
            Assert.That(w.Power[last], Is.EqualTo(1).Within(1e-9), "a toda vela, con toda la fuerza");
            // marcha atrás: la onda sale por el otro lado
            w.Step(1, t + 1, 0, 0, Math.PI / 2, -1.5, 5.4);
            Assert.That(w.X[Array.IndexOf(w.Born, t + 1)], Is.EqualTo(-Wake.Bow).Within(1e-9));
        }
    }
}
