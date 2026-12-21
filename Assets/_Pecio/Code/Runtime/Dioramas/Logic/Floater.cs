// Pecio — algo que flota (la barca): lo lleva la corriente, sube y baja con el agua, vara donde no hay fondo bastante y,
// si dos cajas están unidas, puede pasar de una a otra.
using System;

namespace Pecio.Dioramas.Logic
{
    public sealed class Floater
    {
        public const double Draft = 0.28, Radius = 0.62, Drag = 1.4;

        public Diorama Box;
        public double X, Z, Y, Heading, VX, VZ;
        public bool Aground { get; private set; }

        public Floater(Diorama box, double x, double z, double heading) { Box = box; X = x; Z = z; Heading = heading; Y = Surface(); }

        double Surface() { int c = Diorama.At(Diorama.Index(X), Diorama.Index(Z)); return Box.Ground[c] + Math.Max(Box.Water[c], Draft * 0.6); }

        /// <summary>¿Hay agua bastante para la barca ahí? Mira también al otro lado de una pared abierta del todo.</summary>
        static bool Clear(Diorama box, double x, double z)
        {
            int i = (int)Math.Floor((x + Diorama.Half) / Diorama.Cell), j = (int)Math.Floor((z + Diorama.Half) / Diorama.Cell);
            const int N = Diorama.N;
            if (i < 0 || i >= N)
            {
                int s = (int)(i < 0 ? Side.West : Side.East);
                if (box.Open[s] < 1) return false;
                box = box.Link[s]; i = (i + N) % N;
            }
            if (j < 0 || j >= N)
            {
                int s = (int)(j < 0 ? Side.South : Side.North);
                if (box.Open[s] < 1) return false;
                box = box.Link[s]; j = (j + N) % N;
            }
            int c = Diorama.At(i, j);
            return !box.Solid[c] && box.Water[c] > Draft;
        }

        /// <summary>Cuántos puntos del contorno de la barca tocan algo: con 0, cabe.</summary>
        static int Blocked(Diorama box, double x, double z)
        {
            int n = 0;
            for (int k = 0; k < 8; k++)
                if (!Clear(box, x + Math.Cos(k * Math.PI / 4) * Radius, z + Math.Sin(k * Math.PI / 4) * Radius)) n++;
            return n;
        }

        public void Step(double dt)
        {
            int i = Diorama.Index(X), j = Diorama.Index(Z);
            Box.Flow(i, j, out double fx, out double fz);
            Aground = Box.Water[Diorama.At(i, j)] <= Draft;
            double k = 1 - Math.Exp(-Drag * dt);
            if (Aground) VX = VZ = 0;
            else { VX += (fx - VX) * k; VZ += (fz - VZ) * k; }
            // pasa si no toca más de lo que ya tocaba (pegada a algo, puede salir pero no meterse más); si no, resbala
            int now = Blocked(Box, X, Z);
            double nx = X + VX * dt, nz = Z + VZ * dt;
            if (Blocked(Box, nx, nz) <= now) { X = nx; Z = nz; }
            else if (Blocked(Box, nx, Z) <= now) { X = nx; VZ *= -0.2; }
            else if (Blocked(Box, X, nz) <= now) { Z = nz; VX *= -0.2; }
            else { VX *= -0.2; VZ *= -0.2; }
            double sp = Math.Sqrt(VX * VX + VZ * VZ);
            if (sp > 0.15)
            {
                double want = Math.Atan2(VX, VZ), d = Math.Atan2(Math.Sin(want - Heading), Math.Cos(want - Heading));
                Heading += d * (1 - Math.Exp(-0.8 * Math.Min(sp, 2) * dt));
            }
            Cross();
            Y += (Surface() - Y) * (1 - Math.Exp(-9 * dt));
        }

        void Cross()
        {
            if (Math.Abs(X) > Diorama.Half)
            {
                int s = (int)(X > 0 ? Side.East : Side.West);
                if (Box.Open[s] >= 1) { Box = Box.Link[s]; X -= Math.Sign(X) * Diorama.Size; }
            }
            if (Math.Abs(Z) > Diorama.Half)
            {
                int s = (int)(Z > 0 ? Side.North : Side.South);
                if (Box.Open[s] >= 1) { Box = Box.Link[s]; Z -= Math.Sign(Z) * Diorama.Size; }
            }
            // con la pared cerrada, entera dentro (también al separar las cajas, si estaba a caballo)
            const double m = Diorama.Half - Radius;
            if (Box.Open[(int)Side.East] < 1) X = Math.Min(X, m);
            if (Box.Open[(int)Side.West] < 1) X = Math.Max(X, -m);
            if (Box.Open[(int)Side.North] < 1) Z = Math.Min(Z, m);
            if (Box.Open[(int)Side.South] < 1) Z = Math.Max(Z, -m);
        }
    }
}
