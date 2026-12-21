// Pecio — lo que enseña el corte de tierra de cada caja, como en un hormiguero de cristal: bajo la ciudad, la
// alcantarilla, las bodegas y las ruinas de la ciudad de antes; bajo el desierto, un fósil, vasijas y un sillar; bajo el
// mar, cantos y conchas. Son dibujos planos pegados al corte, por capas de un centímetro.
using UnityEngine;

namespace Pecio.Dioramas
{
    sealed class Cutaway
    {
        const float Half = (float)Logic.Diorama.Half;
        readonly MeshKit k;
        readonly System.Random rnd;
        Vector3 along, outward;

        Cutaway(MeshKit kit, int seed) { k = kit; rnd = new System.Random(seed); }

        static Color C(string hex) => MeshKit.Hex(hex);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        /// <summary>De cara al lado s; «u» crece hacia la derecha visto desde fuera.</summary>
        void Face(int s)
        {
            outward = s == 0 ? Vector3.right : s == 1 ? Vector3.forward : s == 2 ? Vector3.left : Vector3.back;
            along = Vector3.Cross(outward, Vector3.up);
        }

        Vector3 P(float u, float y, int layer) => outward * (Half + 0.012f * layer) + along * u + Vector3.up * y;

        // ------------------------------------------------------------------------------------------------- las formas

        void Rect(float u0, float y0, float u1, float y1, Color c, int l) => k.Quad(P(u0, y0, l), P(u0, y1, l), P(u1, y1, l), P(u1, y0, l), c);

        void Blob(float u, float y, float rx, float ry, Color c, int l, float rough = 0.18f)
        {
            const int n = 10;
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = -i * Mathf.PI * 2 / n, r = 1 + R(-rough, rough);
                p[i] = P(u + Mathf.Cos(a) * rx * r, y + Mathf.Sin(a) * ry * r, l);
            }
            var mid = P(u, y, l);
            for (int i = 0; i < n; i++) k.Quad(mid, p[i], p[(i + 1) % n], p[(i + 1) % n], c);
        }

        void Line(float u0, float y0, float u1, float y1, float w0, float w1, Color c, int l)
        {
            var d = new Vector2(u1 - u0, y1 - y0).normalized;
            var n = new Vector2(-d.y, d.x);
            k.Quad(P(u0 + n.x * w0 / 2, y0 + n.y * w0 / 2, l), P(u1 + n.x * w1 / 2, y1 + n.y * w1 / 2, l),
                P(u1 - n.x * w1 / 2, y1 - n.y * w1 / 2, l), P(u0 - n.x * w0 / 2, y0 - n.y * w0 / 2, l), c);
        }

