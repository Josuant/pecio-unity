// Pecio — la carta náutica en pantalla (chart.js: drawChart y drawFull; index.html: #map y #bigmap) con UI Toolkit.
// La pequeña, abajo a la derecha, gira con la cámara y lleva la barca en el centro; un clic (o M) abre la grande,
// norte arriba, con los nombres de lo descubierto y el rumbo: clic para marcarlo, clic derecho para quitarlo.
// El mapa y la niebla salen de ChartMap; aquí solo se copian a una textura y se pintan las marcas encima.
using System;
using System.Collections.Generic;
using Pecio.Treasure.Logic;
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.Core
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class ChartView : MonoBehaviour
    {
        [SerializeField] float miniSize = 160;
        [SerializeField] float fullMaxSize = 760;

        /// <summary>Lo que hay que dibujar en este fotograma.</summary>
        public struct Frame
        {
            public double BoatX, BoatZ, BoatAng, Az, CenX, CenZ, Time;
            public IReadOnlyList<DriftBottle> Bottles;
            public IReadOnlyList<MapMark> Marks;
            public ICollection<string> Sites;
        }

        public bool FullOpen => full != null && full.style.display == DisplayStyle.Flex;
        public event Action PinChanged;

        static readonly Color Ink = new Color(0.98f, 0.95f, 0.88f), Brown = Hex("#3a2619"), Port = Hex("#f2c357"), MarkRed = Hex("#d2412c"),
            BottleRim = Hex("#2f7f6e"), PinBlue = Hex("#2b7de0"), SiteDot = new Color(60 / 255f, 38 / 255f, 20 / 255f, 0.88f), BoatFill = Hex("#fff4dc");

        ChartMap map;
        Texture2D tex;
        Color32[] pixels;
        Frame f;

        VisualElement root, mini, miniImg, miniMarks, full, fullImg, fullMarks;
        Label miniPort, miniNorth, fullTitle;
        readonly List<Label> siteLabels = new List<Label>();
        float fullSize = 640;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            BuildMini();
            BuildFull();
        }

        public void Bind(ChartMap m)
        {
            map = m;
            if (tex == null)
            {
                tex = new Texture2D(ChartMap.N, ChartMap.N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Carta náutica" };
                pixels = new Color32[ChartMap.N * ChartMap.N];
            }
            map.Dirty = true;
            if (miniImg != null) { miniImg.style.backgroundImage = new StyleBackground(tex); fullImg.style.backgroundImage = new StyleBackground(tex); }
        }

        void OnDestroy() { if (tex != null) Destroy(tex); }

        // ---------------------------------------------------------------- montar

        void BuildMini()
        {
            mini = new VisualElement();
            mini.style.position = Position.Absolute; mini.style.right = 24; mini.style.bottom = 24;
            mini.style.width = miniSize; mini.style.height = miniSize;
            mini.style.overflow = Overflow.Hidden;
            mini.style.backgroundColor = new Color(0.11f, 0.29f, 0.36f);
            Round(mini, miniSize / 2);
            Border(mini, 3, new Color(0.79f, 0.64f, 0.35f));
            mini.RegisterCallback<ClickEvent>(_ => OpenFull());
            root.Add(mini);

            miniImg = new VisualElement { pickingMode = PickingMode.Ignore };
            miniImg.style.position = Position.Absolute;
            if (tex != null) miniImg.style.backgroundImage = new StyleBackground(tex);
            mini.Add(miniImg);

            miniMarks = new VisualElement { pickingMode = PickingMode.Ignore };
            miniMarks.style.position = Position.Absolute; miniMarks.style.left = 0; miniMarks.style.top = 0; miniMarks.style.right = 0; miniMarks.style.bottom = 0;
            miniMarks.generateVisualContent += DrawMini;
            mini.Add(miniMarks);

            miniPort = Tag(mini, "L", 11, Brown);
            miniNorth = Tag(mini, "N", 15, Hex("#c0392b"));
        }

        void BuildFull()
        {
            full = new VisualElement();
            full.style.position = Position.Absolute; full.style.left = 0; full.style.right = 0; full.style.top = 0; full.style.bottom = 0;
            full.style.alignItems = Align.Center; full.style.justifyContent = Justify.Center;
            full.style.backgroundColor = new Color(0.04f, 0.03f, 0.02f, 0.6f);
            full.style.display = DisplayStyle.None;
            root.Add(full);

            var card = new VisualElement();
            card.style.backgroundColor = Hex("#2a1d14");
            card.style.paddingLeft = card.style.paddingRight = 20; card.style.paddingTop = card.style.paddingBottom = 16;
            Round(card, 18); Border(card, 1, new Color(0.93f, 0.83f, 0.6f, 0.35f));
            full.Add(card);

            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; head.style.marginBottom = 10;
            var titles = new VisualElement(); titles.style.flexGrow = 1;
            fullTitle = new Label("Carta del archipiélago"); fullTitle.style.fontSize = 24; fullTitle.style.color = Hex("#ecd39a");
            var sub = new Label("Clic en la carta: marcar rumbo · clic derecho: quitarlo"); sub.style.fontSize = 14; sub.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.75f);
            titles.Add(fullTitle); titles.Add(sub);
            var close = new Button(CloseFull) { text = "Cerrar (M)" };
            close.style.fontSize = 15; close.style.color = Ink; close.style.backgroundColor = new Color(1, 1, 1, 0.06f);
            close.style.paddingLeft = close.style.paddingRight = 14; close.style.paddingTop = close.style.paddingBottom = 6;
            Round(close, 10); Border(close, 1, new Color(0.93f, 0.83f, 0.6f, 0.35f));
            head.Add(titles); head.Add(close);
            card.Add(head);

            fullImg = new VisualElement();
            fullImg.style.width = fullSize; fullImg.style.height = fullSize;
            Round(fullImg, 6);
            if (tex != null) fullImg.style.backgroundImage = new StyleBackground(tex);
            fullImg.RegisterCallback<PointerDownEvent>(OnFullClick);
            card.Add(fullImg);
            fullMarks = new VisualElement { pickingMode = PickingMode.Ignore };
            fullMarks.style.position = Position.Absolute; fullMarks.style.left = 0; fullMarks.style.top = 0; fullMarks.style.right = 0; fullMarks.style.bottom = 0;
            fullMarks.generateVisualContent += DrawFull;
            fullImg.Add(fullMarks);

            var legend = new VisualElement(); legend.style.flexDirection = FlexDirection.Row; legend.style.marginTop = 10; legend.style.flexWrap = Wrap.Wrap;
            foreach (var (c, t) in new[] { (Port, "Lonja"), (Color.white, "Botella a la deriva"), (MarkRed, "✕ Tesoro de una botella"), (PinBlue, "Tu rumbo") })
            {
                var dot = new VisualElement(); dot.style.width = 12; dot.style.height = 12; dot.style.backgroundColor = c; Round(dot, 6); dot.style.marginRight = 6;
                var l = new Label(t); l.style.fontSize = 14; l.style.color = Ink; l.style.marginRight = 18;
                var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center;
                row.Add(dot); row.Add(l); legend.Add(row);
            }
            card.Add(legend);
        }

        static Label Tag(VisualElement parent, string text, int size, Color c)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.position = Position.Absolute; l.style.fontSize = size; l.style.color = c;
            l.style.unityFontStyleAndWeight = FontStyle.Bold; l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.width = 20; l.style.height = 20; l.style.marginLeft = -10; l.style.marginTop = -10;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            parent.Add(l);
            return l;
        }

        // ---------------------------------------------------------------- abrir y cerrar la grande

        public void OpenFull()
        {
            if (full == null || map == null) return;
            var r = root.contentRect;
            float avail = float.IsNaN(r.height) || r.height <= 0 ? fullMaxSize : r.height - 170;
            fullSize = Mathf.Clamp(Mathf.Min(avail, r.width - 80), 320, fullMaxSize);
            fullImg.style.width = fullSize; fullImg.style.height = fullSize;
            full.style.display = DisplayStyle.Flex;
            fullMarks.MarkDirtyRepaint();
        }

        public void CloseFull() { if (full != null) full.style.display = DisplayStyle.None; }

        void OnFullClick(PointerDownEvent e)
        {
            if (map == null) return;
            if (e.button == 1) map.Pin = null;
            else if (e.button == 0) { var (x, z) = ChartMap.FullToWorld(e.localPosition.x, e.localPosition.y, fullSize); map.TogglePin(x, z); }
            else return;
            PinChanged?.Invoke();
            fullMarks.MarkDirtyRepaint();
            e.StopPropagation();
        }

        /// <summary>¿El puntero está sobre la carta? (para que el clic no mueva la barca).</summary>
        public bool IsOver(Vector2 screen)
        {
            if (root?.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return (FullOpen && full.worldBound.Contains(p)) || mini.worldBound.Contains(p);
        }

        // ---------------------------------------------------------------- cada fotograma

        /// <summary>Esconde la carta pequeña (modo foto).</summary>
        public void SetMiniVisible(bool on) { if (mini != null) mini.visible = on; }

        public void Tick(Frame frame)
        {
            if (map == null || mini == null) return;
            f = frame;
            if (map.Dirty) Upload();

            // la carta pequeña: la imagen gira alrededor de la barca, que queda en el centro
            float R = miniSize / 2, s = (float)(miniSize / ChartMap.MiniSpan), size = ChartMap.N * s;
            float u = (float)(f.BoatX + ChartMap.WH + 0.5) * s, v = (float)(f.BoatZ + ChartMap.WH + 0.5) * s;
            miniImg.style.width = size; miniImg.style.height = size;
            miniImg.style.left = R - u; miniImg.style.top = R - v;
            miniImg.style.transformOrigin = new TransformOrigin(new Length(u, LengthUnit.Pixel), new Length(v, LengthUnit.Pixel));
            miniImg.style.rotate = new Rotate(new Angle((float)(f.Az * Mathf.Rad2Deg), AngleUnit.Degree));

            var port = ChartMap.ClampToEdge(ChartMap.MiniPoint(Geography.DockPoint.X, Geography.DockPoint.Z, f.BoatX, f.BoatZ, f.Az, R), R, 10, out _);
            miniPort.style.left = (float)port.X; miniPort.style.top = (float)port.Y;
            var north = ChartMap.MiniNorth(f.Az, R);
            miniNorth.style.left = (float)north.X; miniNorth.style.top = (float)north.Y;
            miniMarks.MarkDirtyRepaint();
            if (FullOpen) { fullMarks.MarkDirtyRepaint(); PlaceSiteLabels(); }
        }

        void Upload()
        {
            map.Dirty = false;
            int n = ChartMap.N;
            for (int j = 0; j < n; j++)
            {
                int row = (n - 1 - j) * n; // la fila de arriba de la carta (z más negativa, el norte) va arriba en la textura
                for (int i = 0; i < n; i++)
                {
                    map.Pixel(j * n + i, out byte r, out byte g, out byte b);
                    pixels[row + i] = new Color32(r, g, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        // ---------------------------------------------------------------- dibujo de las marcas

        void DrawMini(MeshGenerationContext mgc)
        {
            if (map == null) return;
            var p = mgc.painter2D;
            float R = miniSize / 2;
            (double X, double Y) P(double x, double z) => ChartMap.MiniPoint(x, z, f.BoatX, f.BoatZ, f.Az, R);
            Vector2 V((double X, double Y) q) => new Vector2((float)q.X, (float)q.Y);

            // la vitrina: el trozo de mar que estás mirando
            double h = Geography.Half;
            p.strokeColor = new Color(1, 1, 1, 0.75f); p.lineWidth = 1.2f;
            p.BeginPath();
            p.MoveTo(V(P(f.CenX - h, f.CenZ - h))); p.LineTo(V(P(f.CenX + h, f.CenZ - h)));
            p.LineTo(V(P(f.CenX + h, f.CenZ + h))); p.LineTo(V(P(f.CenX - h, f.CenZ + h))); p.ClosePath();
            p.Stroke();

            if (f.Sites != null)
                foreach (var site in Geography.Sites)
                    if (site.R > 0 && f.Sites.Contains(site.Id)) Dot(p, V(P(site.X, site.Z)), 3.2f, SiteDot, null, 0);
            if (f.Bottles != null)
                foreach (var b in f.Bottles)
                {
                    var q = ChartMap.ClampToEdge(P(b.X, b.Z), R, 8, out bool outside);
                    if (!outside) Dot(p, V(q), 3.2f + Mathf.Sin((float)(f.Time * 5)) * 0.8f, Color.white, BottleRim, 1.5f);
                }
            if (f.Marks != null)
                foreach (var m in f.Marks) Cross(p, V(ChartMap.ClampToEdge(P(m.X, m.Z), R, 10, out _)), 5, 3);
            if (map.Pin is (double px, double pz))
            {
                var q = ChartMap.ClampToEdge(P(px, pz), R, 10, out bool outside);
                Dot(p, V(q), outside ? 6 : 5, PinBlue, Color.white, 2);
            }
            Dot(p, V(ChartMap.ClampToEdge(P(Geography.DockPoint.X, Geography.DockPoint.Z), R, 10, out _)), 8, Port, Brown, 2);
            Boat(p, new Vector2(R, R), (float)ChartMap.MiniBoatAngle(f.BoatAng, f.Az), 1);
        }

        void DrawFull(MeshGenerationContext mgc)
        {
            if (map == null) return;
            var p = mgc.painter2D;
            float W = fullSize;
            Vector2 P(double x, double z) { var q = ChartMap.FullPoint(x, z, W); return new Vector2((float)q.X, (float)q.Y); }

            // retícula de carta
            p.strokeColor = new Color(90 / 255f, 60 / 255f, 30 / 255f, 0.18f); p.lineWidth = 1;
            for (int k = 1; k < 8; k++)
            {
                float c = k / 8f * W;
                p.BeginPath(); p.MoveTo(new Vector2(c, 0)); p.LineTo(new Vector2(c, W)); p.Stroke();
                p.BeginPath(); p.MoveTo(new Vector2(0, c)); p.LineTo(new Vector2(W, c)); p.Stroke();
            }
            if (f.Sites != null)
                foreach (var site in Geography.Sites)
                    if (site.R > 0 && site.Id != Geography.Port.Id && f.Sites.Contains(site.Id)) Dot(p, P(site.X, site.Z), 4, SiteDot, null, 0);
            if (f.Bottles != null) foreach (var b in f.Bottles) Dot(p, P(b.X, b.Z), 5, Color.white, BottleRim, 2);
            if (f.Marks != null) foreach (var m in f.Marks) Cross(p, P(m.X, m.Z), 7, 4);
            Dot(p, P(Geography.DockPoint.X, Geography.DockPoint.Z), 10, Port, Brown, 2.5f);
            if (map.Pin is (double px, double pz))
            {
                var q = P(px, pz);
                p.strokeColor = Color.white; p.lineWidth = 2.5f;
                p.BeginPath(); p.MoveTo(q); p.LineTo(q + new Vector2(0, -10)); p.Stroke();
                Dot(p, q + new Vector2(0, -16), 8, PinBlue, Color.white, 2.5f);
            }
            Boat(p, P(f.BoatX, f.BoatZ), Mathf.PI - (float)f.BoatAng, 1.3f);
        }

        void PlaceSiteLabels()
        {
            int k = 0;
            if (f.Sites != null)
                foreach (var site in Geography.Sites)
                {
                    if (site.R <= 0 || site.Id == Geography.Port.Id || !f.Sites.Contains(site.Id)) continue;
                    if (k == siteLabels.Count)
                    {
                        var l = new Label { pickingMode = PickingMode.Ignore };
                        l.style.position = Position.Absolute; l.style.fontSize = 15; l.style.color = SiteDot;
                        l.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic; l.style.unityTextAlign = TextAnchor.MiddleCenter;
                        l.style.width = 220; l.style.marginLeft = -110; l.style.marginTop = -26;
                        l.style.backgroundColor = new Color(240 / 255f, 226 / 255f, 190 / 255f, 0.55f);
                        Round(l, 6);
                        fullImg.Add(l);
                        siteLabels.Add(l);
                    }
                    var q = ChartMap.FullPoint(site.X, site.Z, fullSize);
                    var lab = siteLabels[k++];
                    lab.text = site.Name; lab.style.left = (float)q.X; lab.style.top = (float)q.Y; lab.style.display = DisplayStyle.Flex;
                    lab.style.width = StyleKeyword.Auto; lab.style.marginLeft = -site.Name.Length * 4;
                }
            for (; k < siteLabels.Count; k++) siteLabels[k].style.display = DisplayStyle.None;
        }

        static void Dot(Painter2D p, Vector2 c, float r, Color fill, Color? stroke, float width)
        {
            p.BeginPath();
            p.Arc(c, r, new Angle(0, AngleUnit.Degree), new Angle(360, AngleUnit.Degree));
            p.ClosePath();
            p.fillColor = fill; p.Fill();
            if (stroke is Color s && width > 0) { p.strokeColor = s; p.lineWidth = width; p.Stroke(); }
        }

        static void Cross(Painter2D p, Vector2 c, float r, float width)
        {
            p.strokeColor = MarkRed; p.lineWidth = width; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(c + new Vector2(-r, -r)); p.LineTo(c + new Vector2(r, r)); p.Stroke();
            p.BeginPath(); p.MoveTo(c + new Vector2(r, -r)); p.LineTo(c + new Vector2(-r, r)); p.Stroke();
            p.lineCap = LineCap.Butt;
        }

        /// <summary>La flecha de la barca (punta hacia arriba antes de girar).</summary>
        static void Boat(Painter2D p, Vector2 c, float angle, float scale)
        {
            float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
            Vector2 T(float x, float y) => c + new Vector2(cs * x - sn * y, sn * x + cs * y) * scale;
            p.BeginPath();
            p.MoveTo(T(0, -10)); p.LineTo(T(6.5f, 8)); p.LineTo(T(0, 4)); p.LineTo(T(-6.5f, 8)); p.ClosePath();
            p.fillColor = BoatFill; p.Fill();
            p.strokeColor = Brown; p.lineWidth = 2; p.Stroke();
        }

        static void Round(VisualElement v, float r) =>
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;

        static void Border(VisualElement v, float w, Color c)
        {
            v.style.borderTopWidth = v.style.borderBottomWidth = v.style.borderLeftWidth = v.style.borderRightWidth = w;
            v.style.borderTopColor = v.style.borderBottomColor = v.style.borderLeftColor = v.style.borderRightColor = c;
        }

        /// <summary>#rrggbb sin llamar a Unity (sirve en inicializadores estáticos).</summary>
        static Color Hex(string h) =>
            new Color(Convert.ToInt32(h.Substring(1, 2), 16) / 255f, Convert.ToInt32(h.Substring(3, 2), 16) / 255f, Convert.ToInt32(h.Substring(5, 2), 16) / 255f);
    }
}
