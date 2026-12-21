// Pecio — las utilidades numéricas del prototipo (world.js), con el mismo comportamiento.
using System;

namespace Pecio.World.Logic
{
    public static class PMath
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>smoothstep de a a b.</summary>
        public static double Smooth(double a, double b, double x)
        {
            double t = Clamp((x - a) / (b - a), 0, 1);
            return t * t * (3 - 2 * t);
        }

        public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

        /// <summary>Math.sign de JavaScript (0 se queda en 0).</summary>
        public static double Sign(double v) => v > 0 ? 1 : v < 0 ? -1 : v;

        /// <summary>Acerca a un objetivo de forma independiente del framerate: lerp(a, b, 1 - e^(-rate·dt)).</summary>
        public static double Damp(double a, double b, double rate, double dt) => Lerp(a, b, 1 - Math.Exp(-rate * dt));
    }

    /// <summary>El azar con semilla del prototipo (world.js: rnd, rr), un Park-Miller. Con la misma semilla da los mismos números.</summary>
    public sealed class ProtoRandom
    {
        double s;
        public ProtoRandom(int seed = 12345) { s = seed; }
        public double Next() { s = s * 16807 % 2147483647; return (s - 1) / 2147483646; }
        public double Range(double a, double b) => a + (b - a) * Next();
    }
}
