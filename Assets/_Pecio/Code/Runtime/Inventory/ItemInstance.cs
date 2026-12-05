// Pecio — una pieza concreta en el maletín, en la mano o en el fondo.
using System.Collections.Generic;
using Pecio.Data;

namespace Pecio.Inventory
{
    public sealed class ItemInstance
    {
        public readonly int Uid;
        public readonly ItemDef Def;
        public string Id => Def.Id;

        /// <summary>Tamaño de la pila (doblones). 1 para lo que no se apila.</summary>
        public int Count = 1;
        /// <summary>Gemas o perlas engastadas, en el orden en que se montaron.</summary>
        public readonly List<string> Gems = new List<string>();
        /// <summary>Fragmentos ya unidos (solo piezas parciales: ánfora y carta incompletas).</summary>
        public readonly List<string> Parts = new List<string>();

        // posición en la cuadrícula (casilla superior izquierda) y giro de 90°
        public int X, Y;
        public bool Rotated;

        // botellas con mensaje
        public bool Read;
        public int NoteIndex = -1;

        internal ItemInstance(int uid, ItemDef def) { Uid = uid; Def = def; }

        public int FootW => Rotated ? Def.GridH : Def.GridW;
        public int FootH => Rotated ? Def.GridW : Def.GridH;
        public int WidthIf(bool rotated) => rotated ? Def.GridH : Def.GridW;
        public int HeightIf(bool rotated) => rotated ? Def.GridW : Def.GridH;

        /// <summary>Fragmentos que representa: los unidos si es parcial, o ella misma.</summary>
        public IReadOnlyList<string> PartsOrSelf => Def.IsPartial ? (IReadOnlyList<string>)Parts : new[] { Def.Id };

        public override string ToString() => $"{Id}#{Uid} ({X},{Y}{(Rotated ? ",r" : "")})";
    }

    /// <summary>Crea piezas con identificador único. Una por partida (se guarda con ella).</summary>
    public sealed class ItemFactory
    {
        readonly ItemCatalog catalog;
        int nextUid;

        public ItemFactory(ItemCatalog catalog, int firstUid = 1) { this.catalog = catalog; nextUid = firstUid; }

        public ItemInstance Create(string id, int count = 1, IEnumerable<string> gems = null, IEnumerable<string> parts = null)
        {
            var it = new ItemInstance(nextUid++, catalog.Get(id)) { Count = count < 1 ? 1 : count };
            if (gems != null) it.Gems.AddRange(gems);
            if (parts != null) it.Parts.AddRange(parts);
            return it;
        }
    }
}
