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
        public string Biome { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public bool HasUnderwayEntrance { get; set; }
        public int GankRisk { get; set; } // 0 = Safe, 1 = Non-lethal/Faction, 2 = Lethal Red, 3 = High Chokepoint
        public string Note { get; set; }
        public bool IsMajorDestination { get; set; }

        public string SecurityLabel
        {
            get
            {
                switch (Security)
                {
                    case ZoneSecurity.City: return "Cidade Real (100% Segura)";
                    case ZoneSecurity.Blue: return "Zona Azul (Segura)";
                    case ZoneSecurity.Yellow: return "Zona Amarela (PvP Nocaute)";
                    case ZoneSecurity.Red: return "Zona Vermelha (PvP Full-Loot)";
                    case ZoneSecurity.Underway: return "Subterrâneo (Túnel c/ Guardas)";
                    case ZoneSecurity.Mists: return "Cidade das Brumas (Portais)";
                    default: return "Zona";
                }
            }
        }

        public bool IsLethal
        {
            get { return Security == ZoneSecurity.Red || Security == ZoneSecurity.Underway; }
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
        public string RiskLevelKey { get; set; } // "safe", "moderate", "high", "extreme"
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
        public const double MapWidth = 1080.0;
        public const double MapHeight = 820.0;

        private readonly Dictionary<string, RoyalZoneNode> _nodes = new Dictionary<string, RoyalZoneNode>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RoyalZoneNode> _nodeList = new List<RoyalZoneNode>();
        private readonly List<RoyalZoneEdge> _edgeList = new List<RoyalZoneEdge>();
        private readonly Dictionary<string, List<RoyalZoneEdge>> _adj = new Dictionary<string, List<RoyalZoneEdge>>(StringComparer.OrdinalIgnoreCase);

        public RoyalContinentGraph()
        {
            BuildRoyalContinent();
        }

        public IList<RoyalZoneNode> AllNodes { get { return _nodeList; } }
        public IList<RoyalZoneEdge> AllEdges { get { return _edgeList; } }

        public RoyalZoneNode GetNode(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return null;
            RoyalZoneNode n;
            if (_nodes.TryGetValue(idOrName.Trim(), out n)) return n;

            for (int i = 0; i < _nodeList.Count; i++)
            {
                if (string.Equals(_nodeList[i].Name, idOrName.Trim(), StringComparison.OrdinalIgnoreCase))
                    return _nodeList[i];
            }
            return null;
        }

        public List<RoyalZoneNode> GetSelectableCitiesAndHubs()
        {
            return _nodeList.Where(n => n.IsMajorDestination).ToList();
        }

        public List<RoyalZoneNode> GetAllZonesSorted()
        {
            List<RoyalZoneNode> copy = new List<RoyalZoneNode>(_nodeList);
            copy.Sort((a, b) =>
            {
                if (a.IsMajorDestination != b.IsMajorDestination)
                    return a.IsMajorDestination ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            return copy;
        }

        private void AddNode(
            string id,
            string name,
            string tier,
            ZoneSecurity sec,
            string biome,
            double x,
            double y,
            int gankRisk,
            bool underwayEntrance,
            bool majorDest,
            string note)
        {
            RoyalZoneNode node = new RoyalZoneNode
            {
                Id = id,
                Name = name,
                TierLabel = tier,
                Security = sec,
                Biome = biome,
                X = x,
                Y = y,
                GankRisk = gankRisk,
                HasUnderwayEntrance = underwayEntrance,
                IsMajorDestination = majorDest,
                Note = note ?? ""
            };
            _nodes[id] = node;
            _nodeList.Add(node);
            _adj[id] = new List<RoyalZoneEdge>();
        }

        private void Connect(string a, string b, int seconds = 38, bool underway = false, bool mists = false)
        {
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

        private void BuildRoyalContinent()
        {
            // === MAJOR CITIES & CENTRAL HUB ===
            AddNode("Caerleon", "Caerleon", "Cidade", ZoneSecurity.City, "Coração Real", 540, 398, 0, false, true,
                "Capital fora-da-lei e sede do Mercado Negro (NPC). Cercada exclusivamente por Zonas Vermelhas Full-Loot.");
            AddNode("Caerleon Underway", "Subterrâneo (Underway)", "Túnel", ZoneSecurity.Underway, "Subterrâneo", 540, 466, 2, false, false,
                "Rede de túneis vermelhos com Guardas Reais conectando Mardale, Malag Crevasse, Longtimber Glen e Deadvein Gully direto a Caerleon.");

            AddNode("Thetford", "Thetford", "Cidade", ZoneSecurity.City, "Pântano (NO)", 212, 145, 0, false, true,
                "Cidade Real do Pântano • Bônus de Refino: Barras de Metal (+36,7%) • 3 Zonas Vermelhas até Caerleon.");
            AddNode("Fort Sterling", "Fort Sterling", "Cidade", ZoneSecurity.City, "Montanha (NE)", 858, 148, 0, false, true,
                "Cidade Real da Montanha • Bônus de Refino: Tábuas de Madeira (+36,7%) • Apenas 2 Zonas Vermelhas até Caerleon.");
            AddNode("Lymhurst", "Lymhurst", "Cidade", ZoneSecurity.City, "Floresta (SE)", 888, 622, 0, false, true,
                "Cidade Real da Floresta • Bônus de Refino: Tecido (+36,7%) • Famosa por comboios durante Assalto de Bandidos.");
            AddNode("Bridgewatch", "Bridgewatch", "Cidade", ZoneSecurity.City, "Estepe (SO)", 468, 742, 0, false, true,
                "Cidade Real da Estepe • Bônus de Refino: Blocos de Pedra (+36,7%) • Apenas 2 Zonas Vermelhas até Caerleon.");
            AddNode("Martlock", "Martlock", "Cidade", ZoneSecurity.City, "Planalto (O)", 145, 452, 0, false, true,
                "Cidade Real do Planalto • Bônus de Refino: Couro (+36,7%) • Apenas 2 Zonas Vermelhas até Caerleon (via Mardale).");
            AddNode("Brecilien", "Brecilien (Brumas)", "Cidade", ZoneSecurity.Mists, "Brumas", 84, 215, 1, false, true,
                "Cidade oculta nas Brumas. Saída exige encontrar portal instável nas Brumas ou Estradas Avalonianas até o Continente Real.");

            // === STARTER CROSSES ===
            AddNode("Swamp Cross", "Swamp Cross", "T4", ZoneSecurity.Blue, "Pântano", 118, 92, 0, false, false,
                "Vila portuária inicial do Pântano (100% Segura).");
            AddNode("Mountain Cross", "Mountain Cross", "T4", ZoneSecurity.Blue, "Montanha", 960, 95, 0, false, false,
                "Vila portuária inicial da Montanha (100% Segura).");
            AddNode("Forest Cross", "Forest Cross", "T4", ZoneSecurity.Blue, "Floresta", 982, 682, 0, false, false,
                "Vila portuária inicial da Floresta (100% Segura).");
            AddNode("Steppe Cross", "Steppe Cross", "T4", ZoneSecurity.Blue, "Estepe", 362, 780, 0, false, false,
                "Vila portuária inicial da Estepe (100% Segura).");
            AddNode("Highland Cross", "Highland Cross", "T4", ZoneSecurity.Blue, "Planalto", 66, 468, 0, false, false,
                "Vila portuária inicial do Planalto (100% Segura).");

            // === INNER RED RING (DIRECT CAERLEON GATES) ===
            AddNode("Murkweald", "Murkweald", "T6", ZoneSecurity.Red, "Pântano", 435, 318, 3, false, false,
                "Portão Noroeste de Caerleon (Zona Vermelha Full-Loot). Olheiros frequentes nos portões.");
            AddNode("Creag Morr", "Creag Morr", "T6", ZoneSecurity.Red, "Montanha", 650, 318, 3, false, false,
                "Portão Nordeste de Caerleon (Zona Vermelha Full-Loot). Considere usar o Subterrâneo em Malag Crevasse.");
            AddNode("Wyre Forest", "Wyre Forest", "T6", ZoneSecurity.Red, "Floresta", 682, 428, 3, false, false,
                "ALERTA MÁXIMO: Portão Leste de Caerleon com alta concentração histórica de gankers. Desvie via Longtimber Glen -> Subterrâneo!");
            AddNode("Roastcorpse Steppe", "Roastcorpse Steppe", "T6", ZoneSecurity.Red, "Estepe", 492, 538, 3, false, false,
                "Portão Sul de Caerleon (Zona Vermelha Full-Loot). Alternativa mais segura: túnel em Deadvein Gully.");
            AddNode("Birken Fell", "Birken Fell", "T6", ZoneSecurity.Red, "Planalto", 398, 418, 3, false, false,
                "Portão Oeste de Caerleon (Zona Vermelha Full-Loot). Alternativa com guardas: túnel em Mardale.");

            // === OUTER RED RING & UNDERWAY ENTRANCES ===
            AddNode("Mardale", "Mardale", "T6", ZoneSecurity.Red, "Planalto", 308, 418, 2, true, false,
                "Possui ENTRADA DO SUBTERRÂNEO (Underway) direto para Caerleon! Principal acesso vindo de Martlock.");
            AddNode("Bowscale Fell", "Bowscale Fell", "T6", ZoneSecurity.Red, "Planalto", 348, 522, 2, false, false,
                "Zona Vermelha T6 de transição entre Planalto e Estepe.");
            AddNode("Malag Crevasse", "Malag Crevasse", "T6", ZoneSecurity.Red, "Montanha", 698, 242, 2, true, false,
                "Possui ENTRADA DO SUBTERRÂNEO (Underway) direto para Caerleon! Principal acesso vindo de Fort Sterling.");
            AddNode("Cairn Camain", "Cairn Camain", "T7", ZoneSecurity.Red, "Montanha", 572, 235, 2, false, false,
                "Zona Vermelha T7 ao norte de Caerleon.");
            AddNode("Longtimber Glen", "Longtimber Glen", "T6", ZoneSecurity.Red, "Floresta", 758, 488, 2, true, false,
                "Possui ENTRADA DO SUBTERRÂNEO (Underway) direto para Caerleon — permite pular Wyre Forest!");
            AddNode("Highbole Glen", "Highbole Glen", "T6", ZoneSecurity.Red, "Floresta", 815, 542, 2, false, false,
                "Primeira Zona Vermelha saindo de Lymhurst rumo a Caerleon.");
            AddNode("Blackthorn Quarry", "Blackthorn Quarry", "T7", ZoneSecurity.Red, "Floresta", 752, 362, 2, false, false,
                "Zona Vermelha T7 entre Montanha e Floresta.");
            AddNode("Deadvein Gully", "Deadvein Gully", "T6", ZoneSecurity.Red, "Estepe", 478, 608, 2, true, false,
                "Possui ENTRADA DO SUBTERRÂNEO (Underway) direto para Caerleon! Principal acesso vindo de Bridgewatch.");
            AddNode("Kindred's Folly", "Kindred's Folly", "T6", ZoneSecurity.Red, "Estepe", 622, 592, 2, false, false,
                "Zona Vermelha T6 conectando Estepe e Floresta.");
            AddNode("Falsestep Marsh", "Falsestep Marsh", "T6", ZoneSecurity.Red, "Pântano", 362, 250, 2, false, false,
                "Zona Vermelha T6 intermediária no corredor de Thetford.");
            AddNode("Stumprot Swamp", "Stumprot Swamp", "T6", ZoneSecurity.Red, "Pântano", 308, 202, 2, false, false,
                "Primeira Zona Vermelha saindo de Thetford rumo a Caerleon.");

            // === THETFORD & NORTH SAFE CORRIDOR ===
            AddNode("Sunkenbough Woods", "Sunkenbough Woods", "T4", ZoneSecurity.Blue, "Pântano", 240, 218, 0, false, false,
                "Zona Azul T4 segura ao sul de Thetford.");
            AddNode("Wispwhisper Marsh", "Wispwhisper Marsh", "T5", ZoneSecurity.Yellow, "Pântano", 278, 160, 1, false, false,
                "Zona Amarela T5 antes da fronteira vermelha de Thetford.");
            AddNode("Greenhollow Copse", "Greenhollow Copse", "T4", ZoneSecurity.Blue, "Pântano", 338, 115, 0, false, false,
                "Zona Azul T4 no corredor norte Thetford ↔ Fort Sterling.");
            AddNode("Runnel Sink", "Runnel Sink", "T5", ZoneSecurity.Yellow, "Pântano", 468, 98, 1, false, false,
                "Zona Amarela T5 segura contra Full-Loot no anel norte.");
            AddNode("Frostspring Passage", "Frostspring Passage", "T5", ZoneSecurity.Yellow, "Montanha", 608, 98, 1, false, false,
                "Zona Amarela T5 conectando Pântano e Montanha pelo norte.");
            AddNode("Whitebank Ridge", "Whitebank Ridge", "T4", ZoneSecurity.Blue, "Montanha", 738, 115, 0, false, false,
                "Zona Azul T4 segura a oeste de Fort Sterling.");

            // === FORT STERLING & EAST SAFE CORRIDOR ===
            AddNode("Whitebank Stream", "Whitebank Stream", "T4", ZoneSecurity.Blue, "Montanha", 820, 226, 0, false, false,
                "Zona Azul T4 segura ao sul de Fort Sterling.");
            AddNode("Cairn Fidair", "Cairn Fidair", "T5", ZoneSecurity.Yellow, "Montanha", 755, 192, 1, false, false,
                "Última Zona Amarela T5 segura antes de entrar em Malag Crevasse (Vermelha).");
            AddNode("Mawar Gorge", "Mawar Gorge", "T5", ZoneSecurity.Yellow, "Montanha", 888, 312, 1, false, false,
                "Zona Amarela T5 no corredor leste Fort Sterling ↔ Lymhurst.");
            AddNode("Hornbeam Wood", "Hornbeam Wood", "T5", ZoneSecurity.Yellow, "Floresta", 908, 424, 1, false, false,
                "Zona Amarela T5 no corredor leste da Floresta.");
            AddNode("Birchcopse", "Birchcopse", "T4", ZoneSecurity.Blue, "Floresta", 902, 528, 0, false, false,
                "Zona Azul T4 segura ao norte de Lymhurst.");

            // === LYMHURST & SOUTH-EAST SAFE CORRIDOR ===
            AddNode("Ferndell", "Ferndell", "T4", ZoneSecurity.Blue, "Floresta", 822, 642, 0, false, false,
                "Zona Azul T4 segura a oeste de Lymhurst.");
            AddNode("Yew Wood", "Yew Wood", "T5", ZoneSecurity.Yellow, "Floresta", 852, 576, 1, false, false,
                "Última Zona Amarela T5 antes da fronteira vermelha de Highbole Glen.");
            AddNode("Cedarcopse", "Cedarcopse", "T5", ZoneSecurity.Yellow, "Floresta", 742, 706, 1, false, false,
                "Zona Amarela T5 no corredor seguro Lymhurst ↔ Bridgewatch.");
            AddNode("Dryvein Oasis", "Dryvein Oasis", "T5", ZoneSecurity.Yellow, "Estepe", 635, 732, 1, false, false,
                "Zona Amarela T5 na transição Floresta ↔ Estepe.");
            AddNode("Prospector's Hope", "Prospector's Hope", "T4", ZoneSecurity.Blue, "Estepe", 552, 742, 0, false, false,
                "Zona Azul T4 segura a leste de Bridgewatch.");

            // === BRIDGEWATCH & SOUTH-WEST SAFE CORRIDOR ===
            AddNode("Swaygrass Steppe", "Swaygrass Steppe", "T4", ZoneSecurity.Blue, "Estepe", 386, 712, 0, false, false,
                "Zona Azul T4 segura a oeste de Bridgewatch.");
            AddNode("Snapshaft Trough", "Snapshaft Trough", "T5", ZoneSecurity.Yellow, "Estepe", 468, 672, 1, false, false,
                "Última Zona Amarela T5 segura antes de entrar em Deadvein Gully (Vermelha).");
            AddNode("Lazygrass Plain", "Lazygrass Plain", "T5", ZoneSecurity.Yellow, "Estepe", 306, 682, 1, false, false,
                "Zona Amarela T5 no corredor seguro Bridgewatch ↔ Martlock.");
            AddNode("Gutras Hill", "Gutras Hill", "T5", ZoneSecurity.Yellow, "Planalto", 228, 612, 1, false, false,
                "Zona Amarela T5 na transição Estepe ↔ Planalto.");
            AddNode("Pen Garn", "Pen Garn", "T4", ZoneSecurity.Blue, "Planalto", 174, 538, 0, false, false,
                "Zona Azul T4 segura ao sul de Martlock.");

            // === MARTLOCK & NORTH-WEST SAFE CORRIDOR ===
            AddNode("Haytor", "Haytor", "T4", ZoneSecurity.Blue, "Planalto", 204, 404, 0, false, false,
                "Zona Azul T4 segura a nordeste de Martlock.");
            AddNode("Bellever Tor", "Bellever Tor", "T5", ZoneSecurity.Yellow, "Planalto", 252, 444, 1, false, false,
                "Última Zona Amarela T5 segura antes de Mardale (Vermelha / Entrada do Subterrâneo).");
            AddNode("Crose Gorge", "Crose Gorge", "T5", ZoneSecurity.Yellow, "Planalto", 166, 332, 1, false, false,
                "Zona Amarela T5 no corredor seguro Martlock ↔ Thetford.");
            AddNode("Dusklight Fen", "Dusklight Fen", "T5", ZoneSecurity.Yellow, "Pântano", 186, 248, 1, false, false,
                "Zona Amarela T5 conectando Planalto e Pântano.");

            // === CONNECTIONS: STARTER CROSSES ===
            Connect("Thetford", "Swamp Cross", 30);
            Connect("Fort Sterling", "Mountain Cross", 30);
            Connect("Lymhurst", "Forest Cross", 30);
            Connect("Bridgewatch", "Steppe Cross", 30);
            Connect("Martlock", "Highland Cross", 30);

            // === CONNECTIONS: SAFE OUTER PERIMETER (BLUE & YELLOW) ===
            // Thetford <-> Fort Sterling (North)
            Connect("Thetford", "Greenhollow Copse", 36);
            Connect("Greenhollow Copse", "Runnel Sink", 38);
            Connect("Runnel Sink", "Frostspring Passage", 38);
            Connect("Frostspring Passage", "Whitebank Ridge", 38);
            Connect("Whitebank Ridge", "Fort Sterling", 36);

            // Fort Sterling <-> Lymhurst (East)
            Connect("Fort Sterling", "Whitebank Stream", 36);
            Connect("Whitebank Stream", "Mawar Gorge", 38);
            Connect("Mawar Gorge", "Hornbeam Wood", 38);
            Connect("Hornbeam Wood", "Birchcopse", 38);
            Connect("Birchcopse", "Lymhurst", 36);

            // Lymhurst <-> Bridgewatch (South-East)
            Connect("Lymhurst", "Ferndell", 36);
            Connect("Ferndell", "Cedarcopse", 38);
            Connect("Cedarcopse", "Dryvein Oasis", 38);
            Connect("Dryvein Oasis", "Prospector's Hope", 38);
            Connect("Prospector's Hope", "Bridgewatch", 36);

            // Bridgewatch <-> Martlock (South-West)
            Connect("Bridgewatch", "Swaygrass Steppe", 36);
            Connect("Swaygrass Steppe", "Lazygrass Plain", 38);
            Connect("Lazygrass Plain", "Gutras Hill", 38);
            Connect("Gutras Hill", "Pen Garn", 38);
            Connect("Pen Garn", "Martlock", 36);

            // Martlock <-> Thetford (North-West)
            Connect("Martlock", "Haytor", 36);
            Connect("Haytor", "Crose Gorge", 38);
            Connect("Crose Gorge", "Dusklight Fen", 38);
            Connect("Dusklight Fen", "Sunkenbough Woods", 38);
            Connect("Sunkenbough Woods", "Thetford", 36);

            // === CONNECTIONS: CITY APPROACHES TO RED RING ===
            // Martlock approach (2 Red Zones: Mardale -> Birken Fell / Underway -> Caerleon)
            Connect("Martlock", "Bellever Tor", 36);
            Connect("Haytor", "Bellever Tor", 34);
            Connect("Bellever Tor", "Mardale", 40);
            Connect("Gutras Hill", "Bowscale Fell", 42);

            // Bridgewatch approach (2 Red Zones: Deadvein Gully -> Roastcorpse / Underway -> Caerleon)
            Connect("Bridgewatch", "Snapshaft Trough", 36);
            Connect("Swaygrass Steppe", "Snapshaft Trough", 34);
            Connect("Snapshaft Trough", "Deadvein Gully", 40);
            Connect("Dryvein Oasis", "Kindred's Folly", 42);

            // Lymhurst approach (3 Surface Red Zones OR 2 Red + Underway skipping Wyre Forest)
            Connect("Lymhurst", "Yew Wood", 36);
            Connect("Ferndell", "Yew Wood", 34);
            Connect("Yew Wood", "Highbole Glen", 40);
            Connect("Highbole Glen", "Longtimber Glen", 40);
            Connect("Mawar Gorge", "Blackthorn Quarry", 42);

            // Fort Sterling approach (2 Red Zones: Malag Crevasse -> Creag Morr / Underway -> Caerleon)
            Connect("Fort Sterling", "Cairn Fidair", 36);
            Connect("Whitebank Stream", "Cairn Fidair", 34);
            Connect("Cairn Fidair", "Malag Crevasse", 40);
            Connect("Frostspring Passage", "Cairn Camain", 42);

            // Thetford approach (3 Red Zones: Stumprot -> Falsestep -> Murkweald -> Caerleon)
            Connect("Thetford", "Wispwhisper Marsh", 36);
            Connect("Sunkenbough Woods", "Wispwhisper Marsh", 34);
            Connect("Wispwhisper Marsh", "Stumprot Swamp", 40);
            Connect("Stumprot Swamp", "Falsestep Marsh", 40);

            // === CONNECTIONS: RED ZONE RING & CAERLEON GATES ===
            Connect("Falsestep Marsh", "Murkweald", 40);
            Connect("Falsestep Marsh", "Mardale", 42);
            Connect("Falsestep Marsh", "Cairn Camain", 42);
            Connect("Cairn Camain", "Malag Crevasse", 40);
            Connect("Cairn Camain", "Creag Morr", 40);
            Connect("Malag Crevasse", "Creag Morr", 40);
            Connect("Malag Crevasse", "Blackthorn Quarry", 42);
            Connect("Blackthorn Quarry", "Creag Morr", 40);
            Connect("Blackthorn Quarry", "Wyre Forest", 40);
            Connect("Longtimber Glen", "Wyre Forest", 40);
            Connect("Longtimber Glen", "Kindred's Folly", 42);
            Connect("Kindred's Folly", "Roastcorpse Steppe", 40);
            Connect("Kindred's Folly", "Deadvein Gully", 40);
            Connect("Deadvein Gully", "Roastcorpse Steppe", 40);
            Connect("Deadvein Gully", "Bowscale Fell", 42);
            Connect("Bowscale Fell", "Birken Fell", 40);
            Connect("Bowscale Fell", "Mardale", 40);
            Connect("Mardale", "Birken Fell", 40);
            Connect("Murkweald", "Birken Fell", 42);
            Connect("Murkweald", "Creag Morr", 42);

            // Direct Surface Gates into Caerleon
            Connect("Murkweald", "Caerleon", 40);
            Connect("Creag Morr", "Caerleon", 40);
            Connect("Wyre Forest", "Caerleon", 40);
            Connect("Roastcorpse Steppe", "Caerleon", 40);
            Connect("Birken Fell", "Caerleon", 40);

            // === CONNECTIONS: CAERLEON UNDERWAY TUNNELS ===
            Connect("Mardale", "Caerleon Underway", 44, true, false);
            Connect("Malag Crevasse", "Caerleon Underway", 44, true, false);
            Connect("Longtimber Glen", "Caerleon Underway", 44, true, false);
            Connect("Deadvein Gully", "Caerleon Underway", 44, true, false);
            Connect("Caerleon Underway", "Caerleon", 22, true, false);

            // === CONNECTIONS: BRECILIEN MISTS PORTALS ===
            Connect("Brecilien", "Wispwhisper Marsh", 55, false, true);
            Connect("Brecilien", "Bellever Tor", 55, false, true);
        }

        public ComputedRouteResult ComputeRoute(
            string originName,
            IList<string> waypoints,
            string destName,
            string strategy,
            long cargoValueSilver)
        {
            RoyalZoneNode origin = GetNode(originName) ?? GetNode("Martlock");
            RoyalZoneNode dest = GetNode(destName) ?? GetNode("Caerleon");
            string strat = string.IsNullOrEmpty(strategy) ? "underway" : strategy.ToLowerInvariant();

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

            // Build full ordered sequence of stops: [Origin, ...Waypoints..., Dest]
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

                // Between two non-Caerleon Royal Cities, prefer 100% safe outer ring unless user explicitly requested "shortest"
                string segStrat = strat;
                bool neitherIsLethalHub = !segStart.IsLethal && !segEnd.IsLethal &&
                                          !string.Equals(segStart.Id, "Caerleon", StringComparison.OrdinalIgnoreCase) &&
                                          !string.Equals(segEnd.Id, "Caerleon", StringComparison.OrdinalIgnoreCase);
                if (neitherIsLethalHub && strat != "shortest")
                {
                    segStrat = "safe_only";
                }

                List<RoyalZoneEdge> legEdges;
                List<RoyalZoneNode> legNodes = FindSingleLegDijkstra(segStart, segEnd, segStrat, out legEdges);

                if (legNodes == null && segStrat == "safe_only")
                {
                    usedFallback = true;
                    legNodes = FindSingleLegDijkstra(segStart, segEnd, "underway", out legEdges);
                }

                if (legNodes == null)
                {
                    result.Found = false;
                    result.WarningMessage = "Não foi possível encontrar um caminho conectado entre " + segStart.Name + " e " + segEnd.Name + ".";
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
                result.WarningMessage = "Atenção: Caerleon é cercada exclusivamente por Zonas Vermelhas (Full-Loot). Não existe rota 100% Azul/Amarela até Caerleon; exibindo a rota de menor exposição via Subterrâneo.";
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
                    else if (z.Security == ZoneSecurity.Red) result.RedZonesCount++;
                    else if (z.Security == ZoneSecurity.Underway)
                    {
                        result.UnderwayCount++;
                        result.RedZonesCount++;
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
            if (validStops.Count > 0)
            {
                result.OptimizationNote = "Rota Multi-Cidades otimizada: coleta pelos corredores Azuis/Amarelos seguros primeiro e realiza apenas 1 entrada final em Zona Vermelha rumo ao destino.";
            }
            else if (result.UnderwayCount > 0)
            {
                result.OptimizationNote = "Utiliza o Subterrâneo de Caerleon (Underway) com Guardas Reais para evitar os portões externos mais visados por gankers.";
            }
            else if (result.RedZonesCount == 0)
            {
                result.OptimizationNote = "Rota 100% não-letal pelo anel externo Real (Zonas Azuis e Amarelas). Risco zero de perder itens (viaje sem bandeira de facção).";
            }
            else
            {
                result.OptimizationNote = "Rota direta pela superfície em Zonas Vermelhas. Cuidado redobrado com olheiros parados nos portões.";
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

            // If Caerleon Advisor sends a Multi-City shopping list, origin may be the first city of that list
            // and middleStops are the other Royal Cities to collect from before heading to Caerleon!
            // If dest is Caerleon and origin + middleStops are all Royal Cities, optimize the full visitation order!
            List<RoyalZoneNode> citiesToOrder = new List<RoyalZoneNode>();
            citiesToOrder.Add(origin);
            for (int i = 0; i < middleStops.Count; i++)
            {
                if (citiesToOrder.Count < 5) citiesToOrder.Add(middleStops[i]);
            }

            bool allSafeOrigins = citiesToOrder.All(c => !c.IsLethal && !string.Equals(c.Id, "Caerleon", StringComparison.OrdinalIgnoreCase));
            if (allSafeOrigins && string.Equals(dest.Id, "Caerleon", StringComparison.OrdinalIgnoreCase) && citiesToOrder.Count <= 5)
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
                bool safeLeg = !string.Equals(seq[i + 1].Id, "Caerleon", StringComparison.OrdinalIgnoreCase);
                List<RoyalZoneEdge> edges;
                List<RoyalZoneNode> nodes = FindSingleLegDijkstra(seq[i], seq[i + 1], safeLeg ? "safe_only" : strat, out edges);
                if (nodes == null) return 1e9;

                for (int k = 1; k < nodes.Count; k++)
                {
                    total += 10.0;
                    if (nodes[k].Security == ZoneSecurity.Red) total += 120.0;
                    if (nodes[k].Security == ZoneSecurity.Underway) total += 85.0;
                    if (nodes[k].GankRisk >= 3) total += 90.0;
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

            bool allowBrecilien = string.Equals(start.Id, "Brecilien", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(goal.Id, "Brecilien", StringComparison.OrdinalIgnoreCase);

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
                    RoyalZoneNode target = _nodes[edge.ToId];

                    if (!allowBrecilien && (edge.IsMistsPortal || target.Security == ZoneSecurity.Mists))
                        continue;

                    double stepCost = EvaluateEdgeWeight(edge, target, strategy);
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
                nodes.Add(_nodes[curr]);
                edges.Add(prevEdge[curr]);
                curr = prevNode[curr];
            }
            nodes.Add(start);
            nodes.Reverse();
            edges.Reverse();
            pathEdges = edges;
            return nodes;
        }

        private static double EvaluateEdgeWeight(RoyalZoneEdge edge, RoyalZoneNode target, string strategy)
        {
            switch (strategy)
            {
                case "safe_only":
                    if (target.Security == ZoneSecurity.Red || target.Security == ZoneSecurity.Underway || edge.IsUnderwayTunnel)
                        return double.PositiveInfinity;
                    return edge.BaseSeconds + (target.Security == ZoneSecurity.Yellow ? 8.0 : 0.0);

                case "shortest":
                    double shortCost = edge.BaseSeconds;
                    if (edge.IsUnderwayTunnel) shortCost += 12.0;
                    if (target.GankRisk >= 3) shortCost += 8.0;
                    return shortCost;

                case "safest_surface":
                    if (edge.IsUnderwayTunnel || target.Security == ZoneSecurity.Underway)
                        return 900.0; // Avoid tunnels unless forced
                    double surfCost = edge.BaseSeconds;
                    if (target.Security == ZoneSecurity.Yellow) surfCost += 12.0;
                    if (target.Security == ZoneSecurity.Red) surfCost += 180.0;
                    if (target.Name == "Wyre Forest") surfCost += 260.0; // Heavy gank chokepoint
                    else if (target.GankRisk >= 3) surfCost += 85.0;
                    return surfCost;

                case "underway":
                default:
                    double uwCost = edge.BaseSeconds;
                    if (target.Security == ZoneSecurity.Yellow) uwCost += 10.0;
                    if (target.Security == ZoneSecurity.Red) uwCost += 190.0;
                    if (target.GankRisk >= 3) uwCost += 240.0; // Strongly bypass Wyre Forest / Creag Morr / Birken Fell via Underway!
                    if (edge.IsUnderwayTunnel || target.Security == ZoneSecurity.Underway) uwCost += 55.0;
                    return uwCost;
            }
        }

        private static string BuildStepHint(int idx, List<RoyalZoneNode> nodes, List<RoyalZoneEdge> edges, HashSet<string> stopIds)
        {
            RoyalZoneNode curr = nodes[idx];
            if (idx == 0)
            {
                return "Ponto de partida • Confira peso (<100%), poções de fuga e viaje SEM bandeira de facção.";
            }
            if (idx == nodes.Count - 1)
            {
                if (string.Equals(curr.Id, "Caerleon", StringComparison.OrdinalIgnoreCase))
                    return "Destino final alcançado! Dirija-se ao Mercado Negro (NPC) ou Mercado de Caerleon.";
                return "Destino final alcançado com sucesso.";
            }

            if (stopIds.Contains(curr.Id))
            {
                return "PARADA DE COMPRA: Recolha os itens desta Cidade Real antes de seguir viagem.";
            }

            bool nextIsTunnel = idx < edges.Count && edges[idx].IsUnderwayTunnel;
            if (nextIsTunnel && curr.HasUnderwayEntrance)
            {
                return "Entre no portal do Subterrâneo de Caerleon (ícone de masmorra/túnel) dentro deste mapa!";
            }

            if (curr.Security == ZoneSecurity.Underway)
            {
                return "Siga pelos túneis próximos aos Guardas Reais até a escadaria central de Caerleon.";
            }

            bool nextIsRed = idx + 1 < nodes.Count && nodes[idx + 1].IsLethal && !curr.IsLethal;
            if (nextIsRed)
            {
                return "ÚLTIMA ZONA SEGURA! A próxima saída entra em Zona Vermelha Full-Loot (verifique contagem de PKs no canto inferior direito).";
            }

            if (curr.GankRisk >= 3)
            {
                return "Gargalo Vermelho de Alto Risco! Evite estradas principais e fique longe de olheiros desmontados no portão.";
            }

            if (curr.Security == ZoneSecurity.Red)
            {
                return "Zona Vermelha Letal — observe o contador de hostis (PKs) assim que o escudo de bolha ativar.";
            }

            if (curr.Security == ZoneSecurity.Yellow)
            {
                return "Zona Amarela (apenas nocaute). Mantenha-se sem facção para ignorar lutas de facção.";
            }

            return "Zona Azul 100% segura — siga pela estrada principal.";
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
                adv.EscapeGearTip = "Viaje SEM bandeira de facção (Unflagged). Em zonas amarelas você nunca perde seus itens.";
                return adv;
            }

            // Lethal Red Zones involved!
            if (cargoSilver <= 900000)
            {
                adv.RiskLevelKey = "moderate";
                adv.RiskBadgeText = string.Format("{0} ZONAS VERMELHAS • CARGA LEVE", route.RedZonesCount);
                adv.RecommendedMount = "Cavalo Blindado T5 + Bolsa T6";
                adv.AlternativeMount = "Cervo Gigante T4/T6 (se precisar de +peso passivo)";
                adv.EscapeGearTip = "Evite Boi comum! Se desmontado num Boi, você perde o bônus de carga e fica preso em >100% peso.";
            }
            else if (cargoSilver <= 4000000)
            {
                adv.RiskLevelKey = "high";
                adv.RiskBadgeText = string.Format("{0} ZONAS VERMELHAS • CARGA MÉDIA", route.RedZonesCount);
                adv.RecommendedMount = "Javali Selvagem T5 (Passiva de Peso)";
                adv.AlternativeMount = "Cavalo Blindado T6 / Carneiro da Geada";
                adv.EscapeGearTip = "O Javali mantém o bônus de carga mesmo se desmontado! Use Poção de Invisibilidade + Botas de Minerador.";
            }
            else
            {
                adv.RiskLevelKey = "extreme";
                adv.RiskBadgeText = string.Format("{0} ZONAS VERMELHAS • ALTA VALIA", route.RedZonesCount);
                adv.RecommendedMount = "Javali Espectral T7 ou Urso Pardo de Elite";
                adv.AlternativeMount = "Javali de Elite T8 (Lymhurst) + Torta de Porco";
                adv.EscapeGearTip = "Para cargas milionárias: aguarde o evento Assalto de Bandidos (Bandit Assault) ou faça scout prévio com cavalo T3!";
            }

            return adv;
        }
    }
}
