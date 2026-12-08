// Pecio — las geometrías de three.js que usa el prototipo para el decorado (BoxGeometry, CylinderGeometry, ConeGeometry,
// SphereGeometry, CapsuleGeometry, TorusGeometry, PlaneGeometry, DodecahedronGeometry, IcosahedronGeometry) y sus
// utilidades de world.js (T, merge, jitter, white). Mismos vértices, normales y orden de caras que three, en las
// coordenadas del prototipo (mano derecha, caras delanteras en sentido antihorario). Sin Unity: la vista convierte.
using System;
using System.Collections.Generic;

namespace Pecio.World.Logic
{
    public struct V3
    {
        public double X, Y, Z;
        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, double k) => new V3(a.X * k, a.Y * k, a.Z * k);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public V3 Normalized { get { double l = Length; return l > 0 ? this * (1 / l) : this; } }
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static double Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static V3 Lerp(V3 a, V3 b, double t) => a + (b - a) * t;
        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }

    /// <summary>Una transformación afín (Matrix4 de three sin proyección): M · p + T.</summary>
    public struct Mat
    {
        public double M00, M01, M02, M10, M11, M12, M20, M21, M22;
        public V3 T;

        public static readonly Mat Identity = new Mat { M00 = 1, M11 = 1, M22 = 1 };

        /// <summary>world.js: T(x, y, z, rx, ry, rz, s): posición, giro de Euler XYZ y escala (un número o por eje).</summary>
        public static Mat Compose(double x, double y, double z, double rx = 0, double ry = 0, double rz = 0, double sx = 1, double sy = double.NaN, double sz = double.NaN)
        {
            if (double.IsNaN(sy)) sy = sx;
            if (double.IsNaN(sz)) sz = sx;
            // Matrix4.makeRotationFromEuler, orden XYZ
            double a = Math.Cos(rx), b = Math.Sin(rx), c = Math.Cos(ry), d = Math.Sin(ry), e = Math.Cos(rz), f = Math.Sin(rz);
            double ae = a * e, af = a * f, be = b * e, bf = b * f;
            var m = new Mat
            {
                M00 = c * e, M01 = -c * f, M02 = d,
                M10 = af + be * d, M11 = ae - bf * d, M12 = -b * c,
                M20 = bf - ae * d, M21 = be + af * d, M22 = a * c,
                T = new V3(x, y, z),
            };
            m.M00 *= sx; m.M10 *= sx; m.M20 *= sx;
            m.M01 *= sy; m.M11 *= sy; m.M21 *= sy;
            m.M02 *= sz; m.M12 *= sz; m.M22 *= sz;
            return m;
        }

        public V3 Point(V3 p) => new V3(M00 * p.X + M01 * p.Y + M02 * p.Z + T.X, M10 * p.X + M11 * p.Y + M12 * p.Z + T.Y, M20 * p.X + M21 * p.Y + M22 * p.Z + T.Z);
        public V3 Vector(V3 p) => new V3(M00 * p.X + M01 * p.Y + M02 * p.Z, M10 * p.X + M11 * p.Y + M12 * p.Z, M20 * p.X + M21 * p.Y + M22 * p.Z);

        /// <summary>La normal transformada: inversa traspuesta de la parte 3 × 3, normalizada (Matrix3.getNormalMatrix).</summary>
        public V3 Normal(V3 n)
        {
            // matriz de cofactores = det · inversa traspuesta (se normaliza después; con det < 0, el signo se corrige)
            double c00 = M11 * M22 - M12 * M21, c01 = M12 * M20 - M10 * M22, c02 = M10 * M21 - M11 * M20;
            double c10 = M02 * M21 - M01 * M22, c11 = M00 * M22 - M02 * M20, c12 = M01 * M20 - M00 * M21;
            double c20 = M01 * M12 - M02 * M11, c21 = M02 * M10 - M00 * M12, c22 = M00 * M11 - M01 * M10;
            double det = M00 * c00 + M01 * c01 + M02 * c02;
            var r = new V3(c00 * n.X + c01 * n.Y + c02 * n.Z, c10 * n.X + c11 * n.Y + c12 * n.Z, c20 * n.X + c21 * n.Y + c22 * n.Z);
            return (det < 0 ? r * -1 : r).Normalized;
        }

        /// <summary>a · b: primero b, luego a.</summary>
        public static Mat operator *(Mat a, Mat b) => new Mat
        {
            M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20, M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21, M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
            M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20, M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21, M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
            M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20, M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21, M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22,
            T = a.Point(b.T),
        };
    }

    /// <summary>Una BufferGeometry: posiciones, normales, colores opcionales (white) e índices opcionales.</summary>
    public sealed class Geo
    {
        public readonly List<V3> P = new List<V3>(), N = new List<V3>();
        public List<V3> C;
        public List<int> I;

        public int Count => P.Count;

        public Geo Clone()
        {
            var g = new Geo();
            g.P.AddRange(P); g.N.AddRange(N);
            if (C != null) g.C = new List<V3>(C);
            if (I != null) g.I = new List<int>(I);
            return g;
        }

        public Geo Apply(Mat m)
        {
            for (int i = 0; i < P.Count; i++) { P[i] = m.Point(P[i]); N[i] = m.Normal(N[i]); }
            return this;
        }

        public Geo Translate(double x, double y, double z) => Apply(Mat.Compose(x, y, z));
        public Geo Scale(double x, double y, double z) => Apply(Mat.Compose(0, 0, 0, 0, 0, 0, x, y, z));
        public Geo RotateX(double a) => Apply(Mat.Compose(0, 0, 0, a));
        public Geo RotateZ(double a) => Apply(Mat.Compose(0, 0, 0, 0, 0, a));

        /// <summary>world.js: white: todos los vértices blancos (el color de la pieza los tiñe).</summary>
        public Geo White()
        {
            C = new List<V3>(P.Count);
            for (int i = 0; i < P.Count; i++) C.Add(new V3(1, 1, 1));
            return this;
        }

        /// <summary>toNonIndexed: cada triángulo con sus tres vértices.</summary>
        public Geo NonIndexed()
        {
            if (I == null) return Clone();
            var g = new Geo();
            if (C != null) g.C = new List<V3>(I.Count);
            foreach (int k in I)
            {
                g.P.Add(P[k]); g.N.Add(N[k]);
                g.C?.Add(C[k]);
            }
            return g;
        }

        /// <summary>computeVertexNormals: con índices, la suma de las caras de alrededor; sin ellos, la de su cara.</summary>
        public Geo ComputeNormals()
        {
            if (I != null)
            {
                for (int i = 0; i < N.Count; i++) N[i] = default;
                for (int t = 0; t < I.Count; t += 3)
                {
                    int a = I[t], b = I[t + 1], c = I[t + 2];
                    var n = V3.Cross(P[c] - P[b], P[a] - P[b]);
                    N[a] += n; N[b] += n; N[c] += n;
                }
            }
            else
                for (int t = 0; t + 2 < P.Count; t += 3)
                {
                    var n = V3.Cross(P[t + 2] - P[t + 1], P[t] - P[t + 1]);
                    N[t] = n; N[t + 1] = n; N[t + 2] = n;
                }
            for (int i = 0; i < N.Count; i++) N[i] = N[i].Normalized;
            return this;
        }

        /// <summary>world.js: jitter: abolla la forma con ruido (cada vértice se aleja o acerca al centro) y rehace las normales.</summary>
        public Geo Jitter(double amt, double freq = 2.2, double seed = 0)
        {
            for (int i = 0; i < P.Count; i++)
            {
                var p = P[i];
                double n = Geography.VNoise(p.X * freq + seed + p.Z * 1.7, p.Y * freq - p.Z * freq + seed * 0.3) - 0.5;
                P[i] = p * (1 + n * amt);
            }
            return ComputeNormals();
        }
    }

    /// <summary>Las geometrías de three.js.</summary>
    public static class Shapes
    {
        public static Geo Box(double w, double h, double d)
        {
            var g = new Geo();
            void Face(V3 n, V3 u, V3 v, double du, double dv, double dn)
            {
                V3 Q(double s, double t) => n * (dn / 2) + u * (s * du) + v * (t * dv);
                V3 p00 = Q(-0.5, -0.5), p10 = Q(0.5, -0.5), p11 = Q(0.5, 0.5), p01 = Q(-0.5, 0.5);
                foreach (var p in new[] { p00, p10, p11, p00, p11, p01 }) { g.P.Add(p); g.N.Add(n); }
            }
            Face(new V3(1, 0, 0), new V3(0, 0, -1), new V3(0, 1, 0), d, h, w);
            Face(new V3(-1, 0, 0), new V3(0, 0, 1), new V3(0, 1, 0), d, h, w);
            Face(new V3(0, 1, 0), new V3(1, 0, 0), new V3(0, 0, -1), w, d, h);
            Face(new V3(0, -1, 0), new V3(1, 0, 0), new V3(0, 0, 1), w, d, h);
            Face(new V3(0, 0, 1), new V3(1, 0, 0), new V3(0, 1, 0), w, h, d);
            Face(new V3(0, 0, -1), new V3(-1, 0, 0), new V3(0, 1, 0), w, h, d);
            return g;
        }

        public static Geo Cylinder(double rTop, double rBottom, double height, int radial = 32, int heightSeg = 1, bool open = false,
            double thetaStart = 0, double thetaLength = Math.PI * 2)
        {
            var g = new Geo { I = new List<int>() };
            double half = height / 2, slope = (rBottom - rTop) / height;
            var rows = new int[heightSeg + 1, radial + 1];
            for (int y = 0; y <= heightSeg; y++)
            {
                double v = (double)y / heightSeg, r = v * (rBottom - rTop) + rTop;
                for (int x = 0; x <= radial; x++)
                {
                    double th = (double)x / radial * thetaLength + thetaStart, s = Math.Sin(th), c = Math.Cos(th);
                    rows[y, x] = g.P.Count;
                    g.P.Add(new V3(r * s, -v * height + half, r * c));
                    g.N.Add(new V3(s, slope, c).Normalized);
                }
            }
            for (int x = 0; x < radial; x++)
                for (int y = 0; y < heightSeg; y++)
                {
                    int a = rows[y, x], b = rows[y + 1, x], c = rows[y + 1, x + 1], d = rows[y, x + 1];
                    if (rTop > 0 || y != 0) { g.I.Add(a); g.I.Add(b); g.I.Add(d); }
                    if (rBottom > 0 || y != heightSeg - 1) { g.I.Add(b); g.I.Add(c); g.I.Add(d); }
                }
            if (!open)
            {
                if (rTop > 0) Cap(true);
                if (rBottom > 0) Cap(false);
            }
            return g;

            void Cap(bool top)
            {
                double r = top ? rTop : rBottom, sign = top ? 1 : -1;
                int centerStart = g.P.Count;
                for (int x = 1; x <= radial; x++) { g.P.Add(new V3(0, half * sign, 0)); g.N.Add(new V3(0, sign, 0)); }
                int centerEnd = g.P.Count;
                for (int x = 0; x <= radial; x++)
                {
                    double th = (double)x / radial * thetaLength + thetaStart;
                    g.P.Add(new V3(r * Math.Sin(th), half * sign, r * Math.Cos(th)));
                    g.N.Add(new V3(0, sign, 0));
                }
                for (int x = 0; x < radial; x++)
                {
                    int c = centerStart + x, i = centerEnd + x;
                    if (top) { g.I.Add(i); g.I.Add(i + 1); g.I.Add(c); }
                    else { g.I.Add(i + 1); g.I.Add(i); g.I.Add(c); }
                }
            }
        }

        public static Geo Cone(double r, double height, int radial = 32, int heightSeg = 1, bool open = false) =>
            Cylinder(0, r, height, radial, heightSeg, open);

        public static Geo Sphere(double radius, int wSeg = 32, int hSeg = 16, double phiStart = 0, double phiLength = Math.PI * 2,
            double thetaStart = 0, double thetaLength = Math.PI)
        {
            wSeg = Math.Max(3, wSeg); hSeg = Math.Max(2, hSeg);
            double thetaEnd = Math.Min(thetaStart + thetaLength, Math.PI);
            var g = new Geo { I = new List<int>() };
            var grid = new int[hSeg + 1, wSeg + 1];
            for (int iy = 0; iy <= hSeg; iy++)
            {
                double v = (double)iy / hSeg;
                for (int ix = 0; ix <= wSeg; ix++)
                {
                    double u = (double)ix / wSeg;
                    var p = new V3(-radius * Math.Cos(phiStart + u * phiLength) * Math.Sin(thetaStart + v * thetaLength),
                        radius * Math.Cos(thetaStart + v * thetaLength),
                        radius * Math.Sin(phiStart + u * phiLength) * Math.Sin(thetaStart + v * thetaLength));
                    grid[iy, ix] = g.P.Count;
                    g.P.Add(p); g.N.Add(p.Normalized);
                }
            }
            for (int iy = 0; iy < hSeg; iy++)
                for (int ix = 0; ix < wSeg; ix++)
                {
                    int a = grid[iy, ix + 1], b = grid[iy, ix], c = grid[iy + 1, ix], d = grid[iy + 1, ix + 1];
                    if (iy != 0 || thetaStart > 0) { g.I.Add(a); g.I.Add(b); g.I.Add(d); }
                    if (iy != hSeg - 1 || thetaEnd < Math.PI) { g.I.Add(b); g.I.Add(c); g.I.Add(d); }
                }
            return g;
        }

        /// <summary>CapsuleGeometry (LatheGeometry de dos medios arcos unidos por un tramo recto), eje vertical.</summary>
        public static Geo Capsule(double radius, double length, int capSeg = 4, int radialSeg = 8)
        {
            var pts = new List<(double X, double Y, V3 N)>();
            int div = capSeg * 2;
            for (int i = 0; i <= div; i++)
            {
                double a = 1.5 * Math.PI + (double)i / div * 0.5 * Math.PI;
                pts.Add((radius * Math.Cos(a), -length / 2 + radius * Math.Sin(a), new V3(Math.Cos(a), Math.Sin(a), 0)));
            }
            for (int i = 0; i <= div; i++)
            {
                double a = (double)i / div * 0.5 * Math.PI;
                pts.Add((radius * Math.Cos(a), length / 2 + radius * Math.Sin(a), new V3(Math.Cos(a), Math.Sin(a), 0)));
            }
            var g = new Geo { I = new List<int>() };
            int n = pts.Count;
            for (int i = 0; i <= radialSeg; i++)
            {
                double phi = (double)i / radialSeg * Math.PI * 2, s = Math.Sin(phi), c = Math.Cos(phi);
                foreach (var p in pts)
                {
                    g.P.Add(new V3(p.X * s, p.Y, p.X * c));
                    g.N.Add(new V3(p.N.X * s, p.N.Y, p.N.X * c).Normalized);
                }
            }
            for (int i = 0; i < radialSeg; i++)
                for (int j = 0; j < n - 1; j++)
                {
                    int bse = j + i * n, a = bse, b = bse + n, c = bse + n + 1, d = bse + 1;
                    g.I.Add(a); g.I.Add(b); g.I.Add(d);
                    g.I.Add(c); g.I.Add(d); g.I.Add(b);
                }
            return g;
        }

        public static Geo Torus(double radius, double tube, int radialSeg, int tubularSeg, double arc = Math.PI * 2)
        {
            var g = new Geo { I = new List<int>() };
            for (int j = 0; j <= radialSeg; j++)
                for (int i = 0; i <= tubularSeg; i++)
                {
                    double u = (double)i / tubularSeg * arc, v = (double)j / radialSeg * Math.PI * 2;
                    var p = new V3((radius + tube * Math.Cos(v)) * Math.Cos(u), (radius + tube * Math.Cos(v)) * Math.Sin(u), tube * Math.Sin(v));
                    g.P.Add(p);
                    g.N.Add((p - new V3(radius * Math.Cos(u), radius * Math.Sin(u), 0)).Normalized);
                }
            for (int j = 1; j <= radialSeg; j++)
                for (int i = 1; i <= tubularSeg; i++)
                {
                    int a = (tubularSeg + 1) * j + i - 1, b = (tubularSeg + 1) * (j - 1) + i - 1, c = (tubularSeg + 1) * (j - 1) + i, d = (tubularSeg + 1) * j + i;
                    g.I.Add(a); g.I.Add(b); g.I.Add(d);
                    g.I.Add(b); g.I.Add(c); g.I.Add(d);
                }
            return g;
        }

        public static Geo Plane(double w, double h, int ws = 1, int hs = 1)
        {
            var g = new Geo { I = new List<int>() };
            int gx1 = ws + 1;
            for (int iy = 0; iy <= hs; iy++)
            {
                double y = iy * (h / hs) - h / 2;
                for (int ix = 0; ix <= ws; ix++) { g.P.Add(new V3(ix * (w / ws) - w / 2, -y, 0)); g.N.Add(new V3(0, 0, 1)); }
            }
            for (int iy = 0; iy < hs; iy++)
                for (int ix = 0; ix < ws; ix++)
                {
                    int a = ix + gx1 * iy, b = ix + gx1 * (iy + 1), c = ix + 1 + gx1 * (iy + 1), d = ix + 1 + gx1 * iy;
                    g.I.Add(a); g.I.Add(b); g.I.Add(d);
                    g.I.Add(b); g.I.Add(c); g.I.Add(d);
                }
            return g;
        }

        static readonly double Phi = (1 + Math.Sqrt(5)) / 2;

        public static Geo Dodecahedron(double radius, int detail = 0)
        {
            double t = Phi, r = 1 / t;
            double[] v =
            {
                -1, -1, -1, -1, -1, 1, -1, 1, -1, -1, 1, 1, 1, -1, -1, 1, -1, 1, 1, 1, -1, 1, 1, 1,
                0, -r, -t, 0, -r, t, 0, r, -t, 0, r, t,
                -r, -t, 0, -r, t, 0, r, -t, 0, r, t, 0,
                -t, 0, -r, t, 0, -r, -t, 0, r, t, 0, r,
            };
            int[] i =
            {
                3, 11, 7, 3, 7, 15, 3, 15, 13, 7, 19, 17, 7, 17, 6, 7, 6, 15, 17, 4, 8, 17, 8, 10, 17, 10, 6, 8, 0, 16, 8, 16, 2,
                8, 2, 10, 0, 12, 1, 0, 1, 18, 0, 18, 16, 6, 10, 2, 6, 2, 13, 6, 13, 15, 2, 16, 18, 2, 18, 3, 2, 3, 13, 18, 1, 9,
                18, 9, 11, 18, 11, 3, 4, 14, 12, 4, 12, 0, 4, 0, 8, 11, 9, 5, 11, 5, 19, 11, 19, 7, 19, 5, 14, 19, 14, 4, 19, 4,
                17, 1, 12, 14, 1, 14, 5, 1, 5, 9,
            };
            return Polyhedron(v, i, radius, detail);
        }

        public static Geo Icosahedron(double radius, int detail = 0)
        {
            double t = Phi;
            double[] v = { -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, 0, 0, -1, t, 0, 1, t, 0, -1, -t, 0, 1, -t, t, 0, -1, t, 0, 1, -t, 0, -1, -t, 0, 1 };
            int[] i = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            return Polyhedron(v, i, radius, detail);
        }

        /// <summary>PolyhedronGeometry: subdivide cada cara «detail» veces y lleva los vértices a la esfera; sin índices.</summary>
        static Geo Polyhedron(double[] verts, int[] idx, double radius, int detail)
        {
            var g = new Geo();
            V3 Vtx(int k) => new V3(verts[k * 3], verts[k * 3 + 1], verts[k * 3 + 2]);
            for (int f = 0; f < idx.Length; f += 3)
            {
                V3 a = Vtx(idx[f]), b = Vtx(idx[f + 1]), c = Vtx(idx[f + 2]);
                int cols = detail + 1;
                var v = new V3[cols + 1][];
                for (int i = 0; i <= cols; i++)
                {
                    V3 aj = V3.Lerp(a, c, (double)i / cols), bj = V3.Lerp(b, c, (double)i / cols);
                    int rows = cols - i;
                    v[i] = new V3[rows + 1];
                    for (int j = 0; j <= rows; j++)
                        v[i][j] = j == 0 && i == cols ? aj : V3.Lerp(aj, bj, (double)j / rows);
                }
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < 2 * (cols - i) - 1; j++)
                    {
                        int k = j / 2;
                        if (j % 2 == 0) { g.P.Add(v[i][k + 1]); g.P.Add(v[i + 1][k]); g.P.Add(v[i][k]); }
                        else { g.P.Add(v[i][k + 1]); g.P.Add(v[i + 1][k + 1]); g.P.Add(v[i + 1][k]); }
                    }
            }
            for (int i = 0; i < g.P.Count; i++) { g.P[i] = g.P[i].Normalized * radius; g.N.Add(g.P[i].Normalized); }
            if (detail == 0) g.ComputeNormals();
            return g;
        }
    }

    /// <summary>world.js: merge: piezas [geometría, matriz, color] en una sola malla sin índices con colores por vértice.</summary>
    public sealed class Merged
    {
        public readonly List<V3> P = new List<V3>(), N = new List<V3>(), C = new List<V3>();

        public int Count => P.Count;

        /// <summary>Añade una pieza: el color (lineal) tiñe los colores de vértice de la pieza, si los tiene.</summary>
        public Merged Add(Geo g0, Mat m, V3 color)
        {
            var g = g0.NonIndexed().Apply(m);
            for (int i = 0; i < g.P.Count; i++)
            {
                P.Add(g.P[i]); N.Add(g.N[i]);
                var vc = g.C != null ? g.C[i] : new V3(1, 1, 1);
                C.Add(new V3(vc.X * color.X, vc.Y * color.Y, vc.Z * color.Z));
            }
            return this;
        }

        public Merged Add(Geo g, Mat m, string hex) => Add(g, m, Col.Hex(hex));

        public Merged Add(Merged other, Mat m)
        {
            for (int i = 0; i < other.P.Count; i++) { P.Add(m.Point(other.P[i])); N.Add(m.Normal(other.N[i])); C.Add(other.C[i]); }
            return this;
        }
    }

    /// <summary>THREE.Color('#hex'): de sRGB a lineal, como hace three con la gestión de color activada.</summary>
    public static class Col
    {
        public static V3 Hex(string h)
        {
            int Byte(int i) => Convert.ToInt32(h.Substring(i, 2), 16);
            return new V3(StudioEnv.SrgbToLinear(Byte(1) / 255.0), StudioEnv.SrgbToLinear(Byte(3) / 255.0), StudioEnv.SrgbToLinear(Byte(5) / 255.0));
        }
    }
}
