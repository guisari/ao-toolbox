using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AOToolbox.Core;

namespace AOToolbox.Modules.CraftingPlanner
{
    public class CraftingSettings
    {
        public long Budget { get; set; }
        public bool HasPremium { get; set; }
        public bool UseFocus { get; set; }
        public int AvailableFocus { get; set; }
        public int MasteryLevel { get; set; }     // 0 - 100
        public int SpecLevel { get; set; }        // 0 - 100
        public int StationFeePer100 { get; set; }
        public int DailyBonusPercent { get; set; } // 0, 10, 20
        public double CustomRrrPercent { get; set; } // 0 = use official Bonus City formula, >0 = Hideout custom RRR
        public string BuyMaterialsMode { get; set; } // "cheapest_royal" | "craft_city"
        public string SellTargetMode { get; set; }   // "royals_only" | "black_market" | "all_markets"
        public string BuyOrderMode { get; set; }     // "instant" | "order"
        public string SellOrderMode { get; set; }    // "order" | "instant"
        public double MaxAgeHours { get; set; }

        public string[] Groups { get; set; }
        public int[] Tiers { get; set; }
        public int[] Enchants { get; set; }

        public CraftingSettings()
        {
            Budget = 2500000;
            HasPremium = true;
            UseFocus = false;
            AvailableFocus = 10000;
            MasteryLevel = 50;
            SpecLevel = 50;
            StationFeePer100 = 400;
            DailyBonusPercent = 0;
            CustomRrrPercent = 0;
            BuyMaterialsMode = "cheapest_royal";
            SellTargetMode = "all_markets";
            BuyOrderMode = "instant";
            SellOrderMode = "order";
            MaxAgeHours = 12.0;
            Groups = new string[] { "plate", "leather", "cloth", "warrior", "hunter", "mage", "bags_capes_off" };
            Tiers = new int[] { 4, 5, 6, 7, 8 };
            Enchants = new int[] { 0, 1, 2, 3 };
        }
    }

    public class CraftRecipeDef
    {
        public string BaseCode { get; set; }
        public string DefaultPt { get; set; }
        public string GroupKey { get; set; }
        public string GroupLabel { get; set; }
        public string BonusCity { get; set; }
        public string Mat1Code { get; set; }
        public int Mat1Qty { get; set; }
        public string Mat2Code { get; set; }
        public int Mat2Qty { get; set; }
    }

    public class CraftingRecipeInstance
    {
        public string ItemId { get; set; }
        public string NamePt { get; set; }
        public string SearchNamePt { get; set; }
        public string GroupKey { get; set; }
        public string GroupLabel { get; set; }
        public string BonusCity { get; set; }
        public int Tier { get; set; }
        public int Enchant { get; set; }

        public string Mat1Id { get; set; }
        public string Mat1Label { get; set; }
        public int Mat1Qty { get; set; }

        public string Mat2Id { get; set; }
        public string Mat2Label { get; set; }
        public int Mat2Qty { get; set; }

        public int TotalMatUnits { get { return Mat1Qty + Mat2Qty; } }
        public double BaseFocus { get; set; }
        public double ItemValue { get; set; }
    }

    public class CraftingResultRow
    {
        public CraftingRecipeInstance Recipe { get; set; }
        public AsyncItemIcon Icon { get; set; }

        public string CraftCity { get; set; }
        public double RrrPercent { get; set; }

        public string Mat1BuyCity { get; set; }
        public long Mat1UnitPrice { get; set; }
        public string Mat2BuyCity { get; set; }
        public long Mat2UnitPrice { get; set; }

        public long GrossMaterialsCost { get; set; }
        public long NetMaterialsCost { get; set; }
        public long StationFee { get; set; }
        public long TotalCraftCost { get; set; }

        public string SellMarket { get; set; }
        public string SellMethodLabel { get; set; }
        public long GrossSellPrice { get; set; }
        public long NetSellRevenue { get; set; }
        public int SellAgeMins { get; set; }

        public long NetProfitPerItem { get; set; }
        public double RoiPercent { get; set; }
        public double FocusPerItem { get; set; }
        public double SilverPerFocus { get; set; }

        public int BatchQty { get; set; }
        public long BatchInvestment { get; set; }
        public long BatchNetProfit { get; set; }

