// Pecio — el fondo como malla (world.js: buildTerrain y tcol). Misma rejilla de 1 m y misma triangulación que
// Seabed.HeightAt, así que el buzo pisa exactamente lo que se ve. Los colores van en una textura de 241×241
// (un píxel por vértice) porque el Lit de URP no usa colores de vértice. Provisional: falta el corte de la vitrina.
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;
using static Pecio.World.Logic.PMath;

namespace Pecio.World
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SeabedView : MonoBehaviour
    {
        void Awake() => Build();

        public void Build()
        {
            const int GN = Geography.GN, WH = Geography.WH;
            var g = Seabed.Grid;
            var verts = new Vector3[GN * GN];
            var uv = new Vector2[GN * GN];
            var px = new Color[GN * GN];
            for (int iz = 0; iz < GN; iz++)
                for (int ix = 0; ix < GN; ix++)
                {
                    int i = iz * GN + ix, x = ix - WH, z = iz - WH;
                    float h = g[i];
                    verts[i] = ProtoSpace.ToUnity(x, h, z);
                    uv[i] = new Vector2((ix + 0.5f) / GN, (iz + 0.5f) / GN);
                    double hx = g[iz * GN + Mathf.Min(ix + 1, GN - 1)] - g[iz * GN + Mathf.Max(ix - 1, 0)];
                    double hz = g[Mathf.Min(iz + 1, GN - 1) * GN + ix] - g[Mathf.Max(iz - 1, 0) * GN + ix];
                    px[i] = TerrainColors.At(x, z, h, Hypot(hx, hz) * 0.5);
                }

            // three: (a, b, d) y (b, c, d). Con z invertida, el giro de los triángulos también se invierte.
            var tris = new int[(GN - 1) * (GN - 1) * 6];
            int k = 0;
            for (int iz = 0; iz < GN - 1; iz++)
                for (int ix = 0; ix < GN - 1; ix++)
                {
                    int a = iz * GN + ix, b = (iz + 1) * GN + ix, c = (iz + 1) * GN + ix + 1, d = iz * GN + ix + 1;
                    tris[k++] = a; tris[k++] = d; tris[k++] = b;
                    tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }

            var mesh = new Mesh { name = "Seabed", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (TryGetComponent<MeshCollider>(out var col)) col.sharedMesh = mesh;

            var tex = new Texture2D(GN, GN, TextureFormat.RGBA32, false, false)
            { name = "Seabed colors", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px); tex.Apply(false, true);
            // las alturas, para el agua (espuma en la orilla, más opaca en lo hondo): fx.js uH
            var hts = new Texture2D(GN, GN, TextureFormat.RFloat, false, true)
            { name = "Seabed heights", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var hp = new float[GN * GN];
            for (int i = 0; i < hp.Length; i++) hp[i] = g[i];
            hts.SetPixelData(hp, 0); hts.Apply(false, true);
            WaterFx.SetHeight(hts);

            var r = GetComponent<MeshRenderer>();
            var mat = new Material(r.sharedMaterial) { name = r.sharedMaterial.name + " (fondo)" };
            mat.SetTexture("_BaseMap", tex);
            r.sharedMaterial = mat;
        }
    }

    /// <summary>tcol de world.js: hierba y tierra en las islas, playa en la orilla, arena que se oscurece con la profundidad,
    /// praderas marinas a media agua y roca en las pendientes. Se calcula en lineal, como three.js.</summary>
    public static class TerrainColors
    {
        static readonly Color Grass = Hex("#8db85c"), Grass2 = Hex("#6d9a46"), Dirt = Hex("#ad9064"), Beach = Hex("#f2e3ba"),
            Sand = Hex("#efe4c3"), Sand2 = Hex("#d5c7a2"), Deep = Hex("#a99f88"), GrassSea = Hex("#86a466"), Rock = Hex("#8d887b");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c.linear; }
        static Color L(Color a, Color b, double t) => Color.LerpUnclamped(a, b, (float)t);

        /// <summary>Color (en el espacio de color de la textura sRGB) en (x, z) con altura h y pendiente sl.</summary>
        public static Color At(double x, double z, double h, double sl)
        {
            double n = Geography.Fbm(x * 0.09 + 5, z * 0.09 - 3, 3);
            Color c;
            if (h > 0.5) { c = L(Grass, Grass2, n); c = L(c, Dirt, Smooth(0.35, 0.7, sl)); }
            else if (h > -0.3) c = L(Beach, Grass, Smooth(0.35, 0.5, h));
            else
            {
                double d = -h;
                c = L(L(Sand, Sand2, Smooth(1, 6, d)), Deep, Smooth(6, 11, d));
                double gs = Smooth(0.56, 0.66, n) * Smooth(1.2, 2.2, d) * (1 - Smooth(6, 8, d));
                c = L(c, GrassSea, gs * 0.85);
                c = L(c, Rock, Smooth(0.45, 0.85, sl));
                float m = (float)(0.94 + Geography.Hash2(JsRound(x * 3), JsRound(z * 3)) * 0.08);
                c = new Color(c.r * m, c.g * m, c.b * m);
            }
            c.a = 1;
            return c.gamma;
        }

        /// <summary>Math.round de JavaScript (los .5 suben).</summary>
        static int JsRound(double v) => (int)System.Math.Floor(v + 0.5);
    }
}
