// Pecio — los cortes de la vitrina viajera (world.js: Walls, strata): en los cuatro lados del bloque, la tierra
// cortada en estratos desde el fondo hasta la base, y encima la columna de agua como resina transparente. Siguen al
// centro del diorama; la base baja con lo hondo (CameraSim.BaseY).
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class VitrinaView : MonoBehaviour
    {
        [Tooltip("Pecio/Ground con colores de vértice y sin quitar caras.")]
        [SerializeField] Material earthMaterial;
        [Tooltip("Pecio/WaterWall.")]
        [SerializeField] Material waterMaterial;

        const int N = 68, M = 22;

        static readonly Color[] Strata = Lin("#e7d7aa", "#d6bf8c", "#c19b68", "#a87b56", "#86614b", "#634c42", "#4d4a55", "#3b3d4c");
        static readonly Color TopGrass = Lin("#79a54d")[0], TopSand = Lin("#ece0b8")[0], BaseColor = Lin("#3a2b24")[0];

        sealed class Side
        {
            public Mesh Earth, Water;
            public Vector3[] EP, EN, WP;
            public Color[] EC;
            public Vector2[] WU;
        }

        readonly Side[] sides = new Side[4];

        static Color[] Lin(params string[] hex)
        {
            var r = new Color[hex.Length];
            for (int i = 0; i < hex.Length; i++)
            {
                var h = hex[i];
                r[i] = new Color(System.Convert.ToInt32(h.Substring(1, 2), 16) / 255f, System.Convert.ToInt32(h.Substring(3, 2), 16) / 255f,
                    System.Convert.ToInt32(h.Substring(5, 2), 16) / 255f).linear;
            }
            return r;
        }

        void Awake()
        {
            for (int s = 0; s < 4; s++)
            {
                var sd = sides[s] = new Side();
                int n = (N + 1) * (M + 1);
                sd.EP = new Vector3[n]; sd.EN = new Vector3[n]; sd.EC = new Color[n];
                var idx = new int[N * M * 6]; int k = 0;
                for (int i = 0; i < N; i++)
                    for (int j = 0; j < M; j++)
                    {
                        int a = i * (M + 1) + j, b = a + 1, c = a + M + 1, d = c + 1;
                        idx[k++] = a; idx[k++] = c; idx[k++] = b; idx[k++] = c; idx[k++] = d; idx[k++] = b; // z invertida: al revés que three
                    }
                sd.Earth = new Mesh { name = $"Corte de tierra {s}" };
                sd.Earth.MarkDynamic();
                sd.Earth.vertices = sd.EP; sd.Earth.triangles = idx;

                int nw = (N + 1) * 2;
                sd.WP = new Vector3[nw]; sd.WU = new Vector2[nw];
                var wi = new int[N * 6]; k = 0;
                for (int i = 0; i < N; i++)
                {
                    int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                    wi[k++] = a; wi[k++] = c; wi[k++] = b; wi[k++] = c; wi[k++] = d; wi[k++] = b;
                }
                sd.Water = new Mesh { name = $"Corte de agua {s}" };
                sd.Water.MarkDynamic();
                sd.Water.vertices = sd.WP; sd.Water.triangles = wi;

                Make($"Tierra {s}", sd.Earth, earthMaterial, true);
                Make($"Agua {s}", sd.Water, waterMaterial, false);
            }
        }

        void Make(string name, Mesh mesh, Material mat, bool shadows)
        {
            var r = ProtoMeshes.MeshObject(name, transform, mesh, mat);
            r.receiveShadows = shadows;
        }

        /// <summary>Los estratos de un punto del corte (world.js: strata). s: la coordenada a lo largo de la pared.</summary>
        public static Color StrataColor(double s, double y, double top, double baseY)
        {
            double dd = top - y;
            if (dd < 0.3) return top > 0.4 ? TopGrass : TopSand;
            if (y < baseY + 0.25) return BaseColor;
            double b = y + System.Math.Sin(s * 0.33) * 0.55 + (Geography.VNoise(s * 0.15, y * 0.35) - 0.5) * 1.4;
            int i = b > -2.5 ? 0 : b > -4.5 ? 1 : b > -6.5 ? 2 : b > -8.7 ? 3 : b > -10.8 ? 4 : b > -16 ? 5 : b > -24 ? 6 : 7;
            return Strata[i] * (float)(0.9 + 0.1 * System.Math.Sin(b * 7.0));
        }

        /// <summary>Coloca los cortes alrededor de (cx, cz) en el instante t, con la base a baseY.</summary>
        public void Tick(double cx, double cz, double t, double baseY)
        {
            if (sides[0] == null) return;
            const double H = Geography.Half;
            double st = (double)Geography.Win / N;
            var defs = new (double ox, double oz, double ax, double az, double nx, double nz)[]
            {
                (cx + H, cz + H, 0, -1, 1, 0),
                (cx - H, cz - H, 0, 1, -1, 0),
                (cx - H, cz + H, 1, 0, 0, 1),
                (cx + H, cz - H, -1, 0, 0, -1),
            };
            for (int s = 0; s < 4; s++)
            {
                var (ox, oz, ax, az, nx, nz) = defs[s];
                var sd = sides[s];
                var normal = new Vector3((float)nx, 0, (float)-nz);
                for (int i = 0; i <= N; i++)
                {
                    double x = ox + ax * st * i, z = oz + az * st * i, top = Seabed.HeightAt(x, z), along = ax != 0 ? x : z;
                    for (int j = 0; j <= M; j++)
                    {
                        double y = top + (baseY - top) * j / M;
                        int k = i * (M + 1) + j;
                        sd.EP[k] = ProtoSpace.ToUnity(x, y, z); sd.EN[k] = normal;
                        sd.EC[k] = StrataColor(along, y, top, baseY);
                    }
                    double wy = Waves.Height(x, z, t), bot = System.Math.Min(top, wy);
                    int k2 = i * 2;
                    sd.WP[k2] = ProtoSpace.ToUnity(x, wy, z); sd.WP[k2 + 1] = ProtoSpace.ToUnity(x, bot, z);
                    sd.WU[k2] = new Vector2((float)i / N, 0); sd.WU[k2 + 1] = new Vector2((float)i / N, (float)(wy - bot));
                }
                sd.Earth.vertices = sd.EP; sd.Earth.normals = sd.EN; sd.Earth.colors = sd.EC; sd.Earth.RecalculateBounds();
                sd.Water.vertices = sd.WP; sd.Water.uv = sd.WU; sd.Water.RecalculateBounds();
            }
        }
    }
}
