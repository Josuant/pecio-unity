// Pecio — la caja de la selva: los árboles grandes, la pirámide, la mano de piedra y el suelo, que se ennegrece donde ha
// ardido. Las matas y las lianas son de FloraView, como en las demás cajas.
using System.Collections.Generic;
using Pecio.Dioramas.Logic;
using UnityEngine;

namespace Pecio.Dioramas
{
    public sealed class JungleView : MonoBehaviour
    {
        struct Tree { public Transform Crown; public int Cell; public float Shown; }

        static readonly Color SoilA = MeshKit.Hex("#6a5236"), SoilB = MeshKit.Hex("#57432e"), MossA = MeshKit.Hex("#6fa646"), MossB = MeshKit.Hex("#4f8c42"),
            AshColor = MeshKit.Hex("#38322e"), Bark = MeshKit.Hex("#7b5b3f"), StoneA = MeshKit.Hex("#b7ad92"), StoneB = MeshKit.Hex("#a09a80"), Dark = MeshKit.Hex("#2e2a28");
        static readonly Color[] Crowns = { MeshKit.Hex("#3b8440"), MeshKit.Hex("#5a9d40"), MeshKit.Hex("#2e6f42"), MeshKit.Hex("#77ad45") };

        // los altos, detrás y a los lados; delante, bajos, para que se vea el cenote: x, alto, z
        static readonly Vector3[] Spots =
        {
            new Vector3(-6.6f, 5.2f, 6.4f), new Vector3(-3.6f, 6.1f, 5.9f), new Vector3(-0.8f, 5.0f, 6.8f), new Vector3(-6.4f, 4.6f, 2.8f), new Vector3(-2.2f, 4.4f, 2.9f),
            new Vector3(-7.0f, 3.6f, -0.6f), new Vector3(0.3f, 3.5f, -0.4f), new Vector3(7.2f, 3.6f, -1.6f), new Vector3(4.2f, 3.0f, -2.3f), new Vector3(6.4f, 2.9f, -5.9f),
            new Vector3(-6.7f, 2.7f, -6.5f), new Vector3(-0.9f, 2.4f, -6.9f), new Vector3(7.4f, 4.4f, 7.4f)
        };

        readonly List<Tree> trees = new List<Tree>();
        Diorama box;
        BoxView view;
        float repaint;

        public static Color Paint(float x, float z, float y) => Soil(x, z, 1, 0);
        public static Color Earth(float t) => t < 0.1f ? MeshKit.Hex("#5f4a30") : t < 0.3f ? MeshKit.Hex("#6f5134") : t < 0.5f ? MeshKit.Hex("#80603f") : t < 0.75f ? MeshKit.Hex("#6b5a48") : MeshKit.Hex("#565049");

        static Color Soil(float x, float z, float green, float ash)
        {
            float n = Mathf.PerlinNoise(x * 1.5f + 20, z * 1.5f + 80);
            var c = Color.Lerp(Color.Lerp(SoilA, SoilB, n), Color.Lerp(MossA, MossB, n), green * 0.85f);
            return Color.Lerp(c, AshColor, Mathf.Clamp01(ash * 1.5f) * 0.85f);
        }

        static float Ground(float x, float z) => (float)Worlds.Loam(x, z);

        public void Build(Diorama box, BoxView view, Material solid, GameObject[] models)
        {
            this.box = box; this.view = view;
            Temple(solid);
            var hand = CityView.Plant(models, "ManoColoso", transform, new Vector3(1.4f, Ground(1.4f, -3.6f) - 0.35f, -3.6f), 2.7f, 20);
            if (hand != null)
            {
                var moss = new MaterialPropertyBlock();
                moss.SetColor("_BaseColor", new Color(1.6f, 1.5f, 1.15f));
                foreach (var r in hand.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(moss);
            }
            var rnd = new System.Random(23);
            foreach (var p in Spots) Raise(p.x, p.z, p.y, solid, rnd);
        }

        void Raise(float x, float z, float h, Material solid, System.Random rnd)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var go = new GameObject("Árbol");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x, Ground(x, z) - 0.1f, z);
            go.transform.localRotation = Quaternion.Euler(0, R(0, 360), 0);
            float r = 0.11f + h * 0.025f;
            var k = new MeshKit();
            k.Drum(0, 0, 0, r * 1.5f, r, h * 0.25f, Bark * 0.92f);
            k.Drum(0, h * 0.25f, 0, r, r * 0.75f, h * 0.6f, Bark);
            // los contrafuertes de la raíz
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var s = Vector3.Cross(d, Vector3.up) * 0.05f;
                Vector3 top = d * r * 0.8f + Vector3.up * h * 0.2f, foot = d * r * 3.4f, back = d * r * 0.5f;
                k.Quad(back + s, top + s, foot + s, foot + s, Bark * 0.85f); k.Quad(foot + s, top + s, back + s, back + s, Bark * 0.85f);
                k.Quad(back - s, top - s, foot - s, foot - s, Bark * 0.85f); k.Quad(foot - s, top - s, back - s, back - s, Bark * 0.85f);
                k.Quad(foot + s, top + s, top - s, foot - s, Bark * 1.05f); k.Quad(foot - s, top - s, top + s, foot + s, Bark * 1.05f);
            }
            k.Make("Tronco", go.transform, solid);

