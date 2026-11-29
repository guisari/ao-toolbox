using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AOToolbox.Core;

namespace AOToolbox.Modules.FarmingGuide
{
    public class FarmingSettings
    {
        public string IslandCity { get; set; }     // "best_auto" | Martlock | Bridgewatch | Fort Sterling | Lymhurst | Thetford | Brecilien | Caerleon
        public int PlotCount { get; set; }         // 1 to 96 plots (9 slots each)
        public bool HasPremium { get; set; }       // Doubles harvest yield (9 vs 4.5) & halves animal timer (22h)
        public bool UseFocus { get; set; }
        public int AvailableDailyFocus { get; set; }
        public int MasteryLevel { get; set; }      // 0 - 100
        public int SpecLevel { get; set; }         // 0 - 100
        public string SellOrderMode { get; set; }  // "order" | "instant"
        public double MaxAgeHours { get; set; }

        public FarmingSettings()
        {
            IslandCity = "best_auto";
            PlotCount = 5;
            HasPremium = true;
            UseFocus = true;
            AvailableDailyFocus = 10000;
            MasteryLevel = 50;
            SpecLevel = 50;
            SellOrderMode = "order";
            MaxAgeHours = 16.0;
        }
    }

    public class CropHerbDef
    {
        public string Kind { get; set; }           // "crop" | "herb"
        public int Tier { get; set; }
        public string ProductId { get; set; }
        public string ProductNamePt { get; set; }
        public string SeedId { get; set; }
        public string SeedNamePt { get; set; }
        public long NpcSeedPrice { get; set; }
        public double UnwateredReturn { get; set; } // e.g. 0.7333
        public double WateredReturn { get; set; }   // e.g. 1.2667
        public string[] BonusCities { get; set; }
    }

    public class AnimalDef
    {
        public int Tier { get; set; }
        public string AnimalNamePt { get; set; }
        public string ModeLabel { get; set; }      // "Produção Contínua" | "Criação p/ Abate"
        public bool IsButcherMode { get; set; }
        public string BabyId { get; set; }
        public long NpcBabyFallback { get; set; }
        public string FavFoodId { get; set; }
        public string FavFoodNamePt { get; set; }
        public string OutputId { get; set; }
        public string OutputNamePt { get; set; }
        public double BaseOutputPerSlot { get; set; } // With Premium (9.0 or 18.0 depending on product/meat)
        public double BaseOffspringReturn { get; set; }
        public double NurturedOffspringReturn { get; set; }
        public string BonusCity { get; set; }
    }

    public class FarmCalcRow
    {
        public string KindLabel { get; set; }
        public int Tier { get; set; }
        public string ProductId { get; set; }
        public string TitlePt { get; set; }
        public AsyncItemIcon Icon { get; set; }

        public string ChosenCity { get; set; }
        public bool HasCityBonus { get; set; }
        public string BonusCitiesLabel { get; set; }

        public long SeedOrFeedCostPerPlot { get; set; }
        public string CostBreakdownLabel { get; set; }

        public double AvgUnitsPerPlot { get; set; }
        public long UnitNetSellPrice { get; set; }
        public long GrossPlotRevenue { get; set; }
        public long NetProfitPerPlot { get; set; }

        public int TotalPlotsSimulated { get; set; }
        public int FocusPerSlot { get; set; }
        public int TotalFocusUsed { get; set; }
        public long DailyTotalProfit { get; set; }
        public long MonthlyTotalProfit { get; set; }
        public double SilverPerFocus { get; set; }

