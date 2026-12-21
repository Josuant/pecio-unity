// Pecio — el decorado nuevo en pantalla (WorldDressing y AmbientLife): los modelos de Meshy de Art/Models/Props,
// Trees, Sites y Creatures (árboles que salen del mar, islotes que flotan, ruinas grandes, la mano del Coloso, corales,
// kelp, tortugas y koi de paso). Cada pieza se crea
// la primera vez que entra en la vitrina y luego solo se enciende o se apaga; los materiales Pecio/Model ya se recortan
// a la vitrina. El modelo se mide una vez y se monta con su base en el suelo y el tamaño que pide la pieza. Lo que
// falta (un modelo que aún no está) simplemente no se pone.
using System.Collections.Generic;
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class DressingView : MonoBehaviour
    {
        [Tooltip("Los modelos por nombre (el de su carpeta): CerezoRosa, ColumnaRota, Kelp, Tortuga…")]
        [SerializeField] GameObject[] models;
        [Tooltip("Giro de los animales para que miren hacia delante (los de Meshy miran a −Z; los nadadores, a +X).")]
        [SerializeField] float swimmerYaw = -90;

        sealed class Fit { public GameObject Prefab; public Bounds B; }

        readonly Dictionary<string, Fit> fits = new Dictionary<string, Fit>();
        List<Dressing> pieces;
        GameObject[] made;
        Transform[] swimmers;
        Transform root;
        bool started;

        void Awake()
        {
            root = new GameObject("Piezas").transform;
            root.SetParent(transform, false);
            foreach (var m in models ?? new GameObject[0])
                if (m != null && !fits.ContainsKey(m.name)) fits[m.name] = new Fit { Prefab = m, B = Measure(m) };
            pieces = WorldDressing.Build();
            made = new GameObject[pieces.Count];
            swimmers = new Transform[AmbientLife.Swimmers.Length];
            for (int i = 0; i < swimmers.Length; i++)
            {
                var s = AmbientLife.Swimmers[i];
                if (!fits.ContainsKey(s.Model)) continue;
                var holder = new GameObject($"{s.Model} {i + 1}").transform;
                holder.SetParent(transform, false);
                Place(fits[s.Model], holder, s.Size, false, swimmerYaw, centered: true);
                swimmers[i] = holder;
            }
        }

        /// <summary>Lo que ocupa el modelo tal como viene (con el giro y la escala de la raíz del FBX).</summary>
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

        /// <summary>Pone el modelo bajo «holder» a la medida: el alto o el lado más largo, con la base (o el centro) en el origen.</summary>
        static void Place(Fit f, Transform holder, double size, bool byHeight, float yaw, bool centered = false, double lift = 0)
        {
            var b = f.B;
            float k = (float)size / Mathf.Max(1e-3f, byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z));
            var m = Instantiate(f.Prefab, holder, false);
            m.name = f.Prefab.name;
            var spin = Quaternion.Euler(0, yaw + WorldDressing.ModelYawFix(f.Prefab.name), 0);
            m.transform.localRotation = spin * f.Prefab.transform.localRotation;
            m.transform.localScale = f.Prefab.transform.localScale * k;
            var c = b.center;
            m.transform.localPosition = spin * new Vector3(-c.x, centered ? -c.y : -(b.min.y + (float)lift * b.size.y), -c.z) * k;
            foreach (var col in m.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // las flores del cerezo son casi blancas y la luz del diorama las quema: un rosa que aguante
                if (f.Prefab.name == "CerezoReal") { var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", new Color(0.86f, 0.6f, 0.68f)); r.SetPropertyBlock(mpb); }
            }
        }

        /// <summary>Enciende lo que cae en la vitrina alrededor de (cx, cz) y mueve a los nadadores (t: segundos de juego).</summary>
        public void Tick(double t, double cx, double cz, bool clip)
        {
            if (pieces == null) return;
            double reach = Geography.Half + (clip ? 3 : 30);
            // crear cuesta: al principio todo lo que se ve, y luego unas pocas piezas por fotograma, sin tirones al navegar
            int budget = started ? 6 : int.MaxValue;
            started = true;
            for (int i = 0; i < pieces.Count; i++)
            {
                var d = pieces[i];
                bool on = System.Math.Abs(d.X - cx) < reach + d.Size && System.Math.Abs(d.Z - cz) < reach + d.Size;
                if (on && made[i] == null && budget > 0 && fits.TryGetValue(d.Model, out var f))
                {
                    budget--;
                    var holder = new GameObject(d.Model);
                    holder.transform.SetParent(root, false);
                    holder.transform.localPosition = ProtoSpace.ToUnity(d.X, d.Y, d.Z);
                    Place(f, holder.transform, d.Size, d.ByHeight, (float)(d.Yaw * Mathf.Rad2Deg), lift: d.Lift);
                    made[i] = holder;
                }
                if (made[i] != null && made[i].activeSelf != on) made[i].SetActive(on);
            }
            for (int i = 0; i < swimmers.Length; i++)
            {
                var s = swimmers[i];
                if (s == null) continue;
                var p = AmbientLife.Pose(i, t);
                bool on = AmbientLife.Swims(p) && System.Math.Abs(p.X - cx) < reach && System.Math.Abs(p.Z - cz) < reach;
                if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on);
                if (!on) continue;
                s.localPosition = ProtoSpace.ToUnity(p.X, p.Y, p.Z);
                // un coleteo suave al nadar
                s.localRotation = ProtoSpace.Euler(0, p.Yaw + System.Math.Sin(t * 3.1 + i) * 0.12, 0);
            }
        }
    }
}
