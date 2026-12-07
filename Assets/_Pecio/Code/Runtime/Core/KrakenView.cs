// Pecio — el combate con el kraken en pantalla (KrakenFight): el kraken de Meshy que sale de la sima con los
// tentáculos ondulando (Pecio/Model con _Wobble: los alza para lanzar y se encoge al recibir), los erizos que vuelan
// con su aro de aviso en el agua, las balas del cañón, el tentáculo que avisa y golpea, y el cañón de bronce en la proa
// de la barca, que apunta al kraken y retrocede al disparar. Lo de la guarida usa copias de los materiales con
// PECIO_LAIR (se recorta a su bloque).
using System.Collections.Generic;
using Pecio.Core.Logic;
using Pecio.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Core
{
    public sealed class KrakenView : MonoBehaviour
    {
        [SerializeField] GameObject krakenModel;
        [SerializeField] GameObject urchinModel;
        [SerializeField] GameObject cannonModel;
        [Tooltip("Material de los efectos (los aros de aviso), el mismo que EffectsView.")]
        [SerializeField] Material fxMaterial;
        [Tooltip("Alto del kraken (m) y giro para que mire con los ojos hacia la barca.")]
        [SerializeField] float krakenHeight = 8.5f;
        [SerializeField] float krakenYaw = 0;
        [Tooltip("Largo del cañón (m), su giro para que la boca mire al frente y dónde va en la barca.")]
        [SerializeField] float cannonLength = 1.05f;
        [SerializeField] float cannonYaw = 90;
        [SerializeField] Vector3 cannonOffset = new Vector3(0, 0.42f, 0.55f);

        static readonly int WobbleId = Shader.PropertyToID("_Wobble"), WobbleCId = Shader.PropertyToID("_WobbleC"),
            EmissionId = Shader.PropertyToID("_EmissionColor"), BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color WarnColor = new Color(1f, 0.42f, 0.28f), BallWarn = new Color(0.98f, 0.9f, 0.62f);

        Transform kraken, cannon, cannonPivot, tentacle;
        readonly List<Material> krakenMats = new List<Material>();
        float krakenSize = 1, krakenBaseY;
        readonly List<Transform> urchins = new List<Transform>(), balls = new List<Transform>(), rings = new List<Transform>();
        readonly List<MeshRenderer> ringR = new List<MeshRenderer>();
        Material urchinMat, ballMat;
        Mesh ringMesh;
        float cannonUp;

        static Material Lair(Material m)
        {
            var c = new Material(m) { name = m.name + " (guarida)" };
            c.EnableKeyword("PECIO_LAIR");
            if (c.HasProperty("_Clip")) c.SetFloat("_Clip", 1);
            return c;
        }

        void Awake()
        {
            if (krakenModel != null)
            {
                kraken = new GameObject("Kraken").transform;
                kraken.SetParent(transform, false);
                var m = Instantiate(krakenModel, kraken, false);
                m.name = krakenModel.name;
                var b = Measure(krakenModel);
                float k = krakenHeight / Mathf.Max(1e-3f, b.size.y);
                krakenSize = Mathf.Max(b.size.x, b.size.z) * k;
                var spin = Quaternion.Euler(0, krakenYaw, 0);
                m.transform.localRotation = spin * krakenModel.transform.localRotation;
                m.transform.localScale = krakenModel.transform.localScale * k;
                // el centro del cuerpo en el origen del soporte, a media altura
                m.transform.localPosition = spin * new Vector3(-b.center.x, -b.center.y, -b.center.z) * k;
                krakenBaseY = b.size.y * k * 0.5f;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) { mats[i] = Lair(mats[i]); krakenMats.Add(mats[i]); }
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
                kraken.gameObject.SetActive(false);

                // el tentáculo que golpea: una cápsula alargada con la piel del kraken
                var tg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                tg.name = "Tentáculo";
                Destroy(tg.GetComponent<Collider>());
                if (krakenMats.Count > 0)
                {
                    var tm = new Material(krakenMats[0]) { name = "Tentáculo" };
                    tm.SetVector(WobbleId, Vector4.zero);
                    tg.GetComponent<MeshRenderer>().sharedMaterial = tm;
                }
                tentacle = new GameObject("Latigazo").transform;
                tentacle.SetParent(transform, false);
                tg.transform.SetParent(tentacle, false);
                tg.transform.localPosition = new Vector3(0, 2.2f, 0);
                tg.transform.localScale = new Vector3(0.75f, 2.4f, 0.75f);
                tentacle.gameObject.SetActive(false);
            }
            if (urchinModel != null)
            {
                var r0 = urchinModel.GetComponentInChildren<Renderer>();
                urchinMat = r0 != null ? Lair(r0.sharedMaterial) : null;
                ballMat = urchinMat != null ? new Material(urchinMat) { name = "Bala de cañón" } : null;
                if (ballMat != null)
                {
                    ballMat.SetTexture("_BaseMap", null);
                    ballMat.SetColor(BaseColorId, new Color(0.09f, 0.09f, 0.1f));
                    if (ballMat.HasProperty("_Specular")) ballMat.SetFloat("_Specular", 0.6f);
                }
            }
            ringMesh = ProtoMeshes.Ring(0.78f, 1f, 48);
            if (cannonModel != null) cannonPivot = new GameObject("Cañón (soporte)").transform;
        }

        static Bounds Measure(GameObject prefab)
        {
            var probe = Instantiate(prefab);
            probe.transform.SetPositionAndRotation(Vector3.zero, prefab.transform.localRotation);
            var rs = probe.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            DestroyImmediate(probe);
            return b;
        }

        /// <summary>El cañón, montado en la barca (la primera vez que hace falta).</summary>
        void MountCannon(Transform boat)
        {
            if (cannon != null || cannonModel == null || boat == null) return;
            cannonPivot.SetParent(boat, false);
            cannonPivot.localPosition = cannonOffset;
            cannon = new GameObject("Cañón").transform;
            cannon.SetParent(cannonPivot, false);
            var m = Instantiate(cannonModel, cannon, false);
            m.name = cannonModel.name;
            var b = Measure(cannonModel);
            float k = cannonLength / Mathf.Max(1e-3f, Mathf.Max(b.size.x, b.size.z));
            var spin = Quaternion.Euler(0, cannonYaw, 0);
            m.transform.localRotation = spin * cannonModel.transform.localRotation;
            m.transform.localScale = cannonModel.transform.localScale * k;
            m.transform.localPosition = spin * new Vector3(-b.center.x, -b.min.y, -b.center.z) * k;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
        }

        Transform Pooled(List<Transform> pool, int i, System.Func<Transform> make)
        {
            while (pool.Count <= i) pool.Add(make());
            return pool[i];
        }

        Transform MakeUrchin()
        {
            var h = new GameObject("Erizo").transform;
            h.SetParent(transform, false);
            if (urchinModel == null) return h;
            var m = Instantiate(urchinModel, h, false);
            var b = Measure(urchinModel);
            float k = 0.95f / Mathf.Max(1e-3f, Mathf.Max(b.size.x, b.size.y, b.size.z));
            m.transform.localScale = urchinModel.transform.localScale * k;
            m.transform.localPosition = -b.center * k;
            foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (urchinMat != null) r.sharedMaterial = urchinMat; r.shadowCastingMode = ShadowCastingMode.On; }
            return h;
        }

        Transform MakeBall()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Bala";
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            if (ballMat != null) r.sharedMaterial = ballMat;
            r.shadowCastingMode = ShadowCastingMode.On;
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.36f;
            return go.transform;
        }

        Transform MakeRing()
        {
            var r = ProtoMeshes.MeshObject("Aro de aviso", transform, ringMesh, fxMaterial);
            ringR.Add(r);
            return r.transform;
        }

        /// <summary>
        /// Cada fotograma. «visible»: la guarida está a la vista (el cañón sale en la barca); «boat», el transform de
        /// la barca; t, segundos de juego.
        /// </summary>
        public void Tick(KrakenFight f, bool visible, Transform boat, double t)
        {
            if (f == null) return;
            // el cañón: sube de la cubierta cuando la guarida está cerca y apunta al kraken
            if (visible) MountCannon(boat);
            cannonUp = Mathf.MoveTowards(cannonUp, visible ? 1 : 0, Time.deltaTime * 1.5f);
            if (cannon != null)
            {
                cannonPivot.gameObject.SetActive(cannonUp > 0.01f);
                cannonPivot.localScale = Vector3.one * Mathf.SmoothStep(0, 1, cannonUp);
                cannon.rotation = ProtoSpace.Yaw(f.AimAng);
                cannon.localPosition = cannon.localRotation * new Vector3(0, 0, -0.22f * (float)f.Recoil);
            }

            // el kraken
            if (kraken != null)
            {
                bool on = f.Rise > 0.001 || f.Phase == KrakenPhase.Rising;
                if (kraken.gameObject.activeSelf != on) kraken.gameObject.SetActive(on);
                if (on)
                {
                    float rise = Mathf.SmoothStep(0, 1, (float)f.Rise);
                    float bob = Mathf.Sin((float)t * 1.4f) * 0.18f;
                    float y = Mathf.Lerp(-krakenHeight - 2, krakenBaseY - 2.6f, rise) + bob * rise;
                    var pos = ProtoSpace.ToUnity(f.X, y, f.Z);
                    kraken.localPosition = pos;
                    float lean = (float)f.Curl * 10 - (float)f.Hurt * 8;
                    var rot = ProtoSpace.Yaw(f.Yaw) * Quaternion.Euler(-lean, 0, 0);
                    if (f.Defeated) rot *= Quaternion.Euler(0, 0, (1 - rise) * 40);
                    kraken.localRotation = rot;
                    var center = kraken.position + Vector3.up * (krakenHeight * 0.18f);
                    float hurt = (float)f.Hurt;
                    foreach (var m in krakenMats)
                    {
                        m.SetVector(WobbleId, new Vector4(f.Defeated ? 0.4f : 1, krakenSize, (float)f.Curl, hurt));
                        m.SetVector(WobbleCId, center);
                        m.SetColor(EmissionId, new Color(1f, 0.25f, 0.12f) * (hurt * hurt * 1.6f));
                    }
                }
            }

            // lo que vuela y los aros de aviso
            int nu = 0, nb = 0, nr = 0;
            bool slam = false;
            foreach (var s in f.Shots)
            {
                var p = s.Pos;
                if (s.Kind == ShotKind.Urchin)
                {
                    var u = Pooled(urchins, nu++, MakeUrchin);
                    u.gameObject.SetActive(true);
                    u.localPosition = ProtoSpace.ToUnity(p);
                    u.localRotation = Quaternion.Euler((float)(s.T * 420), (float)(s.T * 260), 0);
                }
                else if (s.Kind == ShotKind.Ball)
                {
                    var bl = Pooled(balls, nb++, MakeBall);
                    bl.gameObject.SetActive(true);
                    bl.localPosition = ProtoSpace.ToUnity(p);
                }
                else if (tentacle != null)
                {
                    // el tentáculo sale del agua junto al aro y, al acabar el aviso, cae de golpe
                    slam = true;
                    float u = (float)s.U;
                    tentacle.gameObject.SetActive(true);
                    float lift = Mathf.SmoothStep(0, 1, Mathf.Min(1, u * 2.2f));
                    float fall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.72f, 1f, u));
                    var from = ProtoSpace.ToUnity(s.X1 + (s.X0 - s.X1) * 0.12, 0, s.Z1 + (s.Z0 - s.Z1) * 0.12);
                    tentacle.localPosition = from + Vector3.down * (1 - lift) * 4.5f;
                    var toward = ProtoSpace.ToUnity(s.X1, 0, s.Z1) - from;
                    var yaw = Quaternion.LookRotation(toward.sqrMagnitude > 1e-4f ? toward.normalized : Vector3.forward);
                    tentacle.localRotation = yaw * Quaternion.Euler(Mathf.Lerp(-12, 85, fall), 0, 0);
                }
                if (s.Kind != ShotKind.Ball || s.U > 0.4)
                {
                    // el aro: aprieta hasta el tamaño del golpe según se acerca
                    var ring = Pooled(rings, nr++, MakeRing);
                    var r = ringR[nr - 1];
                    ring.gameObject.SetActive(true);
                    ring.localPosition = ProtoSpace.ToUnity(s.X1, 0.08, s.Z1);
                    double radius = s.Kind == ShotKind.Tentacle ? KrakenFight.TentacleRadius : s.Kind == ShotKind.Urchin ? KrakenFight.UrchinRadius : 0.6;
                    float grow = (float)(radius * (1.6 - 0.6 * s.U));
                    ring.localScale = new Vector3(grow, 1, grow);
                    var c = s.Kind == ShotKind.Ball ? BallWarn : WarnColor;
                    float blink = s.U > 0.7 ? 0.65f + 0.35f * Mathf.Sin((float)t * 30) : 0.8f;
                    ProtoMeshes.Tint(r, new Color(c.r, c.g, c.b, blink));
                }
            }
            for (int i = nu; i < urchins.Count; i++) urchins[i].gameObject.SetActive(false);
            for (int i = nb; i < balls.Count; i++) balls[i].gameObject.SetActive(false);
            for (int i = nr; i < rings.Count; i++) rings[i].gameObject.SetActive(false);
            if (!slam && tentacle != null && tentacle.gameObject.activeSelf) tentacle.gameObject.SetActive(false);
        }
    }
}
