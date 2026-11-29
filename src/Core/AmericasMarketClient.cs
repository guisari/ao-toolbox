using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace AOToolbox.Core
{
    public class MarketPriceEntry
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

    public class AmericasMarketClient
    {
        private const string PricesBaseUrl = "https://west.albion-online-data.com/api/v2/stats/prices/";
        private const int MaxUrlLength = 3200;
        private const int MaxParallel = 5;

        private readonly HttpClient _http;
        private readonly ConcurrentDictionary<string, Tuple<DateTime, List<MarketPriceEntry>>> _cache;

        public AmericasMarketClient(HttpClient http)
        {
            _http = http;
            _cache = new ConcurrentDictionary<string, Tuple<DateTime, List<MarketPriceEntry>>>(StringComparer.Ordinal);
        }

        public List<MarketPriceEntry> FetchPrices(
            IEnumerable<string> itemIds,
            IEnumerable<string> locations,
            int[] qualities,
            bool forceRefresh,
            out bool usedCache)
        {
            List<string> distinctIds = itemIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (distinctIds.Count == 0)
            {
                usedCache = true;
                return new List<MarketPriceEntry>();
            }

            List<string> locs = locations
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string locParam = string.Join(",", locs.Select(Uri.EscapeDataString));
            string qualParam = (qualities != null && qualities.Length > 0)
                ? string.Join(",", qualities.OrderBy(q => q))
                : "1";

            string cacheKey = string.Format("{0}|{1}|{2}|{3}|{4}",
                locParam, qualParam, distinctIds.Count, distinctIds[0], distinctIds[distinctIds.Count - 1]);

            Tuple<DateTime, List<MarketPriceEntry>> cached;
            if (!forceRefresh && _cache.TryGetValue(cacheKey, out cached) && (DateTime.UtcNow - cached.Item1).TotalSeconds < 120)
            {
                usedCache = true;
                return cached.Item2;
            }

            usedCache = false;
            string suffix = string.Format(".json?locations={0}&qualities={1}", locParam, qualParam);
            List<string> urls = new List<string>();
            List<string> batch = new List<string>();
            int len = PricesBaseUrl.Length + suffix.Length;

            for (int i = 0; i < distinctIds.Count; i++)
            {
                string id = distinctIds[i];
                if (batch.Count > 0 && (len + id.Length + 1) > MaxUrlLength)
                {
                    urls.Add(PricesBaseUrl + string.Join(",", batch) + suffix);
                    batch.Clear();
                    len = PricesBaseUrl.Length + suffix.Length;
                }
                batch.Add(id);
                len += id.Length + 1;
            }
            if (batch.Count > 0)
            {
                urls.Add(PricesBaseUrl + string.Join(",", batch) + suffix);
            }

            ConcurrentBag<List<MarketPriceEntry>> bag = new ConcurrentBag<List<MarketPriceEntry>>();
            SemaphoreSlim sem = new SemaphoreSlim(MaxParallel);
            List<Task> tasks = new List<Task>(urls.Count);

            for (int u = 0; u < urls.Count; u++)
            {
                string url = urls[u];
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync().ConfigureAwait(false);
                    try
                    {
                        List<MarketPriceEntry> part = await GetWithRetryAsync(url).ConfigureAwait(false);
                        if (part != null && part.Count > 0) bag.Add(part);
                    }
                    finally
                    {
                        sem.Release();
                    }
                }));
            }

            Task.WaitAll(tasks.ToArray());

            List<MarketPriceEntry> merged = new List<MarketPriceEntry>();
            foreach (List<MarketPriceEntry> p in bag) merged.AddRange(p);

            _cache[cacheKey] = Tuple.Create(DateTime.UtcNow, merged);
            return merged;
        }

        public static Dictionary<string, List<MarketPriceEntry>> IndexByItemId(List<MarketPriceEntry> entries)
        {
            Dictionary<string, List<MarketPriceEntry>> map = new Dictionary<string, List<MarketPriceEntry>>(StringComparer.OrdinalIgnoreCase);
            if (entries == null) return map;

            for (int i = 0; i < entries.Count; i++)
            {
                MarketPriceEntry e = entries[i];
                if (e == null || string.IsNullOrEmpty(e.item_id) || string.IsNullOrEmpty(e.city)) continue;
                if (e.sell_price_min <= 0 && e.buy_price_max <= 0) continue;

                List<MarketPriceEntry> list;
                if (!map.TryGetValue(e.item_id, out list))
                {
                    list = new List<MarketPriceEntry>();
                    map[e.item_id] = list;
                }
                list.Add(e);
            }
            return map;
        }

        public static int ParseUtcAgeMinutes(string dateStr)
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

        public static bool TryGetBestBuy(
            Dictionary<string, List<MarketPriceEntry>> index,
            string itemId,
            IEnumerable<string> allowedCities,
            string buyMode,
            double maxAgeHours,
            out long unitCost,
            out string bestCity,
            out int ageMinutes)
        {
            unitCost = 0;
            bestCity = "";
            ageMinutes = -1;

            List<MarketPriceEntry> list;
            if (!index.TryGetValue(itemId, out list) || list.Count == 0) return false;

            HashSet<string> citySet = allowedCities != null
                ? new HashSet<string>(allowedCities, StringComparer.OrdinalIgnoreCase)
                : null;
            double maxAgeMins = maxAgeHours * 60.0;
            bool orderMode = string.Equals(buyMode, "order", StringComparison.OrdinalIgnoreCase);

            long best = long.MaxValue;
            string chosenCity = "";
            int chosenAge = -1;

            for (int i = 0; i < list.Count; i++)
            {
                MarketPriceEntry rec = list[i];
                if (citySet != null && !citySet.Contains(rec.city)) continue;

                long candidateCost = 0;
                int candidateAge = -1;

                int sellAge = rec.sell_price_min > 0 ? ParseUtcAgeMinutes(rec.sell_price_min_date) : -1;
                bool validInstant = sellAge >= 0 && sellAge <= maxAgeMins && rec.sell_price_min > 0;

                if (orderMode)
                {
                    int buyAge = rec.buy_price_max > 0 ? ParseUtcAgeMinutes(rec.buy_price_max_date) : -1;
                    if (buyAge >= 0 && buyAge <= maxAgeMins && rec.buy_price_max > 0)
                    {
                        long orderPrice = rec.buy_price_max + 1;
                        long fee = (long)Math.Ceiling(orderPrice * 0.025);
                        candidateCost = orderPrice + fee;
                        candidateAge = buyAge;

                        if (validInstant && rec.sell_price_min <= candidateCost)
                        {
                            candidateCost = rec.sell_price_min;
                            candidateAge = sellAge;
                        }
                    }
                    else if (validInstant)
                    {
                        candidateCost = rec.sell_price_min;
                        candidateAge = sellAge;
                    }
                }
                else if (validInstant)
                {
                    candidateCost = rec.sell_price_min;
                    candidateAge = sellAge;
                }

                if (candidateCost > 0 && candidateCost < best)
                {
                    best = candidateCost;
                    chosenCity = rec.city;
                    chosenAge = candidateAge;
                }
            }

            if (best == long.MaxValue) return false;
            unitCost = best;
            bestCity = chosenCity;
            ageMinutes = chosenAge;
            return true;
        }

        public static bool TryGetBestNetSale(
            Dictionary<string, List<MarketPriceEntry>> index,
            string itemId,
            IEnumerable<string> allowedCities,
            string sellMode,
            bool hasPremium,
            double maxAgeHours,
            out long grossPrice,
            out long netRevenue,
            out string bestCity,
            out string usedMethodLabel,
            out int ageMinutes)
        {
            grossPrice = 0;
            netRevenue = 0;
            bestCity = "";
            usedMethodLabel = "";
            ageMinutes = -1;

            List<MarketPriceEntry> list;
            if (!index.TryGetValue(itemId, out list) || list.Count == 0) return false;

            HashSet<string> citySet = allowedCities != null
                ? new HashSet<string>(allowedCities, StringComparer.OrdinalIgnoreCase)
                : null;
            double maxAgeMins = maxAgeHours * 60.0;
            double taxRate = hasPremium ? 0.04 : 0.08;
            bool instantOnly = string.Equals(sellMode, "instant", StringComparison.OrdinalIgnoreCase);

            long bestNet = -1;

            for (int i = 0; i < list.Count; i++)
            {
                MarketPriceEntry rec = list[i];
                if (citySet != null && !citySet.Contains(rec.city)) continue;

                if (instantOnly)
                {
                    int bAge = rec.buy_price_max > 0 ? ParseUtcAgeMinutes(rec.buy_price_max_date) : -1;
                    if (bAge >= 0 && bAge <= maxAgeMins && rec.buy_price_max > 0)
                    {
                        long g = rec.buy_price_max;
                        long net = g - (long)Math.Ceiling(g * taxRate);
                        if (net > bestNet)
                        {
                            bestNet = net;
                            grossPrice = g;
                            netRevenue = net;
                            bestCity = rec.city;
                            usedMethodLabel = "Venda Instantânea";
                            ageMinutes = bAge;
                        }
                    }
                }
                else
                {
                    int sAge = rec.sell_price_min > 2 ? ParseUtcAgeMinutes(rec.sell_price_min_date) : -1;
                    if (sAge >= 0 && sAge <= maxAgeMins && rec.sell_price_min > 2)
                    {
                        long g = rec.sell_price_min - 1;
                        long net = g - (long)Math.Ceiling(g * 0.025) - (long)Math.Ceiling(g * taxRate);
                        if (net > bestNet)
                        {
                            bestNet = net;
                            grossPrice = g;
                            netRevenue = net;
                            bestCity = rec.city;
                            usedMethodLabel = "Pedido de Venda";
                            ageMinutes = sAge;
                        }
                    }
                }
            }

            return bestNet > 0;
        }

        public static string BuildIconUrl(string itemId, int quality = 1)
        {
            return string.Format("https://render.albiononline.com/v1/item/{0}.png?quality={1}&size=64",
                Uri.EscapeDataString(itemId), quality);
        }

        private async Task<List<MarketPriceEntry>> GetWithRetryAsync(string url)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                bool retry = false;
                int delay = 500;
                try
                {
                    using (HttpResponseMessage resp = await _http.GetAsync(url).ConfigureAwait(false))
                    {
                        if ((int)resp.StatusCode == 429)
                        {
                            retry = attempt == 0;
                            delay = 1200;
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
                            return ser.Deserialize<List<MarketPriceEntry>>(json);
                        }
                    }
                }
                catch
                {
                    retry = attempt == 0;
                }
                if (retry) await Task.Delay(delay).ConfigureAwait(false);
            }
            return null;
        }
    }
}