            k = new MeshKit();
            int balls = h > 4 ? 6 : 4;
            for (int i = 0; i < balls; i++)
            {
                float a = i * 6.283f / (balls - 1) + R(-0.3f, 0.3f), o = i == 0 ? 0 : h * R(0.17f, 0.24f), s = h * R(0.17f, 0.23f);
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                k.Ball(new Vector3(cos * o, i == 0 ? h * 0.12f : R(-0.04f, 0.05f) * h, sin * o), s, s * 0.62f, Crowns[rnd.Next(Crowns.Length)], rnd);
                if (i == 0 || h < 3.4f) continue;
                // las lianas que cuelgan
                float len = h * R(0.2f, 0.42f);
                k.Block(cos * o * 1.35f, -len, sin * o * 1.35f, 0.045f, len, 0.045f, MeshKit.Hex("#4c7a3a"), true);
                k.Block(cos * o * 1.35f, -len - 0.12f, sin * o * 1.35f, 0.13f, 0.18f, 0.13f, i % 3 == 0 ? MeshKit.Hex("#e8557f") : Crowns[1], true);
            }
            var crown = k.Make("Copa", go.transform, solid).transform;
            crown.localPosition = Vector3.up * h * 0.82f;
            trees.Add(new Tree { Crown = crown, Cell = Diorama.At(Diorama.Index(x), Diorama.Index(z)), Shown = 1 });
        }

        void Temple(Material solid)
        {
            var k = new MeshKit();
            float x = (float)Worlds.TempleX, z = (float)Worlds.TempleZ, y = 1.05f, w = (float)Worlds.TempleSize;
            const int levels = 5, steps = 14;
            const float rise = 0.72f, inset = 1.02f;
            for (int i = 0; i < levels; i++)
            {
                float s = w - i * inset, up = y + (i + 1) * rise;
                k.Block(x, up - rise, z, s, rise, s, i % 2 == 0 ? StoneA : StoneB);
                k.Block(x, up - 0.13f, z, s + 0.12f, 0.13f, s + 0.12f, StoneA * 1.08f, true);
                // el musgo que cuelga de los bordes
                for (int m = 0; m < 5; m++)
                {
                    float u = Mathf.Sin(i * 7.3f + m * 2.9f) * (s / 2 - 0.4f), d = 0.35f + 0.25f * Mathf.Abs(Mathf.Sin(m * 5.1f + i));
                    k.Block(x + u, up - d, z - s / 2 - 0.05f, 0.5f, d + 0.02f, 0.1f, m % 2 == 0 ? MossA : MossB, true);
                    k.Block(x - s / 2 - 0.05f, up - d * 0.8f, z + u, 0.1f, d * 0.8f + 0.02f, 0.45f, m % 2 == 0 ? MossB : MossA, true);
                }
            }
            // la escalinata, de cara al frente, con sus alfardas
            float topY = levels * rise, front = z - w / 2, back = z - (w - (levels - 1) * inset) / 2;
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(front - 0.35f, back, (float)i / steps), h = topY * (i + 1) / steps;
                k.Box(new Vector3(x - 0.65f, y, a), new Vector3(x + 0.65f, y + h, back + 0.1f), i % 2 == 0 ? StoneA * 1.1f : StoneA * 0.98f);
                foreach (int s in new[] { -1, 1 })
                    k.Box(new Vector3(x + s * 0.76f - 0.12f, y, a - 0.05f), new Vector3(x + s * 0.76f + 0.12f, y + h + 0.14f, back + 0.1f), StoneB);
            }
            // el templete y su crestería
            float t = y + topY;
            k.Block(x, t, z + 0.1f, 1.7f, 1.0f, 1.4f, StoneA);
            k.Block(x, t, z - 0.62f, 0.55f, 0.75f, 0.06f, Dark);
            k.Block(x, t + 1.0f, z + 0.1f, 1.95f, 0.2f, 1.65f, StoneB, true);
            k.Block(x, t + 1.2f, z + 0.25f, 1.4f, 0.35f, 0.45f, StoneA);
            k.Block(x, t + 1.55f, z + 0.25f, 1.0f, 0.35f, 0.35f, StoneB);
            foreach (float u in new[] { -0.45f, 0, 0.45f }) k.Block(x + u, t + 1.25f, z + 0.01f, 0.2f, 0.25f, 0.05f, MeshKit.Hex("#c8623c"));
            k.Make("Pirámide", transform, solid);
        }

        public void Refresh(float dt)
        {
            for (int i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                float to = Mathf.Clamp01((float)box.Plant[t.Cell] * 1.4f);
                if (Mathf.Approximately(to, t.Shown)) continue;
                t.Shown = Mathf.MoveTowards(t.Shown, to, dt * 0.5f); // las copas tardan más que las matas
                t.Crown.localScale = Vector3.one * Mathf.Max(0.001f, t.Shown);
                trees[i] = t;
            }
            repaint -= dt;
            if (repaint > 0) return;
            repaint = 0.25f;
            view.Repaint(c => Soil((float)Diorama.Center(c % Diorama.N), (float)Diorama.Center(c / Diorama.N), (float)box.Plant[c], (float)box.Ash[c]));
        }
    }
}
