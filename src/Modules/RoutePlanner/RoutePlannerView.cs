using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AOToolbox.Core;

namespace AOToolbox.Modules.RoutePlanner
{
    public class RoutePlannerSavedState
    {
        public string Origin { get; set; }
        public string Destination { get; set; }
        public string Strategy { get; set; }
        public long CargoSilver { get; set; }
        public string[] Waypoints { get; set; }

        public RoutePlannerSavedState()
        {
            Origin = "Martlock";
            Destination = "Caerleon";
            Strategy = "shortest";
            CargoSilver = 1500000;
            Waypoints = new string[0];
        }
    }

    public class RouteComboItem
    {
        public string Value { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public class RoutePlannerView : UserControl
    {
        private readonly AppServices _services;
        private readonly string _moduleId;
        private readonly RoyalContinentGraph _graph;

        private ColumnDefinition _sidebarCol;
        private Border _sidebarBorder;
        private Button _btnToggleSidebar;
        private bool _sidebarVisible = true;

        private Border _linkedBannerCard;
        private TextBlock _lblLinkedTitle;
        private TextBlock _lblLinkedSub;
        private string _linkedSourceModuleId;

        private ComboBox _cmbOrigin;
        private ComboBox _cmbDest;
        private ComboBox _cmbStrategy;
        private ComboBox _cmbAddWaypoint;
        private WrapPanel _waypointsChipPanel;
        private TextBox _txtCargoValue;

        private TextBlock _lblMountMain;
        private TextBlock _lblMountAlt;
        private TextBlock _lblMountTip;
        private Border _mountRiskBadge;
        private TextBlock _lblMountRiskBadge;

        private TextBlock _lblTopSummary;
        private Border _warningBanner;
        private TextBlock _lblWarningBanner;

        private TextBlock _kpiRouteMain;
        private TextBlock _kpiRouteSub;
        private TextBlock _kpiRiskMain;
        private TextBlock _kpiRiskSub;
        private TextBlock _kpiTimeMain;
        private TextBlock _kpiTimeSub;
        private TextBlock _kpiMountMain;
        private TextBlock _kpiMountSub;

        private InteractiveMapControl _mapControl;
        private StackPanel _stepsStack;
        private TextBox _txtZoneSearch;
        private StackPanel _zoneSearchResultsPanel;
        private Border _zoneSearchPopupCard;

        private readonly List<string> _waypoints = new List<string>();
        private ComputedRouteResult _currentResult;
        private bool _suppressAutoCompute;

        public RoutePlannerView(AppServices services, string moduleId)
        {
            _services = services;
            _moduleId = moduleId;
            _graph = RoyalContinentGraph.Shared;

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());
            BuildLayout();
            LoadSavedState();
            RecalculateRoute();

            Loaded += (s, e) =>
            {
                if (_mapControl != null) _mapControl.FitMapToViewport();
            };
        }

        public void FocusSearch()
        {
            if (_txtZoneSearch != null) _txtZoneSearch.Focus();
        }

        public void SaveState()
        {
            RoutePlannerSavedState st = new RoutePlannerSavedState
            {
                Origin = GetComboVal(_cmbOrigin, "Martlock"),
                Destination = GetComboVal(_cmbDest, "Caerleon"),
                Strategy = GetComboVal(_cmbStrategy, "shortest"),
                CargoSilver = FormatHelpers.ParseLongDigits(_txtCargoValue.Text, 1500000L),
                Waypoints = _waypoints.ToArray()
            };
            _services.Settings.Save(_moduleId, st);
        }

        public void ApplyExternalRouteRequest(RoutePlanRequest req)
        {
            if (req == null) return;
            _suppressAutoCompute = true;
            try
            {
                SelectComboVal(_cmbOrigin, req.OriginCity);
                SelectComboVal(_cmbDest, string.IsNullOrEmpty(req.DestinationCity) ? "Caerleon" : req.DestinationCity);
                if (!string.IsNullOrEmpty(req.PreferredStrategy))
                {
                    SelectComboVal(_cmbStrategy, req.PreferredStrategy);
                }

                _waypoints.Clear();
                if (req.Waypoints != null)
                {
                    for (int i = 0; i < req.Waypoints.Count; i++)
                    {
                        string wp = req.Waypoints[i];
                        if (!string.IsNullOrEmpty(wp) &&
                            !string.Equals(wp, req.OriginCity, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(wp, req.DestinationCity, StringComparison.OrdinalIgnoreCase) &&
                            !_waypoints.Any(x => string.Equals(x, wp, StringComparison.OrdinalIgnoreCase)))
                        {
                            _waypoints.Add(wp);
                        }
                    }
                }
                RenderWaypointChips();

                if (req.CargoValueSilver > 0)
                {
                    _txtCargoValue.Text = req.CargoValueSilver.ToString("N0", FormatHelpers.PtBr);
                }

                _linkedSourceModuleId = req.SourceModuleId;
                _lblLinkedTitle.Text = !string.IsNullOrEmpty(req.SourceTitle)
                    ? "🔗 " + req.SourceTitle
                    : "🔗 Rota Vinculada do Planejador de Marketflip";

                if (req.CargoValueSilver > 0 || req.ExpectedProfitSilver > 0)
                {
                    _lblLinkedSub.Text = string.Format(FormatHelpers.PtBr,
                        "Carga: {0:N0} prata ({1} itens / {2} unid.)  •  Lucro Est.: +{3:N0} prata",
                        req.CargoValueSilver, req.DistinctItems, req.CargoUnits, req.ExpectedProfitSilver);
                }
                else
                {
                    _lblLinkedSub.Text = "Trajeto importado automaticamente para inspeção tática.";
                }
                _linkedBannerCard.Visibility = Visibility.Visible;
            }
            finally
            {
                _suppressAutoCompute = false;
            }

            RecalculateRoute();
            if (_mapControl != null) _mapControl.FitMapToViewport();
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Background = UiTheme.BgDarkBrush };
            _sidebarCol = new ColumnDefinition { Width = new GridLength(332) };
            root.ColumnDefinitions.Add(_sidebarCol);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _sidebarBorder = BuildLeftSidebar();
            Grid.SetColumn(_sidebarBorder, 0);
            root.Children.Add(_sidebarBorder);

            Grid rightWorkspace = BuildRightWorkspace();
            Grid.SetColumn(rightWorkspace, 1);
            root.Children.Add(rightWorkspace);

            Content = root;
        }

        private Border BuildLeftSidebar()
        {
            Border sidebar = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 1, 0)
            };

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(12, 12, 12, 12)
            };
            StackPanel form = new StackPanel();

