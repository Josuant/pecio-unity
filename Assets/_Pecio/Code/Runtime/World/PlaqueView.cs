// Pecio — la placa de latón del zócalo (main.js: plaque, drawPlaque). Un rótulo de 12 × 1,5 m en la cara del zócalo
// que mira a la cámara, con el nombre de la zona en mayúsculas y debajo la profundidad y las coordenadas. Se dibuja
// con UI Toolkit en una textura de 1024 × 128 (como el canvas del prototipo) y solo cambia al cambiar de zona.
using Pecio.World.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.World
{
    public sealed class PlaqueView : MonoBehaviour
    {
        [Tooltip("Un PanelSettings del juego: se copia para dibujar en la textura de la placa.")]
        [SerializeField] PanelSettings basePanel;
        [Tooltip("Latón (Lit, metálico 0,6): la textura de la placa va de color base.")]
        [SerializeField] Material material;

        public const int TexW = 1024, TexH = 128;
        public const float Width = 12, Height = 1.5f;
        /// <summary>Distancia del centro del bloque a la placa (la cara del zócalo está a 17,7).</summary>
        public const double Offset = Geography.Half + 0.71;

        static readonly Color Ink = Hex("#3a2a10"), Edge = Hex("#6b4f22"), Rivet = Hex("#8a6a2a");

        RenderTexture rt;
        Label title, sub;
        Transform quad;
        string shownZone;

        void Awake()
        {
            rt = new RenderTexture(TexW, TexH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Placa", anisoLevel = 8 };
            rt.Create();

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Placa de latón";
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            var m = material != null ? new Material(material) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", rt);
            m.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(Width, Height, 1);
            quad = go.transform;

            if (basePanel == null) return;
            var panel = Instantiate(basePanel);
            panel.name = "Panel de la placa";
            panel.targetTexture = rt;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = 1;
            panel.clearColor = true;
            panel.colorClearValue = Hex("#c9a35a");
            panel.sortingOrder = -100;
            // fuera de la pantalla: que no se trague los clics
            panel.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
            var docGo = new GameObject("Dibujo de la placa");
            docGo.transform.SetParent(transform, false);
            var doc = docGo.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            Build(doc.rootVisualElement);
        }

        void Build(VisualElement root)
        {
            root.pickingMode = PickingMode.Ignore;
            root.style.width = TexW; root.style.height = TexH;
            root.style.backgroundImage = Gradient();
            root.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);

            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.style.position = Position.Absolute;
            frame.style.left = frame.style.top = frame.style.right = frame.style.bottom = 8;
            frame.style.borderTopWidth = frame.style.borderBottomWidth = frame.style.borderLeftWidth = frame.style.borderRightWidth = 4;
            frame.style.borderTopColor = frame.style.borderBottomColor = frame.style.borderLeftColor = frame.style.borderRightColor = Edge;
            root.Add(frame);

            foreach (float x in new[] { 34f, TexW - 34f })
            {
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.style.position = Position.Absolute;
                dot.style.left = x - 9; dot.style.top = TexH / 2f - 9;
                dot.style.width = dot.style.height = 18;
                dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 9;
                dot.style.backgroundColor = Rivet;
                root.Add(dot);
            }

            // Marcellus no está: Georgia del sistema si la hay, como el respaldo del prototipo
            var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 52);
            title = Line(root, 52, 18);
            if (serif != null) title.style.unityFontDefinition = FontDefinition.FromFont(serif);
            sub = Line(root, 26, 74);
        }

        static Label Line(VisualElement root, int size, float top)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.position = Position.Absolute;
            l.style.left = 0; l.style.right = 0; l.style.top = top;
            l.style.fontSize = size;
            l.style.color = Ink;
            l.style.unityTextAlign = TextAnchor.UpperCenter;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            root.Add(l);
            return l;
        }

        /// <summary>El degradado vertical del latón (#e6c886 arriba, #c9a35a en medio, #9d7a3a abajo).</summary>
        static Texture2D Gradient()
        {
            var t = new Texture2D(1, TexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Latón" };
            Color a = Hex("#e6c886"), b = Hex("#c9a35a"), c = Hex("#9d7a3a");
            for (int y = 0; y < TexH; y++)
            {
                float k = 1 - (y + 0.5f) / TexH; // la fila 0 de la textura es la de abajo
                t.SetPixel(0, y, k < 0.5f ? Color.Lerp(a, b, k * 2) : Color.Lerp(b, c, k * 2 - 1));
            }
            t.Apply();
            return t;
        }

        /// <summary>
        /// Cada fotograma: la placa se pone en la cara del zócalo que mira a la cámara (az: el giro de CameraSim) y, si
        /// la barca cambió de zona, se vuelve a escribir con el nombre y la línea de profundidad y coordenadas.
        /// </summary>
        public void Tick(double cenX, double cenZ, double baseY, double az, string zone, double boatX, double boatZ)
        {
            if (quad == null) return;
            double fx = System.Math.Sin(az), fz = System.Math.Cos(az);
            double ox = 0, oz = 0;
            if (System.Math.Abs(fx) > System.Math.Abs(fz)) ox = System.Math.Sign(fx); else oz = System.Math.Sign(fz);
            quad.position = ProtoSpace.ToUnity(cenX + ox * Offset, baseY - 0.9, cenZ + oz * Offset);
            var outward = ProtoSpace.ToUnity(ox, 0, oz);
            quad.rotation = Quaternion.LookRotation(-outward, Vector3.up); // la cara del Quad mira a −z local

            if (title == null || zone == shownZone) return;
            shownZone = zone;
            title.text = Zones.Name(zone).ToUpperInvariant();
            sub.text = Zones.Plate(boatX, boatZ);
        }

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString(h, out var c);
            return c;
        }
    }
}
