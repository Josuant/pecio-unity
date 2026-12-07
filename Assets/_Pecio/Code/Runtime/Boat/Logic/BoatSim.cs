// Pecio — la barca sin Unity (main.js: updateBoat y el destino de clickMove). Mismos números que el prototipo:
// aceleración, freno, ráfaga (Shift), carga, encallar, borde del mapa y balanceo con las olas.
// La vista (estela, espuma, bandera, sonido del viento) lee este estado; aquí no hay nada de eso.
using System;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Boat.Logic
{
    /// <summary>Lo que pide el jugador este fotograma. X: giro (−1 izquierda, 1 derecha). Y: avance (−1 atrás, 1 adelante).</summary>
    public struct BoatInput
    {
        public double X, Y;
        /// <summary>Shift, o doble toque en el destino.</summary>
        public bool Sprint;
        /// <summary>Partida en curso (S.mode === 'play'): sin esto, ni el mando ni el destino mueven la barca.</summary>
        public bool Playing;
    }

    /// <summary>Lo que no es de la barca pero la cambia.</summary>
    public struct BoatContext
    {
        /// <summary>El buzo está a bordo (D.st === 'boat'). Si está en el agua, la barca no obedece y se frena.</summary>
        public bool DiverAboard;
        public double CargoKg;
        /// <summary>Mejora de velas: ×1, ×1,25, ×1,5.</summary>
        public double SailMultiplier;
    }

    [Flags]
    public enum BoatEvents
    {
        None = 0,
        /// <summary>Encalla con velocidad (golpe, sonido y aviso «¡Encallas!»).</summary>
        Grounded = 1,
        /// <summary>Rebota contra el borde del diorama («Más allá, el diorama termina»).</summary>
        HitEdge = 2,
        /// <summary>Empieza una ráfaga.</summary>
        GustStarted = 4,
        /// <summary>Choca con velocidad contra un tronco o una ruina (Obstacles): golpe, sonido y aviso «¡Chocas!».</summary>
        Struck = 8,
    }

    public sealed class BoatSim
    {
        public const double MaxSpeed = 5.4, Accel = 3.2, Brake = 4.5, Drag = 0.65, ReverseMax = -1.8;
        public const double LoadFullKg = 14, LoadSpeedPenalty = 0.28;
        public const double GustSpeed = 0.85, GustAccel = 1.4, GustDrain = 3.4, GustRecharge = 5.5, GustDelay = 0.9, GustReenable = 0.35;
        /// <summary>Altura del fondo a partir de la cual la barca encalla (proa / centro).</summary>
        public const double BowGround = -0.5, HullGround = -0.55;
        /// <summary>Distancia de la proa al centro.</summary>
        public const double BowLength = 1.6;
        /// <summary>Lo que ocupan la proa y el casco al chocar con troncos y ruinas (Obstacles).</summary>
        public const double BowRadius = 0.3, HullRadius = 0.6;
        /// <summary>Pescante del buzo en el casco (models.js: davit), en coordenadas del casco.</summary>
        public static readonly double DavitX = 1.15, DavitY = 0.22 + 0.3 * Math.Pow(0.5, 3) + 0.62, DavitZ = 0.05;

        public double X, Z, Ang, V, Y, Roll, Pitch, Bump;
        public double Gust = 1, GustCd, Boost;
        public bool Tired, Sprinting;

        /// <summary>Destino tocado en la pantalla (B.goto), o null.</summary>
        public BoatTarget Target;

        public BoatSim(double x, double z, double ang) { X = x; Z = z; Ang = ang; }

        /// <summary>La barca al empezar la partida: frente al muelle de Puerto Albor.</summary>
        public static BoatSim AtStart() => new BoatSim(Geography.Start.X, Geography.Start.Z, Geography.Start.Ang);

        public static double LoadOf(double kg) => Clamp(kg / LoadFullKg, 0, 1.4);

        /// <summary>Velocidad máxima con esta carga y velas, sin ráfaga ni con ella (boost 0..1).</summary>
        public static double TopSpeed(double kg, double sail, double boost) =>
            MaxSpeed * sail * (1 - LoadSpeedPenalty * Math.Min(LoadOf(kg), 1)) * (1 + GustSpeed * boost);

        /// <summary>Navegar hasta (x, z). Devuelve false si ahí no hay agua para la barca.</summary>
        public bool SetTarget(double x, double z, bool fast = false)
        {
            if (Seabed.HeightAt(x, z) > HullGround || Obstacles.Blocks(x, z, HullRadius, Obstacles.BoatDraft)) return false;
            Target = new BoatTarget(x, z, fast);
            return true;
        }

        /// <summary>Un fotograma. t es el tiempo de juego (para las olas).</summary>
        public BoatEvents Step(double dt, double t, BoatInput input, BoatContext ctx)
        {
            var ev = BoatEvents.None;
            double ax = 0, ay = 0;
            if (ctx.DiverAboard && input.Playing) { ax = Clamp(input.X, -1, 1); ay = Clamp(input.Y, -1, 1); }
            if (Target != null && (ax != 0 || ay != 0 || !ctx.DiverAboard)) Target = null;
            if (Target != null && input.Playing)
            {
                double dx = Target.X - X, dz = Target.Z - Z, dist = Hypot(dx, dz);
                if (dist < 1.6) Target = null;
                else
                {
                    double da = Math.Atan2(dx, dz) - Ang; da = Math.Atan2(Math.Sin(da), Math.Cos(da));
                    ax = Clamp(-da * 2.5, -1, 1); ay = Math.Abs(da) < 1.1 ? Clamp(dist / 6, 0.35, 1) : 0.12;
                    if (V > dist * 0.9) ay = -0.7;
                }
            }

            // ráfaga: Shift (o doble toque) mientras avanzas; se agota y se recarga
            bool want = (input.Sprint || (Target != null && Target.Fast)) && ctx.DiverAboard && input.Playing && ay > 0.2;
            if (Gust <= 0.01) Tired = true; else if (Gust > GustReenable) Tired = false;
            bool sprint = want && !Tired;
            if (sprint && !Sprinting) ev |= BoatEvents.GustStarted;
            Sprinting = sprint;
            Gust = Clamp(Gust + (sprint ? -dt / GustDrain : GustCd <= 0 ? dt / GustRecharge : 0), 0, 1);
            GustCd = sprint ? GustDelay : GustCd - dt;
            Boost = Lerp(Boost, sprint ? 1 : 0, 1 - Math.Exp(-(sprint ? 5 : 2.5) * dt));

            double load = LoadOf(ctx.CargoKg), vmax = TopSpeed(ctx.CargoKg, ctx.SailMultiplier, Boost);
            V += (ay > 0 ? ay * Accel * (1 + GustAccel * Boost) : ay * Brake) * dt;
            V *= 1 - Drag * dt;
            V = Clamp(V, ReverseMax, vmax);
            if (!ctx.DiverAboard) V *= 1 - 3 * dt;
            Ang += -ax * dt * (0.7 + 0.6 * Math.Min(1, Math.Abs(V) / 3)) * (V < -0.1 ? -1 : 1);

            double nx = X + Math.Sin(Ang) * V * dt, nz = Z + Math.Cos(Ang) * V * dt;
            double dir = V != 0 ? Math.Sign(V) : 1;
            double bowX = nx + Math.Sin(Ang) * BowLength * dir, bowZ = nz + Math.Cos(Ang) * BowLength * dir;
            // troncos y ruinas que asoman: no se entra más en ellos (pero sí se sale, si la barca ya estaba dentro)
            double cbX = X + Math.Sin(Ang) * BowLength * dir, cbZ = Z + Math.Cos(Ang) * BowLength * dir;
            bool blocked = Obstacles.Depth(bowX, bowZ, BowRadius, Obstacles.BoatDraft) > Obstacles.Depth(cbX, cbZ, BowRadius, Obstacles.BoatDraft) + 1e-9
                || Obstacles.Depth(nx, nz, HullRadius, Obstacles.BoatDraft) > Obstacles.Depth(X, Z, HullRadius, Obstacles.BoatDraft) + 1e-9;
            if (blocked || Seabed.HeightAt(bowX, bowZ) > BowGround || Seabed.HeightAt(nx, nz) > HullGround)
            {
                Target = null;
                if (Math.Abs(V) > 0.8) { Bump = 1; ev |= blocked ? BoatEvents.Struck : BoatEvents.Grounded; }
                V *= -0.25;
            }
            else if (Math.Abs(nx) > Geography.Edge - 3 || Math.Abs(nz) > Geography.Edge - 3)
            {
                V *= -0.3;
                if (Math.Abs(V) > 0.3) ev |= BoatEvents.HitEdge;
            }
            else { X = nx; Z = nz; }
            Bump = Math.Max(0, Bump - dt * 2);

            double w = Waves.Height(X, Z, t);
            double wx = Waves.Height(X + 0.6, Z, t) - Waves.Height(X - 0.6, Z, t);
            double wz = Waves.Height(X, Z + 0.6, t) - Waves.Height(X, Z - 0.6, t);
            Y = w - 0.04 - 0.13 * Math.Min(load, 1.4);
            Roll = Lerp(Roll, wx * 1.2 * Math.Cos(Ang) - wz * Math.Sin(Ang) * 1.2 + ax * Math.Min(1, Math.Abs(V) / 4) * 0.12 + Math.Sin(t * 24) * Bump * 0.05, 1 - Math.Exp(-5 * dt));
            Pitch = Lerp(Pitch, -(wz * Math.Cos(Ang) + wx * Math.Sin(Ang)) * 1.2 - V * 0.012 - Boost * 0.07, 1 - Math.Exp(-5 * dt));
            return ev;
        }

        /// <summary>Un punto del casco (coordenadas locales) en el mundo, con el cabeceo, el balanceo y el rumbo actuales.</summary>
        public (double X, double Y, double Z) HullToWorld(double lx, double ly, double lz)
        {
            // Euler XYZ (Pitch, 0, Roll) del casco: Rx · Rz; luego el rumbo (Ry) y la posición.
            double cr = Math.Cos(Roll), sr = Math.Sin(Roll), cp = Math.Cos(Pitch), sp = Math.Sin(Pitch);
            double x1 = lx * cr - ly * sr, y1 = lx * sr + ly * cr, z1 = lz;
            double y2 = y1 * cp - z1 * sp, z2 = y1 * sp + z1 * cp;
            double ca = Math.Cos(Ang), sa = Math.Sin(Ang);
            return (X + x1 * ca + z2 * sa, Y + y2, Z - x1 * sa + z2 * ca);
        }

        /// <summary>Dónde cuelga la manguera del buzo.</summary>
        public (double X, double Y, double Z) Davit => HullToWorld(DavitX, DavitY, DavitZ);

        /// <summary>Atracada en Puerto Albor (a menos de 5 m del muelle). Además, el buzo tiene que estar a bordo.</summary>
        public bool NearDock => Hypot(X - Geography.DockPoint.X, Z - Geography.DockPoint.Z) < 5;
    }

    public sealed class BoatTarget
    {
        public readonly double X, Z;
        public readonly bool Fast;
        public BoatTarget(double x, double z, bool fast) { X = x; Z = z; Fast = fast; }
    }
}
