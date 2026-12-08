// Pecio — el combate con el kraken de la Guarida (Lair). Sin Unity. Cuando la barca entra en la guarida, el kraken
// sale de la sima y lanza erizos de mar a donde va a estar la barca (con un aro en el agua que avisa de dónde caen);
// la barca le contesta a cañonazos (Espacio o F), que aciertan si el kraken está fuera del agua y a tiro. Tras unos
// cuantos golpes se hunde y sale por otro lado; cuanto más herido, más erizos y, al final, latigazos de tentáculo.
// Si la barca se queda sin casco, la tripulación vuelve a remo al puerto; si sale de la guarida, el kraken se
// esconde y se recupera. Derrotado, no vuelve.
using System;
using System.Collections.Generic;
using Pecio.World.Logic;

namespace Pecio.Core.Logic
{
    [Flags]
    public enum KrakenEvents
    {
        None = 0,
        /// <summary>La barca entró y el kraken empieza a salir.</summary>
        Woke = 1,
        /// <summary>Lanzó erizos (o alzó un tentáculo).</summary>
        Threw = 2,
        /// <summary>Algo cayó al agua (SplashX/Z): un erizo, una bala o un tentáculo.</summary>
        Splash = 4,
        /// <summary>A la barca le dieron.</summary>
        BoatHit = 8,
        Fired = 16,
        /// <summary>Una bala le dio al kraken.</summary>
        Hit = 32,
        Miss = 64,
        Dived = 128,
        Surfaced = 256,
        Defeated = 512,
        /// <summary>La barca se quedó sin casco.</summary>
        Sunk = 1024,
        /// <summary>La barca salió de la guarida a medio combate.</summary>
        Fled = 2048,
        /// <summary>Pidió disparar con el cañón aún cargando.</summary>
        Reloading = 4096,
        /// <summary>Un tentáculo golpeó el agua.</summary>
        Slam = 8192,
        /// <summary>Salió de golpe por debajo de donde estaba la barca (la embestida).</summary>
        Rammed = 16384,
    }

    public enum KrakenPhase { Asleep, Rising, Up, Diving, Down, Dead }

    public enum ShotKind { Urchin, Ball, Tentacle, Ram }

    /// <summary>Lo que vuela (o el tentáculo que va a caer): de (X0, Y0, Z0) a (X1, 0, Z1) en Dur segundos.</summary>
    public sealed class Shot
    {
        public ShotKind Kind;
        public double X0, Y0, Z0, X1, Z1, Peak, T, Dur;

        /// <summary>Cuánto le queda (0 recién lanzado, 1 cayendo).</summary>
        public double U => Dur <= 0 ? 1 : Math.Min(1, T / Dur);

        /// <summary>Dónde está ahora (prototipo).</summary>
        public (double X, double Y, double Z) Pos
        {
            get
            {
                double u = U;
                return (X0 + (X1 - X0) * u, Y0 * (1 - u) + 4 * Peak * u * (1 - u), Z0 + (Z1 - Z0) * u);
            }
        }
    }

    public sealed class KrakenFight
    {
        public const int MaxHp = 12, MaxHull = 6, Reward = 350;
        /// <summary>Alcance del cañón y cada cuánto se recarga.</summary>
        public const double Range = 17, Reload = 1.1;
        /// <summary>Lo cerca de su cuerpo que tiene que caer una bala para darle, y de la barca un erizo.</summary>
        public const double HitRadius = 2.6, UrchinRadius = 1.6, TentacleRadius = 2.2;
        public const double RiseSeconds = 2.2, DiveSeconds = 1.2, DownSeconds = 1.6, TentacleWarn = 1.15, WindUp = 0.55;
        /// <summary>La barca, a esta distancia de las paredes de la guarida.</summary>
        public const double WallMargin = 1.2;

        public KrakenPhase Phase { get; private set; } = KrakenPhase.Asleep;
        public int Hp { get; private set; } = MaxHp;
        public int Hull { get; private set; } = MaxHull;
        public bool Defeated => Phase == KrakenPhase.Dead;
        /// <summary>La barca está dentro y el kraken pelea (o sale, o se esconde para volver).</summary>
        public bool Engaged { get; private set; }
        /// <summary>
        /// El empujón que lleva la barca (m/s en x, z; se apaga solo) y la sacudida para la vista (1 y baja): de una
        /// embestida, un latigazo, un erizo o de chocar con el kraken.
        /// </summary>
        public double KnockX, KnockZ, Jolt;
        /// <summary>Lo lejos que alcanza la embestida desde donde sale el kraken.</summary>
        public const double RamRadius = 3.8, RamWarn = 1.9;

