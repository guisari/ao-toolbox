using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using AOToolbox.Core;
using AOToolbox.Modules.RoutePlanner;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class MarketAnalyzer
    {
        private const string AmericasPricesBaseUrl = "https://west.albion-online-data.com/api/v2/stats/prices/";
        private const string AmericasHistoryBaseUrl = "https://west.albion-online-data.com/api/v2/stats/history/";
        private const int MaxUrlLength = 3200;
        private const int MaxParallelRequests = 5;

        private readonly CatalogManager _catalog;
        private readonly HttpClient _http;

        private string _lastPriceCacheKey;
        private DateTime _lastPriceCacheUtc;
        private List<RawPriceRecord> _lastPriceRecords;
        private readonly object _priceCacheLock = new object();

        private readonly ConcurrentDictionary<string, Tuple<DateTime, HistoryStats>> _historyCache;

        public MarketAnalyzer(CatalogManager catalog, HttpClient http)
        {
            _catalog = catalog;
            _http = http;
            _lastPriceCacheKey = null;
            _lastPriceCacheUtc = DateTime.MinValue;
            _lastPriceRecords = null;
            _historyCache = new ConcurrentDictionary<string, Tuple<DateTime, HistoryStats>>(StringComparer.OrdinalIgnoreCase);
        }

        public static string FormatMarketLabel(string market)
        {
            if (string.Equals(market, "Black Market", StringComparison.OrdinalIgnoreCase))
                return "Mercado Negro (NPC)";
            if (string.Equals(market, "Caerleon", StringComparison.OrdinalIgnoreCase))
                return "Mercado de Caerleon";
            return "Mercado de " + (market ?? "");
        }

        public static string GetPhysicalCityForMarket(string market)
        {
            if (string.Equals(market, "Black Market", StringComparison.OrdinalIgnoreCase))
                return "Caerleon";
            return market ?? "Caerleon";
        }

        public AnalyzeResponse Analyze(AnalyzeRequest req)
        {
            Stopwatch sw = Stopwatch.StartNew();
            AnalyzeResponse resp = new AnalyzeResponse();
            resp.ServerName = AppVersion.DefaultServerLabel;
            resp.GeneratedAtLocal = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

            try
            {
                NormalizeRequest(req);
                resp.Budget = req.Budget;
                resp.SelectedRouteMode = req.RouteMode;

                bool bmOnly = req.DestMarkets.Length == 1 &&
                              string.Equals(req.DestMarkets[0], "Black Market", StringComparison.OrdinalIgnoreCase);

                List<CatalogItem> items = _catalog.QueryItems(req.Categories, req.Tiers, req.Enchants, bmOnly);
                resp.ScannedItemCount = items.Count;

                if (items.Count == 0)
                {
                    resp.Ok = true;
                    resp.RecommendedPlan = new CityPlanSummary { City = "Nenhuma", RemainingBudget = req.Budget };
                    sw.Stop();
                    resp.ElapsedMs = sw.ElapsedMilliseconds;
                    return resp;
                }

                HashSet<string> locSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> locations = new List<string>();
                for (int i = 0; i < req.OriginCities.Length; i++)
                {
                    string c = (req.OriginCities[i] ?? "").Trim();
                    if (!string.IsNullOrEmpty(c) && locSet.Add(c)) locations.Add(c);
                }
                for (int i = 0; i < req.DestMarkets.Length; i++)
                {
                    string m = (req.DestMarkets[i] ?? "").Trim();
                    if (!string.IsNullOrEmpty(m) && locSet.Add(m)) locations.Add(m);
                }

                bool usedCache;
                List<RawPriceRecord> rawPrices = FetchPricesBatched(items, locations, req.Qualities, req.ForceRefresh, out usedCache);
                resp.UsedCachedPrices = usedCache;
                resp.RawPriceRecordsCount = rawPrices.Count;

                List<OpportunityResult> candidates = ComputeCandidateOpportunities(req, rawPrices);
                EnrichWithHistoryAndScore(candidates, req.DestMarkets);

                if (string.Equals(req.SellMode, "best", StringComparison.OrdinalIgnoreCase))
                {
                    candidates = SelectBestSellMethodPerPair(candidates);
                }

                candidates.Sort((a, b) =>
                {
                    if (a.IsSuspicious != b.IsSuspicious)
                        return a.IsSuspicious ? 1 : -1;
                    int scoreCmp = b.Score.CompareTo(a.Score);
                    if (scoreCmp != 0) return scoreCmp;
                    return b.UnitNetProfit.CompareTo(a.UnitNetProfit);
                });

                resp.TotalOpportunities = candidates.Count;

                string stripHeading;
                List<CityPlanSummary> routePlans = BuildComparisonPlans(candidates, req, out stripHeading);
                resp.ComparisonStripHeading = stripHeading;
                resp.SingleCityComparison = routePlans;

                if (string.Equals(req.RouteMode, "multi_city", StringComparison.OrdinalIgnoreCase))
                {
                    int maxRed = 0;
                    int maxJumps = 0;
                    CityPlanSummary multiPlan = BuildPortfolioPlan("Multi-Rotas (Lucro Máximo Geral)", "", "", 0, 0, candidates, req);
                    for (int i = 0; i < multiPlan.Items.Count; i++)
                    {
                        OpportunityResult o = multiPlan.Items[i].Opportunity;
                        if (o.RedZonesToCross > maxRed) maxRed = o.RedZonesToCross;
                        maxJumps += o.TotalJumps;
                    }
                    multiPlan.RedZones = maxRed;
                    multiPlan.TotalJumps = maxJumps;
                    resp.RecommendedPlan = multiPlan;
                }
                else
                {
                    resp.RecommendedPlan = routePlans.Count > 0
                        ? routePlans[0]
                        : new CityPlanSummary { City = "Nenhuma", RemainingBudget = req.Budget };
                }

                resp.Opportunities = candidates.Take(350).ToList();
                resp.Ok = true;
            }
            catch (Exception ex)
            {
                resp.Ok = false;
                resp.Error = ex.Message;
            }

            sw.Stop();
            resp.ElapsedMs = sw.ElapsedMilliseconds;
            return resp;
        }

        private static List<CityPlanSummary> BuildComparisonPlans(
            List<OpportunityResult> candidates,
            AnalyzeRequest req,
            out string heading)
        {
            List<CityPlanSummary> plans = new List<CityPlanSummary>();

            if (req.SameCityOnly)
            {
                heading = "Comparativo de Flip Local na Mesma Cidade (sem viagem — clique para filtrar o carrinho):";
                for (int i = 0; i < req.OriginCities.Length; i++)
                {
                    string city = req.OriginCities[i];
                    List<OpportunityResult> sub = candidates.Where(o =>
                        string.Equals(o.OriginCity, city, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(GetPhysicalCityForMarket(o.DestMarket), city, StringComparison.OrdinalIgnoreCase)).ToList();
                    plans.Add(BuildPortfolioPlan(city + " (Local)", city, city, 0, 0, sub, req));
                }
            }
            else if (req.OriginCities.Length == 1 && req.DestMarkets.Length > 1)
            {
                string orig = req.OriginCities[0];
                heading = "Comparativo por Destino comprando em " + orig + " (clique para ver o carrinho e abrir a rota):";

                // Group Black Market + Caerleon together OR show each selected destination market!
                // Showing each distinct physical destination city (with Caerleon combining BM+Caerleon if both selected, or individual markets)
                for (int d = 0; d < req.DestMarkets.Length; d++)
                {
                    string dm = req.DestMarkets[d];
                    int jumps;
                    int reds;
                    RoyalContinentGraph.Shared.GetCityPairMetrics(orig, dm, out jumps, out reds);
                    string shortDest = string.Equals(dm, "Black Market", StringComparison.OrdinalIgnoreCase) ? "Mercado Negro" : dm;
                    List<OpportunityResult> sub = candidates.Where(o =>
                        string.Equals(o.OriginCity, orig, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(o.DestMarket, dm, StringComparison.OrdinalIgnoreCase)).ToList();
                    plans.Add(BuildPortfolioPlan(orig + " → " + shortDest, orig, dm, jumps, reds, sub, req));
                }
            }
            else
            {
                // Group by single-trip physical route: (OriginCity -> PhysicalDestCity)
                // Note: if going to Caerleon, one trip carries both Black Market and Caerleon items!
                HashSet<string> destPhysSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> destPhysCities = new List<string>();
                for (int d = 0; d < req.DestMarkets.Length; d++)
                {
                    string phys = GetPhysicalCityForMarket(req.DestMarkets[d]);
                    if (destPhysSet.Add(phys)) destPhysCities.Add(phys);
                }

                if (destPhysCities.Count == 1)
                {
                    string targetPhys = destPhysCities[0];
                    heading = "Comparativo por Cidade de Compra rumo a " + targetPhys + " (clique em um card para selecionar a rota):";
                    for (int c = 0; c < req.OriginCities.Length; c++)
                    {
                        string orig = req.OriginCities[c];
                        int jumps;
                        int reds;
                        RoyalContinentGraph.Shared.GetCityPairMetrics(orig, targetPhys, out jumps, out reds);
                        List<OpportunityResult> sub = candidates.Where(o =>
                            string.Equals(o.OriginCity, orig, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(GetPhysicalCityForMarket(o.DestMarket), targetPhys, StringComparison.OrdinalIgnoreCase)).ToList();
                        plans.Add(BuildPortfolioPlan(orig + " → " + targetPhys, orig, targetPhys, jumps, reds, sub, req));
                    }
                }
                else
                {
                    heading = "Melhores Rotas Diretas Cidade → Destino (clique em um card para focar naquela viagem única):";
                    List<CityPlanSummary> allPairs = new List<CityPlanSummary>();
                    for (int c = 0; c < req.OriginCities.Length; c++)
                    {
                        string orig = req.OriginCities[c];
                        for (int d = 0; d < destPhysCities.Count; d++)
                        {
                            string destPhys = destPhysCities[d];
                            if (!req.AllowSameCityFlip && string.Equals(orig, destPhys, StringComparison.OrdinalIgnoreCase))
                                continue;

                            List<OpportunityResult> sub = candidates.Where(o =>
                                string.Equals(o.OriginCity, orig, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(GetPhysicalCityForMarket(o.DestMarket), destPhys, StringComparison.OrdinalIgnoreCase)).ToList();
                            if (sub.Count == 0) continue;

                            int jumps;
                            int reds;
                            RoyalContinentGraph.Shared.GetCityPairMetrics(orig, destPhys, out jumps, out reds);
                            string label = string.Equals(orig, destPhys, StringComparison.OrdinalIgnoreCase)
                                ? (orig + " (Local)")
                                : (orig + " → " + destPhys);
                            allPairs.Add(BuildPortfolioPlan(label, orig, destPhys, jumps, reds, sub, req));
                        }
                    }

                    allPairs.Sort((a, b) =>
                    {
                        int cmp = b.ExpectedNetProfit.CompareTo(a.ExpectedNetProfit);
                        if (cmp != 0) return cmp;
                        return a.RedZones.CompareTo(b.RedZones);
                    });

                    plans = allPairs.Take(6).ToList();
                    return plans;
                }
            }

            plans.Sort((a, b) =>
            {
                int cmp = b.ExpectedNetProfit.CompareTo(a.ExpectedNetProfit);
                if (cmp != 0) return cmp;
                return a.RedZones.CompareTo(b.RedZones);
            });
            return plans;
        }

        private static void NormalizeRequest(AnalyzeRequest req)
        {
            if (req.Budget < 0) req.Budget = 0;
            if (string.IsNullOrEmpty(req.BuyMode)) req.BuyMode = "instant";
            if (string.IsNullOrEmpty(req.SellMode)) req.SellMode = "best";
            if (string.IsNullOrEmpty(req.RouteMode)) req.RouteMode = "single_city";
            if (req.OriginCities == null || req.OriginCities.Length == 0)
            {
                req.OriginCities = new string[] { "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
            }

            if (req.DestMarkets == null || req.DestMarkets.Length == 0)
            {
                if (string.Equals(req.TargetMarket, "black_market", StringComparison.OrdinalIgnoreCase))
                    req.DestMarkets = new string[] { "Black Market" };
                else if (string.Equals(req.TargetMarket, "caerleon", StringComparison.OrdinalIgnoreCase))
                    req.DestMarkets = new string[] { "Caerleon" };
                else if (string.Equals(req.TargetMarket, "both", StringComparison.OrdinalIgnoreCase))
                    req.DestMarkets = new string[] { "Black Market", "Caerleon" };
                else
                    req.DestMarkets = new string[] { "Black Market", "Caerleon", "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford" };
            }

            if (req.Tiers == null || req.Tiers.Length == 0) req.Tiers = new int[] { 4, 5, 6, 7, 8 };
            if (req.Enchants == null || req.Enchants.Length == 0) req.Enchants = new int[] { 0, 1, 2, 3 };
            if (req.Qualities == null || req.Qualities.Length == 0) req.Qualities = new int[] { 1, 2, 3 };
            if (req.MaxAgeHours <= 0) req.MaxAgeHours = 8.0;
            if (req.MaxBudgetSharePercent <= 0 || req.MaxBudgetSharePercent > 100) req.MaxBudgetSharePercent = 25.0;
        }

        private List<RawPriceRecord> FetchPricesBatched(
            List<CatalogItem> items,
            List<string> locations,
            int[] qualities,
            bool forceRefresh,
            out bool usedCache)
        {
            string locParam = string.Join(",", locations.Select(Uri.EscapeDataString));
            string qualParam = string.Join(",", qualities.OrderBy(q => q));
            string sig = string.Format("{0}|{1}|count={2}|first={3}|last={4}",
                locParam, qualParam, items.Count, items[0].Id, items[items.Count - 1].Id);

            lock (_priceCacheLock)
            {
                if (!forceRefresh &&
                    _lastPriceRecords != null &&
                    string.Equals(_lastPriceCacheKey, sig, StringComparison.Ordinal) &&
                    (DateTime.UtcNow - _lastPriceCacheUtc).TotalSeconds < 120)
                {
                    usedCache = true;
                    return _lastPriceRecords;
                }
            }

            usedCache = false;
            string querySuffix = string.Format(".json?locations={0}&qualities={1}", locParam, qualParam);
            List<string> urls = new List<string>();
            List<string> currentBatch = new List<string>();
            int currentLen = AmericasPricesBaseUrl.Length + querySuffix.Length;

            for (int i = 0; i < items.Count; i++)
            {
                string id = items[i].Id;
                int addLen = id.Length + 1;
                if (currentBatch.Count > 0 && (currentLen + addLen) > MaxUrlLength)
                {
                    urls.Add(AmericasPricesBaseUrl + string.Join(",", currentBatch) + querySuffix);
                    currentBatch.Clear();
                    currentLen = AmericasPricesBaseUrl.Length + querySuffix.Length;
                }
                currentBatch.Add(id);
                currentLen += addLen;
            }
            if (currentBatch.Count > 0)
            {
                urls.Add(AmericasPricesBaseUrl + string.Join(",", currentBatch) + querySuffix);
            }

            ConcurrentBag<List<RawPriceRecord>> bag = new ConcurrentBag<List<RawPriceRecord>>();
            SemaphoreSlim sem = new SemaphoreSlim(MaxParallelRequests);
            List<Task> tasks = new List<Task>(urls.Count);

            for (int u = 0; u < urls.Count; u++)
            {
                string url = urls[u];
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        List<RawPriceRecord> chunk = await FetchJsonListWithRetry<RawPriceRecord>(url).ConfigureAwait(false);
                        if (chunk != null && chunk.Count > 0) bag.Add(chunk);
                    }
                    finally
                    {
                        sem.Release();
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());

            List<RawPriceRecord> merged = new List<RawPriceRecord>();
            foreach (List<RawPriceRecord> part in bag) merged.AddRange(part);

            lock (_priceCacheLock)
            {
                _lastPriceCacheKey = sig;
                _lastPriceCacheUtc = DateTime.UtcNow;
                _lastPriceRecords = merged;
            }
            return merged;
        }

        private List<OpportunityResult> ComputeCandidateOpportunities(
            AnalyzeRequest req,
            List<RawPriceRecord> rawPrices)
        {
            double taxRate = req.HasPremium ? 0.04 : 0.08;
            double setupRate = 0.025;
            double maxAgeMinutes = req.MaxAgeHours * 60.0;
            HashSet<string> originSet = new HashSet<string>(req.OriginCities, StringComparer.OrdinalIgnoreCase);
            HashSet<string> destSet = new HashSet<string>(req.DestMarkets, StringComparer.OrdinalIgnoreCase);

            bool forceAllowSame = req.SameCityOnly ||
                                  req.AllowSameCityFlip ||
                                  (req.OriginCities.Length == 1 && req.DestMarkets.Length == 1 &&
                                   string.Equals(req.OriginCities[0], req.DestMarkets[0], StringComparison.OrdinalIgnoreCase));

            Dictionary<string, List<RawPriceRecord>> byItem = new Dictionary<string, List<RawPriceRecord>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rawPrices.Count; i++)
            {
                RawPriceRecord r = rawPrices[i];
                if (r == null || string.IsNullOrEmpty(r.item_id) || string.IsNullOrEmpty(r.city)) continue;
                if (r.sell_price_min <= 0 && r.buy_price_max <= 0) continue;

                List<RawPriceRecord> list;
                if (!byItem.TryGetValue(r.item_id, out list))
                {
                    list = new List<RawPriceRecord>();
                    byItem[r.item_id] = list;
                }
                list.Add(r);
            }

            List<OpportunityResult> results = new List<OpportunityResult>();

            foreach (KeyValuePair<string, List<RawPriceRecord>> kvp in byItem)
            {
                CatalogItem meta = _catalog.GetById(kvp.Key);
                if (meta == null) continue;

                List<RawPriceRecord> records = kvp.Value;
                List<RawPriceRecord> origins = new List<RawPriceRecord>();
                List<RawPriceRecord> destinations = new List<RawPriceRecord>();

                for (int i = 0; i < records.Count; i++)
                {
                    RawPriceRecord rec = records[i];
                    if (originSet.Contains(rec.city)) origins.Add(rec);
                    if (destSet.Contains(rec.city))
                    {
                        if (string.Equals(rec.city, "Black Market", StringComparison.OrdinalIgnoreCase) && !meta.BlackMarketEligible)
                            continue;
                        destinations.Add(rec);
                    }
                }

                if (origins.Count == 0 || destinations.Count == 0) continue;

                for (int o = 0; o < origins.Count; o++)
                {
                    RawPriceRecord orig = origins[o];

                    string actualBuyMethod;
                    long rawBuyPrice;
                    long buySetupFee;
                    long unitBuyCost;
                    int buyAgeMin;

                    if (!TryComputeOriginBuy(orig, req.BuyMode, setupRate, maxAgeMinutes,
                        out actualBuyMethod, out rawBuyPrice, out buySetupFee, out unitBuyCost, out buyAgeMin))
                    {
                        continue;
                    }

                    if (unitBuyCost <= 0) continue;
                    if (req.OnlyAffordable && req.Budget > 0 && unitBuyCost > req.Budget) continue;

                    for (int d = 0; d < destinations.Count; d++)
                    {
                        RawPriceRecord dest = destinations[d];
                        bool isBlackMarket = string.Equals(dest.city, "Black Market", StringComparison.OrdinalIgnoreCase);
                        bool exactSameMarket = string.Equals(orig.city, dest.city, StringComparison.OrdinalIgnoreCase);
                        bool samePhysCity = string.Equals(orig.city, GetPhysicalCityForMarket(dest.city), StringComparison.OrdinalIgnoreCase);

                        if (req.SameCityOnly && !samePhysCity) continue;
                        if (!forceAllowSame && exactSameMarket) continue;

                        if (string.Equals(req.SellMode, "instant", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(req.SellMode, "best", StringComparison.OrdinalIgnoreCase))
                        {
                            bool qualityCompatible = isBlackMarket
                                ? (orig.quality >= dest.quality)
                                : (orig.quality == dest.quality);

                            if (qualityCompatible && dest.buy_price_max > 0)
                            {
                                int sellAge = ParseUtcAgeMinutes(dest.buy_price_max_date);
                                if (sellAge >= 0 && sellAge <= maxAgeMinutes)
                                {
                                    long rawSell = dest.buy_price_max;
                                    long sellTax = (long)Math.Ceiling(rawSell * taxRate);
                                    long netRev = rawSell - sellTax;
                                    long netProfit = netRev - unitBuyCost;
                                    double roi = (netProfit * 100.0) / unitBuyCost;

                                    if (netProfit >= req.MinProfitPerUnit && roi >= req.MinRoiPercent)
                                    {
                                        results.Add(CreateOpportunity(
                                            meta, orig, dest, actualBuyMethod, rawBuyPrice, buySetupFee, unitBuyCost, buyAgeMin,
                                            "instant", rawSell, 0L, sellTax, netRev, sellAge, netProfit, roi, req.Budget));
                                    }
                                }
                            }
                        }

                        if (string.Equals(req.SellMode, "order", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(req.SellMode, "best", StringComparison.OrdinalIgnoreCase))
                        {
                            if (orig.quality == dest.quality && dest.sell_price_min > 2)
                            {
                                // Note: if exactSameMarket and actualBuyMethod == "instant", sell_price_min - 1 cannot exceed sell_price_min
                                int sellAge = ParseUtcAgeMinutes(dest.sell_price_min_date);
                                if (sellAge >= 0 && sellAge <= maxAgeMinutes)
                                {
                                    long rawSell = dest.sell_price_min - 1;
                                    long sellSetup = (long)Math.Ceiling(rawSell * setupRate);
                                    long sellTax = (long)Math.Ceiling(rawSell * taxRate);
                                    long netRev = rawSell - sellSetup - sellTax;
                                    long netProfit = netRev - unitBuyCost;
                                    double roi = (netProfit * 100.0) / unitBuyCost;

                                    if (netProfit >= req.MinProfitPerUnit && roi >= req.MinRoiPercent)
                                    {
                                        results.Add(CreateOpportunity(
                                            meta, orig, dest, actualBuyMethod, rawBuyPrice, buySetupFee, unitBuyCost, buyAgeMin,
                                            "order", rawSell, sellSetup, sellTax, netRev, sellAge, netProfit, roi, req.Budget));
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return results;
        }

        private static bool TryComputeOriginBuy(
            RawPriceRecord orig,
            string requestedBuyMode,
            double setupRate,
            double maxAgeMinutes,
            out string actualMethod,
            out long rawBuy,
            out long setupFee,
            out long totalCost,
            out int ageMin)
        {
            actualMethod = "instant";
            rawBuy = 0;
            setupFee = 0;
            totalCost = 0;
            ageMin = -1;

            int sellMinAge = orig.sell_price_min > 0 ? ParseUtcAgeMinutes(orig.sell_price_min_date) : -1;
            bool hasValidInstant = sellMinAge >= 0 && sellMinAge <= maxAgeMinutes && orig.sell_price_min > 0;

            if (string.Equals(requestedBuyMode, "order", StringComparison.OrdinalIgnoreCase))
            {
                int buyMaxAge = orig.buy_price_max > 0 ? ParseUtcAgeMinutes(orig.buy_price_max_date) : -1;
                if (buyMaxAge >= 0 && buyMaxAge <= maxAgeMinutes && orig.buy_price_max > 0)
                {
                    long orderPrice = orig.buy_price_max + 1;
                    long orderFee = (long)Math.Ceiling(orderPrice * setupRate);
                    long orderTotal = orderPrice + orderFee;

                    if (hasValidInstant && orig.sell_price_min <= orderTotal)
                    {
                        actualMethod = "instant";
                        rawBuy = orig.sell_price_min;
                        setupFee = 0;
                        totalCost = orig.sell_price_min;
                        ageMin = sellMinAge;
                        return true;
                    }

                    actualMethod = "order";
                    rawBuy = orderPrice;
                    setupFee = orderFee;
                    totalCost = orderTotal;
                    ageMin = buyMaxAge;
                    return true;
                }
                return false;
            }

            if (hasValidInstant)
            {
                actualMethod = "instant";
                rawBuy = orig.sell_price_min;
                setupFee = 0;
                totalCost = orig.sell_price_min;
                ageMin = sellMinAge;
                return true;
            }

            return false;
        }

        private static OpportunityResult CreateOpportunity(
            CatalogItem meta,
            RawPriceRecord orig,
            RawPriceRecord dest,
            string buyMethod,
            long rawBuyPrice,
            long buySetupFee,
            long unitBuyCost,
            int buyAgeMin,
            string sellMethod,
            long rawSellPrice,
            long sellSetupFee,
            long sellTax,
            long unitNetRev,
            int sellAgeMin,
            long unitNetProfit,
            double roi,
            long budget)
        {
            int maxUnits = (budget > 0 && unitBuyCost > 0) ? (int)Math.Min(9999L, budget / unitBuyCost) : 0;
            int totalJumps;
            int redZones;
            RoyalContinentGraph.Shared.GetCityPairMetrics(orig.city, dest.city, out totalJumps, out redZones);

            return new OpportunityResult
            {
                ItemId = meta.Id,
                NamePt = meta.NamePt,
                NameEn = meta.NameEn,
                SearchNamePt = meta.SearchNamePt,
                SearchNameEn = meta.SearchNameEn,
                Category = meta.Category,
                CategoryLabel = CatalogManager.GetCategoryLabel(meta.Category),
                Tier = meta.Tier,
                Enchant = meta.Enchant,
                TierDisplay = string.Format("{0}.{1}", meta.Tier, meta.Enchant),
                BuyQuality = orig.quality,
                BuyQualityName = CatalogManager.GetQualityLabel(orig.quality),
                SellQuality = dest.quality,
                SellQualityName = CatalogManager.GetQualityLabel(dest.quality),
                OriginCity = orig.city,
                TotalJumps = totalJumps,
                RedZonesToCross = redZones,
                BuyMethod = buyMethod,
                BuyMethodLabel = buyMethod == "instant" ? "Compra Instantânea" : "Pedido de Compra",
                RawBuyPrice = rawBuyPrice,
                BuySetupFee = buySetupFee,
                UnitBuyCost = unitBuyCost,
                BuyAgeMinutes = buyAgeMin,
                DestMarket = dest.city,
                DestMarketLabel = FormatMarketLabel(dest.city),
                SellMethod = sellMethod,
                SellMethodLabel = sellMethod == "instant" ? "Venda Instantânea" : "Pedido de Venda",
                RawSellPrice = rawSellPrice,
                SellSetupFee = sellSetupFee,
                SellTax = sellTax,
                UnitNetRevenue = unitNetRev,
                SellAgeMinutes = sellAgeMin,
                UnitNetProfit = unitNetProfit,
                RoiPercent = Math.Round(roi, 2),
                MaxAffordableUnits = maxUnits,
                IconUrl = string.Format("https://render.albiononline.com/v1/item/{0}.png?quality={1}&size=64", Uri.EscapeDataString(meta.Id), orig.quality)
            };
        }

        private void EnrichWithHistoryAndScore(List<OpportunityResult> candidates, string[] destMarkets)
        {
            if (candidates.Count == 0) return;

            List<string> topItemIds = candidates
                .OrderByDescending(c => (c.SellMethod == "instant" ? 1.35 : 1.0) * Math.Min(c.RoiPercent, 150.0) * Math.Log10(Math.Max(10, c.UnitNetProfit)))
                .Select(c => c.ItemId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(130)
                .ToList();

            FetchHistoryForItems(topItemIds, destMarkets);

            for (int i = 0; i < candidates.Count; i++)
            {
                OpportunityResult opp = candidates[i];
                HistoryStats stats = LookupHistoryStats(opp.ItemId, opp.DestMarket, opp.SellQuality);
                if (stats != null && stats.Loaded)
                {
                    opp.HistoryChecked = true;
                    opp.AvgDailyVolume = Math.Round(stats.AvgDailyVolume, 1);
                    opp.TotalUnits7d = stats.TotalUnits7d;
                    opp.AvgPrice7d = stats.AvgPrice7d;
                }
                EvaluateConfidenceAndScore(opp);
            }
        }

        private void FetchHistoryForItems(List<string> itemIds, string[] destMarkets)
        {
            if (destMarkets == null || destMarkets.Length == 0) return;
            string marketsSig = string.Join(",", destMarkets.OrderBy(m => m, StringComparer.OrdinalIgnoreCase));

            List<string> uncached = new List<string>();
            DateTime now = DateTime.UtcNow;

            for (int i = 0; i < itemIds.Count; i++)
            {
                string markerKey = "ITEM_LOADED|" + itemIds[i] + "|" + marketsSig;
                Tuple<DateTime, HistoryStats> entry;
                if (!_historyCache.TryGetValue(markerKey, out entry) || (now - entry.Item1).TotalMinutes > 15)
                {
                    uncached.Add(itemIds[i]);
                }
            }

            if (uncached.Count == 0) return;

            string locParam = string.Join(",", destMarkets.Select(Uri.EscapeDataString));
            string startDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string querySuffix = string.Format(".json?locations={0}&date={1}&time-scale=24", locParam, startDate);

            List<string> urls = new List<string>();
            List<string> batch = new List<string>();
            int len = AmericasHistoryBaseUrl.Length + querySuffix.Length;

            for (int i = 0; i < uncached.Count; i++)
            {
                string id = uncached[i];
                if (batch.Count > 0 && (len + id.Length + 1) > MaxUrlLength)
                {
                    urls.Add(AmericasHistoryBaseUrl + string.Join(",", batch) + querySuffix);
                    batch.Clear();
                    len = AmericasHistoryBaseUrl.Length + querySuffix.Length;
                }
                batch.Add(id);
                len += id.Length + 1;
            }
            if (batch.Count > 0) urls.Add(AmericasHistoryBaseUrl + string.Join(",", batch) + querySuffix);

            SemaphoreSlim sem = new SemaphoreSlim(MaxParallelRequests);
            List<Task> tasks = new List<Task>();
            for (int u = 0; u < urls.Count; u++)
            {
                string url = urls[u];
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        List<RawHistoryRecord> records = await FetchJsonListWithRetry<RawHistoryRecord>(url).ConfigureAwait(false);
                        if (records == null) return;

                        Dictionary<string, List<HistoryPoint>> exactPts = new Dictionary<string, List<HistoryPoint>>(StringComparer.OrdinalIgnoreCase);
                        Dictionary<string, List<HistoryPoint>> anyQualPts = new Dictionary<string, List<HistoryPoint>>(StringComparer.OrdinalIgnoreCase);

                        for (int r = 0; r < records.Count; r++)
                        {
                            RawHistoryRecord rec = records[r];
                            if (rec == null || string.IsNullOrEmpty(rec.item_id) || string.IsNullOrEmpty(rec.location) || rec.data == null) continue;

                            string exactKey = string.Format("{0}|{1}|{2}", rec.item_id, rec.location, rec.quality);
                            List<HistoryPoint> list1;
                            if (!exactPts.TryGetValue(exactKey, out list1))
                            {
                                list1 = new List<HistoryPoint>();
                                exactPts[exactKey] = list1;
                            }
                            list1.AddRange(rec.data);

                            string anyKey = string.Format("{0}|{1}|ANY", rec.item_id, rec.location);
                            List<HistoryPoint> list2;
                            if (!anyQualPts.TryGetValue(anyKey, out list2))
                            {
                                list2 = new List<HistoryPoint>();
                                anyQualPts[anyKey] = list2;
                            }
                            list2.AddRange(rec.data);
                        }

                        DateTime stamp = DateTime.UtcNow;
                        foreach (KeyValuePair<string, List<HistoryPoint>> kv in exactPts)
                            _historyCache[kv.Key] = Tuple.Create(stamp, ComputeStatsFromPoints(kv.Value));
                        foreach (KeyValuePair<string, List<HistoryPoint>> kv in anyQualPts)
                            _historyCache[kv.Key] = Tuple.Create(stamp, ComputeStatsFromPoints(kv.Value));
                    }
                    finally
                    {
                        sem.Release();
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());

            DateTime doneStamp = DateTime.UtcNow;
            HistoryStats emptyLoaded = new HistoryStats { Loaded = true };
            for (int i = 0; i < uncached.Count; i++)
            {
                string markerKey = "ITEM_LOADED|" + uncached[i] + "|" + marketsSig;
                _historyCache[markerKey] = Tuple.Create(doneStamp, emptyLoaded);
                for (int m = 0; m < destMarkets.Length; m++)
                {
                    _historyCache.TryAdd(string.Format("{0}|{1}|ANY", uncached[i], destMarkets[m]), Tuple.Create(doneStamp, emptyLoaded));
                }
            }
        }

        private HistoryStats LookupHistoryStats(string itemId, string destMarket, int quality)
        {
            Tuple<DateTime, HistoryStats> exact;
            if (_historyCache.TryGetValue(string.Format("{0}|{1}|{2}", itemId, destMarket, quality), out exact) && exact.Item2.TotalUnits7d > 0)
                return exact.Item2;

            Tuple<DateTime, HistoryStats> any;
            if (_historyCache.TryGetValue(string.Format("{0}|{1}|ANY", itemId, destMarket), out any))
                return any.Item2;
            return null;
        }

        private static HistoryStats ComputeStatsFromPoints(List<HistoryPoint> points)
        {
            long totalCount = 0;
            double weightedSum = 0;
            int days = 0;
            for (int i = 0; i < points.Count; i++)
            {
                HistoryPoint p = points[i];
                if (p == null || p.item_count <= 0 || p.avg_price <= 0) continue;
                totalCount += p.item_count;
                weightedSum += p.item_count * p.avg_price;
                days++;
            }
            return new HistoryStats
            {
                Loaded = true,
                TotalUnits7d = totalCount,
                AvgDailyVolume = totalCount / 7.0,
                AvgPrice7d = totalCount > 0 ? (long)Math.Round(weightedSum / totalCount) : 0L,
                DaysObserved = days
            };
        }

        private static void EvaluateConfidenceAndScore(OpportunityResult opp)
        {
            opp.IsSuspicious = false;
            opp.WarningReason = "";
            bool isOrderSell = string.Equals(opp.SellMethod, "order", StringComparison.OrdinalIgnoreCase);

            if (isOrderSell && opp.HistoryChecked)
            {
                if (opp.AvgPrice7d > 0 && opp.RawSellPrice > opp.AvgPrice7d * 1.70)
                {
                    opp.IsSuspicious = true;
                    opp.Confidence = "warning";
                    opp.ConfidenceLabel = "Alerta: Preço Inflado";
                    opp.WarningReason = string.Format("Ordem de venda atual ({0:N0}) está muito acima da média de 7 dias ({1:N0}). Possível manipulação.", opp.RawSellPrice, opp.AvgPrice7d);
                }
                else if (opp.TotalUnits7d < 2)
                {
                    opp.IsSuspicious = true;
                    opp.Confidence = "warning";
                    opp.ConfidenceLabel = "Alerta: Sem Liquidez";
                    opp.WarningReason = "Menos de 2 unidades vendidas nos últimos 7 dias neste mercado.";
                }
            }
            else if (isOrderSell && !opp.HistoryChecked && opp.RoiPercent > 220)
            {
                opp.IsSuspicious = true;
                opp.Confidence = "warning";
                opp.ConfidenceLabel = "Alerta: ROI Atípico";
                opp.WarningReason = "Margem muito fora do padrão em Pedido de Venda; confira o histórico dentro do jogo.";
            }
            else if (!isOrderSell && opp.HistoryChecked && opp.AvgPrice7d > 0 && opp.RawSellPrice > opp.AvgPrice7d * 2.50 && opp.RoiPercent > 180)
            {
                if (opp.SellAgeMinutes > 90)
                {
                    opp.IsSuspicious = true;
                    opp.Confidence = "warning";
                    opp.ConfidenceLabel = "Verificar no Jogo";
                    opp.WarningReason = "Pedido de compra alto mas registrado há mais de 90 min; pode já ter sido preenchido.";
                }
            }

            if (!opp.IsSuspicious)
            {
                bool fresh = opp.BuyAgeMinutes <= 180 && opp.SellAgeMinutes <= 180;
                if (!isOrderSell && fresh && (!opp.HistoryChecked || opp.AvgDailyVolume >= 1.0))
                {
                    opp.Confidence = "high";
                    opp.ConfidenceLabel = "Alta (Venda Imediata)";
                }
                else if (fresh && opp.HistoryChecked && opp.AvgDailyVolume >= 5.0)
                {
                    opp.Confidence = "high";
                    opp.ConfidenceLabel = "Alta Liquidez";
                }
                else if (!isOrderSell || (opp.HistoryChecked && opp.AvgDailyVolume >= 1.5))
                {
                    opp.Confidence = "medium";
                    opp.ConfidenceLabel = "Boa Confiança";
                }
                else
                {
                    opp.Confidence = "low";
                    opp.ConfidenceLabel = "Giro Moderado/Lento";
                }
            }

            double cappedRoi = Math.Min(opp.RoiPercent, 160.0);
            double roiFactor = Math.Pow(Math.Max(1.0, cappedRoi), 0.65);
            double profitPerSlotFactor = Math.Pow(Math.Max(500.0, opp.UnitNetProfit), 0.52);
            double instantBonus = opp.SellMethod == "instant" ? 1.35 : 1.0;
            double freshnessFactor = 1.0 / (1.0 + (Math.Max(opp.BuyAgeMinutes, opp.SellAgeMinutes) / 240.0));
            double volumeFactor = opp.HistoryChecked
                ? Math.Min(1.55, 0.55 + Math.Log10(1.0 + opp.AvgDailyVolume) * 0.45)
                : 0.75;
            double safetyBonus = opp.RedZonesToCross == 0 ? 1.15 : (opp.RedZonesToCross <= 3 ? 1.04 : 0.96);

            opp.Score = Math.Round(roiFactor * profitPerSlotFactor * instantBonus * freshnessFactor * volumeFactor * safetyBonus, 2);
            if (opp.IsSuspicious) opp.Score *= 0.02;
        }

        private static List<OpportunityResult> SelectBestSellMethodPerPair(List<OpportunityResult> candidates)
        {
            Dictionary<string, OpportunityResult> bestMap = new Dictionary<string, OpportunityResult>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidates.Count; i++)
            {
                OpportunityResult c = candidates[i];
                string key = string.Format("{0}|{1}|{2}|{3}", c.ItemId, c.OriginCity, c.DestMarket, c.BuyQuality);
                OpportunityResult existing;
                if (!bestMap.TryGetValue(key, out existing))
                {
                    bestMap[key] = c;
                }
                else if ((existing.IsSuspicious && !c.IsSuspicious) ||
                         (existing.IsSuspicious == c.IsSuspicious && c.Score > existing.Score))
                {
                    bestMap[key] = c;
                }
            }
            return bestMap.Values.ToList();
        }

        private static CityPlanSummary BuildPortfolioPlan(
            string labelTitle,
            string primaryOrigin,
            string primaryDest,
            int totalJumps,
            int redZones,
            List<OpportunityResult> pool,
            AnalyzeRequest req)
        {
            CityPlanSummary summary = new CityPlanSummary
            {
                City = labelTitle,
                PrimaryOriginCity = primaryOrigin,
                PrimaryDestMarket = primaryDest,
                TotalJumps = totalJumps,
                RedZones = redZones,
                RemainingBudget = req.Budget
            };

            if (req.Budget <= 0 || pool == null || pool.Count == 0) return summary;

            double idealMinUnitProfit = Math.Max(1500.0, req.Budget * 0.004);
            List<OpportunityResult> valid = pool
                .Where(o => !o.IsSuspicious && o.UnitBuyCost > 0 && o.UnitBuyCost <= req.Budget && o.UnitNetProfit > 0)
                .OrderByDescending(o => o.Score * (o.UnitNetProfit >= idealMinUnitProfit ? 1.25 : 0.75))
                .ThenByDescending(o => o.UnitNetProfit)
                .ToList();

            long remaining = req.Budget;
            long maxPerItemBudget = (long)Math.Floor(req.Budget * (req.MaxBudgetSharePercent / 100.0));
            if (maxPerItemBudget < 1) maxPerItemBudget = req.Budget;

            HashSet<string> usedItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < valid.Count; i++)
            {
                OpportunityResult opp = valid[i];
                if (opp.UnitBuyCost > remaining) continue;
                if (usedItems.Contains(opp.ItemId)) continue;

                int budgetCapQty = (int)(maxPerItemBudget / opp.UnitBuyCost);
                if (budgetCapQty < 1)
                {
                    if (opp.UnitBuyCost <= Math.Max(maxPerItemBudget, (long)(req.Budget * 0.60)))
                        budgetCapQty = 1;
                    else
                        continue;
                }

                int liquidityCapQty;
                if (string.Equals(opp.SellMethod, "instant", StringComparison.OrdinalIgnoreCase))
                {
                    if (opp.AvgDailyVolume >= 25) liquidityCapQty = 3;
                    else if (opp.AvgDailyVolume >= 5) liquidityCapQty = 2;
                    else liquidityCapQty = 1;
                }
                else
                {
                    if (!opp.HistoryChecked) liquidityCapQty = 1;
                    else liquidityCapQty = Math.Max(1, Math.Min(6, (int)Math.Floor(opp.AvgDailyVolume * 0.20)));
                }

                int affordableNow = (int)(remaining / opp.UnitBuyCost);
                int qty = Math.Min(affordableNow, Math.Min(budgetCapQty, liquidityCapQty));
                if (qty < 1) continue;

                long totalCost = qty * opp.UnitBuyCost;
                long totalRev = qty * opp.UnitNetRevenue;
                long totalProfit = qty * opp.UnitNetProfit;

                summary.Items.Add(new AllocationEntry
                {
                    Opportunity = opp,
                    RecommendedQty = qty,
                    TotalCost = totalCost,
                    TotalNetRevenue = totalRev,
                    TotalNetProfit = totalProfit,
                    BudgetSharePercent = Math.Round((totalCost * 100.0) / req.Budget, 1),
                    ReasonNote = opp.SellMethod == "instant"
                        ? string.Format("Venda imediata em {0}", opp.DestMarketLabel)
                        : string.Format("Giro médio de {0:0.0}/dia", opp.AvgDailyVolume)
                });

                usedItems.Add(opp.ItemId);
                remaining -= totalCost;
                summary.DistinctItems++;
                summary.TotalUnits += qty;
                summary.TotalInvested += totalCost;
                summary.ExpectedNetRevenue += totalRev;
                summary.ExpectedNetProfit += totalProfit;

                if (remaining < 5000 || summary.DistinctItems >= 28) break;
            }

            summary.RemainingBudget = remaining;
            summary.PortfolioRoiPercent = summary.TotalInvested > 0
                ? Math.Round((summary.ExpectedNetProfit * 100.0) / summary.TotalInvested, 2)
                : 0.0;
            return summary;
        }

        private async Task<List<T>> FetchJsonListWithRetry<T>(string url)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                bool shouldRetry = false;
                int delayMs = 500;
                try
                {
                    using (HttpResponseMessage resp = await _http.GetAsync(url).ConfigureAwait(false))
                    {
                        if ((int)resp.StatusCode == 429)
                        {
                            shouldRetry = attempt == 0;
                            delayMs = 1200;
                        }
                        else if (!resp.IsSuccessStatusCode)
                        {
                            return null;
                        }
                        else
                        {
                            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                            if (string.IsNullOrWhiteSpace(json)) return null;
                            JavaScriptSerializer ser = new JavaScriptSerializer();
                            ser.MaxJsonLength = int.MaxValue;
                            return ser.Deserialize<List<T>>(json);
                        }
                    }
                }
                catch
                {
                    shouldRetry = attempt == 0;
                }
                if (shouldRetry) await Task.Delay(delayMs).ConfigureAwait(false);
            }
            return null;
        }

        private static int ParseUtcAgeMinutes(string dateStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr) || dateStr.StartsWith("0001-01-01", StringComparison.Ordinal))
                return -1;
            DateTime dt;
            if (DateTime.TryParse(dateStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
            {
                if (dt.Year < 2020) return -1;
                double diff = (DateTime.UtcNow - dt).TotalMinutes;
                if (diff < -5) return 0;
                return (int)Math.Max(0, Math.Round(diff));
            }
            return -1;
        }
    }
}
