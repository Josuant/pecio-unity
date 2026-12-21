// Pecio — la luz del faro de Puerto Albor (world.js: buildDecor, «linterna del faro + haz»; main.js: applyDay y el
// giro en updateCreatures): la linterna que brilla más de noche y el haz que gira. La torre va con el resto del
// puerto en DecorView. Las medidas y los colores son los del prototipo.
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.World
{
    public sealed class LighthouseView : MonoBehaviour
    {
        [Tooltip("Lit con emisión (#fff2c4, brillo #ffcf6b): la linterna.")]
        [SerializeField] Material lampMaterial;
        [Tooltip("Pecio/Beam: el haz.")]
        [SerializeField] Material beamMaterial;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor"), BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Glow = ProtoMeshes.Hex("#ffcf6b"), BeamColor = ProtoMeshes.Hex("#ffe3a0");

        Transform root, beamPivot;
        Material lamp, beam;

        void Awake()
        {
            double ly = Lighthouse.BaseY;
            root = new GameObject("Faro").transform;
            root.SetParent(transform, false);
            root.position = ProtoSpace.ToUnity(Lighthouse.X, ly, Lighthouse.Z);

            var l = ProtoMeshes.Part(PrimitiveType.Sphere, "Linterna", root, null, Color.white);
            l.localPosition = new Vector3(0, (float)Lighthouse.LampHeight, 0);
            l.localScale = Vector3.one * 0.44f;
            var lr = l.GetComponent<MeshRenderer>();
            lamp = lampMaterial != null ? new Material(lampMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            lamp.EnableKeyword("_EMISSION");
            lr.sharedMaterial = lamp;
            lr.shadowCastingMode = ShadowCastingMode.Off;

            // el haz: cono abierto con la punta en la linterna y la boca a 9 m por +x; el pivote gira
            beamPivot = new GameObject("Haz").transform;
            beamPivot.SetParent(root, false);
            beamPivot.localPosition = l.localPosition;
            beam = beamMaterial != null ? new Material(beamMaterial) : null;
            var cone = ProtoMeshes.MeshObject("Cono de luz", beamPivot,
                ProtoMeshes.Cylinder(0, (float)Lighthouse.BeamRadius, (float)Lighthouse.BeamLength, 20, open: true), beam);
            cone.receiveShadows = false;
            // la punta (y +4,5) va al pivote y la boca (y −4,5) a +x: girar 90° en z lleva +y a −x
            cone.transform.localRotation = Quaternion.Euler(0, 0, 90);
            cone.transform.localPosition = new Vector3((float)Lighthouse.BeamLength / 2, 0, 0);
        }

        /// <summary>
        /// Cada fotograma: el haz gira, la linterna brilla según la noche y el haz solo se ve de noche. Fuera de la vitrina
        /// (centro cenX, cenZ) la linterna no se ve; el haz lo recorta su sombreador.
        /// </summary>
        public void Tick(double t, double night, double cenX, double cenZ)
        {
            if (root == null) return;
            bool on = System.Math.Abs(Lighthouse.X - cenX) < Geography.Half - 0.5 && System.Math.Abs(Lighthouse.Z - cenZ) < Geography.Half - 0.5;
            float opacity = (float)Lighthouse.BeamOpacity(night);
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c != beamPivot) c.gameObject.SetActive(on);
            }
            // el haz llega 9 m más allá: puede verse aunque la torre se haya quedado fuera
            beamPivot.gameObject.SetActive(opacity > 0.001f);
            // rotation.y de three gira +x hacia −z; con la z de Unity invertida es el giro contrario
            beamPivot.localRotation = Quaternion.Euler(0, (float)(-Lighthouse.BeamAngle(t) * Mathf.Rad2Deg), 0);
            if (beam != null) beam.SetColor(BaseColorId, new Color(BeamColor.r, BeamColor.g, BeamColor.b, opacity));
            // SetColor pasa de gamma a lineal: se le da el color ya escalado en lineal, vuelto a gamma
            if (lamp != null) lamp.SetColor(EmissionId, (Glow.linear * (float)Lighthouse.LampGlow(night)).gamma);
        }
    }
}
