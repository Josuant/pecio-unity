// Pecio — el desierto en escena: la arena se oscurece al mojarse y reverdece donde brota, crecen matas, flores y
// palmeras según lo crecido bajo cada una (Oasis.Grown) y, al florecer el oasis, sale de la arena la ruina enterrada.
using System.Collections.Generic;
using Pecio.Dioramas.Logic;
using UnityEngine;

namespace Pecio.Dioramas
{
    public sealed class DesertView : MonoBehaviour
    {
        struct Plant { public Transform T; public int Cell; public float Size, Late, Shown; }

        static readonly Color DryA = MeshKit.Hex("#dba877"), DryB = MeshKit.Hex("#cd9563"), Damp = MeshKit.Hex("#8f6440"),
            GrassA = MeshKit.Hex("#7fae4a"), GrassB = MeshKit.Hex("#5f9a45"), Leaf = MeshKit.Hex("#4f9a4a"), Trunk = MeshKit.Hex("#9a7148"), Rock = MeshKit.Hex("#b98a62");

        static readonly Color[] Strata = { MeshKit.Hex("#b96f45"), MeshKit.Hex("#c98455"), MeshKit.Hex("#a65f3e"), MeshKit.Hex("#d59a69") };

        readonly List<Plant> plants = new List<Plant>();
        Oasis oasis;
        BoxView box;
        Puffs puffs;
        Transform ruin;
        float ruinY, ruinRise, repaint, dust;

        const float RuinX = -3.7f, RuinZ = 3.4f, Buried = 3.7f;

        public static Color Paint(float x, float z, float y) => Sand(Diorama.At(Diorama.Index(x), Diorama.Index(z)), 0, 0);

        static Color Sand(int c, float wet, float grown)
        {
            float x = (float)Diorama.Center(c % Diorama.N), z = (float)Diorama.Center(c / Diorama.N);
            // las ondas que deja el viento
            float ripple = Mathf.Sin(x * 3.1f + z * 5.2f + Mathf.Sin(x * 0.9f) * 1.6f) * 0.5f + 0.5f, n = Mathf.PerlinNoise(x * 1.7f + 60, z * 1.7f + 60);
            var sand = Color.Lerp(Color.Lerp(DryB, DryA, ripple * 0.7f + n * 0.3f), Damp, Mathf.Clamp01(wet) * 0.75f);
            // el farallón, a franjas de roca
            float mesa = (float)Worlds.Mesa(x, z);
            if (mesa > 0.25f) sand = Color.Lerp(Strata[Mathf.FloorToInt((mesa + n * 0.25f) / 0.42f) % Strata.Length], sand, Mathf.InverseLerp(0.7f, 0.25f, mesa));
            return Color.Lerp(sand, Color.Lerp(GrassB, GrassA, n), Mathf.Clamp01((grown - 0.15f) * 1.6f));
        }

        public static Color Earth(float t) => t < 0.15f ? MeshKit.Hex("#d3a06c") : t < 0.3f ? MeshKit.Hex("#c48a58") : t < 0.45f ? MeshKit.Hex("#cf9763") : t < 0.6f ? MeshKit.Hex("#b0754a") : t < 0.8f ? MeshKit.Hex("#a0663f") : MeshKit.Hex("#875338");

