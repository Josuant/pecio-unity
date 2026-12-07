// Pecio — lo que hace falta saber de un modelo descargado de Meshy, sin Unity (lo usa MeshyInbox en el editor):
// qué papel tiene cada archivo del zip (modelo, color, metal, relieve, rugosidad), un nombre corto a partir del largo
// que pone Meshy («Meshy_AI_fishing_sailboat_model_20261207_image-to-3d-texture» → «FishingSailboat») y cómo se prepara
// según la carpeta a la que va (triángulos, tamaño, desde dónde se mide, dónde va el origen y tamaño de textura).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Pecio.World.Logic
{
    public static class MeshyNames
    {
        public enum Role { Other, Model, Color, Metal, Normal, Roughness }

        static readonly string[] ModelExt = { ".fbx", ".obj" };
        static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg" };

        /// <summary>Qué es un archivo por su nombre (con extensión).</summary>
        public static Role RoleOf(string fileName)
        {
            string ext = Ext(fileName), stem = StemRaw(fileName).ToLowerInvariant();
            if (ModelExt.Contains(ext)) return Role.Model;
            if (!ImageExt.Contains(ext)) return Role.Other;
            if (stem.EndsWith("_metallic") || stem.EndsWith("_metalness")) return Role.Metal;
            if (stem.EndsWith("_normal")) return Role.Normal;
            if (stem.EndsWith("_roughness")) return Role.Roughness;
            return Role.Color;
        }

        /// <summary>El nombre común de un grupo: sin extensión ni el sufijo de su papel (_metallic, _normal…).</summary>
        public static string Stem(string fileName)
        {
            string s = StemRaw(fileName);
            foreach (var suf in new[] { "_metallic", "_metalness", "_normal", "_roughness" })
                if (s.EndsWith(suf, StringComparison.OrdinalIgnoreCase)) return s.Substring(0, s.Length - suf.Length);
            return s;
        }

        /// <summary>
        /// Un nombre corto en PascalCase: sin «Meshy_AI_», sin la fecha y lo que le sigue, sin «model» al final.
        /// «Meshy_AI_fishing_sailboat_model_20261207_image-to-3d-texture» → «FishingSailboat».
        /// </summary>
        public static string Clean(string stem)
        {
            string s = Regex.Replace(stem, "^meshy[_ -]?ai[_ -]?", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"(^|[_ -])\d{8}.*$", "");
            var words = Regex.Split(s, @"[^A-Za-z0-9]+").Where(w => w.Length > 0).ToList();
            while (words.Count > 1 && Regex.IsMatch(words[words.Count - 1], "^(model|3d|mesh|texture)$", RegexOptions.IgnoreCase))
                words.RemoveAt(words.Count - 1);
            // en minúsculas («fishing») se capitaliza; con mayúsculas dentro («TreasureChest») se respeta
            string name = string.Concat(words.Select(w => char.ToUpperInvariant(w[0]) + (w.Any(char.IsUpper) ? w.Substring(1) : w.Substring(1).ToLowerInvariant())));
            if (name.Length == 0 || char.IsDigit(name[0])) name = "Modelo" + name;
            return name;
        }

        /// <summary>«name», o «name2», «name3»… si ya existe.</summary>
        public static string Unique(string name, Func<string, bool> exists)
        {
            if (!exists(name)) return name;
            for (int i = 2; ; i++) if (!exists(name + i)) return name + i;
        }

        /// <summary>Cómo se prepara un modelo según su carpeta de destino (Art/Models/«carpeta»).</summary>
        public readonly struct Preset
        {
            public readonly int Tris, Texture;
            /// <summary>Metros que mide lo indicado en «Measure».</summary>
            public readonly double Size;
            /// <summary>«largo» (lo más largo en horizontal), «alto» o «max» (lo más grande).</summary>
            public readonly string Measure;
            /// <summary>«agua» (la quilla un poco bajo el origen: barcas) o «suelo» (la base en el origen).</summary>
            public readonly string Base;

            public Preset(int tris, double size, string measure, string @base, int texture)
            {
                Tris = tris; Size = size; Measure = measure; Base = @base; Texture = texture;
            }
        }

        public static readonly IReadOnlyDictionary<string, Preset> Presets = new Dictionary<string, Preset>
        {
            ["Boat"] = new Preset(20000, 3.4, "largo", "agua", 1024),       // la eslora del prototipo
            ["Diver"] = new Preset(12000, 1.6, "alto", "suelo", 1024),
            ["Treasures"] = new Preset(3000, 0.5, "max", "suelo", 512),
            ["Props"] = new Preset(3000, 0.6, "max", "suelo", 512),
            ["Creatures"] = new Preset(6000, 1.0, "largo", "suelo", 512),
            ["Sites"] = new Preset(30000, 12, "max", "suelo", 2048),
            ["Trees"] = new Preset(40000, 8, "alto", "suelo", 2048),        // realistas: la copa necesita detalle
        };

        static string Ext(string f) { int i = f.LastIndexOf('.'); return i < 0 ? "" : f.Substring(i).ToLowerInvariant(); }
        static string StemRaw(string f) { f = f.Replace('\\', '/'); f = f.Substring(f.LastIndexOf('/') + 1); int i = f.LastIndexOf('.'); return i < 0 ? f : f.Substring(0, i); }
    }
}
