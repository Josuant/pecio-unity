// Pecio — los tesoros que hay en el fondo, sin Unity (main.js: validSpot, spawnItem, holeSpot, spawnCommon,
// nearestItem, el excavado de los montículos y la reposición de los sueltos). La vista (modelos, destellos,
// montículos) lee esta lista y sus eventos; lo que pasa al cogerlos (maletín, avisos) es del juego.
using System;
using System.Collections.Generic;
using Pecio.Data;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Treasure.Logic
{
    /// <summary>Un tesoro en el fondo (main.js: los objetos de WI).</summary>
    public sealed class WorldItem
    {
        public string Id;
        public double X, Y, Z;
        /// <summary>Giro del modelo (radianes, como rotation.y del prototipo) y fase del destello.</summary>
        public double Rotation, Phase;
        /// <summary>Escala del modelo: 0,62 casi siempre; el cofre, 0,5.</summary>
        public double Scale = 0.62;
        /// <summary>Bajo un montículo de arena: hay que excavar para cogerlo.</summary>
        public bool Buried;
        /// <summary>No se ve ni se puede coger (el cofre, hasta que se une la carta).</summary>
        public bool Hidden;
        /// <summary>Tesoro suelto que se repone al cogerlo.</summary>
        public bool Common;
        /// <summary>Botellas: índice de la nota de lore, o −1.</summary>
        public int NoteIndex = -1;
        /// <summary>La pieza del maletín que vuelve al fondo (con sus gemas, su pila…), o null si es nueva.</summary>
        public object Instance;
        /// <summary>Tamaño del montículo mientras se excava (1 entero, 0 deshecho).</summary>
        public double MoundScale = 1;
        /// <summary>Segundos que le quedan al eco del sonar (el destello late).</summary>
        public double Sonar;
        /// <summary>Lo señalaba el mapa de una botella.</summary>
        public bool FromBottle;

        public override string ToString() => $"{Id} ({X:0.##}, {Z:0.##}){(Buried ? " enterrado" : "")}{(Hidden ? " oculto" : "")}";
    }

    public sealed class TreasureField
    {
        public const double ValidBelow = -1.1, EdgeMargin = 4;
        /// <summary>Radio para recoger lo que tiene delante (E) y para elegir el tesoro al tocar el fondo.</summary>
        public const double ReachRadius = 1.5, TapRadius = 1.8;
        /// <summary>Segundos de excavar un montículo, y cómo encoge mientras tanto.</summary>
        public const double DigSeconds = 1.1, DigShrink = 1.3;
        /// <summary>Cogiste un tesoro suelto: el siguiente aparece como mucho en estos segundos.</summary>
        public const double RespawnAfterPickup = 10;
        public const double DefaultScale = 0.62;
        /// <summary>Un tesoro no cae dentro de un tronco o una ruina, ni pegado: el buzo tiene que llegar.</summary>
        public const double ClearOfObstacles = 0.8;
        /// <summary>Alcance del sonar y cuánto dura el eco (main.js: sonar).</summary>
        public const double SonarRadius = 26, SonarEcho = 8;

        readonly List<WorldItem> items = new List<WorldItem>();
        readonly ProtoRandom rnd;

        public IReadOnlyList<WorldItem> Items => items;
        /// <summary>El cofre del Rey Ahogado: oculto bajo La Garganta hasta que se une la carta.</summary>
        public WorldItem Chest { get; private set; }

        public WorldItem Digging { get; private set; }
        public double DigTime { get; private set; }
        bool digAuto;

        /// <summary>Cuenta atrás para reponer tesoros sueltos (main.js: respawnT).</summary>
        public double RespawnTimer;

        public event Action<WorldItem> Added, Removed;
        /// <summary>Cambió algo que se ve: se desenterró, apareció o encoge el montículo.</summary>
        public event Action<WorldItem> Changed;

        public TreasureField(ProtoRandom rnd) { this.rnd = rnd; }

        public bool Contains(WorldItem it) => items.Contains(it);

        // ---------------------------------------------------------------- dónde

        /// <summary>El punto más cercano con fondo de verdad (más hondo que −1,1 m) y lejos del borde, en espiral.</summary>
        public static (double X, double Z) ValidSpot(double x, double z)
        {
            for (double r = 0; r < 12; r += 0.7)
                for (double a = 0; a < 6.28; a += 0.9)
                {
                    double px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r;
                    if (Seabed.HeightAt(px, pz) < ValidBelow && Math.Abs(px) < Geography.Edge - EdgeMargin && Math.Abs(pz) < Geography.Edge - EdgeMargin
                        && !Obstacles.Blocks(px, pz, ClearOfObstacles)
                        && !(Obstacles.Enabled && Lair.Inside(px, pz, -1))) return (px, pz); // la guarida del kraken es otro diorama
                }
            return (x, z);
        }

        /// <summary>Un punto de la repisa del Pozo Azul en esa dirección (0 = el fondo, la más honda).</summary>
        public static (double X, double Z) HoleSpot(double angle, int ledge)
        {
            var (R, Y) = Geography.HoleLedges[ledge];
            double r0 = ledge > 0 ? Geography.HoleLedges[ledge - 1].Radius : 0, want = (R + r0) / 2;
            (double, double)? best = null; double bd = 9;
            for (double d = 0; d < 11; d += 0.05)
            {
                double x = Geography.Hole.X + Math.Cos(angle) * d, z = Geography.Hole.Z + Math.Sin(angle) * d;
                double e = Math.Abs(Geography.HoleR(x, z) - want);
                if (e < bd && Math.Abs(Seabed.HeightAt(x, z) - Y) < 0.6) { bd = e; best = (x, z); }
            }
            return best ?? (Geography.Hole.X, Geography.Hole.Z);
        }

        // ---------------------------------------------------------------- poner

        public WorldItem Spawn(string id, double x, double z, bool buried = false, int note = -1, object instance = null,
            bool common = false, bool hidden = false, double scale = DefaultScale)
        {
            (x, z) = ValidSpot(x, z);
            var it = new WorldItem
            {
                Id = id, X = x, Y = Seabed.HeightAt(x, z), Z = z, Scale = scale, Rotation = rnd.Next() * 6.28,
                Buried = buried, Hidden = hidden, Common = common, NoteIndex = note, Instance = instance,
            };
            it.Phase = rnd.Next() * 10;
            items.Add(it);
            Added?.Invoke(it);
            return it;
        }

        /// <summary>
        /// El fondo del principio, en el orden del prototipo: los colocados a mano, las repisas del pozo, el cofre oculto
        /// y los sueltos. El rubí de la mano del Coloso queda a la altura de la mano, no del fondo.
        /// </summary>
        public void Populate(IEnumerable<TreasurePlacement> placements, SeabedLootConfig loot)
        {
            var hole = new List<TreasurePlacement>();
            foreach (var p in placements)
            {
                if (p.InBlueHole) { hole.Add(p); continue; }
                bool hand = p.Id == "rubi" && Hypot(p.X - Geography.StatueHand.X, p.Z - Geography.StatueHand.Z) < 0.05;
                var it = hand ? Spawn(p.Id, Geography.StatueHand.X, Geography.StatueHand.Z, p.Buried, p.NoteIndex)
                              : Spawn(p.Id, p.X, p.Z, p.Buried, p.NoteIndex);
                if (hand) it.Y = Geography.StatueHandY;
            }
            foreach (var p in hole)
            {
                var (x, z) = HoleSpot(p.HoleAngle, p.HoleLedge);
                Spawn(p.Id, x, z, p.Buried, p.NoteIndex);
            }
            Chest = Spawn("cofre", 18, Geography.TrenchLine(18), buried: true, hidden: true, scale: 0.5);
            for (int i = 0; i < loot.MaxAlive; i++) SpawnCommon(loot);
        }

        /// <summary>Un tesoro suelto al azar por el mapa, lejos de (awayX, awayZ) si se da. Null si no encontró sitio.</summary>
        public WorldItem SpawnCommon(SeabedLootConfig loot, double? awayX = null, double? awayZ = null)
        {
            for (int k = 0; k < 40; k++)
            {
                double x = rnd.Range(-98, 98), z = rnd.Range(-98, 98), h = Seabed.HeightAt(x, z);
                if (h > loot.MaxHeight || h < loot.MinHeight || Geography.InTrench(x, z)) continue;
                if (awayX.HasValue && Hypot(x - awayX.Value, z - awayZ.Value) < 24) continue;
                double r = rnd.Next() * 100; string id = loot.Weights.Count > 0 ? loot.Weights[0].Id : "doblones";
                foreach (var (wid, w) in loot.Weights) { if ((r -= w) < 0) { id = wid; break; } }
                bool buried = rnd.Next() < loot.BuriedChance;
                return Spawn(id, x, z, buried, note: -1, common: true); // las botellas sueltas no traen nota de lore
            }
            return null;
        }

        public int CommonCount { get { int n = 0; foreach (var it in items) if (it.Common) n++; return n; } }

        /// <summary>Cada RespawnSeconds, si faltan sueltos, aparece uno lejos de la barca. Devuelve el nuevo, o null.</summary>
        public WorldItem StepRespawn(double dt, SeabedLootConfig loot, double boatX, double boatZ)
        {
            RespawnTimer -= dt;
            if (RespawnTimer > 0) return null;
            RespawnTimer = loot.RespawnSeconds;
            return CommonCount < loot.MaxAlive ? SpawnCommon(loot, boatX, boatZ) : null;
        }

        // ---------------------------------------------------------------- buscar y quitar

        /// <summary>El tesoro visible más cercano a (x, z) a menos de r (main.js: nearestItem).</summary>
        public WorldItem Nearest(double x, double z, double r = ReachRadius)
        {
            WorldItem best = null; double bd = r;
            foreach (var it in items)
            {
                if (it.Hidden) continue;
                double d = Hypot(it.X - x, it.Z - z);
                if (d < bd) { bd = d; best = it; }
            }
            return best;
        }

        public void Remove(WorldItem it)
        {
            if (!items.Remove(it)) return;
            if (Digging == it) Digging = null;
            if (it.Common) RespawnTimer = Math.Min(RespawnTimer, RespawnAfterPickup);
            Removed?.Invoke(it);
        }

        /// <summary>Saca el cofre a la vista (al unir la carta).</summary>
        /// <summary>Pulso del sonar: los tesoros visibles a menos de «radius» laten unos segundos. Devuelve cuántos.</summary>
        public int Ping(double x, double z, double radius = SonarRadius, double seconds = SonarEcho)
        {
            int n = 0;
            foreach (var it in items)
                if (!it.Hidden && Hypot(it.X - x, it.Z - z) < radius) { it.Sonar = seconds; n++; }
            return n;
        }

        public void StepSonar(double dt)
        {
            foreach (var it in items) if (it.Sonar > 0) it.Sonar = Math.Max(0, it.Sonar - dt);
        }

        public void Reveal(WorldItem it)
        {
            if (it == null || !it.Hidden) return;
            it.Hidden = false;
            Changed?.Invoke(it);
        }

        // ---------------------------------------------------------------- excavar

        /// <summary>Empieza a excavar. auto: llegó tocándolo en la pantalla, así que no hace falta mantener E.</summary>
        public void StartDig(WorldItem it, bool auto)
        {
            if (it == null || !it.Buried) return;
            Digging = it; DigTime = 0; digAuto = auto;
        }

        public void CancelDig() => Digging = null;

        /// <summary>
        /// Un fotograma de excavar. Se corta si suelta E (y no era automático), si no está buceando o si se aleja
        /// del montículo. Devuelve el tesoro cuando queda al descubierto.
        /// </summary>
        public WorldItem StepDig(double dt, bool holding, bool diving, double diverX, double diverZ)
        {
            var it = Digging;
            if (it == null) return null;
            if ((!holding && !digAuto) || !diving || Nearest(diverX, diverZ) != it) { Digging = null; return null; }
            DigTime += dt;
            it.MoundScale = 1 - DigTime / DigShrink;
            if (DigTime < DigSeconds) { Changed?.Invoke(it); return null; }
            it.Buried = false; it.MoundScale = 0; Digging = null;
            Changed?.Invoke(it);
            return it;
        }

        /// <summary>Progreso de excavar (0..1), para la barra del aviso.</summary>
        public double DigProgress => Digging == null ? 0 : Clamp(DigTime / DigSeconds, 0, 1);
    }
}
