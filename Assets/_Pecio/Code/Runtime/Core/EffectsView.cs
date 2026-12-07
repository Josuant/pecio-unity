// Pecio — los efectos pequeños en pantalla (main.js: foam, bubbles, tapRing, dRing, dArrow): la espuma de la
// estela, las burbujas del casco, el anillo dorado donde tocaste y el anillo y la flecha que marcan al buzo en el
// fondo (rojo con poco aire). Lee Effects y DiverSim; piezas provisionales con el material aditivo del destello.
using Pecio.Core.Logic;
using Pecio.Diver.Logic;
using Pecio.World;
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.Core
{
    public sealed class EffectsView : MonoBehaviour
    {
        [Tooltip("Sin luz y transparente (el del destello): se tiñe con _BaseColor y su alfa.")]
        [SerializeField] Material material;

        static readonly Color FoamColor = new Color(1, 1, 1, 0.34f), BubbleColor = new Color(0.91f, 0.98f, 1, 0.7f),
            TapColor = new Color(0.94f, 0.83f, 0.57f), RingOk = new Color(0.5f, 0.88f, 0.83f), RingLow = new Color(1, 0.48f, 0.36f),
            ArrowColor = new Color(0.95f, 0.76f, 0.34f);

        Transform[] foam, bubbles;
        MeshRenderer[] foamR;
        Transform tap, ring, arrow;
        MeshRenderer tapR, ringR;
        bool lowAir;

        void Awake()
        {
            var disc = ProtoMeshes.Ring(0, 0.32f, 10);
            var bubble = Sphere();
            foam = new Transform[Effects.FoamCount];
            var foamRoot = Group("Espuma");
            foamR = new MeshRenderer[foam.Length];
            for (int i = 0; i < foam.Length; i++) { foam[i] = Piece("Mancha", foamRoot, disc, FoamColor); foamR[i] = foam[i].GetComponent<MeshRenderer>(); }
            bubbles = new Transform[Effects.BubbleCount];
            var bubRoot = Group("Burbujas");
            for (int i = 0; i < bubbles.Length; i++) bubbles[i] = Piece("Burbuja", bubRoot, bubble, BubbleColor);

            tap = Piece("Anillo del toque", transform, ProtoMeshes.Ring(0.55f, 0.7f, 40), TapColor);
            tapR = tap.GetComponent<MeshRenderer>();
            ring = Piece("Anillo del buzo", transform, ProtoMeshes.Ring(0.62f, 0.8f, 40), RingOk);
            ringR = ring.GetComponent<MeshRenderer>();
            arrow = Piece("Flecha del buzo", transform, Triangle(), ArrowColor);
            arrow.localScale = Vector3.one * 1.15f;
        }

        Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        Transform Piece(string name, Transform parent, Mesh mesh, Color c)
        {
            var r = ProtoMeshes.MeshObject(name, parent, mesh, material);
            ProtoMeshes.Tint(r, c);
            r.gameObject.SetActive(false);
            return r.transform;
        }

        static Mesh Sphere()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return m;
        }

        /// <summary>La flecha del prototipo (un triángulo con la punta abajo), de 1 m de lado, en el plano XY.</summary>
        static Mesh Triangle()
        {
            var m = new Mesh { name = "Flecha" };
            m.vertices = new[] { new Vector3(-0.34f, 0.28f, 0), new Vector3(0.34f, 0.28f, 0), new Vector3(0, -0.28f, 0) };
            m.triangles = new[] { 0, 1, 2, 2, 1, 0 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Coloca las partículas, el anillo del toque y la marca del buzo. airLow: menos del 25 % de aire.</summary>
        public void Tick(Effects fx, DiverSim diver, double t, double cenX, double cenZ, UnityEngine.Camera cam, bool airLow)
        {
            if (foam == null) return;
            for (int i = 0; i < foam.Length; i++)
            {
                var p = fx.Foam.P[i];
                bool on = p.Alive && Inside(p.X, p.Z, cenX, cenZ);
                Show(foam[i], on);
                if (!on) continue;
                float s = (float)Effects.FoamScale(p);
                foam[i].localPosition = ProtoSpace.ToUnity(p.X, Waves.Height(p.X, p.Z, t) + 0.03, p.Z);
                foam[i].localScale = new Vector3(s, 1, s);
                // suavizada para el estilo anime (la estela de verdad la dibuja el agua): más tenue que en el prototipo
                // (0,55) y se apaga a lo largo de su vida en vez de desaparecer de golpe
                float k = (float)(p.Age / p.Max);
                var c = FoamColor;
                c.a *= (1 - k) * (1 - k);
                ProtoMeshes.Tint(foamR[i], c);
            }
            for (int i = 0; i < bubbles.Length; i++)
            {
                var p = fx.Bubbles.P[i];
                bool on = p.Alive && Inside(p.X, p.Z, cenX, cenZ);
                Show(bubbles[i], on);
                if (!on) continue;
                bubbles[i].localPosition = ProtoSpace.ToUnity(p.X, p.Y, p.Z);
                bubbles[i].localScale = Vector3.one * (float)(p.S0 * 0.1);
            }

            float op = (float)fx.TapOpacity;
            Show(tap, op > 0);
            if (op > 0)
            {
                tap.localPosition = ProtoSpace.ToUnity(fx.TapX, fx.TapY, fx.TapZ);
                tap.localScale = Vector3.one * (float)fx.TapScale;
                ProtoMeshes.Tint(tapR, new Color(TapColor.r, TapColor.g, TapColor.b, op));
            }

            bool down = diver.State == DiverState.Dive || diver.State == DiverState.Down;
            Show(ring, down); Show(arrow, down);
            if (!down) return;
            ring.localPosition = ProtoSpace.ToUnity(diver.X, Seabed.HeightAt(diver.X, diver.Z) + 0.06, diver.Z);
            ring.localScale = Vector3.one * (float)(1 + 0.12 * System.Math.Sin(t * 4));
            if (airLow != lowAir || !ringTinted) { lowAir = airLow; ringTinted = true; ProtoMeshes.Tint(ringR, new Color((airLow ? RingLow : RingOk).r, (airLow ? RingLow : RingOk).g, (airLow ? RingLow : RingOk).b, 0.85f)); }
            arrow.localPosition = ProtoSpace.ToUnity(diver.X, diver.Y + 1.85 + System.Math.Sin(t * 3) * 0.15, diver.Z);
            if (cam != null) arrow.rotation = cam.transform.rotation;
        }

        bool ringTinted;

        static bool Inside(double x, double z, double cenX, double cenZ) =>
            System.Math.Abs(x - cenX) < Geography.Half && System.Math.Abs(z - cenZ) < Geography.Half;

        static void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
