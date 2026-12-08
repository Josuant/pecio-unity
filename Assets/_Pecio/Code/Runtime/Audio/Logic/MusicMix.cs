// Pecio — la canción por capas («Calm Tide», separada en instrumentos): cuánto suena cada instrumento según el momento.
// Sin Unity. Todos los instrumentos corren a la vez y sincronizados; aquí solo se decide el volumen de cada uno y lo
// apagado que suena el conjunto (el filtro), y AudioDirector los lleva hasta ahí poco a poco.
//   · amarrado o parado: guitarra, teclado y maderas, con las cuerdas detrás; sin batería;
//   · al coger velocidad entran el bajo y la percusión, y con la ráfaga, la batería;
//   · de noche se van la batería y casi toda la percusión, las maderas quedan lejos y suben teclado, cuerdas y sinte;
//   · bajo el agua quedan sinte, bajo, teclado y cuerdas, apagados; en lo hondo, casi solo sinte y cuerdas;
//   · con poco aire vuelve la percusión, que aprieta.
using System;

namespace Pecio.Audio.Logic
{
    public enum Stem { Drums, Bass, Guitar, Keyboard, Percussion, Strings, Synth, Woodwinds, Other }

    public static class MusicMix
    {
        public const int Count = 9;

        // por instrumento, en el orden de Stem (Other suena siempre, a medias)
        static readonly double[] Calm  = { 0.00, 0.45, 1.00, 1.00, 0.20, 0.65, 0.00, 0.85, 0.8 };
        static readonly double[] Sail  = { 0.00, 1.00, 1.00, 0.85, 1.00, 0.90, 0.25, 1.00, 0.8 };
        static readonly double[] Fast  = { 1.00, 1.00, 1.00, 0.85, 1.00, 1.00, 0.40, 1.00, 0.8 };
        /// <summary>De noche: por cuánto se multiplica cada uno y cuánto se le suma.</summary>
        static readonly double[] NightMul = { 0.00, 0.75, 0.55, 1.10, 0.20, 1.10, 1.00, 0.35, 0.8 };
        static readonly double[] NightAdd = { 0.00, 0.00, 0.00, 0.00, 0.00, 0.00, 0.60, 0.00, 0.0 };
        static readonly double[] Under = { 0.00, 0.80, 0.00, 0.90, 0.00, 0.80, 1.00, 0.12, 0.5 };
        static readonly double[] Deep  = { 0.00, 0.55, 0.00, 0.40, 0.00, 1.00, 1.00, 0.00, 0.3 };

        /// <summary>A qué velocidad (parte de la máxima) ya se navega del todo, y desde cuál entra la batería.</summary>
        public const double SailAt = 0.45, FastFrom = 0.8, FastAt = 1.05;
        /// <summary>Entre qué honduras se pasa de «bajo el agua» a «lo hondo» (m).</summary>
        public const double DeepFrom = 6, DeepAt = 16;

        /// <summary>El instrumento de un archivo por su nombre («0 Drums», «5 Strings»…).</summary>
        public static Stem StemOf(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.Contains("drum")) return Stem.Drums;
            if (n.Contains("bass")) return Stem.Bass;
            if (n.Contains("guitar")) return Stem.Guitar;
            if (n.Contains("key") || n.Contains("piano")) return Stem.Keyboard;
            if (n.Contains("perc")) return Stem.Percussion;
            if (n.Contains("string")) return Stem.Strings;
            if (n.Contains("synth") || n.Contains("pad")) return Stem.Synth;
            if (n.Contains("wood") || n.Contains("wind") || n.Contains("flute")) return Stem.Woodwinds;
            return Stem.Other;
        }

        /// <summary>El volumen (0..1,1) que le toca a cada instrumento en ese momento; «gains» tiene Count sitios.</summary>
        public static void Gains(Mood m, double[] gains)
        {
            double sail = Smooth(0.08, SailAt, m.Speed), fast = Smooth(FastFrom, FastAt, m.Speed);
            double deep = Smooth(DeepFrom, DeepAt, m.Depth);
            for (int i = 0; i < Count; i++)
            {
                double g;
                if (m.Under)
                {
                    g = Under[i] + (Deep[i] - Under[i]) * deep;
                    if (m.LowAir && i == (int)Stem.Percussion) g = 0.9;
                }
                else
                {
                    g = Calm[i] + (Sail[i] - Calm[i]) * sail;
                    g += (Fast[i] - g) * fast;
                    if (m.Night) g = Math.Min(1.1, g * NightMul[i] + NightAdd[i]);
                }
                g *= 1 - Math.Max(0, Math.Min(1, m.Threat)) * ThreatCut[i];
                gains[i] = m.Combat ? 0 : g;
            }
        }

        /// <summary>Cuánto se va cada instrumento cerca de la guarida (1: se va del todo; negativo: sube).</summary>
        static readonly double[] ThreatCut = { -0.2, 0, 0.85, 0.7, -0.4, 0.3, 0.2, 0.95, 0.5 };

        /// <summary>La música de combate: entera en el combate, si no, callada.</summary>
        public static double CombatGain(Mood m) => m.Combat ? 1 : 0;

        /// <summary>Corte del filtro de paso bajo del conjunto (Hz): abierto fuera, apagado bajo el agua y más en lo hondo.</summary>
        public static double Cutoff(Mood m) =>
            !m.Under ? (m.Night ? 9000 : 22000) : 1600 + (650 - 1600) * Smooth(DeepFrom, DeepAt, m.Depth);

        /// <summary>Segundos que tarda un instrumento en entrar o irse del todo: la batería y la percusión, antes.</summary>
        public static double FadeSeconds(Stem s) => s == Stem.Drums || s == Stem.Percussion ? 1.6 : 3.0;

        static double Smooth(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }
    }
}
