// Pecio — una caja en escena: el terreno, los cortes de tierra, el zócalo de nogal con su filo de latón, los cuatro
// cristales y el agua. El agua (superficie y cortes) se rehace cada fotograma con lo que dice la simulación. Cuando un
// lado se une a otra caja, su cristal baja y el corte del agua desaparece: las dos superficies coinciden en la unión.
using Pecio.Dioramas.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Dioramas
{
    public sealed class BoxView : MonoBehaviour
    {
        /// <summary>Lo alto del zócalo (la caja empieza ahí, sobre la mesa) y del cristal.</summary>
        public const float Plinth = 1.4f, GlassHeight = 3.3f;
        const int N = Diorama.N;
        const float Half = (float)Diorama.Half, Cell = (float)Diorama.Cell;

        public Diorama Box { get; private set; }
        /// <summary>Lo levantada que está de la mesa (al llevarla en la mano).</summary>
        public float Lift { get; private set; }

        Mesh surface, sides, ground;
        Color[] groundCol;
        readonly Vector3[] pos = new Vector3[(N + 1) * (N + 1)], nor = new Vector3[(N + 1) * (N + 1)];
        readonly Vector2[] uv = new Vector2[(N + 1) * (N + 1)], wave = new Vector2[(N + 1) * (N + 1)];
        readonly Vector3[] sPos = new Vector3[4 * (N + 1) * 2], sNor = new Vector3[4 * (N + 1) * 2];
        readonly Vector2[] sUv = new Vector2[4 * (N + 1) * 2], sWave = new Vector2[4 * (N + 1) * 2];
        readonly float[] rim = new float[4 * (N + 1)]; // el suelo en el borde, para el pie de los cortes
        readonly Transform[] glass = new Transform[4];
        readonly Material[] glassMat = new Material[4];
        readonly float[] glow = new float[4];
        Vector2 tilt;

        /// <param name="blocky">Suelo de losas (la ciudad) en vez de suave (el mar).</param>
        /// <param name="paint">El color del suelo en (x, z) locales a esa altura.</param>
        /// <param name="earth">El color de los cortes de tierra según lo hondo bajo el suelo.</param>
        public void Build(Diorama box, bool blocky, System.Func<float, float, float, Color> paint, System.Func<float, Color> earth,
            Material solid, Material water, Material waterSide, Material glassMaterial, Material walnut, Material brass)
        {
            Box = box;
            Terrain(blocky, paint, earth, solid);

            Slab("Zócalo", walnut, new Vector3(0, -Plinth / 2 - 0.03f, 0), new Vector3(2 * Half, Plinth - 0.06f, 2 * Half));
            Slab("Latón", brass, new Vector3(0, -0.03f, 0), new Vector3(2 * Half + 0.03f, 0.1f, 2 * Half + 0.03f));

            surface = Water("Agua", water);
            sides = Water("Corte del agua", waterSide);
            var tris = new System.Collections.Generic.List<int>();
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    if (box.Solid[Diorama.At(i, j)]) continue;
                    int a = j * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(b);
                }
            surface.vertices = pos; surface.SetTriangles(tris, 0);
            tris.Clear();
            for (int s = 0; s < 4; s++)
                for (int k = 0; k < N; k++)
                {
                    int a = (s * (N + 1) + k) * 2; // abajo; a + 1, arriba. Vistos desde fuera, k crece hacia la derecha
                    tris.Add(a); tris.Add(a + 1); tris.Add(a + 3); tris.Add(a); tris.Add(a + 3); tris.Add(a + 2);
                }
            sides.vertices = sPos; sides.SetTriangles(tris, 0);
            var big = new Bounds(new Vector3(0, 2, 0), new Vector3(2 * Half, 8, 2 * Half));
            surface.bounds = sides.bounds = big;

            for (int s = 0; s < 4; s++) Glass(s, glassMaterial);
            Refresh(0);
        }

        // ------------------------------------------------------------------------------------------------- lo fijo

        /// <summary>El vértice k (0..N) del lado s, recorrido de izquierda a derecha visto desde fuera.</summary>
        static void Rim(int s, int k, out int i, out int j)
        {
            switch ((Side)s)
            {
                case Side.South: i = k; j = 0; break;
                case Side.East: i = N; j = k; break;
                case Side.North: i = N - k; j = N; break;
                default: i = 0; j = N - k; break;
            }
        }

        static Vector3 Out(int s) => (Side)s == Side.East ? Vector3.right : (Side)s == Side.West ? Vector3.left : (Side)s == Side.North ? Vector3.forward : Vector3.back;

        void Terrain(bool blocky, System.Func<float, float, float, Color> paint, System.Func<float, Color> earth, Material solid)
        {
            var kit = new MeshKit();
            float G(int i, int j) => (float)Box.Ground[Diorama.At(Mathf.Clamp(i, 0, N - 1), Mathf.Clamp(j, 0, N - 1))];
            float V(int i, int j) => (G(i - 1, j - 1) + G(i, j - 1) + G(i - 1, j) + G(i, j)) / 4; // en la esquina de cuatro celdas
            float X(int i) => i * Cell - Half;
            Vector3 P(int i, int j, float y) => new Vector3(X(i), y, X(j));

            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float g = G(i, j), cx = X(i) + Cell / 2, cz = X(j) + Cell / 2;
                    var col = paint(cx, cz, g);
                    if (!blocky) { kit.Quad(P(i, j, V(i, j)), P(i, j + 1, V(i, j + 1)), P(i + 1, j + 1, V(i + 1, j + 1)), P(i + 1, j, V(i + 1, j)), col); continue; }
                    kit.Quad(P(i, j, g), P(i, j + 1, g), P(i + 1, j + 1, g), P(i + 1, j, g), col);
                    // los escalones hacia las celdas más bajas
                    var wall = new Color(0.62f, 0.56f, 0.48f) * (((i + j) & 1) == 0 ? 1f : 0.93f);
                    if (j > 0 && G(i, j - 1) < g) kit.Quad(P(i, j, G(i, j - 1)), P(i, j, g), P(i + 1, j, g), P(i + 1, j, G(i, j - 1)), wall);
                    if (j < N - 1 && G(i, j + 1) < g) kit.Quad(P(i + 1, j + 1, G(i, j + 1)), P(i + 1, j + 1, g), P(i, j + 1, g), P(i, j + 1, G(i, j + 1)), wall);
                    if (i > 0 && G(i - 1, j) < g) kit.Quad(P(i, j + 1, G(i - 1, j)), P(i, j + 1, g), P(i, j, g), P(i, j, G(i - 1, j)), wall);
                    if (i < N - 1 && G(i + 1, j) < g) kit.Quad(P(i + 1, j, G(i + 1, j)), P(i + 1, j, g), P(i + 1, j + 1, g), P(i + 1, j + 1, G(i + 1, j)), wall);
                }
            // los cortes, por estratos: de arriba abajo, desde el suelo del borde
            for (int s = 0; s < 4; s++)
            {
                for (int k = 0; k <= N; k++)
                {
                    Rim(s, k, out int i, out int j);
                    float g = V(i, j);
                    rim[s * (N + 1) + k] = blocky ? Mathf.Min(G(i - 1, j - 1), Mathf.Min(G(i, j - 1), Mathf.Min(G(i - 1, j), G(i, j)))) : g;
                }
                for (int k = 0; k < N; k++)
                {
                    Rim(s, k, out int i0, out int j0); Rim(s, k + 1, out int i1, out int j1);
                    float a, b;
                    if (blocky) a = b = G(Mathf.Min(i0, i1), Mathf.Min(j0, j1)); else { a = V(i0, j0); b = V(i1, j1); }
                    const int layers = 4;
                    for (int l = 0; l < layers; l++)
                    {
                        float t0 = (float)l / layers, t1 = (float)(l + 1) / layers;
                        var col = earth(t0) * (((k * 7 + l * 3) % 5) * 0.012f + 0.97f);
                        kit.Quad(P(i0, j0, a * (1 - t1)), P(i0, j0, a * (1 - t0)), P(i1, j1, b * (1 - t0)), P(i1, j1, b * (1 - t1)), col);
                    }
                }
            }
            ground = kit.Make("Terreno", transform, solid).GetComponent<MeshFilter>().sharedMesh;
        }

        /// <summary>Vuelve a pintar el suelo de cada celda (solo suelos suaves: sus caras son las primeras de la malla).</summary>
        public void Repaint(System.Func<int, Color> paint)
        {
            groundCol ??= ground.colors;
            for (int c = 0; c < N * N; c++)
            {
                var col = paint(c).linear;
                for (int k = 0; k < 4; k++) groundCol[c * 4 + k] = col;
            }
            ground.colors = groundCol;
        }

        void Slab(string name, Material mat, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        Mesh Water(string name, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var m = new Mesh { name = name };
            m.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = m;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return m;
        }

        void Glass(int s, Material mat)
        {
            var go = new GameObject("Cristal " + (Side)s, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            Rim(s, 0, out int i0, out int j0); Rim(s, N, out int i1, out int j1);
            var o = Out(s) * 0.012f;
            Vector3 a = new Vector3(i0 * Cell - Half, 0, j0 * Cell - Half) + o, b = new Vector3(i1 * Cell - Half, 0, j1 * Cell - Half) + o, up = Vector3.up * GlassHeight;
            var m = new Mesh { name = "Cristal" };
            m.vertices = new[] { a, a + up, b + up, b };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = m;
            glassMat[s] = new Material(mat);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = glassMat[s];
            r.shadowCastingMode = ShadowCastingMode.Off;
            glass[s] = go.transform;
        }

        // ------------------------------------------------------------------------------------------ cada fotograma

        /// <summary>Un destello en el cristal de ese lado (al encajar).</summary>
        public void Flash(int side) => glow[side] = 1;

        public void Refresh(float dt, bool held = false)
        {
            // al llevarla en la mano se levanta un poco y se inclina hacia atrás
            Lift = Mathf.Lerp(Lift, held ? 0.7f : 0, 1 - Mathf.Exp(-12 * dt));
            tilt = Vector2.Lerp(tilt, new Vector2((float)Box.SpeedX, (float)Box.SpeedZ) * (held ? 0.12f : 0), 1 - Mathf.Exp(-8 * dt));
            tilt = Vector2.ClampMagnitude(tilt, 3);
            transform.localPosition = new Vector3((float)Box.X, Plinth + Lift, (float)Box.Z);
            transform.localRotation = Quaternion.Euler(tilt.y, 0, -tilt.x);

            for (int s = 0; s < 4; s++)
            {
                float open = Box.Link[s] != null ? Mathf.SmoothStep(0, 1, (float)Box.Open[s]) : 0;
                glass[s].gameObject.SetActive(open < 0.99f);
                glass[s].localScale = new Vector3(1, 1 - open, 1);
                glow[s] = Mathf.Max(0, glow[s] - dt * 1.6f);
                glassMat[s].SetFloat("_Glow", glow[s]);
            }
            Surface();
            Cuts();
        }

        void Surface()
        {
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    int k = j * (N + 1) + i;
                    Box.Vertex(i, j, out double y, out double d, out double sp);
                    pos[k] = new Vector3(i * Cell - Half, (float)y, j * Cell - Half);
                    uv[k] = new Vector2((float)d, (float)sp);
                    wave[k] = new Vector2((float)d, 1);
                }
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    int k = j * (N + 1) + i, w = i > 0 ? k - 1 : k, e = i < N ? k + 1 : k, s = j > 0 ? k - N - 1 : k, n = j < N ? k + N + 1 : k;
                    float gx = 0, gz = 0;
                    // donde el agua se acaba, la altura da un salto que no es una ola
                    if (uv[w].x > 0.02f && uv[e].x > 0.02f) gx = (pos[e].y - pos[w].y) / Mathf.Max(Cell, pos[e].x - pos[w].x);
                    if (uv[s].x > 0.02f && uv[n].x > 0.02f) gz = (pos[n].y - pos[s].y) / Mathf.Max(Cell, pos[n].z - pos[s].z);
                    nor[k] = new Vector3(-gx, 1, -gz).normalized;
                }
            surface.vertices = pos; surface.normals = nor; surface.uv = uv; surface.uv2 = wave;
        }

        void Cuts()
        {
            for (int s = 0; s < 4; s++)
            {
                bool open = Box.Open[s] > 0;
                var o = Out(s);
                for (int k = 0; k <= N; k++)
                {
                    Rim(s, k, out int i, out int j);
                    int v = j * (N + 1) + i, a = (s * (N + 1) + k) * 2;
                    float d = open ? 0 : uv[v].x, top = pos[v].y, low = Mathf.Min(rim[s * (N + 1) + k], top);
                    if (d < 0.012f) low = top; // sin agua o con la pared abierta: nada
                    var at = pos[v] + o * 0.004f;
                    at.y = low; sPos[a] = at; at.y = top; sPos[a + 1] = at;
                    sNor[a] = sNor[a + 1] = o;
                    sUv[a] = new Vector2(top - low, 0); sUv[a + 1] = Vector2.zero;
                    sWave[a] = new Vector2(d, 0); sWave[a + 1] = new Vector2(d, d < 0.012f ? 0 : 1);
                    if (d < 0.012f) sWave[a] = Vector2.zero;
                }
            }
            sides.vertices = sPos; sides.normals = sNor; sides.uv = sUv; sides.uv2 = sWave;
        }
    }
}
