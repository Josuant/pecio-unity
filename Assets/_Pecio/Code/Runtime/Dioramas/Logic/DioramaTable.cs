// Pecio — la mesa: mueve las cajas, las junta por los lados y hace correr el agua por todas a la vez.
//
// Las cajas no se pueden atravesar: la que se arrastra resbala contra las demás y, si queda más o menos enfrentada a un
// lado, se alinea con él. Al soltarla pegada a otra se unen: la pared baja en OpenTime segundos y lo de una pasa a la
// otra. Al tirar de ella se despega y la pared se cierra de golpe, con lo que haya quedado dentro de cada una.
//
// El agua es la de «aguas someras» sin el término de transporte: en cada cara entre celdas, el desnivel acelera el
// agua, y lo que pasa sale de una celda y entra en la otra, así que el total no cambia (salvo lo que se va por los
// desagües). Para dos cajas unidas, la cara de la unión es una cara más.
using System;
using System.Collections.Generic;

namespace Pecio.Dioramas.Logic
{
    public sealed class DioramaTable
    {
        public const double Gravity = 7, Friction = 0.35, MaxSpeed = 4, OpenTime = 0.9;
        /// <summary>Hasta dónde se corrige una caja mal enfrentada para que encaje, y cuánto hay que tirar para despegarla.</summary>
        public const double SnapSlide = 4.5, SnapGap = 1.6, PullOff = 1.2;
        /// <summary>Metros de agua por segundo que se bebe la arena mientras le queda sitio.</summary>
        public const double SoakRate = 0.045;
        public const double Follow = 14, StepMax = 1.0 / 60;
        /// <summary>Hasta dónde se puede llevar una caja desde el centro de la mesa.</summary>
        public const double Reach = 30;

        public readonly List<Diorama> Boxes = new List<Diorama>();
        /// <summary>La caja que se lleva en la mano (null: ninguna).</summary>
        public Diorama Held { get; private set; }

        public event Action<Diorama, Diorama> Joined, Parted;

        double grabX, grabZ; // dónde estaba la caja al cogerla

        // ------------------------------------------------------------------------------------------ mover y juntar

        public void Grab(Diorama b) { Held = b; grabX = b.TargetX; grabZ = b.TargetZ; }

        /// <summary>Lleva la caja cogida hacia (x, z): no atraviesa a las demás y se alinea al arrimarse.</summary>
        public void Drag(double x, double z)
        {
            var b = Held;
            if (b == null) return;
            x = Clamp(x, Reach); z = Clamp(z, Reach);
            if (IsLinked(b))
            {
                double dx = x - grabX, dz = z - grabZ;
                if (dx * dx + dz * dz < PullOff * PullOff) return; // un tirón flojo no la despega
                Unlink(b);
            }
            Settle(b, ref x, ref z);
            b.TargetX = x; b.TargetZ = z;
        }

        /// <summary>Suelta la caja: si está pegada a otra, quedan unidas.</summary>
        public void Release()
        {
            Held = null;
            Relink();
        }

        static bool IsLinked(Diorama b) => b.Link[0] != null || b.Link[1] != null || b.Link[2] != null || b.Link[3] != null;

        /// <summary>El hueco más cercano a (x, z) que no pisa a otra caja, encajado si queda enfrente de un lado.</summary>
        void Settle(Diorama b, ref double x, ref double z)
        {
            const double S = Diorama.Size;
            // entre varias cajas a tiro, encaja con la que menos la obliga a moverse
            double near = double.MaxValue, sx = x, sz = z;
            foreach (var o in Boxes)
            {
                if (o == b || !Beside(o, x, z, SnapGap, out double nx, out double nz, out bool fits) || !fits) continue;
                double move = (nx - x) * (nx - x) + (nz - z) * (nz - z);
                if (move < near) { near = move; sx = nx; sz = nz; }
            }
            x = sx; z = sz;
            // y de las que aún pise, se aparta
            for (int pass = 0; pass < 3; pass++)
                foreach (var o in Boxes)
                    if (o != b && Beside(o, x, z, -1e-6, out double nx, out double nz, out _)) { x = nx; z = nz; }
            // entre dos cajas puede no caber: se queda donde estaba
            foreach (var o in Boxes)
                if (o != b && Math.Abs(x - o.TargetX) < S - 1e-6 && Math.Abs(z - o.TargetZ) < S - 1e-6) { x = b.TargetX; z = b.TargetZ; return; }
        }

