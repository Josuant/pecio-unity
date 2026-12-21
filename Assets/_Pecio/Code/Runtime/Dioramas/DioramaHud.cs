// Pecio — el HUD de los dioramas (UI Toolkit, por código): qué pasa en la ciudad, un aviso que cambia con la situación,
// la ayuda y el cartel del final.
using Pecio.Dioramas.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pecio.Dioramas
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class DioramaHud : MonoBehaviour
    {
        static readonly Color Parch = new Color(0.94f, 0.89f, 0.76f, 0.96f), Teal = new Color(0.04f, 0.17f, 0.2f), Rust = new Color(0.71f, 0.33f, 0.24f), Sepia = new Color(0.29f, 0.23f, 0.13f);

        public event System.Action Restart;
        VisualElement root, card;
        Label fires, houses, sewer, bloom, green, hint, title, text;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;

            var top = Paper(root);
            top.style.position = Position.Absolute; top.style.left = 28; top.style.top = 24;
            var name = Text(top, 24, Sepia); name.text = "Cuatro mundos"; name.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic;
            fires = Text(top, 20, Rust);
            houses = Text(top, 20, Teal);
            sewer = Text(top, 20, Teal);
            bloom = Text(top, 20, new Color(0.25f, 0.42f, 0.16f));

            green = Text(top, 20, new Color(0.13f, 0.4f, 0.24f));

            var row = Row(root, 40);
            hint = Text(row, 24, new Color(0.98f, 0.95f, 0.88f));
            hint.style.backgroundColor = new Color(0.05f, 0.12f, 0.15f, 0.78f);
            hint.style.paddingLeft = hint.style.paddingRight = 24; hint.style.paddingTop = hint.style.paddingBottom = 10;
            Round(hint, 20);

            var help = Text(root, 17, new Color(0.2f, 0.15f, 0.1f, 0.85f));
            help.style.position = Position.Absolute; help.style.right = 28; help.style.top = 24;
            help.style.unityTextAlign = TextAnchor.UpperRight;
            help.text = "Arrastra un diorama para moverlo\nBotón derecho: girar la vista · Rueda: acercar\nR: empezar de nuevo · U: ocultar la interfaz";

            var center = Row(root, 0);
            center.style.top = 0; center.style.justifyContent = Justify.Center;
            card = Paper(center);
            card.style.alignItems = Align.Center;
            card.style.paddingLeft = card.style.paddingRight = 48; card.style.paddingTop = card.style.paddingBottom = 26;
            title = Text(card, 38, Teal); title.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic;
            text = Text(card, 22, Sepia); text.style.unityTextAlign = TextAnchor.MiddleCenter; text.style.marginTop = 8;
            var again = new Button(() => Restart?.Invoke()) { text = "Otra vez" };
            again.style.marginTop = 18; again.style.fontSize = 22;
            again.style.color = Parch; again.style.backgroundColor = Teal;
            again.style.paddingLeft = again.style.paddingRight = 26; again.style.paddingTop = again.style.paddingBottom = 9;
            card.Add(again);
            card.style.display = DisplayStyle.None;
        }

        public void Hide(bool on) => root.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;

        /// <summary>¿Hay algo del HUD que se pueda pulsar bajo ese punto de la pantalla (píxeles, desde abajo)?</summary>
        public bool Over(Vector2 screen)
        {
            if (root?.panel == null || root.style.display == DisplayStyle.None) return false;
            screen.y = Screen.height - screen.y;
            return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, screen)) != null;
        }

        public void Show(CityFire city, Oasis oasis, bool sea, bool desert, bool everSea, Diorama jungle, bool vines, bool salted, bool sown, bool end)
        {
            int burning = city.Burning, flooding = city.Flooding, standing = city.Standing, all = city.Buildings.Count;
            fires.text = burning > 0 ? $"Casas en llamas: {burning}" : "Sin incendios";
            houses.text = $"Casas en pie: {standing} de {all}";
            float full = (float)city.Box.Cave.Full;
            sewer.text = full > 0.98f ? "Alcantarillas: llenas" : $"Alcantarillas: {Mathf.FloorToInt(full * 100)} %";
            bloom.text = oasis.Flowered ? "El oasis ha florecido" : $"Oasis: {Mathf.FloorToInt((float)(oasis.Bloom / Oasis.Goal) * 100)} %";
            int wild = Flora.Burning(jungle);
            green.text = wild > 0 ? "¡La selva arde!" : $"Selva: {Mathf.RoundToInt((float)Flora.Cover(jungle) * 100)} %";
            hint.text = end ? ""
                : wild > 0 ? "¡La selva arde! Un poco de agua la apaga"
                : salted ? "El mar ahoga la selva: sepárala"
                : vines && burning > 0 ? "Cuidado: por las lianas el fuego puede pasar a la selva"
                : flooding > 0 && sea && desert ? "El desierto bebe, pero el mar no para de entrar: sepáralo a tiempo"
                : flooding > 0 && sea ? "¡La ciudad se inunda! Separa el mar o arrima el desierto"
                : flooding > 0 && desert ? "El desierto se está bebiendo la inundación"
                : flooding > 0 && full > 0.98f ? "Las alcantarillas ya no tragan: arrima el desierto para vaciarlas"
                : flooding > 0 ? "La ciudad sigue inundada: arrima el desierto para que se beba el agua"
                : burning > 0 && sea ? "El agua entra. Vigila el barrio bajo"
                : burning > 0 && everSea ? "Aún quedan llamas: vuelve a unir el mar"
                : burning > 0 ? "La ciudad arde. Arrastra el mar hasta uno de sus lados"
                : oasis.Flowered ? ""
                : desert && full > 0.05f ? "El agua corre bajo tierra: el oasis bebe de la caverna"
                : sown ? "La selva avanza por la arena mojada: el oasis pide menos agua"
                : vines ? "Las lianas trepan y curan las casas, pero atascan las alcantarillas"
                : oasis.Bloom > 0.03 ? "El desierto despierta: dale más agua"
                : sea ? "¡Apagado! El desierto tiene sed: arrímalo antes de que se inunde la ciudad"
                : "¡Apagado! Ahora el desierto tiene sed: llévale agua";
            hint.style.display = hint.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            card.style.display = end ? DisplayStyle.Flex : DisplayStyle.None;
            if (!end) return;
            title.text = standing == all ? "¡Ni una casa perdida!" : standing > 0 ? "Cuatro mundos en paz" : "No queda nada en pie";
            text.text = standing == all ? $"Las {all} casas siguen en pie y el desierto es un vergel." : standing > 0 ? $"El desierto ha florecido y siguen en pie {standing} de {all} casas.\nPrueba por otro lado, o separa antes." : "Prueba a llevar el mar un poco antes.";
        }

        static VisualElement Row(VisualElement parent, float bottom)
        {
            var r = new VisualElement { pickingMode = PickingMode.Ignore };
            r.style.position = Position.Absolute; r.style.left = 0; r.style.right = 0; r.style.bottom = bottom; r.style.alignItems = Align.Center;
            parent.Add(r);
            return r;
        }

        static VisualElement Paper(VisualElement parent)
        {
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            var s = p.style;
            s.backgroundColor = Parch;
            s.paddingLeft = s.paddingRight = 20; s.paddingTop = s.paddingBottom = 10;
            s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 3;
            s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = Teal;
            Round(p, 4);
            parent.Add(p);
            return p;
        }

        static Label Text(VisualElement parent, int size, Color c)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size; l.style.color = c;
            parent.Add(l);
            return l;
        }

        static void Round(VisualElement e, float r) =>
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
    }
}
