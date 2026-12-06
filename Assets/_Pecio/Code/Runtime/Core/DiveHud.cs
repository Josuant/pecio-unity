// Pecio — HUD provisional de la inmersión (UI Toolkit): día y hora, aire, ráfaga, profundidad, velocidad, doblones,
// deuda, carga, sonar, la ayuda de lo que se puede hacer ahora, los avisos y el recibo final al saldar la deuda.
// Se monta por código para no atarse todavía al diseño final del HUD (index.html).
using System.Collections.Generic;
using Pecio.Core.Logic;
using Pecio.Diver.Logic;
using Pecio.UI.Logic;
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.Core
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class DiveHud : MonoBehaviour
    {
        [SerializeField] float toastSeconds = 4.5f;

        VisualElement root, airBar, airFill, gustBar, gustFill, loadFill, debtFill, toasts, win;
        Label airLabel, info, clock, gold, debt, load, sonar, prompt, help, winStats;
        bool sonarHelp;
        readonly List<(VisualElement el, float until)> live = new List<(VisualElement, float)>();

        static readonly Color Ink = new Color(0.98f, 0.95f, 0.88f), Panel = new Color(0.08f, 0.12f, 0.16f, 0.72f);
        static readonly Color AirOk = new Color(0.5f, 0.88f, 0.83f), AirLow = new Color(1f, 0.48f, 0.36f), Gust = new Color(0.95f, 0.8f, 0.45f);
        static readonly Color GoldInk = new Color(0.97f, 0.8f, 0.4f);

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            var top = Box(root, 24, 24, null, null);
            clock = Text(top, 15); clock.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.75f);
            info = Text(top, 22);
            airBar = Bar(top, out airFill, out airLabel);
            gustBar = Bar(top, out gustFill, out _);

            var purse = Box(root, null, 24, 24, null);
            purse.style.alignItems = Align.FlexEnd;
            gold = Text(purse, 24); gold.style.color = GoldInk;
            debt = Text(purse, 17);
            var debtBar = Bar(purse, out debtFill, out _);
            debtBar.style.width = 200; debtBar.style.height = 6; debtBar.style.marginTop = 4; debtBar.style.marginBottom = 6;
            debtFill.style.backgroundColor = GoldInk;
            load = Text(purse, 17);
            var loadBar = Bar(purse, out loadFill, out _);
            loadBar.style.width = 200; loadBar.style.height = 8;
            loadFill.style.backgroundColor = AirOk;
            sonar = Text(purse, 15); sonar.style.marginTop = 6;

            toasts = new VisualElement { pickingMode = PickingMode.Ignore };
            toasts.style.position = Position.Absolute; toasts.style.left = 0; toasts.style.right = 0; toasts.style.top = 120;
            toasts.style.alignItems = Align.Center;
            root.Add(toasts);

            var promptRow = new VisualElement { pickingMode = PickingMode.Ignore };
            promptRow.style.position = Position.Absolute; promptRow.style.left = 0; promptRow.style.right = 0; promptRow.style.bottom = 96;
            promptRow.style.alignItems = Align.Center;
            root.Add(promptRow);
            prompt = Text(promptRow, 21);
            prompt.style.backgroundColor = Panel;
            prompt.style.paddingLeft = prompt.style.paddingRight = 18; prompt.style.paddingTop = prompt.style.paddingBottom = 8;
            SetRadius(prompt, 18);

            var bottom = Box(root, 24, null, null, 24);
            help = Text(bottom, 16);
            SetHelp(false);
            help.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.8f);

            BuildWin();
        }

        void SetHelp(bool withSonar)
        {
            sonarHelp = withSonar;
            help.text = "WASD / flechas: navegar · Shift: ráfaga · Espacio: bucear / subir · E: coger, excavar, atracar · Tab o I: maletín" + (withSonar ? " · Q: sonar" : "") + "\n" +
                        "Clic: ir allí (doble: con ráfaga) · Z / X: girar la cámara · C: carta · Rueda: zoom · Botón derecho: orbitar";
        }

        // ---------------------------------------------------------------- recibo final (index.html: #win)

        /// <summary>El recibo de la deuda saldada está a la vista (la partida se para).</summary>
        public bool WinShown => win != null && win.style.display == DisplayStyle.Flex;

        void BuildWin()
        {
            win = new VisualElement();
            win.style.position = Position.Absolute; win.style.left = 0; win.style.right = 0; win.style.top = 0; win.style.bottom = 0;
            win.style.alignItems = Align.Center; win.style.justifyContent = Justify.Center;
            win.style.backgroundColor = new Color(0.04f, 0.03f, 0.02f, 0.6f);
            win.style.display = DisplayStyle.None;
            root.Add(win);

            var card = new VisualElement();
            card.style.backgroundColor = new Color(0.14f, 0.09f, 0.06f, 0.96f);
            card.style.paddingLeft = card.style.paddingRight = 36; card.style.paddingTop = card.style.paddingBottom = 28;
            card.style.maxWidth = 620; card.style.alignItems = Align.Center;
            SetRadius(card, 16); SetBorder(card, new Color(GoldInk.r, GoldInk.g, GoldInk.b, 0.5f));
            win.Add(card);

            var kicker = Text(card, 15); kicker.text = "Astillero Medusa · recibo final"; kicker.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.7f);
            var h = Text(card, 34); h.text = "Deuda saldada"; h.style.color = GoldInk; h.style.marginTop = 6; h.style.marginBottom = 10;
            var p = Text(card, 18);
            p.text = "La barca es tuya. El Coloso sigue dormido, la serpiente sigue en La Garganta y quedan tesoros sin encajar.";
            p.style.unityTextAlign = TextAnchor.MiddleCenter;
            winStats = Text(card, 18); winStats.style.marginTop = 16; winStats.style.marginBottom = 18; winStats.style.color = GoldInk;
            winStats.style.unityTextAlign = TextAnchor.MiddleCenter;
            var go = new Button(HideWin) { text = "Seguir explorando" };
            go.style.fontSize = 18; go.style.paddingLeft = go.style.paddingRight = 22; go.style.paddingTop = go.style.paddingBottom = 10;
            go.style.backgroundColor = new Color(0.82f, 0.66f, 0.36f); go.style.color = new Color(0.16f, 0.1f, 0.03f);
            go.style.unityFontStyleAndWeight = FontStyle.Bold;
            SetRadius(go, 10); SetBorder(go, new Color(0.95f, 0.87f, 0.67f));
            card.Add(go);
        }

        public void ShowWin(int days, int dives, int sold, int earned)
        {
            if (win == null) return;
            winStats.text = $"{days} {(days == 1 ? "día" : "días")} · {dives} {(dives == 1 ? "inmersión" : "inmersiones")} · " +
                            $"{sold} {(sold == 1 ? "tesoro vendido" : "tesoros vendidos")} · {CaseSession.Gold(earned)} doblones ganados";
            win.style.display = DisplayStyle.Flex;
        }

        public void HideWin() { if (win != null) win.style.display = DisplayStyle.None; }

        public void Show(DiveGame g)
        {
            var d = g.Diver; var b = g.Boat; var e = g.Expedition;
            clock.text = e.Clock.Text + (e.Clock.IsNight ? " · noche" : "");
            if (d.InWater)
            {
                double depth = System.Math.Max(0, -d.Y);
                info.text = d.State == DiverState.Down ? $"Bajando · {Num(depth)} m" : d.State == DiverState.Up ? "Subiendo" : $"Buceando · {Num(depth)} m";
                airBar.style.display = DisplayStyle.Flex; gustBar.style.display = DisplayStyle.None;
                float f = (float)d.AirFraction;
                airFill.style.width = Length.Percent(f * 100);
                airFill.style.backgroundColor = d.Air < d.AirMax * DiverSim.AirAlarm ? AirLow : AirOk;
                airLabel.text = $"Aire {System.Math.Max(0, d.Air):0} s";
            }
            else
            {
                double depth = Seabed.DepthAt(b.X, b.Z);
                string where = g.AtPort ? "En Puerto Albor" : depth >= DiverSim.MinDiveDepth ? $"Fondo {Num(depth)} m" : "Poco fondo";
                string lonja = !g.AtPort && e.Grid.Items.Count > 0 ? $" · Lonja a {Expedition.DistanceToDock(b):0} m" : "";
                info.text = $"{where} · {Num(System.Math.Abs(b.V))} m/s{lonja}";
                airBar.style.display = DisplayStyle.None; gustBar.style.display = DisplayStyle.Flex;
                gustFill.style.width = Length.Percent((float)b.Gust * 100);
                gustFill.style.backgroundColor = b.Tired ? new Color(0.6f, 0.55f, 0.5f) : Gust;
            }

            gold.text = $"{CaseSession.Gold(e.Purse.Gold)} doblones";
            debt.text = e.Purse.Debt > 0 ? $"Deuda {CaseSession.Gold(e.Purse.Debt)}" : "Deuda saldada";
            int debt0 = e.Market.Config.Debt;
            debtFill.style.width = Length.Percent(debt0 > 0 ? (float)Clamp01(1 - (double)e.Purse.Debt / debt0) * 100 : 100);
            double kg = e.CargoKg;
            int n = e.Grid.Items.Count;
            load.text = $"Carga {Num(kg)} kg · {n} {(n == 1 ? "pieza" : "piezas")}";
            loadFill.style.width = Length.Percent((float)Clamp01(kg / 14) * 100);
            loadFill.style.backgroundColor = kg > 10 ? AirLow : AirOk;

            sonar.style.display = e.HasSonar ? DisplayStyle.Flex : DisplayStyle.None;
            if (e.HasSonar) sonar.text = e.SonarWait > 0 ? $"Sonar · {System.Math.Ceiling(e.SonarWait):0} s" : "Sonar listo (Q)";
            if (e.HasSonar != sonarHelp) SetHelp(e.HasSonar);

            string p = g.CaseOpen || WinShown ? "" : e.Prompt(d, b);
            prompt.text = p;
            prompt.style.display = string.IsNullOrEmpty(p) ? DisplayStyle.None : DisplayStyle.Flex;

            float now = Time.unscaledTime;
            for (int i = live.Count - 1; i >= 0; i--)
                if (now > live[i].until) { live[i].el.RemoveFromHierarchy(); live.RemoveAt(i); }
        }

        /// <summary>Un aviso que se va solo.</summary>
        public void Toast(string msg, ToastTone tone = ToastTone.Info)
        {
            if (toasts == null || string.IsNullOrEmpty(msg)) return;
            foreach (var (el, _) in live) if (el is Label l && l.text == msg) return; // sin repetir el mismo a la vez
            var t = Text(toasts, 20);
            t.text = msg;
            t.style.backgroundColor = tone == ToastTone.Bad ? new Color(0.45f, 0.12f, 0.1f, 0.85f) : Panel;
            if (tone == ToastTone.Gold) { t.style.color = GoldInk; SetBorder(t, GoldInk); }
            t.style.paddingLeft = t.style.paddingRight = 16; t.style.paddingTop = t.style.paddingBottom = 8;
            t.style.marginBottom = 6; t.style.maxWidth = 900;
            SetRadius(t, 10);
            live.Add((t, Time.unscaledTime + toastSeconds));
            while (live.Count > 3) { live[0].el.RemoveFromHierarchy(); live.RemoveAt(0); }
        }

        static string Num(double v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        static VisualElement Box(VisualElement parent, float? left, float? top, float? right, float? bottom)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.style.position = Position.Absolute;
            if (left != null) v.style.left = left.Value;
            if (top != null) v.style.top = top.Value;
            if (right != null) v.style.right = right.Value;
            if (bottom != null) v.style.bottom = bottom.Value;
            v.style.backgroundColor = Panel;
            v.style.paddingLeft = v.style.paddingRight = 14; v.style.paddingTop = v.style.paddingBottom = 10;
            SetRadius(v, 12);
            parent.Add(v);
            return v;
        }

        static Label Text(VisualElement parent, int size)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size; l.style.color = Ink; l.style.whiteSpace = WhiteSpace.Normal;
            parent.Add(l);
            return l;
        }

        static VisualElement Bar(VisualElement parent, out VisualElement fill, out Label label)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = 280; bar.style.height = 22; bar.style.marginTop = 8;
            bar.style.backgroundColor = new Color(1, 1, 1, 0.12f);
            SetRadius(bar, 6);
            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.position = Position.Absolute; fill.style.left = 0; fill.style.top = 0; fill.style.bottom = 0;
            SetRadius(fill, 6);
            bar.Add(fill);
            label = new Label { pickingMode = PickingMode.Ignore };
            label.style.fontSize = 15; label.style.color = new Color(0.05f, 0.1f, 0.12f);
            label.style.unityTextAlign = TextAnchor.MiddleCenter; label.style.flexGrow = 1;
            bar.Add(label);
            parent.Add(bar);
            return bar;
        }

        static void SetRadius(VisualElement v, float r) =>
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;

        static void SetBorder(VisualElement v, Color c)
        {
            v.style.borderTopWidth = v.style.borderBottomWidth = v.style.borderLeftWidth = v.style.borderRightWidth = 1;
            v.style.borderTopColor = v.style.borderBottomColor = v.style.borderLeftColor = v.style.borderRightColor = c;
        }
    }
}
