using System;
using System.Collections.Generic;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class AnalyzeRequest
    {
        public long Budget { get; set; }
        public bool HasPremium { get; set; }
        public string BuyMode { get; set; }
        public string SellMode { get; set; }
        public string OriginPreset { get; set; }
        public string DestPreset { get; set; }
        public string TargetMarket { get; set; } // Kept for backward settings compatibility
        public string RouteMode { get; set; }
        public string[] OriginCities { get; set; }
        public string[] DestMarkets { get; set; }
        public bool AllowSameCityFlip { get; set; }
        public bool SameCityOnly { get; set; }
        public string[] Categories { get; set; }
        public int[] Tiers { get; set; }
        public int[] Enchants { get; set; }
        public int[] Qualities { get; set; }
        public double MaxAgeHours { get; set; }
        public long MinProfitPerUnit { get; set; }
        public double MinRoiPercent { get; set; }
        public double MaxBudgetSharePercent { get; set; }
        public bool OnlyAffordable { get; set; }
        public bool ForceRefresh { get; set; }

        public AnalyzeRequest()
        {
            Budget = 1500000;
            HasPremium = true;
            BuyMode = "instant";
            SellMode = "best";
            OriginPreset = "selected_royals";
            DestPreset = "all_markets";
            TargetMarket = "";
            RouteMode = "single_city";
            OriginCities = new string[] { "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
            DestMarkets = new string[] { "Black Market", "Caerleon", "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
            AllowSameCityFlip = false;
            SameCityOnly = false;
            Categories = new string[] { "bags_capes", "plate_armor", "leather_armor", "cloth_armor", "warrior_weapons", "hunter_weapons", "mage_weapons", "offhands", "consumables", "mounts_materials" };
            Tiers = new int[] { 4, 5, 6, 7, 8 };
            Enchants = new int[] { 0, 1, 2, 3 };
            Qualities = new int[] { 1, 2, 3 };
            MaxAgeHours = 8.0;
            MinProfitPerUnit = 1500;
            MinRoiPercent = 10.0;
            MaxBudgetSharePercent = 25.0;
            OnlyAffordable = true;
            ForceRefresh = false;
        }
    }

    public class RawPriceRecord
    {
        public string item_id { get; set; }
        public string city { get; set; }
        public int quality { get; set; }
        public long sell_price_min { get; set; }
        public string sell_price_min_date { get; set; }
        public long sell_price_max { get; set; }
        public string sell_price_max_date { get; set; }
        public long buy_price_min { get; set; }
        public string buy_price_min_date { get; set; }
        public long buy_price_max { get; set; }
        public string buy_price_max_date { get; set; }
    }

    public class HistoryPoint
    {
        public long item_count { get; set; }
        public double avg_price { get; set; }
        public string timestamp { get; set; }
    }

    public class RawHistoryRecord
    {
        public string location { get; set; }
        public string item_id { get; set; }
        public int quality { get; set; }
        public List<HistoryPoint> data { get; set; }
    }

    public class HistoryStats
    {
        public double AvgDailyVolume { get; set; }
        public long TotalUnits7d { get; set; }
        public long AvgPrice7d { get; set; }
        public int DaysObserved { get; set; }
        public bool Loaded { get; set; }
    }

    public class OpportunityResult
    {
        public string ItemId { get; set; }
        public string NamePt { get; set; }
        public string NameEn { get; set; }
        public string SearchNamePt { get; set; }
        public string SearchNameEn { get; set; }
        public string Category { get; set; }
        public string CategoryLabel { get; set; }
        public int Tier { get; set; }
        public int Enchant { get; set; }
        public string TierDisplay { get; set; }

        public int BuyQuality { get; set; }
        public string BuyQualityName { get; set; }
        public int SellQuality { get; set; }
        public string SellQualityName { get; set; }

        public string OriginCity { get; set; }
        public int TotalJumps { get; set; }
        public int RedZonesToCross { get; set; }
        public string BuyMethod { get; set; }
        public string BuyMethodLabel { get; set; }
        public long RawBuyPrice { get; set; }
        public long BuySetupFee { get; set; }
        public long UnitBuyCost { get; set; }
        public int BuyAgeMinutes { get; set; }

        public string DestMarket { get; set; }
        public string DestMarketLabel { get; set; }
        public string SellMethod { get; set; }
        public string SellMethodLabel { get; set; }
        public long RawSellPrice { get; set; }
        public long SellSetupFee { get; set; }
        public long SellTax { get; set; }
        public long UnitNetRevenue { get; set; }
        public int SellAgeMinutes { get; set; }

        public long UnitNetProfit { get; set; }
        public double RoiPercent { get; set; }
        public int MaxAffordableUnits { get; set; }

        public bool HistoryChecked { get; set; }
        public double AvgDailyVolume { get; set; }
        public long TotalUnits7d { get; set; }
        public long AvgPrice7d { get; set; }

        public string Confidence { get; set; }
        public string ConfidenceLabel { get; set; }
        public string WarningReason { get; set; }
        public bool IsSuspicious { get; set; }
        public double Score { get; set; }
        public string IconUrl { get; set; }
    }

    public class AllocationEntry
    {
        public OpportunityResult Opportunity { get; set; }
        public int RecommendedQty { get; set; }
        public long TotalCost { get; set; }
        public long TotalNetRevenue { get; set; }
        public long TotalNetProfit { get; set; }
        public double BudgetSharePercent { get; set; }
        public string ReasonNote { get; set; }
    }

    public class CityPlanSummary
    {
        public string City { get; set; } // Label shown on card (e.g. "Martlock → Caerleon" or "Fort Sterling → Lymhurst")
        public string PrimaryOriginCity { get; set; }
        public string PrimaryDestMarket { get; set; }
        public int TotalJumps { get; set; }
        public int RedZones { get; set; }
        public int DistinctItems { get; set; }
        public int TotalUnits { get; set; }
        public long TotalInvested { get; set; }
        public long RemainingBudget { get; set; }
        public long ExpectedNetRevenue { get; set; }
        public long ExpectedNetProfit { get; set; }
        public double PortfolioRoiPercent { get; set; }
        public List<AllocationEntry> Items { get; set; }

        public CityPlanSummary()
        {
            Items = new List<AllocationEntry>();
        }
    }

    public class AnalyzeResponse
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string ServerName { get; set; }
        public string GeneratedAtLocal { get; set; }
        public bool UsedCachedPrices { get; set; }
        public int ScannedItemCount { get; set; }
        public int RawPriceRecordsCount { get; set; }
        public int TotalOpportunities { get; set; }
        public long ElapsedMs { get; set; }

        public long Budget { get; set; }
        public string SelectedRouteMode { get; set; }
        public string ComparisonStripHeading { get; set; }
        public CityPlanSummary RecommendedPlan { get; set; }
        public List<CityPlanSummary> SingleCityComparison { get; set; }
        public List<OpportunityResult> Opportunities { get; set; }

        public AnalyzeResponse()
        {
            SingleCityComparison = new List<CityPlanSummary>();
            Opportunities = new List<OpportunityResult>();
        }
    }
}
