// Pecio — botellas a la deriva: navegar tiene premio (main.js: seaSpot, spawnBottle, updateBottles, catchBottle y
// MARKS). Siempre flotan unas cuantas lejos de la barca; al pasar por encima se recogen y traen monedas o un mapa con
// una ✕ que marca un tesoro nuevo en el fondo. Sin Unity: la vista lee Bottles y Marks.
using System;
using System.Collections.Generic;
using Pecio.Data;
using Pecio.World.Logic;
using static Pecio.World.Logic.PMath;

namespace Pecio.Treasure.Logic
{
    public sealed class DriftBottle
    {
        public double X, Z;
        /// <summary>Fase del vaivén y de las ondas.</summary>
        public double Phase;
        /// <summary>Deriva (m/s).</summary>
        public double Dx, Dz;
    }

    /// <summary>Una ✕ del mapa de una botella sobre el tesoro que señala. Se borra cuando el tesoro sale del fondo.</summary>
    public sealed class MapMark
    {
        public double X, Z;
        public WorldItem Item;
    }

    /// <summary>Lo que había dentro de una botella.</summary>
    public sealed class BottleCatch
    {
        public DriftBottle Bottle;
        /// <summary>El tesoro del mapa, o null si eran monedas.</summary>
        public WorldItem Treasure;
        public int Gold;
        public string Toast;
    }

    public sealed class BottleField
    {
        /// <summary>Más lejos que esto de la barca, la botella se pierde (y saldrá otra).</summary>
        public const double LoseDistance = 120;
        /// <summary>Si la deriva la lleva a menos fondo que esto, rebota.</summary>
        public const double BounceAbove = -1.5;
        /// <summary>Al aparecer: más hondo que esto; el tesoro del mapa, más que MapDeeper.</summary>
        public const double SpawnDeeper = -2.5, MapDeeper = -3;
        /// <summary>Lejos del Pozo Azul (main.js: holeR > 14) y del borde del mapa.</summary>
        public const double HoleClearance = 14, EdgeMargin = 8, LoseEdgeMargin = 4;

        readonly DriftBottleConfig cfg;
        readonly TreasureField field;
        readonly ProtoRandom rnd;
        readonly List<DriftBottle> bottles = new List<DriftBottle>();
        readonly List<MapMark> marks = new List<MapMark>();

        public IReadOnlyList<DriftBottle> Bottles => bottles;
        public IReadOnlyList<MapMark> Marks => marks;
        public DriftBottleConfig Config => cfg;
        /// <summary>Ya se avisó de qué es una botella (S.flags 'bottleSeen').</summary>
        public bool Seen;
        public int Caught { get; private set; }

        public event Action<DriftBottle> Added, Removed;

        public BottleField(DriftBottleConfig cfg, TreasureField field, ProtoRandom rnd)
        {
            this.cfg = cfg ?? new DriftBottleConfig(); this.field = field; this.rnd = rnd;
        }

        /// <summary>
        /// Un sitio en el mar abierto alrededor de (cx, cz), entre rmin y rmax: más hondo que «deeper», lejos del borde
        /// y del Pozo Azul. Null si no lo encuentra en 80 intentos.
        /// </summary>
        public (double X, double Z)? SeaSpot(double cx, double cz, double rmin, double rmax, double deeper)
        {
            for (int k = 0; k < 80; k++)
            {
                double a = rnd.Next() * 6.28, r = rnd.Range(rmin, rmax), x = cx + Math.Cos(a) * r, z = cz + Math.Sin(a) * r;
                if (Math.Abs(x) < Geography.Edge - EdgeMargin && Math.Abs(z) < Geography.Edge - EdgeMargin
                    && Seabed.HeightAt(x, z) < deeper && Geography.HoleR(x, z) > HoleClearance)
                    return (x, z);
            }
            return null;
        }

