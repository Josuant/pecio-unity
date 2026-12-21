// Pecio — el prototipo de los dioramas que se unen: la mesa con el mar, la ciudad en llamas, el desierto y la selva. Lee el ratón, mueve la
// simulación (DioramaTable, CityFire, Oasis, Flora, Floater) y le pasa el resultado a las vistas. El jugador son las manos del
// coleccionista: coge una caja, la arrima a otra y lo de una pasa a la otra.
using System.Collections.Generic;
using Pecio.Camera;
using Pecio.Dioramas.Logic;
using UnityEngine;

namespace Pecio.Dioramas
{
    public sealed class DioramaGame : MonoBehaviour
    {
        [SerializeField] UnityEngine.Camera cam;
        [SerializeField] DioramaHud hud;
        [SerializeField] Material solid, water, waterSide, flame, glass, walnut, brass, particle, under;
        [Tooltip("Los árboles, las ruinas y la barca que ya hay en Art/Models.")]
        [SerializeField] GameObject[] models;

        /// <summary>Lo que se puede coger de una caja: hasta los tejados, sin el aire de arriba, para no tapar a las de detrás.</summary>
        const float Tall = BoxView.Zero + 3.5f;

        static readonly int TimeId = Shader.PropertyToID("_PecioTime");

        public DioramaTable Table { get; private set; }
        public CityFire City { get; private set; }
        public Diorama Sea { get; private set; }
        public Diorama Desert { get; private set; }
        public Diorama Jungle { get; private set; }
        public Oasis Oasis { get; private set; }
        public Flora Flora { get; private set; }
        public Floater Boat { get; private set; }

        readonly Dictionary<Diorama, BoxView> views = new Dictionary<Diorama, BoxView>();
        CityView cityView;
        DesertView desertView;
        SeaView seaLife;
        JungleView jungleView;
        readonly List<FloraView> flora = new List<FloraView>();
        Puffs puffs;
        Transform world, boat;
        float time, yaw = 24, yawTo = 24, zoom = 1, zoomTo = 1, size = 20, pitch = 35;
        Vector3 focus;
        Vector2 grabOffset, orbitFrom;
        float orbitYaw;
        bool hidden, everJoined, framed;

        void Start()
        {
            hud.Restart += Begin;
            Begin();
        }

        /// <summary>Empieza de nuevo: la mesa con las cuatro cajas separadas y el fuego recién prendido.</summary>
        public void Begin()
        {
            if (world != null) { if (Application.isPlaying) Destroy(world.gameObject); else DestroyImmediate(world.gameObject); }
            world = new GameObject("Mesa").transform;
            world.SetParent(transform, false);
            // los sombreadores del mundo de la barca recortan a su vitrina: aquí no hay ninguna
            foreach (var clip in new[] { "_PecioClip", "_PecioClip2", "_PecioFocus" }) Shader.SetGlobalVector(clip, Vector4.zero);
            Shader.SetGlobalFloat("_PecioBright", 1);
            time = 0; everJoined = false; framed = false;

            var houses = Worlds.Houses();
            Table = new DioramaTable();
            Table.Boxes.Add(Sea = Worlds.Sea(Worlds.Start[0, 0], Worlds.Start[0, 1]));
            var city = Worlds.City(Worlds.Start[1, 0], Worlds.Start[1, 1], houses);
            Table.Boxes.Add(city);
            Table.Boxes.Add(Desert = Worlds.Desert(Worlds.Start[2, 0], Worlds.Start[2, 1]));
            Table.Boxes.Add(Jungle = Worlds.Jungle(Worlds.Start[3, 0], Worlds.Start[3, 1]));
            City = new CityFire(city, houses);
            Flora = new Flora(Table.Boxes, City);
            Oasis = new Oasis(Desert);
            Boat = new Floater(Sea, 3.2, -3.4, 0.6);

            puffs = new GameObject("Partículas").AddComponent<Puffs>();
            puffs.transform.SetParent(world, false);
            puffs.Build(particle);

            views.Clear();
            var seaView = View(Sea);
            seaView.Build(Sea, false, SeaPaint, SeaEarth, Cutaway.Sea, solid, water, waterSide, glass, walnut, brass);
            var cityBox = View(city);
            cityBox.Build(city, true, CityView.Paint, CityView.Earth, Cutaway.City, solid, water, waterSide, glass, walnut, brass);
            cityBox.Dig(Cutaway.CityWater, under, solid);
            cityView = cityBox.gameObject.AddComponent<CityView>();
            cityView.Build(City, solid, flame, puffs, models);
            var desertBox = View(Desert);
            desertBox.Build(Desert, false, DesertView.Paint, DesertView.Earth, Cutaway.Desert, solid, water, waterSide, glass, walnut, brass);
            desertBox.Dig(Cutaway.DesertWater, under, solid);
            desertView = desertBox.gameObject.AddComponent<DesertView>();
            desertView.Build(Oasis, desertBox, solid, puffs, models);
            var jungleBox = View(Jungle);
            jungleBox.Build(Jungle, false, JungleView.Paint, JungleView.Earth, Cutaway.Jungle, solid, water, waterSide, glass, walnut, brass);
            jungleBox.Dig(Cutaway.JungleWater, under, solid);
            jungleView = jungleBox.gameObject.AddComponent<JungleView>();
            jungleView.Build(Jungle, jungleBox, solid, models);
            flora.Clear();
            void Green(BoxView v, float thick, float leaf, List<Building> climb)
            {
                var f = v.gameObject.AddComponent<FloraView>();
                f.Build(v.Box, solid, flame, puffs, thick, leaf, climb, false);
                flora.Add(f);
            }
            Green(jungleBox, 1, 0.42f, null); Green(cityBox, 0.55f, 0.3f, houses); Green(desertBox, 0.7f, 0.4f, null); Green(seaView, 0.8f, 0.34f, null);
            seaLife = seaView.gameObject.AddComponent<SeaView>();
            seaLife.Build(solid, models);
            boat = CityView.Plant(models, "FishingSailboat", world, Vector3.zero, 2.5f, 0);

            Table.Joined += OnJoined;
            City.Ignite(1); City.Ignite(2);
            Tick(0);
        }

