// Pecio — para levantar mallas de piezas con color de vértice (Pecio/Model con «Multiplicar por el color de vértice»):
// caras, cajas y tejados a dos aguas. Cada cara lleva sus propios vértices: aristas vivas, como una maqueta.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Dioramas
{
    sealed class MeshKit
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var k); return k; }

        /// <summary>Una cara con sus cuatro esquinas en el sentido de las agujas del reloj vista desde fuera. El color, en sRGB.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col)
        {
            int s = v.Count;
            var nor = Vector3.Cross(b - a, d - a);
            if (nor.sqrMagnitude < 1e-12f) nor = Vector3.Cross(d - a, e - a);
            nor.Normalize();
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            for (int k = 0; k < 4; k++) { n.Add(nor); c.Add(col.linear); }
            t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
        }

        public void Box(Vector3 min, Vector3 max, Color col, bool bottom = false)
        {
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            Quad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), col);
            Quad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), col);
            Quad(new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), col);
            Quad(new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), col);
            Quad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), col);
            if (bottom) Quad(new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), col);
        }

        /// <summary>Una caja por su centro abajo y su tamaño.</summary>
        public void Block(float x, float y, float z, float w, float h, float d, Color col, bool bottom = false) =>
            Box(new Vector3(x - w / 2, y, z - d / 2), new Vector3(x + w / 2, y + h, z + d / 2), col, bottom);

        /// <summary>Un tambor de doce caras por su centro abajo, con el radio de abajo y el de arriba.</summary>
        public void Drum(float x, float y, float z, float r0, float r1, float h, Color col)
        {
            const int sides = 12;
            var top = new Vector3(x, y + h, z);
            for (int i = 0; i < sides; i++)
            {
                float a = -i * Mathf.PI * 2 / sides, b = -(i + 1) * Mathf.PI * 2 / sides;
                Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), B = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), o = new Vector3(x, y, z);
                Quad(o + B * r0, top + B * r1, top + A * r1, o + A * r0, col);
                Quad(top, top + A * r1, top + B * r1, top + B * r1, col);
            }
        }

        /// <summary>Una bola achatada de caras irregulares: las copas de los árboles. Más clara por arriba.</summary>
        public void Ball(Vector3 at, float rx, float ry, Color col, System.Random rnd)
        {
            const int sides = 9, rings = 5;
            var p = new Vector3[(rings + 1) * sides];
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i < sides; i++)
                {
                    float e = Mathf.PI * (j / (float)rings - 0.5f), a = -(i + (j & 1) * 0.5f) * Mathf.PI * 2 / sides;
                    float r = j == 0 || j == rings ? 0 : Mathf.Cos(e) * (0.86f + 0.28f * (float)rnd.NextDouble());
                    p[j * sides + i] = at + new Vector3(Mathf.Cos(a) * r * rx, Mathf.Sin(e) * ry, Mathf.Sin(a) * r * rx);
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < sides; i++)
                {
                    int n = (i + 1) % sides;
                    var c = col * (0.72f + 0.1f * j + 0.1f * (float)rnd.NextDouble()); c.a = 1;
                    Quad(p[j * sides + n], p[(j + 1) * sides + n], p[(j + 1) * sides + i], p[j * sides + i], c);
                }
        }

        /// <summary>Un tejado a dos aguas con la cumbrera a lo largo de x (o de z), a hiladas de teja de dos tonos.</summary>
        public void Gable(float w, float y, float d, float rise, float over, bool alongX, Color tile, Color wall)
        {
            float half = (alongX ? d : w) / 2, len = (alongX ? w : d) / 2;
            Vector3 P(float along, float up, float across) => alongX ? new Vector3(along, up, across) : new Vector3(-across, up, along);
            // los hastiales
            foreach (int s in new[] { -1, 1 })
            {
                var a = P(s * len, y, -s * half); var b = P(s * len, y + rise, 0); var e = P(s * len, y, s * half);
                Quad(a, b, e, e, wall);
            }
            const int rows = 5;
            float slope = rise / half, eave = half + over, l = len + over, th = 0.09f;
            foreach (int s in new[] { -1, 1 })
                for (int r = 0; r < rows; r++)
                {
                    float o0 = eave * (rows - r) / rows, o1 = eave * (rows - r - 1) / rows; // de fuera adentro
                    float y0 = y + rise - o0 * slope + th + 0.03f, y1 = y + rise - o1 * slope + th;
                    var col = r % 2 == 0 ? tile : tile * 0.86f; col.a = 1;
                    Vector3 A = P(-l * s, y0, -o0 * s * -1), B = P(-l * s, y1, -o1 * s * -1), C = P(l * s, y1, -o1 * s * -1), D = P(l * s, y0, -o0 * s * -1);
                    Quad(D, C, B, A, col);
                    var down = Vector3.down * (r == 0 ? th + 0.03f : 0.03f);
                    Quad(D + down, D, A, A + down, tile * 0.6f);
                    // los cantos de los lados
                    var side = Vector3.down * th;
                    Quad(A + side, A, B, B + side, tile * 0.7f);
                    Quad(C + side, C, D, D + side, tile * 0.7f);
                }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Un objeto con esta malla, hijo de «parent».</summary>
        public GameObject Make(string name, Transform parent, Material mat, bool shadows = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Build(name);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