        /// <summary>Dónde está el kraken (prototipo) y hacia dónde mira (ángulo como el de la barca).</summary>
        public double X = Lair.X, Z = Lair.Z, Yaw;
        /// <summary>Para la vista: cuánto ha salido del agua (0–1), el tentáculo que se arma para lanzar (0–1), el golpe recibido (1 y baja).</summary>
        public double Rise, Curl, Hurt;
        /// <summary>El cañón: lo que le falta para estar cargado (s), su retroceso (1 y baja) y hacia dónde apunta (ángulo).</summary>
        public double ReloadLeft, Recoil, AimAng;
        /// <summary>Dónde cayó lo último (para la espuma y el sonido).</summary>
        public double SplashX, SplashZ;

        public readonly List<Shot> Shots = new List<Shot>();

        readonly Random rnd;
        double phaseT, attackT, upT, regenT;
        int hitsThisRise, spot = -1, volley, dives;

        public KrakenFight(int seed = 7) { rnd = new Random(seed); }

        /// <summary>Qué fracción de vida le queda.</summary>
        public double HpFraction => (double)Hp / MaxHp;

        /// <summary>¿Se le puede dar ahora? (fuera del agua del todo)</summary>
        public bool Targetable => Phase == KrakenPhase.Up;

        /// <summary>Cada cuánto ataca según lo herido que esté.</summary>
        public double AttackEvery => HpFraction > 0.6 ? 3.0 : HpFraction > 0.3 ? 2.4 : 1.9;

        /// <summary>Los sitios por los que sale: el centro de la sima y cinco alrededor.</summary>
        public static (double X, double Z) Spot(int i)
        {
            if (i <= 0) return (Lair.X, Lair.Z);
            double a = (i - 1) * Math.PI * 2 / 5 + 0.3;
            return (Lair.X + Math.Cos(a) * Lair.Half * 0.45, Lair.Z + Math.Sin(a) * Lair.Half * 0.45);
        }

        /// <summary>
        /// Un paso. boatX/Z y su velocidad (vx, vz, m/s), si la barca está dentro de la guarida y si pide disparar.
        /// </summary>
        public KrakenEvents Step(double dt, double boatX, double boatZ, double vx, double vz, bool inside, bool fire)
        {
            var ev = KrakenEvents.None;
            Hurt = Math.Max(0, Hurt - dt * 2.5);
            Recoil = Math.Max(0, Recoil - dt * 3);
            ReloadLeft = Math.Max(0, ReloadLeft - dt);
            double kd = Math.Exp(-2.6 * dt);
            KnockX *= kd; KnockZ *= kd;
            Jolt = Math.Max(0, Jolt - dt * 1.3);

            if (Phase == KrakenPhase.Dead)
            {
                Rise = Math.Max(0, Rise - dt / 3.0);
                Curl = Math.Max(0, Curl - dt);
                StepShots(dt, boatX, boatZ, ref ev);
                return ev;
            }

            if (!Engaged)
            {
                // el casco se arregla poco a poco fuera de la guarida
                if (Hull < MaxHull) { regenT += dt; if (regenT > 4) { regenT = 0; Hull++; } }
                Rise = Math.Max(0, Rise - dt / DiveSeconds);
                Curl = Math.Max(0, Curl - dt);
                if (inside)
                {
                    Engaged = true; ev |= KrakenEvents.Woke;
                    Phase = KrakenPhase.Rising; phaseT = 0; hitsThisRise = 0; attackT = 1.8; volley = 0; dives = 0;
                    spot = 0; (X, Z) = Spot(0);
                }
                StepShots(dt, boatX, boatZ, ref ev);
                return ev;
            }

            if (!inside)
            {
                // huyó: el kraken se esconde y se recupera; lo que volaba cae igual
                Engaged = false; ev |= KrakenEvents.Fled;
                Phase = KrakenPhase.Asleep; Hp = MaxHp; regenT = 0;
                Shots.RemoveAll(s => s.Kind == ShotKind.Tentacle);
                StepShots(dt, boatX, boatZ, ref ev);
                return ev;
            }

            // mirar a la barca
            double want = Math.Atan2(boatX - X, boatZ - Z);
            Yaw += Wrap(want - Yaw) * (1 - Math.Exp(-3 * dt));
            AimAng = Math.Atan2(X - boatX, Z - boatZ);

            phaseT += dt;
            switch (Phase)
            {
                case KrakenPhase.Rising:
                    Rise = Math.Min(1, phaseT / RiseSeconds);
                    if (phaseT >= RiseSeconds) { Phase = KrakenPhase.Up; phaseT = 0; upT = 0; ev |= KrakenEvents.Surfaced; }
                    break;
                case KrakenPhase.Up:
                    Rise = 1; upT += dt;
                    attackT -= dt;
                    Curl = Math.Max(0, Math.Min(1, 1 - attackT / WindUp));
                    if (attackT <= 0) { Attack(boatX, boatZ, vx, vz); attackT = AttackEvery; Curl = 0; ev |= KrakenEvents.Threw; }
                    if (hitsThisRise >= 3 || upT > 13) { Phase = KrakenPhase.Diving; phaseT = 0; ev |= KrakenEvents.Dived; Curl = 0; }
                    break;
                case KrakenPhase.Diving:
                    Rise = Math.Max(0, 1 - phaseT / DiveSeconds);
                    if (phaseT >= DiveSeconds)
                    {
                        Phase = KrakenPhase.Down; phaseT = 0; dives++;
                        // una de cada dos veces sale por debajo de la barca (con un remolino que avisa)
                        if (dives % 2 == 0) RamAt(boatX, boatZ); else Move(boatX, boatZ);
                    }
                    break;
                case KrakenPhase.Down:
                    Rise = 0;
                    if (phaseT >= (spot < 0 ? RamWarn : DownSeconds)) { Phase = KrakenPhase.Rising; phaseT = 0; hitsThisRise = 0; attackT = 1.2; }
                    break;
            }

            if (fire)
            {
                if (ReloadLeft > 0) ev |= KrakenEvents.Reloading;
                else { FireCannon(boatX, boatZ); ev |= KrakenEvents.Fired; }
            }

            StepShots(dt, boatX, boatZ, ref ev);
            if ((ev & KrakenEvents.Hit) != 0 && Hp <= 0)
            {
                Phase = KrakenPhase.Dead; Engaged = false; Curl = 0; ev |= KrakenEvents.Defeated;
                Shots.RemoveAll(s => s.Kind != ShotKind.Ball);
            }
            else if (Hull <= 0)
            {
                ev |= KrakenEvents.Sunk;
                Engaged = false; Phase = KrakenPhase.Asleep; Hp = MaxHp; Hull = MaxHull; Shots.Clear();
            }
            return ev;
        }

