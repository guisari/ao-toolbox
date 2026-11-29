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
        public int MasteryLevel { get; set; }
        public int SpecLevel { get; set; }
        public int StationFeePer100 { get; set; }
        public int DailyBonusPercent { get; set; }
        public double CustomRrrPercent { get; set; }
        public string BuyMaterialsMode { get; set; }
        public string SellTargetMode { get; set; }
        public string BuyOrderMode { get; set; }
        public string SellOrderMode { get; set; }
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
            Groups = new string[] { "plate", "leather", "cloth", "warrior", "hunter", "mage", "bags_capes_off", "consumables" };
            Tiers = new int[] { 4, 5, 6, 7, 8 };
            Enchants = new int[] { 0, 1, 2, 3 };
        }
    }

    public class RecipeIngredient
    {
        public string ItemId { get; set; }
        public string LabelPt { get; set; }
        public int QtyPerCraft { get; set; }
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
        public int OutputPerCraft { get; set; }
        public bool CanSellBlackMarket { get; set; }
        public List<RecipeIngredient> Ingredients { get; set; }
        public double BaseFocusPerCraft { get; set; }
        public double ItemValuePerCraft { get; set; }

        public CraftingRecipeInstance()
        {
            OutputPerCraft = 1;
            CanSellBlackMarket = true;
            Ingredients = new List<RecipeIngredient>();
        }
    }

    public class ResolvedIngredientBuy
    {
        public RecipeIngredient Ingredient { get; set; }
        public string BuyCity { get; set; }
        public long UnitPrice { get; set; }
    }

    public class CraftingResultRow
    {
        public CraftingRecipeInstance Recipe { get; set; }
        public AsyncItemIcon Icon { get; set; }
        public List<ResolvedIngredientBuy> ResolvedIngredients { get; set; }

        public string CraftCity { get; set; }
        public double RrrPercent { get; set; }

        public long GrossMaterialsPerOutput { get; set; }
        public long NetMaterialsPerOutput { get; set; }
        public long StationFeePerOutput { get; set; }
        public long TotalCraftCost { get; set; }

        public string SellMarket { get; set; }
        public string SellMarketDisplay { get { return SellMarket == "Black Market" ? "Mercado Negro" : SellMarket; } }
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

        public string ItemTitle { get { return Recipe.NamePt; } }
        public string GroupLabel { get { return Recipe.GroupLabel; } }
        public string MaterialsSummary
        {
            get
            {
                if (ResolvedIngredients == null || ResolvedIngredients.Count == 0) return "";
                List<string> parts = new List<string>(ResolvedIngredients.Count);
                for (int i = 0; i < ResolvedIngredients.Count; i++)
                {
                    ResolvedIngredientBuy ri = ResolvedIngredients[i];
                    parts.Add(string.Format(FormatHelpers.PtBr, "{0}x {1} ({2}: {3:N0})",
                        ri.Ingredient.QtyPerCraft, ri.Ingredient.LabelPt, ri.BuyCity, ri.UnitPrice));
                }
                string suffix = Recipe.OutputPerCraft > 1 ? string.Format(" → rende {0} un.", Recipe.OutputPerCraft) : "";
                return string.Join(" + ", parts) + suffix;
            }
        }
        public string TotalCostText { get { return TotalCraftCost.ToString("N0", FormatHelpers.PtBr); } }
        public string FeeSubText { get { return string.Format(FormatHelpers.PtBr, "Taxa est.: {0:N0}", StationFeePerOutput); } }
        public string SellSubText { get { return string.Format(FormatHelpers.PtBr, "Líq: {0:N0} ({1})", NetSellRevenue, FormatHelpers.FormatAge(SellAgeMins)); } }
        public string UnitProfitText { get { return (NetProfitPerItem >= 0 ? "+" : "") + NetProfitPerItem.ToString("N0", FormatHelpers.PtBr); } }
        public string RoiText { get { return string.Format(FormatHelpers.PtBr, "{0:+0.0;-0.0;0.0}%", RoiPercent); } }
        public string FocusMainText { get { return FocusPerItem > 0 ? string.Format(FormatHelpers.PtBr, "{0:+0;-0;0} prata/foco", Math.Round(SilverPerFocus)) : "Sem foco"; } }
        public string FocusSubText { get { return FocusPerItem > 0 ? string.Format(FormatHelpers.PtBr, "{0:0.0} foco/un.", FocusPerItem) : "—"; } }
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
                    for (int m = 0; m < selected[i].Ingredients.Count; m++)
                    {
                        itemIds.Add(selected[i].Ingredients[m].ItemId);
                    }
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
                    double bonus = 0.18 + 0.15 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0);
                    rrr = bonus / (1.0 + bonus);
                }
                double netMatFactor = 1.0 - rrr;

                string[] equipSellMarkets;
                if (string.Equals(cfg.SellTargetMode, "royals_only", StringComparison.OrdinalIgnoreCase))
                {
                    equipSellMarkets = SafeRoyals;
                }
                else if (string.Equals(cfg.SellTargetMode, "black_market", StringComparison.OrdinalIgnoreCase))
                {
                    equipSellMarkets = new string[] { "Black Market" };
                }
                else
                {
                    equipSellMarkets = new string[] { "Black Market", "Caerleon", "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
                }

                string[] consumableSellMarkets = string.Equals(cfg.SellTargetMode, "royals_only", StringComparison.OrdinalIgnoreCase)
                    ? SafeRoyals
                    : new string[] { "Caerleon", "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford", "Brecilien" };

                int totalFocusEff = (ClampSpec(cfg.MasteryLevel) * 30) + (ClampSpec(cfg.SpecLevel) * 280);
                List<CraftingResultRow> rows = new List<CraftingResultRow>();

                for (int i = 0; i < selected.Count; i++)
                {
                    CraftingRecipeInstance rec = selected[i];
                    if (!rec.CanSellBlackMarket && string.Equals(cfg.SellTargetMode, "black_market", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    CatalogItem cat = _services.Catalog.GetById(rec.ItemId);
                    if (cat != null && !string.IsNullOrEmpty(cat.NamePt))
                    {
                        rec.NamePt = cat.NamePt;
                        rec.SearchNamePt = cat.SearchNamePt;
                    }

                    string craftCity = cfg.CustomRrrPercent > 0 ? "Hideout / Custom" : rec.BonusCity;
                    IEnumerable<string> buyCities = string.Equals(cfg.BuyMaterialsMode, "craft_city", StringComparison.OrdinalIgnoreCase) && SafeRoyals.Contains(rec.BonusCity)
                        ? new string[] { rec.BonusCity }
                        : new string[] { "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford", "Caerleon" };

                    List<ResolvedIngredientBuy> resolved = new List<ResolvedIngredientBuy>(rec.Ingredients.Count);
                    long grossCraftMats = 0;
                    bool missingPrice = false;

                    for (int m = 0; m < rec.Ingredients.Count; m++)
                    {
                        RecipeIngredient ing = rec.Ingredients[m];
                        long mPrice;
                        string mCity;
                        int mAge;
                        if (!AmericasMarketClient.TryGetBestBuy(index, ing.ItemId, buyCities, cfg.BuyOrderMode, cfg.MaxAgeHours,
                            out mPrice, out mCity, out mAge))
                        {
                            missingPrice = true;
                            break;
                        }
                        resolved.Add(new ResolvedIngredientBuy
                        {
                            Ingredient = ing,
                            BuyCity = mCity,
                            UnitPrice = mPrice
                        });
                        grossCraftMats += ing.QtyPerCraft * mPrice;
                    }

                    if (missingPrice) continue;

                    string[] allowedDest = rec.CanSellBlackMarket ? equipSellMarkets : consumableSellMarkets;
                    long grossSell;
                    long netSell;
                    string sellCity;
                    string sellMethodLbl;
                    int sellAge;
                    if (!AmericasMarketClient.TryGetBestNetSale(index, rec.ItemId, allowedDest, cfg.SellOrderMode, cfg.HasPremium, cfg.MaxAgeHours,
                        out grossSell, out netSell, out sellCity, out sellMethodLbl, out sellAge))
                    {
                        continue;
                    }

                    int outCount = Math.Max(1, rec.OutputPerCraft);
                    long grossPerOut = (long)Math.Round((double)grossCraftMats / outCount);
                    long netMatsPerOut = (long)Math.Round((grossCraftMats * netMatFactor) / outCount);
                    long feePerOut = (long)Math.Round((rec.ItemValuePerCraft * 0.1125 * (cfg.StationFeePer100 / 100.0)) / outCount);
                    long totalCost = netMatsPerOut + feePerOut;
                    long profit = netSell - totalCost;
                    double roi = totalCost > 0 ? (profit * 100.0) / totalCost : 0.0;

                    double focusPerItem = 0;
                    double silverPerFocus = 0;
                    if (cfg.UseFocus)
                    {
                        double focusCraft = Math.Max(1.0, rec.BaseFocusPerCraft * Math.Pow(0.5, totalFocusEff / 10000.0));
                        focusPerItem = focusCraft / outCount;
                        silverPerFocus = profit / focusPerItem;
                    }

                    int maxByBudget = (cfg.Budget > 0 && totalCost > 0) ? (int)Math.Min(10000L, cfg.Budget / totalCost) : 0;
                    int maxByFocus = (cfg.UseFocus && cfg.AvailableFocus > 0 && focusPerItem > 0)
                        ? (int)Math.Floor(cfg.AvailableFocus / focusPerItem)
                        : maxByBudget;
                    int batchQty = Math.Max(0, Math.Min(maxByBudget, maxByFocus));

                    rows.Add(new CraftingResultRow
                    {
                        Recipe = rec,
                        Icon = _services.Icons.GetIcon(rec.ItemId, 1, AmericasMarketClient.BuildIconUrl(rec.ItemId, 1)),
                        ResolvedIngredients = resolved,
                        CraftCity = craftCity,
                        RrrPercent = Math.Round(rrr * 100.0, 1),
                        GrossMaterialsPerOutput = grossPerOut,
                        NetMaterialsPerOutput = netMatsPerOut,
                        StationFeePerOutput = feePerOut,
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
            string[][] eqDefs = new string[][]
            {
                // Plate
                new string[] { "HEAD_PLATE_SET1", "Elmo de Soldado", "plate", "Placa", "Fort Sterling", "METALBAR", "8", "", "0" },
                new string[] { "ARMOR_PLATE_SET1", "Armadura de Soldado", "plate", "Placa", "Bridgewatch", "METALBAR", "16", "", "0" },
                new string[] { "SHOES_PLATE_SET1", "Botas de Soldado", "plate", "Placa", "Martlock", "METALBAR", "8", "", "0" },
                new string[] { "HEAD_PLATE_SET2", "Elmo de Cavaleiro", "plate", "Placa", "Fort Sterling", "METALBAR", "8", "", "0" },
                new string[] { "ARMOR_PLATE_SET2", "Armadura de Cavaleiro", "plate", "Placa", "Bridgewatch", "METALBAR", "16", "", "0" },
                new string[] { "SHOES_PLATE_SET2", "Botas de Cavaleiro", "plate", "Placa", "Martlock", "METALBAR", "8", "", "0" },
                new string[] { "HEAD_PLATE_SET3", "Elmo de Guardião", "plate", "Placa", "Fort Sterling", "METALBAR", "8", "", "0" },
                new string[] { "ARMOR_PLATE_SET3", "Armadura de Guardião", "plate", "Placa", "Bridgewatch", "METALBAR", "16", "", "0" },
                new string[] { "SHOES_PLATE_SET3", "Botas de Guardião", "plate", "Placa", "Martlock", "METALBAR", "8", "", "0" },
                // Leather
                new string[] { "HEAD_LEATHER_SET1", "Capuz de Mercenário", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                new string[] { "ARMOR_LEATHER_SET1", "Casaco de Mercenário", "leather", "Couro", "Thetford", "LEATHER", "16", "", "0" },
                new string[] { "SHOES_LEATHER_SET1", "Sapatos de Mercenário", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                new string[] { "HEAD_LEATHER_SET2", "Capuz de Caçador", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                new string[] { "ARMOR_LEATHER_SET2", "Casaco de Caçador", "leather", "Couro", "Thetford", "LEATHER", "16", "", "0" },
                new string[] { "SHOES_LEATHER_SET2", "Sapatos de Caçador", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                new string[] { "HEAD_LEATHER_SET3", "Capuz de Assassino", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                new string[] { "ARMOR_LEATHER_SET3", "Casaco de Assassino", "leather", "Couro", "Thetford", "LEATHER", "16", "", "0" },
                new string[] { "SHOES_LEATHER_SET3", "Sapatos de Assassino", "leather", "Couro", "Lymhurst", "LEATHER", "8", "", "0" },
                // Cloth
                new string[] { "HEAD_CLOTH_SET1", "Hábito de Erudito", "cloth", "Tecido", "Thetford", "CLOTH", "8", "", "0" },
                new string[] { "ARMOR_CLOTH_SET1", "Robe de Erudito", "cloth", "Tecido", "Fort Sterling", "CLOTH", "16", "", "0" },
                new string[] { "SHOES_CLOTH_SET1", "Sandálias de Erudito", "cloth", "Tecido", "Bridgewatch", "CLOTH", "8", "", "0" },
                new string[] { "HEAD_CLOTH_SET2", "Hábito de Clérigo", "cloth", "Tecido", "Thetford", "CLOTH", "8", "", "0" },
                new string[] { "ARMOR_CLOTH_SET2", "Robe de Clérigo", "cloth", "Tecido", "Fort Sterling", "CLOTH", "16", "", "0" },
                new string[] { "SHOES_CLOTH_SET2", "Sandálias de Clérigo", "cloth", "Tecido", "Bridgewatch", "CLOTH", "8", "", "0" },
                new string[] { "HEAD_CLOTH_SET3", "Hábito de Mago", "cloth", "Tecido", "Thetford", "CLOTH", "8", "", "0" },
                new string[] { "ARMOR_CLOTH_SET3", "Robe de Mago", "cloth", "Tecido", "Fort Sterling", "CLOTH", "16", "", "0" },
                new string[] { "SHOES_CLOTH_SET3", "Sandálias de Mago", "cloth", "Tecido", "Bridgewatch", "CLOTH", "8", "", "0" },
                // Warrior
                new string[] { "MAIN_SWORD", "Espada Larga", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", "16", "LEATHER", "8" },
                new string[] { "2H_CLAYMORE", "Montante", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", "20", "LEATHER", "12" },
                new string[] { "2H_DUALSWORD", "Espadas Duplas", "warrior", "Armas Guerreiro", "Lymhurst", "METALBAR", "20", "LEATHER", "12" },
                new string[] { "MAIN_AXE", "Machado de Guerra", "warrior", "Armas Guerreiro", "Martlock", "METALBAR", "16", "PLANKS", "8" },
                new string[] { "2H_AXE", "Machadão", "warrior", "Armas Guerreiro", "Martlock", "METALBAR", "20", "PLANKS", "12" },
                new string[] { "2H_HALBERD", "Alabarda", "warrior", "Armas Guerreiro", "Martlock", "PLANKS", "20", "METALBAR", "12" },
                new string[] { "MAIN_MACE", "Maça", "warrior", "Armas Guerreiro", "Thetford", "METALBAR", "16", "CLOTH", "8" },
                new string[] { "2H_MACE", "Maça Pesada", "warrior", "Armas Guerreiro", "Thetford", "METALBAR", "20", "CLOTH", "12" },
                new string[] { "MAIN_HAMMER", "Martelo", "warrior", "Armas Guerreiro", "Fort Sterling", "METALBAR", "24", "", "0" },
                new string[] { "2H_POLEHAMMER", "Martelo de Batalha", "warrior", "Armas Guerreiro", "Fort Sterling", "METALBAR", "20", "CLOTH", "12" },
                new string[] { "2H_CROSSBOW", "Besta", "warrior", "Armas Guerreiro", "Bridgewatch", "PLANKS", "20", "METALBAR", "12" },
                new string[] { "MAIN_1HCROSSBOW", "Besta Leve", "warrior", "Armas Guerreiro", "Bridgewatch", "PLANKS", "16", "METALBAR", "8" },
                new string[] { "2H_KNUCKLES_SET1", "Luvas de Lutador", "warrior", "Armas Guerreiro", "Caerleon", "LEATHER", "12", "METALBAR", "20" },
                // Hunter
                new string[] { "2H_BOW", "Arco", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", "32", "", "0" },
                new string[] { "2H_WARBOW", "Arco de Guerra", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", "32", "", "0" },
                new string[] { "2H_LONGBOW", "Arco Longo", "hunter", "Armas Caçador", "Lymhurst", "PLANKS", "32", "", "0" },
                new string[] { "MAIN_SPEAR", "Lança", "hunter", "Armas Caçador", "Fort Sterling", "PLANKS", "16", "METALBAR", "8" },
                new string[] { "2H_PIKE", "Pique", "hunter", "Armas Caçador", "Fort Sterling", "PLANKS", "20", "METALBAR", "12" },
                new string[] { "2H_GLAIVE", "Glaive", "hunter", "Armas Caçador", "Fort Sterling", "METALBAR", "20", "PLANKS", "12" },
                new string[] { "MAIN_DAGGER", "Adaga", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", "12", "LEATHER", "12" },
                new string[] { "2H_DAGGERPAIR", "Par de Adagas", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", "16", "LEATHER", "16" },
                new string[] { "2H_CLAWS", "Garras", "hunter", "Armas Caçador", "Bridgewatch", "METALBAR", "12", "LEATHER", "20" },
                new string[] { "2H_QUARTERSTAFF", "Bordão", "hunter", "Armas Caçador", "Martlock", "LEATHER", "20", "METALBAR", "12" },
                new string[] { "2H_DOUBLEBLADEDSTAFF", "Bordão Duplo", "hunter", "Armas Caçador", "Martlock", "LEATHER", "20", "METALBAR", "12" },
                new string[] { "MAIN_NATURESTAFF", "Cajado da Natureza", "hunter", "Armas Caçador", "Thetford", "PLANKS", "16", "CLOTH", "8" },
                new string[] { "2H_WILDSTAFF", "Cajado Selvagem", "hunter", "Armas Caçador", "Thetford", "PLANKS", "20", "CLOTH", "12" },
                // Mage
                new string[] { "MAIN_FIRESTAFF", "Cajado de Fogo", "mage", "Armas Mago", "Thetford", "PLANKS", "16", "METALBAR", "8" },
                new string[] { "2H_FIRESTAFF", "Cajado de Fogo Grande", "mage", "Armas Mago", "Thetford", "PLANKS", "20", "METALBAR", "12" },
                new string[] { "MAIN_HOLYSTAFF", "Cajado Sagrado", "mage", "Armas Mago", "Fort Sterling", "PLANKS", "16", "CLOTH", "8" },
                new string[] { "2H_HOLYSTAFF", "Cajado Sagrado Grande", "mage", "Armas Mago", "Fort Sterling", "PLANKS", "20", "CLOTH", "12" },
                new string[] { "MAIN_ARCANESTAFF", "Cajado Arcano", "mage", "Armas Mago", "Lymhurst", "PLANKS", "16", "METALBAR", "8" },
                new string[] { "MAIN_FROSTSTAFF", "Cajado de Gelo", "mage", "Armas Mago", "Martlock", "PLANKS", "16", "METALBAR", "8" },
                new string[] { "MAIN_CURSEDSTAFF", "Cajado Amaldiçoado", "mage", "Armas Mago", "Bridgewatch", "PLANKS", "16", "METALBAR", "8" },
                // Bags, Capes, Offhands
                new string[] { "BAG", "Bolsa", "bags_capes_off", "Bolsas/Capas/Off", "Brecilien", "CLOTH", "8", "LEATHER", "8" },
                new string[] { "CAPE", "Capa", "bags_capes_off", "Bolsas/Capas/Off", "Brecilien", "CLOTH", "4", "LEATHER", "4" },
                new string[] { "OFF_SHIELD", "Escudo", "bags_capes_off", "Bolsas/Capas/Off", "Martlock", "PLANKS", "4", "METALBAR", "4" },
                new string[] { "OFF_TORCH", "Tocha", "bags_capes_off", "Bolsas/Capas/Off", "Martlock", "PLANKS", "4", "CLOTH", "4" },
                new string[] { "OFF_BOOK", "Tomo de Feitiços", "bags_capes_off", "Bolsas/Capas/Off", "Martlock", "CLOTH", "4", "LEATHER", "4" }
            };

            double[] unitMatFocusByTier = new double[] { 0, 0, 0, 0, 15.0, 26.0, 45.5, 79.5, 139.0 };
            double[] unitMatItemValByTier = new double[] { 0, 0, 0, 0, 16.0, 32.0, 64.0, 128.0, 256.0 };

            List<CraftingRecipeInstance> list = new List<CraftingRecipeInstance>();
            for (int tier = 4; tier <= 8; tier++)
            {
                for (int ench = 0; ench <= 3; ench++)
                {
                    for (int d = 0; d < eqDefs.Length; d++)
                    {
                        string[] row = eqDefs[d];
                        string code = row[0];
                        string itemId = ench == 0 ? string.Format("T{0}_{1}", tier, code) : string.Format("T{0}_{1}@{2}", tier, code, ench);
                        int q1 = int.Parse(row[6]);
                        int q2 = int.Parse(row[8]);
                        int totalUnits = q1 + q2;

                        CraftingRecipeInstance inst = new CraftingRecipeInstance
                        {
                            ItemId = itemId,
                            NamePt = string.Format("{0} [{1}.{2}]", row[1], tier, ench),
                            SearchNamePt = row[1],
                            GroupKey = row[2],
                            GroupLabel = row[3],
                            BonusCity = row[4],
                            Tier = tier,
                            Enchant = ench,
                            OutputPerCraft = 1,
                            CanSellBlackMarket = true,
                            BaseFocusPerCraft = Math.Round(totalUnits * unitMatFocusByTier[tier] * Math.Pow(1.75, ench), 1),
                            ItemValuePerCraft = totalUnits * unitMatItemValByTier[tier] * Math.Pow(2.0, ench)
                        };
                        inst.Ingredients.Add(new RecipeIngredient
                        {
                            ItemId = BuildRefinedId(tier, row[5], ench),
                            LabelPt = GetMaterialNamePt(row[5]) + string.Format(" {0}.{1}", tier, ench),
                            QtyPerCraft = q1
                        });
                        if (q2 > 0 && !string.IsNullOrEmpty(row[7]))
                        {
                            inst.Ingredients.Add(new RecipeIngredient
                            {
                                ItemId = BuildRefinedId(tier, row[7], ench),
                                LabelPt = GetMaterialNamePt(row[7]) + string.Format(" {0}.{1}", tier, ench),
                                QtyPerCraft = q2
                            });
                        }
                        list.Add(inst);
                    }
                }
            }

            // Add Popular High-Demand Cooking & Alchemy Consumables (Caerleon & Brecilien +15% Bonuses)
            list.Add(Consumable("T8_MEAL_STEW", "Guisado de Carne [8.0]", "Guisado de Carne", 8, "Caerleon", 10, 990, 960,
                Ing("T8_MEAT", "Carne Bovina", 72), Ing("T4_BREAD", "Pão", 36), Ing("T8_PUMPKIN", "Abóbora", 36)));
            list.Add(Consumable("T6_MEAL_STEW", "Guisado de Carneiro [6.0]", "Guisado de Carneiro", 6, "Caerleon", 10, 440, 420,
                Ing("T6_MEAT", "Carne de Carneiro", 36), Ing("T4_BREAD", "Pão", 18), Ing("T6_POTATO", "Batata", 18)));
            list.Add(Consumable("T7_MEAL_OMELETTE", "Omelete de Porco [7.0]", "Omelete de Porco", 7, "Caerleon", 10, 880, 840,
                Ing("T7_MEAT", "Carne de Porco", 72), Ing("T7_CORN", "Milho", 36), Ing("T5_EGG", "Ovos de Ganso", 18)));
            list.Add(Consumable("T5_MEAL_OMELETTE", "Omelete de Ganso [5.0]", "Omelete de Ganso", 5, "Caerleon", 10, 290, 260,
                Ing("T5_MEAT", "Carne de Ganso", 24), Ing("T5_CABBAGE", "Repolho", 12), Ing("T5_EGG", "Ovos de Ganso", 6)));
            list.Add(Consumable("T7_MEAL_PIE", "Torta de Porco [7.0]", "Torta de Porco", 7, "Caerleon", 10, 880, 840,
                Ing("T7_MEAT", "Carne de Porco", 72), Ing("T3_FLOUR", "Farinha", 36), Ing("T7_CORN", "Milho", 18), Ing("T6_MILK", "Leite de Ovelha", 18)));
            list.Add(Consumable("T8_MEAL_SANDWICH", "Sanduíche de Carne [8.0]", "Sanduíche de Carne", 8, "Caerleon", 10, 990, 960,
                Ing("T8_MEAT", "Carne Bovina", 72), Ing("T4_BREAD", "Pão", 36), Ing("T8_BUTTER", "Manteiga de Vaca", 18)));
            list.Add(Consumable("T4_POTION_COOLDOWN", "Poção Venenosa Menor [4.0]", "Poção Venenosa Menor", 4, "Brecilien", 5, 190, 160,
                Ing("T4_BURDOCK", "Bardana", 8), Ing("T3_COMFREY", "Confrei", 4)));
            list.Add(Consumable("T6_POTION_COOLDOWN", "Poção Venenosa [6.0]", "Poção Venenosa", 6, "Brecilien", 5, 520, 480,
                Ing("T6_FOXGLOVE", "Dedaleira", 24), Ing("T5_TEASEL", "Cardo", 12), Ing("T3_COMFREY", "Confrei", 12), Ing("T6_MILK", "Leite de Ovelha", 6)));
            list.Add(Consumable("T4_POTION_HEAL", "Poção de Cura [4.0]", "Poção de Cura", 4, "Brecilien", 5, 210, 180,
                Ing("T4_BURDOCK", "Bardana", 24), Ing("T3_EGG", "Ovos de Galinha", 6)));
            list.Add(Consumable("T6_POTION_HEAL", "Poção de Cura Maior [6.0]", "Poção de Cura Maior", 6, "Brecilien", 5, 580, 520,
                Ing("T6_FOXGLOVE", "Dedaleira", 72), Ing("T5_EGG", "Ovos de Ganso", 18), Ing("T6_ALCOHOL", "Aguardente de Batata", 18)));

            return list;
        }

        private static RecipeIngredient Ing(string id, string label, int qty)
        {
            return new RecipeIngredient { ItemId = id, LabelPt = label, QtyPerCraft = qty };
        }

        private static CraftingRecipeInstance Consumable(
            string id, string namePt, string searchPt, int tier, string city,
            int outPerCraft, double baseFocus, double itemVal, params RecipeIngredient[] ings)
        {
            CraftingRecipeInstance inst = new CraftingRecipeInstance
            {
                ItemId = id,
                NamePt = namePt,
                SearchNamePt = searchPt,
                GroupKey = "consumables",
                GroupLabel = "Culinária & Alquimia",
                BonusCity = city,
                Tier = tier,
                Enchant = 0,
                OutputPerCraft = outPerCraft,
                CanSellBlackMarket = false,
                BaseFocusPerCraft = baseFocus,
                ItemValuePerCraft = itemVal
            };
            inst.Ingredients.AddRange(ings);
            return inst;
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
