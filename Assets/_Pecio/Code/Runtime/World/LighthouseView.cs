// Pecio — el faro de Puerto Albor (world.js: buildDecor, «faro» y «linterna del faro + haz»; main.js: applyDay y el
// giro en updateCreatures). La torre de cinco tramos rojos y blancos, la galería, los cuatro postes, el tejado, la
// linterna que brilla más de noche y el haz que gira. Las medidas y los colores son los del prototipo.
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.World
{
    public sealed class LighthouseView : MonoBehaviour
    {
        [Tooltip("Iluminado y blanco: cada pieza se tiñe con _BaseColor.")]
        [SerializeField] Material material;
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

            Color white = ProtoMeshes.Hex("#f4efe6"), red = ProtoMeshes.Hex("#c8432f"), dark = ProtoMeshes.Hex("#2f3a3a");
            for (int i = 0; i < 5; i++)
                Piece($"Tramo {i + 1}", ProtoMeshes.Cylinder(0.46f - i * 0.04f - 0.04f, 0.46f - i * 0.04f, 0.6f, 14), 0.3f + i * 0.6f, i % 2 == 1 ? red : white);
            Piece("Galería", ProtoMeshes.Cylinder(0.42f, 0.42f, 0.08f, 14), 3.04f, dark);
            Piece("Tejado", ProtoMeshes.Cylinder(0, 0.36f, 0.45f, 14), 3.75f, red);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f;
                // (cos a, sin a) del prototipo: z de Unity invertida
                var post = Piece($"Poste {i + 1}", ProtoMeshes.Cylinder(0.025f, 0.025f, 0.45f, 4), 3.3f, dark);
                post.localPosition += new Vector3(Mathf.Cos(a) * 0.26f, 0, -Mathf.Sin(a) * 0.26f);
            }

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

        Transform Piece(string name, Mesh mesh, float y, Color c)
        {
            var r = ProtoMeshes.MeshObject(name, root, mesh, material);
            r.shadowCastingMode = ShadowCastingMode.On;
            ProtoMeshes.Tint(r, c);
            r.transform.localPosition = new Vector3(0, y, 0);
            return r.transform;
        }

        /// <summary>
        /// Cada fotograma: el haz gira, la linterna brilla según la noche y el haz solo se ve de noche. Fuera de la vitrina
        /// (centro cenX, cenZ) la torre no se ve; el haz lo recorta su sombreador.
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
