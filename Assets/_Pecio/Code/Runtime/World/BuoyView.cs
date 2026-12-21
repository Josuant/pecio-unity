// Pecio — las boyas: dos a los lados del muelle y la roja sobre el cofre de La Garganta, que solo aparece al unir
// la carta (world.js: buoyGeo, addBuoy, xBuoy; main.js: su vaivén en updateCreatures). Piezas provisionales.
using Pecio.World.Logic;
using UnityEngine;

namespace Pecio.World
{
    public sealed class BuoyView : MonoBehaviour
    {
        [Tooltip("Iluminado y blanco: cada pieza se tiñe con _BaseColor.")]
        [SerializeField] Material material;

        Transform[] buoys;
        (double X, double Z)[] spots;
        Transform chest;

        void Awake()
        {
            var port = Geography.PortBuoys;
            spots = new (double, double)[port.Length + 1];
            buoys = new Transform[spots.Length];
            for (int i = 0; i < port.Length; i++) { spots[i] = port[i]; buoys[i] = Build("Boya del puerto"); }
            spots[port.Length] = Geography.ChestBuoy;
            chest = buoys[port.Length] = Build("Boya roja del cofre");
            chest.gameObject.SetActive(false);
        }

        Transform Build(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var red = ProtoMeshes.Hex("#d9452f");
            // cilindro de Unity: alto 2, radio 0,5
            Shape(PrimitiveType.Cylinder, root, red, 0, 0.62f, 0.5f);                      // cuerpo (r 0,28–0,34, alto 0,5)
            Shape(PrimitiveType.Cylinder, root, ProtoMeshes.Hex("#f4efe6"), 0.12f, 0.58f, 0.14f); // franja blanca
            Shape(PrimitiveType.Cylinder, root, red, 0.5f, 0.3f, 0.55f);                    // la punta (un cono en el prototipo)
            var top = ProtoMeshes.Part(PrimitiveType.Sphere, "Luz", root, material, ProtoMeshes.Hex("#ffd86b"));
            top.localPosition = new Vector3(0, 0.82f, 0); top.localScale = Vector3.one * 0.16f;
            return root;
        }

        void Shape(PrimitiveType type, Transform root, Color c, float y, float diameter, float height)
        {
            var t = ProtoMeshes.Part(type, "Pieza", root, material, c);
            t.localPosition = new Vector3(0, y, 0);
            t.localScale = new Vector3(diameter, height / 2, diameter);
        }

        /// <summary>
        /// Mece las boyas con el oleaje. La del cofre, solo con la carta unida. Fuera de la vitrina (centro cenX, cenZ)
        /// no se ven: en el prototipo las recortan los planos de fx.js.
        /// </summary>
        public void Tick(double t, bool chestVisible, double cenX, double cenZ)
        {
            if (buoys == null) return;
            for (int i = 0; i < buoys.Length; i++)
            {
                var (x, z) = spots[i];
                bool on = (buoys[i] != chest || chestVisible)
                    && System.Math.Abs(x - cenX) < Geography.Half - 0.3 && System.Math.Abs(z - cenZ) < Geography.Half - 0.3;
                if (buoys[i].gameObject.activeSelf != on) buoys[i].gameObject.SetActive(on);
                if (!on) continue;
                buoys[i].localPosition = ProtoSpace.ToUnity(x, Waves.Height(x, z, t) - 0.12, z);
                buoys[i].localRotation = Quaternion.AngleAxis((float)(System.Math.Sin(t * 1.3 + x) * 0.1 * Mathf.Rad2Deg), Vector3.forward);
            }
        }
    }
}
