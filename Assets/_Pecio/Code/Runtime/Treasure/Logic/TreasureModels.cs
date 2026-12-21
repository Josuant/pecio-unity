// Pecio — qué modelo de verdad (Art/Models/Treasures) le toca a cada tesoro, a qué tamaño y si va tumbado. La carpeta
// del modelo se llama como el objeto («Cofre» ↔ «cofre», «PerlaNegra» ↔ «perla_negra»); los tres trozos de la carta
// comparten «CartaTrozo». El tamaño es el lado más largo en horizontal que tenía la pieza en el prototipo
// (models.js: itemModel, en sus unidades, ya tumbada) por TreasureField.DefaultScale, que es la escala con la que
// TreasureView monta el modelo; así un tesoro con su propia escala (el cofre, 0,5) queda como en el prototipo. Las piezas
// que el prototipo tumba en el fondo (ídolo, ánfora, cáliz, bota) llegan de pie de Meshy y se tumban.
using System;
using System.Collections.Generic;

namespace Pecio.Treasure.Logic
{
    public static class TreasureModels
    {
        /// <summary>Lado más largo en horizontal de cada pieza en models.js (unidades del prototipo).</summary>
        static readonly Dictionary<string, double> ProtoLength = new Dictionary<string, double>
        {
            ["cofre"] = 2.5,            // caja de 2,5 × 0,85 × 1,45
            ["doblones"] = 0.6,         // monedas de 0,54
            ["perla"] = 0.8, ["perla_negra"] = 0.8, // la concha de 0,8
            ["rubi"] = 0.75, ["zafiro"] = 0.75, ["esmeralda"] = 0.75, // octaedro de 0,32, inclinado
            ["corona"] = 1.6,           // aro de radio 0,78
            ["idolo"] = 1.87,           // tumbado
            ["anfora"] = 1.48, ["anfora_inc"] = 1.48, ["anfora_cuerpo"] = 1.08, ["anfora_cuello"] = 0.45, ["anfora_asa"] = 0.5,
            ["carta_a"] = 1.12, ["carta_b"] = 1.12, ["carta_c"] = 1.12, // un tercio, a escala 1,2
            ["carta_inc"] = 1.3, ["carta"] = 1.92,
            ["lingote"] = 1.6,
            ["mascara"] = 1.4,          // el aro de radio 0,66
            ["caliz"] = 1.28,           // tumbado
            ["brujula"] = 1.0,
            ["concrecion"] = 1.9,
            ["bota"] = 1.0,             // tumbada
            ["botella"] = 1.36,         // tumbada (el modelo ya viene tumbado)
        };

        /// <summary>Lo que el prototipo tumba en el fondo y Meshy hace de pie.</summary>
        static readonly HashSet<string> LyingDown = new HashSet<string>
        {
            "idolo", "anfora", "anfora_inc", "anfora_cuerpo", "anfora_cuello", "caliz", "bota",
        };

        /// <summary>Objetos que comparten el modelo de otro.</summary>
        static readonly Dictionary<string, string> SharedModel = new Dictionary<string, string>
        {
            ["carta_a"] = "carta_trozo", ["carta_b"] = "carta_trozo", ["carta_c"] = "carta_trozo",
        };

        /// <summary>¿Es «modelName» (nombre de la carpeta o del FBX) el modelo del objeto «id»?</summary>
        public static bool Matches(string id, string modelName) =>
            !string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(modelName) &&
            string.Equals(Key(SharedModel.TryGetValue(id, out var shared) ? shared : id), Key(modelName), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Metros que debe medir el lado más largo (en horizontal, ya tumbado) del modelo, antes de la escala propia del
        /// tesoro. Sin dato del prototipo, lo que ocupaba la caja provisional (0,36 m por casilla del maletín).
        /// </summary>
        public static double Length(string id, int gridW, int gridH) =>
            ProtoLength.TryGetValue(id ?? "", out var l) ? l * TreasureField.DefaultScale : 0.36 * Math.Max(1, Math.Max(gridW, gridH));

        /// <summary>¿Se tumba el modelo (su alto pasa a ser su largo)?</summary>
        public static bool Lies(string id) => LyingDown.Contains(id ?? "");

        static string Key(string s) => s.Replace("_", "").Replace("-", "").Replace(" ", "");
    }
}
