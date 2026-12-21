// Pecio — el subsuelo de una caja: huecos que se comunican (alcantarilla y bodega, o la caverna del desierto), así que
// el agua está a la misma altura en todos. Todas las cajas tienen las galerías a la misma altura (Mouth): al unir dos
// cajas se comunican por ahí. El mar no tiene Cave: las galerías dan directamente a su agua. La mueve DioramaTable.
using System;

namespace Pecio.Dioramas.Logic
{
    public sealed class Cave
    {
        /// <summary>El suelo de las galerías, en alturas de la simulación, y los m³/s que pasan por cada metro de desnivel.</summary>
        public const double Mouth = -3.3, Rate = 0.4;

        readonly double[] from, to, area;
        /// <summary>Hasta dónde se da por llena, y los m³ que caben hasta ahí.</summary>
        public readonly double Top, Room;
        /// <summary>El agua que hay, en m³.</summary>
        public double Volume;
        /// <summary>Lo que sale ahora mismo por la galería de cada lado (negativo: entra) y lo que baja de la calle, en m³/s.</summary>
        public readonly double[] Out = new double[4];
        public double Street { get; internal set; }

        /// <summary>
        /// Desde qué altura del agua se empieza a mojar por debajo la arena de cada celda (null: aquí no se moja), hasta
        /// qué parte de lo que puede beber, y los m³ que ha dado ya.
        /// </summary>
        public double[] WickFrom;
        public const double WickRate = 0.02, WickMax = 0.5;
        public double Given { get; internal set; }

        /// <param name="parts">Los huecos: { desde qué altura, hasta cuál, m² }.</param>
        public Cave(double top, params double[][] parts)
        {
            from = new double[parts.Length]; to = new double[parts.Length]; area = new double[parts.Length];
            for (int k = 0; k < parts.Length; k++) { from[k] = parts[k][0]; to[k] = parts[k][1]; area[k] = parts[k][2]; }
            Top = top; Room = VolumeAt(top);
        }

        public double VolumeAt(double y)
        {
            double v = 0;
            for (int k = 0; k < area.Length; k++) v += area[k] * Math.Max(0, Math.Min(y, to[k]) - from[k]);
            return v;
        }

        /// <summary>A qué altura está el agua.</summary>
        public double Level
        {
            get
            {
                double lo = from[0], hi = lo + 40;
                for (int n = 0; n < 40; n++) { double m = (lo + hi) / 2; if (VolumeAt(m) < Volume) lo = m; else hi = m; }
                return lo;
            }
        }

        /// <summary>Lo llena que está (0 a 1).</summary>
        public double Full => Math.Min(1, Volume / Room);
    }
}
