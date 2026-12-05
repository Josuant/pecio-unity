// Pecio — iconos del maletín por id de tesoro. Los genera el IconRenderer a partir de los modelos;
// mientras no existan, la vista dibuja un bloque de color con las iniciales.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pecio.UI
{
    [CreateAssetMenu(menuName = "Pecio/Iconos de tesoros", fileName = "ItemIconSet")]
    public sealed class ItemIconSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public Sprite sprite;
        }

        public List<Entry> icons = new List<Entry>();

        Dictionary<string, Sprite> map;

        public Sprite Get(string id)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                foreach (var e in icons) if (!string.IsNullOrEmpty(e.id) && e.sprite != null) map[e.id] = e.sprite;
            }
            return map.TryGetValue(id, out var s) ? s : null;
        }

        void OnValidate() => map = null;
    }
}
