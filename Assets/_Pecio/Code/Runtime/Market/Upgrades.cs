// Pecio — las mejoras que se compran en la Lonja (state.js: UPG, S.ups, upVal; items.js: shopClick data-up).
// Guarda el nivel de cada una y traduce el nivel a lo que usa el juego: tamaño del maletín, largo de la manguera,
// segundos de aire, sonar y velas. Sin Unity.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Pecio.Data;

namespace Pecio.Market
{
    public sealed class Upgrades
    {
        public const string Case = "case", Hose = "hose", Air = "air", Sonar = "sonar", Sail = "sail";

        readonly List<UpgradeDef> defs;
        readonly Dictionary<string, int> levels = new Dictionary<string, int>();

        public IReadOnlyList<UpgradeDef> Defs => defs;

        public Upgrades(IEnumerable<UpgradeDef> defs)
        {
            this.defs = defs?.ToList() ?? new List<UpgradeDef>();
            foreach (var d in this.defs) levels[d.Id] = 0;
        }

        public UpgradeDef Def(string id) => defs.Find(d => d.Id == id);
        public int Level(string id) => levels.TryGetValue(id, out var l) ? l : 0;

        /// <summary>Fija el nivel a mano (guardado, pruebas, inspector).</summary>
        public void SetLevel(string id, int level)
        {
            var d = Def(id);
            if (d == null) return;
            levels[id] = Math.Max(0, Math.Min(level, d.MaxLevel));
        }

        public bool IsMax(string id) { var d = Def(id); return d == null || Level(id) >= d.MaxLevel; }

        /// <summary>Lo que cuesta el siguiente nivel, o −1 si ya está al máximo.</summary>
        public int NextCost(string id) => IsMax(id) ? -1 : Def(id).Costs[Level(id)];

        public bool CanBuy(string id, Purse purse) => !IsMax(id) && purse.Gold >= NextCost(id);

        /// <summary>Compra el siguiente nivel si llega el oro.</summary>
        public bool TryBuy(string id, Purse purse)
        {
            if (!CanBuy(id, purse)) return false;
            purse.Gold -= NextCost(id);
            levels[id]++;
            return true;
        }

        /// <summary>Los valores del nivel actual (o de otro nivel).</summary>
        public double[] Values(string id, int level)
        {
            var d = Def(id);
            return d == null || d.Levels.Length == 0 ? null : d.Levels[Math.Max(0, Math.Min(level, d.MaxLevel))];
        }

        public double[] Values(string id) => Values(id, Level(id));

        double Value(string id, double fallback) { var v = Values(id); return v == null || v.Length == 0 ? fallback : v[0]; }

        // ---------------------------------------------------------------- lo que usa el juego

        public (int Cols, int Rows) CaseSize
        {
            get { var v = Values(Case); return v == null || v.Length < 2 ? (6, 5) : ((int)v[0], (int)v[1]); }
        }

        public double HoseLength => Value(Hose, 8);
        public double AirSeconds => Value(Air, 45);
        public double SailMultiplier => Value(Sail, 1);
        public bool HasSonar => Value(Sonar, 0) > 0;

        // ---------------------------------------------------------------- textos

        /// <summary>Cómo se lee un nivel en la Lonja (state.js: UPG[k].fmt): «8×5», «11 m», «70 s», «Instalado», «×1,25».</summary>
        public static string Format(string id, double[] v)
        {
            if (v == null || v.Length == 0) return "";
            switch (id)
            {
                case Case: return v.Length > 1 ? $"{Num(v[0])}×{Num(v[1])}" : Num(v[0]);
                case Hose: return $"{Num(v[0])} m";
                case Air: return $"{Num(v[0])} s";
                case Sonar: return v[0] > 0 ? "Instalado" : "No";
                case Sail: return "×" + Num(v[0]);
                default: return Num(v[0]);
            }
        }

        /// <summary>«6×5 → 8×5», o solo el valor actual si está al máximo.</summary>
        public string Progress(string id)
        {
            string now = Format(id, Values(id));
            return IsMax(id) ? now : $"{now} → {Format(id, Values(id, Level(id) + 1))}";
        }

        static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
    }
}
