// Pecio — en qué zona del mapa está la barca y qué lugares has descubierto (main.js: zoneAt, ZN, updateZone y la
// placa con el nombre, la profundidad y las coordenadas). Sin Unity.
using System;
using System.Collections.Generic;
using static Pecio.World.Logic.PMath;

namespace Pecio.World.Logic
{
    public static class Zones
    {
        public const string Reef = "reef", Open = "open";
        /// <summary>Más alto que esto (y fuera de los lugares) es arrecife.</summary>
        public const double ReefAbove = -3.2;
        /// <summary>La fosa solo cuenta donde es honda.</summary>
        public const double TrenchBelow = -8;

        /// <summary>La zona en (x, z): un lugar (id de Geography.Sites), "reef" o "open".</summary>
        public static string At(double x, double z)
        {
            if (Geography.InTrench(x, z) && Seabed.HeightAt(x, z) < TrenchBelow) return Geography.Trench.Id;
            foreach (var s in new[] { Geography.Hole, Geography.Statue, Geography.Wreck, Geography.Koi, Geography.Ruins, Geography.Port })
                if (Hypot(x - s.X, z - s.Z) < s.R) return s.Id;
            return Seabed.HeightAt(x, z) > ReefAbove ? Reef : Open;
        }

        public static Site? Site(string id)
        {
            foreach (var s in Geography.Sites) if (s.Id == id) return s;
            return null;
        }

        public static bool IsSite(string id) => Site(id) != null;

        public static string Name(string id) =>
            id == Reef ? "Arrecife de Nácar" : id == Open ? "Mar abierto" : Site(id)?.Name ?? id;

        /// <summary>La línea de debajo del nombre: «12,3 m de fondo · N 12 · E 4» (z negativa es el sur).</summary>
        public static string Plate(double x, double z)
        {
            string depth = (-Seabed.HeightAt(x, z)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            return $"{depth} m de fondo · {(z < 0 ? "S" : "N")} {Math.Abs(z):0} · {(x < 0 ? "O" : "E")} {Math.Abs(x):0}";
        }
    }

    /// <summary>La zona actual y los lugares descubiertos (S.sites), comprobados cada 0,4 s como en el prototipo.</summary>
    public sealed class ZoneTracker
    {
        public const double Interval = 0.4;
        /// <summary>Al principio no se anuncia lo que se descubre (main.js: T > 3).</summary>
        public const double QuietStart = 3;
        public const string HoleHint = "Treinta metros de pozo. Cuanto más bajas, antes se acaba el aire: las repisas más hondas guardan lo mejor.";

        public readonly HashSet<string> Discovered = new HashSet<string>();
        public string Current { get; private set; } = "";
        double wait;

        /// <summary>
        /// Un fotograma. Devuelve true si cambió de zona; «discovered» trae el lugar que se acaba de descubrir (y que
        /// hay que anunciar), o null.
        /// </summary>
        public bool Step(double dt, double time, double x, double z, out string discovered)
        {
            discovered = null;
            wait -= dt;
            if (wait > 0) return false;
            wait = Interval;
            string zone = Zones.At(x, z);
            if (zone == Current) return false;
            Current = zone;
            if (Zones.IsSite(zone) && Discovered.Add(zone) && time > QuietStart) discovered = zone;
            return true;
        }
    }
}
