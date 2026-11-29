using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AOToolbox.Core;

namespace AOToolbox.Modules.RefiningPlanner
{
    public class RefiningSettings
    {
        public long Budget { get; set; }
        public bool HasPremium { get; set; }
        public bool UseFocus { get; set; }
        public int AvailableFocus { get; set; }
        public int StationFeePer100 { get; set; }
        public int DailyBonusPercent { get; set; } // 0, 10, 20
        public string BuyLocationMode { get; set; } // "cheapest_royal" | "refine_city"
        public string SellLocationMode { get; set; } // "best_market" | "refine_city"
        public string BuyOrderMode { get; set; } // "instant" | "order"
        public string SellOrderMode { get; set; } // "order" | "instant"
        public double MaxAgeHours { get; set; }

        public int SpecT4 { get; set; }
        public int SpecT5 { get; set; }
        public int SpecT6 { get; set; }
        public int SpecT7 { get; set; }
        public int SpecT8 { get; set; }

        public string[] ResourceTypes { get; set; } // WOOD, ORE, HIDE, FIBER, ROCK
        public int[] Tiers { get; set; }
        public int[] Enchants { get; set; }

        public RefiningSettings()
        {
            Budget = 2000000;
            HasPremium = true;
            UseFocus = true;
            AvailableFocus = 10000;
            StationFeePer100 = 350;
            DailyBonusPercent = 0;
            BuyLocationMode = "cheapest_royal";
            SellLocationMode = "best_market";
            BuyOrderMode = "instant";
            SellOrderMode = "order";
            MaxAgeHours = 12.0;
            SpecT4 = 50;
            SpecT5 = 50;
            SpecT6 = 30;
            SpecT7 = 10;
            SpecT8 = 0;
            ResourceTypes = new string[] { "WOOD", "ORE", "HIDE", "FIBER", "ROCK" };
            Tiers = new int[] { 4, 5, 6, 7, 8 };
            Enchants = new int[] { 0, 1, 2, 3 };
        }
    }

    public class RefiningRecipe
    {
        public string ResourceKey { get; set; }
        public string ResourceGroupLabel { get; set; }
        public string BonusCity { get; set; }
        public int Tier { get; set; }
        public int Enchant { get; set; }
        public string OutputId { get; set; }
        public string OutputNamePt { get; set; }
        public string SearchOutputPt { get; set; }
        public string RawId { get; set; }
        public string RawNamePt { get; set; }
        public string SearchRawPt { get; set; }
        public int RawQty { get; set; }
        public string LowerRefinedId { get; set; }
        public string LowerRefinedNamePt { get; set; }
        public double BaseFocus { get; set; }
        public double ItemValue { get; set; }
    }

    public class RefiningResultRow
    {
        public RefiningRecipe Recipe { get; set; }
        public AsyncItemIcon Icon { get; set; }

        public string RefineCity { get; set; }
        public double RrrPercent { get; set; }

        public string RawBuyCity { get; set; }
        public long RawUnitPrice { get; set; }
        public int RawAgeMins { get; set; }

        public string LowerBuyCity { get; set; }
        public long LowerUnitPrice { get; set; }
        public int LowerAgeMins { get; set; }

        public long GrossRecipeInputCost { get; set; }
        public long EffectiveMaterialCost { get; set; }
        public long StationFeeCost { get; set; }
        public long TotalUnitCost { get; set; }

        public string SellCity { get; set; }
        public string SellMethodLabel { get; set; }
        public long GrossSellPrice { get; set; }
        public long NetSellRevenue { get; set; }
        public int SellAgeMins { get; set; }

        public long NetProfitPerUnit { get; set; }
        public double RoiPercent { get; set; }
        public double FocusPerUnit { get; set; }
        public double SilverPerFocus { get; set; }

