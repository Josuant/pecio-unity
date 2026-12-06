// Pecio — dónde hay tesoros en el fondo. Fuente: Data/Json/placements.json (los colocados a mano y las repisas
// del Pozo Azul) y loot.json · seabedCommon (los que aparecen sueltos por el mapa). Sin dependencias de Unity.
using System.Collections.Generic;

namespace Pecio.Data
{
    /// <summary>Un tesoro colocado a mano (main.js: la lista de spawnItem) o en una repisa del Pozo Azul.</summary>
    public sealed class TreasurePlacement
    {
        public string Id;
        public double X, Z;
        public bool Buried;
        /// <summary>Botellas: índice de la nota de lore (texts.json · loreNotes), o −1 si no hay.</summary>
        public int NoteIndex = -1;

        /// <summary>En el Pozo Azul: X y Z no valen; se busca el punto con el ángulo (radianes) y la repisa (0 = fondo).</summary>
        public bool InBlueHole;
        public double HoleAngle;
        public int HoleLedge;
    }

    /// <summary>Tesoros sueltos que aparecen por el fondo y se reponen (main.js: COMMON, spawnCommon, respawnT).</summary>
    public sealed class SeabedLootConfig
    {
        public readonly List<(string Id, double Weight)> Weights = new List<(string, double)>();
        public double BuriedChance = 0.4;
        /// <summary>Solo donde el fondo está entre estas dos alturas (m, negativas bajo el agua).</summary>
        public double MinHeight = -9.5, MaxHeight = -1.4;
        public double RespawnSeconds = 35;
        public int MaxAlive = 28;
    }
}