        /// <summary>Si (x, z) queda a menos de «gap» de la caja o, dónde quedaría pegada a ella y si encaja enfrentada.</summary>
        static bool Beside(Diorama o, double x, double z, double gap, out double nx, out double nz, out bool fits)
        {
            const double S = Diorama.Size;
            double dx = x - o.TargetX, dz = z - o.TargetZ, ax = Math.Abs(dx), az = Math.Abs(dz);
            nx = x; nz = z; fits = false;
            if (ax >= S + gap || az >= S + gap) return false;
            bool onX = ax >= az; // por qué lado se arriman
            fits = Math.Abs(onX ? dz : dx) <= SnapSlide;
            if (onX) { nx = o.TargetX + (dx < 0 ? -S : S); if (fits) nz = o.TargetZ; }
            else { nz = o.TargetZ + (dz < 0 ? -S : S); if (fits) nx = o.TargetX; }
            return true;
        }

        void Relink()
        {
            foreach (var a in Boxes)
                foreach (var b in Boxes)
                {
                    if (a == b) continue;
                    double dx = b.TargetX - a.TargetX, dz = b.TargetZ - a.TargetZ;
                    int side = Math.Abs(dz) < 1e-6 && Math.Abs(dx - Diorama.Size) < 1e-6 ? (int)Side.East
                        : Math.Abs(dx) < 1e-6 && Math.Abs(dz - Diorama.Size) < 1e-6 ? (int)Side.North : -1;
                    if (side < 0 || a.Link[side] == b) continue;
                    a.Link[side] = b; b.Link[side + 2] = a;
                    a.Open[side] = b.Open[side + 2] = 0;
                }
        }

        void Unlink(Diorama a)
        {
            for (int s = 0; s < 4; s++)
            {
                var b = a.Link[s];
                if (b == null) continue;
                bool was = a.Open[s] > 0;
                a.Link[s] = null; b.Link[(s + 2) % 4] = null;
                a.Open[s] = b.Open[(s + 2) % 4] = 0;
                if (was) Parted?.Invoke(a, b);
            }
        }

        // -------------------------------------------------------------------------------------------------- el paso

        public void Step(double dt)
        {
            while (dt > 1e-9)
            {
                double h = Math.Min(dt, StepMax);
                dt -= h;
                MoveBoxes(h);
                OpenWalls(h);
                Flow(h);
                Under(h);
            }
        }

        void MoveBoxes(double dt)
        {
            double k = 1 - Math.Exp(-Follow * dt);
            foreach (var b in Boxes)
            {
                double nx = b.X + (b.TargetX - b.X) * k, nz = b.Z + (b.TargetZ - b.Z) * k;
                if (Math.Abs(b.TargetX - nx) < 0.004) nx = b.TargetX;
                if (Math.Abs(b.TargetZ - nz) < 0.004) nz = b.TargetZ;
                double sx = (nx - b.X) / dt, sz = (nz - b.Z) / dt;
                // el agua se queda atrás cuando la caja arranca y se echa adelante cuando frena
                b.AccX = Clamp((sx - b.SpeedX) / dt, 2.2); b.AccZ = Clamp((sz - b.SpeedZ) / dt, 2.2);
                b.SpeedX = sx; b.SpeedZ = sz; b.X = nx; b.Z = nz;
            }
        }

        static double Clamp(double v, double m) => Math.Max(-m, Math.Min(m, v));

        void OpenWalls(double dt)
        {
            foreach (var a in Boxes)
                for (int s = 0; s < 2; s++) // cada unión una vez: por el este o por el norte
                {
                    var b = a.Link[s];
                    if (b == null || a.Open[s] >= 1) continue;
                    if (a.X != a.TargetX || a.Z != a.TargetZ || b.X != b.TargetX || b.Z != b.TargetZ) continue; // aún se arriman
                    bool first = a.Open[s] <= 0;
                    a.Open[s] = b.Open[s + 2] = Math.Min(1, a.Open[s] + dt / OpenTime);
                    if (first) Joined?.Invoke(a, b);
                }
        }

