// Pecio — la bitácora en pantalla (index.html: #log; items.js: renderLog) con UI Toolkit, montada por código: los
// objetivos, los lugares, el catálogo de tesoros (con su icono, o un monograma si aún no hay dibujo) y los mensajes
// de las botellas. Se abre con J o H y se cierra con Escape, J, H o el botón. Lee Logbook.
using System.Collections.Generic;
using Pecio.Core.Logic;
using Pecio.UI;
using Pecio.UI.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.Core
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class LogbookView : MonoBehaviour
    {
        [SerializeField] ItemIconSet icons;

        static readonly Color Ink = new Color(0.95f, 0.93f, 0.89f), Mute = new Color(0.79f, 0.76f, 0.7f), Brass = new Color(0.93f, 0.83f, 0.6f),
            Walnut = new Color(0.16f, 0.11f, 0.08f, 0.97f), Line = new Color(0.93f, 0.83f, 0.6f, 0.3f), Done = new Color(0.5f, 0.88f, 0.83f);

        VisualElement root, overlay, report;
        Label reportText, reportNote;
        Button reportCopy;
        ScrollView body;
        Dictionary<string, string> monograms;

        public bool IsOpen => overlay != null && overlay.style.display == DisplayStyle.Flex;
        public bool ReportOpen => report != null && report.style.display == DisplayStyle.Flex;

        /// <summary>Se pulsó «Informe de la sesión» (telemetry.js: openReport). El juego lo prepara y llama a ShowReport.</summary>
        public event System.Action ReportRequested;
        /// <summary>Se pulsó «Copiar informe»: el juego copia el JSON y devuelve el aviso.</summary>
        public event System.Func<string> CopyRequested;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            overlay = new VisualElement();
            overlay.style.position = Position.Absolute; overlay.style.left = 0; overlay.style.right = 0; overlay.style.top = 0; overlay.style.bottom = 0;
            overlay.style.alignItems = Align.Center; overlay.style.justifyContent = Justify.Center;
            overlay.style.backgroundColor = new Color(0.04f, 0.03f, 0.02f, 0.6f);
            overlay.style.display = DisplayStyle.None;
            root.Add(overlay);

            var card = new VisualElement();
            card.style.backgroundColor = Walnut;
            card.style.width = Length.Percent(86); card.style.maxWidth = 980; card.style.maxHeight = Length.Percent(90);
            card.style.paddingLeft = card.style.paddingRight = 26; card.style.paddingTop = card.style.paddingBottom = 20;
            Round(card, 18); Border(card, 1, Line);
            overlay.Add(card);

            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; head.style.marginBottom = 12;
            var titles = new VisualElement(); titles.style.flexGrow = 1;
            titles.Add(Text("Bitácora", 28, Brass));
            titles.Add(Text("Lo que has visto, lo que te falta y lo que dicen las botellas.", 15, Mute));
            var rep = new Button(() => ReportRequested?.Invoke()) { text = "Informe de la sesión" };
            Pill(rep); rep.style.marginRight = 8;
            head.Add(titles); head.Add(rep);
            var close = new Button(Close) { text = "Cerrar (Esc)" };
            close.style.fontSize = 15; close.style.color = Ink; close.style.backgroundColor = new Color(1, 1, 1, 0.06f);
            close.style.paddingLeft = close.style.paddingRight = 14; close.style.paddingTop = close.style.paddingBottom = 6;
            Round(close, 10); Border(close, 1, Line);
            head.Add(close);
            card.Add(head);

            body = new ScrollView(ScrollViewMode.Vertical);
            body.style.flexShrink = 1;
            card.Add(body);

            // el informe de la sesión, encima de la bitácora (index.html: #rep)
            report = new VisualElement();
            report.style.position = Position.Absolute; report.style.left = 0; report.style.right = 0; report.style.top = 0; report.style.bottom = 0;
            report.style.alignItems = Align.Center; report.style.justifyContent = Justify.Center;
            report.style.backgroundColor = new Color(0.04f, 0.03f, 0.02f, 0.7f);
            report.style.display = DisplayStyle.None;
            overlay.Add(report);
            var rcard = new VisualElement();
            rcard.style.backgroundColor = Walnut; rcard.style.width = Length.Percent(70); rcard.style.maxWidth = 820;
            rcard.style.paddingLeft = rcard.style.paddingRight = 24; rcard.style.paddingTop = rcard.style.paddingBottom = 18;
            Round(rcard, 16); Border(rcard, 1, Line);
            report.Add(rcard);
            rcard.Add(Text("Informe de la sesión", 24, Brass));
            reportText = Text("", 15, Ink);
            reportText.style.marginTop = 10; reportText.style.marginBottom = 10;
            reportText.selection.isSelectable = true;
            rcard.Add(reportText);
            reportNote = Text("", 13, Mute);
            rcard.Add(reportNote);
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.justifyContent = Justify.FlexEnd; row.style.marginTop = 12;
            reportCopy = new Button(() => { var msg = CopyRequested?.Invoke(); if (msg != null) reportCopy.text = msg; }) { text = "Copiar informe" };
            Pill(reportCopy); reportCopy.style.marginRight = 8;
            var rclose = new Button(CloseReport) { text = "Cerrar" };
            Pill(rclose);
            row.Add(reportCopy); row.Add(rclose);
            rcard.Add(row);
        }

        static void Pill(Button b)
        {
            b.style.fontSize = 15; b.style.color = Ink; b.style.backgroundColor = new Color(1, 1, 1, 0.06f);
            b.style.paddingLeft = b.style.paddingRight = 14; b.style.paddingTop = b.style.paddingBottom = 6;
            Round(b, 10); Border(b, 1, Line);
        }

        /// <summary>Enseña el resumen; «note» dice dónde se guardó el JSON.</summary>
        public void ShowReport(string text, string note)
        {
            if (report == null) return;
            reportText.text = text; reportNote.text = note; reportCopy.text = "Copiar informe";
            report.style.display = DisplayStyle.Flex;
        }

        public void CloseReport() { if (report != null) report.style.display = DisplayStyle.None; }

        public void Open(Logbook log)
        {
            if (overlay == null) return;
            Render(log);
            overlay.style.display = DisplayStyle.Flex;
        }

        public void Close() { CloseReport(); if (overlay != null) overlay.style.display = DisplayStyle.None; }

        void Render(Logbook log)
        {
            body.Clear();
            var top = new VisualElement(); top.style.flexDirection = FlexDirection.Row; top.style.flexWrap = Wrap.Wrap;
            body.Add(top);

            var goals = Section(top, "Objetivos", 1);
            foreach (var g in log.Goals) goals.Add(Bullet(g.Done, g.Text));
            var sites = Section(top, "Lugares", 1);
            foreach (var s in log.Sites) sites.Add(Bullet(s.Done, s.Text));

            var cat = Section(body, $"Catálogo de tesoros  {log.FoundCount}/{log.Catalog.Count}", 0);
            var grid = new VisualElement(); grid.style.flexDirection = FlexDirection.Row; grid.style.flexWrap = Wrap.Wrap;
            cat.Add(grid);
            if (monograms == null)
            {
                var defs = new List<Pecio.Data.ItemDef>();
                foreach (var e in log.Catalog) defs.Add(e.Def);
                monograms = ItemMonograms.Build(defs);
            }
            foreach (var e in log.Catalog) grid.Add(Figure(e));

            var notes = Section(body, "Mensajes en botellas", 0);
            if (log.Notes.Count == 0) notes.Add(Text("Aún no has leído ninguno. Coge una botella y pulsa «Leer el mensaje».", 15, Mute));
            foreach (var n in log.Notes)
            {
                var q = Text(n, 16, Ink);
                q.style.unityFontStyleAndWeight = FontStyle.Italic;
                q.style.borderLeftWidth = 3; q.style.borderLeftColor = Brass;
                q.style.paddingLeft = 12; q.style.marginBottom = 10;
                notes.Add(q);
            }
        }

        VisualElement Figure(Logbook.Entry e)
        {
            var fig = new VisualElement();
            fig.style.width = 92; fig.style.marginRight = 10; fig.style.marginBottom = 12; fig.style.alignItems = Align.Center;
            var box = new VisualElement();
            box.style.width = 64; box.style.height = 64; box.style.alignItems = Align.Center; box.style.justifyContent = Justify.Center;
            box.style.backgroundColor = new Color(0.07f, 0.25f, 0.24f);
            Round(box, 10); Border(box, 1, Line);
            var sprite = icons != null ? icons.Get(e.Def.Id) : null;
            if (sprite != null)
            {
                var img = new VisualElement();
                img.style.width = 52; img.style.height = 52;
                img.style.backgroundImage = new StyleBackground(sprite);
                img.style.unityBackgroundImageTintColor = e.Found ? Color.white : new Color(0, 0, 0, 0.75f);
                box.Add(img);
            }
            else
            {
                var m = Text(e.Found && monograms.TryGetValue(e.Def.Id, out var mono) ? mono : "?", 22, e.Found ? Brass : Mute);
                m.style.unityFontStyleAndWeight = FontStyle.Bold;
                box.Add(m);
            }
            fig.Add(box);
            var cap = Text(e.Caption, 13, e.Found ? Ink : Mute);
            cap.style.unityTextAlign = TextAnchor.UpperCenter; cap.style.marginTop = 4;
            fig.Add(cap);
            return fig;
        }

        static VisualElement Section(VisualElement parent, string title, float grow)
        {
            var s = new VisualElement();
            s.style.flexGrow = grow; s.style.flexBasis = grow > 0 ? 300 : StyleKeyword.Auto;
            s.style.marginBottom = 18; s.style.marginRight = grow > 0 ? 24 : 0;
            var h = Text(title, 19, Brass);
            h.style.marginBottom = 8; h.style.borderBottomWidth = 1; h.style.borderBottomColor = Line; h.style.paddingBottom = 4;
            s.Add(h);
            parent.Add(s);
            return s;
        }

        static VisualElement Bullet(bool done, string text)
        {
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.marginBottom = 6;
            var mark = Text(done ? "✓" : "○", 16, done ? Done : Mute); mark.style.width = 22;
            var t = Text(text, 16, done ? Done : Ink); t.style.flexShrink = 1;
            row.Add(mark); row.Add(t);
            return row;
        }

        static Label Text(string s, int size, Color c)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size; l.style.color = c; l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        static void Round(VisualElement v, float r) =>
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;

        static void Border(VisualElement v, float w, Color c)
        {
            v.style.borderTopWidth = v.style.borderBottomWidth = v.style.borderLeftWidth = v.style.borderRightWidth = w;
            v.style.borderTopColor = v.style.borderBottomColor = v.style.borderLeftColor = v.style.borderRightColor = c;
        }
    }
}
