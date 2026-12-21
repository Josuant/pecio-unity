// Pecio — la selva en escena, en cualquier caja: matas de hojas en el suelo, lianas que trepan por las casas y las llamas
// de lo que arde (Logic.Flora). Todas las hojas de una caja van en una malla; cuando cambia el verdor de una celda se
// mueven solo las suyas.
using System.Collections.Generic;
using Pecio.Dioramas.Logic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pecio.Dioramas
{
    public sealed class FloraView : MonoBehaviour
    {
        struct Clump { public int Cell, First, Count; public float From, Shown, Fire; public Vector3 At; public Building House; }

        const int MaxFlames = 140;
        static readonly Color[] Greens = { MeshKit.Hex("#357a2c"), MeshKit.Hex("#4f9230"), MeshKit.Hex("#27652f"), MeshKit.Hex("#6fa433"), MeshKit.Hex("#3d8436") };
        static readonly Color[] Blooms = { MeshKit.Hex("#e8557f"), MeshKit.Hex("#ffb03a"), MeshKit.Hex("#c86be0") };
        static readonly Color Hot = new Color(1.5f, 0.5f, 0.08f);

        readonly List<Clump> clumps = new List<Clump>();
        // cada hoja, a tamaño completo respecto al pie de su mata
        readonly List<Vector3> grown = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> tint = new List<Color>();
        Vector3[] pos;
        Color[] col;
        Mesh leaves, flames;
        MeshRenderer flameRenderer;
        readonly Vector3[] fPos = new Vector3[MaxFlames * 4];
        readonly Vector2[] fCard = new Vector2[MaxFlames * 4];
        Diorama box;
        Puffs puffs;
        System.Random rnd;
        float wait, smoke;

        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        /// <param name="thick">Lo tupido del suelo: la parte de las celdas que lleva mata.</param>
        /// <param name="houses">Las casas por las que trepan las lianas (null: ninguna).</param>
        public void Build(Diorama box, Material solid, Material flame, Puffs puffs, float thick, float size, List<Building> houses, bool shadows)
        {
            this.box = box; this.puffs = puffs;
            rnd = new System.Random(box.Name.Length * 97 + 3);
            float cell = (float)Diorama.Cell;
            for (int c = 0; c < Diorama.N * Diorama.N; c++)
            {
                if (box.Solid[c] || box.Water[c] > 0.3 || rnd.NextDouble() > thick) continue;
                float x = (float)Diorama.Center(c % Diorama.N) + R(-0.4f, 0.4f) * cell, z = (float)Diorama.Center(c / Diorama.N) + R(-0.4f, 0.4f) * cell;
                Bush(c, new Vector3(x, (float)box.Ground[c] - 0.02f, z), size * R(0.7f, 1.35f));
            }
            if (houses != null) foreach (var b in houses) Climb(b);

            pos = new Vector3[grown.Count]; col = tint.ToArray();
            foreach (var k in clumps) for (int v = k.First; v < k.First + k.Count; v++) pos[v] = k.At;
            leaves = new Mesh { name = "Hojas", indexFormat = IndexFormat.UInt32 };
            leaves.MarkDynamic();
            leaves.vertices = pos; leaves.SetNormals(normals); leaves.colors = col; leaves.triangles = Quads(grown.Count / 4);
            leaves.bounds = new Bounds(new Vector3(0, 3, 0), new Vector3(18, 16, 18));
            var mat = new Material(solid);
            mat.SetFloat("_Cull", 0);
            Show("Hojas", leaves, mat).shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;

            var uv = new Vector2[MaxFlames * 4];
            for (int v = 0; v < uv.Length; v += 4) { uv[v] = new Vector2(-1, 0); uv[v + 1] = new Vector2(-1, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0); }
            flames = new Mesh { name = "Fuego de la selva" };
            flames.MarkDynamic();
            flames.vertices = fPos; flames.uv = uv; flames.uv2 = fCard; flames.triangles = Quads(MaxFlames);
            flames.bounds = leaves.bounds;
            var fire = new Material(flame);
            fire.SetFloat("_Strength", 1);
            flameRenderer = Show("Fuego de la selva", flames, fire);
            flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flameRenderer.enabled = false;
            Leaves();
        }

        static int[] Quads(int n)
        {
            var t = new int[n * 6];
            for (int q = 0; q < n; q++)
            {
                int v = q * 4, k = q * 6;
                t[k] = v; t[k + 1] = v + 1; t[k + 2] = v + 2; t[k + 3] = v; t[k + 4] = v + 2; t[k + 5] = v + 3;
            }
            return t;
        }

        MeshRenderer Show(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        // -------------------------------------------------------------------------------------------------- las hojas

        /// <summary>Una hoja en rombo desde el pie de la mata.</summary>
        void Leaf(Vector3 root, Vector3 tip, Vector3 side, Vector3 normal, Color c)
        {
            var mid = Vector3.Lerp(root, tip, 0.55f) + normal * (tip - root).magnitude * 0.14f;
            // la cara buena, hacia donde mira la normal: Pecio/Model oscurece la de atrás
            if (Vector3.Dot(Vector3.Cross(mid - side - root, tip - root), normal) < 0) side = -side;
            grown.Add(root); grown.Add(mid - side); grown.Add(tip); grown.Add(mid + side);
            for (int k = 0; k < 4; k++) { normals.Add(normal); tint.Add((k == 0 ? c * 0.75f : k == 2 ? c * 1.12f : c).linear); }
        }

        Color Green() => Color.Lerp(Greens[rnd.Next(Greens.Length)], Greens[rnd.Next(Greens.Length)], R(0, 1));

        void Bush(int c, Vector3 at, float size)
        {
            int first = grown.Count, n = rnd.Next(4, 7);
            float turn = R(0, 6.28f);
            var green = Green();
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * 6.283f / n + R(-0.3f, 0.3f), up = R(0.25f, 0.95f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Leaf(Vector3.zero, (d + Vector3.up * up) * size * R(0.75f, 1.1f), Vector3.Cross(d, Vector3.up) * size * 0.27f, Vector3.up, green * R(0.88f, 1.1f));
            }
            if (rnd.NextDouble() < 0.06)
            {
                var bloom = Blooms[rnd.Next(Blooms.Length)];
                var top = Vector3.up * size * 0.8f;
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.09f;
                    var d = new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a));
                    Leaf(top, top + d * 0.17f, Vector3.Cross(d, Vector3.up).normalized * 0.075f, Vector3.up, bloom);
                }
            }
            clumps.Add(new Clump { Cell = c, First = first, Count = grown.Count - first, From = R(0.1f, 0.45f), At = at });
        }

        /// <summary>Las lianas de una casa: columnas que trepan cada una hasta su altura.</summary>
        void Climb(Building b)
        {
            CityView.Footprint(b, out float x0, out float x1, out float z0, out float z1);
            for (int s = 0; s < 4; s++)
            {
                var face = s == 0 ? Vector3.back : s == 1 ? Vector3.right : s == 2 ? Vector3.forward : Vector3.left;
                var along = Vector3.Cross(face, Vector3.up);
                float w = s % 2 == 0 ? x1 - x0 : z1 - z0, off = (s % 2 == 0 ? z1 - z0 : x1 - x0) / 2;
                var mid = new Vector3((x0 + x1) / 2, (float)b.Base, (z0 + z1) / 2) + face * (off + 0.07f);
                int columns = Mathf.RoundToInt(w / 0.3f);
                for (int i = 0; i < columns; i++)
                {
                    float u = ((i + 0.5f) / columns - 0.5f) * w, reach = (float)b.H * (rnd.NextDouble() < 0.4 ? R(0.7f, 1.05f) : R(0.12f, 0.5f));
                    var foot = mid + along * u + face * 0.15f;
                    int c = Diorama.At(Diorama.Index(foot.x), Diorama.Index(foot.z));
                    if (box.Solid[c]) continue;
                    var green = Green();
                    for (float y = 0.15f; y < reach; y += R(0.24f, 0.36f))
                    {
                        int first = grown.Count;
                        for (int l = 0; l < 2; l++)
                        {
                            var d = (along * R(-0.9f, 0.9f) + Vector3.down * R(0.3f, 1) + face * 0.25f).normalized;
                            float len = R(0.24f, 0.4f);
                            Leaf(Vector3.zero, d * len, Vector3.Cross(d, face).normalized * len * 0.34f, (face + Vector3.up * 0.5f).normalized, green * R(0.85f, 1.12f));
                        }
                        clumps.Add(new Clump
                        {
                            Cell = c, First = first, Count = grown.Count - first, House = b,
                            From = Mathf.Min(0.68f, 0.15f + 0.55f * y / (float)b.H), At = mid + along * (u + R(-0.1f, 0.1f)) + Vector3.up * y
                        });
                    }
                }
            }
        }

        void Leaves()
        {
            bool moved = false;
            for (int k = 0; k < clumps.Count; k++)
            {
                var m = clumps[k];
                float fire = (float)box.PlantFire[m.Cell];
                float to = m.House != null && m.House.Lost ? 0 : Mathf.Clamp01(((float)box.Plant[m.Cell] - m.From) / 0.3f);
                bool same = Mathf.Abs(to - m.Shown) < 0.02f && (to > 0 || m.Shown == 0) && (to < 1 || m.Shown == 1);
                if (same && Mathf.Abs(fire - m.Fire) < 0.1f) continue;
                m.Shown = to; m.Fire = fire; clumps[k] = m;
                for (int v = m.First; v < m.First + m.Count; v++)
                {
                    pos[v] = m.At + grown[v] * to;
                    col[v] = Color.Lerp(tint[v], Hot, fire * 0.8f);
                }
                moved = true;
            }
            if (!moved) return;
            leaves.vertices = pos; leaves.colors = col;
        }

        // ------------------------------------------------------------------------------------------ cada fotograma

        public void Refresh(float dt)
        {
            wait -= dt;
            if (wait > 0) return;
            wait = 0.08f;
            Leaves();

            int n = 0;
            smoke = Mathf.Min(3, smoke + 2);
            for (int c = 0; c < box.PlantFire.Length && n < MaxFlames; c++)
            {
                float f = (float)box.PlantFire[c];
                int i = c % Diorama.N, j = c / Diorama.N;
                if (f <= 0 || (i * 7 + j * 13) % 3 != 0) continue;
                var at = new Vector3((float)Diorama.Center(i), (float)box.Ground[c] + 0.05f, (float)Diorama.Center(j));
                float size = f * (0.45f + 0.45f * (float)box.Plant[c]);
                for (int v = 0; v < 4; v++) { fPos[n * 4 + v] = at; fCard[n * 4 + v] = new Vector2(size, c * 0.37f % 10); }
                n++;
                if (smoke < 1 || Random.value > 0.2f) continue;
                smoke--;
                puffs.Smoke(transform.TransformPoint(at + Vector3.up * 0.8f), 0.5f);
                puffs.Ember(transform.TransformPoint(at + Vector3.up * 0.4f));
            }
            if (n == 0 && !flameRenderer.enabled) return;
            flameRenderer.enabled = n > 0;
            for (int v = n * 4; v < fPos.Length; v++) { fPos[v] = Vector3.zero; fCard[v] = Vector2.zero; }
            flames.vertices = fPos; flames.uv2 = fCard;
        }
    }
}