        BoxView View(Diorama d)
        {
            var go = new GameObject(d.Name);
            go.transform.SetParent(world, false);
            return views[d] = go.AddComponent<BoxView>();
        }

        static Color SeaPaint(float x, float z, float y)
        {
            float n = Mathf.PerlinNoise(x * 1.3f + 40, z * 1.3f + 40);
            var sand = Color.Lerp(MeshKit.Hex("#e8cf98"), MeshKit.Hex("#d3b27a"), n);
            sand = Color.Lerp(sand, Color.Lerp(MeshKit.Hex("#a9a07e"), MeshKit.Hex("#8b8a72"), n), Mathf.InverseLerp(1.2f, -3.5f, y) * 0.7f); // lo hondo
            float green = Mathf.InverseLerp((float)Worlds.SeaLevel + 0.18f, (float)Worlds.SeaLevel + 0.36f, y + (n - 0.5f) * 0.3f);
            return Color.Lerp(sand, Color.Lerp(MeshKit.Hex("#6fa04c"), MeshKit.Hex("#8fb858"), n), green);
        }

        static Color SeaEarth(float t) => t < 0.3f ? MeshKit.Hex("#d6b981") : t < 0.65f ? MeshKit.Hex("#b08a5c") : MeshKit.Hex("#7b5a40");

        void OnJoined(Diorama a, Diorama b)
        {
            everJoined |= a == Sea || b == Sea;
            int side = System.Array.IndexOf(a.Link, b);
            views[a].Flash(side); views[b].Flash((side + 2) % 4);
            if (a.Volume + b.Volume < 5) return; // nada que salpicar
            // el golpe de agua a lo largo de la unión
            var dir = side == 0 ? Vector3.right : Vector3.forward;
            var along = side == 0 ? Vector3.forward : Vector3.right;
            var mid = new Vector3((float)a.X, BoxView.Zero + 2, (float)a.Z) + dir * (float)Diorama.Half;
            float to = a.Volume > b.Volume ? 1 : -1;
            for (int k = 0; k < 70; k++) puffs.Drop(mid + along * Random.Range(-7.8f, 7.8f), dir * to * Random.Range(0.5f, 2.5f) + Vector3.up * Random.Range(1.5f, 4.5f));
        }

        // ---------------------------------------------------------------------------------------------------- jugar

        void Update()
        {
            Mouse();
            if (Input.GetKeyDown(KeyCode.R)) { Begin(); return; }
            if (Input.GetKeyDown(KeyCode.U)) { hidden = !hidden; hud.Hide(hidden); }
            Tick(Mathf.Min(Time.deltaTime, 0.05f));
            hud.Show(City, Oasis, Linked(City.Box, Sea), Linked(City.Box, Desert), everJoined, Jungle, Linked(Jungle, City.Box), Linked(Jungle, Sea), Linked(Jungle, Desert), Done);
        }

        static bool Linked(Diorama a, Diorama b) => System.Array.IndexOf(a.Link, b) >= 0;

        /// <summary>Se acaba cuando la ciudad está a salvo y seca y el oasis ha florecido, o cuando no queda ciudad.</summary>
        bool Done => City.State == CityState.Ruined || City.State == CityState.Saved && City.Flooding == 0 && Oasis.Flowered && Flora.Burning(Jungle) == 0 || City.Standing == 0;

