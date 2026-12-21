// Pecio — el desierto que florece. La arena se bebe el agua que le llega (Diorama.Soaked, lo hace DioramaTable); donde
// queda húmeda van brotando plantas, y cuando ha brotado bastante, el oasis ha florecido y aflora la ruina enterrada.
using System;

namespace Pecio.Dioramas.Logic
{
    public sealed class Oasis
    {
        /// <summary>Qué parte de la caja tiene que brotar, desde qué humedad brota una celda y en cuántos segundos.</summary>
        public const double Goal = 0.5, Damp = 0.3, GrowTime = 7;

        public readonly Diorama Box;
        /// <summary>Lo crecido en cada celda (0 a 1).</summary>
        public readonly double[] Grown = new double[Diorama.N * Diorama.N];
        /// <summary>Lo crecido en toda la caja (0 a 1).</summary>
        public double Bloom { get; private set; }
        public bool Flowered { get; private set; }
        public event Action Flowers;

        public Oasis(Diorama box) { Box = box; }

        /// <summary>Lo húmeda que está la arena de una celda (0 a 1).</summary>
        public double Wet(int c) => Box.Capacity[c] > 0 ? Box.Soaked[c] / Box.Capacity[c] : 0;

        public void Step(double dt)
        {
            double sum = 0;
            for (int c = 0; c < Grown.Length; c++)
            {
                double wet = Wet(c);
                // donde ha llegado la selva brota con menos agua y mucho antes
                double green = Box.Plant[c];
                if (wet > Damp * (1 - 0.6 * green) && Grown[c] < 1) Grown[c] = Math.Min(1, Grown[c] + dt / GrowTime * Math.Max(wet, green) * (1 + 1.5 * green));
                sum += Grown[c];
            }
            Bloom = sum / Grown.Length;
            if (Flowered || Bloom < Goal) return;
            Flowered = true;
            Flowers?.Invoke();
        }
    }
}
