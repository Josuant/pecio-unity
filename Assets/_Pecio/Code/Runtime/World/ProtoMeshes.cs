// Pecio — mallas sencillas hechas por código para las piezas provisionales (anillos del sonar, ondas de las
// botellas) y una ayuda para montar formas con primitivas de Unity teñidas con _BaseColor.
using UnityEngine;

namespace Pecio.World
{
    public static class ProtoMeshes
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>Un anillo plano en XZ (THREE.RingGeometry ya tumbado): de «inner» a «outer», con «segments» lados.</summary>
        public static Mesh Ring(float inner, float outer, int segments)
        {
            var v = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[v.Length];
            var tri = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, c = Mathf.Cos(a), s = Mathf.Sin(a);
                v[i * 2] = new Vector3(c * inner, 0, s * inner);
                v[i * 2 + 1] = new Vector3(c * outer, 0, s * outer);
                uv[i * 2] = new Vector2((float)i / segments, 0);
                uv[i * 2 + 1] = new Vector2((float)i / segments, 1);
                if (i == segments) break;
                int k = i * 6, o = i * 2;
                tri[k] = o; tri[k + 1] = o + 2; tri[k + 2] = o + 1;
                tri[k + 3] = o + 1; tri[k + 4] = o + 2; tri[k + 5] = o + 3;
            }
            var m = new Mesh { name = $"Anillo {inner}-{outer}", vertices = v, uv = uv, triangles = tri };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Un tronco de cono centrado en el origen y de eje vertical (THREE.CylinderGeometry; con rTop 0 es ConeGeometry):
        /// radio de arriba, de abajo, alto y lados. «open»: sin tapas.
        /// </summary>
        public static Mesh Cylinder(float rTop, float rBottom, float height, int segments, bool open = false)
        {
            var v = new System.Collections.Generic.List<Vector3>();
            var n = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            float h = height / 2, slope = (rBottom - rTop) / height;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, c = Mathf.Cos(a), s = Mathf.Sin(a);
                var nn = new Vector3(c, slope, s).normalized;
                v.Add(new Vector3(rBottom * c, -h, rBottom * s)); n.Add(nn);
                v.Add(new Vector3(rTop * c, h, rTop * s)); n.Add(nn);
            }
            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                tris.AddRange(new[] { b0, t0, b1, b1, t0, t1 }); // por fuera (Unity: horario visto de frente)
            }
            if (!open)
                foreach (float y in new[] { h, -h })
                {
                    float r = y > 0 ? rTop : rBottom;
                    if (r <= 0) continue;
                    var up = new Vector3(0, Mathf.Sign(y), 0);
                    int center = v.Count;
                    v.Add(new Vector3(0, y, 0)); n.Add(up);
                    for (int i = 0; i <= segments; i++)
                    {
                        float a = i * Mathf.PI * 2 / segments;
                        v.Add(new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a))); n.Add(up);
                    }
                    for (int i = 0; i < segments; i++)
                        if (y > 0) tris.AddRange(new[] { center, center + 2 + i, center + 1 + i });
                        else tris.AddRange(new[] { center, center + 1 + i, center + 2 + i });
                }
            var m = new Mesh { name = "Cilindro" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Una primitiva sin collider, colgada de «parent», con su material y teñida si el color no es blanco.</summary>
        public static Transform Part(PrimitiveType type, string name, Transform parent, Material material, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.GetComponent<MeshRenderer>();
            if (material != null) r.sharedMaterial = material;
            if (color != Color.white) Tint(r, color);
            return go.transform;
        }

        /// <summary>Un objeto con la malla dada (sin collider).</summary>
        public static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static MaterialPropertyBlock block;

        public static void Tint(Renderer r, Color c)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