        void Mouse()
        {
            Vector2 m = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && (hidden || !hud.Over(m)) && Pick(m, out var box, out var at))
            {
                Table.Grab(box);
                grabOffset = new Vector2((float)box.TargetX - at.x, (float)box.TargetZ - at.y);
            }
            if (Table.Held != null)
            {
                if (OnTable(m, out var p)) Table.Drag(p.x + grabOffset.x, p.y + grabOffset.y);
                if (!Input.GetMouseButton(0)) Table.Release();
            }
            if (Input.GetMouseButtonDown(1)) { orbitFrom = m; orbitYaw = yawTo; }
            if (Input.GetMouseButton(1)) yawTo = orbitYaw + (m.x - orbitFrom.x) / Screen.width * 200;
            zoomTo = Mathf.Clamp(zoomTo * Mathf.Exp(-Input.mouseScrollDelta.y * 0.1f), 0.4f, 1.3f);
        }

        /// <summary>Dónde corta la mirada el plano a media altura de las cajas.</summary>
        bool OnTable(Vector2 screen, out Vector2 p)
        {
            var ray = cam.ScreenPointToRay(screen);
            bool hit = new Plane(Vector3.up, new Vector3(0, BoxView.Zero + 1, 0)).Raycast(ray, out float t);
            var at = ray.GetPoint(t);
            p = new Vector2(at.x, at.z);
            return hit;
        }

        bool Pick(Vector2 screen, out Diorama box, out Vector2 at)
        {
            box = null;
            float best = float.MaxValue;
            var ray = cam.ScreenPointToRay(screen);
            foreach (var b in Table.Boxes)
            {
                var bounds = new Bounds(new Vector3((float)b.X, Tall / 2, (float)b.Z), new Vector3((float)Diorama.Size, Tall, (float)Diorama.Size));
                if (bounds.IntersectRay(ray, out float d) && d < best) { best = d; box = b; }
            }
            OnTable(screen, out at);
            return box != null;
        }

        /// <summary>Un paso de todo. Público para que las capturas del editor lo puedan mover sin Play.</summary>
        public void Tick(float dt)
        {
            time += dt;
            Shader.SetGlobalFloat(TimeId, time);
            Table.Step(dt);
            City.Step(dt);
            Flora.Step(dt);
            Oasis.Step(dt);
            // la barca, a pasos cortos como el agua
            for (float t = dt; t > 1e-5f; t -= 1f / 60) Boat.Step(Mathf.Min(t, 1f / 60));
            foreach (var b in Table.Boxes) views[b].Refresh(dt, Table.Held == b && b.Link[0] == null && b.Link[1] == null && b.Link[2] == null && b.Link[3] == null);
            cityView.Refresh(dt, time);
            desertView.Refresh(dt);
            seaLife.Refresh(time);
            jungleView.Refresh(dt);
            foreach (var f in flora) f.Refresh(dt);
            if (!Application.isPlaying && dt > 0) puffs.StepByHand(dt);
            if (boat != null)
            {
                var box = views[Boat.Box].transform;
                boat.position = box.TransformPoint(new Vector3((float)Boat.X, (float)Boat.Y - 0.12f + Mathf.Sin(time * 1.7f) * 0.03f, (float)Boat.Z));
                boat.rotation = box.rotation * Quaternion.Euler(Mathf.Sin(time * 1.3f) * 2, (float)(Boat.Heading * Mathf.Rad2Deg), Boat.Aground ? 11 : Mathf.Sin(time * 1.1f) * 3);
            }
            Frame(dt);
        }

        /// <summary>La cámara encuadra todas las cajas; mientras se lleva una en la mano, se está quieta.</summary>
        void Frame(float dt)
        {
            yaw = Mathf.Lerp(yaw, yawTo, 1 - Mathf.Exp(-10 * dt));
            zoom = Mathf.Lerp(zoom, zoomTo, 1 - Mathf.Exp(-10 * dt));
            var rot = Quaternion.Euler(pitch, yaw, 0);
            if (Table.Held == null || !framed)
            {
                Vector2 min = Vector2.one * float.MaxValue, max = -min;
                var inv = Quaternion.Inverse(rot);
                foreach (var b in Table.Boxes)
                    for (int k = 0; k < 8; k++)
                    {
                        var c = inv * new Vector3((float)b.TargetX + ((k & 1) * 2 - 1) * 8.2f, (k & 4) > 0 ? BoxView.Zero + BoxView.GlassHeight : 0, (float)b.TargetZ + ((k & 2) - 1) * 8.2f);
                        min = Vector2.Min(min, c); max = Vector2.Max(max, c);
                    }
                float want = Mathf.Max((max.y - min.y) / 2, (max.x - min.x) / 2 / cam.aspect) * 1.1f;
                var center = rot * new Vector3((min.x + max.x) / 2, (min.y + max.y) / 2, 0);
                float f = framed ? 1 - Mathf.Exp(-2.2f * dt) : 1;
                size = Mathf.Lerp(size, want, f); focus = Vector3.Lerp(focus, center, f);
                framed = true;
            }
            cam.orthographicSize = size * zoom;
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * 80, rot);
        }
    }
}
