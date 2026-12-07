// Pecio — qué modelo de verdad (Art/Models/Treasures) le toca a cada tesoro y a qué tamaño. La carpeta del modelo se
// llama como el objeto («Cofre» ↔ «cofre», «PerlaNegra» ↔ «perla_negra»). El tamaño es el lado más largo que tenía la
// pieza en el prototipo (models.js: itemModel, en sus unidades) por TreasureField.DefaultScale, que es la escala con la
// que TreasureView monta el modelo; así un tesoro con su propia escala (el cofre, 0,5) queda como en el prototipo.
using System;
using System.Collections.Generic;

namespace Pecio.Treasure.Logic
{
    public static class TreasureModels
    {
        /// <summary>Lado más largo de cada pieza en models.js (unidades del prototipo, antes de la escala del tesoro).</summary>
        static readonly Dictionary<string, double> ProtoLength = new Dictionary<string, double>
        {
            ["cofre"] = 2.5, // caja de 2,5 × 0,85 × 1,45
        };

        /// <summary>¿Es «modelName» (nombre de la carpeta o del FBX) el modelo del objeto «id»?</summary>
        public static bool Matches(string id, string modelName) =>
            !string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(modelName) &&
            string.Equals(Key(id), Key(modelName), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Metros que debe medir el lado más largo (en horizontal) del modelo, antes de la escala propia del tesoro.
        /// Sin dato del prototipo, lo que ocupaba la caja provisional (0,36 m por casilla del maletín).
        /// </summary>
        public static double Length(string id, int gridW, int gridH) =>
            ProtoLength.TryGetValue(id ?? "", out var l) ? l * TreasureField.DefaultScale : 0.36 * Math.Max(1, Math.Max(gridW, gridH));

        static string Key(string s) => s.Replace("_", "").Replace("-", "").Replace(" ", "");
    }
}