        // Display bindings
        public string ItemTitle { get { return Recipe.NamePt; } }
        public string CraftCitySub { get { return string.Format("Craftar em {0} (RRR {1:0.0}%)", CraftCity, RrrPercent); } }
        public string MaterialsSummary
        {
            get
            {
                if (string.IsNullOrEmpty(Recipe.Mat2Id) || Recipe.Mat2Qty <= 0)
                {
                    return string.Format(FormatHelpers.PtBr, "{0}x {1} ({2}: {3:N0})",
                        Recipe.Mat1Qty, Recipe.Mat1Label, Mat1BuyCity, Mat1UnitPrice);
                }
                return string.Format(FormatHelpers.PtBr, "{0}x {1} ({2}: {3:N0}) + {4}x {5} ({6}: {7:N0})",
                    Recipe.Mat1Qty, Recipe.Mat1Label, Mat1BuyCity, Mat1UnitPrice,
                    Recipe.Mat2Qty, Recipe.Mat2Label, Mat2BuyCity, Mat2UnitPrice);
            }
        }
        public string TotalCostText { get { return TotalCraftCost.ToString("N0", FormatHelpers.PtBr); } }
        public string FeeSubText { get { return string.Format(FormatHelpers.PtBr, "Taxa est.: {0:N0}", StationFee); } }
        public string SellMainText
        {
            get
            {
                string mkt = SellMarket == "Black Market" ? "Mercado Negro" : SellMarket;
                return string.Format(FormatHelpers.PtBr, "{0} • {1:N0}", mkt, GrossSellPrice);
            }
        }
        public string SellSubText { get { return string.Format(FormatHelpers.PtBr, "Líq: {0:N0} ({1})", NetSellRevenue, FormatHelpers.FormatAge(SellAgeMins)); } }
        public string UnitProfitText { get { return (NetProfitPerItem >= 0 ? "+" : "") + NetProfitPerItem.ToString("N0", FormatHelpers.PtBr); } }
        public string RoiText { get { return string.Format(FormatHelpers.PtBr, "{0:+0.0;-0.0;0.0}%", RoiPercent); } }
        public string FocusMainText { get { return FocusPerItem > 0 ? string.Format(FormatHelpers.PtBr, "{0:+0;-0;0} prata/foco", Math.Round(SilverPerFocus)) : "Sem foco"; } }
        public string FocusSubText { get { return FocusPerItem > 0 ? string.Format(FormatHelpers.PtBr, "{0:0} foco/item", FocusPerItem) : "—"; } }
        public string BatchSummaryText { get { return string.Format(FormatHelpers.PtBr, "{0:N0}x → +{1:N0}", BatchQty, BatchNetProfit); } }
    }

    public class CraftingScanOutput
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public bool UsedCache { get; set; }
        public long ElapsedMs { get; set; }
        public List<CraftingResultRow> Rows { get; set; }

