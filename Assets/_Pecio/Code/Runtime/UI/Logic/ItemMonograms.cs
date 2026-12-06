// Pecio — iniciales de los bloques provisionales del maletín (mientras no haya iconos): cortas y sin repetirse.
using System;
using System.Collections.Generic;
using System.Linq;
using Pecio.Data;

namespace Pecio.UI.Logic
{
    public static class ItemMonograms
    {
        static readonly string[] Skip = { "de", "del", "la", "el", "con", "los", "las" };
        static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

        /// <summary>
        /// Una etiqueta por id. Primero «PN» (Perla negra) o «Do» (Doblones); si dos coinciden, ambas pasan a un trozo
        /// más largo de su primera palabra («Cor»/«Cof», «Cuel»/«Cuer»). Un número romano final se queda como cifra («TC2»).
        /// </summary>
        public static Dictionary<string, string> Build(IEnumerable<ItemDef> defs)
        {
            var list = defs.Where(d => d != null && d.Id != null).GroupBy(d => d.Id).Select(g => g.First()).ToList();
            var options = list.Select(d => Candidates(d.Name ?? d.Id)).ToList();
            var pick = new int[list.Count];

            for (bool changed = true; changed;)
            {
                changed = false;
                var clashes = Enumerable.Range(0, list.Count)
                    .GroupBy(i => options[i][pick[i]], StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1);
                foreach (var g in clashes.ToList())
                    foreach (var i in g)
                        if (pick[i] < options[i].Count - 1) { pick[i]++; changed = true; }
            }

            var result = new Dictionary<string, string>();
            for (int i = 0; i < list.Count; i++) result[list[i].Id] = options[i][pick[i]];
            return result;
        }

        /// <summary>Etiquetas posibles de un nombre, de la preferida a la más larga.</summary>
        public static List<string> Candidates(string name)
        {
            var words = name.Split(new[] { ' ', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => !Skip.Contains(w.ToLowerInvariant())).ToList();
            string suffix = "";
            if (words.Count > 1)
            {
                int n = Array.IndexOf(Roman, words[words.Count - 1]);
                if (n >= 0) { suffix = (n + 1).ToString(); words.RemoveAt(words.Count - 1); }
            }
            if (words.Count == 0) return new List<string> { "?" + suffix };

            var first = words[0];
            var result = new List<string>();
            void Add(string s) { s += suffix; if (!result.Contains(s)) result.Add(s); }

            if (words.Count == 1) Add(Cap(first, 2));
            else Add(char.ToUpperInvariant(first[0]).ToString() + char.ToUpperInvariant(words[1][0]));
            for (int k = 3; k <= first.Length; k++) Add(Cap(first, k));
            return result;
        }

        static string Cap(string w, int n)
        {
            var s = w.Substring(0, Math.Min(n, w.Length));
            return char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();
        }
    }
}
