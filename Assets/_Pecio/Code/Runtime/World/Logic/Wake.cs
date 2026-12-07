// Pecio — las ondas de la barca en la superficie (estilo de la referencia anime: anillos que se abren alrededor del
// casco y, al navegar, la estela en V que forman al sumarse). Cada onda nace en la proa, se abre a velocidad fija y se
// apaga en unos segundos; la barca parada suelta de vez en cuando un anillo suave, como si cabeceara. Se guardan las
// últimas Count ondas en un anillo; Pecio/Water las suma (WaterFx las pasa como valores globales). Sin Unity.
using System;

namespace Pecio.World.Logic
{
    public sealed class Wake
    {
        /// <summary>Cuántas ondas a la vez (el tamaño del vector que lee el sombreador).</summary>
        public const int Count = 24;
        /// <summary>Lo que dura una onda (s) y lo rápido que se abre (m/s). El sombreador usa los mismos valores.</summary>
        public const double Life = 3.2, Speed = 1.7;
        /// <summary>Por encima de esta velocidad (m/s) la barca suelta ondas seguidas; por debajo, de vez en cuando.</summary>
        public const double MovingSpeed = 0.35;
        public const double MoveEvery = 0.16, IdleEvery = 1.6, Bow = 0.9, IdlePower = 0.45;

        /// <summary>Dónde nació cada onda (x, z del prototipo), cuándo y con qué fuerza (0–1).</summary>
        public readonly double[] X = new double[Count], Z = new double[Count], Born = new double[Count], Power = new double[Count];

        int next;
        double moveCd, idleCd;

        public Wake()
        {
            for (int i = 0; i < Count; i++) Born[i] = -1e9;
        }

        /// <summary>Cada paso: la barca en (x, z), mirando a «ang» (proa hacia sin, cos) y a velocidad «v».</summary>
        public void Step(double dt, double t, double x, double z, double ang, double v, double maxSpeed)
        {
            moveCd -= dt;
            idleCd -= dt;
            double sp = Math.Abs(v);
            if (sp > MovingSpeed)
            {
                if (moveCd > 0) return;
                double dir = v >= 0 ? 1 : -1;
                Emit(x + Math.Sin(ang) * Bow * dir, z + Math.Cos(ang) * Bow * dir, t, 0.35 + 0.65 * Math.Min(1, sp / maxSpeed));
                moveCd = MoveEvery;
                idleCd = IdleEvery;
            }
            else if (idleCd <= 0)
            {
                Emit(x, z, t, IdlePower);
                idleCd = IdleEvery;
            }
        }

        void Emit(double x, double z, double t, double power)
        {
            X[next] = x; Z[next] = z; Born[next] = t; Power[next] = power;
            next = (next + 1) % Count;
        }

        /// <summary>Cuántas ondas siguen vivas en el instante t.</summary>
        public int Alive(double t)
        {
            int n = 0;
            for (int i = 0; i < Count; i++) if (t - Born[i] >= 0 && t - Born[i] < Life) n++;
            return n;
        }
    }
}
