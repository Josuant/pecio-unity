// Pecio — la ciudad en escena: las casas, la plaza, las farolas y las alcantarillas, y lo que les pasa. Cada casa se
// tizna según se quema, lleva sus llamas y su luz, suelta humo o vapor y, si se pierde, se viene abajo.
using System.Collections.Generic;
using Pecio.Dioramas.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Dioramas
{
    public sealed class CityView : MonoBehaviour
    {
        sealed class House
        {
            public Building B;
            public Transform Body;
            public Material Mat, Flame;
            public Renderer FlameRenderer;
            public Light Light;
            public float Top, Smoke, Steam, Fallen, Shake;
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), StrengthId = Shader.PropertyToID("_Strength");
        static readonly Color Stone = MeshKit.Hex("#b9ab95"), Slab = MeshKit.Hex("#cdbfa6"), Avenue = MeshKit.Hex("#ddd0b8"),
            Wood = MeshKit.Hex("#6a4a33"), Glass = MeshKit.Hex("#3d5a6b"), Iron = MeshKit.Hex("#39424a");
        static readonly string[] Walls = { "#f1e3c8", "#eec39a", "#dfe4d8", "#f3d9a4", "#e3a888", "#cfdde2" };
        static readonly string[] Tiles = { "#c8623c", "#b9523a", "#d07a45", "#a94b3c" };
        static readonly string[] Shutters = { "#3f7f86", "#54805a", "#a9483a", "#4a6796" };

        readonly List<House> houses = new List<House>();
        readonly Dictionary<Building, House> byBuilding = new Dictionary<Building, House>();
        Puffs puffs;
        Diorama box;
        float spout;

        /// <summary>El color de cada losa de la calle.</summary>
        public static Color Paint(float x, float z, float y)
        {
            int i = Diorama.Index(x), j = Diorama.Index(z);
            float n = Mathf.Abs(Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.55f) % 1f;
            for (int k = 0; k < Worlds.Sewers.GetLength(0); k++)
            {
                int si = Mathf.Min(Diorama.Index(Worlds.Sewers[k, 0]), Diorama.N - 2), sj = Diorama.Index(Worlds.Sewers[k, 1]);
                if (i >= si && i < si + 2 && j >= sj && j < sj + 2) return Iron;
            }
            var c = Mathf.Abs(x) < Worlds.AvenueHalf ? Avenue : Slab;
            float px = x - (float)Worlds.PlazaX, pz = z - (float)Worlds.PlazaZ;
            float r = Mathf.Max(Mathf.Abs(px), Mathf.Abs(pz));
            if (r < 1.7f) c = Mathf.FloorToInt(r / 0.34f) % 2 == 0 ? MeshKit.Hex("#d99f77") : MeshKit.Hex("#ead9bb");
            return c * (0.9f + n * 0.13f);
        }

        public static Color Earth(float t) => t < 0.1f ? MeshKit.Hex("#a39480") : t < 0.3f ? MeshKit.Hex("#8f6d4c") : t < 0.5f ? MeshKit.Hex("#7d5a40") : t < 0.65f ? MeshKit.Hex("#8a6a50") : t < 0.8f ? MeshKit.Hex("#6b4c3a") : MeshKit.Hex("#5a4238");

        public void Build(CityFire city, Material solid, Material flame, Puffs puffs, GameObject[] trees)
        {
            this.puffs = puffs;
            box = city.Box;
            int n = 0;
            foreach (var b in city.Buildings) { var h = Raise(b, n++, solid, flame); houses.Add(h); byBuilding[b] = h; }
            Dress(solid, trees);
            city.Doused += b => { var h = byBuilding[b]; h.Steam = 1.6f; for (int k = 0; k < 14; k++) puffs.Steam(Around(h, 0.5f), 1.2f); };
            city.Collapsed += b =>
            {
                var h = byBuilding[b]; h.Shake = 1;
                for (int k = 0; k < 26; k++) puffs.Dust(Around(h, Random.value));
            };
        }

        // ---------------------------------------------------------------------------------------------- levantarlas

        /// <summary>Lo que ocupa una casa, ajustado a sus celdas.</summary>
        public static void Footprint(Building b, out float x0, out float x1, out float z0, out float z1)
        {
            x0 = z0 = float.MaxValue; x1 = z1 = float.MinValue;
            float half = (float)Diorama.Cell / 2;
            for (int i = 0; i < Diorama.N; i++)
            {
                float c = (float)Diorama.Center(i);
                if (Mathf.Abs(c - (float)b.X) < b.W / 2) { x0 = Mathf.Min(x0, c - half); x1 = Mathf.Max(x1, c + half); }
                if (Mathf.Abs(c - (float)b.Z) < b.D / 2) { z0 = Mathf.Min(z0, c - half); z1 = Mathf.Max(z1, c + half); }
            }
        }

        House Raise(Building b, int seed, Material solid, Material flame)
        {
            // las paredes, justo en el borde de las celdas que ocupa: el agua llega hasta ellas
            Footprint(b, out float x0, out float x1, out float z0, out float z1);
            float w = x1 - x0, d = z1 - z0, h = (float)b.H;
            var go = new GameObject(b.Tower ? "Torre del reloj" : "Casa " + seed);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3((x0 + x1) / 2, (float)b.Base, (z0 + z1) / 2);

            var kit = new MeshKit();
            float top = b.Tower ? Tower(kit, w, d, h) : Cottage(kit, w, d, h, seed);
            var mat = new Material(solid);
            var body = kit.Make("Cuerpo", go.transform, mat);

            var fm = new Material(flame);
            var fire = new GameObject("Llamas", typeof(MeshFilter), typeof(MeshRenderer));
            fire.transform.SetParent(go.transform, false);
            fire.GetComponent<MeshFilter>().sharedMesh = Flames(w, d, h, top, seed);
            var fr = fire.GetComponent<MeshRenderer>();
            fr.sharedMaterial = fm; fr.shadowCastingMode = ShadowCastingMode.Off; fr.enabled = false;

            var light = new GameObject("Luz del fuego").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.transform.localPosition = new Vector3(0, top + 0.6f, -d * 0.5f);
            light.type = LightType.Point; light.color = new Color(1, 0.5f, 0.16f); light.range = 5.5f; light.intensity = 0; light.shadows = LightShadows.None;
            light.enabled = false;
            return new House { B = b, Body = body.transform, Mat = mat, Flame = fm, FlameRenderer = fr, Light = light, Top = top };
        }

        static float Cottage(MeshKit k, float w, float d, float h, int seed)
        {
            var wall = MeshKit.Hex(Walls[seed * 5 % Walls.Length]);
            var tile = MeshKit.Hex(Tiles[seed * 3 % Tiles.Length]);
            var shut = MeshKit.Hex(Shutters[seed * 7 % Shutters.Length]);
            k.Block(0, 0, 0, w, h, d, wall);
            k.Block(0, 0, 0, w + 0.06f, 0.22f, d + 0.06f, Stone);
            bool alongX = seed % 2 == 0;
            float rise = 0.85f;
            k.Gable(w, h, d, rise, 0.16f, alongX, tile, wall);
            // la chimenea
            k.Block(w * 0.27f, h + 0.1f, d * 0.2f, 0.28f, rise + 0.15f, 0.28f, MeshKit.Hex("#b7795c"));
            k.Block(w * 0.27f, h + rise + 0.25f, d * 0.2f, 0.38f, 0.1f, 0.38f, Stone);
            // puerta y ventanas: las de las dos caras que se ven, y las otras dos por si se gira la cámara
            int floors = Mathf.Max(1, Mathf.FloorToInt((h - 1.35f) / 1.15f) + 1);
            float storey = floors > 1 ? (h - 1.0f - 0.72f) / (floors - 1) : 0;
            for (int f = 1; f < floors; f += 2) k.Block(0, 0.72f + f * storey - 0.32f, 0, w + 0.08f, 0.09f, d + 0.08f, Stone, true); // la imposta
            for (int s = 0; s < 4; s++)
            {
                bool door = s == 0;
                for (int f = 0; f < floors; f++)
                    for (int c = -1; c <= 1; c += 2)
                    {
                        float y = floors == 1 ? h - 1.0f : 0.72f + f * storey;
                        if (door && f == 0 && c < 0) continue;
                        Window(k, s, w, d, c * 0.52f, y, shut, (seed + f + c) % 3 == 0);
                    }
                if (door) Panel(k, s, w, d, -0.52f, 0, 0.52f, 1.05f, 0.05f, Wood);
            }
            return h + rise * 0.55f;
        }

        static float Tower(MeshKit k, float w, float d, float h)
        {
            var wall = MeshKit.Hex("#ead7b4");
            k.Block(0, 0, 0, w, h, d, wall);
            k.Block(0, 0, 0, w + 0.1f, 0.4f, d + 0.1f, Stone);
            k.Block(0, h * 0.55f, 0, w + 0.1f, 0.14f, d + 0.1f, Stone);
            k.Block(0, h - 0.1f, 0, w + 0.24f, 0.22f, d + 0.24f, Stone, true);
            for (int s = 0; s < 4; s++)
            {
                Panel(k, s, w, d, 0, h - 1.25f, 1.0f, 1.0f, 0.05f, MeshKit.Hex("#c9a35a"));
                Panel(k, s, w, d, 0, h - 1.17f, 0.84f, 0.84f, 0.08f, MeshKit.Hex("#fbf6e6"));
                Panel(k, s, w, d, 0, h - 0.76f, 0.07f, 0.34f, 0.1f, Iron);
                Panel(k, s, w, d, 0.11f, h - 0.79f, 0.26f, 0.07f, 0.1f, Iron);
                Panel(k, s, w, d, 0, 1.2f, 0.4f, 0.9f, 0.03f, Glass);
            }
            Panel(k, 0, w, d, 0, 0, 0.7f, 1.0f, 0.06f, Wood);
            // el chapitel
            var tile = MeshKit.Hex("#4f8a8b");
            float y0 = h + 0.12f, o = w / 2 + 0.2f;
            const int rows = 5;
            for (int r = 0; r < rows; r++)
            {
                float a = o * (rows - r) / rows, b = o * (rows - r - 1) / rows, ya = y0 + 1.7f * r / rows, yb = y0 + 1.7f * (r + 1) / rows - 0.03f;
                var c = r % 2 == 0 ? tile : tile * 0.86f;
                k.Quad(new Vector3(-a, ya, -a), new Vector3(-b, yb, -b), new Vector3(b, yb, -b), new Vector3(a, ya, -a), c);
                k.Quad(new Vector3(a, ya, -a), new Vector3(b, yb, -b), new Vector3(b, yb, b), new Vector3(a, ya, a), c);
                k.Quad(new Vector3(a, ya, a), new Vector3(b, yb, b), new Vector3(-b, yb, b), new Vector3(-a, ya, a), c);
                k.Quad(new Vector3(-a, ya, a), new Vector3(-b, yb, b), new Vector3(-b, yb, -b), new Vector3(-a, ya, -a), c);
            }
            k.Block(0, y0 + 1.6f, 0, 0.12f, 0.4f, 0.12f, MeshKit.Hex("#d9b25f"));
            return h + 0.6f;
        }

        /// <summary>Un tablero pegado a la pared s (0 sur, 1 este, 2 norte, 3 oeste), a «u» de su centro y a «y» del suelo.</summary>
        static void Panel(MeshKit k, int s, float w, float d, float u, float y, float pw, float ph, float th, Color c)
        {
            float t = th / 2;
            switch (s)
            {
                case 0: k.Block(u, y, -d / 2 - t, pw, ph, th, c, true); break;
                case 1: k.Block(w / 2 + t, y, u, th, ph, pw, c, true); break;
                case 2: k.Block(-u, y, d / 2 + t, pw, ph, th, c, true); break;
                default: k.Block(-w / 2 - t, y, -u, th, ph, pw, c, true); break;
            }
        }

        static void Window(MeshKit k, int s, float w, float d, float u, float y, Color shutter, bool box)
        {
            Panel(k, s, w, d, u, y - 0.04f, 0.44f, 0.6f, 0.03f, MeshKit.Hex("#f7efe0"));
            Panel(k, s, w, d, u, y, 0.36f, 0.52f, 0.05f, Glass);
            Panel(k, s, w, d, u, y + 0.24f, 0.36f, 0.04f, 0.06f, MeshKit.Hex("#f7efe0"));
            Panel(k, s, w, d, u - 0.29f, y - 0.03f, 0.15f, 0.58f, 0.06f, shutter);
            Panel(k, s, w, d, u + 0.29f, y - 0.03f, 0.15f, 0.58f, 0.06f, shutter);
            if (!box) return;
            Panel(k, s, w, d, u, y - 0.17f, 0.5f, 0.12f, 0.18f, Wood);
            Panel(k, s, w, d, u, y - 0.06f, 0.46f, 0.1f, 0.15f, MeshKit.Hex("#d9536a"));
        }

        static Mesh Flames(float w, float d, float h, float top, int seed)
        {
            var rnd = new System.Random(seed * 31 + 7);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var card = new List<Vector2>(); var t = new List<int>();
            void Card(Vector3 at, float size)
            {
                int s = p.Count; float ph = R(0, 10);
                for (int k = 0; k < 4; k++) { p.Add(at); card.Add(new Vector2(size, ph)); }
                uv.Add(new Vector2(-1, 0)); uv.Add(new Vector2(-1, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                t.Add(s); t.Add(s + 1); t.Add(s + 2); t.Add(s); t.Add(s + 2); t.Add(s + 3);
            }
            // en el tejado, de atrás adelante, y dos lenguas que salen por las ventanas
            Card(new Vector3(R(-0.2f, 0.2f) * w, top, d * 0.28f), R(1.1f, 1.4f));
            Card(new Vector3(-0.3f * w, top - 0.15f, 0), R(0.9f, 1.2f));
            Card(new Vector3(0.28f * w, top - 0.1f, -0.05f * d), R(1.0f, 1.3f));
            Card(new Vector3(R(-0.1f, 0.1f) * w, top - 0.2f, -0.3f * d), R(0.9f, 1.1f));
            Card(new Vector3(0.52f, h - 0.95f, -d / 2 - 0.1f), 0.62f);
            Card(new Vector3(-w / 2 - 0.1f, h - 0.95f, 0.45f), 0.55f);
            var m = new Mesh { name = "Llamas" };
            m.SetVertices(p); m.SetUVs(0, uv); m.SetUVs(1, card); m.SetTriangles(t, 0);
            m.bounds = new Bounds(new Vector3(0, h, 0), new Vector3(w + 3, h + 6, d + 3));
            return m;
        }

        void Dress(Material solid, GameObject[] trees)
        {
            var kit = new MeshKit();
            float low = (float)Worlds.LowStreet, high = (float)Worlds.HighStreet, tz = (float)Worlds.TerraceZ;
            // el alcorque de la plaza y su banco
            float px = (float)Worlds.PlazaX, pz = (float)Worlds.PlazaZ;
            kit.Block(px, low, pz, 1.1f, 0.24f, 1.1f, Stone);
            kit.Block(px, low + 0.24f, pz, 0.86f, 0.03f, 0.86f, MeshKit.Hex("#5d4a33"));
            foreach (int s in new[] { -1, 1 })
            {
                kit.Block(px + s * 1.15f, low + 0.2f, pz, 0.28f, 0.06f, 0.9f, Wood, true);
                kit.Block(px + s * 1.15f, low, pz - 0.33f, 0.2f, 0.2f, 0.08f, Iron);
                kit.Block(px + s * 1.15f, low, pz + 0.33f, 0.2f, 0.2f, 0.08f, Iron);
                // el pretil de la terraza, abierto en la escalera
                kit.Block(s * 4.5f, high, tz + 0.18f, 7.0f, 0.3f, 0.12f, Stone);
                for (int k = 0; k < 8; k++) kit.Block(s * (1.1f + k * 0.97f), high, tz + 0.18f, 0.18f, 0.4f, 0.18f, MeshKit.Hex("#d2c4aa"));
                // las farolas de la avenida
                foreach (float z in new[] { 4.4f, -3.9f, -7.4f })
                {
                    float y = z > tz ? high : low;
                    kit.Block(s * 1.12f, y, z, 0.16f, 0.12f, 0.16f, Iron);
                    kit.Block(s * 1.12f, y, z, 0.06f, 1.5f, 0.06f, Iron);
                    kit.Block(s * 1.12f, y + 1.5f, z, 0.2f, 0.26f, 0.2f, MeshKit.Hex("#ffe9b0"), true);
                    kit.Block(s * 1.12f, y + 1.76f, z, 0.26f, 0.06f, 0.26f, Iron, true);
                }
            }
            kit.Make("Mobiliario", transform, solid);
            Plant(trees, "Cerezo", transform, new Vector3(px, low + 0.22f, pz), 3.6f, 40);
            Plant(trees, "Dorado", transform, new Vector3(-7.45f, high, 4.4f), 1.7f, 10);
            Plant(trees, "Dorado", transform, new Vector3(7.45f, high, 4.4f), 1.8f, 200);
        }

        /// <summary>Un modelo de los que ya hay, por el principio de su nombre, puesto de pie y a esa altura.</summary>
        public static Transform Plant(GameObject[] models, string name, Transform parent, Vector3 at, float height, float yaw)
        {
            foreach (var model in models)
            {
                if (model == null || !model.name.StartsWith(name)) continue;
                var pivot = new GameObject(model.name).transform;
                var m = Instantiate(model, pivot, false);
                foreach (var c in m.GetComponentsInChildren<Collider>()) if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
                var rs = m.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return pivot;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float s = height / Mathf.Max(0.01f, b.size.y);
                m.transform.localScale *= s;
                m.transform.localPosition = (m.transform.localPosition - new Vector3(b.center.x, b.min.y, b.center.z)) * s;
                pivot.SetParent(parent, false);
                pivot.localPosition = at;
                pivot.localRotation = Quaternion.Euler(0, yaw, 0);
                return pivot;
            }
            return null;
        }

        // ------------------------------------------------------------------------------------------ cada fotograma

        Vector3 Around(House h, float up)
        {
            var b = h.B;
            return transform.TransformPoint(new Vector3((float)b.X + Random.Range(-0.5f, 0.5f) * (float)b.W, (float)b.Base + h.Top * up, (float)b.Z + Random.Range(-0.5f, 0.5f) * (float)b.D));
        }

        public void Refresh(float dt, float time)
        {
            // con la alcantarilla llena y el agua empujando, las bocas escupen
            spout = Mathf.Min(6, spout + dt * 260 * Mathf.Max(0, (float)-box.Cave.Street));
            for (; spout >= 1; spout--)
            {
                int k = Random.Range(0, Worlds.Sewers.GetLength(0));
                var at = new Vector3((float)Worlds.Sewers[k, 0] + 0.17f, (float)Worlds.LowStreet + 0.2f, (float)Worlds.Sewers[k, 1] + 0.17f);
                puffs.Drop(transform.TransformPoint(at), new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(2.5f, 4.5f), Random.Range(-0.7f, 0.7f)));
            }
            foreach (var h in houses)
            {
                var b = h.B;
                float fire = (float)b.Fire, burn = Mathf.Clamp01((float)b.Burn), flood = Mathf.Clamp01((float)b.Flood);
                bool on = fire > 0.01f;
                h.FlameRenderer.enabled = on;
                h.Light.enabled = on;
                if (on)
                {
                    h.Flame.SetFloat(StrengthId, fire);
                    h.Light.intensity = fire * (5f + 1.6f * Mathf.Sin(time * 11 + (float)b.X) + 1.1f * Mathf.Sin(time * 23.7f + (float)b.Z));
                    h.Smoke += dt * (1.5f + 5f * fire);
                    for (; h.Smoke >= 1; h.Smoke--) { puffs.Smoke(Around(h, 1.1f), 0.5f + fire * 0.6f); if (Random.value < fire * 0.5f) puffs.Ember(Around(h, 1f)); }
                    if (b.Depth > CityFire.WetDepth) h.Steam = Mathf.Max(h.Steam, 0.4f);
                }
                if (h.Steam > 0)
                {
                    h.Steam -= dt;
                    if (Random.value < dt * 16) puffs.Steam(Around(h, Random.Range(0.1f, 0.8f)), 0.9f);
                }
                // del color de la cal al del carbón; mojada mucho rato, a verdín
                var c = Color.Lerp(Color.white, new Color(0.16f, 0.14f, 0.14f), Mathf.Pow(burn, 0.7f));
                c = Color.Lerp(c, new Color(0.4f, 0.5f, 0.46f), flood * 0.7f);
                h.Mat.SetColor(BaseColorId, c);
                h.Fallen = Mathf.MoveTowards(h.Fallen, b.Lost ? 1 : 0, dt * 1.4f);
                h.Shake = Mathf.Max(0, h.Shake - dt);
                float f = h.Fallen * h.Fallen;
                h.Body.localScale = new Vector3(1, 1 - 0.55f * f, 1);
                h.Body.localRotation = Quaternion.Euler(f * 4 * Mathf.Sign((float)b.Z), 0, f * 5 * Mathf.Sign((float)b.X) + Mathf.Sin(time * 60) * h.Shake * 1.5f);
            }
        }
    }
}
