// Pecio — los tesoros del fondo en escena: un modelo provisional por pieza (forma y color según el tesoro),
// el montículo de arena de los enterrados y el destello que los delata, más fuerte de noche y latiendo con el eco del
// sonar, y el anillo del sonar que se abre sobre el agua (main.js: spawnItem, updateItems, sonarRing).
// Lee TreasureField. Si en «models» hay uno cuyo nombre es el del objeto (Art/Models/Treasures/<Objeto>, ver
// TreasureModels), se usa ese, ajustado al tamaño que tenía en el prototipo; si no, la pieza provisional.
using System.Collections.Generic;
using Pecio.Data;
using Pecio.Treasure.Logic;
using Pecio.World;
using Pecio.World.Logic;
using UnityEngine;
using static Pecio.World.Logic.PMath;

namespace Pecio.Treasure
{
    public sealed class TreasureView : MonoBehaviour
    {
        [SerializeField] Material itemMaterial;
        [SerializeField] Material moundMaterial;
        [Tooltip("Sin luz y aditivo: el destello.")]
        [SerializeField] Material glintMaterial;
        [Tooltip("Modelos de verdad (Art/Models/Treasures). Cada uno se llama como su objeto: «Cofre» para «cofre».")]
        [SerializeField] GameObject[] models;

        sealed class Entry
        {
            public Transform Root, Model, Mound, Glint;
            public Renderer GlintRenderer;
            public float BaseY;
        }

        readonly Dictionary<WorldItem, Entry> entries = new Dictionary<WorldItem, Entry>();
        TreasureField field;
        ItemCatalog catalog;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color GlintColor = new Color(1f, 0.85f, 0.56f), SonarColor = new Color(0.56f, 0.97f, 1f);
        MeshRenderer sonarRing;

        public void Bind(TreasureField f, ItemCatalog c)
        {
            if (field != null) { field.Added -= Add; field.Removed -= Remove; field.Changed -= Refresh; }
            field = f; catalog = c;
            mpb ??= new MaterialPropertyBlock();
            foreach (var e in entries.Values) Destroy(e.Root.gameObject);
            entries.Clear();
            foreach (var it in f.Items) Add(it);
            f.Added += Add; f.Removed += Remove; f.Changed += Refresh;
        }

        void OnDestroy()
        {
            if (field != null) { field.Added -= Add; field.Removed -= Remove; field.Changed -= Refresh; }
        }

        // ---------------------------------------------------------------- crear

        void Add(WorldItem it)
        {
            var root = new GameObject(it.Id).transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(ProtoSpace.ToUnity(it.X, it.Y, it.Z), ProtoSpace.Yaw(it.Rotation));

            var model = new GameObject("Modelo").transform;
            model.SetParent(root, false);
            model.localScale = Vector3.one * (float)(it.Scale / TreasureField.DefaultScale);
            BuildModel(it.Id, model);

            var mound = Part(PrimitiveType.Sphere, "Montículo", root, moundMaterial, Color.white);
            mound.localScale = new Vector3(1.4f, 0.42f, 1.4f);
            mound.localPosition = Vector3.zero;

            var glint = Part(PrimitiveType.Sphere, "Destello", null, glintMaterial, GlintColor);
            glint.SetParent(transform, false);
            glint.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var e = new Entry { Root = root, Model = model, Mound = mound, Glint = glint, GlintRenderer = glint.GetComponent<Renderer>(), BaseY = (float)it.Y };
            entries[it] = e;
            Refresh(it);
        }

        void Remove(WorldItem it)
        {
            if (!entries.TryGetValue(it, out var e)) return;
            Destroy(e.Root.gameObject); Destroy(e.Glint.gameObject);
            entries.Remove(it);
        }

        void Refresh(WorldItem it)
        {
            if (!entries.TryGetValue(it, out var e)) return;
            e.Root.gameObject.SetActive(!it.Hidden);
            e.Model.gameObject.SetActive(!it.Buried);
            bool mound = it.Buried && it.MoundScale > 0;
            e.Mound.gameObject.SetActive(mound);
            if (mound) e.Mound.localScale = new Vector3(1.4f, 0.42f, 1.4f) * (float)it.MoundScale;
        }

        // ---------------------------------------------------------------- cada fotograma

