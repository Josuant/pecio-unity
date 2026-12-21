// Pecio — los adornos de carta náutica antigua del maletín y la Lonja, dibujados a mano alzada con Painter2D (sin
// imágenes): los filetes dorados del marco con sus rosetas, la retícula de rumbos y la rosa de los vientos bajo las
// casillas, y el aro graduado del medallón. También el pergamino (una textura hecha aquí, con sus manchas y los bordes
// más tostados) y la letra: una romana antigua del sistema si la hay (Palatino, Book Antiqua, Georgia…).
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Pecio.UI
{
    public static class ChartOrnaments
    {
        static readonly Color Gold = new Color32(0xc9, 0xa3, 0x5a, 255), GoldSoft = new Color32(0xec, 0xd3, 0x9a, 150);
        static readonly Color Teal = new Color32(0x0a, 0x2c, 0x32, 255);
        static Color Ink(float a) => new Color(0.07f, 0.23f, 0.255f, a);

        // ------------------------------------------------------------ letra

        static FontAsset serif;
        static bool triedSerif;

        /// <summary>Pone la letra romana en «root» (y en lo que cuelga de él). Sin ninguna en el sistema, se queda la de siempre.</summary>
        public static void ApplyFont(VisualElement root)
        {
            if (!triedSerif)
            {
                triedSerif = true;
                foreach (var family in new[] { "Palatino Linotype", "Book Antiqua", "Constantia", "Georgia", "Times New Roman", "DejaVu Serif", "Noto Serif" })
                {
                    try { serif = FontAsset.CreateFontAsset(family, "Regular", 90); } catch (System.Exception) { serif = null; }
                    if (serif != null) break;
                }
            }
            if (serif != null) root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(serif));
        }

        // ------------------------------------------------------------ pergamino

        static Texture2D parchment;

        public static Texture2D Parchment()
        {
            if (parchment != null) return parchment;
            const int N = 256;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Pergamino", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            Color pale = new Color32(0xf3, 0xe8, 0xc9, 255), warm = new Color32(0xe0, 0xcf, 0xa2, 255), toast = new Color32(0xc4, 0xa9, 0x74, 255);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n = Mathf.PerlinNoise(u * 5 + 3.1f, v * 5 + 7.7f) * 0.6f + Mathf.PerlinNoise(u * 17 + 1.3f, v * 17 + 4.2f) * 0.3f + Mathf.PerlinNoise(u * 61, v * 61) * 0.1f;
                    var c = Color.Lerp(warm, pale, Step(0.25f, 0.75f, n));
                    // manchas de humedad, pocas y grandes
                    float stain = Step(0.68f, 0.86f, Mathf.PerlinNoise(u * 2.3f + 11, v * 2.3f + 5));
                    c = Color.Lerp(c, toast, stain * 0.35f);
                    // los bordes, más tostados
                    float edge = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                    c = Color.Lerp(toast, c, Step(-0.02f, 0.13f, edge + (n - 0.5f) * 0.05f));
                    px[y * N + x] = c;
                }
            t.SetPixels(px); t.Apply();
            return parchment = t;
        }

        /// <summary>0 por debajo de «a», 1 por encima de «b» y suave entre medias.</summary>
        static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        // ------------------------------------------------------------ marco

        /// <summary>Los filetes del marco: dos líneas doradas, una roseta en cada esquina y un rombo en mitad de cada lado.</summary>
        public static VisualElement Frame()
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList("case-frame");
            e.generateVisualContent += c =>
            {
                var r = c.visualElement.contentRect;
                if (r.width < 60 || r.height < 60) return;
                var p = c.painter2D;
                Box(p, r, 9, Gold, 1.5f);
                Box(p, r, 14, GoldSoft, 1);
                foreach (var corner in new[] { new Vector2(14, 14), new Vector2(r.width - 14, 14), new Vector2(14, r.height - 14), new Vector2(r.width - 14, r.height - 14) })
                {
                    p.fillColor = Teal; p.strokeColor = Gold; p.lineWidth = 1.5f;
                    p.BeginPath(); p.Arc(corner, 10, 0, 360); p.Fill(); p.Stroke();
                    p.strokeColor = GoldSoft; p.lineWidth = 1;
                    p.BeginPath(); p.Arc(corner, 6, 0, 360); p.Stroke();
                    for (int k = 0; k < 8; k++)
                    {
                        var d = Dir(k * 45f);
                        p.BeginPath(); p.MoveTo(corner + d * 1.5f); p.LineTo(corner + d * 6); p.Stroke();
                    }
                }
                foreach (var mid in new[] { new Vector2(r.width / 2, 9), new Vector2(r.width / 2, r.height - 9) })
                {
                    p.fillColor = Gold;
                    p.BeginPath(); p.MoveTo(mid + new Vector2(-9, 0)); p.LineTo(mid + new Vector2(0, -4.5f)); p.LineTo(mid + new Vector2(9, 0)); p.LineTo(mid + new Vector2(0, 4.5f)); p.ClosePath(); p.Fill();
                }
            };
            return e;
        }

        static void Box(Painter2D p, Rect r, float inset, Color color, float width)
        {
            p.strokeColor = color; p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(new Vector2(inset, inset)); p.LineTo(new Vector2(r.width - inset, inset));
            p.LineTo(new Vector2(r.width - inset, r.height - inset)); p.LineTo(new Vector2(inset, r.height - inset));
            p.ClosePath(); p.Stroke();
        }

        // ------------------------------------------------------------ retícula

        /// <summary>La retícula de la carta: círculos, 32 rumbos desde el centro y una rosa de los vientos, en tinta muy tenue.</summary>
        public static VisualElement Graticule()
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList("case-graticule");
            e.generateVisualContent += c =>
            {
                var r = c.visualElement.contentRect;
                if (r.width < 40 || r.height < 40) return;
                var p = c.painter2D;
                var o = new Vector2(r.width / 2, r.height / 2);
                float rad = Mathf.Min(r.width, r.height) / 2 - 6;
                for (int k = 0; k < 32; k++)
                {
                    var d = Dir(k * 11.25f);
                    // hasta el borde de la carta
                    float tx = Mathf.Abs(d.x) < 1e-4f ? float.MaxValue : (r.width / 2) / Mathf.Abs(d.x);
                    float ty = Mathf.Abs(d.y) < 1e-4f ? float.MaxValue : (r.height / 2) / Mathf.Abs(d.y);
                    p.strokeColor = Ink(k % 4 == 0 ? 0.2f : 0.1f); p.lineWidth = 1;
                    p.BeginPath(); p.MoveTo(o + d * rad * 0.16f); p.LineTo(o + d * Mathf.Min(tx, ty)); p.Stroke();
                }
                foreach (float f in new[] { 0.16f, 0.5f, 0.75f, 1f })
                {
                    p.strokeColor = Ink(f == 1f ? 0.26f : 0.16f); p.lineWidth = f == 1f ? 1.5f : 1;
                    p.BeginPath(); p.Arc(o, rad * f, 0, 360); p.Stroke();
                }
                // la rosa: ocho puntas, las cuatro mayores con media punta rellena
                for (int k = 0; k < 8; k++)
                {
                    float len = rad * (k % 2 == 0 ? 0.46f : 0.28f), a = k * 45f;
                    Vector2 tip = o + Dir(a) * len, l = o + Dir(a - 45) * rad * 0.07f, rr = o + Dir(a + 45) * rad * 0.07f;
                    p.fillColor = Ink(0.13f);
                    p.BeginPath(); p.MoveTo(o); p.LineTo(l); p.LineTo(tip); p.ClosePath(); p.Fill();
                    p.strokeColor = Ink(0.24f); p.lineWidth = 1;
                    p.BeginPath(); p.MoveTo(l); p.LineTo(tip); p.LineTo(rr); p.Stroke();
                }
            };
            return e;
        }

        // ------------------------------------------------------------ medallón

        /// <summary>El aro graduado del medallón de la ficha, como el limbo de una brújula.</summary>
        public static void Medallion(VisualElement medal)
        {
            medal.generateVisualContent += c =>
            {
                var r = c.visualElement.contentRect;
                if (r.width < 30) return;
                var p = c.painter2D;
                var o = new Vector2(r.width / 2, r.height / 2);
                float R = Mathf.Min(r.width, r.height) / 2;
                p.strokeColor = Gold; p.lineWidth = 3;
                p.BeginPath(); p.Arc(o, R - 1.5f, 0, 360); p.Stroke();
                p.strokeColor = GoldSoft; p.lineWidth = 1;
                p.BeginPath(); p.Arc(o, R - 13, 0, 360); p.Stroke();
                for (int k = 0; k < 32; k++)
                {
                    var d = Dir(k * 11.25f);
                    p.strokeColor = k % 4 == 0 ? Gold : GoldSoft; p.lineWidth = k % 4 == 0 ? 1.5f : 1;
                    p.BeginPath(); p.MoveTo(o + d * (R - (k % 4 == 0 ? 12.5f : 9))); p.LineTo(o + d * (R - 4)); p.Stroke();
                }
            };
        }

        /// <summary>Dirección en pantalla a «deg» grados del norte (arriba), en el sentido de las agujas.</summary>
        static Vector2 Dir(float deg) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), -Mathf.Cos(deg * Mathf.Deg2Rad));
    }
}
