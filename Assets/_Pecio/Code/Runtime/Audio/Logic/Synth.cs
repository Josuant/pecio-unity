// Pecio — el sonido del prototipo sin Unity (audio.js): todo sintetizado, sin archivos. Efectos con osciladores y
// ruido filtrado (pick, coin, splash, growl…), el mar de fondo (ruido marrón que respira y se apaga bajo el agua),
// el viento de la ráfaga y la música generativa: acordes y notas sueltas en re mayor pentatónico de día y re dórico
// de noche, con un filtro que se cierra bajo el agua y un bordón en lo hondo. Se oye en Unity con OnAudioFilterRead.
// Hilos: Play, Mood, Wind y Under llegan desde el juego y Render desde el audio; todo pasa bajo el mismo cerrojo.
using System;
using System.Collections.Generic;

namespace Pecio.Audio.Logic
{
    public enum Sfx { Pick, Place, Combine, Coin, Sell, Splash, Bubble, Ping, Bump, Deny, Dig, Growl, Bite, Warn, Click, Upgrade, Bell, Cannon, Hit, Roar, Throw, Crack }

    public enum Wave { Sine, Triangle, Square, Sawtooth }

    /// <summary>El estado de la música (A.mood): bajo el agua, a qué hondura y si es de noche.</summary>
    public struct Mood
    {
        public bool Under;
        public double Depth;
        public bool Night;
        /// <summary>Para la canción por capas (MusicMix): la velocidad de la barca como parte de la máxima (con ráfaga pasa de 1).</summary>
        public double Speed;
        /// <summary>Al buzo le queda poco aire.</summary>
        public bool LowAir;
        /// <summary>Cerca de la guarida del kraken (0–1): la melodía se retira y queda el pulso.</summary>
        public double Threat;
        /// <summary>Se pelea con el kraken: suena la música de combate en lugar de la canción.</summary>
        public bool Combat;
    }

    /// <summary>Filtro biquad como el BiquadFilterNode de WebAudio (en paso bajo, Q va en dB; en paso banda, lineal).</summary>
    public sealed class Biquad
    {
        public enum Kind { LowPass, BandPass }

        readonly Kind kind;
        readonly double rate;
        double b0, b1, b2, a1, a2, x1, x2, y1, y2;
        double freq = -1, q = -1;

        public Biquad(Kind kind, double sampleRate, double frequency, double q)
        {
            this.kind = kind; rate = sampleRate;
            Set(frequency, q);
        }

        public void Set(double frequency, double quality)
        {
            if (frequency == freq && quality == q) return;
            freq = frequency; q = quality;
            double f = Math.Max(10, Math.Min(frequency, rate * 0.49));
            double w0 = 2 * Math.PI * f / rate, cs = Math.Cos(w0), sn = Math.Sin(w0);
            double alpha, n0, n1, n2;
            if (kind == Kind.LowPass)
            {
                alpha = sn / (2 * Math.Pow(10, quality / 20));
                n0 = (1 - cs) / 2; n1 = 1 - cs; n2 = (1 - cs) / 2;
            }
            else
            {
                alpha = sn / (2 * Math.Max(1e-4, quality));
                n0 = alpha; n1 = 0; n2 = -alpha;
            }
            double a0 = 1 + alpha;
            b0 = n0 / a0; b1 = n1 / a0; b2 = n2 / a0; a1 = -2 * cs / a0; a2 = (1 - alpha) / a0;
        }