            // 0. Linked Caerleon Advisor Banner (Hidden until linked)
            _linkedBannerCard = new Border
            {
                Background = UiTheme.BrushHex("#261E10"),
                BorderBrush = UiTheme.GoldBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 9, 11, 9),
                Margin = new Thickness(0, 0, 0, 9),
                Visibility = Visibility.Collapsed
            };
            StackPanel linkStack = new StackPanel();
            _lblLinkedTitle = new TextBlock
            {
                Text = "🔗 Rota Vinculada do Caerleon Advisor",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                TextWrapping = TextWrapping.Wrap
            };
            _lblLinkedSub = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = UiTheme.TextMainBrush,
                Margin = new Thickness(0, 3, 0, 7),
                TextWrapping = TextWrapping.Wrap
            };
            DockPanel linkActions = new DockPanel();
            Button btnBackAdvisor = new Button
            {
                Content = "← Voltar ao Marketflip",
                Style = (Style)Resources["MiniButton"],
                Padding = new Thickness(8, 3, 8, 3)
            };
            btnBackAdvisor.Click += (s, e) =>
            {
                string targetMod = string.IsNullOrEmpty(_linkedSourceModuleId) ? "caerleon-advisor" : _linkedSourceModuleId;
                _services.NavigateToModule(targetMod);
            };
            Button btnDismissLink = new Button
            {
                Content = "✕",
                Style = (Style)Resources["MiniButton"],
                HorizontalAlignment = HorizontalAlignment.Right,
                ToolTip = "Ocultar aviso de vínculo"
            };
            btnDismissLink.Click += (s, e) => _linkedBannerCard.Visibility = Visibility.Collapsed;
            linkActions.Children.Add(btnBackAdvisor);
            linkActions.Children.Add(btnDismissLink);

            linkStack.Children.Add(_lblLinkedTitle);
            linkStack.Children.Add(_lblLinkedSub);
            linkStack.Children.Add(linkActions);
            _linkedBannerCard.Child = linkStack;
            form.Children.Add(_linkedBannerCard);

            // 1. Origin, Waypoints & Destination Card
            Border routeCard = CreateSectionCard();
            StackPanel routeStack = new StackPanel();

            List<RoyalZoneNode> allZones = _graph.GetAllZonesSorted();
            RouteComboItem[] zoneOptions = new RouteComboItem[allZones.Count];
            for (int i = 0; i < allZones.Count; i++)
            {
                RoyalZoneNode z = allZones[i];
                string prefix = z.IsMajorDestination ? "★ " : "";
                zoneOptions[i] = new RouteComboItem
                {
                    Value = z.Id,
                    Label = string.Format("{0}{1} ({2})", prefix, z.Name, z.TierLabel)
                };
            }

            DockPanel origRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            origRow.Children.Add(CreateLabel("Ponto de Partida (Origem)", 0));
            Button btnSwap = new Button
            {
                Content = "⇅ Inverter",
                Style = (Style)Resources["MiniButton"],
                HorizontalAlignment = HorizontalAlignment.Right
            };
            btnSwap.Click += (s, e) => SwapOriginAndDestination();
            origRow.Children.Add(btnSwap);
            routeStack.Children.Add(origRow);

            _cmbOrigin = CreateCombo(zoneOptions, 0);
            SelectComboVal(_cmbOrigin, "Martlock");
            _cmbOrigin.SelectionChanged += (s, e) => { if (!_suppressAutoCompute) RecalculateRoute(); };
            routeStack.Children.Add(_cmbOrigin);

            // Waypoints (Multi-City stops)
            DockPanel wpHead = new DockPanel { Margin = new Thickness(0, 8, 0, 4) };
            wpHead.Children.Add(CreateMutedLabel("Paradas Intermediárias (Multi-Cidades):"));
            Button btnClearWp = new Button
            {
                Content = "Limpar",
                Style = (Style)Resources["MiniButton"],
                HorizontalAlignment = HorizontalAlignment.Right
            };
            btnClearWp.Click += (s, e) =>
            {
                _waypoints.Clear();
                RenderWaypointChips();
                RecalculateRoute();
            };
            wpHead.Children.Add(btnClearWp);
            routeStack.Children.Add(wpHead);

            _waypointsChipPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 5) };
            routeStack.Children.Add(_waypointsChipPanel);

            Grid addWpGrid = new Grid();
            addWpGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addWpGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            List<RoyalZoneNode> majorCities = _graph.GetSelectableCitiesAndHubs();
            List<RouteComboItem> wpChoices = new List<RouteComboItem>();
            for (int i = 0; i < majorCities.Count; i++)
            {
                wpChoices.Add(new RouteComboItem { Value = majorCities[i].Id, Label = "+ Parada: " + majorCities[i].Name });
            }
            _cmbAddWaypoint = CreateCombo(wpChoices.ToArray(), 0);
            Grid.SetColumn(_cmbAddWaypoint, 0);
            addWpGrid.Children.Add(_cmbAddWaypoint);

            Button btnAddWp = new Button
            {
                Content = "Adicionar",
                Style = (Style)Resources["SecondaryButton"],
                Margin = new Thickness(6, 0, 0, 0),
                Padding = new Thickness(10, 5, 10, 5)
            };
            btnAddWp.Click += (s, e) =>
            {
                string chosen = GetComboVal(_cmbAddWaypoint, "");
                AddWaypoint(chosen);
            };
            Grid.SetColumn(btnAddWp, 1);
            addWpGrid.Children.Add(btnAddWp);
            routeStack.Children.Add(addWpGrid);

            routeStack.Children.Add(CreateLabel("Cidade / Zona de Destino", 9));
            _cmbDest = CreateCombo(zoneOptions, 0);
            SelectComboVal(_cmbDest, "Caerleon");
            _cmbDest.SelectionChanged += (s, e) => { if (!_suppressAutoCompute) RecalculateRoute(); };
            routeStack.Children.Add(_cmbDest);

            routeStack.Children.Add(CreateLabel("Modo / Estratégia de Trajeto", 9));
            _cmbStrategy = CreateCombo(new RouteComboItem[]
            {
                new RouteComboItem { Value = "shortest", Label = "Mais Curta (Menor Nº de Mapas — Padrão)" },
                new RouteComboItem { Value = "safe_only", Label = "100% Segura (Só Zonas Azuis e Amarelas)" },
                new RouteComboItem { Value = "min_red", Label = "Menor Exposição Vermelha (Contorno + Underway)" },
                new RouteComboItem { Value = "safest_surface", Label = "Superfície Mais Curta (Sem Túneis)" }
            }, 0);
            _cmbStrategy.SelectionChanged += (s, e) => { if (!_suppressAutoCompute) RecalculateRoute(); };
            routeStack.Children.Add(_cmbStrategy);

            routeCard.Child = routeStack;
            form.Children.Add(routeCard);

            // 2. Quick Classic Route Presets
            Border presetsCard = CreateSectionCard();
            StackPanel presetsStack = new StackPanel();
            presetsStack.Children.Add(CreateLabel("Atalhos de Rotas Clássicas", 0));

            WrapPanel presetWrap = new WrapPanel();
            AddPresetBtn(presetWrap, "Martlock → Caerleon", "Martlock", null, "Caerleon", "shortest");
            AddPresetBtn(presetWrap, "Bridgewatch → Caerleon", "Bridgewatch", null, "Caerleon", "shortest");
            AddPresetBtn(presetWrap, "Fort Sterling → Caerleon", "Fort Sterling", null, "Caerleon", "shortest");
            AddPresetBtn(presetWrap, "Lymhurst → Caerleon", "Lymhurst", null, "Caerleon", "shortest");
            AddPresetBtn(presetWrap, "Thetford → Caerleon", "Thetford", null, "Caerleon", "shortest");
            AddPresetBtn(presetWrap, "Giro 5 Cidades Reais (Seguro)", "Thetford",
                new string[] { "Martlock", "Bridgewatch", "Lymhurst" }, "Fort Sterling", "safe_only");

            presetsStack.Children.Add(presetWrap);
            presetsCard.Child = presetsStack;
            form.Children.Add(presetsCard);

            // 3. Cargo Value & Mount Advisor Card
            Border cargoCard = CreateSectionCard();
            StackPanel cargoStack = new StackPanel();
            cargoStack.Children.Add(CreateLabel("Valor da Carga Transportada (Prata)", 0));
            _txtCargoValue = new TextBox
            {
                Text = "1.500.000",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _txtCargoValue.LostFocus += (s, e) =>
            {
                FormatCargoTextBox();
                RecalculateRoute();
            };
            _txtCargoValue.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    FormatCargoTextBox();
                    RecalculateRoute();
                }
            };
            cargoStack.Children.Add(_txtCargoValue);

            _mountRiskBadge = new Border
            {
                Background = UiTheme.WarnBadgeBg,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 8, 0, 6),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            _lblMountRiskBadge = new TextBlock
            {
                Text = "ANÁLISE DE CARGA",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _mountRiskBadge.Child = _lblMountRiskBadge;
            cargoStack.Children.Add(_mountRiskBadge);

            _lblMountMain = new TextBlock
            {
                Text = "Montaria: —",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            };
            _lblMountAlt = new TextBlock
            {
                Text = "Alternativa: —",
                FontSize = 11,
                Foreground = UiTheme.GreenBrush,
                Margin = new Thickness(0, 2, 0, 4),
                TextWrapping = TextWrapping.Wrap
            };
            _lblMountTip = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap
            };
            cargoStack.Children.Add(_lblMountMain);
            cargoStack.Children.Add(_lblMountAlt);
            cargoStack.Children.Add(_lblMountTip);

            cargoCard.Child = cargoStack;
            form.Children.Add(cargoCard);

            scroll.Content = form;
            Grid.SetRow(scroll, 0);
            grid.Children.Add(scroll);

            // Bottom Sticky Action Bar
            Border bottomBar = new Border
            {
                Padding = new Thickness(12, 10, 12, 12),
                Background = UiTheme.BrushHex("#0E131C"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            StackPanel btnStack = new StackPanel();
            Button btnCalc = new Button
            {
                Content = "Recalcular & Centralizar Mapa",
                Style = (Style)Resources["PrimaryButton"],
                Margin = new Thickness(0, 0, 0, 6)
            };
            btnCalc.Click += (s, e) =>
            {
                FormatCargoTextBox();
                RecalculateRoute();
                if (_mapControl != null) _mapControl.FitMapToViewport();
            };

            Button btnCopyRoute = new Button
            {
                Content = "Copiar Roteiro Zona a Zona",
                Style = (Style)Resources["SecondaryButton"]
            };
            btnCopyRoute.Click += (s, e) => CopyRouteToClipboard();

            btnStack.Children.Add(btnCalc);
            btnStack.Children.Add(btnCopyRoute);
            bottomBar.Child = btnStack;
            Grid.SetRow(bottomBar, 1);
            grid.Children.Add(bottomBar);

            sidebar.Child = grid;
            RenderWaypointChips();
            return sidebar;
        }

        private Grid BuildRightWorkspace()
        {
            Grid right = new Grid { Margin = new Thickness(16, 10, 16, 14) };
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top bar
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Warning banner
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 4 KPIs
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Map + Step-by-Step

            // Row 0: Toggle + Summary + Zone Search
            Grid topBar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });

            _btnToggleSidebar = new Button
            {
                Content = "◀ Ocultar Painel",
                Style = (Style)Resources["MiniButton"],
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _btnToggleSidebar.Click += (s, e) => ToggleSidebar();
            Grid.SetColumn(_btnToggleSidebar, 0);
            topBar.Children.Add(_btnToggleSidebar);

            _lblTopSummary = new TextBlock
            {
                Text = "Planejador Tático do Continente Real • Clique nas zonas do mapa para definir Origem e Destino.",
                FontSize = 11.5,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(_lblTopSummary, 1);
            topBar.Children.Add(_lblTopSummary);

            Border searchBox = UiControls.CreateSearchBox("Buscar zona no mapa (Ctrl+F)...", out _txtZoneSearch);
            _txtZoneSearch.TextChanged += (s, e) => UpdateZoneSearchDropdown();
            Grid.SetColumn(searchBox, 2);
            topBar.Children.Add(searchBox);

            Grid.SetRow(topBar, 0);
            right.Children.Add(topBar);

            // Row 1: Warning Banner (Collapsed unless safe_only fallback or high chokepoint)
            _warningBanner = new Border
            {
                Background = UiTheme.BmBadgeBg,
                BorderBrush = UiTheme.RedBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed
            };
            _lblWarningBanner = new TextBlock
            {
                Text = "",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.BmBadgeFg,
                TextWrapping = TextWrapping.Wrap
            };
            _warningBanner.Child = _lblWarningBanner;
            Grid.SetRow(_warningBanner, 1);
            right.Children.Add(_warningBanner);

            // Row 2: 4 KPI Cards
            Grid kpiGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int c = 0; c < 4; c++)
            {
                kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 3) kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }

            Border k1 = UiControls.CreateKpiCard("ROTA ATIVA", out _kpiRouteMain, out _kpiRouteSub, UiTheme.GoldBrush, false);
            Border k2 = UiControls.CreateKpiCard("EXPOSIÇÃO A ZONAS LETAIS", out _kpiRiskMain, out _kpiRiskSub, UiTheme.RedBrush, false);
            Border k3 = UiControls.CreateKpiCard("TEMPO ESTIMADO", out _kpiTimeMain, out _kpiTimeSub, Brushes.White, false);
            Border k4 = UiControls.CreateKpiCard("MONTARIA SUGERIDA", out _kpiMountMain, out _kpiMountSub, UiTheme.GreenBrush, true);

            Grid.SetColumn(k1, 0); kpiGrid.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpiGrid.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpiGrid.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpiGrid.Children.Add(k4);
            Grid.SetRow(kpiGrid, 2);
            right.Children.Add(kpiGrid);

            // Row 3: Interactive Map + Step-by-Step Itinerary Side Panel + Floating Search Results
            Grid mainSplit = new Grid();
            mainSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mainSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            mainSplit.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(292) });

            _mapControl = new InteractiveMapControl(_graph, _services);
            _mapControl.NodeLeftClicked += OnMapNodeLeftClicked;
            _mapControl.NodeRightClicked += OnMapNodeRightClicked;
            Grid.SetColumn(_mapControl, 0);
            mainSplit.Children.Add(_mapControl);

            Border stepsPanel = BuildStepsItineraryPanel();
            Grid.SetColumn(stepsPanel, 2);
            mainSplit.Children.Add(stepsPanel);

            // Floating quick-search results card anchored top-right
            _zoneSearchPopupCard = new Border
            {
                Background = UiTheme.BrushHex("#F2101724"),
                BorderBrush = UiTheme.GoldBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8),
                Width = 280,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed
            };
            _zoneSearchResultsPanel = new StackPanel();
            _zoneSearchPopupCard.Child = _zoneSearchResultsPanel;
            Grid.SetColumnSpan(_zoneSearchPopupCard, 3);
            mainSplit.Children.Add(_zoneSearchPopupCard);

            Grid.SetRow(mainSplit, 3);
            right.Children.Add(mainSplit);

            return right;
        }

        private Border BuildStepsItineraryPanel()
        {
            Border panel = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8)
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border hdr = new Border
            {
                Background = UiTheme.BrushHex("#0E131D"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
                CornerRadius = new CornerRadius(8, 8, 0, 0),
                Padding = new Thickness(12, 9, 12, 9)
            };
            DockPanel hdrDock = new DockPanel();
            Button btnCopyMini = new Button
            {
                Content = "Copiar",
                Style = (Style)Resources["MiniButton"],
                HorizontalAlignment = HorizontalAlignment.Right
            };
            btnCopyMini.Click += (s, e) => CopyRouteToClipboard();
            DockPanel.SetDock(btnCopyMini, Dock.Right);
            hdrDock.Children.Add(btnCopyMini);

            hdrDock.Children.Add(new TextBlock
            {
                Text = "Passo a Passo (Zona a Zona)",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            });
            hdr.Child = hdrDock;
            Grid.SetRow(hdr, 0);
            g.Children.Add(hdr);

            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(10, 8, 10, 10)
            };
            _stepsStack = new StackPanel();
            sv.Content = _stepsStack;
            Grid.SetRow(sv, 1);
            g.Children.Add(sv);

            panel.Child = g;
            return panel;
        }

        private void OnMapNodeLeftClicked(RoyalZoneNode node, bool ctrlPressed)
        {
            if (node == null) return;
            if (ctrlPressed)
            {
                AddWaypoint(node.Id);
                _services.ShowToast("Parada adicionada: " + node.Name);
            }
            else
            {
                _suppressAutoCompute = true;
                SelectComboVal(_cmbOrigin, node.Id);
                _suppressAutoCompute = false;
                RecalculateRoute();
                _services.ShowToast("Origem definida: " + node.Name);
            }
        }

        private void OnMapNodeRightClicked(RoyalZoneNode node)
        {
            if (node == null) return;
            _suppressAutoCompute = true;
            SelectComboVal(_cmbDest, node.Id);
            _suppressAutoCompute = false;
            RecalculateRoute();
            _services.ShowToast("Destino definido: " + node.Name);
        }

        private void AddWaypoint(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return;
            string orig = GetComboVal(_cmbOrigin, "");
            string dest = GetComboVal(_cmbDest, "");
            if (string.Equals(zoneId, orig, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(zoneId, dest, StringComparison.OrdinalIgnoreCase))
            {
                _services.ShowToast("Esta zona já é a Origem ou o Destino.");
                return;
            }
            if (_waypoints.Any(w => string.Equals(w, zoneId, StringComparison.OrdinalIgnoreCase)))
                return;

            _waypoints.Add(zoneId);
            RenderWaypointChips();
            RecalculateRoute();
        }

        private void RenderWaypointChips()
        {
            if (_waypointsChipPanel == null) return;
            _waypointsChipPanel.Children.Clear();

            if (_waypoints.Count == 0)
            {
                _waypointsChipPanel.Children.Add(new TextBlock
                {
                    Text = "Nenhuma parada extra (viagem direta). Dica: use Ctrl+Clique no mapa.",
                    FontSize = 10.5,
                    Foreground = UiTheme.TextMutedBrush,
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            for (int i = 0; i < _waypoints.Count; i++)
            {
                string wpId = _waypoints[i];
                RoyalZoneNode node = _graph.GetNode(wpId);
                string label = node != null ? node.Name : wpId;

                Border chip = new Border
                {
                    Background = UiTheme.CaerBadgeBg,
                    BorderBrush = UiTheme.GoldDarkBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(7, 2, 5, 2),
                    Margin = new Thickness(0, 0, 5, 4)
                };
                StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new TextBlock
                {
                    Text = label,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiTheme.GoldBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                });
                Button btnRem = new Button
                {
                    Content = "✕",
                    FontSize = 9.5,
                    Background = Brushes.Transparent,
                    Foreground = UiTheme.TextMainBrush,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Padding = new Thickness(2, 0, 2, 0)
                };
                string captured = wpId;
                btnRem.Click += (s, e) =>
                {
                    _waypoints.RemoveAll(x => string.Equals(x, captured, StringComparison.OrdinalIgnoreCase));
                    RenderWaypointChips();
                    RecalculateRoute();
                };
                row.Children.Add(btnRem);
                chip.Child = row;
                _waypointsChipPanel.Children.Add(chip);
            }
        }

        private void SwapOriginAndDestination()
        {
            string orig = GetComboVal(_cmbOrigin, "Martlock");
            string dest = GetComboVal(_cmbDest, "Caerleon");
            _suppressAutoCompute = true;
            SelectComboVal(_cmbOrigin, dest);
            SelectComboVal(_cmbDest, orig);
            _waypoints.Reverse();
            RenderWaypointChips();
            _suppressAutoCompute = false;
            RecalculateRoute();
        }

        private void AddPresetBtn(WrapPanel parent, string label, string origin, string[] stops, string dest, string strategy)
        {
            Button b = new Button
            {
                Content = label,
                Style = (Style)Resources["MiniButton"],
                Margin = new Thickness(0, 0, 4, 4),
                Padding = new Thickness(7, 3, 7, 3)
            };
            b.Click += (s, e) =>
            {
                _suppressAutoCompute = true;
                SelectComboVal(_cmbOrigin, origin);
                SelectComboVal(_cmbDest, dest);
                SelectComboVal(_cmbStrategy, strategy);
                _waypoints.Clear();
                if (stops != null) _waypoints.AddRange(stops);
                RenderWaypointChips();
                _suppressAutoCompute = false;
                RecalculateRoute();
            };
            parent.Children.Add(b);
        }

        private void RecalculateRoute()
        {
            string orig = GetComboVal(_cmbOrigin, "Martlock");
            string dest = GetComboVal(_cmbDest, "Caerleon");
            string strat = GetComboVal(_cmbStrategy, "shortest");
            long cargo = FormatHelpers.ParseLongDigits(_txtCargoValue.Text, 1500000L);

            _currentResult = _graph.ComputeRoute(orig, _waypoints, dest, strat, cargo);
            SaveState();
            RenderComputedResult(_currentResult, cargo);
        }

        private void RenderComputedResult(ComputedRouteResult res, long cargo)
        {
            if (res == null || !res.Found)
            {
                _lblTopSummary.Text = res != null ? res.WarningMessage : "Rota indisponível.";
                return;
            }

            _lblTopSummary.Text = res.OptimizationNote;

            if (res.UsedSafeFallbackWarning)
            {
                _lblWarningBanner.Text = res.WarningMessage;
                _warningBanner.Visibility = Visibility.Visible;
            }
            else if (res.HighChokepointsCount > 0)
            {
                _lblWarningBanner.Text = "Atenção: este é o caminho mais curto direto, passando por portão externo de Caerleon. " +
                    "Se preferir dar uma volta maior para reduzir Zonas Vermelhas, alterne o modo para 'Menor Exposição Vermelha'.";
                _warningBanner.Visibility = Visibility.Visible;
            }
            else
            {
                _warningBanner.Visibility = Visibility.Collapsed;
            }

            // KPIs
            _kpiRouteMain.Text = res.RouteTitle;
            _kpiRouteSub.Text = string.Format("{0} saltos de mapa ({1} zonas no trajeto)", res.TotalJumps, res.Nodes.Count);

            if (res.RedZonesCount == 0)
            {
                _kpiRiskMain.Text = "0 Zonas Letais";
                _kpiRiskMain.Foreground = UiTheme.GreenBrush;
                _kpiRiskSub.Text = string.Format("{0} Azuis • {1} Amarelas (100% Seguro)", res.SafeZonesCount, res.YellowZonesCount);
            }
            else
            {
                _kpiRiskMain.Text = string.Format("{0} Zonas Vermelhas", res.RedZonesCount);
                _kpiRiskMain.Foreground = UiTheme.RedBrush;
                string uwPart = res.UnderwayCount > 0 ? string.Format(" (inclui {0} Subterrâneo)", res.UnderwayCount) : " (Superfície)";
                _kpiRiskSub.Text = string.Format("{0} Seguras antes da fronteira{1}", res.SafeZonesCount + res.YellowZonesCount, uwPart);
            }

            int mins = res.EstimatedSeconds / 60;
            int secs = res.EstimatedSeconds % 60;
            _kpiTimeMain.Text = mins > 0 ? string.Format("~{0}m {1:00}s", mins, secs) : string.Format("~{0}s", secs);
            _kpiTimeSub.Text = "Estimativa a galope contínuo";

            MountAdvice m = res.MountRecommendation;
            if (m != null)
            {
                _kpiMountMain.Text = m.RecommendedMount;
                _kpiMountSub.Text = string.Format(FormatHelpers.PtBr, "Carga avaliada: {0:N0} prata", cargo);

                _lblMountRiskBadge.Text = m.RiskBadgeText;
                _mountRiskBadge.Background = m.RiskLevelKey == "safe" ? UiTheme.HighBadgeBg :
                    (m.RiskLevelKey == "extreme" ? UiTheme.BmBadgeBg : UiTheme.WarnBadgeBg);
                _lblMountRiskBadge.Foreground = m.RiskLevelKey == "safe" ? UiTheme.GreenBrush :
                    (m.RiskLevelKey == "extreme" ? UiTheme.BmBadgeFg : UiTheme.GoldBrush);

                _lblMountMain.Text = "Recomendada: " + m.RecommendedMount;
                _lblMountAlt.Text = "Alternativa: " + m.AlternativeMount;
                _lblMountTip.Text = m.EscapeGearTip;
            }

            // Map Overlay
            if (_mapControl != null)
            {
                _mapControl.RenderRoute(res);
            }

            // Step-by-Step Cards
            _stepsStack.Children.Clear();
            for (int i = 0; i < res.Steps.Count; i++)
            {
                RouteStepInfo step = res.Steps[i];
                _stepsStack.Children.Add(BuildStepCard(step, i == res.Steps.Count - 1));
            }
        }

        private UIElement BuildStepCard(RouteStepInfo step, bool isLast)
        {
            RoyalZoneNode z = step.Zone;
            Brush secColor = GetStepBadgeBrush(z.Security);

            Border card = new Border
            {
                Background = step.IsStopoverCity ? UiTheme.BrushHex("#1A2232") : UiTheme.BgCardBrush,
                BorderBrush = z.IsLethal ? UiTheme.BrushHex("#58EF4444") : (step.IsStopoverCity ? UiTheme.GoldDarkBrush : UiTheme.BorderBrush),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 7, 9, 7),
                Margin = new Thickness(0, 0, 0, isLast ? 0 : 6)
            };

            StackPanel sp = new StackPanel();
            DockPanel row1 = new DockPanel();

            Border secPill = new Border
            {
                Background = UiTheme.BrushHex("#121824"),
                BorderBrush = secColor,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            secPill.Child = new TextBlock
            {
                Text = z.TierLabel,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = secColor
            };
            DockPanel.SetDock(secPill, Dock.Right);
            row1.Children.Add(secPill);

            row1.Children.Add(new TextBlock
            {
                Text = string.Format("{0}. {1}", step.StepNumber, z.Name),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = step.IsStopoverCity ? UiTheme.GoldBrush : Brushes.White,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            sp.Children.Add(row1);

            string modePrefix = step.EnteredViaUnderway ? "🚇 Via Túnel Subterrâneo • " :
                (step.EnteredViaMists ? "🌫 Via Portal das Brumas • " : "");
            sp.Children.Add(new TextBlock
            {
                Text = modePrefix + z.SecurityLabel,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = secColor,
                Margin = new Thickness(0, 2, 0, 2)
            });

            sp.Children.Add(new TextBlock
            {
                Text = step.ActionHint,
                FontSize = 10.5,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap
            });

            card.Child = sp;
            return card;
        }

        private static Brush GetStepBadgeBrush(ZoneSecurity sec)
        {
            switch (sec)
            {
                case ZoneSecurity.City: return UiTheme.GoldBrush;
                case ZoneSecurity.Blue: return UiTheme.BlueBrush;
                case ZoneSecurity.Yellow: return UiTheme.WarnBrush;
                case ZoneSecurity.Red: return UiTheme.RedBrush;
                case ZoneSecurity.Underway: return UiTheme.BrushHex("#C084FC");
                case ZoneSecurity.Mists: return UiTheme.BrushHex("#A78BFA");
                default: return UiTheme.TextMutedBrush;
            }
        }

        private void UpdateZoneSearchDropdown()
        {
            string q = (_txtZoneSearch.Text ?? "").Trim().ToLowerInvariant();
            _zoneSearchResultsPanel.Children.Clear();
            if (string.IsNullOrEmpty(q))
            {
                _zoneSearchPopupCard.Visibility = Visibility.Collapsed;
                return;
            }

            List<RoyalZoneNode> matches = _graph.AllNodes
                .Where(n => n.Name.ToLowerInvariant().Contains(q) || n.Biome.ToLowerInvariant().Contains(q))
                .Take(7)
                .ToList();

            if (matches.Count == 0)
            {
                _zoneSearchPopupCard.Visibility = Visibility.Collapsed;
                return;
            }

            for (int i = 0; i < matches.Count; i++)
            {
                RoyalZoneNode z = matches[i];
                DockPanel itemRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };

                StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal };
                Button bOrig = new Button { Content = "Origem", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 3, 0) };
                Button bDest = new Button { Content = "Destino", Style = (Style)Resources["MiniButton"] };
                RoyalZoneNode cap = z;
                bOrig.Click += (s, e) =>
                {
                    _txtZoneSearch.Text = "";
                    OnMapNodeLeftClicked(cap, false);
                };
                bDest.Click += (s, e) =>
                {
                    _txtZoneSearch.Text = "";
                    OnMapNodeRightClicked(cap);
                };
                btns.Children.Add(bOrig);
                btns.Children.Add(bDest);
                DockPanel.SetDock(btns, Dock.Right);
                itemRow.Children.Add(btns);

                itemRow.Children.Add(new TextBlock
                {
                    Text = string.Format("{0} ({1})", z.Name, z.TierLabel),
                    FontSize = 11.5,
                    Foreground = Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                _zoneSearchResultsPanel.Children.Add(itemRow);
            }

            _zoneSearchPopupCard.Visibility = Visibility.Visible;
        }

        private void CopyRouteToClipboard()
        {
            if (_currentResult == null || !_currentResult.Found)
            {
                _services.ShowToast("Nenhuma rota ativa para copiar.");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendFormat("=== AO Toolbox | Rota: {0} ({1} saltos | {2} Zonas Vermelhas) ===",
                _currentResult.RouteTitle, _currentResult.TotalJumps, _currentResult.RedZonesCount);
            sb.AppendLine();
            for (int i = 0; i < _currentResult.Steps.Count; i++)
            {
                RouteStepInfo st = _currentResult.Steps[i];
                sb.AppendFormat("{0}. {1} [{2} - {3}] -> {4}",
                    st.StepNumber, st.Zone.Name, st.Zone.TierLabel, st.Zone.SecurityLabel, st.ActionHint);
                sb.AppendLine();
            }
            if (_currentResult.MountRecommendation != null)
            {
                sb.AppendLine("Montaria Sugerida: " + _currentResult.MountRecommendation.RecommendedMount);
            }

            FormatHelpers.SafeSetClipboard(sb.ToString());
            _services.ShowToast("Roteiro zona a zona copiado para a área de transferência!");
        }

        private void ToggleSidebar()
        {
            _sidebarVisible = !_sidebarVisible;
            _sidebarBorder.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
            _sidebarCol.Width = _sidebarVisible ? new GridLength(332) : new GridLength(0);
            _btnToggleSidebar.Content = _sidebarVisible ? "◀ Ocultar Painel" : "▶ Mostrar Painel";
        }

        private void LoadSavedState()
        {
            RoutePlannerSavedState st = _services.Settings.Load<RoutePlannerSavedState>(_moduleId);
            if (st == null) return;

            _suppressAutoCompute = true;
            try
            {
                SelectComboVal(_cmbOrigin, st.Origin);
                SelectComboVal(_cmbDest, st.Destination);
                string loadedStrat = (string.IsNullOrEmpty(st.Strategy) || string.Equals(st.Strategy, "underway", StringComparison.OrdinalIgnoreCase))
                    ? "shortest"
                    : st.Strategy;
                SelectComboVal(_cmbStrategy, loadedStrat);
                if (st.CargoSilver > 0)
                {
                    _txtCargoValue.Text = st.CargoSilver.ToString("N0", FormatHelpers.PtBr);
                }
                _waypoints.Clear();
                if (st.Waypoints != null)
                {
                    for (int i = 0; i < st.Waypoints.Length; i++)
                    {
                        if (!string.IsNullOrEmpty(st.Waypoints[i])) _waypoints.Add(st.Waypoints[i]);
                    }
                }
                RenderWaypointChips();
            }
            finally
            {
                _suppressAutoCompute = false;
            }
        }

        private void FormatCargoTextBox()
        {
            long val = FormatHelpers.ParseLongDigits(_txtCargoValue.Text, 0L);
            _txtCargoValue.Text = val.ToString("N0", FormatHelpers.PtBr);
        }

        private static Border CreateSectionCard()
        {
            return new Border
            {
                Background = UiTheme.BgCardBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 10, 11, 10),
                Margin = new Thickness(0, 0, 0, 9)
            };
        }

        private static TextBlock CreateLabel(string text, double topMargin)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush,
                Margin = new Thickness(0, topMargin, 0, 5)
            };
        }

        private static TextBlock CreateMutedLabel(string text)
        {
            return new TextBlock { Text = text, FontSize = 11, Foreground = UiTheme.TextMutedBrush };
        }

        private static ComboBox CreateCombo(RouteComboItem[] items, int defaultIdx)
        {
            ComboBox cb = new ComboBox();
            for (int i = 0; i < items.Length; i++) cb.Items.Add(items[i]);
            if (items.Length > 0 && defaultIdx < items.Length) cb.SelectedIndex = defaultIdx;
            return cb;
        }

        private static string GetComboVal(ComboBox cb, string fallback)
        {
            if (cb == null) return fallback;
            RouteComboItem it = cb.SelectedItem as RouteComboItem;
            return it != null ? it.Value : fallback;
        }

        private void SelectComboVal(ComboBox cb, string val)
        {
            if (cb == null || string.IsNullOrEmpty(val)) return;
            RoyalZoneNode resolved = _graph != null ? _graph.GetNode(val) : null;
            string resolvedId = resolved != null ? resolved.Id : val;

            for (int i = 0; i < cb.Items.Count; i++)
            {
                RouteComboItem it = cb.Items[i] as RouteComboItem;
                if (it != null &&
                    (string.Equals(it.Value, val, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(it.Value, resolvedId, StringComparison.OrdinalIgnoreCase)))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
