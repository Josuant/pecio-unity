// Pecio — dónde hay tesoros en el fondo. Fuente: Data/Json/placements.json (los colocados a mano y las repisas
// del Pozo Azul), loot.json · seabedCommon (los que aparecen sueltos por el mapa) y driftBottles (las botellas a la
// deriva). Sin dependencias de Unity.
using System;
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

    /// <summary>Botellas a la deriva (loot.json: driftBottles; main.js: spawnBottle, updateBottles, catchBottle).</summary>
    public sealed class DriftBottleConfig
    {
        /// <summary>Cuántas flotan a la vez.</summary>
        public int Alive = 3;
        /// <summary>A qué distancia de la barca aparecen.</summary>
        public double SpawnMin = 30, SpawnMax = 75;
        public double DriftSpeed = 0.35;
        /// <summary>Se recogen al pasar por encima con la barca, a menos de esto.</summary>
        public double PickupRadius = 2.6;
        /// <summary>Probabilidad de que lleve un mapa (si no, monedas).</summary>
        public double MapChance = 0.72;
        public string[] MapTreasures = Array.Empty<string>();
        /// <summary>A qué distancia de la botella queda el tesoro del mapa.</summary>
        public double MapMin = 14, MapMax = 45;
        public double BuriedChance = 0.6;
        /// <summary>Monedas: de 40 a 120, de diez en diez.</summary>
        public int GoldMin = 40, GoldMax = 120;
        /// <summary>Frases de las botellas con mapa (texts.json: bottleNotes).</summary>
        public string[] Notes = Array.Empty<string>();
    }
}
