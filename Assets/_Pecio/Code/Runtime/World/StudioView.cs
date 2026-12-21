// Pecio — la mesa del estudio y el zócalo de nogal (main.js: floor, plinth, trim). El diorama descansa sobre un
// zócalo de nogal barnizado de 1,8 m con un filo de latón arriba, y todo sobre una mesa mate que se apaga lejos.
// Acompañan al bloque y bajan con lo hondo (CameraSim.BaseY), como la vitrina.
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.World
{
    public sealed class StudioView : MonoBehaviour
    {
        [Tooltip("Pecio/StudioFloor.")]
        [SerializeField] Material floorMaterial;
        [Tooltip("Nogal barnizado (Complex Lit con capa de barniz).")]
        [SerializeField] Material walnutMaterial;
        [Tooltip("El filo de latón.")]
        [SerializeField] Material trimMaterial;

        public const double PlinthHeight = 1.8, PlinthMargin = 1.4, TrimMargin = 1.46, TrimHeight = 0.1, FloorSize = 800;

        static readonly int CenId = Shader.PropertyToID("_PecioStudioCen");
        Transform floor, plinth, trim;

        void Awake()
        {
            floor = Part("Mesa", PrimitiveType.Quad, floorMaterial, ShadowCastingMode.Off, false);
            floor.localRotation = Quaternion.Euler(90, 0, 0);
            floor.localScale = new Vector3((float)FloorSize, (float)FloorSize, 1);
            double w = Geography.Win + PlinthMargin, tw = Geography.Win + TrimMargin;
            plinth = Part("Zócalo de nogal", PrimitiveType.Cube, walnutMaterial, ShadowCastingMode.On, true);
            plinth.localScale = new Vector3((float)w, (float)PlinthHeight, (float)w);
            trim = Part("Filo de latón", PrimitiveType.Cube, trimMaterial, ShadowCastingMode.Off, true);
            trim.localScale = new Vector3((float)tw, (float)TrimHeight, (float)tw);
        }

        Transform Part(string name, PrimitiveType type, Material m, ShadowCastingMode cast, bool receive)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = cast;
            r.receiveShadows = receive;
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        /// <summary>Cada fotograma: con el centro del bloque y la base de la vitrina.</summary>
        public void Tick(double cenX, double cenZ, double baseY)
        {
            if (floor == null) return;
            plinth.position = ProtoSpace.ToUnity(cenX, baseY - PlinthHeight / 2, cenZ);
            trim.position = ProtoSpace.ToUnity(cenX, baseY - 0.03, cenZ);
            floor.position = ProtoSpace.ToUnity(cenX, baseY - PlinthHeight, cenZ);
            Shader.SetGlobalVector(CenId, new Vector4((float)cenX, (float)cenZ, 0, 0));
        }
    }
}