        /// <summary>
        /// Destellos y vaivén (main.js: updateItems). cenX/cenZ: centro del bloque del diorama; night: cuánto es de noche
        /// (0–1), que aviva y enfría los destellos.
        /// </summary>
        public void Tick(double t, double cenX, double cenZ, double night = 0)
        {
            if (field == null) return;
            var tint = new Color(1, (float)(0.96 - night * 0.2), (float)(0.85 + night * 0.15));
            foreach (var kv in entries)
            {
                var it = kv.Key; var e = kv.Value;
                bool inWin = System.Math.Abs(it.X - cenX) < Geography.Half - 0.3 && System.Math.Abs(it.Z - cenZ) < Geography.Half - 0.3;
                // fuera de la vitrina no se ve (en el prototipo lo recortan los planos de fx.js)
                bool inBlock = System.Math.Abs(it.X - cenX) < Geography.Half && System.Math.Abs(it.Z - cenZ) < Geography.Half;
                bool rootOn = !it.Hidden && inBlock;
                if (e.Root.gameObject.activeSelf != rootOn) e.Root.gameObject.SetActive(rootOn);
                bool show = !it.Hidden && inWin;
                if (e.Glint.gameObject.activeSelf != show) e.Glint.gameObject.SetActive(show);
                if (!show) continue;

                double depth = -it.Y;
                double vis = (it.Buried ? 0.15 : 1) * (1 - Smooth(4, 12, depth) * 0.6) + night * 0.4;
                double tw = System.Math.Pow(System.Math.Max(0, System.Math.Sin(t * 1.7 + it.Phase)), 6);
                double so = it.Sonar > 0 ? 0.6 + 0.4 * System.Math.Sin(t * 8) : 0;
                float opacity = (float)Clamp(tw * vis + so, 0, 1);
                e.Glint.position = ProtoSpace.ToUnity(it.X, it.Y + 0.55, it.Z);
                e.Glint.localScale = Vector3.one * (float)(0.7 + tw * 0.8 + so * 0.6) * 0.32f;
                mpb.SetColor(BaseColor, new Color(GlintColor.r * tint.r, GlintColor.g * tint.g, GlintColor.b * tint.b, opacity));
                e.GlintRenderer.SetPropertyBlock(mpb);

                if (!it.Buried)
                {
                    var p = e.Root.position;
                    p.y = e.BaseY + 0.02f + Mathf.Sin((float)(t * 0.8 + it.Phase)) * 0.015f;
                    e.Root.position = p;
                }
            }
        }

        /// <summary>El anillo del sonar: se abre desde (x, z) y se apaga en 2,6 s (main.js: sonarRing).</summary>
        public void TickSonar(double t, double x, double z, double age, double fadeSeconds = 2.6)
        {
            if (sonarRing == null)
            {
                if (glintMaterial == null) return;
                sonarRing = ProtoMeshes.MeshObject("Anillo del sonar", transform, ProtoMeshes.Ring(0.94f, 1f, 72), glintMaterial);
            }
            bool show = age < fadeSeconds;
            if (sonarRing.gameObject.activeSelf != show) sonarRing.gameObject.SetActive(show);
            if (!show) return;
            sonarRing.transform.localPosition = ProtoSpace.ToUnity(x, Waves.Height(x, z, t) + 0.05, z);
            sonarRing.transform.localScale = Vector3.one * (float)(1 + age * 9);
            mpb ??= new MaterialPropertyBlock();
            mpb.SetColor(BaseColor, new Color(SonarColor.r, SonarColor.g, SonarColor.b, (float)((1 - age / fadeSeconds) * 0.8)));
            sonarRing.SetPropertyBlock(mpb);
        }

        // ---------------------------------------------------------------- modelos provisionales