        public CraftingScanOutput()
        {
            Rows = new List<CraftingResultRow>();
        }
    }

    public class CraftingEngine
    {
        private static readonly string[] SafeRoyals = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford"
        };

        private static readonly string[] AllFetchLocations = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford", "Brecilien", "Caerleon", "Black Market"
        };

        private readonly AppServices _services;
        private readonly List<CraftingRecipeInstance> _recipes;

        public CraftingEngine(AppServices services)
        {
            _services = services;
            _recipes = BuildAllCraftingInstances();
        }

        public CraftingScanOutput Calculate(CraftingSettings cfg, bool forceRefresh)
        {
            Stopwatch sw = Stopwatch.StartNew();
            CraftingScanOutput output = new CraftingScanOutput();

            try
            {
                HashSet<string> grpSet = new HashSet<string>(cfg.Groups ?? new string[0], StringComparer.OrdinalIgnoreCase);
                HashSet<int> tierSet = new HashSet<int>(cfg.Tiers ?? new int[] { 4, 5, 6, 7, 8 });
                HashSet<int> enchSet = new HashSet<int>(cfg.Enchants ?? new int[] { 0, 1, 2, 3 });

                List<CraftingRecipeInstance> selected = _recipes
                    .Where(r => grpSet.Contains(r.GroupKey) && tierSet.Contains(r.Tier) && enchSet.Contains(r.Enchant))
                    .ToList();

                if (selected.Count == 0)
                {
                    output.Ok = true;
                    sw.Stop();
                    output.ElapsedMs = sw.ElapsedMilliseconds;
                    return output;
                }

                HashSet<string> itemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < selected.Count; i++)
                {
                    itemIds.Add(selected[i].ItemId);
                    itemIds.Add(selected[i].Mat1Id);
                    if (!string.IsNullOrEmpty(selected[i].Mat2Id)) itemIds.Add(selected[i].Mat2Id);
                }

                bool usedCache;
                List<MarketPriceEntry> rawEntries = _services.Market.FetchPrices(
                    itemIds, AllFetchLocations, new int[] { 1, 2 }, forceRefresh, out usedCache);
                output.UsedCache = usedCache;

                Dictionary<string, List<MarketPriceEntry>> index = AmericasMarketClient.IndexByItemId(rawEntries);

                double rrr;
                if (cfg.CustomRrrPercent > 0 && cfg.CustomRrrPercent < 80)
                {
                    rrr = cfg.CustomRrrPercent / 100.0;
                }
                else
                {
                    // Official Royal City Bonus (+18% base + 15% specialty = 33% -> 24.81% RRR; +59% Focus -> 92% -> 47.92% RRR)
                    double bonus = 0.18 + 0.15 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0);
                    rrr = bonus / (1.0 + bonus);
                }
                double netMatFactor = 1.0 - rrr;

                string[] sellMarkets;
                if (string.Equals(cfg.SellTargetMode, "royals_only", StringComparison.OrdinalIgnoreCase))
                {
                    sellMarkets = SafeRoyals;
                }
                else if (string.Equals(cfg.SellTargetMode, "black_market", StringComparison.OrdinalIgnoreCase))
                {
                    sellMarkets = new string[] { "Black Market" };
                }
                else
                {
                    sellMarkets = new string[] { "Black Market", "Caerleon", "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
                }

                int totalFocusEff = (ClampSpec(cfg.MasteryLevel) * 30) + (ClampSpec(cfg.SpecLevel) * 280);
                List<CraftingResultRow> rows = new List<CraftingResultRow>();

                for (int i = 0; i < selected.Count; i++)
                {
                    CraftingRecipeInstance rec = selected[i];

                    // Resolve official PT-BR name from CatalogManager if loaded
                    CatalogItem cat = _services.Catalog.GetById(rec.ItemId);
                    if (cat != null && !string.IsNullOrEmpty(cat.NamePt))
                    {
                        rec.NamePt = cat.NamePt;
                        rec.SearchNamePt = cat.SearchNamePt;
                    }

                    string craftCity = cfg.CustomRrrPercent > 0 ? "Hideout / Custom" : rec.BonusCity;
                    IEnumerable<string> buyCities = string.Equals(cfg.BuyMaterialsMode, "craft_city", StringComparison.OrdinalIgnoreCase) && SafeRoyals.Contains(rec.BonusCity)
                        ? new string[] { rec.BonusCity }
                        : SafeRoyals;

                    long m1Price;
                    string m1City;
                    int m1Age;
                    if (!AmericasMarketClient.TryGetBestBuy(index, rec.Mat1Id, buyCities, cfg.BuyOrderMode, cfg.MaxAgeHours,
                        out m1Price, out m1City, out m1Age))
                    {
                        continue;
                    }

                    long m2Price = 0;
                    string m2City = "";
                    int m2Age = 0;
                    if (!string.IsNullOrEmpty(rec.Mat2Id) && rec.Mat2Qty > 0)
                    {
                        if (!AmericasMarketClient.TryGetBestBuy(index, rec.Mat2Id, buyCities, cfg.BuyOrderMode, cfg.MaxAgeHours,
                            out m2Price, out m2City, out m2Age))
                        {
                            continue;
                        }
                    }

                    long grossSell;
                    long netSell;
                    string sellCity;
                    string sellMethodLbl;
                    int sellAge;
                    if (!AmericasMarketClient.TryGetBestNetSale(index, rec.ItemId, sellMarkets, cfg.SellOrderMode, cfg.HasPremium, cfg.MaxAgeHours,
                        out grossSell, out netSell, out sellCity, out sellMethodLbl, out sellAge))
                    {
                        continue;
                    }

                    long grossMats = (rec.Mat1Qty * m1Price) + (rec.Mat2Qty * m2Price);
                    long netMats = (long)Math.Round(grossMats * netMatFactor);
                    long fee = (long)Math.Round(rec.ItemValue * 0.1125 * (cfg.StationFeePer100 / 100.0));
                    long totalCost = netMats + fee;
                    long profit = netSell - totalCost;
                    double roi = totalCost > 0 ? (profit * 100.0) / totalCost : 0.0;

                    double focusPerItem = 0;
                    double silverPerFocus = 0;
                    if (cfg.UseFocus)
                    {
                        focusPerItem = Math.Max(1.0, rec.BaseFocus * Math.Pow(0.5, totalFocusEff / 10000.0));
                        silverPerFocus = profit / focusPerItem;
                    }

                    int maxByBudget = (cfg.Budget > 0 && totalCost > 0) ? (int)Math.Min(5000L, cfg.Budget / totalCost) : 0;
                    int maxByFocus = (cfg.UseFocus && cfg.AvailableFocus > 0 && focusPerItem > 0)
                        ? (int)Math.Floor(cfg.AvailableFocus / focusPerItem)
                        : maxByBudget;
                    int batchQty = Math.Max(0, Math.Min(maxByBudget, maxByFocus));

                    rows.Add(new CraftingResultRow
                    {
                        Recipe = rec,
                        Icon = _services.Icons.GetIcon(rec.ItemId, 1, AmericasMarketClient.BuildIconUrl(rec.ItemId, 1)),
                        CraftCity = craftCity,
                        RrrPercent = Math.Round(rrr * 100.0, 1),
                        Mat1BuyCity = m1City,
                        Mat1UnitPrice = m1Price,
                        Mat2BuyCity = m2City,
                        Mat2UnitPrice = m2Price,
                        GrossMaterialsCost = grossMats,
                        NetMaterialsCost = netMats,
                        StationFee = fee,
                        TotalCraftCost = totalCost,
                        SellMarket = sellCity,
                        SellMethodLabel = sellMethodLbl,
                        GrossSellPrice = grossSell,
                        NetSellRevenue = netSell,
                        SellAgeMins = sellAge,
                        NetProfitPerItem = profit,
                        RoiPercent = Math.Round(roi, 1),
                        FocusPerItem = Math.Round(focusPerItem, 1),
                        SilverPerFocus = Math.Round(silverPerFocus, 1),
                        BatchQty = batchQty,
                        BatchInvestment = batchQty * totalCost,
                        BatchNetProfit = batchQty * profit
                    });
                }

                if (cfg.UseFocus)
                {
                    rows.Sort((a, b) => b.SilverPerFocus.CompareTo(a.SilverPerFocus));
                }
                else
                {
                    rows.Sort((a, b) => b.RoiPercent.CompareTo(a.RoiPercent));
                }

                output.Rows = rows;
                output.Ok = true;
            }
            catch (Exception ex)
            {
                output.Ok = false;
                output.Error = ex.Message;
            }

            sw.Stop();
            output.ElapsedMs = sw.ElapsedMilliseconds;
            return output;
        }

        private static int ClampSpec(int v)
        {
            return v < 0 ? 0 : (v > 120 ? 120 : v);
        }

        private static List<CraftingRecipeInstance> BuildAllCraftingInstances()
        {
            CraftRecipeDef[] defs = new CraftRecipeDef[]
            {
                // Plate Armor
                Def("HEAD_PLATE_SET1", "Elmo de Soldado", "plate", "Placa", "Fort Sterling", "METALBAR", 8, null, 0),
                Def("ARMOR_PLATE_SET1", "Armadura de Soldado", "plate", "Placa", "Bridgewatch", "METALBAR", 16, null, 0),
                Def("SHOES_PLATE_SET1", "Botas de Soldado", "plate", "Placa", "Martlock", "METALBAR", 8, null, 0),
                Def("HEAD_PLATE_SET2", "Elmo de Cavaleiro", "plate", "Placa", "Fort Sterling", "METALBAR", 8, null, 0),
                Def("ARMOR_PLATE_SET2", "Armadura de Cavaleiro", "plate", "Placa", "Bridgewatch", "METALBAR", 16, null, 0),
                Def("SHOES_PLATE_SET2", "Botas de Cavaleiro", "plate", "Placa", "Martlock", "METALBAR", 8, null, 0),
                Def("HEAD_PLATE_SET3", "Elmo de Guardião", "plate", "Placa", "Fort Sterling", "METALBAR", 8, null, 0),
                Def("ARMOR_PLATE_SET3", "Armadura de Guardião", "plate", "Placa", "Bridgewatch", "METALBAR", 16, null, 0),
                Def("SHOES_PLATE_SET3", "Botas de Guardião", "plate", "Placa", "Martlock", "METALBAR", 8, null, 0),

                // Leather Armor
                Def("HEAD_LEATHER_SET1", "Capuz de Mercenário", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),
                Def("ARMOR_LEATHER_SET1", "Casaco de Mercenário", "leather", "Couro", "Thetford", "LEATHER", 16, null, 0),
                Def("SHOES_LEATHER_SET1", "Sapatos de Mercenário", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),
                Def("HEAD_LEATHER_SET2", "Capuz de Caçador", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),
                Def("ARMOR_LEATHER_SET2", "Casaco de Caçador", "leather", "Couro", "Thetford", "LEATHER", 16, null, 0),
                Def("SHOES_LEATHER_SET2", "Sapatos de Caçador", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),
                Def("HEAD_LEATHER_SET3", "Capuz de Assassino", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),
                Def("ARMOR_LEATHER_SET3", "Casaco de Assassino", "leather", "Couro", "Thetford", "LEATHER", 16, null, 0),
                Def("SHOES_LEATHER_SET3", "Sapatos de Assassino", "leather", "Couro", "Lymhurst", "LEATHER", 8, null, 0),

                // Cloth Armor
                Def("HEAD_CLOTH_SET1", "Hábito de Erudito", "cloth", "Tecido", "Thetford", "CLOTH", 8, null, 0),
                Def("ARMOR_CLOTH_SET1", "Robe de Erudito", "cloth", "Tecido", "Fort Sterling", "CLOTH", 16, null, 0),
                Def("SHOES_CLOTH_SET1", "Sandálias de Erudito", "cloth", "Tecido", "Bridgewatch", "CLOTH", 8, null, 0),
                Def("HEAD_CLOTH_SET2", "Hábito de Clérigo", "cloth", "Tecido", "Thetford", "CLOTH", 8, null, 0),
                Def("ARMOR_CLOTH_SET2", "Robe de Clérigo", "cloth", "Tecido", "Fort Sterling", "CLOTH", 16, null, 0),
                Def("SHOES_CLOTH_SET2", "Sandálias de Clérigo", "cloth", "Tecido", "Bridgewatch", "CLOTH", 8, null, 0),
                Def("HEAD_CLOTH_SET3", "Hábito de Mago", "cloth", "Tecido", "Thetford", "CLOTH", 8, null, 0),
                Def("ARMOR_CLOTH_SET3", "Robe de Mago", "cloth", "Tecido", "Fort Sterling", "CLOTH", 16, null, 0),
                Def("SHOES_CLOTH_SET3", "Sandálias de Mago", "cloth", "Tecido", "Bridgewatch", "CLOTH", 8, null, 0),

                // Warrior Weapons
                Def("MAIN_SWORD", "Espada Larga", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", 16, "LEATHER", 8),
                Def("2H_CLAYMORE", "Montante", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", 20, "LEATHER", 12),
                Def("2H_DUALSWORD", "Espadas Duplas", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", 20, "LEATHER", 12),
                Def("MAIN_AXE", "Machado de Guerra", "warrior", "Armas Guerreiro", "Martlock", "METALBAR", 16, "PLANKS", 8),
                Def("2H_AXE", "Machadão", "warrior", "Armas Guerreiro", "Martlock", "METALBAR", 20, "PLANKS", 12),
                Def("2H_HALBERD", "Alabarda", "warrior", "Armas Guerreiro", "Martlock", "PLANKS", 20, "METALBAR", 12),
                Def("MAIN_MACE", "Maça", "warrior", "Armas Guerreiro", "Thetford", "METALBAR", 16, "CLOTH", 8),
                Def("2H_MACE", "Maça Pesada", "warrior", "Armas Guerreiro", "Thetford", "METALBAR", 20, "CLOTH", 12),
                Def("MAIN_HAMMER", "Martelo", "warrior", "Armas Guerreiro", "Fort Sterling", "METALBAR", 24, null, 0),
                Def("2H_POLEHAMMER", "Martelo de Batalha", "warrior", "Armas Guerreiro", "Fort Sterling", "METALBAR", 20, "CLOTH", 12),
                Def("2H_CROSSBOW", "Besta", "warrior", "Armas Guerreiro", "Bridgewatch", "PLANKS", 20, "METALBAR", 12),
                Def("MAIN_1HCROSSBOW", "Besta Leve", "warrior", "Armas Guerreiro", "Bridgewatch", "PLANKS", 16, "METALBAR", 8),
                Def("2H_KNUCKLES_SET1", "Luvas de Lutador", "warrior", "Armas Guerreiro", "Caerleon", "LEATHER", 12, "METALBAR", 20),

                // Hunter Weapons
                Def("2H_BOW", "Arco", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", 32, null, 0),
                Def("2H_WARBOW", "Arco de Guerra", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", 32, null, 0),
                Def("2H_LONGBOW", "Arco Longo", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", 32, null, 0),
                Def("MAIN_SPEAR", "Lança", "hunter", "Armas Caçador", "Fort Sterling", "PLANKS", 16, "METALBAR", 8),
                Def("2H_PIKE", "Pique", "hunter", "Armas Caçador", "Fort Sterling", "PLANKS", 20, "METALBAR", 12),
                Def("2H_GLAIVE", "Glaive", "hunter", "Armas Caçador", "Fort Sterling", "METALBAR", 20, "PLANKS", 12),
                Def("MAIN_DAGGER", "Adaga", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", 12, "LEATHER", 12),
                Def("2H_DAGGERPAIR", "Par de Adagas", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", 16, "LEATHER", 16),
                Def("2H_CLAWS", "Garras", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", 12, "LEATHER", 20),
                Def("2H_QUARTERSTAFF", "Bordão", "hunter", "Armas Caçador", "Martlock", "LEATHER", 20, "METALBAR", 12),
                Def("2H_DOUBLEBLADEDSTAFF", "Bordão Duplo", "hunter", "Armas Caçador", "Martlock", "LEATHER", 20, "METALBAR", 12),
                Def("MAIN_NATURESTAFF", "Cajado da Natureza", "hunter", "Armas Caçador", "Thetford", "PLANKS", 16, "CLOTH", 8),
                Def("2H_WILDSTAFF", "Cajado Selvagem", "hunter", "Armas Caçador", "Thetford", "PLANKS", 20, "CLOTH", 12),

                // Mage Weapons
                Def("MAIN_FIRESTAFF", "Cajado de Fogo", "mage", "Armas Mago", "Thetford", "PLANKS", 16, "METALBAR", 8),
                Def("2H_FIRESTAFF", "Cajado de Fogo Grande", "mage", "Armas Mago", "Thetford", "PLANKS", 20, "METALBAR", 12),
                Def("MAIN_HOLYSTAFF", "Cajado Sagrado", "mage", "Armas Mago", "Fort Sterling", "PLANKS", 16, "CLOTH", 8),
                Def("2H_HOLYSTAFF", "Cajado Sagrado Grande", "mage", "Armas Mago", "Fort Sterling", "PLANKS", 20, "CLOTH", 12),
                Def("MAIN_ARCANESTAFF", "Cajado Arcano", "mage", "Armas Mago", "Lymhurst", "PLANKS", 16, "METALBAR", 8),
                Def("MAIN_FROSTSTAFF", "Cajado de Gelo", "mage", "Armas Mago", "Martlock", "PLANKS", 16, "METALBAR", 8),
                Def("MAIN_CURSEDSTAFF", "Cajado Amaldiçoado", "mage", "Armas Mago", "Bridgewatch", "PLANKS", 16, "METALBAR", 8),

                // Bags, Capes, Offhands
                Def("BAG", "Bolsa", "bags_capes_off", "Bolsas, Capas & Secund.", "Brecilien", "CLOTH", 8, "LEATHER", 8),
                Def("CAPE", "Capa", "bags_capes_off", "Bolsas, Capas & Secund.", "Brecilien", "CLOTH", 4, "LEATHER", 4),
                Def("OFF_SHIELD", "Escudo", "bags_capes_off", "Bolsas, Capas & Secund.", "Martlock", "PLANKS", 4, "METALBAR", 4),
                Def("OFF_TORCH", "Tocha", "bags_capes_off", "Bolsas, Capas & Secund.", "Martlock", "PLANKS", 4, "CLOTH", 4),
                Def("OFF_BOOK", "Tomo de Feitiços", "bags_capes_off", "Bolsas, Capas & Secund.", "Martlock", "CLOTH", 4, "LEATHER", 4)
            };

            double[] unitMatFocusByTier = new double[] { 0, 0, 0, 0, 15.0, 26.0, 45.5, 79.5, 139.0 };
            double[] unitMatItemValByTier = new double[] { 0, 0, 0, 0, 16.0, 32.0, 64.0, 128.0, 256.0 };

            List<CraftingRecipeInstance> list = new List<CraftingRecipeInstance>();
            for (int tier = 4; tier <= 8; tier++)
            {
                for (int ench = 0; ench <= 3; ench++)
                {
                    for (int d = 0; d < defs.Length; d++)
                    {
                        CraftRecipeDef def = defs[d];
                        string itemId = ench == 0
                            ? string.Format("T{0}_{1}", tier, def.BaseCode)
                            : string.Format("T{0}_{1}@{2}", tier, def.BaseCode, ench);

                        int totalUnits = def.Mat1Qty + def.Mat2Qty;
                        double enchFocusMult = Math.Pow(1.75, ench);
                        double enchValMult = Math.Pow(2.0, ench);

                        list.Add(new CraftingRecipeInstance
                        {
                            ItemId = itemId,
                            NamePt = string.Format("{0} [{1}.{2}]", def.DefaultPt, tier, ench),
                            SearchNamePt = def.DefaultPt,
                            GroupKey = def.GroupKey,
                            GroupLabel = def.GroupLabel,
                            BonusCity = def.BonusCity,
                            Tier = tier,
                            Enchant = ench,
                            Mat1Id = BuildRefinedId(tier, def.Mat1Code, ench),
                            Mat1Label = GetMaterialNamePt(def.Mat1Code) + string.Format(" {0}.{1}", tier, ench),
                            Mat1Qty = def.Mat1Qty,
                            Mat2Id = string.IsNullOrEmpty(def.Mat2Code) ? null : BuildRefinedId(tier, def.Mat2Code, ench),
                            Mat2Label = string.IsNullOrEmpty(def.Mat2Code) ? "" : GetMaterialNamePt(def.Mat2Code) + string.Format(" {0}.{1}", tier, ench),
                            Mat2Qty = def.Mat2Qty,
                            BaseFocus = Math.Round(totalUnits * unitMatFocusByTier[tier] * enchFocusMult, 1),
                            ItemValue = totalUnits * unitMatItemValByTier[tier] * enchValMult
                        });
                    }
                }
            }
            return list;
        }

        private static CraftRecipeDef Def(
            string code, string pt, string grpKey, string grpLbl, string city,
            string m1, int q1, string m2, int q2)
        {
            return new CraftRecipeDef
            {
                BaseCode = code,
                DefaultPt = pt,
                GroupKey = grpKey,
                GroupLabel = grpLbl,
                BonusCity = city,
                Mat1Code = m1,
                Mat1Qty = q1,
                Mat2Code = m2,
                Mat2Qty = q2
            };
        }

        private static string BuildRefinedId(int tier, string code, int ench)
        {
            return ench == 0
                ? string.Format("T{0}_{1}", tier, code)
                : string.Format("T{0}_{1}_LEVEL{2}@{2}", tier, code, ench);
        }

        private static string GetMaterialNamePt(string code)
        {
            switch (code)
            {
                case "PLANKS": return "Tábuas";
                case "METALBAR": return "Barras";
                case "LEATHER": return "Couros";
                case "CLOTH": return "Tecidos";
                default: return code;
            }
        }
    }
}
