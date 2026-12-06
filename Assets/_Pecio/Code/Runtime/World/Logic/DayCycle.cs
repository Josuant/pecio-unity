// Pecio — el reloj del día y la luz del estudio (main.js: S.clock, frame → newDay, DAY y applyDay). Un día dura
// 7 minutos de juego; al amanecer la Lonja cambia los encargos. Sin Unity: la vista lee DayLight.
using System;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    /// <summary>La luz de un momento del día (una fila de DAY, ya mezclada).</summary>
    public struct DayLight
    {
        /// <summary>La lámpara principal: color (0–1) e intensidad del prototipo (×0,5 ya aplicado).</summary>
        public double KeyR, KeyG, KeyB, KeyIntensity;
        /// <summary>La luz del cielo (hemisferio): color e intensidad (×0,45 ya aplicado).</summary>
        public double SkyR, SkyG, SkyB, SkyIntensity;
        /// <summary>Fuerza de las cáusticas, cuánto es de noche (0–1) y brillo general del agua.</summary>
        public double Caustics, Night, Bright;
    }

    public sealed class DayClock
    {
        public const double DayLengthSeconds = 420, StartClock = 0.36;
        public const double NightBefore = 0.22, NightAfter = 0.86;

        public int Day = 1;
        /// <summary>Hora del día de 0 a 1 (0,5 es mediodía).</summary>
        public double Clock = StartClock;

        /// <summary>Avanza el reloj. Devuelve true al amanecer un día nuevo.</summary>
        public bool Step(double dt)
        {
            Clock += dt / DayLengthSeconds;
            if (Clock < 1) return false;
            Clock -= 1; Day++;
            return true;
        }

        public bool IsNight => Clock < NightBefore || Clock > NightAfter;
        public int Hour => (int)Math.Floor(Clock * 24);
        public int Minute => (int)Math.Floor(Clock * 24 * 60 % 60);
        /// <summary>«Día 2 · 08:38».</summary>
        public string Text => $"Día {Day} · {Hour:00}:{Minute:00}";

        public DayLight Light => Sample(Clock);

        // hora, lámpara, intensidad, cielo, intensidad del cielo, cáusticas, noche, brillo
        static readonly (double t, string key, double ki, string sky, double si, double caus, double night, double bright)[] Table =
        {
            (0.0, "#7f97e8", 2.6, "#33497e", 0.55, 0.25, 1, 0.55),
            (0.22, "#ffb68a", 6.5, "#9fb6d9", 0.8, 0.7, 0.35, 0.85),
            (0.32, "#fff0da", 9.0, "#d6ecff", 0.95, 1.0, 0, 1),
            (0.5, "#ffffff", 10.0, "#dff1ff", 1.0, 1.15, 0, 1.05),
            (0.68, "#ffe2bc", 8.6, "#d6e4f0", 0.92, 1.0, 0, 1),
            (0.8, "#ff9a6b", 6.0, "#a48ab8", 0.75, 0.6, 0.5, 0.85),
            (0.9, "#7f97e8", 2.8, "#33497e", 0.55, 0.3, 1, 0.58),
            (1.0, "#7f97e8", 2.6, "#33497e", 0.55, 0.25, 1, 0.55),
        };

        /// <summary>La luz a una hora (applyDay). Mezcla suave entre las dos filas de la tabla que la rodean.</summary>
        public static DayLight Sample(double c)
        {
            int i = 0;
            while (i < Table.Length - 2 && Table[i + 1].t <= c) i++;
            var a = Table[i]; var b = Table[i + 1];
            double t = Smooth(0, 1, (c - a.t) / (b.t - a.t));
            var (kr, kg, kb) = Mix(a.key, b.key, t);
            var (sr, sg, sb) = Mix(a.sky, b.sky, t);
            return new DayLight
            {
                KeyR = kr, KeyG = kg, KeyB = kb, KeyIntensity = Lerp(a.ki, b.ki, t) * 0.5,
                SkyR = sr, SkyG = sg, SkyB = sb, SkyIntensity = Lerp(a.si, b.si, t) * 0.45,
                Caustics = Lerp(a.caus, b.caus, t), Night = Lerp(a.night, b.night, t), Bright = Lerp(a.bright, b.bright, t),
            };
        }

        /// <summary>Mezcla dos colores #rrggbb en sRGB (three.js mezcla en lineal; la diferencia apenas se ve).</summary>
        static (double r, double g, double b) Mix(string x, string y, double t)
        {
            var (xr, xg, xb) = Hex(x); var (yr, yg, yb) = Hex(y);
            return (Lerp(xr, yr, t), Lerp(xg, yg, t), Lerp(xb, yb, t));
        }

        static (double, double, double) Hex(string h) =>
            (Convert.ToInt32(h.Substring(1, 2), 16) / 255.0, Convert.ToInt32(h.Substring(3, 2), 16) / 255.0, Convert.ToInt32(h.Substring(5, 2), 16) / 255.0);
    }
}
