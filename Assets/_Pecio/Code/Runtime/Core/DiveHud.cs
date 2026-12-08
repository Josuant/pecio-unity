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
        Label airLabel, info, clock, zone, plate, gold, debt, load, sonar, prompt, help, winStats, portTag;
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

            // el rojo de los bordes (main.js: uDanger en el pase final): una viñeta hecha por código, teñida
            vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            vignette.style.position = Position.Absolute;
            vignette.style.left = 0; vignette.style.right = 0; vignette.style.top = 0; vignette.style.bottom = 0;
            vignette.style.backgroundImage = new StyleBackground(VignetteTexture());
            vignette.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            vignette.style.unityBackgroundImageTintColor = new Color(0.75f, 0.05f, 0.03f, 0);
            vignette.style.display = DisplayStyle.None;
            root.Add(vignette);

            var top = Box(root, 24, 24, null, null);
            zone = Text(top, 22); zone.style.color = new Color(1f, 0.96f, 0.86f);
            plate = Text(top, 14); plate.style.color = new Color(Ink.r, Ink.g, Ink.b, 0.7f); plate.style.marginBottom = 6;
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

            portTag = new Label { pickingMode = PickingMode.Ignore };
            portTag.style.position = Position.Absolute;
            portTag.style.backgroundColor = new Color(0.94f, 0.83f, 0.57f);
            portTag.style.color = new Color(0.16f, 0.1f, 0.03f);
            portTag.style.fontSize = 14; portTag.style.unityFontStyleAndWeight = FontStyle.Bold;
            portTag.style.paddingLeft = portTag.style.paddingRight = 10; portTag.style.paddingTop = portTag.style.paddingBottom = 4;
            portTag.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            portTag.style.display = DisplayStyle.None;
            SetRadius(portTag, 999);
            root.Add(portTag);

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

            BuildKraken();
            BuildWin();
        }

        // ---------------------------------------------------------------- combate con el kraken (estilo carta náutica)

        static readonly Color Parch = new Color(0.94f, 0.89f, 0.76f, 0.96f), TealDeep = new Color(0.04f, 0.17f, 0.2f),
            Rust = new Color(0.71f, 0.33f, 0.24f), Sepia = new Color(0.29f, 0.23f, 0.13f), Brass = new Color(0.79f, 0.64f, 0.35f);
        VisualElement krakenPanel, krakenFill, krakenGhost, hullRow, reloadFill;
        Label krakenName, cannonLabel;
        float krakenShown = -1;

        void BuildKraken()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute; row.style.left = 0; row.style.right = 0; row.style.top = 22;
            row.style.alignItems = Align.Center;
            root.Add(row);
            krakenPanel = new VisualElement { pickingMode = PickingMode.Ignore };
            krakenPanel.style.backgroundColor = Parch;
            krakenPanel.style.paddingLeft = krakenPanel.style.paddingRight = 22; krakenPanel.style.paddingTop = 8; krakenPanel.style.paddingBottom = 10;
            krakenPanel.style.alignItems = Align.Center;
            krakenPanel.style.borderTopWidth = krakenPanel.style.borderBottomWidth = krakenPanel.style.borderLeftWidth = krakenPanel.style.borderRightWidth = 3;
            krakenPanel.style.borderTopColor = krakenPanel.style.borderBottomColor = krakenPanel.style.borderLeftColor = krakenPanel.style.borderRightColor = TealDeep;
            SetRadius(krakenPanel, 4);
            krakenPanel.style.display = DisplayStyle.None;
            row.Add(krakenPanel);

            krakenName = Text(krakenPanel, 19);
            krakenName.text = "~ Kraken del Abismo ~";
            krakenName.style.color = Sepia; krakenName.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic;
            krakenName.style.letterSpacing = 2;

            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = 420; bar.style.height = 14; bar.style.marginTop = 5;
            bar.style.backgroundColor = new Color(Sepia.r, Sepia.g, Sepia.b, 0.25f);
            SetBorder(bar, Sepia);
            krakenPanel.Add(bar);
            krakenGhost = new VisualElement { pickingMode = PickingMode.Ignore }; // lo que acaba de perder, en blanco, que se va
            krakenGhost.style.position = Position.Absolute; krakenGhost.style.left = 0; krakenGhost.style.top = 0; krakenGhost.style.bottom = 0;
            krakenGhost.style.backgroundColor = new Color(1f, 0.97f, 0.88f);
            bar.Add(krakenGhost);
            krakenFill = new VisualElement { pickingMode = PickingMode.Ignore };
            krakenFill.style.position = Position.Absolute; krakenFill.style.left = 0; krakenFill.style.top = 0; krakenFill.style.bottom = 0;
            krakenFill.style.backgroundColor = Rust;
            bar.Add(krakenFill);

            var low = new VisualElement { pickingMode = PickingMode.Ignore };
            low.style.flexDirection = FlexDirection.Row; low.style.alignItems = Align.Center; low.style.marginTop = 7;
            krakenPanel.Add(low);
            var hl = Text(low, 14); hl.text = "Casco"; hl.style.color = Sepia; hl.style.marginRight = 6;
            hullRow = new VisualElement { pickingMode = PickingMode.Ignore };
            hullRow.style.flexDirection = FlexDirection.Row;
            low.Add(hullRow);
            for (int i = 0; i < Pecio.Core.Logic.KrakenFight.MaxHull; i++)
            {
                var plank = new VisualElement { pickingMode = PickingMode.Ignore };
                plank.style.width = 22; plank.style.height = 12; plank.style.marginRight = 3;
                plank.style.rotate = new Rotate(-8);
                SetRadius(plank, 2); SetBorder(plank, Sepia);
                hullRow.Add(plank);
            }
            cannonLabel = Text(low, 14); cannonLabel.style.color = Sepia; cannonLabel.style.marginLeft = 18; cannonLabel.text = "Cañón";
            var rb = new VisualElement { pickingMode = PickingMode.Ignore };
            rb.style.width = 70; rb.style.height = 8; rb.style.marginLeft = 6;
            rb.style.backgroundColor = new Color(Sepia.r, Sepia.g, Sepia.b, 0.2f);
            SetBorder(rb, Sepia);
            low.Add(rb);
            reloadFill = new VisualElement { pickingMode = PickingMode.Ignore };
            reloadFill.style.position = Position.Absolute; reloadFill.style.left = 0; reloadFill.style.top = 0; reloadFill.style.bottom = 0;
            reloadFill.style.backgroundColor = Brass;
            rb.Add(reloadFill);
        }

        /// <summary>
        /// La cartela del combate: la vida del kraken (0–1), el casco que le queda a la barca y lo cargado que está el
        /// cañón (0–1). «show» false la esconde.
        /// </summary>
        public void SetKraken(bool show, double hp, int hull, double loaded)
        {
            if (krakenPanel == null) return;
            krakenPanel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            help.style.display = show ? DisplayStyle.None : DisplayStyle.Flex;
            if (!show) { krakenShown = -1; return; }
            if (krakenShown < 0) krakenShown = (float)hp;
            krakenShown = Mathf.MoveTowards(krakenShown, (float)hp, Time.unscaledDeltaTime * 0.35f);
            krakenFill.style.width = Length.Percent((float)Clamp01(hp) * 100);
            krakenGhost.style.width = Length.Percent((float)Clamp01(krakenShown) * 100);
            for (int i = 0; i < hullRow.childCount; i++)
                hullRow[i].style.backgroundColor = i < hull ? new Color(0.55f, 0.36f, 0.2f) : new Color(0, 0, 0, 0);
            reloadFill.style.width = Length.Percent((float)Clamp01(loaded) * 100);
            cannonLabel.text = loaded >= 1 ? "Cañón · ¡listo! (Espacio / F)" : "Cañón · cargando";
        }

        void SetHelp(bool withSonar)
        {
            sonarHelp = withSonar;
            help.text = "WASD / flechas: navegar · Shift: ráfaga · Espacio: bucear / subir · E: coger, excavar, atracar · Tab o I: maletín · M: carta" + (withSonar ? " · Q: sonar" : "") + "\n" +
                        "Clic: ir allí (doble: con ráfaga) · J: bitácora · Z / X: girar la cámara · C: vista cenital · Rueda: zoom · Botón derecho: orbitar · U: ocultar la interfaz";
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
            zone.text = Zones.Name(e.Zones.Current == "" ? Zones.At(b.X, b.Z) : e.Zones.Current);
            plate.text = Zones.Plate(b.X, b.Z);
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
                info.text = $"{where} · {Num(System.Math.Abs(b.V))} m/s";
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

            string p = g.CaseOpen || WinShown ? "" : g.Kraken.Engaged ? (g.Kraken.Targetable ? "Espacio o F · ¡Cañonazo!" : "Esquiva los aros rojos del agua")
                : g.InLair ? "Aquí no se bucea: es la guarida del kraken" : e.Prompt(d, b);
            prompt.text = p;
            prompt.style.display = string.IsNullOrEmpty(p) ? DisplayStyle.None : DisplayStyle.Flex;

            float now = Time.unscaledTime;
            for (int i = live.Count - 1; i >= 0; i--)
                if (now > live[i].until) { live[i].el.RemoveFromHierarchy(); live.RemoveAt(i); }
        }

        VisualElement vignette;
        static Texture2D vignetteTex;
        Label photoHint;

        /// <summary>
        /// Modo foto (index.html: body.photo): esconde el HUD y deja abajo el aviso de cómo se usa. La viñeta de peligro
        /// sigue, como el pase final del prototipo.
        /// </summary>
        public void SetPhoto(bool on)
        {
            if (root == null) return;
            if (photoHint == null)
            {
                photoHint = new Label("Modo foto · arrastra para girar · rueda para el zoom · P o Escape para salir") { pickingMode = PickingMode.Ignore };
                photoHint.style.position = Position.Absolute; photoHint.style.bottom = 20; photoHint.style.left = Length.Percent(50);
                photoHint.style.translate = new Translate(Length.Percent(-50), 0);
                photoHint.style.backgroundColor = new Color(0.08f, 0.1f, 0.12f, 0.72f); photoHint.style.color = Ink;
                photoHint.style.fontSize = 15;
                photoHint.style.paddingLeft = photoHint.style.paddingRight = 18; photoHint.style.paddingTop = photoHint.style.paddingBottom = 8;
                SetRadius(photoHint, 999);
                root.Add(photoHint);
            }
            foreach (var child in root.Children())
                if (child != vignette && child != photoHint) child.visible = !on;
            photoHint.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>U: esconde toda la interfaz (también el aviso del modo foto) para ver solo el diorama.</summary>
        public void SetHidden(bool on)
        {
            if (root != null) root.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Transparente en el centro y opaca en los bordes.</summary>
        static Texture2D VignetteTexture()
        {
            if (vignetteTex != null) return vignetteTex;
            const int n = 128;
            vignetteTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Viñeta" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1;
                    float d = Mathf.Sqrt(u * u + v * v) / 1.4142f;
                    float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 1f, d));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            vignetteTex.SetPixels32(px);
            vignetteTex.Apply();
            return vignetteTex;
        }

        /// <summary>Cuánto rojo en los bordes: 0 nada, 1 la serpiente encima (o el aire acabándose).</summary>
        public void SetDanger(double danger)
        {
            if (vignette == null) return;
            float a = Mathf.Clamp01((float)danger) * 0.85f;
            vignette.style.display = a > 0.01f ? DisplayStyle.Flex : DisplayStyle.None;
            vignette.style.unityBackgroundImageTintColor = new Color(0.75f, 0.05f, 0.03f, a);
        }

        /// <summary>La etiqueta de la Lonja sobre un punto de la escena (o null para esconderla).</summary>
        public void SetPortTag(Vector3? world, UnityEngine.Camera cam, string text)
        {
            if (portTag == null) return;
            bool show = world != null && cam != null && root.panel != null;
            portTag.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world.Value, cam);
            portTag.style.left = p.x; portTag.style.top = p.y; portTag.text = text;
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