        // Bindings
        public string SubInfo
        {
            get
            {
                return string.Format("{0} (T{1})  •  Ilha em {2}{3}",
                    KindLabel, Tier, ChosenCity, HasCityBonus ? " (+10% Bônus!)" : "");
            }
        }
        public string HarvestText
        {
            get { return string.Format(FormatHelpers.PtBr, "{0:0.0} un./terreno", AvgUnitsPerPlot); }
        }
        public string HarvestPriceSub
        {
            get { return string.Format(FormatHelpers.PtBr, "Venda líq: {0:N0}/un.", UnitNetSellPrice); }
        }
        public string CostPerPlotText { get { return SeedOrFeedCostPerPlot.ToString("N0", FormatHelpers.PtBr); } }
        public string ProfitPerPlotText
        {
            get { return (NetProfitPerPlot >= 0 ? "+" : "") + NetProfitPerPlot.ToString("N0", FormatHelpers.PtBr); }
        }
        public string DailyTotalText
        {
            get { return (DailyTotalProfit >= 0 ? "+" : "") + DailyTotalProfit.ToString("N0", FormatHelpers.PtBr) + "/dia"; }
        }
        public string MonthlySubText
        {
            get { return string.Format(FormatHelpers.PtBr, "30 dias: {0:+0,0;-0,0;0}", MonthlyTotalProfit); }
        }
        public string FocusEfficiencyText
        {
            get
            {
                return TotalFocusUsed > 0
                    ? string.Format(FormatHelpers.PtBr, "{0:+0;-0;0} prata/foco", Math.Round(SilverPerFocus))
                    : "Sem foco";
            }
        }
        public string FocusUsedSub
        {
            get
            {
                return TotalFocusUsed > 0
                    ? string.Format(FormatHelpers.PtBr, "{0:N0} foco total", TotalFocusUsed)
                    : "0 foco";
            }
        }
    }

    public class FarmingScanOutput
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public bool UsedCache { get; set; }
        public long ElapsedMs { get; set; }
        public List<FarmCalcRow> CropHerbRows { get; set; }
        public List<FarmCalcRow> AnimalRows { get; set; }