        void Flow(double dt)
        {
            const int N = Diorama.N;
            foreach (var b in Boxes)
            {
                for (int j = 0; j < N; j++)
                    for (int i = 0; i <= N; i++)
                    {
                        int f = j * (N + 1) + i;
                        double open = i == 0 ? b.Open[(int)Side.West] : i == N ? b.Open[(int)Side.East] : 1;
                        Face(b, i - 1, j, i, j, open, b.AccX, dt, ref b.VX[f], out b.QX[f]);
                    }
                for (int j = 0; j <= N; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int f = j * N + i;
                        double open = j == 0 ? b.Open[(int)Side.South] : j == N ? b.Open[(int)Side.North] : 1;
                        Face(b, i, j - 1, i, j, open, b.AccZ, dt, ref b.VZ[f], out b.QZ[f]);
                    }
            }
            // ninguna celda puede dar más agua de la que tiene: si no le llega, reparte lo que hay
            foreach (var b in Boxes) Limit(b, dt);
            // la cara de una unión la calculan las dos cajas y la recorta aquella de la que sale el agua: vale el menor
            foreach (var b in Boxes)
            {
                var e = b.Open[(int)Side.East] > 0 ? b.Link[(int)Side.East] : null;
                if (e != null)
                    for (int j = 0; j < N; j++)
                    {
                        int mine = j * (N + 1) + N, his = j * (N + 1);
                        double q = Math.Abs(b.QX[mine]) < Math.Abs(e.QX[his]) ? b.QX[mine] : e.QX[his];
                        b.QX[mine] = e.QX[his] = q; e.VX[his] = b.VX[mine];
                    }
                var n = b.Open[(int)Side.North] > 0 ? b.Link[(int)Side.North] : null;
                if (n != null)
                    for (int i = 0; i < N; i++)
                    {
                        int mine = N * N + i;
                        double q = Math.Abs(b.QZ[mine]) < Math.Abs(n.QZ[i]) ? b.QZ[mine] : n.QZ[i];
                        b.QZ[mine] = n.QZ[i] = q; n.VZ[i] = b.VZ[mine];
                    }
            }
            foreach (var b in Boxes)
            {
                double level = b.Cave?.Level ?? 0, down = 0;
                for (int j = 0; j < N; j++)
                    for (int i = 0; i < N; i++)
                    {
                        int c = Diorama.At(i, j);
                        if (b.Solid[c]) continue;
                        double net = b.QX[j * (N + 1) + i] - b.QX[j * (N + 1) + i + 1] + b.QZ[c] - b.QZ[c + N];
                        b.Water[c] = Math.Max(0, b.Water[c] + dt * net / Diorama.CellArea);
                        if (b.Drain[c] > 0) down += Sewer(b, c, level, dt);
                        double drink = Math.Min(Math.Min(b.Water[c], dt * SoakRate), b.Capacity[c] - b.Soaked[c]);
                        if (drink > 0) { b.Water[c] -= drink; b.Soaked[c] += drink; }
                    }
                if (b.Cave == null) continue;
                b.Cave.Volume = Math.Max(0, b.Cave.Volume + down);
                b.Cave.Street = down / dt;
            }
        }

        // ----------------------------------------------------------------------------------------------- el subsuelo

        /// <summary>
        /// Lo que traga la boca de esa celda, en m³. Con el agua de abajo cerca de la de la calle traga menos, y si la de
        /// abajo empuja desde más alto, sale por la boca (negativo).
        /// </summary>
        static double Sewer(Diorama b, int c, double level, double dt)
        {
            double f = b.Cave == null ? 1 : Clamp((b.Ground[c] + b.Water[c] - level) / 0.3, 1);
            f *= 1 - 0.85 * b.Plant[c]; // las raíces atascan la boca
            double v = Math.Min(b.Water[c], f * dt * b.Drain[c]);
            b.Water[c] -= v;
            return v * Diorama.CellArea;
        }

        void Under(double dt)
        {
            foreach (var b in Boxes) if (b.Cave != null) Array.Clear(b.Cave.Out, 0, 4);
            foreach (var a in Boxes)
                for (int s = 0; s < 2; s++)
                {
                    var b = a.Link[s];
                    if (b == null || a.Open[s] <= 0 || a.Cave == null && b.Cave == null) continue;
                    // por debajo del suelo de la galería, la altura del agua no cuenta: cae
                    double fall = Math.Max(Head(a, s), Cave.Mouth) - Math.Max(Head(b, s + 2), Cave.Mouth);
                    double v = Math.Abs(fall) * Cave.Rate * a.Open[s] * dt;
                    v = fall > 0 ? Pour(a, s, b, s + 2, v) : -Pour(b, s + 2, a, s, v);
                    if (a.Cave != null) a.Cave.Out[s] = v / dt;
                    if (b.Cave != null) b.Cave.Out[s + 2] = -v / dt;
                }
            foreach (var b in Boxes) if (b.Cave?.WickFrom != null) Wick(b, dt);
        }

        /// <summary>La altura del agua que da a la galería de ese lado: la del subsuelo o, en el mar, la de la orilla.</summary>
        static double Head(Diorama d, int side)
        {
            if (d.Cave != null) return d.Cave.Level;
            double h = 0; int n = 0;
            for (int k = 0; k < Diorama.N; k++)
            {
                int c = Edge(side, k);
                if (d.Water[c] <= Diorama.Dry) continue;
                h += d.Ground[c] + d.Water[c]; n++;
            }
            return n > 0 ? h / n : Cave.Mouth;
        }

