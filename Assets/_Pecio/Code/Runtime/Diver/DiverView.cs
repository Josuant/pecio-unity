// Pecio — el buzo en escena: el modelo de verdad (Art/Models/Diver, de Meshy, con esqueleto) con la animación de caminar
// llevada al paso de la simulación, o si no lo hay el provisional (casco de latón y traje, models.js: buildDiver) con las
// piernas que se mueven con el paso; y la manguera desde el pescante hasta la espalda (main.js: la curva de updateDiver).
using Pecio.Diver.Logic;
using Pecio.World;
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.Diver
{
    public sealed class DiverView : MonoBehaviour
    {
        [SerializeField] Material suitMaterial;
        [SerializeField] Material brassMaterial;
        [SerializeField] LineRenderer hose;
        [SerializeField] int hoseSegments = 24;
        [Tooltip("El modelo del buzo (Art/Models/Diver), con esqueleto. Vacío: el provisional de piezas.")]
        [SerializeField] GameObject buzoModel;
        [Tooltip("La animación de caminar (un ciclo: un paso de cada pie); se reproduce al ritmo de DiverSim.Walk.")]
        [SerializeField] AnimationClip walkClip;
        [Tooltip("Giro en grados para que el modelo mire hacia delante (los personajes con esqueleto de Meshy miran hacia atrás).")]
        [SerializeField] float modelYaw = 180f;
        [Tooltip("De dónde sale la manguera con el modelo de verdad (coordenadas locales del prototipo).")]
        [SerializeField] Vector3 modelBack = new Vector3(0, 0.95f, -0.22f);

        Transform model, legL, legR;
        AnimationState walk;
        readonly Vector3[] ctrl = new Vector3[4];
        Vector3[] pts;

        void Awake()
        {
            model = new GameObject("Modelo").transform;
            model.SetParent(transform, false);
            if (buzoModel != null) BuildModel();
            else BuildPlaceholder();
            pts = new Vector3[hoseSegments + 1];
            if (hose != null) { hose.positionCount = pts.Length; hose.useWorldSpace = true; hose.enabled = false; }
            gameObject.SetActive(false);
        }

        void BuildModel()
        {
            var m = Instantiate(buzoModel, model, false);
            m.name = buzoModel.name;
            m.transform.localRotation = Quaternion.Euler(0, modelYaw, 0) * buzoModel.transform.localRotation;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (walkClip == null) return;
            var anim = m.GetComponent<Animation>() ?? m.AddComponent<Animation>();
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            anim.AddClip(walkClip, "caminar");
            walk = anim["caminar"];
            walk.wrapMode = WrapMode.Loop;
            walk.speed = 0; // el tiempo lo pone Apply, al paso de la simulación
            anim.Play("caminar");
        }

        void BuildPlaceholder()
        {
            Part(PrimitiveType.Sphere, "Casco", 0, 0.78f, 0, 0.44f, 0.44f, 0.44f, brassMaterial, model);
            Part(PrimitiveType.Cylinder, "Gola", 0, 0.6f, 0, 0.46f, 0.04f, 0.46f, brassMaterial, model);
            Part(PrimitiveType.Cube, "Mirilla", 0, 0.8f, 0.2f, 0.18f, 0.18f, 0.04f, suitMaterial, model);
            Part(PrimitiveType.Capsule, "Cuerpo", 0, 0.38f, 0, 0.38f, 0.22f, 0.3f, suitMaterial, model);
            legL = Leg("Pierna izquierda", -0.1f); legR = Leg("Pierna derecha", 0.1f);
        }

        Transform Leg(string name, float x)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(model, false);
            pivot.localPosition = ProtoSpace.Local(x, 0.3f, 0);
            Part(PrimitiveType.Cube, "Pierna", 0, -0.15f, 0, 0.11f, 0.3f, 0.12f, suitMaterial, pivot);
            return pivot;
        }

        /// <summary>Coloca al buzo y la manguera. davit: dónde cuelga la manguera, en coordenadas del prototipo.</summary>
        public void Apply(DiverSim s, (double X, double Y, double Z) davit)
        {
            bool show = s.InWater;
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (hose != null) hose.enabled = show;
            if (!show) return;

            transform.SetPositionAndRotation(ProtoSpace.ToUnity(s.X, s.Y, s.Z), ProtoSpace.Yaw(s.Yaw));
            if (walk != null)
            {
                // Walk avanza 9 rad/s al andar; un ciclo del clip (paso izquierdo y derecho) es una vuelta de su seno
                walk.normalizedTime = Mathf.Repeat((float)(s.Walk / (2 * System.Math.PI)), 1f);
            }
            else if (legL != null)
            {
                float swing = Mathf.Sin((float)s.Walk) * 0.5f * Mathf.Rad2Deg;
                // rotation.x del prototipo: con z invertida, el signo cambia
                legL.localRotation = Quaternion.AngleAxis(-swing, Vector3.right);
                legR.localRotation = Quaternion.AngleAxis(swing, Vector3.right);
            }

            if (hose == null) return;
            // la curva de main.js: pescante, medio metro por debajo, un punto que cuelga a mitad y la espalda
            Vector3 dv = ProtoSpace.ToUnity(davit), back = transform.TransformPoint(buzoModel != null ? ProtoSpace.Local(modelBack.x, modelBack.y, modelBack.z) : ProtoSpace.Local(0, 0.5f, -0.18f));
            float sag = 0.6f + new Vector2(dv.x - back.x, dv.z - back.z).magnitude * 0.08f;
            ctrl[0] = dv;
            ctrl[1] = dv + Vector3.down * 0.6f;
            var mid = new Vector3((dv.x + back.x) / 2, Mathf.Min(dv.y, back.y) - sag, (dv.z + back.z) / 2);
            // en el prototipo la comba se mete bajo la arena; aquí se queda apoyada encima
            var (mx, mz) = ProtoSpace.FromUnity(mid);
            mid.y = Mathf.Max(mid.y, (float)Seabed.HeightAt(mx, mz) + 0.12f);
            ctrl[2] = mid;
            ctrl[3] = back;
            for (int i = 0; i <= hoseSegments; i++) pts[i] = CatmullRom(ctrl, (float)i / hoseSegments);
            hose.SetPositions(pts);
        }

        /// <summary>Catmull-Rom centrípeta por 4 puntos, como THREE.CatmullRomCurve3 (abierta).</summary>
        static Vector3 CatmullRom(Vector3[] p, float t)
        {
            int n = p.Length - 1;
            float f = t * n;
            int i = Mathf.Min(Mathf.FloorToInt(f), n - 1);
            float u = f - i;
            Vector3 p0 = i > 0 ? p[i - 1] : 2 * p[0] - p[1], p1 = p[i], p2 = p[i + 1], p3 = i + 2 <= n ? p[i + 2] : 2 * p[n] - p[n - 1];
            float d01 = Mathf.Max(Mathf.Sqrt((p1 - p0).magnitude), 1e-4f), d12 = Mathf.Max(Mathf.Sqrt((p2 - p1).magnitude), 1e-4f), d23 = Mathf.Max(Mathf.Sqrt((p3 - p2).magnitude), 1e-4f);
            Vector3 t1 = ((p1 - p0) / d01 - (p2 - p0) / (d01 + d12) + (p2 - p1) / d12) * d12;
            Vector3 t2 = ((p2 - p1) / d12 - (p3 - p1) / (d12 + d23) + (p3 - p2) / d23) * d12;
            float u2 = u * u, u3 = u2 * u;
            return (2 * u3 - 3 * u2 + 1) * p1 + (u3 - 2 * u2 + u) * t1 + (-2 * u3 + 3 * u2) * p2 + (u3 - u2) * t2;
        }

        static void Part(PrimitiveType type, string name, float x, float y, float z, float sx, float sy, float sz, Material m, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = ProtoSpace.Local(x, y, z);
            go.transform.localScale = new Vector3(sx, sy, sz);
            if (m != null) go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
