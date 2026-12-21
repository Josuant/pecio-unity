// Pecio — paso de coordenadas del prototipo (three.js, mano derecha) a Unity (mano izquierda).
// Se invierte z: así la imagen es la misma que en el navegador (mismo norte, mismas islas a la misma mano).
// Las simulaciones (BoatSim, DiverSim, CameraSim) trabajan en coordenadas del prototipo; solo la vista convierte.
using UnityEngine;

namespace Pecio.World
{
    public static class ProtoSpace
    {
        public static Vector3 ToUnity(double x, double y, double z) => new Vector3((float)x, (float)y, (float)-z);
        public static Vector3 ToUnity((double X, double Y, double Z) p) => ToUnity(p.X, p.Y, p.Z);

        /// <summary>Punto de Unity a (x, z) del prototipo.</summary>
        public static (double X, double Z) FromUnity(Vector3 p) => (p.x, -p.z);

        /// <summary>rotation.y del prototipo (rumbo de la barca, giro del buzo).</summary>
        public static Quaternion Yaw(double ang) => Quaternion.AngleAxis((float)(-ang * Mathf.Rad2Deg), Vector3.up);

        /// <summary>Rumbo, cabeceo y balanceo del casco (three: Ry(rumbo) · Euler XYZ(cabeceo, 0, balanceo)).</summary>
        public static Quaternion Hull(double ang, double pitch, double roll) =>
            Yaw(ang) * Quaternion.AngleAxis((float)(-pitch * Mathf.Rad2Deg), Vector3.right) * Quaternion.AngleAxis((float)(roll * Mathf.Rad2Deg), Vector3.forward);

        /// <summary>rotation (Euler XYZ) de three.js en Unity: el giro en x y en y cambia de signo al invertir z.</summary>
        public static Quaternion Euler(double rx, double ry, double rz) =>
            Quaternion.AngleAxis((float)(-rx * Mathf.Rad2Deg), Vector3.right) * Quaternion.AngleAxis((float)(-ry * Mathf.Rad2Deg), Vector3.up)
            * Quaternion.AngleAxis((float)(rz * Mathf.Rad2Deg), Vector3.forward);

        /// <summary>Un punto local de un modelo del prototipo (x, y, z) en el local de Unity.</summary>
        public static Vector3 Local(float x, float y, float z) => new Vector3(x, y, -z);
    }
}