        /// <summary>Saldrá justo donde está la barca (sin pegarse a las paredes): el aro avisa mientras tanto.</summary>
        void RamAt(double boatX, double boatZ)
        {
            double lim = Lair.Half - 4;
            X = Math.Max(Lair.X - lim, Math.Min(Lair.X + lim, boatX));
            Z = Math.Max(Lair.Z - lim, Math.Min(Lair.Z + lim, boatZ));
            spot = -1;
            Shots.Add(new Shot { Kind = ShotKind.Ram, X0 = X, Z0 = Z, X1 = X, Z1 = Z, Dur = RamWarn + 0.2 });
        }

        /// <summary>Empuja la barca (en x, z) lejos de (fx, fz) a «speed» m/s, con una sacudida «jolt».</summary>
        public void Shove(double boatX, double boatZ, double fx, double fz, double speed, double jolt)
        {
            double dx = boatX - fx, dz = boatZ - fz, d = Math.Sqrt(dx * dx + dz * dz);
            if (d < 1e-6) { dx = Math.Sin(Yaw); dz = Math.Cos(Yaw); d = 1; }
            KnockX = dx / d * speed; KnockZ = dz / d * speed;
            Jolt = Math.Max(Jolt, jolt);
        }

        /// <summary>El cuerpo del kraken, fuera del agua, no deja pasar a la barca: radio de su cuerpo.</summary>
        public const double BodyRadius = 3.4;

        /// <summary>Saca (x, z) del cuerpo del kraken si está fuera del agua. Devuelve true si lo tocó.</summary>
        public bool PushOut(ref double x, ref double z)
        {
            if (Rise < 0.35 || Phase == KrakenPhase.Dead) return false;
            double dx = x - X, dz = z - Z, d = Math.Sqrt(dx * dx + dz * dz);
            if (d >= BodyRadius) return false;
            if (d < 1e-6) { dx = 1; dz = 0; d = 1; }
            x = X + dx / d * BodyRadius; z = Z + dz / d * BodyRadius;
            if (Jolt < 0.2) Shove(x, z, X, Z, 4.5, 0.45); // rebota contra él
            return true;
        }

        static double Wrap(double a) { while (a > Math.PI) a -= Math.PI * 2; while (a < -Math.PI) a += Math.PI * 2; return a; }

        /// <summary>Sale por otro sitio, lejos de la barca.</summary>
        void Move(double boatX, double boatZ)
        {
            int best = spot; double bestScore = double.MinValue;
            for (int i = 0; i < 6; i++)
            {
                if (i == spot) continue;
                var p = Spot(i);
                double d = Math.Sqrt((p.X - boatX) * (p.X - boatX) + (p.Z - boatZ) * (p.Z - boatZ));
                double score = Math.Min(d, 9) + rnd.NextDouble() * 3; // ni encima de la barca ni siempre el mismo
                if (score > bestScore) { bestScore = score; best = i; }
            }
            spot = best; (X, Z) = Spot(best);
        }

