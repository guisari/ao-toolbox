using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AOToolbox.Core
{
    public class CatalogItem
    {
        public string Id { get; set; }
        public string BaseId { get; set; }
        public string NamePt { get; set; }
        public string NameEn { get; set; }
        public string SearchNamePt { get; set; }
        public string SearchNameEn { get; set; }
        public string Category { get; set; }
        public int Tier { get; set; }
        public int Enchant { get; set; }
        public bool BlackMarketEligible { get; set; }
    }

    public class CatalogManager
    {
        private const string GitHubItemsUrl = "https://raw.githubusercontent.com/ao-data/ao-bin-dumps/master/formatted/items.json";
        private readonly string _cacheFilePath;
        private List<CatalogItem> _items;
        private Dictionary<string, CatalogItem> _byId;
        private readonly object _lock = new object();

        private static readonly Regex TierItemRegex = new Regex(@"^T([4-8])_([A-Z0-9_]+?)(?:@([1-4]))?$", RegexOptions.Compiled);

        public event Action CatalogUpdated;

        public CatalogManager(string baseDir)
        {
            string cacheDir = Path.Combine(baseDir, "cache");
            if (!Directory.Exists(cacheDir))
            {
                Directory.CreateDirectory(cacheDir);
            }
            _cacheFilePath = Path.Combine(cacheDir, "items_catalog.json");
            _items = new List<CatalogItem>();
            _byId = new Dictionary<string, CatalogItem>(StringComparer.OrdinalIgnoreCase);
        }

        public int Count
        {
            get { lock (_lock) { return _items.Count; } }
        }

        public bool HasOfficialCache
        {
            get { return File.Exists(_cacheFilePath); }
        }

        public void Initialize(HttpClient httpClient, bool backgroundSync)
        {
            if (File.Exists(_cacheFilePath))
            {
                try
                {
                    string json = File.ReadAllText(_cacheFilePath, Encoding.UTF8);
                    JavaScriptSerializer ser = CreateSerializer();
                    List<CatalogItem> cached = ser.Deserialize<List<CatalogItem>>(json);
                    if (cached != null && cached.Count > 200)
                    {
                        SetCatalog(cached);
                        return;
                    }
                }
                catch
                {
                }
            }

            SetCatalog(BuildFallbackCatalog());

            if (backgroundSync)
            {
                Task.Run(() => SyncFromGitHub(httpClient));
            }
            else
            {
                SyncFromGitHub(httpClient);
            }
        }

        public bool SyncFromGitHub(HttpClient httpClient)
        {
            try
            {
                HttpResponseMessage resp = httpClient.GetAsync(GitHubItemsUrl).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) return false;

                string rawJson = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                JavaScriptSerializer ser = CreateSerializer();
                object[] rawArray = ser.Deserialize<object[]>(rawJson);
                if (rawArray == null || rawArray.Length == 0) return false;

                List<CatalogItem> parsed = new List<CatalogItem>(6500);
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < rawArray.Length; i++)
                {
                    Dictionary<string, object> entry = rawArray[i] as Dictionary<string, object>;
                    if (entry == null) continue;

                    object uniqueObj;
                    if (!entry.TryGetValue("UniqueName", out uniqueObj) || uniqueObj == null) continue;
                    string uniqueName = uniqueObj.ToString().Trim();

                    Match m = TierItemRegex.Match(uniqueName);
                    if (!m.Success) continue;

                    int tier = int.Parse(m.Groups[1].Value);
                    string body = m.Groups[2].Value;
                    int enchant = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;

                    if (IsExcludedBody(body)) continue;

                    object locObj;
                    if (!entry.TryGetValue("LocalizedNames", out locObj) || locObj == null) continue;
                    Dictionary<string, object> locDict = locObj as Dictionary<string, object>;
                    if (locDict == null) continue;

                    string nameEn = GetDictString(locDict, "EN-US");
                    if (string.IsNullOrEmpty(nameEn)) continue;
                    string namePt = GetDictString(locDict, "PT-BR");
                    if (string.IsNullOrEmpty(namePt)) namePt = nameEn;

                    bool bmEligible;
                    string category = ClassifyBody(body, out bmEligible);
                    if (category == null) continue;

                    if (seen.Contains(uniqueName)) continue;
                    seen.Add(uniqueName);

                    string tierTag = string.Format(" [{0}.{1}]", tier, enchant);
                    string baseId = string.Format("T{0}_{1}", tier, body);

                    parsed.Add(new CatalogItem
                    {
                        Id = uniqueName,
                        BaseId = baseId,
                        SearchNamePt = namePt,
                        SearchNameEn = nameEn,
                        NamePt = namePt + tierTag,
                        NameEn = nameEn + tierTag,
                        Category = category,
                        Tier = tier,
                        Enchant = enchant,
                        BlackMarketEligible = bmEligible
                    });
                }

                if (parsed.Count > 200)
                {
                    SetCatalog(parsed);
                    File.WriteAllText(_cacheFilePath, ser.Serialize(parsed), Encoding.UTF8);
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private void SetCatalog(List<CatalogItem> items)
        {
            Dictionary<string, CatalogItem> map = new Dictionary<string, CatalogItem>(items.Count, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                map[items[i].Id] = items[i];
            }
            lock (_lock)
            {
                _items = items;
                _byId = map;
            }
            Action evt = CatalogUpdated;
            if (evt != null) evt();
        }

        public CatalogItem GetById(string itemId)
        {
            lock (_lock)
            {
                CatalogItem item;
                return _byId.TryGetValue(itemId, out item) ? item : null;
            }
        }

        public List<CatalogItem> QueryItems(string[] categories, int[] tiers, int[] enchants, bool blackMarketOnly)
        {
            HashSet<string> catSet = new HashSet<string>(categories ?? new string[0], StringComparer.OrdinalIgnoreCase);
            HashSet<int> tierSet = new HashSet<int>(tiers ?? new int[] { 4, 5, 6, 7, 8 });
            HashSet<int> enchSet = new HashSet<int>(enchants ?? new int[] { 0, 1, 2, 3 });

            List<CatalogItem> result = new List<CatalogItem>();
            lock (_lock)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    CatalogItem it = _items[i];
                    if (blackMarketOnly && !it.BlackMarketEligible) continue;
                    if (catSet.Count > 0 && !catSet.Contains(it.Category)) continue;
                    if (!tierSet.Contains(it.Tier)) continue;
                    if (!enchSet.Contains(it.Enchant)) continue;
                    result.Add(it);
                }
            }
            return result;
        }

        public static string GetCategoryLabel(string category)
        {
            switch (category)
            {
                case "bags_capes": return "Bolsas & Capas";
                case "plate_armor": return "Armaduras de Placa";
                case "leather_armor": return "Armaduras de Couro";
                case "cloth_armor": return "Armaduras de Tecido";
                case "warrior_weapons": return "Armas de Guerreiro";
                case "hunter_weapons": return "Armas de Caçador";
                case "mage_weapons": return "Armas de Mago";
                case "offhands": return "Secundárias (Off-hand)";
                case "consumables": return "Comidas & Poções";
                case "mounts_materials": return "Montarias & Refinados";
                default: return category;
            }
        }

        public static string GetQualityLabel(int quality)
        {
            switch (quality)
            {
                case 1: return "Normal";
                case 2: return "Bom";
                case 3: return "Excepcional";
                case 4: return "Excelente";
                case 5: return "Obra-Prima";
                default: return "Q" + quality;
            }
        }

        private static bool IsExcludedBody(string body)
        {
            string[] blocked = new string[]
            {
                "NON_TRADABLE", "ARTEFACT", "RUNE", "SOUL", "RELIC", "SHARD", "ESSENCE",
                "QUESTITEM", "FARM_", "SEED", "JOURNAL", "TROPHY", "FURNITURE", "SKILLBOOK",
                "TOKEN", "TREASURE", "LOOTBAG", "CRYSTALLEAGUE", "ARENA", "VANITY", "SKIN",
                "DUMMY", "DEBUG", "TRASH", "FISH_", "GATHERER", "TOOL_"
            };
            for (int i = 0; i < blocked.Length; i++)
            {
                if (body.IndexOf(blocked[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static string ClassifyBody(string body, out bool bmEligible)
        {
            bmEligible = false;

            if (body == "BAG" || body == "BAG_INSIGHT" || body == "CAPE")
            {
                bmEligible = true;
                return "bags_capes";
            }
            if (body.StartsWith("CAPEITEM_", StringComparison.Ordinal))
            {
                bmEligible = false;
                return "bags_capes";
            }
            if (body.StartsWith("HEAD_PLATE_", StringComparison.Ordinal) ||
                body.StartsWith("ARMOR_PLATE_", StringComparison.Ordinal) ||
                body.StartsWith("SHOES_PLATE_", StringComparison.Ordinal))
            {
                bmEligible = body.IndexOf("_ROYAL", StringComparison.Ordinal) < 0;
                return "plate_armor";
            }
            if (body.StartsWith("HEAD_LEATHER_", StringComparison.Ordinal) ||
                body.StartsWith("ARMOR_LEATHER_", StringComparison.Ordinal) ||
                body.StartsWith("SHOES_LEATHER_", StringComparison.Ordinal))
            {
                bmEligible = body.IndexOf("_ROYAL", StringComparison.Ordinal) < 0;
                return "leather_armor";
            }
            if (body.StartsWith("HEAD_CLOTH_", StringComparison.Ordinal) ||
                body.StartsWith("ARMOR_CLOTH_", StringComparison.Ordinal) ||
                body.StartsWith("SHOES_CLOTH_", StringComparison.Ordinal))
            {
                bmEligible = body.IndexOf("_ROYAL", StringComparison.Ordinal) < 0;
                return "cloth_armor";
            }
            if (body.StartsWith("OFF_", StringComparison.Ordinal))
            {
                bmEligible = true;
                return "offhands";
            }
            if (body.StartsWith("MAIN_", StringComparison.Ordinal) || body.StartsWith("2H_", StringComparison.Ordinal))
            {
                bmEligible = true;
                if (ContainsAny(body, new string[] {
                    "FIRESTAFF", "HOLYSTAFF", "ARCANESTAFF", "FROSTSTAFF", "CURSEDSTAFF",
                    "ENIGMATIC", "ICICLESTAFF", "GLACIALSTAFF", "DEMONICSTAFF", "LIFECURSE",
                    "SHADOWCALLER", "SKULLORB", "INFERNOSTAFF", "DIVINESTAFF", "EVENSGAZE"
                }))
                {
                    return "mage_weapons";
                }
                if (ContainsAny(body, new string[] {
                    "BOW", "SPEAR", "PIKE", "GLAIVE", "HARPOON", "TRIDENT",
                    "DAGGER", "CLAWS", "RAPIER", "DEATHGIVERS",
                    "QUARTERSTAFF", "IRONCLAD", "DOUBLEBLADED", "COMBATSTAFF", "TWINSCYTHE", "ROCKSTAFF",
                    "NATURESTAFF", "WILDSTAFF", "DRUIDSTAFF", "SHAPESHIFTER"
                }))
                {
                    return "hunter_weapons";
                }
                return "warrior_weapons";
            }
            if (body.StartsWith("MEAL_", StringComparison.Ordinal) || body.StartsWith("POTION_", StringComparison.Ordinal))
            {
                bmEligible = false;
                return "consumables";
            }
            if (body.StartsWith("MOUNT_", StringComparison.Ordinal) ||
                body.StartsWith("PLANKS", StringComparison.Ordinal) ||
                body.StartsWith("METALBAR", StringComparison.Ordinal) ||
                body.StartsWith("LEATHER", StringComparison.Ordinal) ||
                body.StartsWith("CLOTH", StringComparison.Ordinal) ||
                body.StartsWith("STONEBLOCK", StringComparison.Ordinal))
            {
                bmEligible = false;
                return "mounts_materials";
            }
            return null;
        }

        private static bool ContainsAny(string text, string[] needles)
        {
            for (int i = 0; i < needles.Length; i++)
            {
                if (text.IndexOf(needles[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private static string GetDictString(Dictionary<string, object> dict, string key)
        {
            object val;
            return (dict.TryGetValue(key, out val) && val != null) ? val.ToString().Trim() : null;
        }

        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            ser.RecursionLimit = 64;
            return ser;
        }

        private static List<CatalogItem> BuildFallbackCatalog()
        {
            string[][] seeds = new string[][]
            {
                new string[] { "BAG", "Bolsa", "Bag", "bags_capes", "1" },
                new string[] { "BAG_INSIGHT", "Sacola da Visão", "Satchel of Insight", "bags_capes", "1" },
                new string[] { "CAPE", "Capa", "Cape", "bags_capes", "1" },
                new string[] { "HEAD_PLATE_SET1", "Elmo de Soldado", "Soldier Helmet", "plate_armor", "1" },
                new string[] { "ARMOR_PLATE_SET1", "Armadura de Soldado", "Soldier Armor", "plate_armor", "1" },
                new string[] { "SHOES_PLATE_SET1", "Botas de Soldado", "Soldier Boots", "plate_armor", "1" },
                new string[] { "HEAD_LEATHER_SET1", "Capuz de Mercenário", "Mercenary Hood", "leather_armor", "1" },
                new string[] { "ARMOR_LEATHER_SET1", "Casaco de Mercenário", "Mercenary Jacket", "leather_armor", "1" },
                new string[] { "SHOES_LEATHER_SET1", "Sapatos de Mercenário", "Mercenary Shoes", "leather_armor", "1" },
                new string[] { "HEAD_CLOTH_SET2", "Hábito de Clérigo", "Cleric Cowl", "cloth_armor", "1" },
                new string[] { "ARMOR_CLOTH_SET2", "Robe de Clérigo", "Cleric Robe", "cloth_armor", "1" },
                new string[] { "SHOES_CLOTH_SET2", "Sandálias de Clérigo", "Cleric Sandals", "cloth_armor", "1" },
                new string[] { "MAIN_SWORD", "Espada Larga", "Broadsword", "warrior_weapons", "1" },
                new string[] { "2H_CLAYMORE", "Montante", "Claymore", "warrior_weapons", "1" },
                new string[] { "2H_AXE", "Machadão", "Greataxe", "warrior_weapons", "1" },
                new string[] { "2H_BOW", "Arco", "Bow", "hunter_weapons", "1" },
                new string[] { "MAIN_SPEAR", "Lança", "Spear", "hunter_weapons", "1" },
                new string[] { "MAIN_DAGGER", "Adaga", "Dagger", "hunter_weapons", "1" },
                new string[] { "MAIN_FIRESTAFF", "Cajado de Fogo", "Fire Staff", "mage_weapons", "1" },
                new string[] { "MAIN_HOLYSTAFF", "Cajado Sagrado", "Holy Staff", "mage_weapons", "1" },
                new string[] { "MAIN_CURSEDSTAFF", "Cajado Amaldiçoado", "Cursed Staff", "mage_weapons", "1" },
                new string[] { "OFF_SHIELD", "Escudo", "Shield", "offhands", "1" },
                new string[] { "OFF_TORCH", "Tocha", "Torch", "offhands", "1" },
                new string[] { "OFF_BOOK", "Tomo de Feitiços", "Tome of Spells", "offhands", "1" }
            };

            List<CatalogItem> list = new List<CatalogItem>();
            for (int tier = 4; tier <= 8; tier++)
            {
                for (int ench = 0; ench <= 3; ench++)
                {
                    for (int s = 0; s < seeds.Length; s++)
                    {
                        string body = seeds[s][0];
                        string id = ench == 0
                            ? string.Format("T{0}_{1}", tier, body)
                            : string.Format("T{0}_{1}@{2}", tier, body, ench);
                        string tag = string.Format(" [{0}.{1}]", tier, ench);
                        list.Add(new CatalogItem
                        {
                            Id = id,
                            BaseId = string.Format("T{0}_{1}", tier, body),
                            SearchNamePt = seeds[s][1],
                            SearchNameEn = seeds[s][2],
                            NamePt = seeds[s][1] + tag,
                            NameEn = seeds[s][2] + tag,
                            Category = seeds[s][3],
                            Tier = tier,
                            Enchant = ench,
                            BlackMarketEligible = seeds[s][4] == "1"
                        });
                    }
                }
            }
            return list;
        }
    }
}
