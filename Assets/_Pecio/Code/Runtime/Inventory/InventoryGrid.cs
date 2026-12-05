// Pecio — el maletín: cuadrícula de casillas, encajar, girar, autocolocar y ordenar (items.js · fits, autoPlace, sortCase).
using System.Collections.Generic;
using System.Linq;

namespace Pecio.Inventory
{
    public sealed class InventoryGrid
    {
        readonly List<ItemInstance> items = new List<ItemInstance>();

        public int Cols { get; private set; }
        public int Rows { get; private set; }
        public IReadOnlyList<ItemInstance> Items => items;

        public InventoryGrid(int cols, int rows) { Cols = cols; Rows = rows; }

        public bool Contains(ItemInstance it) => items.Contains(it);

        /// <summary>La pieza que ocupa la casilla (x, y), o null.</summary>
        public ItemInstance ItemAt(int x, int y)
        {
            foreach (var it in items)
                if (x >= it.X && x < it.X + it.FootW && y >= it.Y && y < it.Y + it.FootH) return it;
            return null;
        }

        /// <summary>¿Cabe la pieza en (x, y) con ese giro? Ignora el hueco que ocupa ella misma.</summary>
        public bool Fits(ItemInstance it, int x, int y, bool rotated)
        {
            int w = it.WidthIf(rotated), h = it.HeightIf(rotated);
            if (x < 0 || y < 0 || x + w > Cols || y + h > Rows) return false;
            foreach (var o in items)
            {
                if (o == it) continue;
                if (x < o.X + o.FootW && o.X < x + w && y < o.Y + o.FootH && o.Y < y + h) return false;
            }
            return true;
        }

        /// <summary>Coloca (o mueve) la pieza si cabe.</summary>
        public bool TryPlace(ItemInstance it, int x, int y, bool rotated)
        {
            if (!Fits(it, x, y, rotated)) return false;
            it.X = x; it.Y = y; it.Rotated = rotated;
            if (!items.Contains(it)) items.Add(it);
            return true;
        }

        /// <summary>Primer hueco libre leyendo por filas; prueba primero el giro actual y luego el otro.</summary>
        public bool AutoPlace(ItemInstance it)
        {
            foreach (var r in new[] { it.Rotated, !it.Rotated })
                for (int y = 0; y < Rows; y++)
                    for (int x = 0; x < Cols; x++)
                        if (TryPlace(it, x, y, r)) return true;
            return false;
        }

        public bool Remove(ItemInstance it) => items.Remove(it);

        /// <summary>Gira la pieza sin moverla. No hace nada con piezas cuadradas.</summary>
        public bool TryRotateInPlace(ItemInstance it)
        {
            if (it.Def.IsSquare || !items.Contains(it)) return false;
            if (!Fits(it, it.X, it.Y, !it.Rotated)) return false;
            it.Rotated = !it.Rotated;
            return true;
        }

        /// <summary>Recoloca de mayor a menor tamaño. Si alguna no cabe, deja todo como estaba.</summary>
        public bool SortBySize()
        {
            var all = items.ToList();
            var snap = all.Select(i => (i.X, i.Y, i.Rotated)).ToList();
            items.Clear();
            foreach (var it in all.OrderByDescending(i => i.Def.GridW * i.Def.GridH)) // OrderBy es estable, como sort de JS
            {
                it.Rotated = false;
                if (!AutoPlace(it))
                {
                    items.Clear(); items.AddRange(all);
                    for (int k = 0; k < all.Count; k++) (all[k].X, all[k].Y, all[k].Rotated) = snap[k];
                    return false;
                }
            }
            return true;
        }

        /// <summary>Cambia el tamaño (mejora del maletín). Devuelve las piezas que se quedaron fuera; el llamador decide qué hacer con ellas.</summary>
        public List<ItemInstance> Resize(int cols, int rows)
        {
            Cols = cols; Rows = rows;
            var outside = items.Where(i => i.X + i.FootW > cols || i.Y + i.FootH > rows).ToList();
            foreach (var o in outside) items.Remove(o);
            return outside;
        }

        public void Clear() => items.Clear();
    }
}