        // Batch planning for user's Budget & Available Focus
        public int BatchOutputQty { get; set; }
        public int BatchBuyRawQty { get; set; }
        public int BatchBuyLowerQty { get; set; }
        public long BatchTotalInvestment { get; set; }
        public long BatchTotalNetProfit { get; set; }
        public int BatchTotalFocusUsed { get; set; }

        // Formatted UI Binding Properties
        public string OutputTitle { get { return Recipe.OutputNamePt; } }
        public string SubTitle { get { return string.Format("{0}  •  Refinar em {1} (RRR {2:0.0}%)", Recipe.ResourceGroupLabel, RefineCity, RrrPercent); } }
        public string InputsSummary
        {
            get
            {
                return string.Format(FormatHelpers.PtBr, "{0}x {1} ({2}: {3:N0}) + 1x T{4} ({5}: {6:N0})",
                    Recipe.RawQty, Recipe.RawNamePt, RawBuyCity, RawUnitPrice,
                    Recipe.Tier - 1, LowerBuyCity, LowerUnitPrice);
            }
        }
        public string EffectiveCostText { get { return TotalUnitCost.ToString("N0", FormatHelpers.PtBr); } }
        public string StationFeeSub { get { return string.Format(FormatHelpers.PtBr, "Taxa est.: {0:N0}", StationFeeCost); } }
        public string SellInfoMain { get { return string.Format(FormatHelpers.PtBr, "{0} • {1:N0}", SellCity, GrossSellPrice); } }
        public string SellInfoSub { get { return string.Format(FormatHelpers.PtBr, "Líq: {0:N0} ({1})", NetSellRevenue, FormatHelpers.FormatAge(SellAgeMins)); } }
        public string UnitProfitText { get { return (NetProfitPerUnit >= 0 ? "+" : "") + NetProfitPerUnit.ToString("N0", FormatHelpers.PtBr); } }
        public string RoiText { get { return string.Format(FormatHelpers.PtBr, "{0:+0.0;-0.0;0.0}%", RoiPercent); } }
        public string FocusInfoMain { get { return FocusPerUnit > 0 ? string.Format(FormatHelpers.PtBr, "{0:0.0} foco/un.", FocusPerUnit) : "Sem foco"; } }
        public string SilverPerFocusText { get { return FocusPerUnit > 0 ? string.Format(FormatHelpers.PtBr, "{0:+0;-0;0} prata/foco", Math.Round(SilverPerFocus)) : "—"; } }
        public string BatchProfitText { get { return string.Format(FormatHelpers.PtBr, "{0:N0} un. → +{1:N0}", BatchOutputQty, BatchTotalNetProfit); } }
    }

    public class RefiningScanOutput
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public bool UsedCache { get; set; }
        public long ElapsedMs { get; set; }
        public List<RefiningResultRow> Rows { get; set; }

