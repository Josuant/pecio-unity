// Pecio — las nubes por encima del diorama (CloudField): cinco formas de algodón hechas de bolas aplastadas por
// abajo, que derivan con el viento. Pecio/Cloud las ilumina y las deshace en jirones al aparecer o irse; echan sombra
// en el agua. Una nube aparece cuando entra entera en la vitrina y se aparta (se deshace) si tapa la barca o el buzo.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class CloudsView : MonoBehaviour
    {
        [Tooltip("Pecio/Cloud.")]
        [SerializeField] Material cloudMaterial;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        Transform[] clouds;
        Renderer[] rends;
        float[] fades;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            if (cloudMaterial == null) return;
            var shapes = new Mesh[5];
            for (int s = 0; s < shapes.Length; s++) shapes[s] = Puffs(s);
            clouds = new Transform[CloudField.Count];
            rends = new Renderer[clouds.Length];
            fades = new float[clouds.Length];
            mpb = new MaterialPropertyBlock();
            for (int i = 0; i < clouds.Length; i++)
            {
                var r = ProtoMeshes.MeshObject($"Nube {i + 1}", transform, shapes[i % shapes.Length], cloudMaterial);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = false;
                clouds[i] = r.transform;
                rends[i] = r;
            }
        }

        /// <summary>Una nube: bolas de distinto tamaño a lo largo, las del centro más altas, con la panza plana.</summary>
        static Mesh Puffs(int seed)
        {
            var rnd = new System.Random(seed * 97 + 13);
            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var cols = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            int puffs = 6 + rnd.Next(4);
            const int W = 14, H = 9;
            for (int p = 0; p < puffs; p++)
            {
                float u = puffs == 1 ? 0 : p / (float)(puffs - 1) * 2 - 1; // -1 … 1 a lo largo
                float r = Mathf.Lerp(0.42f, 0.24f, Mathf.Abs(u)) * (0.8f + (float)rnd.NextDouble() * 0.45f);
                var c = new Vector3(u * 0.62f, r * 0.35f + (1 - Mathf.Abs(u)) * 0.06f, ((float)rnd.NextDouble() - 0.5f) * 0.3f);
                int b = verts.Count;
                for (int y = 0; y <= H; y++)
                    for (int x = 0; x <= W; x++)
                    {
                        float th = x / (float)W * Mathf.PI * 2, ph = y / (float)H * Mathf.PI;
                        var n = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                        var v = c + n * r;
                        if (v.y < 0) { v.y = 0; n = Vector3.Lerp(n, Vector3.down, 0.7f).normalized; } // panza plana
                        verts.Add(v); norms.Add(n);
                        cols.Add(new Color(Mathf.Clamp01(v.y / 0.55f), 0, 0, 1));
                    }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int a = b + y * (W + 1) + x, d = a + W + 1;
                        tris.Add(a); tris.Add(a + 1); tris.Add(d);
                        tris.Add(d); tris.Add(a + 1); tris.Add(d + 1);
                    }
            }
            var m = new Mesh { name = $"Nube {seed}" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Coloca las nubes alrededor de (cx, cz) en el instante t. Cada una aparece al entrar en la vitrina (si se
        /// recorta) y se deshace mientras tape en pantalla lo que se juega («focus», la barca o el buzo, en Unity).
        /// </summary>
        /// «noLair»: la guarida del kraken está a la vista y es su propio diorama, sin nubes que lo tapen.
        public void Tick(double t, double cx, double cz, bool clip, Vector3 focus, UnityEngine.Camera cam, bool noLair = false)
        {
            if (clouds == null) return;
            Vector3 fv = cam != null ? cam.WorldToViewportPoint(focus) : new Vector3(-9, -9, -1);
            float step = Time.deltaTime * 1.2f;
            for (int i = 0; i < clouds.Length; i++)
            {
                var c = CloudField.Pose(i, t, cx, cz);
                var tr = clouds[i];
                tr.localPosition = ProtoSpace.ToUnity(c.X, c.Y, c.Z);
                tr.localRotation = Quaternion.Euler(0, i * 47f, 0);
                tr.localScale = new Vector3((float)c.Size * 1.6f, (float)c.Size * 1.35f, (float)c.Size * 1.1f);
                double inside = Geography.Half - c.Size * 0.9;
                bool want = !clip || (System.Math.Abs(c.X - cx) < inside && System.Math.Abs(c.Z - cz) < inside);
                if (want && noLair && Pecio.World.Logic.Lair.Inside(c.X, c.Z, -c.Size)) want = false;
                if (want && cam != null && fv.z > 0 && Covers(rends[i].bounds, cam, fv)) want = false;
                fades[i] = Mathf.MoveTowards(fades[i], want ? 1 : 0, step);
                rends[i].enabled = fades[i] > 0.01f;
                mpb.SetFloat(FadeId, fades[i]);
                rends[i].SetPropertyBlock(mpb);
            }
        }

        /// <summary>¿Tapa en pantalla la caja «b» el punto «fv» (en coordenadas de la vista), con un margen?</summary>
        static bool Covers(Bounds b, UnityEngine.Camera cam, Vector3 fv)
        {
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue), hi = new Vector2(float.MinValue, float.MinValue);
            for (int k = 0; k < 8; k++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                var v = cam.WorldToViewportPoint(p);
                lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v);
            }
            const float m = 0.03f;
            return fv.x > lo.x - m && fv.x < hi.x + m && fv.y > lo.y - m && fv.y < hi.y + m;
        }
    }
}
