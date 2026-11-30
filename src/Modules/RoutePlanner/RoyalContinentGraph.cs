using System;
using System.Collections.Generic;
using System.Linq;

namespace AOToolbox.Modules.RoutePlanner
{
    public enum ZoneSecurity
    {
        City = 0,
        Blue = 1,
        Yellow = 2,
        Red = 3,
        Underway = 4,
        Mists = 5
    }

    public class RoyalZoneNode
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string TierLabel { get; set; }
        public ZoneSecurity Security { get; set; }
        public string BiomeCode { get; set; } // SW, MN, FR, ST, HL, UW, MS
        public string Biome { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public bool HasUnderwayEntrance { get; set; }
        public int GankRisk { get; set; }
        public string PrimaryResource { get; set; }   // WOOD, ORE, FIBER, HIDE, ROCK
        public string SecondaryResource { get; set; }
        public string TertiaryResource { get; set; }
        public int ResourceMinTier { get; set; }
        public int ResourceMaxTier { get; set; }
        public string Note { get; set; }
        public bool IsMajorDestination { get; set; }

        public bool IsStarterCross
        {
            get { return string.Equals(TierLabel, "Cross", StringComparison.OrdinalIgnoreCase); }
        }

        public bool IsLethal
        {
            get { return Security == ZoneSecurity.Red || Security == ZoneSecurity.Underway; }
        }

        public string SecurityLabel
        {
            get
            {
                switch (Security)
                {
                    case ZoneSecurity.City: return "Cidade (100% Segura)";
                    case ZoneSecurity.Blue: return "Zona Azul (Segura)";
                    case ZoneSecurity.Yellow: return "Zona Amarela (PvP Nocaute)";
                    case ZoneSecurity.Red: return "Zona Vermelha (PvP Full-Loot)";
                    case ZoneSecurity.Underway:
                        return string.Equals(Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase)
                            ? "The Underway (Túnel c/ Guardas)"
                            : "Passagem Subterrânea Vermelha";
                    case ZoneSecurity.Mists: return "Cidade das Brumas (Portais)";
                    default: return "Zona";
                }
            }
        }

        /// <summary>
        /// Returns 3 for Primary (Abundant), 2 for Secondary, 1 for Tertiary, or 0 if not present / below minTier.
        /// </summary>
        public int GetResourceAbundanceRank(string resourceCode, int requiredMinTier, bool primaryOnly)
        {
            if (string.IsNullOrEmpty(resourceCode) || ResourceMaxTier <= 0) return 0;
            if (requiredMinTier > 0)
            {
                if (requiredMinTier == 7 && ResourceMaxTier < 7) return 0;
                if (ResourceMaxTier < requiredMinTier) return 0;
            }

            if (string.Equals(PrimaryResource, resourceCode, StringComparison.OrdinalIgnoreCase))
                return 3;
            if (primaryOnly)
                return 0;
            if (string.Equals(SecondaryResource, resourceCode, StringComparison.OrdinalIgnoreCase))
                return 2;
            if (string.Equals(TertiaryResource, resourceCode, StringComparison.OrdinalIgnoreCase))
                return 1;
            return 0;
        }

        public string GetResourcesSummaryPt()
        {
            if (ResourceMaxTier <= 0 || string.IsNullOrEmpty(PrimaryResource))
                return "Sem coleta de recursos abertos (Cidade / Passagem)";

            return string.Format("Recursos T{0}–T{1}:  ★★★ {2}   •   ★★ {3}   •   ★ {4}",
                ResourceMinTier,
                ResourceMaxTier,
                ResourceNamePt(PrimaryResource),
                ResourceNamePt(SecondaryResource),
                ResourceNamePt(TertiaryResource));
        }

        public static string ResourceNamePt(string code)
        {
            if (string.IsNullOrEmpty(code)) return "—";
            switch (code.ToUpperInvariant())
            {
                case "WOOD": return "Madeira";
                case "ORE": return "Minério";
                case "FIBER": return "Fibra";
                case "HIDE": return "Pelego";
                case "ROCK": return "Pedra";
                default: return code;
            }
        }

        public static string ResourceItemIconId(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            switch (code.ToUpperInvariant())
            {
                case "WOOD": return "T6_WOOD";
                case "ORE": return "T6_ORE";
                case "FIBER": return "T6_FIBER";
                case "HIDE": return "T6_HIDE";
                case "ROCK": return "T6_ROCK";
                default: return "T6_ORE";
            }
        }
    }