        public void Build(Oasis oasis, BoxView box, Material solid, Puffs puffs, GameObject[] models)
        {
            this.oasis = oasis; this.box = box; this.puffs = puffs;
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            var tufts = new[] { Tuft(rnd, false), Tuft(rnd, true), Tuft(rnd, false) };
            var palms = new[] { Palm(rnd), Palm(rnd) };
            for (int k = 0; k < 150; k++)
            {
                float x = R(-7.6f, 7.6f), z = R(-7.6f, 7.6f);
                if (Basin(x, z) < 1.7f || Mathf.Abs(x - RuinX) < 2.2f && Mathf.Abs(z - RuinZ) < 1.8f) continue;
                Sow(tufts[k % 3], solid, x, z, R(0.7f, 1.25f), R(0, 360), R(0.3f, 0.7f));
            }
            // las palmeras, en corro alrededor de la charca
            for (int k = 0; k < 9; k++)
            {
                float a = k * 0.72f + R(-0.2f, 0.2f), r = R(2.9f, 4.1f);
                float x = (float)Worlds.BasinX + Mathf.Cos(a) * r, z = (float)Worlds.BasinZ + Mathf.Sin(a) * r;
                if (new Vector2(x - RuinX, z - RuinZ).magnitude < 3.2f) continue; // que no tape la ruina
                Sow(palms[k % 2], solid, x, z, R(1.15f, 1.7f), R(0, 360), R(0.35f, 0.6f));
            }
            Dry(solid, rnd);

            // la ruina: de momento solo asoma lo más alto
            ruin = CityView.Plant(models, "Columnata", transform, Vector3.zero, 4.3f, 112);
            ruinY = Ground(RuinX, RuinZ) - 0.1f;
            if (ruin != null) // el mármol gris, con el tono de la arena
            {
                var warm = new MaterialPropertyBlock();
                warm.SetColor("_BaseColor", new Color(1.75f, 1.55f, 1.28f));
                foreach (var r in ruin.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(warm);
            }
            Rise();
            oasis.Flowers += () =>
            {
                for (int k = 0; k < 50; k++) puffs.Dust(transform.TransformPoint(new Vector3(RuinX + Random.Range(-1.8f, 1.8f), ruinY + 0.3f, RuinZ + Random.Range(-1.5f, 1.5f))));
            };
        }

        static float Basin(float x, float z) => new Vector2(x - (float)Worlds.BasinX, z - (float)Worlds.BasinZ).magnitude;
        static float Ground(float x, float z) => (float)Worlds.Sand(x, z);

        void Sow(Mesh mesh, Material mat, float x, float z, float size, float yaw, float late)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, Ground(x, z) - 0.03f, z);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.zero;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.SetActive(false);
            plants.Add(new Plant { T = go.transform, Cell = Diorama.At(Diorama.Index(x), Diorama.Index(z)), Size = size, Late = late });
        }

        // ------------------------------------------------------------------------------------------------ las plantas

        /// <summary>Una hoja que se ve por las dos caras, de «a» a «b», ancha en medio.</summary>
        static void Blade(MeshKit k, Vector3 a, Vector3 b, Vector3 side, Color c)
        {
            var m = (a + b) / 2;
            k.Quad(a, m - side, b, m + side, c);
            k.Quad(a, m + side, b, m - side, c);
        }