        public DriftBottle Spawn(double boatX, double boatZ)
        {
            var p = SeaSpot(boatX, boatZ, cfg.SpawnMin, cfg.SpawnMax, SpawnDeeper);
            if (p == null) return null;
            double da = rnd.Next() * 6.28;
            var b = new DriftBottle { X = p.Value.X, Z = p.Value.Z, Dx = Math.Cos(da) * cfg.DriftSpeed, Dz = Math.Sin(da) * cfg.DriftSpeed };
            b.Phase = rnd.Next() * 6;
            bottles.Add(b);
            Added?.Invoke(b);
            return b;
        }

        /// <summary>
        /// Un fotograma: repone botellas, las deja a la deriva, quita las que se alejan y recoge la que la barca tiene
        /// encima (solo con el buzo a bordo). Devuelve lo recogido, o null. «sighted» se activa la primera vez que una
        /// botella entra en el bloque del diorama (cenX, cenZ).
        /// </summary>
        public BottleCatch Step(double dt, double boatX, double boatZ, bool diverAboard, double cenX, double cenZ, out bool sighted)
        {
            sighted = false;
            // el prototipo insiste hasta tener todas; aquí, como mucho un intento por hueco y fotograma
            for (int k = cfg.Alive - bottles.Count; k > 0; k--) Spawn(boatX, boatZ);

            BottleCatch caught = null;
            for (int i = bottles.Count - 1; i >= 0; i--)
            {
                var b = bottles[i];
                b.X += b.Dx * dt; b.Z += b.Dz * dt;
                if (Seabed.HeightAt(b.X, b.Z) > BounceAbove) { b.Dx = -b.Dx; b.Dz = -b.Dz; }
                double far = Hypot(b.X - boatX, b.Z - boatZ);
                if (far > LoseDistance || Math.Abs(b.X) > Geography.Edge - LoseEdgeMargin || Math.Abs(b.Z) > Geography.Edge - LoseEdgeMargin)
                {
                    bottles.RemoveAt(i); Removed?.Invoke(b); continue;
                }
                if (!Seen && Math.Abs(b.X - cenX) < Geography.Half - 2 && Math.Abs(b.Z - cenZ) < Geography.Half - 2) { Seen = true; sighted = true; }
                if (caught == null && far < cfg.PickupRadius && diverAboard)
                {
                    bottles.RemoveAt(i); Removed?.Invoke(b);
                    caught = Open(b);
                }
            }
            for (int i = marks.Count - 1; i >= 0; i--) if (!field.Contains(marks[i].Item)) marks.RemoveAt(i);
            return caught;
        }

        /// <summary>Abre la botella: casi siempre un mapa con una ✕ cerca; si no, unas monedas.</summary>
        public BottleCatch Open(DriftBottle b)
        {
            Caught++;
            var c = new BottleCatch { Bottle = b };
            if (rnd.Next() < cfg.MapChance && cfg.MapTreasures.Length > 0)
            {
                var p = SeaSpot(b.X, b.Z, cfg.MapMin, cfg.MapMax, MapDeeper);
                if (p != null)
                {
                    string id = cfg.MapTreasures[(int)(rnd.Next() * cfg.MapTreasures.Length)];
                    bool buried = rnd.Next() < cfg.BuriedChance;
                    var wi = field.Spawn(id, p.Value.X, p.Value.Z, buried: buried);
                    wi.FromBottle = true;
                    marks.Add(new MapMark { X = wi.X, Z = wi.Z, Item = wi });
                    string note = cfg.Notes.Length > 0 ? cfg.Notes[(int)(rnd.Next() * cfg.Notes.Length)] + " " : "";
                    c.Treasure = wi;
                    c.Toast = $"Una botella con un mapa: {note}Hay una ✕ nueva en tu carta.";
                    return c;
                }
            }
            int steps = Math.Max(0, (cfg.GoldMax - cfg.GoldMin) / 10) + 1;
            c.Gold = cfg.GoldMin + (int)(rnd.Next() * steps) * 10;
            c.Toast = $"Dentro de la botella, unas monedas: +{c.Gold} doblones.";
            return c;
        }
    }
}