    public class RoyalZoneEdge
    {
        public string FromId { get; set; }
        public string ToId { get; set; }
        public bool IsUnderwayTunnel { get; set; }
        public bool IsMistsPortal { get; set; }
        public int BaseSeconds { get; set; }
    }

    public class RouteStepInfo
    {
        public int StepNumber { get; set; }
        public RoyalZoneNode Zone { get; set; }
        public bool EnteredViaUnderway { get; set; }
        public bool EnteredViaMists { get; set; }
        public bool IsStopoverCity { get; set; }
        public string ActionHint { get; set; }
    }

    public class MountAdvice
    {
        public string RecommendedMount { get; set; }
        public string AlternativeMount { get; set; }
        public string EscapeGearTip { get; set; }
        public string RiskBadgeText { get; set; }
        public string RiskLevelKey { get; set; }
    }

    public class ComputedRouteResult
    {
        public bool Found { get; set; }
        public bool UsedSafeFallbackWarning { get; set; }
        public string WarningMessage { get; set; }
        public string StrategyUsed { get; set; }
        public string RouteTitle { get; set; }
        public string OptimizationNote { get; set; }
        public List<RoyalZoneNode> Nodes { get; set; }
        public List<RoyalZoneEdge> Edges { get; set; }
        public List<RouteStepInfo> Steps { get; set; }
        public List<string> OrderedCityStops { get; set; }

        public int TotalJumps { get; set; }
        public int SafeZonesCount { get; set; }
        public int YellowZonesCount { get; set; }
        public int RedZonesCount { get; set; }
        public int OpenRedZonesCount { get; set; }
        public int UnderwayCount { get; set; }
        public int HighChokepointsCount { get; set; }
        public int EstimatedSeconds { get; set; }
        public MountAdvice MountRecommendation { get; set; }

        public ComputedRouteResult()
        {
            Nodes = new List<RoyalZoneNode>();
            Edges = new List<RoyalZoneEdge>();
            Steps = new List<RouteStepInfo>();
            OrderedCityStops = new List<string>();
        }
    }

    public class RoyalContinentGraph
    {
        public const double MapWidth = RoyalContinentData.CanvasWidth;
        public const double MapHeight = RoyalContinentData.CanvasHeight;

        private static RoyalContinentGraph _sharedInstance;
        private static readonly object _sharedLock = new object();

        public static RoyalContinentGraph Shared
        {
            get
            {
                if (_sharedInstance == null)
                {
                    lock (_sharedLock)
                    {
                        if (_sharedInstance == null)
                            _sharedInstance = new RoyalContinentGraph();
                    }
                }
                return _sharedInstance;
            }
        }

        private readonly Dictionary<string, RoyalZoneNode> _nodesById = new Dictionary<string, RoyalZoneNode>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RoyalZoneNode> _nodesByName = new Dictionary<string, RoyalZoneNode>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RoyalZoneNode> _nodeList = new List<RoyalZoneNode>();
        private readonly List<RoyalZoneEdge> _edgeList = new List<RoyalZoneEdge>();
        private readonly Dictionary<string, List<RoyalZoneEdge>> _adj = new Dictionary<string, List<RoyalZoneEdge>>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Tuple<int, int>> _cityPairMetricsCache = new Dictionary<string, Tuple<int, int>>(StringComparer.OrdinalIgnoreCase);

        public RoyalContinentGraph()
        {
            RoyalContinentData.Populate(this);
        }

        public IList<RoyalZoneNode> AllNodes { get { return _nodeList; } }
        public IList<RoyalZoneEdge> AllEdges { get { return _edgeList; } }