        static Mesh Tuft(System.Random rnd, bool flower)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var k = new MeshKit();
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f + R(-0.2f, 0.2f), lean = R(0.1f, 0.26f), h = R(0.28f, 0.5f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Blade(k, d * 0.03f, d * lean + Vector3.up * h, Vector3.Cross(d, Vector3.up) * 0.05f, Color.Lerp(GrassA, Leaf, R(0, 1)));
            }
            if (flower)
                foreach (var hex in new[] { "#f2658b", "#ffd45e", "#f7f3ff" })
                {
                    float a = R(0, 6.28f), r = R(0.05f, 0.18f), h = R(0.36f, 0.52f);
                    k.Block(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r, 0.02f, h, 0.02f, Leaf);
                    k.Block(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r, 0.13f, 0.06f, 0.13f, MeshKit.Hex(hex), true);
                }
            return k.Build(flower ? "Flores" : "Mata");
        }

        static Mesh Palm(System.Random rnd)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var k = new MeshKit();
            float h = R(1.7f, 2.2f), bend = R(0.25f, 0.55f);
            const int segs = 9;
            Vector3 At(float t) => new Vector3(bend * t * t, h * t, 0);
            for (int i = 0; i < segs; i++)
            {
                var p = At((float)i / segs);
                float w = Mathf.Lerp(0.24f, 0.13f, (float)i / segs);
                k.Block(p.x, p.y, 0, w, h / segs + 0.03f, w, i % 2 == 0 ? Trunk : Trunk * 0.85f, true);
            }
            var top = At(1);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + R(-0.12f, 0.12f), len = R(0.95f, 1.2f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = Vector3.Cross(d, Vector3.up) * 0.15f;
                Vector3 p1 = top + d * len * 0.55f + Vector3.up * 0.2f, p2 = top + d * len + Vector3.down * 0.3f;
                var c = Color.Lerp(Leaf, GrassB, R(0, 1));
                foreach (int s in new[] { 1, -1 })
                {
                    k.Quad(top, p1 - side * s, p1, p1 + side * s, c);
                    k.Quad(p1 - side * s, p2, p2, p1 + side * s, c * 0.92f);
                    k.Quad(p1 + side * s, p2, p2, p1 - side * s, c * 0.92f);
                }
            }
            for (int i = 0; i < 3; i++) k.Block(top.x + Mathf.Cos(i * 2.1f) * 0.12f, top.y - 0.14f, Mathf.Sin(i * 2.1f) * 0.12f, 0.13f, 0.14f, 0.13f, MeshKit.Hex("#8a4f2b"), true);
            return k.Build("Palmera");
        }

        /// <summary>Lo que ya hay antes del agua: cactus y piedras.</summary>
        void Dry(Material solid, System.Random rnd)
        {
            var k = new MeshKit();
            var green = MeshKit.Hex("#6f9a5a");
            foreach (var p in new[] { new Vector3(4.9f, 1.0f, 3.2f), new Vector3(-6.3f, 0.8f, -3.2f), new Vector3(5.6f, 0.75f, -4.6f) })
            {
                float y = Ground(p.x, p.z) - 0.05f, s = p.y;
                k.Block(p.x, y, p.z, 0.3f * s, 1.5f * s, 0.3f * s, green);
                k.Block(p.x + 0.3f * s, y + 0.55f * s, p.z, 0.36f * s, 0.18f * s, 0.18f * s, green, true);
                k.Block(p.x + 0.42f * s, y + 0.6f * s, p.z, 0.18f * s, 0.55f * s, 0.18f * s, green * 1.05f, true);
                k.Block(p.x - 0.28f * s, y + 0.8f * s, p.z, 0.34f * s, 0.16f * s, 0.16f * s, green, true);
                k.Block(p.x - 0.38f * s, y + 0.84f * s, p.z, 0.16f * s, 0.4f * s, 0.16f * s, green * 1.05f, true);
                k.Block(p.x, y + 1.5f * s, p.z, 0.14f * s, 0.09f * s, 0.14f * s, MeshKit.Hex("#f2658b"));
            }
            for (int i = 0; i < 16; i++)
            {
                float x = -7.4f + (float)rnd.NextDouble() * 14.8f, z = -7.4f + (float)rnd.NextDouble() * 14.8f, s = 0.15f + (float)rnd.NextDouble() * 0.3f;
                if (Basin(x, z) < 2) continue;
                k.Block(x, Ground(x, z) - 0.05f, z, s * 1.3f, s * 0.8f, s, Rock * (0.88f + (i % 3) * 0.08f));
            }
            k.Make("Cactus y piedras", transform, solid);
        }

        // ------------------------------------------------------------------------------------------ cada fotograma

        void Rise()
        {
            if (ruin == null) return;
            float e = Mathf.SmoothStep(0, 1, ruinRise);
            float shake = ruinRise > 0 && ruinRise < 1 ? Mathf.Sin(ruinRise * 260) * 0.025f : 0;
            ruin.localPosition = new Vector3(RuinX + shake, ruinY - Buried * (1 - e), RuinZ);
        }

        public void Refresh(float dt)
        {
            if (oasis.Flowered && ruinRise < 1)
            {
                ruinRise = Mathf.Min(1, ruinRise + dt / 3.5f);
                Rise();
                if (Random.value < dt * 14) puffs.Dust(transform.TransformPoint(new Vector3(RuinX + Random.Range(-1.8f, 1.8f), ruinY + 0.1f, RuinZ + Random.Range(-1.4f, 1.4f))));
            }
            for (int i = 0; i < plants.Count; i++)
            {
                var p = plants[i];
                float to = Mathf.Clamp01(((float)oasis.Grown[p.Cell] - p.Late) / (1 - p.Late));
                if (to <= p.Shown) continue;
                if (p.Shown == 0) p.T.gameObject.SetActive(true);
                p.Shown = to;
                // brota de golpe, se pasa un poco y se asienta
                float s = to * (1 + 0.35f * Mathf.Sin(to * Mathf.PI));
                p.T.localScale = new Vector3(s, s, s) * p.Size;
                plants[i] = p;
            }
            repaint -= dt;
            if (repaint <= 0) { repaint = 0.15f; box.Repaint(c => Sand(c, (float)oasis.Wet(c), (float)oasis.Grown[c])); }
            // el viento levanta arena de las dunas mientras está seco
            dust += dt * 2.2f * (1 - (float)oasis.Bloom);
            for (; dust >= 1; dust--)
            {
                bool left = Random.value < 0.5f;
                float x = (left ? -6 : 6.2f) + Random.Range(-1.3f, 1.3f), z = 6 + Random.Range(-1.3f, 1.3f);
                puffs.SandWisp(transform.TransformPoint(new Vector3(x, Ground(x, z) + 0.1f, z)));
            }
        }
    }
}
