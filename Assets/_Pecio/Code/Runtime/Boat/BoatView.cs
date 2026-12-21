// Pecio — la barca en escena: coloca el modelo según BoatSim (posición, rumbo, cabeceo y balanceo).
// Con «model» (el de Meshy, en Art/Models/Boat) lo pone dentro del casco, ajustado por «modelScale», «modelYaw» y
// «modelOffset» (cada exportación trae su propia escala y su propio frente). Si no hay modelo, monta uno provisional
// con cajas del tamaño del del prototipo (models.js: buildBoat, eslora 3,4 · manga 1,4 · puntal 0,78, cabina a popa).
using Pecio.Boat.Logic;
using Pecio.World;
using UnityEngine;

namespace Pecio.Boat
{
    public sealed class BoatView : MonoBehaviour
    {
        [Tooltip("Hijo con el casco: cabecea y se balancea. Si está vacío se crea uno provisional.")]
        [SerializeField] Transform hull;
        [Tooltip("El modelo de la barca (Art/Models/Boat). Proa hacia +Z local tras «modelYaw», base del casco a la altura del agua.")]
        [SerializeField] GameObject model;
        [SerializeField] float modelScale = 1f;
        [Tooltip("Giro en grados para que la proa del modelo mire hacia delante.")]
        [SerializeField] float modelYaw;
        [SerializeField] Vector3 modelOffset;
        [SerializeField] Material placeholderMaterial;
        [SerializeField] Material placeholderAccent;

        /// <summary>Pescante del buzo (hijo del casco).</summary>
        public Transform Davit { get; private set; }

        void Awake()
        {
            if (hull == null)
            {
                if (model != null) BuildModel();
                else BuildPlaceholder();
            }
            Davit = new GameObject("Pescante").transform;
            Davit.SetParent(hull, false);
            Davit.localPosition = ProtoSpace.Local((float)BoatSim.DavitX, (float)BoatSim.DavitY, (float)BoatSim.DavitZ);
        }

        public void Apply(BoatSim s)
        {
            transform.SetPositionAndRotation(ProtoSpace.ToUnity(s.X, s.Y, s.Z), ProtoSpace.Yaw(s.Ang));
            // Hull = Yaw(rumbo) · cabeceo · balanceo: el rumbo ya lo lleva este transform
            hull.localRotation = ProtoSpace.Hull(0, s.Pitch, s.Roll);
        }

        void BuildModel()
        {
            hull = new GameObject("Casco").transform;
            hull.SetParent(transform, false);
            var m = Instantiate(model, hull, false);
            m.name = model.name;
            // sobre el giro y la escala que ya trae la raíz del FBX (el de Blender viene girado −90° en X)
            var spin = Quaternion.Euler(0, modelYaw, 0);
            m.transform.localPosition = modelOffset + spin * model.transform.localPosition * modelScale;
            m.transform.localRotation = spin * model.transform.localRotation;
            m.transform.localScale = model.transform.localScale * modelScale;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void BuildPlaceholder()
        {
            hull = new GameObject("Casco").transform;
            hull.SetParent(transform, false);
            // proa hacia +z del prototipo (−z local de Unity)
            Box("Casco", 0, 0.2f, 0, 1.4f, 0.55f, 3.0f, placeholderMaterial);
            Box("Proa", 0, 0.25f, 1.55f, 0.9f, 0.45f, 0.5f, placeholderMaterial);
            Box("Cabina", 0, 0.62f, -0.58f, 0.9f, 0.58f, 0.82f, placeholderAccent);
            Box("Mástil", 0, 1.6f, 0.55f, 0.09f, 2.7f, 0.09f, placeholderMaterial);
            Box("Pescante", 1.15f, 0.7f, 0.05f, 0.08f, 0.35f, 0.08f, placeholderAccent);
        }

        void Box(string name, float x, float y, float z, float w, float h, float d, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(hull, false);
            go.transform.localPosition = ProtoSpace.Local(x, y, z);
            go.transform.localScale = new Vector3(w, h, d);
            if (m != null) go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
