// Pecio — los animales del archipiélago sin Unity (models.js: Serpent, Fishes, Birds; main.js: koi y
// updateCreatures). La serpiente de La Garganta patrulla la fosa y persigue al buzo que se acerca; los koi dan
// vueltas en la Laguna de los Guardianes, los bancos de peces rondan el arrecife y se apartan del buzo, y las
// gaviotas planean sobre el puerto y las islas. Todo en coordenadas del prototipo; la vista solo dibuja.
using System;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    /// <summary>Una posición con su rumbo (rotation.y de three.js) y, si hace falta, cabeceo y balanceo.</summary>
    public struct CreaturePose
    {
        public double X, Y, Z;
        /// <summary>rotation.y, rotation.x y rotation.z del prototipo (radianes).</summary>
        public double Yaw, Pitch, Roll;
    }

    /// <summary>La serpiente de La Garganta: una cadena de 30 bolas que sigue a la cabeza.</summary>
    public sealed class SerpentSim
    {
        public const int Segments = 30;
        public const double Spacing = 0.85;
        /// <summary>Persigue si el buzo está a menos de esto de la cabeza y cerca de la fosa.</summary>
        public const double ChaseRange = 11, TrenchBand = 12;
        public const double ChaseSpeed = 3.1, PatrolSpeed = 2.2;
        /// <summary>Muerde a menos de esto; después descansa unos segundos sin perseguir.</summary>
        public const double BiteRange = 1.6, BiteCooldown = 7;

        public readonly double[] X = new double[Segments], Y = new double[Segments], Z = new double[Segments];
        /// <summary>Segundos desde que empezó (fase del nado).</summary>
        public double T;
        /// <summary>Descanso tras un mordisco.</summary>
        public double Cool;
        public bool Chase;
        /// <summary>Ya avisó de esta persecución (el gruñido y el aviso salen una vez por persecución).</summary>
        public bool Warned;

        public double HeadX => X[0];
        public double HeadY => Y[0];
        public double HeadZ => Z[0];

        public SerpentSim()
        {
            double z0 = Geography.TrenchLine(0);
            for (int i = 0; i < Segments; i++) { X[i] = -i * Spacing; Y[i] = -10; Z[i] = z0; }
        }

        /// <summary>
        /// Un fotograma. «diver» es el punto que persigue (el buzo en el fondo, medio metro por encima de los pies), o
        /// null si no hay nadie abajo.
        /// </summary>
        public void Step(double dt, (double X, double Y, double Z)? diver)
        {
            T += dt; Cool = Math.Max(0, Cool - dt);
            Chase = diver.HasValue && Cool <= 0
                && Dist(diver.Value.X, diver.Value.Y, diver.Value.Z) < ChaseRange
                && Math.Abs(diver.Value.Z - Geography.TrenchLine(diver.Value.X)) < TrenchBand;

            double tx, ty, tz;
            if (Chase) (tx, ty, tz) = diver.Value;
            else
            {
                tx = 5 + 48 * Math.Sin(T * 0.06);
                ty = Cool > 0 ? -11 : -10.2 + 1.2 * Math.Sin(T * 0.5);
                tz = Geography.TrenchLine(tx) + 3 * Math.Sin(T * 0.31);
            }
            double dx = tx - X[0], dy = ty - Y[0], dz = tz - Z[0], dist = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (dist > 0.05)
            {
                double s = Math.Min(dist, (Chase ? ChaseSpeed : PatrolSpeed) * dt) / dist;
                X[0] += dx * s; Y[0] += dy * s; Z[0] += dz * s;
            }
            Y[0] = Clamp(Y[0], Seabed.HeightAt(X[0], Z[0]) + 0.9, -1.2);

            for (int i = 1; i < Segments; i++)
            {
                double ex = X[i] - X[i - 1], ey = Y[i] - Y[i - 1], ez = Z[i] - Z[i - 1], l = Math.Sqrt(ex * ex + ey * ey + ez * ez);
                if (l == 0) l = 1;
                X[i] = X[i - 1] + ex * Spacing / l; Y[i] = Y[i - 1] + ey * Spacing / l; Z[i] = Z[i - 1] + ez * Spacing / l;
                Y[i] = Math.Max(Y[i], Seabed.HeightAt(X[i], Z[i]) + 0.5);
            }
        }

        public double Dist(double x, double y, double z)
        {
            double dx = x - X[0], dy = y - Y[0], dz = z - Z[0];
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>Muerde: descansa unos segundos. Devuelve hacia dónde sale despedido el buzo (unitario en XZ).</summary>
        public (double X, double Z) Bite(double diverX, double diverZ)
        {
            Cool = BiteCooldown;
            double dx = diverX - X[0], dz = diverZ - Z[0], l = Hypot(dx, dz);
            if (l == 0) l = 1;
            return (dx / l, dz / l);
        }

        /// <summary>Dónde se dibuja la bola i (con el meneo de la cola) y su radio.</summary>
        public (double X, double Y, double Z, double R) Segment(int i)
        {
            double t = i / (double)(Segments - 1);
            double r = Lerp(0.9, 0.16, Math.Pow(t, 0.8)) * (1 + 0.08 * Math.Sin(T * 3 - i * 0.6));
            double w = T * 2.6 - i * 0.5;
            return (X[i] + Math.Sin(w) * 0.25 * t, Y[i], Z[i] + Math.Cos(w) * 0.25 * t, r);
        }

        /// <summary>La cabeza mira hacia donde va (del tercer segmento a la cabeza); Roll es el cabeceo (rotation.z).</summary>
        public CreaturePose Head
        {
            get
            {
                double fx = X[0] - X[2], fy = Y[0] - Y[2], fz = Z[0] - Z[2];
                return new CreaturePose { X = X[0], Y = Y[0], Z = Z[0], Yaw = Math.Atan2(-fz, fx), Roll = Math.Atan2(fy, Hypot(fx, fz)) * 0.6 };
            }
        }

        /// <summary>Apertura de la mandíbula (rotation.z): abierta y castañeteando cuando persigue.</summary>
        public double Jaw => Chase ? -0.35 - Math.Sin(T * 8) * 0.12 : -0.05;
    }

    /// <summary>Los dos koi que dan vueltas en la Laguna de los Guardianes.</summary>
    public static class Koi
    {
        public const int Count = 2;

        public static CreaturePose Pose(int i, double t)
        {
            double r = i > 0 ? 6.5 : 9.5, sp = i > 0 ? -0.16 : 0.12, a = t * sp + i * 2;
            var s = Geography.Koi;
            double tx = -Math.Sin(a) * sp, tz = Math.Cos(a) * sp * 0.85;
            return new CreaturePose
            {
                X = s.X + Math.Cos(a) * r,
                Y = -3.4 - i * 0.7 + Math.Sin(t * 0.4 + i) * 0.3,
                Z = s.Z + Math.Sin(a) * r * 0.85,
                Yaw = Math.Atan2(-tz, tx),
            };
        }
    }

    /// <summary>Bancos de peces de colores alrededor de unos puntos del arrecife; se apartan del buzo.</summary>
    public sealed class FishSchools
    {
        public const int PerSchool = 26;
        /// <summary>A menos de esto del buzo, el pez se aparta.</summary>
        public const double ScareRadius = 3;

        public static readonly (double X, double Z, string Color)[] Anchors =
        {
            (-2, -10, "#ff8a3d"), (-30, -26, "#ffb347"), (-42, 30, "#ff6a3d"), (44, -24, "#ffd06b"), (52, 36, "#6fd0ff"),
        };

        readonly double[] radius, speed, height, offset;
        /// <summary>Variación de color de cada pez: tono y luminosidad (offsetHSL).</summary>
        public readonly double[] HueShift, LightShift;
        public readonly CreaturePose[] Fish;

        public int Count => Fish.Length;
        public static int SchoolOf(int fish) => fish / PerSchool;

        public FishSchools(int seed = 4242)
        {
            var rnd = new ProtoRandom(seed);
            int n = PerSchool * Anchors.Length;
            radius = new double[n]; speed = new double[n]; height = new double[n]; offset = new double[n];
            HueShift = new double[n]; LightShift = new double[n]; Fish = new CreaturePose[n];
            for (int i = 0; i < n; i++)
            {
                radius[i] = rnd.Range(0.6, 2.6); speed[i] = rnd.Range(0.5, 0.9); height[i] = rnd.Range(-0.6, 0.6); offset[i] = rnd.Next() * 6.28;
                HueShift[i] = rnd.Range(-0.03, 0.03); LightShift[i] = rnd.Range(-0.08, 0.08);
            }
        }

        /// <summary>El centro de un banco en el instante t (deriva despacio y nada a 2,2 m del fondo).</summary>
        public static (double X, double Y, double Z) Center(int school, double t)
        {
            var a = Anchors[school];
            double ph = school * 2.1, x = a.X + Math.Sin(t * 0.07 + ph) * 6, z = a.Z + Math.Cos(t * 0.05 + ph) * 6;
            return (x, Math.Min(Seabed.HeightAt(x, z) + 2.2, -1.2), z);
        }

        /// <summary>Coloca todos los peces en el instante t. «scare»: el buzo en el fondo (x, z), o null.</summary>
        public void Step(double t, (double X, double Z)? scare)
        {
            for (int si = 0; si < Anchors.Length; si++)
            {
                var c = Center(si, t);
                for (int k = 0; k < PerSchool; k++)
                {
                    int i = si * PerSchool + k;
                    double a = t * speed[i] + offset[i], r = radius[i];
                    double x = c.X + Math.Cos(a) * r * 1.6, z = c.Z + Math.Sin(a) * r, y = c.Y + height[i] + Math.Sin(t * 2 + offset[i]) * 0.15;
                    if (scare.HasValue)
                    {
                        double dx = x - scare.Value.X, dz = z - scare.Value.Z, d = Hypot(dx, dz);
                        if (d < ScareRadius && d > 1e-6) { x += dx / d * (ScareRadius - d); z += dz / d * (ScareRadius - d); }
                    }
                    Fish[i] = new CreaturePose
                    {
                        X = x, Y = y, Z = z,
                        Yaw = -Math.Atan2(Math.Cos(a) * r, -Math.Sin(a) * r * 1.6),
                        Roll = Math.Sin(t * 6 + offset[i]) * 0.15,
                    };
                }
            }
        }
    }

    /// <summary>Gaviotas que planean en círculos sobre el puerto y dos islas.</summary>
    public sealed class Birds
    {
        public const int Count = 14;

        /// <summary>El puerto (world.js: PORT, la isla de Puerto Albor), el Coloso y la Isla de las Columnas.</summary>
        public static readonly (double X, double Z)[] Centers = { (10, 12), (-36, -34), (58, 44) };

        readonly (double X, double Z)[] center = new (double, double)[Count];
        readonly double[] radius = new double[Count], speed = new double[Count], phase = new double[Count], height = new double[Count];
        public readonly CreaturePose[] Bird = new CreaturePose[Count];
        /// <summary>Aleteo de cada gaviota (rotation.x del ala derecha; la izquierda, al revés).</summary>
        public readonly double[] Flap = new double[Count];

        public Birds(int seed = 777)
        {
            var rnd = new ProtoRandom(seed);
            var cs = Centers;
            for (int i = 0; i < Count; i++)
            {
                center[i] = cs[i % cs.Length];
                radius[i] = rnd.Range(5, 13); speed[i] = rnd.Range(0.25, 0.45) * (i % 2 == 1 ? 1 : -1);
                phase[i] = rnd.Next() * 6.28; height[i] = rnd.Range(3.5, 6);
            }
        }

        public void Step(double t)
        {
            for (int i = 0; i < Count; i++)
            {
                double a = t * speed[i] + phase[i];
                Bird[i] = new CreaturePose
                {
                    X = center[i].X + Math.Cos(a) * radius[i],
                    Y = height[i] + Math.Sin(t * 0.8 + phase[i]) * 0.4,
                    Z = center[i].Z + Math.Sin(a) * radius[i] * 0.8,
                    Pitch = Math.Sign(speed[i]) * 0.25,
                    Yaw = -Math.Atan2(Math.Cos(a) * speed[i], -Math.Sin(a) * speed[i]),
                };
                Flap[i] = Math.Sin(t * 7 + phase[i]) * 0.55;
            }
        }
    }
}
