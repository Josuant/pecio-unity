// Pecio — la Guarida del Kraken en pantalla (Lair): otro diorama, con su fondo de roca oscura y la sima en medio, su
// agua, sus cortes de tierra y agua, su zócalo de nogal con filo de latón y unas ruinas y kelp por los bordes. Todo
// usa copias de los materiales del mundo con PECIO_LAIR, que se recortan a su propio bloque (_PecioClip2); el mundo,
// a su vez, no se dibuja dentro. Cuando la vitrina principal se acerca, la guarida sube de la mesa; al tocarse, el
// cristal del lado por el que se juntan se abre (no se dibujan sus cortes).
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.World
{
    public sealed class LairView : MonoBehaviour
    {
        [Tooltip("Pecio/Ground de los cortes de tierra (colores de vértice): se copia para el fondo y los cortes.")]
        [SerializeField] Material earthMaterial;
        [Tooltip("Pecio/Water.")]
        [SerializeField] Material waterMaterial;
        [Tooltip("Pecio/WaterWall.")]
        [SerializeField] Material waterWallMaterial;
        [SerializeField] Material walnutMaterial;
        [SerializeField] Material trimMaterial;
        [Tooltip("Lo que adorna la guarida (Kelp, ColumnaGrande, Torre, CoralRojo…), por nombre.")]
        [SerializeField] GameObject[] props;

        static readonly int Clip2Id = Shader.PropertyToID("_PecioClip2");
        const int G = 48, N = 48, M = 18;

        Transform root, plinth, trim;
        Mesh floor, water;
        Vector3[] wv;
        readonly Mesh[] earth = new Mesh[4], wall = new Mesh[4];
        readonly Vector3[][] ep = new Vector3[4][], wp = new Vector3[4][];
        readonly Vector3[][] en = new Vector3[4][];
        readonly Color[][] ec = new Color[4][];
        readonly Vector2[][] wu = new Vector2[4][];
        readonly GameObject[] sideObjs = new GameObject[8];
        readonly double[] sideBase = { double.NaN, double.NaN, double.NaN, double.NaN };
        float appear;

        /// <summary>Cuánto ha subido de la mesa (0 escondida, 1 en su sitio).</summary>
        public float Appear => appear;

        static Material ForLair(Material m)
        {
            if (m == null) return null;
            var c = new Material(m) { name = m.name + " (guarida)" };
            c.EnableKeyword("PECIO_LAIR");
            return c;
        }

        void Awake()
        {
            root = new GameObject("Guarida del Kraken").transform;
            root.SetParent(transform, false);
            var floorMat = ForLair(earthMaterial);
            if (floorMat != null) { floorMat.SetFloat("_Underwater", 1); floorMat.SetFloat("_VertexColors", 1); floorMat.SetFloat("_Moss", 0.25f); }
            var earthMat = ForLair(earthMaterial);
            var waterMat = ForLair(waterMaterial);
            if (waterMat != null && waterMat.HasProperty("_DeepWater")) waterMat.SetColor("_DeepWater", waterMat.GetColor("_DeepWater") * new Color(0.75f, 0.7f, 0.95f));
            var wallMat = ForLair(waterWallMaterial);

            floor = BuildFloor();
            var fr = ProtoMeshes.MeshObject("Fondo de la guarida", root, floor, floorMat);
            fr.receiveShadows = true;

            // el agua: una rejilla que ondula con la misma ola que el mar
            int n = G + 1;
            wv = new Vector3[n * n];
            var tris = new int[G * G * 6]; int k = 0;
            for (int j = 0; j < G; j++)
                for (int i = 0; i < G; i++)
                {
                    int a = j * n + i;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = a + n;
                    tris[k++] = a + n; tris[k++] = a + 1; tris[k++] = a + n + 1;
                }
            water = new Mesh { name = "Agua de la guarida" };
            water.MarkDynamic();
            water.vertices = wv; water.triangles = tris;
            ProtoMeshes.MeshObject("Agua de la guarida", root, water, waterMat);

            for (int s = 0; s < 4; s++)
            {
                int ne = (N + 1) * (M + 1);
                ep[s] = new Vector3[ne]; en[s] = new Vector3[ne]; ec[s] = new Color[ne];
                var idx = new int[N * M * 6]; k = 0;
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < M; j++)
                    {
                        int a = i * (M + 1) + j, b = a + 1, c = a + M + 1, d = c + 1;
                        idx[k++] = a; idx[k++] = c; idx[k++] = b; idx[k++] = c; idx[k++] = d; idx[k++] = b;
                    }
                earth[s] = new Mesh { name = $"Corte de la guarida {s}" };
                earth[s].MarkDynamic();
                earth[s].vertices = ep[s]; earth[s].triangles = idx;
                var er = ProtoMeshes.MeshObject($"Tierra {s}", root, earth[s], earthMat);
                er.receiveShadows = true;
                sideObjs[s] = er.gameObject;

                int nw = (N + 1) * 2;
                wp[s] = new Vector3[nw]; wu[s] = new Vector2[nw];
                var wi = new int[N * 6]; k = 0;
                for (int i = 0; i < N; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                    wi[k++] = a; wi[k++] = c; wi[k++] = b; wi[k++] = c; wi[k++] = d; wi[k++] = b;
                }
                wall[s] = new Mesh { name = $"Agua de la guarida {s}" };
                wall[s].MarkDynamic();
                wall[s].vertices = wp[s]; wall[s].triangles = wi;
                sideObjs[4 + s] = ProtoMeshes.MeshObject($"Agua {s}", root, wall[s], wallMat).gameObject;
            }

            double w = Lair.Half * 2 + StudioView.PlinthMargin, tw = Lair.Half * 2 + StudioView.TrimMargin;
            plinth = Cube("Zócalo de la guarida", walnutMaterial, new Vector3((float)w, (float)StudioView.PlinthHeight, (float)w), true);
            trim = Cube("Filo de latón", trimMaterial, new Vector3((float)tw, (float)StudioView.TrimHeight, (float)tw), false);

            PlaceProps();
            root.gameObject.SetActive(false);
            Shader.SetGlobalVector(Clip2Id, Vector4.zero);
        }

        Transform Cube(string name, Material m, Vector3 size, bool shadows)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            go.transform.SetParent(root, false);
            go.transform.localScale = size;
            return go.transform;
        }

        /// <summary>El color del fondo: basalto oscuro, arena gris en las lomas y vetas rojizas de coral en las rocas.</summary>
        static Color FloorColor(double x, double z, double h)
        {
            var basalt = new Color(0.3f, 0.28f, 0.33f);
            var sand = new Color(0.62f, 0.57f, 0.47f);
            var coral = new Color(0.72f, 0.3f, 0.24f);
            var pit = new Color(0.15f, 0.14f, 0.22f);
            float n = (float)Geography.VNoise(x * 0.5 + 7, z * 0.5 - 3), m = (float)Geography.VNoise(x * 1.3 - 11, z * 1.3 + 5);
            float hi = Mathf.InverseLerp((float)Lair.FloorMin, (float)Lair.FloorMax, (float)h);
            var c = Color.Lerp(pit, basalt, Mathf.SmoothStep(0, 1, hi * 1.6f));
            c = Color.Lerp(c, sand, Mathf.SmoothStep(0.55f, 0.75f, n) * hi * 0.8f);
            c = Color.Lerp(c, coral, Mathf.SmoothStep(0.62f, 0.8f, m) * Mathf.SmoothStep(0.3f, 0.8f, hi) * 0.7f);
            return c.linear * (0.85f + 0.3f * m);
        }

        static Mesh BuildFloor()
        {
            int n = G + 1;
            var v = new Vector3[n * n];
            var c = new Color[n * n];
            double step = Lair.Half * 2 / G;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double x = Lair.X - Lair.Half + i * step, z = Lair.Z - Lair.Half + j * step, h = Lair.Floor(x, z);
                    v[j * n + i] = ProtoSpace.ToUnity(x, h, z);
                    c[j * n + i] = FloorColor(x, z, h);
                }
            var tris = new int[G * G * 6]; int k = 0;
            for (int j = 0; j < G; j++)
                for (int i = 0; i < G; i++)
                {
                    int a = j * n + i;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = a + n;
                    tris[k++] = a + n; tris[k++] = a + 1; tris[k++] = a + n + 1;
                }
            var m = new Mesh { name = "Fondo de la guarida" };
            m.vertices = v; m.colors = c; m.triangles = tris;
            m.RecalculateNormals();
            if (m.normals[n * n / 2].y < 0) { System.Array.Reverse(tris); m.triangles = tris; m.RecalculateNormals(); }
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Ruinas y kelp por las lomas de los bordes, siempre en el mismo sitio.</summary>
        void PlaceProps()
        {
            if (props == null) return;
            var spots = new (string Model, double U, double V, double Size, double Yaw)[]
            {
                ("ColumnaGrande", -0.72, 0.66, 7.5, 0.3), ("Torre", 0.7, -0.74, 6.5, 1.2), ("Columnata", -0.68, -0.7, 8, 2.1),
                ("ColumnaGrande", 0.78, 0.6, 5.5, 4.0), ("Kelp", -0.5, 0.82, 4, 0), ("Kelp", 0.84, 0.1, 4.5, 1), ("Kelp", -0.85, -0.2, 3.5, 2),
                ("Kelp", 0.2, -0.86, 4.2, 3), ("CoralRojo", 0.45, 0.78, 2.2, 0.5), ("CoralRojo", -0.8, 0.3, 2, 2.5), ("AbanicoMar", 0.6, -0.4, 2, 1.7),
                ("CoralCerebro", -0.3, -0.8, 1.8, 0.9),
            };
            foreach (var s in spots)
            {
                GameObject prefab = null;
                foreach (var p in props) if (p != null && p.name == s.Model) prefab = p;
                if (prefab == null) continue;
                double x = Lair.X + s.U * Lair.Half, z = Lair.Z + s.V * Lair.Half, h = Lair.Floor(x, z);
                var holder = new GameObject(s.Model).transform;
                holder.SetParent(root, false);
                holder.localPosition = ProtoSpace.ToUnity(x, h - 0.15, z);
                var m = Instantiate(prefab, holder, false);
                var b = Measure(m);
                bool byHeight = s.Model == "Kelp";
                float k = (float)s.Size / Mathf.Max(1e-3f, byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z));
                var spin = Quaternion.Euler(0, (float)(s.Yaw * Mathf.Rad2Deg), 0);
                m.transform.localRotation = spin * prefab.transform.localRotation;
                m.transform.localScale = prefab.transform.localScale * k;
                m.transform.localPosition = spin * new Vector3(-b.center.x, -b.min.y, -b.center.z) * k;
                foreach (var col in m.GetComponentsInChildren<Collider>()) Destroy(col);
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) { mats[i] = ForLair(mats[i]); if (mats[i].HasProperty("_Clip")) mats[i].SetFloat("_Clip", 1); }
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        static Bounds Measure(GameObject m)
        {
            var saved = (m.transform.localPosition, m.transform.localRotation, m.transform.localScale, m.transform.parent);
            m.transform.SetParent(null, false);
            m.transform.SetPositionAndRotation(Vector3.zero, saved.Item2);
            m.transform.localScale = saved.Item3;
            var rs = m.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            m.transform.SetParent(saved.Item4, false);
            m.transform.localPosition = saved.Item1;
            return b;
        }

        /// <summary>
        /// Cada fotograma. «show»: si la vitrina está lo bastante cerca para verla; «open»: el lado por el que está
        /// fundida con la vitrina principal (−1 si no se tocan); con la base del diorama (CameraSim.BaseY).
        /// </summary>
        public void Tick(bool show, int open, double t, double baseY, float dt)
        {
            if (root == null) return;
            appear = Mathf.MoveTowards(appear, show ? 1 : 0, dt / (show ? 2.2f : 1.4f));
            bool on = appear > 0.001f;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) { Shader.SetGlobalVector(Clip2Id, Vector4.zero); return; }

            // sube de debajo de la mesa, frenando al llegar
            float e = 1 - Mathf.Pow(1 - appear, 3);
            float drop = (1 - e) * (float)(-baseY + StudioView.PlinthHeight + 4);
            root.localPosition = new Vector3(0, -drop, 0);
            var c = ProtoSpace.ToUnity(Lair.X, 0, Lair.Z);
            Shader.SetGlobalVector(Clip2Id, new Vector4(c.x, c.z, (float)Lair.Half, 1));

            plinth.localPosition = ProtoSpace.ToUnity(Lair.X, baseY - StudioView.PlinthHeight / 2, Lair.Z);
            trim.localPosition = ProtoSpace.ToUnity(Lair.X, baseY - 0.03, Lair.Z);

            int n = G + 1;
            double step = Lair.Half * 2 / G;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double x = Lair.X - Lair.Half + i * step, z = Lair.Z - Lair.Half + j * step;
                    wv[j * n + i] = ProtoSpace.ToUnity(x, Waves.Height(x, z, t), z);
                }
            water.vertices = wv; water.RecalculateNormals(); water.RecalculateBounds();

            Walls(t, baseY, open);
        }

        void Walls(double t, double baseY, int open)
        {
            const double H = Lair.Half;
            double cx = Lair.X, cz = Lair.Z, st = H * 2 / N;
            // los lados en el orden de Lair.SideOf: +x, −x, +z, −z
            var defs = new (double ox, double oz, double ax, double az, double nx, double nz)[]
            {
                (cx + H, cz + H, 0, -1, 1, 0),
                (cx - H, cz - H, 0, 1, -1, 0),
                (cx - H, cz + H, 1, 0, 0, 1),
                (cx + H, cz - H, -1, 0, 0, -1),
            };
            for (int s = 0; s < 4; s++)
            {
                bool visible = s != open;
                if (sideObjs[s].activeSelf != visible) { sideObjs[s].SetActive(visible); sideObjs[4 + s].SetActive(visible); }
                if (!visible) continue;
                bool rebase = double.IsNaN(sideBase[s]) || System.Math.Abs(sideBase[s] - baseY) > 1e-3;
                sideBase[s] = baseY;
                var (ox, oz, ax, az, nx, nz) = defs[s];
                var normal = new Vector3((float)nx, 0, (float)-nz);
                for (int i = 0; i <= N; i++)
                {
                    double x = ox + ax * st * i, z = oz + az * st * i, top = Lair.Floor(x, z), along = ax != 0 ? x : z;
                    if (rebase)
                        for (int j = 0; j <= M; j++)
                        {
                            double y = top + (baseY - top) * j / M;
                            int k = i * (M + 1) + j;
                            ep[s][k] = ProtoSpace.ToUnity(x, y, z); en[s][k] = normal;
                            ec[s][k] = VitrinaView.StrataColor(along, y, top, baseY) * new Color(0.82f, 0.78f, 0.9f); // más oscura, de basalto
                        }
                    double wy = Waves.Height(x, z, t), bot = System.Math.Min(top, wy);
                    int k2 = i * 2;
                    wp[s][k2] = ProtoSpace.ToUnity(x, wy, z); wp[s][k2 + 1] = ProtoSpace.ToUnity(x, bot, z);
                    wu[s][k2] = new Vector2((float)i / N, 0); wu[s][k2 + 1] = new Vector2((float)i / N, (float)(wy - bot));
                }
                if (rebase) { earth[s].vertices = ep[s]; earth[s].normals = en[s]; earth[s].colors = ec[s]; earth[s].RecalculateBounds(); }
                wall[s].vertices = wp[s]; wall[s].uv = wu[s]; wall[s].RecalculateBounds();
            }
        }
    }
}