        void BuildModel(string id, Transform parent)
        {
            catalog.TryGet(id, out var def);
            int w = def?.GridW ?? 1, h = def?.GridH ?? 1;
            if (models != null)
                foreach (var m in models)
                    if (m != null && TreasureModels.Matches(id, m.name)) { PlaceModel(m, parent, (float)TreasureModels.Length(id, w, h), TreasureModels.Lies(id)); return; }
            var c = ColorOf(id, def);
            switch (id)
            {
                case "doblones":
                    for (int i = 0; i < 3; i++) Place(Part(PrimitiveType.Cylinder, "Moneda", parent, itemMaterial, c), (i - 1) * 0.12f, 0.03f + i * 0.04f, (i % 2) * 0.08f, 0.3f, 0.02f, 0.3f);
                    break;
                case "perla": case "perla_negra":
                    Place(Part(PrimitiveType.Sphere, "Perla", parent, itemMaterial, c), 0, 0.12f, 0, 0.24f, 0.24f, 0.24f);
                    break;
                case "rubi": case "zafiro": case "esmeralda":
                    var gem = Part(PrimitiveType.Cube, "Gema", parent, itemMaterial, c);
                    Place(gem, 0, 0.15f, 0, 0.2f, 0.2f, 0.2f); gem.localRotation = Quaternion.Euler(45, 0, 45);
                    break;
                case "lingote":
                    Place(Part(PrimitiveType.Cube, "Lingote", parent, itemMaterial, c), 0, 0.1f, 0, 0.8f, 0.2f, 0.35f);
                    break;
                case "botella":
                    var b = Part(PrimitiveType.Capsule, "Botella", parent, itemMaterial, c);
                    Place(b, 0, 0.14f, 0, 0.26f, 0.38f, 0.26f); b.localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "corona": case "caliz": case "brujula": case "mascara":
                    Place(Part(PrimitiveType.Cylinder, "Pieza", parent, itemMaterial, c), 0, 0.1f * h, 0, 0.34f * w, 0.1f * h, 0.34f * w);
                    break;
                default:
                    Place(Part(PrimitiveType.Cube, "Pieza", parent, itemMaterial, c), 0, 0.12f * h, 0, 0.36f * w, 0.24f * h, 0.36f * h);
                    break;
            }
        }

        /// <summary>El modelo de verdad: su lado más largo en horizontal mide «length», tumbado si «lie», y su base queda en el suelo.</summary>
        static void PlaceModel(GameObject prefab, Transform parent, float length, bool lie)
        {
            // se mide suelto, en el origen, con el giro y la escala que trae la raíz del FBX (y tumbado si toca)
            var rot = (lie ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity) * prefab.transform.localRotation;
            var m = Instantiate(prefab, Vector3.zero, rot);
            m.name = prefab.name;
            var rs = m.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { m.transform.SetParent(parent, false); return; }
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = length / Mathf.Max(1e-4f, Mathf.Max(b.size.x, b.size.z));
            var c = b.center;
            m.transform.SetParent(parent, false);
            m.transform.localRotation = rot;
            m.transform.localScale = prefab.transform.localScale * k;
            m.transform.localPosition = new Vector3(-c.x, -b.min.y, -c.z) * k;
            foreach (var col in m.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        static void Place(Transform t, float x, float y, float z, float sx, float sy, float sz)
        {
            t.localPosition = ProtoSpace.Local(x, y, z);
            t.localScale = new Vector3(sx, sy, sz);
        }

        Transform Part(PrimitiveType type, string name, Transform parent, Material m, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>()); // los clics del buzo van contra el fondo, no contra los tesoros
            if (parent != null) go.transform.SetParent(parent, false);
            var r = go.GetComponent<MeshRenderer>();
            if (m != null) r.sharedMaterial = m;
            if (c != Color.white)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColor, c);
                r.SetPropertyBlock(block);
            }
            return go.transform;
        }

        static Color ColorOf(string id, ItemDef def)
        {
            switch (id)
            {
                case "perla": return new Color(0.95f, 0.93f, 0.88f);
                case "perla_negra": return new Color(0.18f, 0.16f, 0.22f);
                case "rubi": return new Color(0.82f, 0.13f, 0.2f);
                case "zafiro": return new Color(0.15f, 0.27f, 0.8f);
                case "esmeralda": return new Color(0.12f, 0.62f, 0.35f);
                case "idolo": return new Color(0.3f, 0.65f, 0.48f);
                case "lingote": return new Color(0.78f, 0.8f, 0.83f);
                case "brujula": return new Color(0.72f, 0.54f, 0.23f);
                case "botella": return new Color(0.25f, 0.56f, 0.42f);
                case "bota": return new Color(0.29f, 0.23f, 0.17f);
                case "concrecion": return new Color(0.49f, 0.45f, 0.4f);
                case "cofre": return new Color(0.42f, 0.27f, 0.15f);
            }
            if (def == null) return Color.gray;
            if (def.SetId == "anfora") return new Color(0.71f, 0.4f, 0.23f);
            if (def.SetId == "carta") return new Color(0.9f, 0.83f, 0.64f);
            return def.Category == ItemCategory.GoldSilver ? new Color(0.91f, 0.72f, 0.29f) : new Color(0.6f, 0.6f, 0.6f);
        }
    }
}
