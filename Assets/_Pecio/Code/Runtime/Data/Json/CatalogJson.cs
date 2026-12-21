// Pecio — lee los JSON exportados del prototipo y construye el catálogo y la Lonja.
// Usa Newtonsoft.Json (paquete com.unity.nuget.newtonsoft-json). El importador de editor lo usa para
// generar ScriptableObjects; las pruebas lo usan directamente.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace Pecio.Data.Json
{
    public static class CatalogJson
    {
        public static ItemCatalog LoadCatalog(string itemsJson, string recipesJson)
        {
            var cat = new ItemCatalog();
            foreach (var j in JObject.Parse(itemsJson)["items"])
            {
                cat.Add(new ItemDef
                {
                    Id = (string)j["id"],
                    Name = (string)j["name"],
                    Description = (string)j["description"],
                    GridW = (int)j["gridW"],
                    GridH = (int)j["gridH"],
                    BaseValue = (int)j["baseValue"],
                    WeightKg = (float)j["weightKg"],
                    Category = (ItemCategory)Enum.Parse(typeof(ItemCategory), (string)j["category"]),
                    SetId = (string)j["set"],
                    IsPartial = (bool)j["isPartial"],
                });
            }

            var r = JObject.Parse(recipesJson);
            foreach (var s in r["sockets"])
            {
                cat.AddSocketRule(new SocketRule
                {
                    Host = (string)s["host"],
                    Accepts = s["accepts"].Select(x => (string)x).ToArray(),
                    Max = (int)s["max"],
                    GemValueMultiplier = (double)s["gemValueMultiplier"],
                    FullMultiplier = (double)s["fullBonus"]["multiplier"],
                    FullRequiresIdentical = (bool?)s["fullBonus"]["requireIdentical"] ?? false,
                    UniqueGems = (bool?)s["uniqueGems"] ?? false,
                    FullName = (string)s["fullName"],
                });
            }
            foreach (var s in r["sets"])
            {
                cat.AddSetRule(new SetRule
                {
                    Id = (string)s["id"],
                    Parts = s["parts"].Select(x => (string)x).ToArray(),
                    PartialItem = (string)s["partialItem"],
                    ResultItem = (string)s["resultItem"],
                    PartialValueMultiplier = (double)s["partialValueMultiplier"],
                });
            }
            foreach (var s in r["stacks"]) cat.AddStack((string)s["item"], (int)s["max"]);
            if (r["socketedGemWeightKg"] != null) cat.SocketedGemWeightKg = (float)r["socketedGemWeightKg"];
            return cat;
        }

        public static MarketConfig LoadMarket(string marketJson, string recipesJson, string lootJson)
        {
            var m = JObject.Parse(marketJson);
            var cfg = new MarketConfig
            {
                DemandCategories = m["dailyDemand"]["categories"].Select(x => (ItemCategory)Enum.Parse(typeof(ItemCategory), (string)x)).ToArray(),
                DemandMultiplier = (double)m["dailyDemand"]["multiplier"],
                OrdersPerDay = (int)m["ordersPerDay"],
                StartGold = (int)m["startGold"],
                Debt = (int)m["debt"],
            };
            foreach (var o in m["orders"])
            {
                var match = o["match"];
                cfg.Orders.Add(new OrderDef
                {
                    Id = (string)o["id"],
                    Name = (string)o["name"],
                    Client = (string)o["client"],
                    PriceMultiplier = (double)o["priceMultiplier"],
                    ItemIds = match["itemIds"].Select(x => (string)x).ToArray(),
                    MinGems = (int)match["minGems"],
                    MinCount = (int)match["minCount"],
                });
            }

            var cleaning = JObject.Parse(recipesJson)["cleaning"];
            cfg.CleaningItem = (string)cleaning["item"];
            cfg.CleaningCost = (int)cleaning["cost"];

            foreach (var e in JObject.Parse(lootJson)["concretionCleaning"])
            {
                cfg.CleaningLoot.Add(new LootEntry
                {
                    Ids = ((string)e["id"]).Split('|'),
                    Count = (int?)e["count"] ?? 1,
                    Probability = (double)e["p"],
                });
            }
            return cfg;
        }

        /// <summary>Notas de lore (las que guardan las botellas del mapa, por índice).</summary>
        public static string[] LoadLoreNotes(string textsJson) =>
            JObject.Parse(textsJson)["loreNotes"].Select(x => (string)x).ToArray();

        /// <summary>Tesoros colocados: primero los de la lista a mano y luego las repisas del Pozo Azul, en el orden del prototipo.</summary>
        public static List<TreasurePlacement> LoadPlacements(string placementsJson)
        {
            var p = JObject.Parse(placementsJson);
            var list = new List<TreasurePlacement>();
            foreach (var e in p["handPlaced"])
            {
                var note = (string)e["note"];
                list.Add(new TreasurePlacement
                {
                    Id = (string)e["id"], X = (double)e["x"], Z = (double)e["z"], Buried = (bool?)e["buried"] ?? false,
                    NoteIndex = string.IsNullOrEmpty(note) ? -1 : int.Parse(note, System.Globalization.CultureInfo.InvariantCulture),
                });
            }
            foreach (var e in p["blueHole"])
                list.Add(new TreasurePlacement
                {
                    Id = (string)e["id"], Buried = (bool?)e["buried"] ?? false,
                    InBlueHole = true, HoleAngle = (double)e["angle"], HoleLedge = (int)e["ledge"],
                });
            return list;
        }

        public static SeabedLootConfig LoadSeabedLoot(string lootJson)
        {
            var s = JObject.Parse(lootJson)["seabedCommon"];
            var cfg = new SeabedLootConfig
            {
                BuriedChance = (double)s["buriedChance"],
                MinHeight = (double)s["depthRange"][0],
                MaxHeight = (double)s["depthRange"][1],
                RespawnSeconds = (double)s["respawnSeconds"],
                MaxAlive = (int)s["maxAlive"],
            };
            foreach (var w in s["weights"]) cfg.Weights.Add(((string)w["id"], (double)w["weight"]));
            return cfg;
        }

        /// <summary>Las botellas a la deriva (loot.json: driftBottles) con sus frases (texts.json: bottleNotes).</summary>
        public static DriftBottleConfig LoadDriftBottles(string lootJson, string textsJson)
        {
            var b = JObject.Parse(lootJson)["driftBottles"];
            return new DriftBottleConfig
            {
                Alive = (int)b["alive"],
                SpawnMin = (double)b["spawnDistance"][0], SpawnMax = (double)b["spawnDistance"][1],
                DriftSpeed = (double)b["driftSpeed"],
                PickupRadius = (double)b["pickupRadius"],
                MapChance = (double)b["mapChance"],
                MapTreasures = b["mapTreasures"].Select(x => (string)x).ToArray(),
                MapMin = (double)b["mapDistance"][0], MapMax = (double)b["mapDistance"][1],
                BuriedChance = (double)b["buriedChance"],
                GoldMin = (int)b["goldRange"][0], GoldMax = (int)b["goldRange"][1],
                Notes = JObject.Parse(textsJson)["bottleNotes"].Select(x => (string)x).ToArray(),
            };
        }

        /// <summary>Las mejoras de la Lonja (upgrades.json), en el orden en que se muestran.</summary>
        public static List<UpgradeDef> LoadUpgrades(string upgradesJson)
        {
            var list = new List<UpgradeDef>();
            foreach (var u in JObject.Parse(upgradesJson)["upgrades"])
                list.Add(new UpgradeDef
                {
                    Id = (string)u["id"],
                    Name = (string)u["name"],
                    Description = (string)u["description"],
                    Levels = u["levels"].Select(l => l is JArray a ? a.Select(v => (double)v).ToArray() : new[] { (double)l }).ToArray(),
                    Costs = u["costs"].Select(c => (int)c).ToArray(),
                });
            return list;
        }

        /// <summary>Carga todo desde la carpeta Data/Json.</summary>
        public static (ItemCatalog catalog, MarketConfig market) LoadFolder(string dir)
        {
            string Read(string n) => File.ReadAllText(Path.Combine(dir, n));
            var recipes = Read("recipes.json");
            return (LoadCatalog(Read("items.json"), recipes), LoadMarket(Read("market.json"), recipes, Read("loot.json")));
        }
    }
}