        public RefiningScanOutput()
        {
            Rows = new List<RefiningResultRow>();
        }
    }

    public class RefiningEngine
    {
        private static readonly string[] RoyalMarkets = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford", "Caerleon"
        };

        private static readonly string[] SafeRoyalCities = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford"
        };

        private readonly AppServices _services;
        private readonly List<RefiningRecipe> _allRecipes;

        public RefiningEngine(AppServices services)
        {
            _services = services;
            _allRecipes = BuildAllRecipes();
        }

        public RefiningScanOutput Calculate(RefiningSettings cfg, bool forceRefresh)
        {
            Stopwatch sw = Stopwatch.StartNew();
            RefiningScanOutput output = new RefiningScanOutput();

            try
            {
                HashSet<string> resSet = new HashSet<string>(cfg.ResourceTypes ?? new string[0], StringComparer.OrdinalIgnoreCase);
                HashSet<int> tierSet = new HashSet<int>(cfg.Tiers ?? new int[] { 4, 5, 6, 7, 8 });
                HashSet<int> enchSet = new HashSet<int>(cfg.Enchants ?? new int[] { 0, 1, 2, 3 });

                List<RefiningRecipe> selected = _allRecipes
                    .Where(r => resSet.Contains(r.ResourceKey) && tierSet.Contains(r.Tier) && enchSet.Contains(r.Enchant))
                    .ToList();

                if (selected.Count == 0)
                {
                    output.Ok = true;
                    sw.Stop();
                    output.ElapsedMs = sw.ElapsedMilliseconds;
                    return output;
                }

                HashSet<string> neededItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < selected.Count; i++)
                {
                    neededItemIds.Add(selected[i].OutputId);
                    neededItemIds.Add(selected[i].RawId);
                    neededItemIds.Add(selected[i].LowerRefinedId);
                }

                bool usedCache;
                List<MarketPriceEntry> rawEntries = _services.Market.FetchPrices(
                    neededItemIds, RoyalMarkets, new int[] { 1 }, forceRefresh, out usedCache);
                output.UsedCache = usedCache;

                Dictionary<string, List<MarketPriceEntry>> index = AmericasMarketClient.IndexByItemId(rawEntries);

                double bonusTotal = 0.18 + 0.40 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0);
                double rrr = bonusTotal / (1.0 + bonusTotal);
                double effectiveInputFactor = 1.0 - rrr;

                List<RefiningResultRow> rows = new List<RefiningResultRow>();

                for (int i = 0; i < selected.Count; i++)
                {
                    RefiningRecipe rec = selected[i];
                    string refineCity = rec.BonusCity;

                    IEnumerable<string> buyCities = string.Equals(cfg.BuyLocationMode, "refine_city", StringComparison.OrdinalIgnoreCase)
                        ? new string[] { refineCity }
                        : SafeRoyalCities;

                    IEnumerable<string> sellCities = string.Equals(cfg.SellLocationMode, "refine_city", StringComparison.OrdinalIgnoreCase)
                        ? new string[] { refineCity }
                        : RoyalMarkets;

                    long rawPrice;
                    string rawCity;
                    int rawAge;
                    if (!AmericasMarketClient.TryGetBestBuy(index, rec.RawId, buyCities, cfg.BuyOrderMode, cfg.MaxAgeHours,
                        out rawPrice, out rawCity, out rawAge))
                    {
                        continue;
                    }

                    long lowerPrice;
                    string lowerCity;
                    int lowerAge;
                    if (!AmericasMarketClient.TryGetBestBuy(index, rec.LowerRefinedId, buyCities, cfg.BuyOrderMode, cfg.MaxAgeHours,
                        out lowerPrice, out lowerCity, out lowerAge))
                    {
                        continue;
                    }

                    long grossSell;
                    long netSell;
                    string sellCity;
                    string sellMethodLbl;
                    int sellAge;
                    if (!AmericasMarketClient.TryGetBestNetSale(index, rec.OutputId, sellCities, cfg.SellOrderMode, cfg.HasPremium, cfg.MaxAgeHours,
                        out grossSell, out netSell, out sellCity, out sellMethodLbl, out sellAge))
                    {
                        continue;
                    }

                    long grossInputs = (rec.RawQty * rawPrice) + lowerPrice;
                    long effectiveMatCost = (long)Math.Round(grossInputs * effectiveInputFactor);
                    long stationFee = rec.Tier <= 3
                        ? 0L
                        : (long)Math.Round(rec.ItemValue * 0.1125 * (cfg.StationFeePer100 / 100.0));
                    long totalUnitCost = effectiveMatCost + stationFee;
                    long unitProfit = netSell - totalUnitCost;
                    double roi = totalUnitCost > 0 ? (unitProfit * 100.0) / totalUnitCost : 0.0;

                    double focusPerUnit = 0.0;
                    double silverPerFocus = 0.0;
                    if (cfg.UseFocus)
                    {
                        int eff = ComputeFocusEfficiency(cfg, rec.Tier);
                        focusPerUnit = Math.Max(1.0, rec.BaseFocus * Math.Pow(0.5, eff / 10000.0));
                        silverPerFocus = unitProfit / focusPerUnit;
                    }

                    // Batch Sizing based on Budget & Available Focus
                    int maxByBudget = (cfg.Budget > 0 && totalUnitCost > 0) ? (int)Math.Min(50000L, cfg.Budget / totalUnitCost) : 0;
                    int maxByFocus = (cfg.UseFocus && cfg.AvailableFocus > 0 && focusPerUnit > 0)
                        ? (int)Math.Floor(cfg.AvailableFocus / focusPerUnit)
                        : maxByBudget;
                    int batchOut = Math.Max(0, Math.Min(maxByBudget, maxByFocus));

                    int buyRawQty = (int)Math.Ceiling(batchOut * rec.RawQty * effectiveInputFactor);
                    int buyLowerQty = (int)Math.Ceiling(batchOut * 1.0 * effectiveInputFactor);
                    long batchCost = batchOut * totalUnitCost;
                    long batchProfit = batchOut * unitProfit;
                    int batchFocus = cfg.UseFocus ? (int)Math.Round(batchOut * focusPerUnit) : 0;

                    rows.Add(new RefiningResultRow
                    {
                        Recipe = rec,
                        Icon = _services.Icons.GetIcon(rec.OutputId, 1, AmericasMarketClient.BuildIconUrl(rec.OutputId, 1)),
                        RefineCity = refineCity,
                        RrrPercent = Math.Round(rrr * 100.0, 1),
                        RawBuyCity = rawCity,
                        RawUnitPrice = rawPrice,
                        RawAgeMins = rawAge,
                        LowerBuyCity = lowerCity,
                        LowerUnitPrice = lowerPrice,
                        LowerAgeMins = lowerAge,
                        GrossRecipeInputCost = grossInputs,
                        EffectiveMaterialCost = effectiveMatCost,
                        StationFeeCost = stationFee,
                        TotalUnitCost = totalUnitCost,
                        SellCity = sellCity,
                        SellMethodLabel = sellMethodLbl,
                        GrossSellPrice = grossSell,
                        NetSellRevenue = netSell,
                        SellAgeMins = sellAge,
                        NetProfitPerUnit = unitProfit,
                        RoiPercent = Math.Round(roi, 1),
                        FocusPerUnit = Math.Round(focusPerUnit, 1),
                        SilverPerFocus = Math.Round(silverPerFocus, 1),
                        BatchOutputQty = batchOut,
                        BatchBuyRawQty = buyRawQty,
                        BatchBuyLowerQty = buyLowerQty,
                        BatchTotalInvestment = batchCost,
                        BatchTotalNetProfit = batchProfit,
                        BatchTotalFocusUsed = batchFocus
                    });
                }

                // Sort profitable first: if UseFocus -> SilverPerFocus & BatchProfit, else ROI & UnitProfit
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

        private static int ComputeFocusEfficiency(RefiningSettings cfg, int tier)
        {
            int s4 = ClampSpec(cfg.SpecT4);
            int s5 = ClampSpec(cfg.SpecT5);
            int s6 = ClampSpec(cfg.SpecT6);
            int s7 = ClampSpec(cfg.SpecT7);
            int s8 = ClampSpec(cfg.SpecT8);

            int globalTreeBonus = (s4 + s5 + s6 + s7 + s8) * 30;
            int tierSpec = tier == 4 ? s4
                : tier == 5 ? s5
                : tier == 6 ? s6
                : tier == 7 ? s7
                : tier == 8 ? s8 : 50;

            return globalTreeBonus + (tierSpec * 250);
        }

        private static int ClampSpec(int v)
        {
            if (v < 0) return 0;
            if (v > 120) return 120;
            return v;
        }

        private static List<RefiningRecipe> BuildAllRecipes()
        {
            // ResourceKey, GroupLabel, BonusCity, RawCode, RefinedCode, RawNamePtBase, OutNamePtBase
            string[][] lines = new string[][]
            {
                new string[] { "WOOD",  "Tábuas (Madeira)",       "Fort Sterling", "WOOD",  "PLANKS",     "Madeira", "Tábuas" },
                new string[] { "ORE",   "Barras (Minério)",       "Thetford",      "ORE",   "METALBAR",   "Minério", "Barra de Metal" },
                new string[] { "HIDE",  "Couros (Pelegos)",       "Martlock",      "HIDE",  "LEATHER",    "Pelego",  "Couro" },
                new string[] { "FIBER", "Tecidos (Fibras)",       "Lymhurst",      "FIBER", "CLOTH",      "Fibra",   "Tecido" },
                new string[] { "ROCK",  "Blocos (Pedra)",         "Bridgewatch",   "ROCK",  "STONEBLOCK", "Pedra",   "Bloco de Pedra" }
            };

            int[] rawCountsByTier = new int[] { 0, 0, 1, 2, 2, 3, 4, 5, 5 }; // T3=2, T4=2, T5=3, T6=4, T7=5, T8=5
            double[] baseFocusByTier = new double[] { 0, 0, 18, 31, 54, 94, 164, 287, 503 };
            double[] baseItemValByTier = new double[] { 0, 0, 4, 8, 16, 32, 64, 128, 256 };

            List<RefiningRecipe> list = new List<RefiningRecipe>();

            for (int l = 0; l < lines.Length; l++)
            {
                string resKey = lines[l][0];
                string grpLabel = lines[l][1];
                string bonusCity = lines[l][2];
                string rawCode = lines[l][3];
                string refCode = lines[l][4];
                string rawPt = lines[l][5];
                string refPt = lines[l][6];
                bool isRock = resKey == "ROCK";

                for (int tier = 3; tier <= 8; tier++)
                {
                    int maxEnch = (tier == 3 || isRock) ? 0 : 4;
                    for (int ench = 0; ench <= maxEnch; ench++)
                    {
                        string outId = BuildResourceId(tier, refCode, ench);
                        string rawId = BuildResourceId(tier, rawCode, ench);
                        // Important Albion mechanic: T4.1/4.2/4.3/4.4 all consume flat T3.0 refined!
                        int lowerEnch = (tier <= 4) ? 0 : ench;
                        string lowerId = BuildResourceId(tier - 1, refCode, lowerEnch);

                        double enchMult = Math.Pow(1.75, ench);
                        double itemValMult = Math.Pow(2.0, ench);

                        list.Add(new RefiningRecipe
                        {
                            ResourceKey = resKey,
                            ResourceGroupLabel = grpLabel,
                            BonusCity = bonusCity,
                            Tier = tier,
                            Enchant = ench,
                            OutputId = outId,
                            OutputNamePt = string.Format("{0} [{1}.{2}]", refPt, tier, ench),
                            SearchOutputPt = refPt,
                            RawId = rawId,
                            RawNamePt = string.Format("{0} {1}.{2}", rawPt, tier, ench),
                            SearchRawPt = rawPt,
                            RawQty = rawCountsByTier[tier],
                            LowerRefinedId = lowerId,
                            LowerRefinedNamePt = string.Format("{0} [{1}.{2}]", refPt, tier - 1, lowerEnch),
                            BaseFocus = Math.Round(baseFocusByTier[tier] * enchMult, 1),
                            ItemValue = baseItemValByTier[tier] * itemValMult
                        });
                    }
                }
            }

            return list;
        }

        private static string BuildResourceId(int tier, string code, int enchant)
        {
            if (enchant <= 0)
            {
                return string.Format("T{0}_{1}", tier, code);
            }
            return string.Format("T{0}_{1}_LEVEL{2}@{2}", tier, code, enchant);
        }
    }
}
