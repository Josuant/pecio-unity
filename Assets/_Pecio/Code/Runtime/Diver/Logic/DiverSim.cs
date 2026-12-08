// Pecio — el buzo sin Unity (main.js: diveToggle, updateDiver, forcedAscent y el destino de clickMove).
// Bajar desde el pescante, caminar por el fondo atado a la manguera, gastar aire (más cuanto más hondo),
// avisar cuando queda poco y subir: a mano o a la fuerza, perdiendo lo último que cogió.
// La vista (manguera, burbujas, piernas, anillo y flecha) lee este estado; aquí no hay nada de eso.
using System;
using System.Collections.Generic;
using Pecio.Boat.Logic;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Diver.Logic
{
    public enum DiverState { Boat, Down, Dive, Up }

    /// <summary>Por qué sube: porque el jugador quiso o porque se quedó sin aire.</summary>
    public enum AscentReason { Up, Air }

    public enum DiveToggleResult
    {
        /// <summary>Bajando o subiendo: el botón no hace nada.</summary>
        None,
        Started,
        /// <summary>«Frena para echar el ancla.»</summary>
        TooFast,
        /// <summary>«Aquí hay muy poco fondo para bucear.»</summary>
        TooShallow,
        /// <summary>Estaba en el fondo y empieza a subir.</summary>
        Ascending,
    }

    [Flags]
    public enum DiverEvents
    {
        None = 0,
        /// <summary>Toca el fondo y empieza la inmersión.</summary>
        Landed = 1,
        /// <summary>Vuelve a bordo (fin de la inmersión). El aire se rellena.</summary>
        Surfaced = 2,
        /// <summary>Se acaba el aire: «la tripulación te iza a bordo». LostOnAscent dice qué se perdió; el juego lo quita del maletín.</summary>
        OutOfAir = 4,
        /// <summary>Queda menos del 30 % de aire (una vez por inmersión).</summary>
        LowAirWarning = 8,
        /// <summary>Pitido de alarma (1,2 por segundo) con menos del 25 %.</summary>
        AirAlarm = 16,
        /// <summary>Llega al tesoro que tocó en la pantalla: ReachedItem dice cuál (desenterrarlo o cogerlo es del juego).</summary>
        ReachedItem = 32,
    }

    public struct DiverInput
    {
        /// <summary>Stick o WASD en pantalla: X derecha, Y arriba (hacia donde mira la cámara).</summary>
        public double X, Y;
        public bool Playing;
    }

    public sealed class DiverTarget
    {
        public readonly double X, Z;
        /// <summary>Tesoro que se va a coger al llegar (o null si es solo un punto del fondo).</summary>
        public readonly object Item;
        /// <summary>Tiempo que le queda para llegar antes de rendirse.</summary>
        public double TimeLeft;
        public DiverTarget(double x, double z, object item, double timeLeft) { X = x; Z = z; Item = item; TimeLeft = timeLeft; }
    }

    public sealed class DiverSim
    {
        public const double WalkSpeed = 2.3, LoadSpeedPenalty = 0.25, LoadFullKg = 14;
        public const double DescentSpeed = 3.2, AscentSpeed = 3.6;
        /// <summary>Profundidad mínima para bajar y velocidad máxima de la barca para echar el ancla.</summary>
        public const double MinDiveDepth = 1.4, MaxAnchorSpeed = 1.0;
        /// <summary>El aire baja 1 por segundo, más 1 por cada 14 m de profundidad.</summary>
        public const double AirDepthScale = 14;
        public const double LowAirWarning = 0.3, AirAlarm = 0.25;
        /// <summary>No camina por donde el fondo está por encima de esto (orillas).</summary>
        public const double WalkableBelow = -0.75;
        /// <summary>Lo que ocupa el buzo al chocar con troncos y ruinas (Obstacles).</summary>
        public const double BodyRadius = 0.3;
        /// <summary>Radio para recoger lo que tiene delante y para el destino de un tesoro.</summary>
        public const double PickupRadius = 1.5, TargetItemRadius = 0.9, TargetPointRadius = 0.25;

        public DiverState State = DiverState.Boat;
        public double X, Y, Z;
        /// <summary>Aire máximo de esta inmersión (mejora de la bomba: 45, 70, 100 s).</summary>
        public double AirMax = 45;
        public double Air = 45;
        /// <summary>Fase del paso (piernas y balanceo).</summary>
        public double Walk;
        /// <summary>Hacia dónde mira (rotación Y del modelo).</summary>
        public double Yaw;
        public bool Warned;
        public AscentReason Why = AscentReason.Up;
        public DiverTarget Target;
        /// <summary>Empujón de un mordisco (lo pone la criatura; se gasta solo mientras Bite > 0).</summary>
        public double Bite, Vx, Vz;
        /// <summary>Tesoro al que llegó en el último Step (con DiverEvents.ReachedItem).</summary>
        public object ReachedItem;
        /// <summary>Lo que se le cayó al subir sin aire en el último Step (con DiverEvents.OutOfAir), o null.</summary>
        public object LostOnAscent;

        /// <summary>Lo que ha cogido en esta inmersión, en orden (D.last). Sin aire, se pierde el último.</summary>
        public readonly List<object> PickedThisDive = new List<object>();

        public bool InWater => State != DiverState.Boat;

        /// <summary>Espacio: bajar desde la barca o, si ya está en el fondo, subir.</summary>
        public DiveToggleResult Toggle(BoatSim boat, double airMax)
        {
            if (State == DiverState.Boat)
            {
                double depth = Seabed.DepthAt(boat.X, boat.Z);
                if (Math.Abs(boat.V) > MaxAnchorSpeed) return DiveToggleResult.TooFast;
                if (depth < MinDiveDepth) return DiveToggleResult.TooShallow;
                var dv = boat.Davit;
                Warned = false; State = DiverState.Down; X = dv.X; Y = dv.Y; Z = dv.Z;
                AirMax = airMax; Air = airMax; PickedThisDive.Clear(); Why = AscentReason.Up; Target = null;
                return DiveToggleResult.Started;
            }
            if (State == DiverState.Dive) { State = DiverState.Up; return DiveToggleResult.Ascending; }
            return DiveToggleResult.None;
        }

        /// <summary>Subida forzada (sin aire). Devuelve lo último que cogió, que se pierde, o null.</summary>
        public object ForcedAscent()
        {
            if (State != DiverState.Dive && State != DiverState.Down) return null;
            State = DiverState.Up; Why = AscentReason.Air;
            if (PickedThisDive.Count == 0) return null;
            var lost = PickedThisDive[PickedThisDive.Count - 1];
            PickedThisDive.RemoveAt(PickedThisDive.Count - 1);
            return lost;
        }

        /// <summary>
        /// Ir hasta (x, z), opcionalmente a por un tesoro. Si la manguera no llega, va hasta donde llega y sin el tesoro:
        /// devuelve false («La manguera no llega tan lejos»).
        /// </summary>
        public bool SetTarget(double x, double z, object item, BoatSim boat, double hoseLength)
        {
            var dv = boat.Davit;
            double dd = Hypot(x - dv.X, z - dv.Z);
            bool reaches = dd <= hoseLength;
            if (!reaches) { x = dv.X + (x - dv.X) / dd * hoseLength; z = dv.Z + (z - dv.Z) / dd * hoseLength; item = null; }
            Target = new DiverTarget(x, z, item, Hypot(x - X, z - Z) / 1.6 + 1.5);
            return reaches;
        }

        /// <summary>
        /// Un fotograma, después de mover la barca. camAzimuth orienta el stick con la cámara; t es el tiempo de juego
        /// (para el ritmo de la alarma). El juego decide qué hacer con OutOfAir: llamar a ForcedAscent ya lo hace Step.
        /// </summary>
        public DiverEvents Step(double dt, double t, DiverInput input, double camAzimuth, BoatSim boat, double hoseLength, double cargoKg)
        {
            var ev = DiverEvents.None;
            ReachedItem = null; LostOnAscent = null;
            var dv = boat.Davit;

            if (State == DiverState.Down)
            {
                Y -= DescentSpeed * dt;
                double fl = Seabed.HeightAt(X, Z) + 0.02;
                if (Y <= fl) { Y = fl; State = DiverState.Dive; ev |= DiverEvents.Landed; }
            }
            else if (State == DiverState.Dive)
            {
                Air -= dt * (1 + Math.Max(0, -Y) / AirDepthScale);
                double ix = 0, iy = 0;
                if (input.Playing) { ix = Clamp(input.X, -1, 1); iy = Clamp(input.Y, -1, 1); }
                // camBasis: f = hacia donde mira la cámara en el suelo, r = su derecha
                double fx = -Math.Sin(camAzimuth), fz = -Math.Cos(camAzimuth), rx = -fz, rz = fx;
                double sp = WalkSpeed * (1 - LoadSpeedPenalty * Clamp(cargoKg / LoadFullKg, 0, 1));
                double mx = (fx * iy + rx * ix) * sp, mz = (fz * iy + rz * ix) * sp;
                if (Target != null && (ix != 0 || iy != 0)) Target = null;
                if (Target != null)
                {
                    double gx = Target.X - X, gz = Target.Z - Z, gd = Hypot(gx, gz);
                    Target.TimeLeft -= dt;
                    if (gd < (Target.Item != null ? TargetItemRadius : TargetPointRadius) || Target.TimeLeft <= 0)
                    {
                        var it = Target.Item; Target = null;
                        if (it != null) { ReachedItem = it; ev |= DiverEvents.ReachedItem; }
                    }
                    else { mx = gx / gd * sp; mz = gz / gd * sp; }
                }
                if (Bite > 0) { mx += Vx; mz += Vz; Vx *= 1 - 3 * dt; Vz *= 1 - 3 * dt; }

                double nx = X + mx * dt, nz = Z + mz * dt;
                double d = Hypot(nx - dv.X, nz - dv.Z);
                if (d > hoseLength) { nx = dv.X + (nx - dv.X) / d * hoseLength; nz = dv.Z + (nz - dv.Z) / d * hoseLength; }
                Obstacles.PushOut(ref nx, ref nz, BodyRadius); // troncos y ruinas: resbala alrededor
                if (Seabed.HeightAt(nx, nz) < WalkableBelow) { X = nx; Z = nz; }
                bool moving = Hypot(mx, mz) > 0.1;
                Walk += moving ? dt * 9 : 0;
                Y = Lerp(Y, Seabed.HeightAt(X, Z) + 0.02 + Math.Abs(Math.Sin(Walk)) * 0.06, 1 - Math.Exp(-10 * dt));
                if (moving) Yaw = Lerp(Yaw, Math.Atan2(mx, mz), 0.2);

                if (Air <= 0) { LostOnAscent = ForcedAscent(); ev |= DiverEvents.OutOfAir; }
                if (Air < AirMax * AirAlarm && Math.Floor(t * 1.2) != Math.Floor((t - dt) * 1.2)) ev |= DiverEvents.AirAlarm;
                if (Air < AirMax * LowAirWarning && !Warned) { Warned = true; ev |= DiverEvents.LowAirWarning; }
            }
            else if (State == DiverState.Up)
            {
                X = Lerp(X, dv.X, 1 - Math.Exp(-2 * dt)); Z = Lerp(Z, dv.Z, 1 - Math.Exp(-2 * dt)); Y += AscentSpeed * dt;
                if (Y >= dv.Y - 0.2) { State = DiverState.Boat; Air = AirMax; ev |= DiverEvents.Surfaced; }
            }
            return ev;
        }

        /// <summary>Fracción de aire que queda (0..1), para la barra del HUD.</summary>
        public double AirFraction => AirMax > 0 ? Clamp(Air / AirMax, 0, 1) : 0;
    }
}