        public void RegisterOfficialZone(
            string id,
            string name,
            string tier,
            ZoneSecurity sec,
            string biomeCode,
            string biomePt,
            double x,
            double y,
            int gankRisk,
            bool underwayEntrance,
            bool majorDest,
            string primaryRes,
            string secondaryRes,
            string tertiaryRes,
            int resMinTier,
            int resMaxTier,
            string note)
        {
            RoyalZoneNode node = new RoyalZoneNode
            {
                Id = id,
                Name = name,
                TierLabel = tier,
                Security = sec,
                BiomeCode = biomeCode ?? "HL",
                Biome = biomePt ?? "Continente Real",
                X = x,
                Y = y,
                GankRisk = gankRisk,
                HasUnderwayEntrance = underwayEntrance,
                IsMajorDestination = majorDest,
                PrimaryResource = primaryRes ?? "",
                SecondaryResource = secondaryRes ?? "",
                TertiaryResource = tertiaryRes ?? "",
                ResourceMinTier = resMinTier,
                ResourceMaxTier = resMaxTier,
                Note = note ?? ""
            };
            _nodesById[id] = node;
            if (!_nodesByName.ContainsKey(name))
            {
                _nodesByName[name] = node;
            }
            _nodeList.Add(node);
            _adj[id] = new List<RoyalZoneEdge>();
        }

        public void RegisterOfficialConnection(string a, string b, int seconds, bool underway, bool mists)
        {
            if (!_adj.ContainsKey(a) || !_adj.ContainsKey(b)) return;

            RoyalZoneEdge e1 = new RoyalZoneEdge
            {
                FromId = a,
                ToId = b,
                BaseSeconds = seconds,
                IsUnderwayTunnel = underway,
                IsMistsPortal = mists
            };
            RoyalZoneEdge e2 = new RoyalZoneEdge
            {
                FromId = b,
                ToId = a,
                BaseSeconds = seconds,
                IsUnderwayTunnel = underway,
                IsMistsPortal = mists
            };
            _edgeList.Add(e1);
            _adj[a].Add(e1);
            _adj[b].Add(e2);
        }

