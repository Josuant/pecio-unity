// Pecio — las botellas a la deriva en escena: la botella tumbada que se mece, dos ondas que se abren a su alrededor
// y las ✕ rojas de los mapas sobre el agua (main.js: spawnBottle, updateBottles; la ✕ va en la carta del prototipo,
// que aún no está: aquí flota sobre el tesoro). Piezas provisionales; lee BottleField.
using System.Collections.Generic;
using Pecio.Treasure.Logic;
using Pecio.World;
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.Treasure
{
    public sealed class BottleView : MonoBehaviour
    {
        [Tooltip("Iluminado y blanco: se tiñe con _BaseColor (botella y ✕).")]
        [SerializeField] Material material;
        [Tooltip("Sin luz y aditivo, como el destello: las ondas.")]
        [SerializeField] Material rippleMaterial;

        sealed class Entry
        {
            public Transform Root, Model;
            public MeshRenderer[] Ripples;
        }

        readonly Dictionary<DriftBottle, Entry> entries = new Dictionary<DriftBottle, Entry>();
        readonly List<Transform> marks = new List<Transform>();
        BottleField field;
        Mesh rippleMesh;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Glass = new Color(0.25f, 0.56f, 0.42f), MarkRed = new Color(0.85f, 0.2f, 0.16f);

        public void Bind(BottleField f)
        {
            if (field != null) { field.Added -= Add; field.Removed -= Remove; }
            field = f;
            mpb ??= new MaterialPropertyBlock();
            rippleMesh ??= ProtoMeshes.Ring(0.42f, 0.5f, 32);
            foreach (var e in entries.Values) Destroy(e.Root.gameObject);
            entries.Clear();
            foreach (var b in f.Bottles) Add(b);
            f.Added += Add; f.Removed += Remove;
        }

        void OnDestroy()
        {
            if (field != null) { field.Added -= Add; field.Removed -= Remove; }
        }

        void Add(DriftBottle b)
        {
            var root = new GameObject("Botella a la deriva").transform;
            root.SetParent(transform, false);
            var model = new GameObject("Modelo").transform;
            model.SetParent(root, false);
            var body = ProtoMeshes.Part(PrimitiveType.Capsule, "Botella", model, material, Glass);
            body.localPosition = new Vector3(0, 0.08f, 0);
            body.localRotation = Quaternion.Euler(0, 0, 90);           // tumbada
            body.localScale = new Vector3(0.2f, 0.3f, 0.2f) * 1.25f;
            var cork = ProtoMeshes.Part(PrimitiveType.Cylinder, "Corcho", model, material, new Color(0.62f, 0.45f, 0.3f));
            cork.localPosition = new Vector3(0.42f, 0.08f, 0); cork.localRotation = Quaternion.Euler(0, 0, 90);
            cork.localScale = new Vector3(0.09f, 0.05f, 0.09f);
            var ripples = new MeshRenderer[2];
            for (int k = 0; k < 2; k++) ripples[k] = ProtoMeshes.MeshObject("Onda", root, rippleMesh, rippleMaterial);
            entries[b] = new Entry { Root = root, Model = model, Ripples = ripples };
        }

        void Remove(DriftBottle b)
        {
            if (!entries.TryGetValue(b, out var e)) return;
            Destroy(e.Root.gameObject);
            entries.Remove(b);
        }

        /// <summary>Vaivén, ondas y ✕ (main.js: updateBottles). Solo se ve lo que cae dentro del bloque del diorama.</summary>
        public void Tick(double t, double cenX, double cenZ)
        {
            if (field == null) return;
            bool InWin(double x, double z) => System.Math.Abs(x - cenX) < Geography.Half - 0.3 && System.Math.Abs(z - cenZ) < Geography.Half - 0.3;

            foreach (var kv in entries)
            {
                var b = kv.Key; var e = kv.Value;
                bool show = InWin(b.X, b.Z);
                if (e.Root.gameObject.activeSelf != show) e.Root.gameObject.SetActive(show);
                if (!show) continue;
                e.Root.localPosition = ProtoSpace.ToUnity(b.X, Waves.Height(b.X, b.Z, t) - 0.05, b.Z);
                // rotation.set(x, y, z) de three.js (orden XYZ), con la z invertida
                float rx = (float)(System.Math.Sin(t * 1.7 + b.Phase) * 0.25), ry = (float)(t * 0.3 + b.Phase), rz = (float)(System.Math.Sin(t * 1.3 + b.Phase) * 0.2);
                e.Model.localRotation = Quaternion.AngleAxis(-rx * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-ry * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(rz * Mathf.Rad2Deg, Vector3.forward);
                for (int k = 0; k < e.Ripples.Length; k++)
                {
                    double ph = (t * 0.6 + b.Phase + k * 0.5) % 1;
                    e.Ripples[k].transform.localScale = Vector3.one * (float)(0.6 + ph * 2.4) * 1.25f;
                    mpb.SetColor(BaseColor, new Color(1, 1, 1, (float)(0.75 * (1 - ph))));
                    e.Ripples[k].SetPropertyBlock(mpb);
                }
            }

            // las ✕ de los mapas: una por marca, reutilizadas
            var list = field.Marks;
            while (marks.Count < list.Count) marks.Add(BuildMark());
            for (int i = 0; i < marks.Count; i++)
            {
                bool show = i < list.Count && InWin(list[i].X, list[i].Z);
                if (marks[i].gameObject.activeSelf != show) marks[i].gameObject.SetActive(show);
                if (!show) continue;
                var m = list[i];
                marks[i].localPosition = ProtoSpace.ToUnity(m.X, Waves.Height(m.X, m.Z, t) + 0.06, m.Z);
            }
        }

        Transform BuildMark()
        {
            var root = new GameObject("✕ del mapa").transform;
            root.SetParent(transform, false);
            for (int k = 0; k < 2; k++)
            {
                var bar = ProtoMeshes.Part(PrimitiveType.Cube, "Trazo", root, material, MarkRed);
                bar.localScale = new Vector3(1.6f, 0.06f, 0.28f);
                bar.localRotation = Quaternion.Euler(0, k == 0 ? 45 : -45, 0);
                bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }
    }
}