        public FarmingScanOutput()
        {
            CropHerbRows = new List<FarmCalcRow>();
            AnimalRows = new List<FarmCalcRow>();
        }
    }

    public class FarmingEngine
    {
        private static readonly string[] AllIslandCities = new string[]
        {
            "Lymhurst", "Bridgewatch", "Martlock", "Thetford", "Fort Sterling", "Brecilien", "Caerleon"
        };

        private readonly AppServices _services;
        private readonly List<CropHerbDef> _cropHerbs;
        private readonly List<AnimalDef> _animals;

        public FarmingEngine(AppServices services)
        {
            _services = services;
            _cropHerbs = BuildCropsAndHerbs();
            _animals = BuildAnimals();
        }

        public FarmingScanOutput Calculate(FarmingSettings cfg, bool forceRefresh)
        {
            Stopwatch sw = Stopwatch.StartNew();
            FarmingScanOutput output = new FarmingScanOutput();

            try
            {
                int plots = Math.Max(1, Math.Min(96, cfg.PlotCount));
                int totalSlots = plots * 9;

                HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _cropHerbs.Count; i++)
                {
                    ids.Add(_cropHerbs[i].ProductId);
                    ids.Add(_cropHerbs[i].SeedId);
                }
                for (int i = 0; i < _animals.Count; i++)
                {
                    ids.Add(_animals[i].OutputId);
                    ids.Add(_animals[i].FavFoodId);
                    ids.Add(_animals[i].BabyId);
                }

                bool usedCache;
                List<MarketPriceEntry> rawEntries = _services.Market.FetchPrices(
                    ids, AllIslandCities, new int[] { 1 }, forceRefresh, out usedCache);
                output.UsedCache = usedCache;

                Dictionary<string, List<MarketPriceEntry>> index = AmericasMarketClient.IndexByItemId(rawEntries);

                // Focus cost per slot: 1000 * 0.5^((Mastery*100 + Spec*200)/10000) -> 125 at 100/100!
                int eff = (ClampSpec(cfg.MasteryLevel) * 100) + (ClampSpec(cfg.SpecLevel) * 200);
                int focusPerSlot = Math.Max(125, (int)Math.Round(1000.0 * Math.Pow(0.5, eff / 10000.0)));
                int maxWaterableSlots = (cfg.UseFocus && cfg.AvailableDailyFocus > 0)
                    ? Math.Min(totalSlots, cfg.AvailableDailyFocus / focusPerSlot)
                    : 0;

                // 1. Crops & Herbs
                List<FarmCalcRow> plantRows = new List<FarmCalcRow>();
                for (int i = 0; i < _cropHerbs.Count; i++)
                {
                    CropHerbDef d = _cropHerbs[i];
                    string city = string.Equals(cfg.IslandCity, "best_auto", StringComparison.OrdinalIgnoreCase)
                        ? d.BonusCities[0]
                        : cfg.IslandCity;

                    bool hasBonus = d.BonusCities.Any(c => string.Equals(c, city, StringComparison.OrdinalIgnoreCase));

                    // Sale price in chosen city (fallback to any city if chosen city has no listing)
                    long grossSell;
                    long netSell;
                    string sCity;
                    string sMeth;
                    int sAge;
                    if (!AmericasMarketClient.TryGetBestNetSale(index, d.ProductId, new string[] { city }, cfg.SellOrderMode, cfg.HasPremium, cfg.MaxAgeHours,
                        out grossSell, out netSell, out sCity, out sMeth, out sAge))
                    {
                        if (!AmericasMarketClient.TryGetBestNetSale(index, d.ProductId, AllIslandCities, cfg.SellOrderMode, cfg.HasPremium, 24.0,
                            out grossSell, out netSell, out sCity, out sMeth, out sAge))
                        {
                            continue;
                        }
                    }

                    // Seed buy price: min(NPC Merchant Price, Market Price)
                    long seedBuy = d.NpcSeedPrice;
                    long mktSeed;
                    string mktSeedCity;
                    int mktSeedAge;
                    if (AmericasMarketClient.TryGetBestBuy(index, d.SeedId, new string[] { city, "Caerleon", "Martlock", "Lymhurst" }, "instant", cfg.MaxAgeHours,
                        out mktSeed, out mktSeedCity, out mktSeedAge))
                    {
                        if (mktSeed > 0 && mktSeed < seedBuy) seedBuy = mktSeed;
                    }

                    // Surplus seed net sell price (if watered return > 100%)
                    double taxRate = cfg.HasPremium ? 0.04 : 0.08;
                    long seedNetSell = (long)Math.Floor(seedBuy * (1.0 - taxRate - 0.025));

                    double yieldPerSlot = (cfg.HasPremium ? 9.0 : 4.5) * (hasBonus ? 1.10 : 1.0);
                    double totalHarvest = totalSlots * yieldPerSlot;

                    // Mix watered slots (up to AvailableDailyFocus) + unwatered remaining slots!
                    int wateredSlots = cfg.UseFocus ? maxWaterableSlots : 0;
                    int unwateredSlots = totalSlots - wateredSlots;

                    double expectedSeedsReturned = (wateredSlots * d.WateredReturn) + (unwateredSlots * d.UnwateredReturn);
                    double netSeedDelta = expectedSeedsReturned - totalSlots; // >0 = surplus seeds to sell, <0 = seeds to rebuy!

                    long seedCashFlow = netSeedDelta >= 0
                        ? (long)Math.Round(netSeedDelta * seedNetSell)
                        : (long)Math.Round(netSeedDelta * seedBuy); // negative

                    long totalHarvestNetRev = (long)Math.Round(totalHarvest * netSell);
                    long dailyNetProfit = totalHarvestNetRev + seedCashFlow;
                    long netProfitPerPlot = (long)Math.Round((double)dailyNetProfit / plots);
                    long netSeedCostPerPlot = netSeedDelta < 0 ? (long)Math.Round(Math.Abs(netSeedDelta * seedBuy) / plots) : 0L;
                    int focusSpent = wateredSlots * focusPerSlot;

                    string costDesc = netSeedDelta >= 0
                        ? string.Format(FormatHelpers.PtBr, "Auto-sustentável (+{0:0.0} sem. extras)", netSeedDelta / plots)
                        : string.Format(FormatHelpers.PtBr, "Repor {0:0.0} sem./terreno ({1:N0}/sem.)", Math.Abs(netSeedDelta) / plots, seedBuy);

                    plantRows.Add(new FarmCalcRow
                    {
                        KindLabel = d.Kind == "crop" ? "Horta" : "Erva",
                        Tier = d.Tier,
                        ProductId = d.ProductId,
                        TitlePt = d.ProductNamePt,
                        Icon = _services.Icons.GetIcon(d.ProductId, 1, AmericasMarketClient.BuildIconUrl(d.ProductId, 1)),
                        ChosenCity = city,
                        HasCityBonus = hasBonus,
                        BonusCitiesLabel = string.Join(", ", d.BonusCities),
                        SeedOrFeedCostPerPlot = netSeedCostPerPlot,
                        CostBreakdownLabel = costDesc,
                        AvgUnitsPerPlot = Math.Round(yieldPerSlot * 9.0, 1),
                        UnitNetSellPrice = netSell,
                        GrossPlotRevenue = (long)Math.Round(yieldPerSlot * 9.0 * netSell),
                        NetProfitPerPlot = netProfitPerPlot,
                        TotalPlotsSimulated = plots,
                        FocusPerSlot = focusPerSlot,
                        TotalFocusUsed = focusSpent,
                        DailyTotalProfit = dailyNetProfit,
                        MonthlyTotalProfit = dailyNetProfit * 30L,
                        SilverPerFocus = focusSpent > 0 ? (double)dailyNetProfit / focusSpent : 0.0
                    });
                }
                plantRows.Sort((a, b) => b.DailyTotalProfit.CompareTo(a.DailyTotalProfit));
                output.CropHerbRows = plantRows;

                // 2. Pasture Animals (Eggs / Milk & Butcher Meat)
                List<FarmCalcRow> animalRows = new List<FarmCalcRow>();
                for (int i = 0; i < _animals.Count; i++)
                {
                    AnimalDef a = _animals[i];
                    string city = string.Equals(cfg.IslandCity, "best_auto", StringComparison.OrdinalIgnoreCase)
                        ? a.BonusCity
                        : cfg.IslandCity;
                    bool hasBonus = string.Equals(a.BonusCity, city, StringComparison.OrdinalIgnoreCase);

                    long grossOut;
                    long netOut;
                    string outCity;
                    string outMeth;
                    int outAge;
                    if (!AmericasMarketClient.TryGetBestNetSale(index, a.OutputId, new string[] { city }, cfg.SellOrderMode, cfg.HasPremium, cfg.MaxAgeHours,
                        out grossOut, out netOut, out outCity, out outMeth, out outAge))
                    {
                        if (!AmericasMarketClient.TryGetBestNetSale(index, a.OutputId, AllIslandCities, cfg.SellOrderMode, cfg.HasPremium, 24.0,
                            out grossOut, out netOut, out outCity, out outMeth, out outAge))
                        {
                            continue;
                        }
                    }

                    long foodCost = 400;
                    long mktFood;
                    string fCity;
                    int fAge;
                    if (AmericasMarketClient.TryGetBestBuy(index, a.FavFoodId, new string[] { city, "Martlock", "Lymhurst", "Bridgewatch", "Thetford", "Fort Sterling" }, "instant", 24.0,
                        out mktFood, out fCity, out fAge) && mktFood > 0)
                    {
                        foodCost = mktFood;
                    }

                    long babyCost = a.NpcBabyFallback;
                    long mktBaby;
                    string bCity;
                    int bAge;
                    if (AmericasMarketClient.TryGetBestBuy(index, a.BabyId, AllIslandCities, "instant", 24.0,
                        out mktBaby, out bCity, out bAge) && mktBaby > 0 && mktBaby < babyCost)
                    {
                        babyCost = mktBaby;
                    }

                    // Favorite food = 9 units per animal per 22h cycle
                    long feedCostPerSlot = 9L * foodCost;
                    double outUnitsPerSlot = (cfg.HasPremium ? a.BaseOutputPerSlot : a.BaseOutputPerSlot * 0.5) * (hasBonus ? 1.10 : 1.0);

                    int nurturedSlots = cfg.UseFocus ? maxWaterableSlots : 0;
                    int unNurturedSlots = totalSlots - nurturedSlots;

                    long animalReplacementOrSurplus = 0;
                    if (a.IsButcherMode)
                    {
                        // In butcher mode, adult is slaughtered for meat, so you rely on offspring return to replace baby!
                        double expectedBabies = (nurturedSlots * a.NurturedOffspringReturn) + (unNurturedSlots * a.BaseOffspringReturn);
                        double deltaBabies = expectedBabies - totalSlots;
                        animalReplacementOrSurplus = (long)Math.Round(deltaBabies * babyCost);
                    }
                    else
                    {
                        // In continuous milk/egg mode, adult stays alive forever! You only feed 9 favorite food/day!
                        animalReplacementOrSurplus = 0;
                    }

                    long totalFeedCost = totalSlots * feedCostPerSlot;
                    long totalRev = (long)Math.Round(totalSlots * outUnitsPerSlot * netOut);
                    long dailyNet = totalRev - totalFeedCost + animalReplacementOrSurplus;
                    long perPlotCost = (totalFeedCost - Math.Min(0L, animalReplacementOrSurplus)) / plots;
                    int focusSpent = a.IsButcherMode ? (nurturedSlots * focusPerSlot) : 0;

                    animalRows.Add(new FarmCalcRow
                    {
                        KindLabel = a.ModeLabel,
                        Tier = a.Tier,
                        ProductId = a.OutputId,
                        TitlePt = string.Format("{0} → {1}", a.AnimalNamePt, a.OutputNamePt),
                        Icon = _services.Icons.GetIcon(a.OutputId, 1, AmericasMarketClient.BuildIconUrl(a.OutputId, 1)),
                        ChosenCity = city,
                        HasCityBonus = hasBonus,
                        BonusCitiesLabel = a.BonusCity,
                        SeedOrFeedCostPerPlot = perPlotCost,
                        CostBreakdownLabel = string.Format(FormatHelpers.PtBr, "Ração favorita: 81x {0}/terreno ({1:N0}/un.)", a.FavFoodNamePt, foodCost),
                        AvgUnitsPerPlot = Math.Round(outUnitsPerSlot * 9.0, 1),
                        UnitNetSellPrice = netOut,
                        GrossPlotRevenue = (long)Math.Round(outUnitsPerSlot * 9.0 * netOut),
                        NetProfitPerPlot = dailyNet / plots,
                        TotalPlotsSimulated = plots,
                        FocusPerSlot = focusPerSlot,
                        TotalFocusUsed = focusSpent,
                        DailyTotalProfit = dailyNet,
                        MonthlyTotalProfit = dailyNet * 30L,
                        SilverPerFocus = focusSpent > 0 ? (double)dailyNet / focusSpent : 0.0
                    });
                }

                animalRows.Sort((a, b) => b.DailyTotalProfit.CompareTo(a.DailyTotalProfit));
                output.AnimalRows = animalRows;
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
            return v < 0 ? 0 : (v > 100 ? 100 : v);
        }

        private static List<CropHerbDef> BuildCropsAndHerbs()
        {
            return new List<CropHerbDef>
            {
                // Crops (Horta)
                Crop("crop", 1, "T1_CARROT", "Cenouras", "T1_FARM_CARROT_SEED", "Semente de Cenoura", 2000, 0.0000, 2.0000, new string[] { "Lymhurst", "Brecilien" }),
                Crop("crop", 2, "T2_BEAN", "Feijões", "T2_FARM_BEAN_SEED", "Semente de Feijão", 3000, 0.3333, 1.6667, new string[] { "Bridgewatch", "Brecilien" }),
                Crop("crop", 3, "T3_WHEAT", "Feixe de Trigo", "T3_FARM_WHEAT_SEED", "Semente de Trigo", 5000, 0.6000, 1.4000, new string[] { "Martlock", "Brecilien" }),
                Crop("crop", 4, "T4_TURNIP", "Nabos", "T4_FARM_TURNIP_SEED", "Semente de Nabo", 7500, 0.7333, 1.2667, new string[] { "Fort Sterling", "Brecilien" }),
                Crop("crop", 5, "T5_CABBAGE", "Repolho", "T5_FARM_CABBAGE_SEED", "Semente de Repolho", 10000, 0.8000, 1.2000, new string[] { "Thetford", "Brecilien" }),
                Crop("crop", 6, "T6_POTATO", "Batatas", "T6_FARM_POTATO_SEED", "Semente de Batata", 15000, 0.8667, 1.1333, new string[] { "Martlock", "Brecilien" }),
                Crop("crop", 7, "T7_CORN", "Milho", "T7_FARM_CORN_SEED", "Semente de Milho", 22500, 0.9111, 1.0889, new string[] { "Bridgewatch", "Brecilien" }),
                Crop("crop", 8, "T8_PUMPKIN", "Abóbora", "T8_FARM_PUMPKIN_SEED", "Semente de Abóbora", 30000, 0.9333, 1.0667, new string[] { "Lymhurst", "Brecilien" }),

                // Herbs (Jardim de Ervas)
                Crop("herb", 2, "T2_AGARIC", "Agárico Arcano", "T2_FARM_AGARIC_SEED", "Semente de Agárico", 3000, 0.3333, 1.6667, new string[] { "Thetford" }),
                Crop("herb", 3, "T3_COMFREY", "Confrei Folha-Brilhante", "T3_FARM_COMFREY_SEED", "Semente de Confrei", 5000, 0.6000, 1.4000, new string[] { "Lymhurst", "Caerleon" }),
                Crop("herb", 4, "T4_BURDOCK", "Bardana Dentada", "T4_FARM_BURDOCK_SEED", "Semente de Bardana", 7500, 0.7333, 1.2667, new string[] { "Lymhurst" }),
                Crop("herb", 5, "T5_TEASEL", "Cardo-Dragão", "T5_FARM_TEASEL_SEED", "Semente de Cardo", 10000, 0.8000, 1.2000, new string[] { "Bridgewatch" }),
                Crop("herb", 6, "T6_FOXGLOVE", "Dedaleira Ilusória", "T6_FARM_FOXGLOVE_SEED", "Semente de Dedaleira", 15000, 0.8667, 1.1333, new string[] { "Martlock" }),
                Crop("herb", 7, "T7_MULLEIN", "Verbasco Tocado pelo Fogo", "T7_FARM_MULLEIN_SEED", "Semente de Verbasco", 22500, 0.9111, 1.0889, new string[] { "Thetford" }),
                Crop("herb", 8, "T8_YARROW", "Mil-folhas Carniceiro", "T8_FARM_YARROW_SEED", "Semente de Mil-folhas", 30000, 0.9333, 1.0667, new string[] { "Fort Sterling" })
            };
        }

        private static CropHerbDef Crop(
            string kind, int tier, string prodId, string prodPt, string seedId, string seedPt,
            long npcPrice, double unwatered, double watered, string[] cities)
        {
            return new CropHerbDef
            {
                Kind = kind,
                Tier = tier,
                ProductId = prodId,
                ProductNamePt = prodPt,
                SeedId = seedId,
                SeedNamePt = seedPt,
                NpcSeedPrice = npcPrice,
                UnwateredReturn = unwatered,
                WateredReturn = watered,
                BonusCities = cities
            };
        }

        private static List<AnimalDef> BuildAnimals()
        {
            return new List<AnimalDef>
            {
                // Continuous Produce (Eggs / Milk) — Adult is kept!
                Anim(3, "Galinhas", "Ovos Diários", false, "T3_FARM_CHICKEN_BABY", 5000, "T3_WHEAT", "Trigo", "T3_EGG", "Ovos de Galinha", 18.0, 0, 0, "Fort Sterling"),
                Anim(4, "Cabras", "Leite Diário", false, "T4_FARM_GOAT_BABY", 7500, "T4_TURNIP", "Nabo", "T4_MILK", "Leite de Cabra", 18.0, 0, 0, "Bridgewatch"),
                Anim(5, "Gansos", "Ovos Diários", false, "T5_FARM_GOOSE_BABY", 10000, "T5_CABBAGE", "Repolho", "T5_EGG", "Ovos de Ganso", 18.0, 0, 0, "Lymhurst"),
                Anim(6, "Ovelhas", "Leite Diário", false, "T6_FARM_SHEEP_BABY", 15000, "T6_POTATO", "Batata", "T6_MILK", "Leite de Ovelha", 18.0, 0, 0, "Fort Sterling"),
                Anim(8, "Vacas", "Leite Diário", false, "T8_FARM_COW_BABY", 30000, "T8_PUMPKIN", "Abóbora", "T8_MILK", "Leite de Vaca", 18.0, 0, 0, "Martlock"),

                // Raising + Butchering for Raw Meat
                Anim(3, "Galinhas", "Abate (Carne)", true, "T3_FARM_CHICKEN_BABY", 5000, "T3_WHEAT", "Trigo", "T3_MEAT", "Carne de Frango", 18.0, 0.60, 1.40, "Fort Sterling"),
                Anim(4, "Cabras", "Abate (Carne)", true, "T4_FARM_GOAT_BABY", 7500, "T4_TURNIP", "Nabo", "T4_MEAT", "Carne de Cabra", 18.0, 0.73, 1.27, "Bridgewatch"),
                Anim(5, "Gansos", "Abate (Carne)", true, "T5_FARM_GOOSE_BABY", 10000, "T5_CABBAGE", "Repolho", "T5_MEAT", "Carne de Ganso", 18.0, 0.80, 1.20, "Lymhurst"),
                Anim(6, "Ovelhas", "Abate (Carne)", true, "T6_FARM_SHEEP_BABY", 15000, "T6_POTATO", "Batata", "T6_MEAT", "Carne de Carneiro", 18.0, 0.87, 1.13, "Fort Sterling"),
                Anim(7, "Porcos", "Abate (Carne)", true, "T7_FARM_PIG_BABY", 22500, "T7_CORN", "Milho", "T7_MEAT", "Carne de Porco", 18.0, 0.91, 1.09, "Thetford"),
                Anim(8, "Vacas", "Abate (Carne)", true, "T8_FARM_COW_BABY", 30000, "T8_PUMPKIN", "Abóbora", "T8_MEAT", "Carne Bovina", 18.0, 0.93, 1.07, "Martlock")
            };
        }

        private static AnimalDef Anim(
            int tier, string namePt, string mode, bool butcher, string babyId, long npcBaby,
            string foodId, string foodPt, string outId, string outPt, double baseOut,
            double baseRet, double nurtRet, string bonusCity)
        {
            return new AnimalDef
            {
                Tier = tier,
                AnimalNamePt = namePt,
                ModeLabel = mode,
                IsButcherMode = butcher,
                BabyId = babyId,
                NpcBabyFallback = npcBaby,
                FavFoodId = foodId,
                FavFoodNamePt = foodPt,
                OutputId = outId,
                OutputNamePt = outPt,
                BaseOutputPerSlot = baseOut,
                BaseOffspringReturn = baseRet,
                NurturedOffspringReturn = nurtRet,
                BonusCity = bonusCity
            };
        }
    }
}
