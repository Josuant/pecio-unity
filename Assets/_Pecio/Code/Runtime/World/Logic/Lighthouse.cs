// Pecio — el faro de Puerto Albor sin Unity (world.js: buildDecor «faro» y «linterna del faro + haz»; main.js: applyDay
// y updateCreatures). Una torre de cinco tramos rojos y blancos junto al puerto, con la linterna arriba; de noche la
// linterna brilla más y un cono de luz de 9 m gira despacio.
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    public static class Lighthouse
    {
        /// <summary>Al lado del puerto: el centro de la isla del puerto (PORT, no el sitio «port») + (3,2, 3,6).</summary>
        public static readonly double X = Geography.PortCenter.X + 3.2, Z = Geography.PortCenter.Z + 3.6;

        /// <summary>Pie de la torre (un poco hundido en la isla).</summary>
        public static double BaseY => Seabed.HeightAt(X, Z) - 0.1;

        /// <summary>Altura de la linterna sobre el pie.</summary>
        public const double LampHeight = 3.33;

        /// <summary>El haz: cono de 9 m de largo y 1,4 m de radio en la boca.</summary>
        public const double BeamLength = 9, BeamRadius = 1.4;

        /// <summary>Giro del haz (rad, alrededor de la vertical, como rotation.y de three): 0,6 rad/s.</summary>
        public static double BeamAngle(double t) => t * 0.6;

        /// <summary>Opacidad del haz: nada de día, 0,22 de noche.</summary>
        public static double BeamOpacity(double night) => Clamp(night, 0, 1) * 0.22;

        /// <summary>Fuerza del brillo de la linterna (emissiveIntensity): 1,5 de día, 5,5 de noche.</summary>
        public static double LampGlow(double night) => 1.5 + Clamp(night, 0, 1) * 4;
    }
}
