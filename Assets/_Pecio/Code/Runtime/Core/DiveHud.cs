// Pecio — HUD provisional de la inmersión (UI Toolkit): aire, ráfaga, profundidad, velocidad, avisos y controles.
// Se monta por código para no atarse todavía al diseño final del HUD (index.html), que llega con el paso 3.
using System.Collections.Generic;
using Pecio.Diver.Logic;
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.Core
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class DiveHud : MonoBehaviour
    {
        [SerializeField] float toastSeconds = 4.5f;

        VisualElement root, airBar, airFill, gustBar, gustFill, toasts;
        Label airLabel, info, help;
        readonly List<(VisualElement el, float until)> live = new List<(VisualElement, float)>();

        static readonly Color Ink = new Color(0.98f, 0.95f, 0.88f), Panel = new Color(0.08f, 0.12f, 0.16f, 0.72f);
        static readonly Color AirOk = new Color(0.5f, 0.88f, 0.83f), AirLow = new Color(1f, 0.48f, 0.36f), Gust = new Color(0.95f, 0.8f, 0.45f);

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            var top = Box(root, 24, 24, null, null);
            info = Text(top, 22);
            airBar = Bar(top, out airFill, out airLabel);
            gustBar = Bar(top, out gustFill, out _);

            toasts = new VisualElement { pickingMode = PickingMode.Ignore };
            toasts.style.position = Position.Absolute; toasts.style.left = 0; toasts.style.right = 0; toasts.style.top = 120;
            toasts.style.alignItems = Align.Center;
            root.Add(toasts);

            var bottom = Box(root, 24, null, null, 24);
            help = Text(bottom, 17);
            help.text = "WASD / flechas: navegar · Shift: ráfaga · Espacio: bucear / subir · Clic: ir allí (doble: con ráfaga)\n" +
                        "Z / X: girar la cámara · C: carta · Rueda: zoom · Botón derecho: orbitar";
            help.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.8f);
        }

        public void Show(DiveGame g)
        {
            var d = g.Diver; var b = g.Boat;
            if (d.InWater)
            {
                double depth = System.Math.Max(0, -d.Y);
                info.text = d.State == DiverState.Down ? $"Bajando · {depth:0.0} m" : d.State == DiverState.Up ? "Subiendo" : $"Buceando · {depth:0.0} m";
                airBar.style.display = DisplayStyle.Flex; gustBar.style.display = DisplayStyle.None;
                float f = (float)d.AirFraction;
                airFill.style.width = Length.Percent(f * 100);
                airFill.style.backgroundColor = d.Air < d.AirMax * DiverSim.AirAlarm ? AirLow : AirOk;
                airLabel.text = $"Aire {System.Math.Max(0, d.Air):0} s";
            }
            else
            {
                double depth = Seabed.DepthAt(b.X, b.Z);
                string where = g.AtPort ? "En Puerto Albor" : depth >= DiverSim.MinDiveDepth ? $"Fondo {depth:0.0} m" : "Poco fondo";
                info.text = $"{where} · {System.Math.Abs(b.V):0.0} m/s";
                airBar.style.display = DisplayStyle.None; gustBar.style.display = DisplayStyle.Flex;
                gustFill.style.width = Length.Percent((float)b.Gust * 100);
                gustFill.style.backgroundColor = b.Tired ? new Color(0.6f, 0.55f, 0.5f) : Gust;
            }

            float now = Time.unscaledTime;
            for (int i = live.Count - 1; i >= 0; i--)
                if (now > live[i].until) { live[i].el.RemoveFromHierarchy(); live.RemoveAt(i); }
        }

        /// <summary>Un aviso que se va solo (bad: en rojo).</summary>
        public void Toast(string msg, bool bad = false)
        {
            if (toasts == null) return;
            foreach (var (el, _) in live) if (el is Label l && l.text == msg) return; // sin repetir el mismo a la vez
            var t = Text(toasts, 20);
            t.text = msg;
            t.style.backgroundColor = bad ? new Color(0.45f, 0.12f, 0.1f, 0.85f) : Panel;
            t.style.paddingLeft = t.style.paddingRight = 16; t.style.paddingTop = t.style.paddingBottom = 8;
            t.style.marginBottom = 6;
            SetRadius(t, 10);
            live.Add((t, Time.unscaledTime + toastSeconds));
            while (live.Count > 3) { live[0].el.RemoveFromHierarchy(); live.RemoveAt(0); }
        }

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
    }
}