        void Attack(double boatX, double boatZ, double vx, double vz)
        {
            double f = HpFraction;
            volley++;
            if (f <= 0.3 && volley % 2 == 0)
            {
                // latigazo: el tentáculo cae donde está la barca (con aviso)
                Shots.Add(new Shot { Kind = ShotKind.Tentacle, X0 = X, Z0 = Z, Y0 = 0, X1 = boatX, Z1 = boatZ, Peak = 0, Dur = TentacleWarn });
                return;
            }
            int n = f > 0.6 ? 1 : 3;
            for (int k = 0; k < n; k++)
            {
                // a donde estará la barca cuando caiga (más o menos)
                double d0 = Math.Sqrt((boatX - X) * (boatX - X) + (boatZ - Z) * (boatZ - Z));
                double dur = 1.15 + d0 * 0.035;
                double lead = 0.8 + rnd.NextDouble() * 0.3;
                double tx = boatX + vx * dur * lead, tz = boatZ + vz * dur * lead;
                if (n > 1)
                {
                    double dx = tx - X, dz = tz - Z, len = Math.Max(1e-6, Math.Sqrt(dx * dx + dz * dz));
                    double side = (k - 1) * 2.6;
                    tx += -dz / len * side; tz += dx / len * side;
                }
                double lim = Lair.Half - 0.5;
                tx = Math.Max(Lair.X - lim, Math.Min(Lair.X + lim, tx));
                tz = Math.Max(Lair.Z - lim, Math.Min(Lair.Z + lim, tz));
                Shots.Add(new Shot { Kind = ShotKind.Urchin, X0 = X, Y0 = 3.2, Z0 = Z, X1 = tx, Z1 = tz, Peak = 3 + d0 * 0.12, Dur = dur + k * 0.12 });
            }
        }

        void FireCannon(double boatX, double boatZ)
        {
            ReloadLeft = Reload; Recoil = 1;
            double dx = X - boatX, dz = Z - boatZ, d = Math.Sqrt(dx * dx + dz * dz);
            double tx = X, tz = Z;
            if (d > Range) { tx = boatX + dx / d * Range; tz = boatZ + dz / d * Range; d = Range; }
            AimAng = Math.Atan2(dx, dz);
            Shots.Add(new Shot { Kind = ShotKind.Ball, X0 = boatX, Y0 = 0.9, Z0 = boatZ, X1 = tx, Z1 = tz, Peak = 1.2 + d * 0.08, Dur = 0.35 + d * 0.045 });
        }

        void StepShots(double dt, double boatX, double boatZ, ref KrakenEvents ev)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var s = Shots[i];
                s.T += dt;
                if (s.T < s.Dur) continue;
                Shots.RemoveAt(i);
                SplashX = s.X1; SplashZ = s.Z1;
                ev |= KrakenEvents.Splash;
                double bd = Math.Sqrt((boatX - s.X1) * (boatX - s.X1) + (boatZ - s.Z1) * (boatZ - s.Z1));
                switch (s.Kind)
                {
                    case ShotKind.Urchin:
                        if (Engaged && bd < UrchinRadius) { Hull = Math.Max(0, Hull - 1); ev |= KrakenEvents.BoatHit; Shove(boatX, boatZ, s.X1, s.Z1, 2.5, 0.6); }
                        break;
                    case ShotKind.Tentacle:
                        ev |= KrakenEvents.Slam;
                        if (Engaged && bd < TentacleRadius) { Hull = Math.Max(0, Hull - 1); ev |= KrakenEvents.BoatHit; Shove(boatX, boatZ, s.X0, s.Z0, 6, 0.8); }
                        break;
                    case ShotKind.Ram:
                        ev |= KrakenEvents.Rammed;
                        if (Engaged && bd < RamRadius) { Hull = Math.Max(0, Hull - 1); ev |= KrakenEvents.BoatHit; Shove(boatX, boatZ, s.X1, s.Z1, 11, 1); }
                        break;
                    case ShotKind.Ball:
                        double kd = Math.Sqrt((X - s.X1) * (X - s.X1) + (Z - s.Z1) * (Z - s.Z1));
                        if (Targetable && kd < HitRadius && Hp > 0)
                        {
                            Hp--; Hurt = 1; hitsThisRise++; ev |= KrakenEvents.Hit;
                        }
                        else ev |= KrakenEvents.Miss;
                        break;
                }
            }
        }
    }
}
