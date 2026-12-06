// Pecio — la bitácora (items.js: renderLog): los objetivos de la partida, los lugares descubiertos, el catálogo de
// tesoros encontrados y los mensajes de las botellas que has leído. Sin Unity: la vista solo pinta estas listas.
using System.Collections.Generic;
using System.Linq;
using Pecio.Data;
using Pecio.UI.Logic;
using Pecio.World.Logic;

namespace Pecio.Core.Logic
{
    public sealed class Logbook
    {
        public readonly struct Line
        {
            public readonly bool Done;
            public readonly string Text;
            public Line(bool done, string text) { Done = done; Text = text; }
        }

        public readonly struct Entry
        {
            public readonly ItemDef Def;
            public readonly bool Found;
            public Entry(ItemDef def, bool found) { Def = def; Found = found; }
            /// <summary>El nombre, o «¿?» si aún no lo has encontrado.</summary>
            public string Caption => Found ? Def.Name : "¿?";
        }

        /// <summary>Los lugares de la bitácora, en su orden (el Pozo Azul no sale, como en el prototipo).</summary>
        public static readonly Site[] Places = { Geography.Port, Geography.Statue, Geography.Wreck, Geography.Koi, Geography.Ruins, Geography.Trench };

        public readonly List<Line> Goals = new List<Line>();
        public readonly List<Line> Sites = new List<Line>();
        public readonly List<Entry> Catalog = new List<Entry>();
        public readonly List<string> Notes = new List<string>();
        public int FoundCount => Catalog.Count(e => e.Found);

        public static Logbook Build(Expedition e, IReadOnlyList<string> loreNotes)
        {
            var log = new Logbook();
            var f = e.Flags;
            log.Goals.Add(new Line(e.Purse.Debt <= 0, $"Saldar la deuda con el astillero Medusa ({CaseSession.Gold(e.Purse.Debt)} pendientes)"));
            log.Goals.Add(new Line(f.Contains("corona"), "Restaurar la Corona del Rey Ahogado con sus tres gemas"));
            log.Goals.Add(new Line(f.Contains("carta"), "Unir los tres trozos de la carta náutica"));
            log.Goals.Add(new Line(f.Contains("cofre") || e.Found.Contains("cofre"), "Recuperar el Cofre del Rey Ahogado"));
            log.Goals.Add(new Line(f.Contains("idolo"), "Despertar al ídolo de jade"));
            log.Goals.Add(new Line(f.Contains("anfora"), "Restaurar un ánfora"));

            foreach (var s in Places)
            {
                bool seen = e.Zones.Discovered.Contains(s.Id);
                log.Sites.Add(new Line(seen, seen ? s.Name : "¿…?"));
            }

            foreach (var d in e.Catalog.All)
                if (!d.IsPartial) log.Catalog.Add(new Entry(d, e.Found.Contains(d.Id)));

            if (loreNotes != null)
                foreach (var i in e.NotesRead)
                    if (i >= 0 && i < loreNotes.Count) log.Notes.Add(loreNotes[i]);
            return log;
        }
    }
}
