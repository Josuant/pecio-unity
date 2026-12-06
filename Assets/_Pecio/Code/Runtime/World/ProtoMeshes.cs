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
