// Pecio — los JSON del prototipo como TextAssets, para cargarlos en el juego hasta que el importador
// los convierta en ScriptableObjects (ver bitácora: Editor · JsonDataImporter).
using Pecio.Data.Json;
using UnityEngine;

namespace Pecio.Data.Unity
{
    [CreateAssetMenu(menuName = "Pecio/Datos JSON del prototipo", fileName = "PecioJsonData")]
    public sealed class PecioJsonData : ScriptableObject
    {
        public TextAsset items;
        public TextAsset recipes;
        public TextAsset market;
        public TextAsset loot;
        public TextAsset texts;

        public ItemCatalog LoadCatalog() => CatalogJson.LoadCatalog(items.text, recipes.text);
        public MarketConfig LoadMarket() => CatalogJson.LoadMarket(market.text, recipes.text, loot.text);
        public string[] LoadLoreNotes() => CatalogJson.LoadLoreNotes(texts.text);
    }
}
