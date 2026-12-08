// Pecio — el decorado del mundo en Unity (world.js: buildScatter y buildDecor). Las piezas fijas (Puerto Albor con la
// torre del faro, la Isla de las Columnas, el Coloso Dormido, el pecio de La Garza de Plata y sus monedas) son mallas
// fusionadas con colores de vértice; el arrecife del fondo se dibuja por instancias, cada tipo con su malla y cada
// pieza con su color, como los InstancedMesh del prototipo. La lógica (piezas, medidas, colores y azar) está en
// WorldDecor; aquí solo se pasa a Unity (z invertida) y se dibuja lo que cae dentro de la vitrina.
using System.Collections.Generic;
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.World
{
    public sealed class DecorView : MonoBehaviour
    {
        [Tooltip("Pecio/Decor: el material de todo el decorado (se copia para cada tipo que cambia algo).")]
        [SerializeField] Material material;
        [Tooltip("El Coloso Dormido de piezas; se quita cuando está la mano de Meshy (DressingView, ManoColoso).")]
        [SerializeField] bool colossus = true;

        static readonly int InstColorId = Shader.PropertyToID("_InstColor"), EmissionId = Shader.PropertyToID("_EmissionColor"),
            SwayId = Shader.PropertyToID("_Sway"), CullId = Shader.PropertyToID("_Cull");

        /// <summary>Cuánto más allá del borde de la vitrina se dibuja una pieza del fondo (las grandes asoman por el corte).</summary>
        const double Margin = 2.5;

        sealed class Kind
        {
            public WorldDecor.ScatterKind Src;
            public Mesh Mesh;
            public RenderParams Params;
            public Matrix4x4[] All;
            public Vector4[] Colors;
            public readonly List<Matrix4x4[]> BatchM = new List<Matrix4x4[]>();
            public readonly List<Vector4[]> BatchC = new List<Vector4[]>();
            public readonly List<MaterialPropertyBlock> Blocks = new List<MaterialPropertyBlock>();
        }

        const int MaxBatch = 1023;
        Kind[] kinds;
        bool built;

        void Awake()
        {
            if (material == null) { Debug.LogError("[Pecio] DecorView sin material."); return; }
            var d = WorldDecor.Build();
            Fixed("Puerto Albor", d.Port, material);
            Fixed("Isla de las Columnas", d.Ruins, material);
            if (colossus) Fixed("El Coloso Dormido", d.Statue, material);
            Fixed("La Garza de Plata", d.Wreck, material);
            // monedas: MeshStandardMaterial dorado con brillo #5a3c00 · 0,3
            var coins = new Material(material) { name = "Monedas" };
            coins.SetColor(EmissionId, Linear(Col.Hex("#5a3c00") * 0.3));
            Fixed("Monedas de La Garza", d.Coins, coins);

            kinds = new Kind[d.Scatter.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                var s = d.Scatter[k];
                var mat = material;
                if (s.Sway || s.Glow || s.DoubleSided)
                {
                    mat = new Material(material) { name = "Arrecife " + s.Name };
                    if (s.Sway) mat.SetFloat(SwayId, 1);
                    if (s.DoubleSided) mat.SetFloat(CullId, (float)CullMode.Off);
                    if (s.Glow) mat.SetColor(EmissionId, Linear(Col.Hex("#3fe8d8") * 0.2));
                }
                mat.enableInstancing = true;
                var kind = new Kind
                {
                    Src = s,
                    Mesh = ToMesh("Arrecife " + s.Name, s.Geo),
                    Params = new RenderParams(mat)
                    {
                        shadowCastingMode = s.CastShadow ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        layer = gameObject.layer,
                        worldBounds = new Bounds(Vector3.zero, new Vector3(260, 80, 260)),
                    },
                    All = new Matrix4x4[s.Items.Count],
                    Colors = new Vector4[s.Items.Count],
                };
                var cols = new Vector4[s.Colors.Length];
                float moss = MossOf(s.Name);
                for (int c = 0; c < cols.Length; c++) { var v = Col.Hex(s.Colors[c]); cols[c] = new Vector4((float)v.X, (float)v.Y, (float)v.Z, moss); }
                for (int i = 0; i < s.Items.Count; i++)
                {
                    kind.All[i] = ToUnity(s.Items[i].Matrix);
                    kind.Colors[i] = cols[s.Items[i].ColorIndex];
                }
                kinds[k] = kind;
            }
            built = true;
        }

        /// <summary>
        /// Cuánto musgo admite cada tipo del arrecife bajo el agua (va en el alfa del color de la instancia; Pecio/Decor):
        /// la roca entera, los corales un poco, lo que se mueve o brilla nada. Las piezas fijas, todo (alfa del vértice 1).
        /// </summary>
        static float MossOf(string kind) => kind switch
        {
            "rock" => 1f,
            "brain" or "plate" => 0.35f,
            "branch" => 0.2f,
            _ => 0f,
        };

        /// <summary>El color lineal que hay que dar a SetColor (que pasa de gamma a lineal).</summary>
        static Color Linear(V3 c) => new Color((float)c.X, (float)c.Y, (float)c.Z).gamma;

        void Fixed(string name, Merged m, Material mat)
        {
            var r = ProtoMeshes.MeshObject(name, transform, ToMesh(name, m.P, m.N, m.C), mat);
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }

        static Mesh ToMesh(string name, Geo g0)
        {
            var g = g0.NonIndexed();
            return ToMesh(name, g.P, g.N, g.C);
        }

        /// <summary>
        /// Triángulos sueltos del prototipo a una malla de Unity: z invertida (el espejo da la vuelta a las caras, así que
        /// cada triángulo se recorre al revés), colores lineales tal cual (el proyecto trabaja en lineal).
        /// </summary>
        static Mesh ToMesh(string name, List<V3> P, List<V3> N, List<V3> C)
        {
            int n = P.Count;
            var v = new Vector3[n];
            var nn = new Vector3[n];
            var c = new Color[n];
            var tri = new int[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3((float)P[i].X, (float)P[i].Y, -(float)P[i].Z);
                nn[i] = new Vector3((float)N[i].X, (float)N[i].Y, -(float)N[i].Z);
                c[i] = C != null ? new Color((float)C[i].X, (float)C[i].Y, (float)C[i].Z) : Color.white;
            }
            for (int t = 0; t + 2 < n; t += 3) { tri[t] = t; tri[t + 1] = t + 2; tri[t + 2] = t + 1; }
            var m = new Mesh { name = name, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(nn); m.SetColors(c); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Una matriz del prototipo en Unity: F · M · F con F el espejo en z.</summary>
        static Matrix4x4 ToUnity(Mat a)
        {
            var m = new Matrix4x4();
            m.m00 = (float)a.M00; m.m01 = (float)a.M01; m.m02 = -(float)a.M02; m.m03 = (float)a.T.X;
            m.m10 = (float)a.M10; m.m11 = (float)a.M11; m.m12 = -(float)a.M12; m.m13 = (float)a.T.Y;
            m.m20 = -(float)a.M20; m.m21 = -(float)a.M21; m.m22 = (float)a.M22; m.m23 = -(float)a.T.Z;
            m.m33 = 1;
            return m;
        }

        /// <summary>
        /// Cada fotograma: dibuja las piezas del arrecife que caen en la vitrina (centro cenX, cenZ del prototipo); sin
        /// vitrina («clip» falso), todas.
        /// </summary>
        public void Tick(double cenX, double cenZ, bool clip)
        {
            if (!built) return;
            double half = Geography.Half + Margin;
            foreach (var k in kinds)
            {
                int batch = 0, inBatch = 0;
                var items = k.Src.Items;
                for (int i = 0; i < items.Count; i++)
                {
                    if (clip && (System.Math.Abs(items[i].X - cenX) > half || System.Math.Abs(items[i].Z - cenZ) > half)) continue;
                    if (inBatch == 0 && batch == k.BatchM.Count)
                    {
                        k.BatchM.Add(new Matrix4x4[MaxBatch]);
                        k.BatchC.Add(new Vector4[MaxBatch]);
                        k.Blocks.Add(new MaterialPropertyBlock());
                    }
                    k.BatchM[batch][inBatch] = k.All[i];
                    k.BatchC[batch][inBatch] = k.Colors[i];
                    if (++inBatch == MaxBatch) { Draw(k, batch, inBatch); batch++; inBatch = 0; }
                }
                if (inBatch > 0) Draw(k, batch, inBatch);
            }
        }

        static void Draw(Kind k, int batch, int count)
        {
            var block = k.Blocks[batch];
            block.SetVectorArray(InstColorId, k.BatchC[batch]);
            var p = k.Params;
            p.matProps = block;
            Graphics.RenderMeshInstanced(p, k.Mesh, 0, k.BatchM[batch], count);
        }
    }
}