        static int Edge(int side, int k) => side == 0 ? Diorama.At(Diorama.N - 1, k) : side == 1 ? Diorama.At(k, Diorama.N - 1) : side == 2 ? Diorama.At(0, k) : Diorama.At(k, 0);

        /// <summary>Pasa hasta v m³ de una caja a otra por la galería y devuelve los que han pasado de verdad.</summary>
        static double Pour(Diorama from, int side, Diorama to, int other, double v)
        {
            if (from.Cave != null)
            {
                v = Math.Min(v, Math.Max(0, from.Cave.Volume - from.Cave.VolumeAt(Cave.Mouth)));
                from.Cave.Volume -= v;
            }
            else
            {
                double have = 0;
                for (int k = 0; k < Diorama.N; k++) have += from.Water[Edge(side, k)];
                have *= Diorama.CellArea;
                if (have <= 0) return 0;
                v = Math.Min(v, have * 0.2);
                for (int k = 0; k < Diorama.N; k++) from.Water[Edge(side, k)] *= 1 - v / have;
            }
            if (to.Cave != null) { to.Cave.Volume += v; return v; }
            int free = 0;
            for (int k = 0; k < Diorama.N; k++) if (!to.Solid[Edge(other, k)]) free++;
            for (int k = 0; k < Diorama.N; k++) if (!to.Solid[Edge(other, k)]) to.Water[Edge(other, k)] += v / (free * Diorama.CellArea);
            return v;
        }

        /// <summary>La arena se moja desde abajo con el agua de la caverna.</summary>
        static void Wick(Diorama b, double dt)
        {
            var cave = b.Cave;
            double level = cave.Level, want = 0;
            double Thirst(int c) => level < cave.WickFrom[c] ? 0 : Math.Max(0, Math.Min(dt * Cave.WickRate, b.Capacity[c] * Cave.WickMax - b.Soaked[c]));
            for (int c = 0; c < b.Soaked.Length; c++) want += Thirst(c);
            want *= Diorama.CellArea;
            if (want <= 0) return;
            double k = Math.Min(1, cave.Volume / want);
            for (int c = 0; c < b.Soaked.Length; c++) b.Soaked[c] += k * Thirst(c);
            cave.Volume = Math.Max(0, cave.Volume - k * want);
            cave.Given += k * want;
        }

        /// <summary>La cara entre la celda (i0, j0) y la (i1, j1): el desnivel la acelera y de ahí sale el caudal.</summary>
        static void Face(Diorama box, int i0, int j0, int i1, int j1, double open, double acc, double dt, ref double v, out double q)
        {
            q = 0;
            if (open <= 0 || !box.Neighbour(i0, j0, out var a, out int ca) || !box.Neighbour(i1, j1, out var b, out int cb)
                || a.Solid[ca] || b.Solid[cb]) { v = 0; return; }
            double wa = a.Water[ca], wb = b.Water[cb];
            if (wa <= Diorama.Dry && wb <= Diorama.Dry) { v = 0; return; }
            double ha = a.Ground[ca] + wa, hb = b.Ground[cb] + wb;
            v += (Gravity * (ha - hb) / Diorama.Cell - acc) * dt;
            v = Clamp(v * (1 - Friction * dt), MaxSpeed);
            // por la cara pasa la lámina que asoma por encima del escalón; a un suelo seco más alto, nada
            double thick = (v > 0 ? ha : hb) - Math.Max(a.Ground[ca], b.Ground[cb]);
            if (thick <= 0) { v = 0; return; }
            q = v * thick * Diorama.Cell * open;
        }

        static void Limit(Diorama b, double dt)
        {
            const int N = Diorama.N;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int w = j * (N + 1) + i, e = w + 1, s = j * N + i, n = s + N;
                    double outflow = Math.Max(0, -b.QX[w]) + Math.Max(0, b.QX[e]) + Math.Max(0, -b.QZ[s]) + Math.Max(0, b.QZ[n]);
                    double have = b.Water[s] * Diorama.CellArea;
                    if (outflow <= 0 || outflow * dt <= have) continue;
                    double k = have / (outflow * dt);
                    if (b.QX[w] < 0) b.QX[w] *= k;
                    if (b.QX[e] > 0) b.QX[e] *= k;
                    if (b.QZ[s] < 0) b.QZ[s] *= k;
                    if (b.QZ[n] > 0) b.QZ[n] *= k;
                }
        }
    }
}
