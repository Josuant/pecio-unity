// Pecio — los JSON del prototipo como TextAssets, para cargarlos en el juego hasta que el importador
// los convierta en ScriptableObjects (ver bitácora: Editor · JsonDataImporter).
using System.Collections.Generic;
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
        public TextAsset placements;
        public TextAsset upgrades;

        public ItemCatalog LoadCatalog() => CatalogJson.LoadCatalog(items.text, recipes.text);
        public MarketConfig LoadMarket() => CatalogJson.LoadMarket(market.text, recipes.text, loot.text);
        public string[] LoadLoreNotes() => CatalogJson.LoadLoreNotes(texts.text);
        public List<TreasurePlacement> LoadPlacements() => CatalogJson.LoadPlacements(placements.text);
        public SeabedLootConfig LoadSeabedLoot() => CatalogJson.LoadSeabedLoot(loot.text);
        public DriftBottleConfig LoadDriftBottles() => CatalogJson.LoadDriftBottles(loot.text, texts.text);
        public List<UpgradeDef> LoadUpgrades() => CatalogJson.LoadUpgrades(upgrades.text);
    }
}
