// Pecio — superficie del mar provisional: una malla que sigue al bloque del diorama y ondula con la misma ola
// que mece la barca (Waves.Height). El agua de verdad (color por profundidad, cáusticas, corte) es de fx.js y va después.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class WaterView : MonoBehaviour
    {
        [Tooltip("Lado en metros: tiene que tapar todo el encuadre, también alejado (hasta ~40 m de media altura).")]
        [SerializeField] float size = 160;
        [SerializeField] int cells = 80;

        Mesh mesh;
        Vector3[] verts;

        void Awake()
        {
            int n = cells + 1;
            verts = new Vector3[n * n];
            var tris = new int[cells * cells * 6];
            int k = 0;
            for (int j = 0; j < cells; j++)
                for (int i = 0; i < cells; i++)
                {
                    int a = j * n + i;
                    // como el fondo: i hacia +x y j hacia −z de Unity
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = a + n;
                    tris[k++] = a + n; tris[k++] = a + 1; tris[k++] = a + n + 1;
                }
            mesh = new Mesh { name = "Water" };
            mesh.MarkDynamic();
            mesh.vertices = verts; mesh.triangles = tris;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Centra el agua en (x, z) del prototipo y la ondula en el instante t.</summary>
        public void Follow(double cx, double cz, double t)
        {
            int n = cells + 1;
            float step = size / cells;
            // a la rejilla de 1 m más cercana, para que las olas no «resbalen» al moverse
            double ox = System.Math.Round(cx) - size / 2, oz = System.Math.Round(cz) - size / 2;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    double x = ox + i * step, z = oz + j * step;
                    verts[j * n + i] = ProtoSpace.ToUnity(x, Waves.Height(x, z, t), z);
                }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
