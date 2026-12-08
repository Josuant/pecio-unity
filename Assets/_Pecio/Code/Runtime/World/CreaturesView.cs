// Pecio — los animales en pantalla (models.js: Serpent, Fishes, Birds, buildKoi) con piezas provisionales: la
// serpiente de bolas con su cabeza, mandíbula, ojos y dientes; dos koi; los bancos de peces y las gaviotas.
// Lee las simulaciones de World.Logic (Expedition las avanza) y esconde lo que queda fuera del bloque del diorama.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class CreaturesView : MonoBehaviour
    {
        [Tooltip("Iluminado y blanco: cada pieza se tiñe con _BaseColor.")]
        [SerializeField] Material material;
        [Tooltip("Los koi de Meshy (Art/Models/Creatures/Koi…): si los hay, sustituyen a los dos de piezas.")]
        [SerializeField] GameObject[] koiModels;

        Transform[] segments;
        Transform head, jaw;
        Renderer[] eyes;
        Transform[] koi;
        Transform[] fish;
        Transform[] birds;
        Transform[,] wings;

        void Awake()
        {
            BuildSerpent();
            koi = new Transform[Koi.Count];
            for (int i = 0; i < Koi.Count; i++) koi[i] = BuildKoi(i);
            BuildFish();
            BuildBirds();
        }

        // ---------------------------------------------------------------- montaje

        void BuildSerpent()
        {
            var root = Group("Serpiente de La Garganta", transform);
            segments = new Transform[SerpentSim.Segments];
            for (int i = 0; i < segments.Length; i++)
            {
                float t = i / (float)segments.Length;
                // setHSL(0.48, 0.25, 0.12 + 0.06 sin(1,3 i) + 0.05 t)
                var c = Color.HSVToRGB(0.48f, 0.4f, Mathf.Clamp01(0.15f + 0.08f * Mathf.Sin(i * 1.3f) + t * 0.07f));
                segments[i] = ProtoMeshes.Part(PrimitiveType.Sphere, $"Segmento {i}", root, material, c);
            }
            head = Group("Cabeza", root);
            var dark = ProtoMeshes.Hex("#16292b");
            var skull = ProtoMeshes.Part(PrimitiveType.Sphere, "Cráneo", head, material, dark);
            skull.localScale = new Vector3(1.15f * 1.5f, 1.15f * 0.8f, 1.15f * 1.1f) * 2;
            jaw = Group("Mandíbula", head);
            jaw.localPosition = ProtoSpace.Local(0.3f, -0.55f, 0);
            var jm = ProtoMeshes.Part(PrimitiveType.Sphere, "Quijada", jaw, material, dark);
            jm.localScale = new Vector3(1.15f * 1.5f * 0.9f, 1.15f * 0.8f * 0.6f, 1.15f * 1.1f * 0.9f) * 2;
            eyes = new Renderer[2];
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? -1 : 1;
                var e = ProtoMeshes.Part(PrimitiveType.Sphere, "Ojo", head, material, ProtoMeshes.Hex("#ffe08a"));
                e.localPosition = ProtoSpace.Local(0.95f, 0.35f, s * 0.62f); e.localScale = Vector3.one * 0.34f;
                eyes[k] = e.GetComponent<Renderer>();
            }
            var bone = ProtoMeshes.Hex("#efe9da");
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 7f - 0.5f) * 1.6f;
                var tooth = ProtoMeshes.Part(PrimitiveType.Capsule, "Diente", head, material, bone);
                tooth.localPosition = ProtoSpace.Local(1.15f + Mathf.Cos(a) * 0.4f - 0.4f, -0.15f, Mathf.Sin(a) * 0.7f);
                tooth.localScale = new Vector3(0.1f, 0.16f, 0.1f);
            }
        }

        Transform BuildKoi(int i)
        {
            var root = Group($"Koi {i + 1}", transform);
            var model = koiModels != null && koiModels.Length > 0 ? koiModels[i % koiModels.Length] : null;
            if (model != null)
            {
                // de Meshy: mira a −Z y se gira para mirar a +X como el de piezas; del morro a la cola, 9,5 m
                var m = Instantiate(model, root, false);
                var spin = Quaternion.Euler(0, -90 + WorldDressing.ModelYawFix(model.name), 0);
                m.transform.localRotation = spin * model.transform.localRotation;
                var rs = m.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float k = 9.5f / Mathf.Max(b.size.x, b.size.z);
                m.transform.localScale = model.transform.localScale * k;
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                m.transform.localPosition = -root.InverseTransformPoint(b.center); // centrado en el koi
                foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                return root;
            }
            var white = ProtoMeshes.Hex("#f3eee6");
            var body = ProtoMeshes.Part(PrimitiveType.Sphere, "Cuerpo", root, material, white);
            body.localScale = new Vector3(7.9f, 1.48f * 0.72f, 1.48f);
            // las manchas del dibujo del prototipo, como bultos de color sobre el lomo
            var spots = i == 0 ? new[] { "#e2471f", "#ef6a2a", "#1c1c1c" } : new[] { "#ef6a2a", "#1c1c1c", "#e2471f" };
            for (int k = 0; k < spots.Length; k++)
            {
                var sp = ProtoMeshes.Part(PrimitiveType.Sphere, "Mancha", root, material, ProtoMeshes.Hex(spots[k]));
                sp.localPosition = ProtoSpace.Local(1.8f - k * 1.9f, 0.18f, (k % 2 == 0 ? 0.15f : -0.2f));
                sp.localScale = new Vector3(1.6f, 0.8f, 1.25f);
            }
            var fin = ProtoMeshes.Hex("#f6e6da");
            var tail = ProtoMeshes.Part(PrimitiveType.Cube, "Cola", root, material, fin);
            tail.localPosition = ProtoSpace.Local(-4.7f, 0.02f, 0); tail.localScale = new Vector3(1.6f, 0.05f, 2.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                var f = ProtoMeshes.Part(PrimitiveType.Cube, "Aleta", root, material, fin);
                f.localPosition = ProtoSpace.Local(1.1f, -0.22f, s * 1.1f); f.localScale = new Vector3(0.9f, 0.04f, 1.2f);
                var e = ProtoMeshes.Part(PrimitiveType.Sphere, "Ojo", root, material, ProtoMeshes.Hex("#111111"));
                e.localPosition = ProtoSpace.Local(3.45f, 0.12f, s * 0.33f); e.localScale = Vector3.one * 0.18f;
            }
            var dorsal = ProtoMeshes.Part(PrimitiveType.Cube, "Dorsal", root, material, fin);
            dorsal.localPosition = ProtoSpace.Local(-0.5f, 0.65f, 0); dorsal.localScale = new Vector3(2.8f, 0.5f, 0.04f);
            return root;
        }

        void BuildFish()
        {
            var root = Group("Bancos de peces", transform);
            int n = FishSchools.PerSchool * FishSchools.Anchors.Length;
            fish = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var basis = ProtoMeshes.Hex(FishSchools.Anchors[FishSchools.SchoolOf(i)].Color);
                Color.RGBToHSV(basis, out float h, out float s, out float v);
                // la variación de cada pez sale de la simulación, igual que en el prototipo (offsetHSL)
                var f = Group($"Pez {i}", root);
                fish[i] = f;
                var body = ProtoMeshes.Part(PrimitiveType.Capsule, "Cuerpo", f, material, Color.white);
                body.localRotation = Quaternion.AngleAxis(90, Vector3.forward);
                body.localScale = new Vector3(0.12f, 0.16f, 0.12f);
                var tail = ProtoMeshes.Part(PrimitiveType.Cube, "Cola", f, material, Color.white);
                tail.localPosition = ProtoSpace.Local(-0.2f, 0, 0); tail.localScale = new Vector3(0.06f, 0.1f, 0.03f);
                f.gameObject.SetActive(false);
                fishBase ??= new Color[n];
                fishBase[i] = Color.HSVToRGB(h, s, v);
            }
        }

        Color[] fishBase;
        bool fishTinted;

        void TintFish(FishSchools sim)
        {
            for (int i = 0; i < fish.Length; i++)
            {
                Color.RGBToHSV(fishBase[i], out float h, out float s, out float v);
                var c = Color.HSVToRGB(Mathf.Repeat(h + (float)sim.HueShift[i], 1), s, Mathf.Clamp01(v + (float)sim.LightShift[i]));
                foreach (var r in fish[i].GetComponentsInChildren<Renderer>(true)) ProtoMeshes.Tint(r, c);
            }
            fishTinted = true;
        }

        void BuildBirds()
        {
            var root = Group("Gaviotas", transform);
            birds = new Transform[Birds.Count];
            wings = new Transform[Birds.Count, 2];
            var white = ProtoMeshes.Hex("#f6f3ee");
            var tip = ProtoMeshes.Hex("#2d2d2d");
            for (int i = 0; i < Birds.Count; i++)
            {
                var g = Group($"Gaviota {i + 1}", root);
                var body = ProtoMeshes.Part(PrimitiveType.Capsule, "Cuerpo", g, material, white);
                body.localRotation = Quaternion.AngleAxis(90, Vector3.forward);
                body.localScale = new Vector3(0.12f, 0.17f, 0.12f);
                for (int k = 0; k < 2; k++)
                {
                    int s = k == 0 ? -1 : 1;
                    var w = Group("Ala", g);
                    var plane = ProtoMeshes.Part(PrimitiveType.Cube, "Pluma", w, material, white);
                    plane.localPosition = ProtoSpace.Local(0, 0, s * 0.25f); plane.localScale = new Vector3(0.16f, 0.01f, 0.5f);
                    var end = ProtoMeshes.Part(PrimitiveType.Cube, "Punta", w, material, tip);
                    end.localPosition = ProtoSpace.Local(0, 0.002f, s * 0.46f); end.localScale = new Vector3(0.1f, 0.012f, 0.12f);
                    wings[i, k] = w;
                }
                birds[i] = g;
            }
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ---------------------------------------------------------------- cada fotograma

        /// <summary>Coloca a todos. cenX, cenZ: centro del bloque del diorama; night: 0 de día, 1 de noche (los ojos brillan).</summary>
        public void Tick(SerpentSim serpent, FishSchools school, Birds gulls, double t, double cenX, double cenZ, double night)
        {
            if (segments == null) return;

            for (int i = 0; i < segments.Length; i++)
            {
                var (x, y, z, r) = serpent.Segment(i);
                bool on = Inside(x, z, cenX, cenZ, r);
                Show(segments[i], on);
                if (!on) continue;
                segments[i].localPosition = ProtoSpace.ToUnity(x, y, z);
                segments[i].localScale = new Vector3((float)r, (float)(r * 0.85), (float)r) * 2;
            }
            var hp = serpent.Head;
            bool headOn = Inside(hp.X, hp.Z, cenX, cenZ, 1.5);
            Show(head, headOn);
            if (headOn)
            {
                head.localPosition = ProtoSpace.ToUnity(hp.X, hp.Y, hp.Z);
                head.localRotation = ProtoSpace.Euler(0, hp.Yaw, hp.Roll);
                jaw.localRotation = ProtoSpace.Euler(0, 0, serpent.Jaw);
                var glow = Color.Lerp(ProtoMeshes.Hex("#ffe08a"), ProtoMeshes.Hex("#ffcf4a") * 2.2f, (float)night);
                foreach (var e in eyes) ProtoMeshes.Tint(e, glow);
            }

            for (int i = 0; i < koi.Length; i++)
            {
                var p = Koi.Pose(i, t);
                bool on = Inside(p.X, p.Z, cenX, cenZ, 3);
                Show(koi[i], on);
                if (!on) continue;
                koi[i].localPosition = ProtoSpace.ToUnity(p.X, p.Y, p.Z);
                koi[i].localRotation = ProtoSpace.Euler(0, p.Yaw, 0);
            }

            if (!fishTinted) TintFish(school);
            for (int i = 0; i < fish.Length; i++)
            {
                var p = school.Fish[i];
                bool on = Inside(p.X, p.Z, cenX, cenZ, 0.3);
                Show(fish[i], on);
                if (!on) continue;
                fish[i].localPosition = ProtoSpace.ToUnity(p.X, p.Y, p.Z);
                fish[i].localRotation = ProtoSpace.Euler(0, p.Yaw, p.Roll);
            }

            for (int i = 0; i < birds.Length; i++)
            {
                var p = gulls.Bird[i];
                bool on = Inside(p.X, p.Z, cenX, cenZ, 0.5);
                Show(birds[i], on);
                if (!on) continue;
                birds[i].localPosition = ProtoSpace.ToUnity(p.X, p.Y, p.Z);
                birds[i].localRotation = ProtoSpace.Euler(p.Pitch, p.Yaw, 0);
                for (int k = 0; k < 2; k++)
                {
                    int s = k == 0 ? -1 : 1;
                    wings[i, k].localRotation = ProtoSpace.Euler(-s * gulls.Flap[i], 0, 0);
                }
            }
        }

        /// <summary>Dentro del bloque del diorama (con un margen para lo que es grande).</summary>
        static bool Inside(double x, double z, double cenX, double cenZ, double size) =>
            System.Math.Abs(x - cenX) < Geography.Half - size && System.Math.Abs(z - cenZ) < Geography.Half - size;

        static void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