        /// <summary>Un hueco con la bóveda de medio punto, con su base en (u, y).</summary>
        void Arch(float u, float y, float w, float h, Color c, int l)
        {
            float r = w / 2, spring = y + h - r;
            Rect(u - r, y, u + r, spring, c, l);
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.PI * (1 - (float)i / n), a1 = Mathf.PI * (1 - (float)(i + 1) / n);
                var b = P(u + Mathf.Cos(a1) * r, spring + Mathf.Sin(a1) * r, l);
                k.Quad(P(u, spring, l), P(u + Mathf.Cos(a0) * r, spring + Mathf.Sin(a0) * r, l), b, b, c);
            }
        }

        /// <summary>El hueco con su rosca de dovelas de dos tonos y el interior que se oscurece hacia dentro.</summary>
        void Vault(float u, float y, float w, float h, Color brick, Color inside, int l)
        {
            float t = 0.26f, r = w / 2 + t, spring = y + h - w / 2;
            int rows = Mathf.Max(1, Mathf.RoundToInt((spring - y) / 0.3f));
            for (int i = 0; i < rows; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float y0 = Mathf.Lerp(y, spring, (float)i / rows), y1 = Mathf.Lerp(y, spring, (float)(i + 1) / rows), a = u + s * w / 2, b = u + s * r;
                    Rect(Mathf.Min(a, b), y0, Mathf.Max(a, b), y1, i % 2 == 0 ? brick : brick * 0.84f, l);
                }
            int n = Mathf.Max(7, Mathf.RoundToInt(w * 4.5f)) | 1;
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.PI * (1 - (float)i / n), a1 = Mathf.PI * (1 - (float)(i + 1) / n), q = w / 2;
                k.Quad(P(u + Mathf.Cos(a0) * q, spring + Mathf.Sin(a0) * q, l), P(u + Mathf.Cos(a0) * r, spring + Mathf.Sin(a0) * r, l),
                    P(u + Mathf.Cos(a1) * r, spring + Mathf.Sin(a1) * r, l), P(u + Mathf.Cos(a1) * q, spring + Mathf.Sin(a1) * q, l), i % 2 == 0 ? brick : brick * 0.84f);
            }
            Arch(u, y, w, h, inside, l);
            Arch(u + w * 0.05f, y, w * 0.74f, h * 0.84f, inside * 0.72f, l + 1);
            Arch(u + w * 0.09f, y, w * 0.46f, h * 0.62f, inside * 0.45f, l + 2);
        }

        void Rocks(int count, float low, float high, Color a, Color b, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float u = R(-7.3f, 7.3f), y = R(low, high), s = R(0.35f, 1) * size;
                var c = Color.Lerp(a, b, R(0, 1));
                Blob(u, y, s, s * R(0.55f, 0.8f), c * 0.82f, 1);
                Blob(u - s * 0.08f, y + s * 0.1f, s * 0.78f, s * 0.48f, c, 2);
            }
        }

        void Jar(float u, float y, float s, float lean, Color c, int l)
        {
            Vector2 Q(float x, float up) { float a = lean * Mathf.Deg2Rad; return new Vector2(u + (x * Mathf.Cos(a) - up * Mathf.Sin(a)) * s, y + (x * Mathf.Sin(a) + up * Mathf.Cos(a)) * s); }
            var body = Q(0, 0.45f);
            Blob(body.x, body.y, 0.36f * s, 0.42f * s, c, l, 0.03f);
            Vector2 n0 = Q(0, 0.75f), n1 = Q(0, 1.1f), m0 = Q(-0.2f, 1.1f), m1 = Q(0.2f, 1.1f), b0 = Q(-0.34f, 0.5f), b1 = Q(0.34f, 0.5f);
            Line(n0.x, n0.y, n1.x, n1.y, 0.26f * s, 0.2f * s, c, l);
            Line(m0.x, m0.y, m1.x, m1.y, 0.1f * s, 0.1f * s, c * 1.12f, l + 1);
            Line(b0.x, b0.y, b1.x, b1.y, 0.09f * s, 0.09f * s, C("#6b3a2a"), l + 1);
        }

        // ------------------------------------------------------------------------------------------------ los mundos

        /// <param name="low">El fondo de la caja.</param>
        public static void City(MeshKit kit, float low)
        {
            Color brick = C("#a9604a"), dark = C("#3a3236"), old = C("#cdbb98"), wet = C("#2f8f92");
            for (int s = 0; s < 4; s++)
            {
                var c = new Cutaway(kit, 40 + s);
                c.Face(s);
                c.Rocks(26, low + 0.4f, -0.4f, C("#8d7a66"), C("#a69078"), 0.34f);
                float side = s % 2 == 0 ? 1 : -1;

                // la alcantarilla grande, con su agua, y el pozo que baja de la calle
                float u = -3.4f * side;
                c.Rect(u - 0.5f, -1.0f, u + 0.5f, 0.62f, brick * 0.9f, 3); c.Rect(u - 0.28f, -1.2f, u + 0.28f, 0.62f, dark, 4);
                for (int r = 0; r < 5; r++) c.Rect(u - 0.16f, -0.9f + r * 0.32f, u + 0.16f, -0.84f + r * 0.32f, C("#7d8488"), 5);
                c.Vault(u, -3.3f, 3.0f, 2.35f, brick, dark, 4);
                c.Rect(u - 1.5f, -3.3f, u + 1.5f, -2.86f, wet, 7); c.Rect(u - 1.5f, -2.9f, u + 1.5f, -2.86f, C("#9fdcd6"), 8);

                // la bodega, con sus toneles
                float b = 3.7f * side;
                c.Vault(b, -2.1f, 2.5f, 1.75f, C("#b49a78"), C("#5b4334"), 4);
                foreach (float x in new[] { -0.72f, 0f, 0.72f })
                {
                    c.Blob(b + x, -1.76f, 0.33f, 0.33f, C("#7a4f30"), 7, 0.02f); c.Blob(b + x, -1.76f, 0.25f, 0.25f, C("#a8743f"), 8, 0.02f);
                }
                c.Blob(b + 0.36f, -1.2f, 0.33f, 0.33f, C("#7a4f30"), 7, 0.02f); c.Blob(b + 0.36f, -1.2f, 0.25f, 0.25f, C("#a8743f"), 8, 0.02f);

                // la ciudad de antes: una arquería enterrada, con un tramo caído
                float y = low + 0.55f;
                for (int i = 0; i < 5; i++)
                {
                    float a = (-1.6f + i * 1.75f) * side;
                    if (i == 3) { c.Line(a - 0.7f, y + 0.25f, a + 0.75f, y + 0.55f, 0.36f, 0.32f, old * 0.94f, 5); continue; }
                    c.Vault(a, y, 1.05f, 1.55f, old, C("#4d4038"), 3);
                }
                c.Rect(Mathf.Min(-2.5f * side, 6.4f * side), y - 0.18f, Mathf.Max(-2.5f * side, 6.4f * side), y, old * 0.88f, 3);
                c.Jar(-5.2f * side, y - 0.1f, 0.95f, 24 * side, C("#c4744a"), 4);
                c.Jar(-6.3f * side, y + 0.1f, 0.75f, -38, C("#b56743"), 4);
            }
        }

        public static void Desert(MeshKit kit, float low)
        {
            Color bone = C("#f3e6c8"), stone = C("#d9c39a");
            for (int s = 0; s < 4; s++)
            {
                var c = new Cutaway(kit, 70 + s);
                c.Face(s);
                c.Rocks(18, low + 0.4f, -0.6f, C("#b07a50"), C("#c99467"), 0.36f);
                float side = s % 2 == 0 ? 1 : -1;

                // el fósil: el espinazo en arco, las costillas y la calavera
                Vector2 Spine(float t) => new Vector2((-6.1f + t * 6.6f) * side, -3.35f + Mathf.Sin(t * 2.9f) * 1.15f);
                const int n = 22;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / n, w = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI * 0.8f + 0.25f);
                    Vector2 a = Spine(t), b = Spine((i + 0.8f) / n);
                    c.Line(a.x, a.y, b.x, b.y, 0.1f + 0.22f * w, 0.1f + 0.22f * w, bone, 4);
                    if (i < 7 || i > 18) continue;
                    float len = 1.35f * Mathf.Sin((i - 6f) / 13 * Mathf.PI) + 0.25f;
                    c.Line(a.x, a.y, a.x - 0.14f * side, a.y - len * 0.6f, 0.13f, 0.11f, bone * 0.95f, 5);
                    c.Line(a.x - 0.14f * side, a.y - len * 0.6f, a.x + 0.1f * side, a.y - len, 0.11f, 0.05f, bone * 0.95f, 5);
                }
                var head = Spine(1);
                c.Blob(head.x + 0.45f * side, head.y + 0.05f, 0.62f, 0.44f, bone, 5, 0.05f);
                c.Line(head.x + 0.7f * side, head.y - 0.02f, head.x + 1.75f * side, head.y - 0.28f, 0.52f, 0.2f, bone, 5);
                c.Line(head.x + 0.55f * side, head.y - 0.42f, head.x + 1.6f * side, head.y - 0.55f, 0.2f, 0.1f, bone * 0.95f, 5);
                c.Blob(head.x + 0.55f * side, head.y + 0.14f, 0.13f, 0.13f, C("#6b4a33"), 6, 0.05f);

                // vasijas y sillares de la ruina de arriba
                c.Jar(3.6f * side, -1.5f, 1.05f, 18, C("#c4744a"), 4);
                c.Jar(4.7f * side, -1.75f, 0.8f, -52, C("#a95c3c"), 4);
                for (int i = 0; i < 4; i++) c.Rect(5.3f * side - 0.62f + i * 0.05f, -4.3f + i * 0.5f, 5.3f * side + 0.62f - i * 0.05f, -3.85f + i * 0.5f, i % 2 == 0 ? stone : stone * 0.92f, 4);
                c.Rect(5.3f * side - 0.85f, -2.32f, 5.3f * side + 0.85f, -2.02f, stone * 1.04f, 4);

                // el agua de debajo del desierto
                c.Blob(2.2f * side, low + 0.75f, 3.1f, 0.42f, C("#2f8f92"), 3, 0.08f);
                c.Blob(2.0f * side, low + 0.86f, 2.6f, 0.2f, C("#56b9b3"), 4, 0.08f);
            }
        }

        public static void Sea(MeshKit kit, float low)
        {
            for (int s = 0; s < 4; s++)
            {
                var c = new Cutaway(kit, 90 + s);
                c.Face(s);
                c.Rocks(14, low + 0.25f, low + 0.8f, C("#8f7a63"), C("#b39b7c"), 0.26f);
            }
        }
    }
}
