// Pecio — los efectos pequeños sin Unity (main.js: Pool, foam, bubbles, tapRing, la estela y la espuma de la
// ráfaga en updateBoat, las burbujas del casco en updateDiver, updatePools y el chapoteo de catchBottle). Aquí solo
// se decide dónde nace cada partícula, cómo se mueve y cuándo muere; la vista las dibuja.
using System;
using Pecio.Boat.Logic;
using Pecio.Diver.Logic;
using Pecio.World.Logic;

namespace Pecio.Core.Logic
{
    public sealed class Particle
    {
        public bool Alive;
        public double X, Y, Z, Dx, Dz;
        /// <summary>Tamaño al nacer, edad y vida máxima (s).</summary>
        public double S0, Age, Max;
    }

    /// <summary>Un número fijo de partículas que se reutilizan en orden (models.js: Pool).</summary>
    public sealed class ParticlePool
    {
        public readonly Particle[] P;
        int next;

        public ParticlePool(int n)
        {
            P = new Particle[n];
            for (int i = 0; i < n; i++) P[i] = new Particle();
        }

        public Particle Spawn(double x, double y, double z, double s0, double max, double dx = 0, double dz = 0)
        {
            var p = P[next]; next = (next + 1) % P.Length;
            p.Alive = true; p.Age = 0; p.X = x; p.Y = y; p.Z = z; p.S0 = s0; p.Max = max; p.Dx = dx; p.Dz = dz;
            return p;
        }

        public int AliveCount { get { int n = 0; foreach (var p in P) if (p.Alive) n++; return n; } }
    }

    public sealed class Effects
    {
        public const int FoamCount = 140, BubbleCount = 60;
        /// <summary>El anillo del toque se apaga en 0,9 / 1,1 s.</summary>
        public const double TapFade = 1.1;

        public readonly ParticlePool Foam = new ParticlePool(FoamCount);
        public readonly ParticlePool Bubbles = new ParticlePool(BubbleCount);
        readonly ProtoRandom rnd;
        double wake, spray, bub;

        /// <summary>Dónde se tocó la pantalla para mandar a la barca o al buzo, y hace cuánto.</summary>
        public double TapX, TapY, TapZ, TapT = 9;
        /// <summary>En el último Step salió una burbuja que suena (una de cada siete, más o menos).</summary>
        public bool BubbleSound { get; private set; }

        public Effects(int seed = 9090) { rnd = new ProtoRandom(seed); }

        /// <summary>El anillo dorado donde tocaste: en el agua (y 0,12) o en el fondo.</summary>
        public void Tap(double x, double y, double z) { TapX = x; TapY = y; TapZ = z; TapT = 0; }

        public double TapOpacity => Math.Max(0, 0.9 - TapT * TapFade);
        public double TapScale => 1 + TapT * 0.6;

        /// <summary>Chapoteo al recoger una botella: diez manchas de espuma.</summary>
        public void Splash(double x, double z)
        {
            for (int k = 0; k < 10; k++)
                Foam.Spawn(x + rnd.Range(-0.6, 0.6), 0, z + rnd.Range(-0.6, 0.6), 0.6, 1, rnd.Range(-1, 1), rnd.Range(-1, 1));
        }

        /// <summary>
        /// Un fotograma: estela y espuma de la barca, burbujas del casco del buzo, y mueve y apaga las partículas.
        /// «playing»: falso con el juego parado (las partículas siguen su vida, pero no nacen nuevas).
        /// </summary>
        public void Step(double dt, BoatSim b, DiverSim d, bool playing = true)
        {
            TapT += dt;
            BubbleSound = false;
            wake -= dt; spray -= dt;
            if (playing)
            {
                double sa = Math.Sin(b.Ang), ca = Math.Cos(b.Ang);
                if (b.Boost > 0.3 && b.V > 3 && spray <= 0)
                {
                    spray = 0.03;
                    for (int s = -1; s <= 1; s += 2)
                        Foam.Spawn(b.X + sa * 1.3 + ca * 0.35 * s, 0, b.Z + ca * 1.3 - sa * 0.35 * s, 0.5 + rnd.Next() * 0.4, 0.9, ca * s * 2.2, -sa * s * 2.2);
                }
                if (Math.Abs(b.V) > 0.7 && wake <= 0)
                {
                    wake = 0.045 / (1 + b.Boost);
                    for (int s = -1; s <= 1; s += 2)
                        Foam.Spawn(b.X - sa * 1.5 + ca * 0.45 * s, 0, b.Z - ca * 1.5 - sa * 0.45 * s, 0.6 + Math.Abs(b.V) * 0.06, 1.7, ca * s * 0.35, -sa * s * 0.35);
                }
                if (d.InWater)
                {
                    bub -= dt;
                    if (bub <= 0 && d.Y < -0.3)
                    {
                        bub = rnd.Range(0.08, 0.3);
                        Bubbles.Spawn(d.X + rnd.Range(-0.1, 0.1), d.Y + 0.95, d.Z + rnd.Range(-0.1, 0.1), rnd.Range(0.6, 1.4), 99);
                        BubbleSound = rnd.Next() < 0.15;
                    }
                }
            }

            foreach (var p in Foam.P)
            {
                if (!p.Alive) continue;
                p.Age += dt; p.X += p.Dx * dt; p.Z += p.Dz * dt;
                if (p.Age >= p.Max) p.Alive = false;
            }
            for (int i = 0; i < Bubbles.P.Length; i++)
            {
                var p = Bubbles.P[i];
                if (!p.Alive) continue;
                p.Age += dt; p.Y += dt * (1.6 + p.S0 * 0.5); p.X += Math.Sin(p.Age * 6 + i) * dt * 0.2;
                if (p.Y > 0) p.Alive = false;
            }
        }

        /// <summary>Tamaño de una mancha de espuma: crece y se apaga a lo largo de su vida.</summary>
        public static double FoamScale(Particle p)
        {
            if (!p.Alive) return 0;
            double k = p.Age / p.Max;
            return p.S0 * (0.6 + k * 1.4) * (1 - k);
        }
    }
}