        public RoyalZoneNode GetNode(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return null;
            string key = idOrName.Trim();
            if (string.Equals(key, "Black Market", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "Mercado Negro", StringComparison.OrdinalIgnoreCase))
            {
                key = "Caerleon";
            }
            if (key.StartsWith("Brecilien", StringComparison.OrdinalIgnoreCase))
            {
                key = "Brecilien";
            }

            RoyalZoneNode n;
            if (_nodesById.TryGetValue(key, out n)) return n;
            if (_nodesByName.TryGetValue(key, out n)) return n;

            for (int i = 0; i < _nodeList.Count; i++)
            {
                if (_nodeList[i].Name.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                    return _nodeList[i];
            }
            return null;
        }

        public void GetCityPairMetrics(string originMarket, string destMarket, out int totalJumps, out int lethalZones)
        {
            RoyalZoneNode o = GetNode(originMarket);
            RoyalZoneNode d = GetNode(destMarket);
            if (o == null || d == null || string.Equals(o.Id, d.Id, StringComparison.OrdinalIgnoreCase))
            {
                totalJumps = 0;
                lethalZones = 0;
                return;
            }

            string cacheKey = o.Id + "->" + d.Id;
            Tuple<int, int> cached;
            lock (_cityPairMetricsCache)
            {
                if (_cityPairMetricsCache.TryGetValue(cacheKey, out cached))
                {
                    totalJumps = cached.Item1;
                    lethalZones = cached.Item2;
                    return;
                }
            }

            ComputedRouteResult r = ComputeRoute(o.Id, null, d.Id, "shortest", 1000000L);
            totalJumps = r.Found ? r.TotalJumps : 0;
            lethalZones = r.Found ? r.RedZonesCount : 0;

            lock (_cityPairMetricsCache)
            {
                _cityPairMetricsCache[cacheKey] = Tuple.Create(totalJumps, lethalZones);
            }
        }

        public List<RoyalZoneNode> GetSelectableCitiesAndHubs()
        {
            return _nodeList.Where(n => n.IsMajorDestination).OrderBy(n => n.Name).ToList();
        }

        public List<RoyalZoneNode> GetAllZonesSorted()
        {
            List<RoyalZoneNode> copy = new List<RoyalZoneNode>(_nodeList);
            copy.Sort((a, b) =>
            {
                if (a.IsMajorDestination != b.IsMajorDestination)
                    return a.IsMajorDestination ? -1 : 1;
                if (a.IsStarterCross != b.IsStarterCross)
                    return a.IsStarterCross ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return copy;
        }

        public ComputedRouteResult ComputeRoute(
            string originIdOrName,
            IList<string> waypoints,
            string destIdOrName,
            string strategy,
            long cargoValueSilver)
        {
            RoyalZoneNode origin = GetNode(originIdOrName) ?? GetNode("Martlock");
            RoyalZoneNode dest = GetNode(destIdOrName) ?? GetNode("Caerleon");
            string strat = string.IsNullOrEmpty(strategy) ? "shortest" : strategy.ToLowerInvariant();
            if (strat == "underway") strat = "shortest";

            List<RoyalZoneNode> validStops = new List<RoyalZoneNode>();
            if (waypoints != null)
            {
                for (int i = 0; i < waypoints.Count; i++)
                {
                    RoyalZoneNode wp = GetNode(waypoints[i]);
                    if (wp != null &&
                        !string.Equals(wp.Id, origin.Id, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(wp.Id, dest.Id, StringComparison.OrdinalIgnoreCase) &&
                        !validStops.Any(existing => string.Equals(existing.Id, wp.Id, StringComparison.OrdinalIgnoreCase)))
                    {
                        validStops.Add(wp);
                    }
                }
            }

            if (validStops.Count == 0 && string.Equals(origin.Id, dest.Id, StringComparison.OrdinalIgnoreCase))
            {
                ComputedRouteResult localRes = new ComputedRouteResult
                {
                    Found = true,
                    StrategyUsed = strat,
                    RouteTitle = origin.Name,
                    OptimizationNote = "Origem e Destino na mesma cidade."
                };
                localRes.Nodes.Add(origin);
                localRes.OrderedCityStops.Add(origin.Name);
                localRes.Steps.Add(new RouteStepInfo
                {
                    StepNumber = 1,
                    Zone = origin,
                    IsStopoverCity = true,
                    ActionHint = "Você já está na cidade selecionada."
                });
                localRes.MountRecommendation = BuildMountAdvice(localRes, cargoValueSilver);
                return localRes;
            }

            List<RoyalZoneNode> sequence = BuildOptimalStopSequence(origin, validStops, dest, strat);

            ComputedRouteResult result = new ComputedRouteResult();
            result.StrategyUsed = strat;

            bool usedFallback = false;
            List<RoyalZoneNode> fullNodes = new List<RoyalZoneNode>();
            List<RoyalZoneEdge> fullEdges = new List<RoyalZoneEdge>();

            for (int seg = 0; seg < sequence.Count - 1; seg++)
            {
                RoyalZoneNode segStart = sequence[seg];
                RoyalZoneNode segEnd = sequence[seg + 1];

                string segStrat = strat;
                bool neitherRequiresLethal = !segStart.IsLethal && !segEnd.IsLethal &&
                                             !string.Equals(segStart.Name, "Caerleon", StringComparison.OrdinalIgnoreCase) &&
                                             !string.Equals(segEnd.Name, "Caerleon", StringComparison.OrdinalIgnoreCase);
                if (neitherRequiresLethal && (strat == "min_red" || strat == "safe_only"))
                {
                    segStrat = "safe_only";
                }

                List<RoyalZoneEdge> legEdges;
                List<RoyalZoneNode> legNodes = FindSingleLegDijkstra(segStart, segEnd, segStrat, out legEdges);

                if (legNodes == null && segStrat == "safe_only")
                {
                    usedFallback = true;
                    legNodes = FindSingleLegDijkstra(segStart, segEnd, "shortest", out legEdges);
                }

                if (legNodes == null)
                {
                    result.Found = false;
                    result.WarningMessage = "Não existe conexão entre " + segStart.Name + " e " + segEnd.Name + ".";
                    return result;
                }

                for (int k = 0; k < legNodes.Count; k++)
                {
                    if (fullNodes.Count > 0 && k == 0) continue;
                    fullNodes.Add(legNodes[k]);
                }
                for (int k = 0; k < legEdges.Count; k++)
                {
                    fullEdges.Add(legEdges[k]);
                }
            }

            result.Found = true;
            result.Nodes = fullNodes;
            result.Edges = fullEdges;
            result.OrderedCityStops = sequence.Select(s => s.Name).ToList();
            result.TotalJumps = Math.Max(0, fullNodes.Count - 1);

            if (usedFallback)
            {
                result.UsedSafeFallbackWarning = true;
                result.WarningMessage = "Atenção: Caerleon é cercada apenas por Zonas Vermelhas Full-Loot. Exibindo a rota real mais curta até Caerleon.";
            }

            HashSet<string> stopIds = new HashSet<string>(sequence.Select(s => s.Id), StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < fullNodes.Count; i++)
            {
                RoyalZoneNode z = fullNodes[i];
                bool viaUnderway = i > 0 && fullEdges[i - 1].IsUnderwayTunnel;
                bool viaMists = i > 0 && fullEdges[i - 1].IsMistsPortal;

                if (i > 0)
                {
                    result.EstimatedSeconds += fullEdges[i - 1].BaseSeconds;
                    if (z.Security == ZoneSecurity.Blue || z.Security == ZoneSecurity.City) result.SafeZonesCount++;
                    else if (z.Security == ZoneSecurity.Yellow) result.YellowZonesCount++;
                    else if (z.Security == ZoneSecurity.Red)
                    {
                        result.RedZonesCount++;
                        result.OpenRedZonesCount++;
                    }
                    else if (z.Security == ZoneSecurity.Underway)
                    {
                        result.RedZonesCount++;
                        if (string.Equals(z.Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase))
                            result.UnderwayCount++;
                        else
                            result.OpenRedZonesCount++;
                    }
                    if (z.GankRisk >= 3) result.HighChokepointsCount++;
                }

                string hint = BuildStepHint(i, fullNodes, fullEdges, stopIds);
                result.Steps.Add(new RouteStepInfo
                {
                    StepNumber = i + 1,
                    Zone = z,
                    EnteredViaUnderway = viaUnderway,
                    EnteredViaMists = viaMists,
                    IsStopoverCity = stopIds.Contains(z.Id),
                    ActionHint = hint
                });
            }

            result.RouteTitle = string.Join(" → ", result.OrderedCityStops.ToArray());
            if (strat == "shortest")
            {
                string uwSuffix = result.UnderwayCount > 0 ? " (usando atalho The Underway)" : "";
                result.OptimizationNote = string.Format("Rota mais curta garantida: {0} saltos de mapa no total{1}.", result.TotalJumps, uwSuffix);
            }
            else if (validStops.Count > 0)
            {
                result.OptimizationNote = "Rota Multi-Cidades otimizada: coleta pelo anel Azul/Amarelo seguro primeiro e realiza apenas 1 travessia vermelha final.";
            }
            else if (result.UnderwayCount > 0)
            {
                result.OptimizationNote = string.Format("Contorno de menor risco via The Underway: atravessa apenas {0} Zonas Vermelhas abertas.", result.OpenRedZonesCount);
            }
            else if (result.RedZonesCount == 0)
            {
                result.OptimizationNote = "Rota 100% segura contra Full-Loot (apenas Zonas Azuis e Amarelas oficiais). Viaje sem bandeira de facção.";
            }
            else
            {
                result.OptimizationNote = string.Format("Rota real pela superfície ({0} Zonas Vermelhas Full-Loot). Verifique o contador de PKs em cada transição.", result.RedZonesCount);
            }

            result.MountRecommendation = BuildMountAdvice(result, cargoValueSilver);
            return result;
        }

        private List<RoyalZoneNode> BuildOptimalStopSequence(
            RoyalZoneNode origin,
            List<RoyalZoneNode> middleStops,
            RoyalZoneNode dest,
            string strat)
        {
            if (middleStops == null || middleStops.Count == 0)
            {
                return new List<RoyalZoneNode> { origin, dest };
            }

            List<RoyalZoneNode> citiesToOrder = new List<RoyalZoneNode>();
            citiesToOrder.Add(origin);
            for (int i = 0; i < middleStops.Count; i++)
            {
                if (citiesToOrder.Count < 5) citiesToOrder.Add(middleStops[i]);
            }

            bool allSafeOrigins = citiesToOrder.All(c => !c.IsLethal && !string.Equals(c.Name, "Caerleon", StringComparison.OrdinalIgnoreCase));
            if (allSafeOrigins && citiesToOrder.Count <= 5)
            {
                List<List<RoyalZoneNode>> perms = new List<List<RoyalZoneNode>>();
                Permute(citiesToOrder, 0, perms);

                double bestScore = double.MaxValue;
                List<RoyalZoneNode> bestSeq = null;

                for (int p = 0; p < perms.Count; p++)
                {
                    List<RoyalZoneNode> cand = new List<RoyalZoneNode>(perms[p]);
                    cand.Add(dest);
                    double cost = ScoreSequence(cand, strat);
                    if (cost < bestScore)
                    {
                        bestScore = cost;
                        bestSeq = cand;
                    }
                }
                if (bestSeq != null) return bestSeq;
            }

            List<RoyalZoneNode> fallback = new List<RoyalZoneNode>();
            fallback.Add(origin);
            fallback.AddRange(middleStops);
            fallback.Add(dest);
            return fallback;
        }

        private double ScoreSequence(List<RoyalZoneNode> seq, string strat)
        {
            double total = 0;
            for (int i = 0; i < seq.Count - 1; i++)
            {
                bool forceSafeLeg = (strat == "safe_only" || strat == "min_red") &&
                                    !seq[i + 1].IsLethal &&
                                    !string.Equals(seq[i + 1].Name, "Caerleon", StringComparison.OrdinalIgnoreCase);
                List<RoyalZoneEdge> edges;
                List<RoyalZoneNode> nodes = FindSingleLegDijkstra(seq[i], seq[i + 1], forceSafeLeg ? "safe_only" : strat, out edges);
                if (nodes == null) return 1e9;

                for (int k = 1; k < nodes.Count; k++)
                {
                    total += 100.0;
                    if (strat != "shortest")
                    {
                        if (nodes[k].Security == ZoneSecurity.Red) total += 220.0;
                        if (nodes[k].Security == ZoneSecurity.Underway) total += 95.0;
                        if (nodes[k].GankRisk >= 3) total += 150.0;
                    }
                    else if (nodes[k].IsLethal)
                    {
                        total += 0.5; // Tie-breaker only when jump counts are identical
                    }
                }
            }
            return total;
        }

        private static void Permute(List<RoyalZoneNode> arr, int idx, List<List<RoyalZoneNode>> output)
        {
            if (idx == arr.Count - 1)
            {
                output.Add(new List<RoyalZoneNode>(arr));
                return;
            }
            for (int i = idx; i < arr.Count; i++)
            {
                RoyalZoneNode tmp = arr[idx];
                arr[idx] = arr[i];
                arr[i] = tmp;

                Permute(arr, idx + 1, output);

                tmp = arr[idx];
                arr[idx] = arr[i];
                arr[i] = tmp;
            }
        }

        private List<RoyalZoneNode> FindSingleLegDijkstra(
            RoyalZoneNode start,
            RoyalZoneNode goal,
            string strategy,
            out List<RoyalZoneEdge> pathEdges)
        {
            pathEdges = new List<RoyalZoneEdge>();
            if (string.Equals(start.Id, goal.Id, StringComparison.OrdinalIgnoreCase))
            {
                return new List<RoyalZoneNode> { start };
            }

            Dictionary<string, double> dist = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> prevNode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, RoyalZoneEdge> prevEdge = new Dictionary<string, RoyalZoneEdge>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < _nodeList.Count; i++)
            {
                dist[_nodeList[i].Id] = double.PositiveInfinity;
            }
            dist[start.Id] = 0.0;

            bool allowBrecilien = string.Equals(start.Id, "5000", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(goal.Id, "5000", StringComparison.OrdinalIgnoreCase);

            while (visited.Count < _nodeList.Count)
            {
                string u = null;
                double best = double.PositiveInfinity;
                foreach (KeyValuePair<string, double> kv in dist)
                {
                    if (!visited.Contains(kv.Key) && kv.Value < best)
                    {
                        best = kv.Value;
                        u = kv.Key;
                    }
                }

                if (u == null || double.IsPositiveInfinity(best)) break;
                if (string.Equals(u, goal.Id, StringComparison.OrdinalIgnoreCase)) break;
                visited.Add(u);

                List<RoyalZoneEdge> neighbors = _adj[u];
                for (int i = 0; i < neighbors.Count; i++)
                {
                    RoyalZoneEdge edge = neighbors[i];
                    RoyalZoneNode target = _nodesById[edge.ToId];

                    if (!allowBrecilien && (edge.IsMistsPortal || target.Security == ZoneSecurity.Mists))
                        continue;

                    double stepCost = EvaluateEdgeWeight(edge, target, goal, strategy);
                    if (double.IsPositiveInfinity(stepCost)) continue;

                    double alt = best + stepCost;
                    if (alt < dist[target.Id])
                    {
                        dist[target.Id] = alt;
                        prevNode[target.Id] = u;
                        prevEdge[target.Id] = edge;
                    }
                }
            }

            if (!prevNode.ContainsKey(goal.Id))
            {
                return null;
            }

            List<RoyalZoneNode> nodes = new List<RoyalZoneNode>();
            List<RoyalZoneEdge> edges = new List<RoyalZoneEdge>();
            string curr = goal.Id;
            while (!string.Equals(curr, start.Id, StringComparison.OrdinalIgnoreCase))
            {
                nodes.Add(_nodesById[curr]);
                edges.Add(prevEdge[curr]);
                curr = prevNode[curr];
            }
            nodes.Add(start);
            nodes.Reverse();
            edges.Reverse();
            pathEdges = edges;
            return nodes;
        }

        private static double EvaluateEdgeWeight(RoyalZoneEdge edge, RoyalZoneNode target, RoyalZoneNode goal, string strategy)
        {
            bool isCaerleonUnderway = string.Equals(target.Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase);
            double dx = target.X - goal.X;
            double dy = target.Y - goal.Y;
            double geomTie = Math.Sqrt(dx * dx + dy * dy) * 0.000001; // < 0.002 per step, purely straightens equal-hop grid diagonals

            switch (strategy)
            {
                case "safe_only":
                    if (target.Security == ZoneSecurity.Red || target.Security == ZoneSecurity.Underway || edge.IsUnderwayTunnel)
                        return double.PositiveInfinity;
                    // Strictly minimum hops within Blue/Yellow safe zones, preferring Blue on ties
                    return 1.0 + (target.Security == ZoneSecurity.Yellow ? 0.003 : 0.0) + geomTie;

                case "safest_surface":
                    if (isCaerleonUnderway || edge.IsUnderwayTunnel)
                        return double.PositiveInfinity;
                    // Strictly minimum hops on surface without underground passages, avoiding Wyre Forest on equal-hop ties
                    double surfTie = 0.0;
                    if (target.Security == ZoneSecurity.Yellow) surfTie += 0.002;
                    else if (target.IsLethal) surfTie += 0.010;
                    if (string.Equals(target.Name, "Wyre Forest", StringComparison.OrdinalIgnoreCase)) surfTie += 0.015;
                    else if (target.GankRisk >= 3) surfTie += 0.006;
                    return 1.0 + surfTie + geomTie;

                case "min_red":
                    // Optional detour mode: willing to walk extra Blue/Yellow maps to minimize open Red Zones
                    double mrCost = 10.0;
                    if (target.Security == ZoneSecurity.Yellow) mrCost += 1.5;
                    if (isCaerleonUnderway)
                    {
                        mrCost += 18.0;
                    }
                    else if (target.Security == ZoneSecurity.Red || target.Security == ZoneSecurity.Underway)
                    {
                        mrCost += 65.0;
                        if (target.GankRisk >= 3) mrCost += 65.0;
                    }
                    return mrCost + geomTie;

                case "shortest":
                default:
                    // Exact mathematical minimum number of map jumps (1.0 per transition).
                    // Micro tie-breakers sum to < 0.35 even over 20 hops, so it NEVER adds 1 extra jump,
                    // while smartly picking safer zones / Underway when two paths have the exact same jump count!
                    double tie = 0.0;
                    if (target.Security == ZoneSecurity.Yellow) tie += 0.002;
                    else if (isCaerleonUnderway) tie += 0.005;
                    else if (target.IsLethal)
                    {
                        tie += 0.009;
                        if (target.GankRisk >= 3) tie += 0.006;
                    }
                    return 1.0 + tie + geomTie;
            }
        }

        private static string BuildStepHint(int idx, List<RoyalZoneNode> nodes, List<RoyalZoneEdge> edges, HashSet<string> stopIds)
        {
            RoyalZoneNode curr = nodes[idx];
            if (idx == 0)
            {
                return "Ponto de partida • Confira peso (<100%) e viaje SEM bandeira de facção.";
            }
            if (idx == nodes.Count - 1)
            {
                if (string.Equals(curr.Name, "Caerleon", StringComparison.OrdinalIgnoreCase))
                    return "Chegada em Caerleon! Dirija-se ao Mercado Negro (NPC) ou Mercado de Caerleon.";
                return "Destino final (" + curr.Name + ") alcançado com sucesso!";
            }

            if (stopIds.Contains(curr.Id))
            {
                return "PARADA INTERMEDIÁRIA: Recolha os itens desta cidade antes de prosseguir.";
            }

            bool nextIsCaerUnderway = idx + 1 < nodes.Count &&
                                      string.Equals(nodes[idx + 1].Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase);
            if (nextIsCaerUnderway)
            {
                return "Entre na passagem subterrânea The Underway dentro deste mapa (leva direto para Caerleon)!";
            }

            if (string.Equals(curr.Id, "CenterCity-DNG-01", StringComparison.OrdinalIgnoreCase))
            {
                return "Atravesse o túnel subterrâneo protegido por Guardas Reais até a saída central em Caerleon.";
            }

            bool nextIsRed = idx + 1 < nodes.Count && nodes[idx + 1].IsLethal && !curr.IsLethal;
            if (nextIsRed)
            {
                return "ÚLTIMA ZONA SEGURA! O próximo portal entra em Zona Vermelha Full-Loot (" + nodes[idx + 1].Name + ").";
            }

            if (curr.GankRisk >= 3)
            {
                return "Portão direto de Caerleon (Alto Risco)! Desvie de olheiros parados na estrada.";
            }

            if (curr.IsLethal)
            {
                return "Zona Vermelha Full-Loot — cheque o número de hostis (PKs) no canto inferior direito.";
            }

            if (curr.Security == ZoneSecurity.Yellow)
            {
                return "Zona Amarela T5 (PvP não-letal, sem perda de itens).";
            }

            return "Zona Azul 100% segura.";
        }

        private static MountAdvice BuildMountAdvice(ComputedRouteResult route, long cargoSilver)
        {
            MountAdvice adv = new MountAdvice();

            if (route.RedZonesCount == 0)
            {
                adv.RiskLevelKey = "safe";
                adv.RiskBadgeText = "RISCO ZERO FULL-LOOT (100% AZUL/AMARELA)";
                adv.RecommendedMount = cargoSilver >= 8000000
                    ? "Boi T8 / Urso Invernal / Mamute"
                    : "Boi de Transporte T5–T7 ou Cervo";
                adv.AlternativeMount = "Javali Selvagem T5 (mais veloz p/ cargas médias)";
                adv.EscapeGearTip = "Viaje SEM bandeira de facção (Unflagged). Em zonas amarelas você nunca perde itens.";
                return adv;
            }

            if (cargoSilver <= 900000)
            {
                adv.RiskLevelKey = "moderate";
                adv.RiskBadgeText = string.Format("{0} ZV ABERTAS{1} • CARGA LEVE",
                    route.OpenRedZonesCount, route.UnderwayCount > 0 ? " + TÚNEL" : "");
                adv.RecommendedMount = "Cavalo Blindado T5 + Bolsa T6";
                adv.AlternativeMount = "Cervo Gigante T4/T6 (se precisar de +peso passivo)";
                adv.EscapeGearTip = "Evite Boi comum em Zona Vermelha! Se desmontado num Boi, você perde o bônus de carga e fica preso em >100% peso.";
            }
            else if (cargoSilver <= 4000000)
            {
                adv.RiskLevelKey = "high";
                adv.RiskBadgeText = string.Format("{0} ZV ABERTAS{1} • CARGA MÉDIA",
                    route.OpenRedZonesCount, route.UnderwayCount > 0 ? " + TÚNEL" : "");
                adv.RecommendedMount = "Javali Selvagem T5 (Passiva de Peso)";
                adv.AlternativeMount = "Cavalo Blindado T6 / Carneiro da Geada";
                adv.EscapeGearTip = "O Javali mantém o bônus de carga mesmo se desmontado! Use Poção de Invisibilidade + Botas de Minerador.";
            }
            else
            {
                adv.RiskLevelKey = "extreme";
                adv.RiskBadgeText = string.Format("{0} ZV ABERTAS{1} • ALTA VALIA",
                    route.OpenRedZonesCount, route.UnderwayCount > 0 ? " + TÚNEL" : "");
                adv.RecommendedMount = "Javali Espectral T7 ou Urso Pardo de Elite";
                adv.AlternativeMount = "Javali de Elite T8 (Lymhurst) + Torta de Porco";
                adv.EscapeGearTip = "Para cargas milionárias: aguarde o evento Assalto de Bandidos (Bandit Assault) ou faça scout prévio com cavalo T3!";
            }

            return adv;
        }
    }
}