        public double Process(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    /// <summary>Un valor que se acerca a su objetivo como AudioParam.setTargetAtTime (constante de tiempo tau).</summary>
    public sealed class Glide
    {
        public double Value, Target, Tau;
        public Glide(double value, double tau) { Value = Target = value; Tau = tau; }
        public void To(double target, double tau) { Target = target; Tau = tau; }
        public double Step(double dt) { Value += (Target - Value) * (1 - Math.Exp(-dt / Math.Max(1e-4, Tau))); return Value; }
    }

    public sealed class Synth
    {
        // ------------------------------------------------------------ voces

        abstract class Voice
        {
            public double Start, End;
            /// <summary>A la música (pasa por su filtro y su eco) o directo a la salida.</summary>
            public bool Music;
            public abstract double Sample(double t, double dt);
        }

        /// <summary>Oscilador con su envolvente (tone, pluck, pad) y, si hace falta, deslizamiento y filtro.</summary>
        sealed class Osc : Voice
        {
            public Wave Wave;
            public double F0, F1 = -1, Detune, Phase;
            /// <summary>Envolvente: tramos (tiempo, valor, exponencial) desde Start.</summary>
            public (double T, double V, bool Exp)[] Env;
            public Biquad Filter;

            public override double Sample(double t, double dt)
            {
                double local = t - Start;
                double f = F0;
                if (F1 > 0) f = F0 * Math.Pow(F1 / F0, Math.Min(1, local / (End - Start)));
                f *= Math.Pow(2, Detune / 1200);
                Phase += f * dt; Phase -= Math.Floor(Phase);
                double x = Shape(Wave, Phase, f * dt);
                if (Filter != null) x = Filter.Process(x);
                return x * Envelope(Env, local);
            }
        }

        /// <summary>Ruido blanco por un filtro, que cae en exponencial (noise).</summary>
        sealed class Noise : Voice
        {
            public Biquad Filter;
            public double Vol;
            public Random Rnd;

            public override double Sample(double t, double dt)
            {
                double local = t - Start, dur = End - Start;
                double g = Vol * Math.Pow(0.0001 / Vol, Math.Min(1, local / dur));
                return Filter.Process(Rnd.NextDouble() * 2 - 1) * g;
            }
        }

        static double Shape(Wave w, double p, double inc)
        {
            switch (w)
            {
                case Wave.Sine: return Math.Sin(2 * Math.PI * p);
                case Wave.Triangle: return 1 - 4 * Math.Abs(p - 0.5);
                case Wave.Square:
                {
                    double v = p < 0.5 ? 1 : -1;
                    v += PolyBlep(p, inc);
                    v -= PolyBlep((p + 0.5) % 1, inc);
                    return v;
                }
                default: return 2 * p - 1 - PolyBlep(p, inc);
            }
        }

        /// <summary>Suaviza el salto de la diente de sierra y la cuadrada (como los osciladores de WebAudio, sin pitidos de más).</summary>
        static double PolyBlep(double t, double dt)
        {
            if (dt <= 0) return 0;
            if (t < dt) { t /= dt; return t + t - t * t - 1; }
            if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
            return 0;
        }

        static double Envelope((double T, double V, bool Exp)[] env, double t)
        {
            if (t <= env[0].T) return env[0].V;
            for (int i = 1; i < env.Length; i++)
            {
                var a = env[i - 1]; var b = env[i];
                if (t > b.T) continue;
                double k = (t - a.T) / Math.Max(1e-9, b.T - a.T);
                return b.Exp ? a.V * Math.Pow(b.V / a.V, k) : a.V + (b.V - a.V) * k;
            }
            return env[env.Length - 1].V;
        }

        // ------------------------------------------------------------ estado

        public const double MasterGain = 0.7;
        static readonly int[][] ProgDay = { new[] { 50, 57, 62, 66, 69 }, new[] { 47, 54, 59, 62, 66 }, new[] { 43, 50, 59, 62, 66 }, new[] { 45, 52, 57, 61, 64 } };
        static readonly int[][] ProgNight = { new[] { 50, 57, 62, 65, 69 }, new[] { 46, 53, 58, 62, 65 }, new[] { 43, 50, 58, 62, 65 }, new[] { 45, 52, 57, 60, 64 } };
        static readonly int[] ScaleDay = { 62, 64, 66, 69, 71, 74, 76, 78, 81, 83 };
        static readonly int[] ScaleNight = { 62, 65, 67, 69, 72, 74, 77, 79, 81, 84 };
        static readonly int[] Walk = { -2, -1, -1, 1, 1, 2 };

        public static double Mtof(double m) => 440 * Math.Pow(2, (m - 69) / 12);

        readonly object sync = new object();
        readonly double rate, dt;
        readonly Random rnd;
        readonly List<Voice> voices = new List<Voice>();

        double now;
        bool muted;
        // mar de fondo: ruido marrón → paso bajo → ganancia con un LFO
        double brown;
        readonly Biquad ambFilter;
        readonly Glide ambFreq = new Glide(650, 0.4);
        // viento de la ráfaga
        readonly Biquad windFilter;
        readonly Glide windGain = new Glide(0, 0.15), windFreq = new Glide(700, 0.2);
        // música
        bool musicOn;
        Mood mood;
        readonly Glide musicGain = new Glide(0.0001, 4), musicCut = new Glide(3200, 0.8), droneGain = new Glide(0.0001, 2);
        readonly Biquad musicFilter, echoFilter;
        readonly double[] echo;
        int echoPos;
        double musT, droneP1, droneP2;
        int step, chord, walk = 4;
        bool drone;

        public double SampleRate => rate;
        /// <summary>Segundos de sonido ya generados.</summary>
        public double Now { get { lock (sync) return now; } }
        public int VoiceCount { get { lock (sync) return voices.Count; } }
        public bool Muted { get { lock (sync) return muted; } }
        public bool MusicPlaying { get { lock (sync) return musicOn; } }
        public bool DronePlaying { get { lock (sync) return drone; } }

        public Synth(double sampleRate, int seed = 1)
        {
            rate = sampleRate; dt = 1 / sampleRate; rnd = new Random(seed);
            ambFilter = new Biquad(Biquad.Kind.LowPass, rate, 650, 1);
            windFilter = new Biquad(Biquad.Kind.BandPass, rate, 700, 0.8);
            musicFilter = new Biquad(Biquad.Kind.LowPass, rate, 3200, 0.3);
            echoFilter = new Biquad(Biquad.Kind.LowPass, rate, 1800, 1);
            echo = new double[(int)Math.Round(0.63 * rate)];
        }

        // ------------------------------------------------------------ lo que pide el juego

        /// <summary>Silencia o vuelve a sonar. Devuelve si queda en silencio.</summary>
        public bool ToggleMute() { lock (sync) return muted = !muted; }

        /// <summary>Con una canción grabada de fondo (AudioDirector), el secuenciador calla y solo queda el bordón de lo hondo.</summary>
        public bool ExternalMusic { get { lock (sync) return externalMusic; } set { lock (sync) externalMusic = value; } }
        bool externalMusic;

        /// <summary>El mar se apaga bajo el agua (A.under).</summary>
        public void Under(bool under) { lock (sync) ambFreq.To(under ? 240 : 650, 0.4); }

        /// <summary>Viento de la ráfaga, de 0 a 1 (A.wind).</summary>
        public void Wind(double v)
        {
            lock (sync) { windGain.To(v * 0.16, 0.15); windFreq.To(700 + v * 900, 0.2); }
        }

        /// <summary>Estado de la música; la primera vez la arranca (A.mood).</summary>
        public void SetMood(Mood m)
        {
            lock (sync)
            {
                mood = m;
                if (!musicOn) { musicOn = true; musicGain.To(0.42, 4); musT = now + 0.3; }
            }
        }

        public void Play(Sfx n)
        {
            lock (sync)
            {
                if (muted) return;
                switch (n)
                {
                    case Sfx.Pick: for (int i = 0; i < 3; i++) Tone(new[] { 660.0, 880, 1320 }[i], 0.25, Wave.Triangle, 0.09, i * 0.06); break;
                    case Sfx.Place: Tone(220, 0.08, Wave.Square, 0.04); NoiseBurst(0.06, 900, 2, 0.08); break;
                    case Sfx.Combine:
                        for (int i = 0; i < 4; i++) Tone(new[] { 523.0, 659, 784, 1046 }[i], 0.5, Wave.Sine, 0.08, i * 0.07);
                        Tone(2093, 0.8, Wave.Sine, 0.03, 0.3); break;
                    case Sfx.Coin: for (int i = 0; i < 5; i++) Tone(2400 + rnd.NextDouble() * 1600, 0.18, Wave.Sine, 0.05, i * 0.045); break;
                    case Sfx.Sell:
                        for (int i = 0; i < 8; i++) Tone(1800 + rnd.NextDouble() * 2200, 0.2, Wave.Sine, 0.05, i * 0.05);
                        Tone(392, 0.4, Wave.Triangle, 0.06, 0.1); break;
                    case Sfx.Splash: NoiseBurst(0.7, 900, 0.6, 0.35); NoiseBurst(0.4, 2600, 1, 0.12, 0.05); break;
                    case Sfx.Bubble: Tone(300 + rnd.NextDouble() * 500, 0.08, Wave.Sine, 0.05, 0, 2.2); break;
                    case Sfx.Ping: Tone(1250, 1.6, Wave.Sine, 0.12); Tone(1250, 1.2, Wave.Sine, 0.05, 0.35); break;
                    case Sfx.Bump: Tone(90, 0.3, Wave.Sine, 0.3, 0, 0.6); NoiseBurst(0.25, 300, 1, 0.2); break;
                    case Sfx.Deny: Tone(180, 0.15, Wave.Square, 0.05); Tone(140, 0.2, Wave.Square, 0.05, 0.1); break;
                    case Sfx.Dig: NoiseBurst(0.18, 500 + rnd.NextDouble() * 400, 1.5, 0.12); break;
                    case Sfx.Growl: Tone(55, 1.4, Wave.Sawtooth, 0.12, 0, 0.7); Tone(41, 1.6, Wave.Sawtooth, 0.08, 0.1, 0.8); break;
                    case Sfx.Bite: NoiseBurst(0.3, 400, 1, 0.4); Tone(70, 0.5, Wave.Sawtooth, 0.2, 0, 0.5); break;
                    case Sfx.Warn: Tone(880, 0.12, Wave.Sine, 0.06); Tone(880, 0.12, Wave.Sine, 0.06, 0.2); break;
                    case Sfx.Click: Tone(1200, 0.04, Wave.Triangle, 0.04); break;
                    case Sfx.Upgrade: for (int i = 0; i < 4; i++) Tone(new[] { 392.0, 494, 587, 784 }[i], 0.35, Wave.Triangle, 0.07, i * 0.08); break;
                    case Sfx.Bell: Tone(1568, 2.2, Wave.Sine, 0.08); Tone(2352, 1.5, Wave.Sine, 0.03); break;
                    // el combate con el kraken: el cañonazo, la bala que da, el rugido, el erizo que sale y el casco que cruje
                    case Sfx.Cannon: Tone(70, 0.5, Wave.Sine, 0.45, 0, 0.45); NoiseBurst(0.45, 250, 0.7, 0.5); NoiseBurst(0.25, 1400, 0.8, 0.18); break;
                    case Sfx.Hit: Tone(160, 0.35, Wave.Square, 0.12, 0, 0.5); NoiseBurst(0.3, 600, 1, 0.3); Tone(95, 0.6, Wave.Sawtooth, 0.12, 0.05, 0.6); break;
                    case Sfx.Roar: Tone(62, 1.8, Wave.Sawtooth, 0.16, 0, 0.6); Tone(93, 1.5, Wave.Sawtooth, 0.08, 0.08, 0.55); NoiseBurst(1.4, 300, 0.6, 0.12, 0.05); break;
                    case Sfx.Throw: NoiseBurst(0.35, 1800, 1.2, 0.1); Tone(420, 0.3, Wave.Sine, 0.04, 0, 1.8); break;
                    case Sfx.Crack: NoiseBurst(0.25, 2200, 0.9, 0.3); Tone(120, 0.4, Wave.Square, 0.1, 0, 0.6); NoiseBurst(0.5, 500, 0.8, 0.25, 0.05); break;
                }
            }
        }

        // tone(f, dur, type, vol, when, slide)
        void Tone(double f, double dur, Wave w, double vol, double when = 0, double slide = 0)
        {
            double t0 = now + when;
            voices.Add(new Osc
            {
                Start = t0, End = t0 + dur + 0.05, Wave = w, F0 = f, F1 = slide > 0 ? Math.Max(20, f * slide) : -1,
                Env = new[] { (0.0, 0.0001, false), (0.01, vol, true), (dur, 0.0001, true) },
            });
        }

        // noise(dur, freq, q, vol, type = bandpass, when)
        void NoiseBurst(double dur, double freq, double q, double vol, double when = 0)
        {
            double t0 = now + when;
            voices.Add(new Noise { Start = t0, End = t0 + dur, Vol = vol, Rnd = rnd, Filter = new Biquad(Biquad.Kind.BandPass, rate, freq, q) });
        }

        void Pad(int[] notes, int count, double t, double dur, double vol)
        {
            for (int i = 0; i < count; i++)
                foreach (var det in new[] { -5.0, 5.0 })
                    voices.Add(new Osc
                    {
                        Music = true, Start = t, End = t + dur + 2, Wave = Wave.Triangle, F0 = Mtof(notes[i]), Detune = det,
                        Filter = new Biquad(Biquad.Kind.LowPass, rate, 900, 1),
                        Env = new[] { (0.0, 0.0001, false), (2.2, vol, false), (dur - 1.5, vol, false), (dur + 1.8, 0.0001, false) },
                    });
        }

        void Pluck(double n, double t, double vol)
        {
            foreach (var (mul, v, d) in new[] { (1.0, 1.0, 1.6), (4.0, 0.18, 0.25), (2.0, 0.3, 0.6) })
                voices.Add(new Osc
                {
                    Music = true, Start = t, End = t + d + 0.05, Wave = Wave.Sine, F0 = Mtof(n) * mul,
                    Env = new[] { (0.0, 0.0001, false), (0.008, vol * v, true), (d, 0.0001, true) },
                });
        }

        /// <summary>El secuenciador de la música (tick): programa lo que suena en los próximos 0,4 s.</summary>
        void Schedule()
        {
            bool deep = mood.Under && mood.Depth > 14;
            bool night = mood.Night;
            double beat = night ? 0.5 : 0.42;
            musicCut.To(deep ? 420 : mood.Under ? 900 : 3200, 0.8);
            if (deep && !drone) { drone = true; droneGain.To(0.05, 2); }
            else if (!deep && drone) { drone = false; droneGain.To(0.0001, 1.5); }
            if (externalMusic) { musT = now + 0.4; return; } // la melodía la pone una canción grabada; aquí solo el bordón
            while (musT < now + 0.4)
            {
                double t = musT;
                if (step % 16 == 0)
                {
                    var ch = (night ? ProgNight : ProgDay)[chord % 4];
                    Pad(ch, deep ? 2 : ch.Length, t, beat * 16, deep ? 0.03 : 0.022);
                    chord++;
                }
                var sc = night ? ScaleNight : ScaleDay;
                double p = deep ? 0.06 : mood.Under ? 0.16 : night ? 0.22 : 0.3;
                if (rnd.NextDouble() < p && (step % 2 == 0 || rnd.NextDouble() < 0.35))
                {
                    walk = Math.Max(0, Math.Min(sc.Length - 1, walk + Walk[(int)(rnd.NextDouble() * 6)]));
                    Pluck(sc[walk] - (mood.Under ? 12 : 0), t, deep ? 0.05 : 0.07);
                    if (rnd.NextDouble() < 0.2) Pluck(sc[Math.Max(0, walk - 2)], t + beat * 0.5, 0.04);
                }
                musT += beat; step++;
            }
        }

        // ------------------------------------------------------------ generar

        /// <summary>
        /// Llena «buffer» (intercalado, «channels» canales) con el sonido de los próximos fotogramas, sumándolo a lo
        /// que ya hubiera si «add».
        /// </summary>
        public void Render(float[] buffer, int channels, bool add = false)
        {
            lock (sync)
            {
                if (musicOn) Schedule();
                int frames = buffer.Length / channels;
                for (int i = 0; i < frames; i++)
                {
                    double t = now;
                    double fx = 0, mus = 0;
                    for (int v = voices.Count - 1; v >= 0; v--)
                    {
                        var vc = voices[v];
                        if (t >= vc.End) { voices.RemoveAt(v); continue; }
                        if (t < vc.Start) continue;
                        double s = vc.Sample(t, dt);
                        if (vc.Music) mus += s; else fx += s;
                    }

                    // mar
                    brown = (brown + 0.02 * (rnd.NextDouble() * 2 - 1)) / 1.02;
                    ambFilter.Set(ambFreq.Step(dt), 1);
                    double sea = ambFilter.Process(brown * 3.5) * (0.32 + 0.14 * Math.Sin(2 * Math.PI * 0.12 * t));
                    // viento
                    windFilter.Set(windFreq.Step(dt), 0.8);
                    double wg = windGain.Step(dt);
                    double wind = wg > 1e-5 ? windFilter.Process(rnd.NextDouble() * 2 - 1) * wg : 0;
                    // música: bordón, filtro y eco
                    double music = 0;
                    if (musicOn)
                    {
                        double dg = droneGain.Step(dt);
                        if (dg > 1e-4)
                        {
                            droneP1 += Mtof(38) * dt; droneP1 -= Math.Floor(droneP1);
                            droneP2 += Mtof(45) * dt; droneP2 -= Math.Floor(droneP2);
                            mus += (Shape(Wave.Sawtooth, droneP1, Mtof(38) * dt) + Math.Sin(2 * Math.PI * droneP2)) * dg;
                        }
                        musicFilter.Set(musicCut.Step(dt), 0.3);
                        double wet = musicFilter.Process(mus * musicGain.Step(dt));
                        double delayed = echo[echoPos];
                        double fb = echoFilter.Process(delayed);
                        echo[echoPos] = wet + fb * 0.38;
                        echoPos = (echoPos + 1) % echo.Length;
                        music = wet + fb;
                    }
                    double outv = muted ? 0 : (fx + sea + wind + music) * MasterGain;
                    float o = (float)Math.Max(-1, Math.Min(1, outv));
                    for (int c = 0; c < channels; c++)
                    {
                        int k = i * channels + c;
                        buffer[k] = add ? buffer[k] + o : o;
                    }
                    now += dt;
                }
            }
        }
    }
}
