using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using AOToolbox.Core;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class ComboOption
    {
        public string Value { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public class CaerleonAdvisorView : UserControl
    {
        private static readonly string[] RoyalFiveCities = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford"
        };

        private static readonly string[] AllOriginLocations = new string[]
        {
            "Martlock", "Bridgewatch", "Fort Sterling", "Lymhurst", "Thetford", "Caerleon", "Brecilien"
        };

        private static readonly string[][] AllDestOptions = new string[][]
        {
            new string[] { "Black Market", "Mercado Negro (NPC)" },
            new string[] { "Caerleon", "Caerleon (Jogadores)" },
            new string[] { "Martlock", "Martlock" },
            new string[] { "Bridgewatch", "Bridgewatch" },
            new string[] { "Fort Sterling", "Fort Sterling" },
            new string[] { "Lymhurst", "Lymhurst" },
            new string[] { "Thetford", "Thetford" },
            new string[] { "Brecilien", "Brecilien" }
        };

        private readonly AppServices _services;
        private readonly MarketAnalyzer _analyzer;
        private readonly string _moduleId;

        private ColumnDefinition _sidebarCol;
        private Border _sidebarBorder;
        private Button _btnToggleSidebar;

        private TextBox _txtBudget;
        private CheckBox _chkPremium;
        private TextBlock _lblTaxHint;
        private CheckBox _chkOnlyAffordable;

        private ComboBox _cmbOriginPreset;
        private ComboBox _cmbDestPreset;
        private ComboBox _cmbRouteMode;
        private ComboBox _cmbBuyMode;
        private ComboBox _cmbSellMode;
        private CheckBox _chkAllowSameCity;

        private ComboBox _cmbMaxAge;
        private ComboBox _cmbMaxShare;
        private TextBox _txtMinRoi;
        private TextBox _txtMinProfit;

        private readonly Dictionary<string, CheckBox> _originChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CheckBox> _destChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CheckBox> _catChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, CheckBox> _tierChecks = new Dictionary<int, CheckBox>();
        private readonly Dictionary<int, CheckBox> _enchChecks = new Dictionary<int, CheckBox>();
        private readonly Dictionary<int, CheckBox> _qualChecks = new Dictionary<int, CheckBox>();

        private Button _btnAnalyze;
        private Button _btnForceRefresh;

        private ProgressBar _progressBar;
        private TextBlock _lblScanMeta;
        private TextBlock _lblCityStripHeading;

        private TextBlock _kpiInvested;
        private TextBlock _kpiRemaining;
        private TextBlock _kpiRevenue;
        private TextBlock _kpiProfit;
        private TextBlock _kpiRoi;
        private TextBlock _kpiRoute;
        private TextBlock _kpiRouteSub;

        private WrapPanel _cityCardsPanel;

        private TabControl _tabs;
        private TabItem _tabPlan;
        private TabItem _tabAll;
        private TextBlock _lblPlanIntro;
        private TextBlock _lblBoughtProgress;
        private DataGrid _planGrid;
        private TextBlock _lblPlanEmpty;

        private TextBox _txtSearch;
        private ComboBox _cmbQuickFilter;
        private DataGrid _allGrid;

        private AnalyzeResponse _lastResponse;
        private CityPlanSummary _activeCityPlan;
        private readonly ObservableCollection<PlanRowViewModel> _planRows = new ObservableCollection<PlanRowViewModel>();
        private readonly ObservableCollection<OpportunityRowViewModel> _allRows = new ObservableCollection<OpportunityRowViewModel>();
        private bool _isScanning;
        private bool _hasAutoLoaded;
        private bool _sidebarVisible = true;
        private bool _suppressPresetSync;

        public CaerleonAdvisorView(AppServices services, MarketAnalyzer analyzer, string moduleId)
        {
            _services = services;
            _analyzer = analyzer;
            _moduleId = moduleId;

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());
            BuildLayout();
            ApplySettingsToControls(_services.Settings.Load<AnalyzeRequest>(_moduleId));

            Loaded += async (s, e) =>
            {
                if (!_hasAutoLoaded)
                {
                    _hasAutoLoaded = true;
                    await RunAnalysisAsync(false);
                }
            };
        }

        public void TriggerScan(bool forceLive)
        {
            var unused = RunAnalysisAsync(forceLive);
        }

        public void FocusSearch()
        {
            if (_tabs != null && _tabAll != null) _tabs.SelectedItem = _tabAll;
            if (_txtSearch != null) _txtSearch.Focus();
        }

        public void SaveCurrentSettings()
        {
            _services.Settings.Save(_moduleId, BuildRequestFromControls(false));
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Background = UiTheme.BgDarkBrush };
            _sidebarCol = new ColumnDefinition { Width = new GridLength(336) };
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
            Border sidebarBorder = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 1, 0)
            };

            Grid sidebarGrid = new Grid();
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sidebarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(12, 12, 12, 12)
            };
            StackPanel form = new StackPanel();

            // 1. Essential Card: Budget & Premium
            Border budgetCard = CreateSectionCard();
            StackPanel budgetStack = new StackPanel();
            budgetStack.Children.Add(CreateLabel("Orçamento para Investir (Prata)"));
            _txtBudget = new TextBox
            {
                Text = "1.500.000",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Padding = new Thickness(10, 6, 10, 6)
            };
            _txtBudget.LostFocus += (s, e) => FormatBudgetTextBox();
            _txtBudget.KeyDown += async (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    FormatBudgetTextBox();
                    await RunAnalysisAsync(false);
                }
            };
            budgetStack.Children.Add(_txtBudget);

            WrapPanel presets = new WrapPanel { Margin = new Thickness(0, 7, 0, 6) };
            long[] presetVals = new long[] { 250000, 500000, 1000000, 2500000, 5000000, 10000000, 25000000 };
            string[] presetLabels = new string[] { "250k", "500k", "1M", "2.5M", "5M", "10M", "25M" };
            for (int i = 0; i < presetVals.Length; i++)
            {
                long val = presetVals[i];
                Button b = new Button
                {
                    Content = presetLabels[i],
                    Style = (Style)Resources["MiniButton"],
                    Margin = new Thickness(0, 0, 4, 4)
                };
                b.Click += async (s, e) =>
                {
                    _txtBudget.Text = val.ToString("N0", FormatHelpers.PtBr);
                    if (_lastResponse != null) await RunAnalysisAsync(false);
                };
                presets.Children.Add(b);
            }
            budgetStack.Children.Add(presets);

            _chkPremium = new CheckBox
            {
                Content = "Conta com Premium Ativo",
                FontWeight = FontWeights.SemiBold,
                IsChecked = true,
                Margin = new Thickness(0, 2, 0, 0)
            };
            _lblTaxHint = new TextBlock
            {
                Text = "Imposto de venda reduzido: 4%",
                FontSize = 11,
                Foreground = UiTheme.GreenBrush,
                Margin = new Thickness(20, 2, 0, 6)
            };
            _chkPremium.Checked += async (s, e) => { UpdatePremiumHint(); if (_lastResponse != null) await RunAnalysisAsync(false); };
            _chkPremium.Unchecked += async (s, e) => { UpdatePremiumHint(); if (_lastResponse != null) await RunAnalysisAsync(false); };
            budgetStack.Children.Add(_chkPremium);
            budgetStack.Children.Add(_lblTaxHint);

            _chkOnlyAffordable = new CheckBox
            {
                Content = "Ocultar itens acima do orçamento",
                IsChecked = true
            };
            budgetStack.Children.Add(_chkOnlyAffordable);
            budgetCard.Child = budgetStack;
            form.Children.Add(budgetCard);

            // 2. Strategy Card: Flexible Origin (Buy) & Destination (Sell) Markets
            Border stratCard = CreateSectionCard();
            StackPanel stratStack = new StackPanel();

            stratStack.Children.Add(CreateLabel("Onde Comprar (Cidade de Origem)"));
            _cmbOriginPreset = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "selected_royals", Label = "5 Cidades Reais (Comparar Melhor)" },
                new ComboOption { Value = "Martlock", Label = "Apenas Martlock" },
                new ComboOption { Value = "Bridgewatch", Label = "Apenas Bridgewatch" },
                new ComboOption { Value = "Fort Sterling", Label = "Apenas Fort Sterling" },
                new ComboOption { Value = "Lymhurst", Label = "Apenas Lymhurst" },
                new ComboOption { Value = "Thetford", Label = "Apenas Thetford" },
                new ComboOption { Value = "Caerleon", Label = "Apenas Caerleon" },
                new ComboOption { Value = "Brecilien", Label = "Apenas Brecilien" },
                new ComboOption { Value = "all_cities", Label = "Todas as Cidades (Incl. Caerleon)" },
                new ComboOption { Value = "custom", Label = "Personalizado (Marcar Abaixo)" }
            }, 0);
            _cmbOriginPreset.SelectionChanged += (s, e) => OnOriginPresetChanged();
            stratStack.Children.Add(_cmbOriginPreset);

            stratStack.Children.Add(CreateLabel("Onde Vender (Mercados de Destino)", 8));
            _cmbDestPreset = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "all_markets", Label = "Todos os Mercados (Reais + Caerleon + BM)" },
                new ComboOption { Value = "royal_safe", Label = "Só Cidades Reais (Rotas 100% Seguras)" },
                new ComboOption { Value = "bm_and_caer", Label = "Caerleon (Mercado Negro + Jogadores)" },
                new ComboOption { Value = "black_market", Label = "Apenas Mercado Negro (NPC Caerleon)" },
                new ComboOption { Value = "same_city", Label = "Flip na Mesma Cidade (Sem Viagem)" },
                new ComboOption { Value = "Martlock", Label = "Vender em: Martlock" },
                new ComboOption { Value = "Bridgewatch", Label = "Vender em: Bridgewatch" },
                new ComboOption { Value = "Fort Sterling", Label = "Vender em: Fort Sterling" },
                new ComboOption { Value = "Lymhurst", Label = "Vender em: Lymhurst" },
                new ComboOption { Value = "Thetford", Label = "Vender em: Thetford" },
                new ComboOption { Value = "Caerleon", Label = "Vender em: Caerleon (Jogadores)" },
                new ComboOption { Value = "Brecilien", Label = "Vender em: Brecilien" },
                new ComboOption { Value = "custom", Label = "Personalizado (Marcar Abaixo)" }
            }, 0);
            _cmbDestPreset.SelectionChanged += (s, e) => OnDestPresetChanged();
            stratStack.Children.Add(_cmbDestPreset);

            stratStack.Children.Add(CreateLabel("Modo de Carteira", 8));
            _cmbRouteMode = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "single_city", Label = "Viagem Única (1 Origem → 1 Destino)" },
                new ComboOption { Value = "multi_city", Label = "Multi-Rotas (Lucro Máximo Geral)" }
            }, 0);
            stratStack.Children.Add(_cmbRouteMode);

            stratStack.Children.Add(CreateLabel("Modo de Compra na Origem", 8));
            _cmbBuyMode = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "instant", Label = "Compra Instantânea (0% taxa)" },
                new ComboOption { Value = "order", Label = "Pedido de Compra (+2,5% taxa)" }
            }, 0);
            stratStack.Children.Add(_cmbBuyMode);

            stratStack.Children.Add(CreateLabel("Modo de Venda no Destino", 8));
            _cmbSellMode = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "best", Label = "Inteligente (Melhor Opção Validada)" },
                new ComboOption { Value = "instant", Label = "Venda Instantânea (Prata na Hora)" },
                new ComboOption { Value = "order", Label = "Pedido de Venda (-1 prata + 2,5%)" }
            }, 0);
            stratStack.Children.Add(_cmbSellMode);

            stratCard.Child = stratStack;
            form.Children.Add(stratCard);

            // 3. Collapsible Section: Custom Origin & Destination Checkboxes
            StackPanel customCitiesStack = new StackPanel();
            customCitiesStack.Children.Add(CreateMutedLabel("Marcar Cidades de Compra (Origem):"));
            WrapPanel origWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < AllOriginLocations.Length; i++)
            {
                string loc = AllOriginLocations[i];
                bool defaultChecked = Array.IndexOf(RoyalFiveCities, loc) >= 0;
                CheckBox cb = new CheckBox
                {
                    Content = loc,
                    IsChecked = defaultChecked,
                    Width = 136,
                    Margin = new Thickness(0, 2, 4, 3)
                };
                cb.Checked += (s, e) => { if (!_suppressPresetSync) SelectComboVal(_cmbOriginPreset, "custom"); };
                cb.Unchecked += (s, e) => { if (!_suppressPresetSync) SelectComboVal(_cmbOriginPreset, "custom"); };
                _originChecks[loc] = cb;
                origWrap.Children.Add(cb);
            }
            customCitiesStack.Children.Add(origWrap);

            customCitiesStack.Children.Add(CreateMutedLabel("Marcar Mercados de Venda (Destino):"));
            WrapPanel destWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < AllDestOptions.Length; i++)
            {
                string key = AllDestOptions[i][0];
                string lbl = AllDestOptions[i][1];
                CheckBox cb = new CheckBox
                {
                    Content = lbl,
                    IsChecked = key != "Brecilien",
                    Width = 138,
                    Margin = new Thickness(0, 2, 4, 3)
                };
                cb.Checked += (s, e) => { if (!_suppressPresetSync) SelectComboVal(_cmbDestPreset, "custom"); };
                cb.Unchecked += (s, e) => { if (!_suppressPresetSync) SelectComboVal(_cmbDestPreset, "custom"); };
                _destChecks[key] = cb;
                destWrap.Children.Add(cb);
            }
            customCitiesStack.Children.Add(destWrap);

            _chkAllowSameCity = new CheckBox
            {
                Content = "Incluir flips na mesma cidade (sem viagem)",
                IsChecked = false
            };
            customCitiesStack.Children.Add(_chkAllowSameCity);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Filtro Detalhado de Cidades (Compra & Venda)",
                "Personalize combinações exatas de mercados de origem e destino",
                customCitiesStack,
                false));

            // 4. Collapsible Section: Categories, Tiers, Enchantments & Qualities
            StackPanel filterStack = new StackPanel();
            DockPanel catHead = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            catHead.Children.Add(CreateMutedLabel("Categorias:"));
            StackPanel catQuickBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button btnBmOnly = new Button { Content = "Só Equip.", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 0) };
            btnBmOnly.Click += (s, e) =>
            {
                foreach (KeyValuePair<string, CheckBox> kv in _catChecks)
                    kv.Value.IsChecked = kv.Key != "consumables" && kv.Key != "mounts_materials";
            };
            Button btnAllCats = new Button { Content = "Todas", Style = (Style)Resources["MiniButton"] };
            btnAllCats.Click += (s, e) =>
            {
                foreach (KeyValuePair<string, CheckBox> kv in _catChecks) kv.Value.IsChecked = true;
            };
            catQuickBtns.Children.Add(btnBmOnly);
            catQuickBtns.Children.Add(btnAllCats);
            catHead.Children.Add(catQuickBtns);
            filterStack.Children.Add(catHead);

            string[][] cats = new string[][]
            {
                new string[] { "bags_capes", "Bolsas & Capas", "1" },
                new string[] { "plate_armor", "Placa", "1" },
                new string[] { "leather_armor", "Couro", "1" },
                new string[] { "cloth_armor", "Tecido", "1" },
                new string[] { "warrior_weapons", "Armas Guerreiro", "1" },
                new string[] { "hunter_weapons", "Armas Caçador", "1" },
                new string[] { "mage_weapons", "Armas Mago", "1" },
                new string[] { "offhands", "Secundárias", "1" },
                new string[] { "consumables", "Comidas & Poções", "1" },
                new string[] { "mounts_materials", "Montarias/Refin.", "1" }
            };
            WrapPanel catWrap = new WrapPanel();
            for (int i = 0; i < cats.Length; i++)
            {
                CheckBox cb = new CheckBox
                {
                    Content = cats[i][1],
                    IsChecked = cats[i][2] == "1",
                    Width = 136,
                    Margin = new Thickness(0, 2, 4, 3)
                };
                _catChecks[cats[i][0]] = cb;
                catWrap.Children.Add(cb);
            }
            filterStack.Children.Add(catWrap);

            filterStack.Children.Add(CreateLabel("Tiers:", 8));
            WrapPanel tierWrap = new WrapPanel();
            for (int t = 4; t <= 8; t++)
            {
                CheckBox cb = new CheckBox { Content = "T" + t, IsChecked = true, Margin = new Thickness(0, 0, 10, 2) };
                _tierChecks[t] = cb;
                tierWrap.Children.Add(cb);
            }
            filterStack.Children.Add(tierWrap);

            filterStack.Children.Add(CreateLabel("Encantamentos:", 7));
            WrapPanel enchWrap = new WrapPanel();
            for (int en = 0; en <= 4; en++)
            {
                CheckBox cb = new CheckBox { Content = "." + en, IsChecked = en <= 3, Margin = new Thickness(0, 0, 10, 2) };
                _enchChecks[en] = cb;
                enchWrap.Children.Add(cb);
            }
            filterStack.Children.Add(enchWrap);

            filterStack.Children.Add(CreateLabel("Qualidades:", 7));
            WrapPanel qualWrap = new WrapPanel();
            string[] qNames = new string[] { "", "Normal", "Bom", "Excepcional", "Excelente" };
            for (int q = 1; q <= 4; q++)
            {
                CheckBox cb = new CheckBox { Content = qNames[q], IsChecked = q <= 3, Margin = new Thickness(0, 0, 10, 2) };
                _qualChecks[q] = cb;
                qualWrap.Children.Add(cb);
            }
            filterStack.Children.Add(qualWrap);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Categorias, Tiers e Qualidades",
                "Equipamentos, consumíveis, montarias, materiais e encantamentos",
                filterStack,
                false));

            // 5. Collapsible Section: Risk & Margin Thresholds
            Grid riskGrid = new Grid();
            riskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            riskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            riskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            riskGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            riskGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel r1 = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            r1.Children.Add(CreateMutedLabel("ROI Líquido Mín. (%)"));
            _txtMinRoi = new TextBox { Text = "10" };
            r1.Children.Add(_txtMinRoi);
            Grid.SetRow(r1, 0); Grid.SetColumn(r1, 0); riskGrid.Children.Add(r1);

            StackPanel r2 = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            r2.Children.Add(CreateMutedLabel("Lucro Mín. / Unid."));
            _txtMinProfit = new TextBox { Text = "1500" };
            r2.Children.Add(_txtMinProfit);
            Grid.SetRow(r2, 0); Grid.SetColumn(r2, 2); riskGrid.Children.Add(r2);

            StackPanel r3 = new StackPanel();
            r3.Children.Add(CreateMutedLabel("Idade Máx. Preço"));
            _cmbMaxAge = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "2", Label = "Até 2 horas" },
                new ComboOption { Value = "4", Label = "Até 4 horas" },
                new ComboOption { Value = "8", Label = "Até 8 horas" },
                new ComboOption { Value = "12", Label = "Até 12 horas" },
                new ComboOption { Value = "24", Label = "Até 24 horas" }
            }, 2);
            r3.Children.Add(_cmbMaxAge);
            Grid.SetRow(r3, 1); Grid.SetColumn(r3, 0); riskGrid.Children.Add(r3);

            StackPanel r4 = new StackPanel();
            r4.Children.Add(CreateMutedLabel("Máx. Banca / Item"));
            _cmbMaxShare = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "15", Label = "15% (Seguro)" },
                new ComboOption { Value = "25", Label = "25% (Padrão)" },
                new ComboOption { Value = "40", Label = "40%" },
                new ComboOption { Value = "60", Label = "60%" },
                new ComboOption { Value = "100", Label = "100% (Livre)" }
            }, 1);
            r4.Children.Add(_cmbMaxShare);
            Grid.SetRow(r4, 1); Grid.SetColumn(r4, 2); riskGrid.Children.Add(r4);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Segurança e Diversificação",
                "Limites de ROI, idade máxima dos dados e % por item",
                riskGrid,
                false));

            scroll.Content = form;
            Grid.SetRow(scroll, 0);
            sidebarGrid.Children.Add(scroll);

            // Sticky Bottom Action Bar
            Border bottomBar = new Border
            {
                Padding = new Thickness(12, 10, 12, 12),
                Background = UiTheme.BrushHex("#0E131C"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            StackPanel btnStack = new StackPanel();
            _btnAnalyze = new Button
            {
                Content = "Analisar Marketflips (Americas)",
                Style = (Style)Resources["PrimaryButton"],
                Margin = new Thickness(0, 0, 0, 6)
            };
            _btnAnalyze.Click += async (s, e) => await RunAnalysisAsync(false);

            _btnForceRefresh = new Button
            {
                Content = "Atualizar Preços ao Vivo (F5)",
                Style = (Style)Resources["SecondaryButton"]
            };
            _btnForceRefresh.Click += async (s, e) => await RunAnalysisAsync(true);

            btnStack.Children.Add(_btnAnalyze);
            btnStack.Children.Add(_btnForceRefresh);
            bottomBar.Child = btnStack;
            Grid.SetRow(bottomBar, 1);
            sidebarGrid.Children.Add(bottomBar);

            sidebarBorder.Child = sidebarGrid;
            return sidebarBorder;
        }

        private void OnOriginPresetChanged()
        {
            if (_suppressPresetSync) return;
            string preset = GetComboVal(_cmbOriginPreset);
            if (preset == "custom") return;

            _suppressPresetSync = true;
            try
            {
                foreach (KeyValuePair<string, CheckBox> kv in _originChecks)
                {
                    if (preset == "selected_royals")
                        kv.Value.IsChecked = Array.IndexOf(RoyalFiveCities, kv.Key) >= 0;
                    else if (preset == "all_cities")
                        kv.Value.IsChecked = true;
                    else
                        kv.Value.IsChecked = string.Equals(kv.Key, preset, StringComparison.OrdinalIgnoreCase);
                }
            }
            finally
            {
                _suppressPresetSync = false;
            }
        }

        private void OnDestPresetChanged()
        {
            if (_suppressPresetSync) return;
            string preset = GetComboVal(_cmbDestPreset);
            if (preset == "custom") return;

            _suppressPresetSync = true;
            try
            {
                if (preset == "same_city")
                {
                    _chkAllowSameCity.IsChecked = true;
                    SelectComboVal(_cmbBuyMode, "order");
                    SelectComboVal(_cmbSellMode, "order");
                    foreach (KeyValuePair<string, CheckBox> kv in _destChecks)
                    {
                        kv.Value.IsChecked = !string.Equals(kv.Key, "Black Market", StringComparison.OrdinalIgnoreCase);
                    }
                    return;
                }

                foreach (KeyValuePair<string, CheckBox> kv in _destChecks)
                {
                    if (preset == "all_markets")
                        kv.Value.IsChecked = !string.Equals(kv.Key, "Brecilien", StringComparison.OrdinalIgnoreCase);
                    else if (preset == "royal_safe")
                        kv.Value.IsChecked = Array.IndexOf(RoyalFiveCities, kv.Key) >= 0;
                    else if (preset == "bm_and_caer")
                        kv.Value.IsChecked = string.Equals(kv.Key, "Black Market", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(kv.Key, "Caerleon", StringComparison.OrdinalIgnoreCase);
                    else if (preset == "black_market")
                        kv.Value.IsChecked = string.Equals(kv.Key, "Black Market", StringComparison.OrdinalIgnoreCase);
                    else
                        kv.Value.IsChecked = string.Equals(kv.Key, preset, StringComparison.OrdinalIgnoreCase);
                }
            }
            finally
            {
                _suppressPresetSync = false;
            }
        }

        private Grid BuildRightWorkspace()
        {
            Grid right = new Grid { Margin = new Thickness(16, 10, 16, 14) };
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Toolbar + meta
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Progress
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // KPIs
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Route Comparison Cards
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Tabs

            // Row 0: Sidebar Toggle + Scan Metadata
            DockPanel metaBar = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _btnToggleSidebar = new Button
            {
                Content = "◀ Ocultar Filtros",
                Style = (Style)Resources["MiniButton"],
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 10, 0)
            };
            _btnToggleSidebar.Click += (s, e) => ToggleSidebar();
            DockPanel.SetDock(_btnToggleSidebar, Dock.Left);
            metaBar.Children.Add(_btnToggleSidebar);

            _lblScanMeta = new TextBlock
            {
                Text = "Planejador de Marketflip • Clique em qualquer cabeçalho de coluna para Ordenar (A→Z / Z→A) ou Filtrar por Texto/Valores.",
                FontSize = 11.5,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            metaBar.Children.Add(_lblScanMeta);
            Grid.SetRow(metaBar, 0);
            right.Children.Add(metaBar);

            // Row 1: ProgressBar
            _progressBar = new ProgressBar
            {
                Height = 3,
                IsIndeterminate = true,
                Foreground = UiTheme.GoldBrush,
                Background = UiTheme.BgInputBrush,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_progressBar, 1);
            right.Children.Add(_progressBar);

            // Row 2: 4 KPI Cards
            Grid kpiGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int c = 0; c < 4; c++)
            {
                kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 3) kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }

            TextBlock revSub;
            Border kpi1 = UiControls.CreateKpiCard("INVESTIMENTO RECOMENDADO", out _kpiInvested, out _kpiRemaining, Brushes.White, false);
            Border kpi2 = UiControls.CreateKpiCard("RECEITA LÍQUIDA DE VENDA", out _kpiRevenue, out revSub, Brushes.White, false);
            revSub.Text = "Impostos e taxas já descontados";
            Border kpi3 = UiControls.CreateKpiCard("LUCRO LÍQUIDO ESTIMADO", out _kpiProfit, out _kpiRoi, UiTheme.GreenBrush, true);
            Border kpi4 = BuildRouteKpiCardWithMapButton();

            Grid.SetColumn(kpi1, 0); kpiGrid.Children.Add(kpi1);
            Grid.SetColumn(kpi2, 2); kpiGrid.Children.Add(kpi2);
            Grid.SetColumn(kpi3, 4); kpiGrid.Children.Add(kpi3);
            Grid.SetColumn(kpi4, 6); kpiGrid.Children.Add(kpi4);
            Grid.SetRow(kpiGrid, 2);
            right.Children.Add(kpiGrid);

            // Row 3: Compact Clickable Route/City Comparison Strip
            Border cityStripCard = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 6),
                Margin = new Thickness(0, 0, 0, 10)
            };
            StackPanel cityStripStack = new StackPanel();
            _lblCityStripHeading = new TextBlock
            {
                Text = "Comparativo de Rotas de Marketflip (clique em um card para visualizar o carrinho exclusivo daquela rota):",
                FontSize = 11,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
            cityStripStack.Children.Add(_lblCityStripHeading);
            _cityCardsPanel = new WrapPanel();
            cityStripStack.Children.Add(_cityCardsPanel);
            cityStripCard.Child = cityStripStack;
            Grid.SetRow(cityStripCard, 3);
            right.Children.Add(cityStripCard);

            // Row 4: Sub-Tabs
            _tabs = new TabControl();

            // Sub-tab 1: Recommended Plan
            _tabPlan = new TabItem { Header = "Plano de Compra Otimizado (0)" };
            Grid planContainer = new Grid { Margin = new Thickness(10) };
            planContainer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            planContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel planTop = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            StackPanel planRightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            _lblBoughtProgress = new TextBlock
            {
                Text = "",
                FontSize = 11.5,
                Foreground = UiTheme.GreenBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Button btnSortPlanAz = new Button { Content = "A→Z", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 0), ToolTip = "Ordenar itens de A a Z" };
            btnSortPlanAz.Click += (s, e) => UiControls.ApplyColumnSort(_planGrid, "ItemNamePt", ListSortDirection.Ascending);
            Button btnSortPlanZa = new Button { Content = "Z→A", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 8, 0), ToolTip = "Ordenar itens de Z a A" };
            btnSortPlanZa.Click += (s, e) => UiControls.ApplyColumnSort(_planGrid, "ItemNamePt", ListSortDirection.Descending);

            Button btnUncheckAll = new Button
            {
                Content = "Limpar Marcados",
                Style = (Style)Resources["MiniButton"],
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(8, 4, 8, 4)
            };
            btnUncheckAll.Click += (s, e) =>
            {
                for (int i = 0; i < _planRows.Count; i++) _planRows[i].IsBought = false;
                UpdateBoughtProgress();
            };

            Button btnOpenMapPlan = new Button
            {
                Content = "🗺 Ver Rota no Mapa",
                Style = (Style)Resources["SecondaryButton"],
                Margin = new Thickness(0, 0, 6, 0),
                BorderBrush = UiTheme.GoldDarkBrush,
                Foreground = UiTheme.GoldBrush,
                ToolTip = "Demonstrar os caminhos oficiais desta rota no Mapa Interativo"
            };
            btnOpenMapPlan.Click += (s, e) => OpenPlanInInteractiveMap(_activeCityPlan);

            Button btnCopyList = new Button
            {
                Content = "Copiar Lista Completa",
                Style = (Style)Resources["SecondaryButton"]
            };
            btnCopyList.Click += (s, e) => CopyFullShoppingPlan();

            planRightBtns.Children.Add(_lblBoughtProgress);
            planRightBtns.Children.Add(btnSortPlanAz);
            planRightBtns.Children.Add(btnSortPlanZa);
            planRightBtns.Children.Add(btnUncheckAll);
            planRightBtns.Children.Add(btnOpenMapPlan);
            planRightBtns.Children.Add(btnCopyList);
            DockPanel.SetDock(planRightBtns, Dock.Right);
            planTop.Children.Add(planRightBtns);

            _lblPlanIntro = new TextBlock
            {
                Text = "Defina onde comprar, onde vender e clique em Analisar.",
                FontSize = 12,
                Foreground = UiTheme.TextMainBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            planTop.Children.Add(_lblPlanIntro);
            Grid.SetRow(planTop, 0);
            planContainer.Children.Add(planTop);

            _planGrid = BuildPlanDataGrid();
            Grid.SetRow(_planGrid, 1);
            planContainer.Children.Add(_planGrid);

            _lblPlanEmpty = new TextBlock
            {
                Text = "Nenhuma oportunidade segura encontrada com esses filtros. Tente reduzir o ROI mínimo, ativar Pedido de Compra ou habilitar mais cidades de destino.",
                Foreground = UiTheme.TextMutedBrush,
                FontSize = 12.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(30)
            };
            Grid.SetRow(_lblPlanEmpty, 1);
            planContainer.Children.Add(_lblPlanEmpty);

            _tabPlan.Content = planContainer;
            _tabs.Items.Add(_tabPlan);

            // Sub-tab 2: All Opportunities
            _tabAll = new TabItem { Header = "Todas as Oportunidades (0)" };
            Grid allContainer = new Grid { Margin = new Thickness(10) };
            allContainer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            allContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid allToolbar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            allToolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            allToolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            allToolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(245) });
            allToolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBorder = UiControls.CreateSearchBox("Buscar item (PT/EN), origem, destino ou ID (Ctrl+F)...", out _txtSearch);
            _txtSearch.TextChanged += (s, e) => RefreshAllGrid();
            searchBorder.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(searchBorder, 0);
            allToolbar.Children.Add(searchBorder);

            StackPanel quickSortStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
            Button btnAllAz = new Button { Content = "Item A→Z", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
            btnAllAz.Click += (s, e) => UiControls.ApplyColumnSort(_allGrid, "ItemNamePt", ListSortDirection.Ascending);
            Button btnAllZa = new Button { Content = "Item Z→A", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5) };
            btnAllZa.Click += (s, e) => UiControls.ApplyColumnSort(_allGrid, "ItemNamePt", ListSortDirection.Descending);
            quickSortStack.Children.Add(btnAllAz);
            quickSortStack.Children.Add(btnAllZa);
            Grid.SetColumn(quickSortStack, 1);
            allToolbar.Children.Add(quickSortStack);

            _cmbQuickFilter = CreateCombo(new ComboOption[]
            {
                new ComboOption { Value = "safe", Label = "Filtro: Todos os Confiáveis" },
                new ComboOption { Value = "zero_red", Label = "Filtro: Só Rotas Seguras (0 ZV)" },
                new ComboOption { Value = "instant_only", Label = "Filtro: Só Venda Instantânea" },
                new ComboOption { Value = "high_conf", Label = "Filtro: Só Alta Confiança" },
                new ComboOption { Value = "all_raw", Label = "Filtro: Mostrar Todos (Incl. Alertas)" }
            }, 0);
            _cmbQuickFilter.Margin = new Thickness(0, 0, 8, 0);
            _cmbQuickFilter.SelectionChanged += (s, e) => RefreshAllGrid();
            Grid.SetColumn(_cmbQuickFilter, 2);
            allToolbar.Children.Add(_cmbQuickFilter);

            Button btnCsv = new Button
            {
                Content = "Exportar CSV",
                Style = (Style)Resources["SecondaryButton"]
            };
            btnCsv.Click += (s, e) => ExportCsvDialog();
            Grid.SetColumn(btnCsv, 3);
            allToolbar.Children.Add(btnCsv);

            Grid.SetRow(allToolbar, 0);
            allContainer.Children.Add(allToolbar);

            _allGrid = BuildAllOpportunitiesDataGrid();
            Grid.SetRow(_allGrid, 1);
            allContainer.Children.Add(_allGrid);

            _tabAll.Content = allContainer;
            _tabs.Items.Add(_tabAll);

            Grid.SetRow(_tabs, 4);
            right.Children.Add(_tabs);

            return right;
        }

        private DataGrid BuildPlanDataGrid()
        {
            DataGrid dg = new DataGrid { ItemsSource = _planRows, IsReadOnly = false };
            dg.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnGridButtonClick));
            dg.MouseDoubleClick += (s, e) =>
            {
                PlanRowViewModel row = dg.SelectedItem as PlanRowViewModel;
                if (row != null) OpenSimulator(row.Opp);
            };

            dg.Columns.Add(UiControls.CreateColumn("✓", "IsBought", new DataGridLength(44), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <CheckBox IsChecked='{Binding IsBought, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}'
                              HorizontalAlignment='Center' VerticalAlignment='Center'
                              ToolTip='Marcar item como comprado'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("ITEM", "ItemNamePt", new DataGridLength(2.15, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal' Opacity='{Binding RowOpacity}'>
                        <Border Width='38' Height='38' CornerRadius='6' Background='#0B0F15' BorderBrush='#243044' BorderThickness='1' Margin='0,0,9,0'>
                            <Image Source='{Binding Icon.Source}' Width='34' Height='34'/>
                        </Border>
                        <StackPanel VerticalAlignment='Center'>
                            <TextBlock Text='{Binding ItemNamePt}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                <TextBlock Text='{Binding SubInfo}' FontSize='10.5' Foreground='#8B9BB4' VerticalAlignment='Center' Margin='0,0,8,0'/>
                                <Button Content='PT' Tag='CopyPt' ToolTip='Copiar nome em Português' Style='{DynamicResource MiniButton}' Margin='0,0,3,0'/>
                                <Button Content='EN' Tag='CopyEn' ToolTip='Copiar nome em Inglês' Style='{DynamicResource MiniButton}'/>
                            </StackPanel>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("QTD.", "Entry.RecommendedQty", new DataGridLength(78), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Opacity='{Binding RowOpacity}'>
                        <TextBlock Text='{Binding QtyText}' FontWeight='Bold' FontSize='13' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding ShareText}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("COMPRAR EM", "OriginTitle", new DataGridLength(1.2, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Opacity='{Binding RowOpacity}'>
                        <TextBlock Text='{Binding OriginTitle}' FontWeight='SemiBold' FontSize='12.5' Foreground='#F1F5F9'/>
                        <TextBlock Text='{Binding OriginSub}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CUSTO TOTAL", "Entry.TotalCost", new DataGridLength(106), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding TotalCostText}' FontWeight='SemiBold' FontSize='12.5' Foreground='White' Opacity='{Binding RowOpacity}'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("VENDER EM", "DestBadgeText", new DataGridLength(1.3, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Opacity='{Binding RowOpacity}'>
                        <Border Background='{Binding DestBadgeBg}' CornerRadius='5' Padding='6,1' HorizontalAlignment='Left'>
                            <TextBlock Text='{Binding DestBadgeText}' FontSize='10.5' FontWeight='SemiBold' Foreground='{Binding DestBadgeFg}'/>
                        </Border>
                        <TextBlock Text='{Binding DestSub}' FontSize='10.5' Foreground='#8B9BB4' Margin='0,2,0,0'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO LÍQUIDO", "Entry.TotalNetProfit", new DataGridLength(120), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Opacity='{Binding RowOpacity}'>
                        <TextBlock Text='{Binding ProfitText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                        <TextBlock Text='{Binding RoiText}' FontSize='10.5' Foreground='#86EFAC'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("GIRO 7D", "Opp.AvgDailyVolume", new DataGridLength(90), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Opacity='{Binding RowOpacity}'>
                        <TextBlock Text='{Binding LiquidityText}' FontWeight='SemiBold' FontSize='12' Foreground='#E6EDF3'/>
                        <TextBlock Text='{Binding LiquiditySub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("", null, new DataGridLength(108), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Button Content='🗺' Tag='OpenItemMap' ToolTip='Ver rota desta cidade até o destino no Mapa' Style='{DynamicResource MiniButton}' Padding='6,4' Margin='0,0,4,0'/>
                        <Button Content='Simular' Tag='Simular' Style='{DynamicResource MiniButton}' Padding='7,4'/>
                    </StackPanel>
                </DataTemplate>"));

            return dg;
        }

        private DataGrid BuildAllOpportunitiesDataGrid()
        {
            DataGrid dg = new DataGrid { ItemsSource = _allRows, IsReadOnly = true };
            dg.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnGridButtonClick));
            dg.MouseDoubleClick += (s, e) =>
            {
                OpportunityRowViewModel row = dg.SelectedItem as OpportunityRowViewModel;
                if (row != null) OpenSimulator(row.Opp);
            };

            dg.Columns.Add(UiControls.CreateColumn("ITEM", "ItemNamePt", new DataGridLength(2.05, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Border Width='38' Height='38' CornerRadius='6' Background='#0B0F15' BorderBrush='#243044' BorderThickness='1' Margin='0,0,9,0'>
                            <Image Source='{Binding Icon.Source}' Width='34' Height='34'/>
                        </Border>
                        <StackPanel VerticalAlignment='Center'>
                            <TextBlock Text='{Binding ItemNamePt}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                <TextBlock Text='{Binding SubInfo}' FontSize='10.5' Foreground='#8B9BB4' VerticalAlignment='Center' Margin='0,0,8,0'/>
                                <Button Content='PT' Tag='CopyPt' ToolTip='Copiar nome em Português' Style='{DynamicResource MiniButton}' Margin='0,0,3,0'/>
                                <Button Content='EN' Tag='CopyEn' ToolTip='Copiar nome em Inglês' Style='{DynamicResource MiniButton}'/>
                            </StackPanel>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("COMPRAR EM", "Opp.OriginCity", new DataGridLength(116), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding Opp.OriginCity}' FontWeight='SemiBold' FontSize='12' Foreground='#F1F5F9'/>
                        <TextBlock Text='{Binding OriginSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("COMPRA", "Opp.UnitBuyCost", new DataGridLength(94), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding Opp.UnitBuyCost, StringFormat={}{0:N0}}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("VENDER EM", "DestBadgeText", new DataGridLength(122), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='{Binding DestBadgeBg}' CornerRadius='5' Padding='7,2' HorizontalAlignment='Left'>
                        <TextBlock Text='{Binding DestBadgeText}' FontSize='10.5' FontWeight='SemiBold' Foreground='{Binding DestBadgeFg}'/>
                    </Border>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("VENDA BRUTA", "Opp.RawSellPrice", new DataGridLength(122), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding DestPriceText}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                        <TextBlock Text='{Binding DestSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO / UN.", "Opp.UnitNetProfit", new DataGridLength(102), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding UnitProfitText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("ROI %", "Opp.RoiPercent", new DataGridLength(78), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding RoiText}' FontWeight='Bold' FontSize='12' Foreground='#86EFAC'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("MÁX. BANCA", "Opp.MaxAffordableUnits", new DataGridLength(90), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding MaxUnitsText}' FontWeight='SemiBold' FontSize='12' Foreground='#F0B429'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("VOL. 7D", "Opp.AvgDailyVolume", new DataGridLength(106), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding VolumeMain}' FontWeight='SemiBold' FontSize='12' Foreground='#E6EDF3'/>
                        <TextBlock Text='{Binding VolumeSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CONFIANÇA", "ConfidenceText", new DataGridLength(132), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='{Binding ConfidenceBg}' CornerRadius='5' Padding='7,2' HorizontalAlignment='Left' ToolTip='{Binding WarningTooltip}'>
                        <TextBlock Text='{Binding ConfidenceText}' FontSize='10.5' FontWeight='SemiBold' Foreground='{Binding ConfidenceFg}'/>
                    </Border>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("", null, new DataGridLength(104), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Button Content='🗺' Tag='OpenItemMap' ToolTip='Ver rota no Mapa Interativo' Style='{DynamicResource MiniButton}' Padding='6,4' Margin='0,0,4,0'/>
                        <Button Content='Simular' Tag='Simular' Style='{DynamicResource MiniButton}' Padding='6,4'/>
                    </StackPanel>
                </DataTemplate>"));

            return dg;
        }

        private void ToggleSidebar()
        {
            _sidebarVisible = !_sidebarVisible;
            _sidebarBorder.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
            _sidebarCol.Width = _sidebarVisible ? new GridLength(336) : new GridLength(0);
            _btnToggleSidebar.Content = _sidebarVisible ? "◀ Ocultar Filtros" : "▶ Mostrar Filtros";
        }

        private void OnGridButtonClick(object sender, RoutedEventArgs e)
        {
            CheckBox chk = e.OriginalSource as CheckBox;
            if (chk != null && chk.DataContext is PlanRowViewModel)
            {
                Dispatcher.BeginInvoke(new Action(UpdateBoughtProgress));
                return;
            }

            Button btn = e.OriginalSource as Button;
            if (btn == null || !(btn.Tag is string)) return;
            string tag = (string)btn.Tag;

            OpportunityResult opp = null;
            PlanRowViewModel pRow = btn.DataContext as PlanRowViewModel;
            if (pRow != null) opp = pRow.Opp;
            OpportunityRowViewModel oRow = btn.DataContext as OpportunityRowViewModel;
            if (oRow != null) opp = oRow.Opp;
            if (opp == null) return;

            if (tag == "CopyPt")
            {
                FormatHelpers.SafeSetClipboard(opp.SearchNamePt);
                _services.ShowToast("Copiado: \"" + opp.SearchNamePt + "\" (cole com Ctrl+V no mercado)");
                e.Handled = true;
            }
            else if (tag == "CopyEn")
            {
                FormatHelpers.SafeSetClipboard(opp.SearchNameEn);
                _services.ShowToast("Copiado: \"" + opp.SearchNameEn + "\" (EN-US)");
                e.Handled = true;
            }
            else if (tag == "Simular")
            {
                OpenSimulator(opp);
                e.Handled = true;
            }
            else if (tag == "OpenItemMap")
            {
                OpenSingleOpportunityInMap(opp);
                e.Handled = true;
            }
        }

        private void UpdateBoughtProgress()
        {
            int boughtCount = 0;
            long spent = 0;
            for (int i = 0; i < _planRows.Count; i++)
            {
                if (_planRows[i].IsBought)
                {
                    boughtCount++;
                    spent += _planRows[i].Entry.TotalCost;
                }
            }
            _lblBoughtProgress.Text = boughtCount > 0
                ? string.Format(FormatHelpers.PtBr, "Comprados: {0}/{1} ({2:N0} prata)", boughtCount, _planRows.Count, spent)
                : "";
        }

        private void OpenSimulator(OpportunityResult opp)
        {
            SimuladorWindow win = new SimuladorWindow(opp, _services.Icons, _services.ShowToast, OpenSingleOpportunityInMap);
            if (_services.OwnerWindow != null) win.Owner = _services.OwnerWindow;
            win.ShowDialog();
        }

        private async Task RunAnalysisAsync(bool forceRefresh)
        {
            if (_isScanning) return;
            _isScanning = true;

            FormatBudgetTextBox();
            AnalyzeRequest req = BuildRequestFromControls(forceRefresh);
            _services.Settings.Save(_moduleId, req);

            _btnAnalyze.IsEnabled = false;
            _btnForceRefresh.IsEnabled = false;
            _progressBar.Visibility = Visibility.Visible;
            _lblScanMeta.Text = forceRefresh
                ? "Baixando preços ao vivo da API Americas (west.albion-online-data.com)..."
                : "Analisando flips entre mercados, impostos, histórico de 7 dias e rotas oficiais...";

            try
            {
                AnalyzeResponse resp = await Task.Run(() => _analyzer.Analyze(req));
                if (!resp.Ok)
                {
                    MessageBox.Show(_services.OwnerWindow, "Erro ao consultar a API Americas:\n" + resp.Error, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    _lblScanMeta.Text = "Falha na consulta: " + resp.Error;
                    return;
                }

                _lastResponse = resp;
                _activeCityPlan = resp.RecommendedPlan;
                RenderFullResponse(resp);
            }
            catch (Exception ex)
            {
                MessageBox.Show(_services.OwnerWindow, "Erro inesperado:\n" + ex.Message, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _progressBar.Visibility = Visibility.Collapsed;
                _btnAnalyze.IsEnabled = true;
                _btnForceRefresh.IsEnabled = true;
                _isScanning = false;
            }
        }

        private void RenderFullResponse(AnalyzeResponse resp)
        {
            string sourceInfo = resp.UsedCachedPrices ? "Cache rápido (<2 min)" : "Dados ao vivo da API";
            _lblScanMeta.Text = string.Format(FormatHelpers.PtBr,
                "{0:N0} itens escaneados em {1:0.00}s  •  {2}  •  Clique em qualquer cabeçalho de coluna para Ordenar (A→Z / Z→A) ou Filtrar Valores",
                resp.ScannedItemCount, resp.ElapsedMs / 1000.0, sourceInfo);

            if (!string.IsNullOrEmpty(resp.ComparisonStripHeading))
            {
                _lblCityStripHeading.Text = resp.ComparisonStripHeading;
            }

            RenderPlanAndKpis(_activeCityPlan, resp.Budget);
            RenderCityCards(resp);
            RefreshAllGrid();
        }

        private void RenderPlanAndKpis(CityPlanSummary plan, long budget)
        {
            if (plan == null) return;

            _kpiInvested.Text = plan.TotalInvested.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiRemaining.Text = "Sobra: " + plan.RemainingBudget.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiRevenue.Text = plan.ExpectedNetRevenue.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiProfit.Text = "+" + plan.ExpectedNetProfit.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiRoi.Text = string.Format(FormatHelpers.PtBr, "ROI Líquido: +{0:0.0}%", plan.PortfolioRoiPercent);
            _kpiRoute.Text = plan.City;

            if (plan.Items.Count == 0)
            {
                _kpiRouteSub.Text = "Nenhum item elegível";
            }
            else if (plan.TotalJumps == 0 && !plan.City.StartsWith("Multi", StringComparison.OrdinalIgnoreCase))
            {
                _kpiRouteSub.Text = string.Format("{0} itens ({1} unid.) • Flip Local (0 saltos)", plan.DistinctItems, plan.TotalUnits);
            }
            else if (plan.RedZones == 0)
            {
                _kpiRouteSub.Text = string.Format("{0} itens ({1} unid.) • {2} saltos (100% Segura)", plan.DistinctItems, plan.TotalUnits, plan.TotalJumps);
            }
            else
            {
                _kpiRouteSub.Text = string.Format("{0} itens ({1} unid.) • {2} Zonas Letais", plan.DistinctItems, plan.TotalUnits, plan.RedZones);
            }

            _tabPlan.Header = string.Format("Plano de Compra Otimizado ({0})", plan.Items.Count);

            _planRows.Clear();
            for (int i = 0; i < plan.Items.Count; i++)
            {
                _planRows.Add(new PlanRowViewModel(plan.Items[i], _services.Icons));
            }
            UpdateBoughtProgress();

            if (plan.Items.Count == 0)
            {
                _planGrid.Visibility = Visibility.Collapsed;
                _lblPlanEmpty.Visibility = Visibility.Visible;
                _lblPlanIntro.Text = "Nenhum item atendeu simultaneamente aos filtros atuais.";
            }
            else
            {
                _planGrid.Visibility = Visibility.Visible;
                _lblPlanEmpty.Visibility = Visibility.Collapsed;
                _lblPlanIntro.Text = string.Format(FormatHelpers.PtBr,
                    "Alocando {0:N0} de {1:N0} prata na rota {2}. Duplo clique em um item abre o Simulador.",
                    plan.TotalInvested, budget, plan.City);
            }
        }

        private void RenderCityCards(AnalyzeResponse resp)
        {
            _cityCardsPanel.Children.Clear();
            if (resp.SingleCityComparison == null) return;

            for (int i = 0; i < resp.SingleCityComparison.Count; i++)
            {
                CityPlanSummary cityPlan = resp.SingleCityComparison[i];
                bool selected = _activeCityPlan != null && string.Equals(_activeCityPlan.City, cityPlan.City, StringComparison.OrdinalIgnoreCase);

                Border card = new Border
                {
                    Width = 212,
                    Margin = new Thickness(0, 0, 8, 4),
                    Padding = new Thickness(10, 6, 10, 6),
                    CornerRadius = new CornerRadius(6),
                    Cursor = Cursors.Hand,
                    Background = selected ? UiTheme.BrushHex("#242014") : UiTheme.BgCardBrush,
                    BorderBrush = selected ? UiTheme.GoldBrush : UiTheme.BorderBrush,
                    BorderThickness = new Thickness(selected ? 1.5 : 1)
                };

                CityPlanSummary captured = cityPlan;
                StackPanel sp = new StackPanel();
                DockPanel head = new DockPanel();

                Button btnCityMap = new Button
                {
                    Content = "🗺",
                    Style = (Style)Resources["MiniButton"],
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(4, 0, 0, 0),
                    ToolTip = "Demonstrar rota " + cityPlan.City + " no Mapa Interativo"
                };
                btnCityMap.Click += (s, e) =>
                {
                    e.Handled = true;
                    _activeCityPlan = captured;
                    RenderPlanAndKpis(_activeCityPlan, resp.Budget);
                    RenderCityCards(resp);
                    OpenPlanInInteractiveMap(captured);
                };
                DockPanel.SetDock(btnCityMap, Dock.Right);
                head.Children.Add(btnCityMap);

                string riskTag = cityPlan.TotalJumps == 0
                    ? "Local"
                    : (cityPlan.RedZones == 0 ? "0 ZV" : (cityPlan.RedZones + " ZV"));
                Brush riskColor = cityPlan.RedZones == 0 ? UiTheme.GreenBrush : UiTheme.RedBrush;

                TextBlock badgeZv = new TextBlock
                {
                    Text = riskTag,
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = riskColor,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                DockPanel.SetDock(badgeZv, Dock.Right);
                head.Children.Add(badgeZv);

                head.Children.Add(new TextBlock
                {
                    Text = cityPlan.City,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    Foreground = selected ? UiTheme.GoldBrush : Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                sp.Children.Add(head);

                sp.Children.Add(new TextBlock
                {
                    Text = "+" + cityPlan.ExpectedNetProfit.ToString("N0", FormatHelpers.PtBr) + " prata",
                    FontWeight = FontWeights.Bold,
                    FontSize = 13,
                    Foreground = UiTheme.GreenBrush,
                    Margin = new Thickness(0, 2, 0, 0)
                });

                sp.Children.Add(new TextBlock
                {
                    Text = string.Format(FormatHelpers.PtBr, "{0} itens • +{1:0.0}% ROI", cityPlan.DistinctItems, cityPlan.PortfolioRoiPercent),
                    FontSize = 10.5,
                    Foreground = UiTheme.TextMutedBrush
                });

                card.Child = sp;
                card.MouseLeftButtonUp += (s, e) =>
                {
                    _activeCityPlan = captured;
                    RenderPlanAndKpis(_activeCityPlan, resp.Budget);
                    RenderCityCards(resp);
                };

                _cityCardsPanel.Children.Add(card);
            }
        }

        private void RefreshAllGrid()
        {
            _allRows.Clear();
            if (_lastResponse == null || _lastResponse.Opportunities == null)
            {
                _tabAll.Header = "Todas as Oportunidades (0)";
                return;
            }

            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            string mode = GetComboVal(_cmbQuickFilter);

            List<OpportunityResult> filtered = _lastResponse.Opportunities.Where(o =>
            {
                if (mode != "all_raw" && o.IsSuspicious) return false;
                if (mode == "zero_red" && o.RedZonesToCross > 0) return false;
                if (mode == "instant_only" && !string.Equals(o.SellMethod, "instant", StringComparison.OrdinalIgnoreCase)) return false;
                if (mode == "high_conf" && !string.Equals(o.Confidence, "high", StringComparison.OrdinalIgnoreCase)) return false;

                if (string.IsNullOrEmpty(q)) return true;
                return o.NamePt.ToLowerInvariant().Contains(q) ||
                       o.NameEn.ToLowerInvariant().Contains(q) ||
                       o.ItemId.ToLowerInvariant().Contains(q) ||
                       o.OriginCity.ToLowerInvariant().Contains(q) ||
                       o.DestMarket.ToLowerInvariant().Contains(q) ||
                       o.DestMarketLabel.ToLowerInvariant().Contains(q) ||
                       o.CategoryLabel.ToLowerInvariant().Contains(q);
            }).ToList();

            for (int i = 0; i < filtered.Count; i++)
            {
                _allRows.Add(new OpportunityRowViewModel(filtered[i], _services.Icons));
            }
            _tabAll.Header = string.Format("Todas as Oportunidades ({0})", filtered.Count);
        }

        private void CopyFullShoppingPlan()
        {
            if (_activeCityPlan == null || _activeCityPlan.Items.Count == 0)
            {
                _services.ShowToast("Plano de compra vazio.");
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendFormat(FormatHelpers.PtBr, "=== AO Toolbox | Planejador de Marketflip ({0}) | Investido: {1:N0} | Lucro Líquido: +{2:N0} (+{3:0.0}%) ===",
                _activeCityPlan.City, _activeCityPlan.TotalInvested, _activeCityPlan.ExpectedNetProfit, _activeCityPlan.PortfolioRoiPercent);
            sb.AppendLine();

            for (int i = 0; i < _activeCityPlan.Items.Count; i++)
            {
                AllocationEntry it = _activeCityPlan.Items[i];
                OpportunityResult o = it.Opportunity;
                sb.AppendFormat(FormatHelpers.PtBr, "{0}x {1} [{2}] | Comprar em {3} ({4:N0} un.) -> Vender em {5} ({6}: {7:N0}) | Lucro: +{8:N0}",
                    it.RecommendedQty, o.NamePt, o.BuyQualityName, o.OriginCity, o.UnitBuyCost,
                    o.DestMarketLabel, o.SellMethodLabel, o.RawSellPrice, it.TotalNetProfit);
                sb.AppendLine();
            }

            FormatHelpers.SafeSetClipboard(sb.ToString());
            _services.ShowToast("Lista de Marketflip copiada para a área de transferência.");
        }

        private void ExportCsvDialog()
        {
            if (_allRows.Count == 0)
            {
                _services.ShowToast("Nenhum resultado para exportar.");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Salvar Oportunidades de Marketflip em CSV",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = "ao_toolbox_marketflip_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };

            if (dlg.ShowDialog(_services.OwnerWindow) == true)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Item_PT;Item_EN;ID;Qualidade;Cidade_Compra;Modo_Compra;Custo_Unitario;Mercado_Venda;Modo_Venda;Venda_Bruta;Receita_Liquida;Lucro_Liquido_Unit;ROI_Pct;Saltos_Mapa;Zonas_Vermelhas;Max_Unidades_Banca;Volume_Diario_7d;Preco_Medio_7d;Confianca");
                for (int i = 0; i < _allRows.Count; i++)
                {
                    OpportunityResult o = _allRows[i].Opp;
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "\"{0}\";\"{1}\";{2};{3};{4};{5};{6};{7};{8};{9};{10};{11};{12};{13};{14};{15};{16};{17};\"{18}\"",
                        o.NamePt.Replace("\"", "\"\""),
                        o.NameEn.Replace("\"", "\"\""),
                        o.ItemId, o.BuyQualityName, o.OriginCity, o.BuyMethodLabel,
                        o.UnitBuyCost, o.DestMarket, o.SellMethodLabel, o.RawSellPrice,
                        o.UnitNetRevenue, o.UnitNetProfit, o.RoiPercent, o.TotalJumps, o.RedZonesToCross,
                        o.MaxAffordableUnits, o.AvgDailyVolume, o.AvgPrice7d, o.ConfidenceLabel);
                    sb.AppendLine();
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                _services.ShowToast("CSV salvo: " + Path.GetFileName(dlg.FileName));
            }
        }

        private AnalyzeRequest BuildRequestFromControls(bool forceRefresh)
        {
            long budget = FormatHelpers.ParseLongDigits(_txtBudget.Text, 1500000L);
            double minRoi;
            if (!double.TryParse((_txtMinRoi.Text ?? "10").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out minRoi))
                minRoi = 10.0;
            long minProf = FormatHelpers.ParseLongDigits(_txtMinProfit.Text, 1500L);

            List<string> origins = _originChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            if (origins.Count == 0) origins.Add("Martlock");

            List<string> dests = _destChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            if (dests.Count == 0) dests.Add("Black Market");

            List<string> cats = _catChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            List<int> tiers = _tierChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            List<int> enchs = _enchChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();
            List<int> quals = _qualChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToList();

            string origPreset = GetComboVal(_cmbOriginPreset);
            string destPreset = GetComboVal(_cmbDestPreset);

            return new AnalyzeRequest
            {
                Budget = budget,
                HasPremium = _chkPremium.IsChecked == true,
                OnlyAffordable = _chkOnlyAffordable.IsChecked == true,
                OriginPreset = origPreset,
                DestPreset = destPreset,
                SameCityOnly = string.Equals(destPreset, "same_city", StringComparison.OrdinalIgnoreCase),
                AllowSameCityFlip = _chkAllowSameCity.IsChecked == true || string.Equals(destPreset, "same_city", StringComparison.OrdinalIgnoreCase),
                RouteMode = GetComboVal(_cmbRouteMode),
                BuyMode = GetComboVal(_cmbBuyMode),
                SellMode = GetComboVal(_cmbSellMode),
                OriginCities = origins.ToArray(),
                DestMarkets = dests.ToArray(),
                Categories = cats.ToArray(),
                Tiers = tiers.Count > 0 ? tiers.ToArray() : new int[] { 4, 5, 6, 7, 8 },
                Enchants = enchs.Count > 0 ? enchs.ToArray() : new int[] { 0, 1, 2, 3 },
                Qualities = quals.Count > 0 ? quals.ToArray() : new int[] { 1, 2, 3 },
                MaxAgeHours = double.Parse(GetComboVal(_cmbMaxAge), CultureInfo.InvariantCulture),
                MaxBudgetSharePercent = double.Parse(GetComboVal(_cmbMaxShare), CultureInfo.InvariantCulture),
                MinRoiPercent = minRoi,
                MinProfitPerUnit = minProf,
                ForceRefresh = forceRefresh
            };
        }

        private void ApplySettingsToControls(AnalyzeRequest s)
        {
            if (s == null) return;
            _suppressPresetSync = true;
            try
            {
                _txtBudget.Text = s.Budget.ToString("N0", FormatHelpers.PtBr);
                _chkPremium.IsChecked = s.HasPremium;
                UpdatePremiumHint();
                _chkOnlyAffordable.IsChecked = s.OnlyAffordable;
                _chkAllowSameCity.IsChecked = s.AllowSameCityFlip;

                SelectComboVal(_cmbOriginPreset, string.IsNullOrEmpty(s.OriginPreset) ? "selected_royals" : s.OriginPreset);
                SelectComboVal(_cmbDestPreset, string.IsNullOrEmpty(s.DestPreset) ? "all_markets" : s.DestPreset);
                SelectComboVal(_cmbRouteMode, s.RouteMode);
                SelectComboVal(_cmbBuyMode, s.BuyMode);
                SelectComboVal(_cmbSellMode, s.SellMode);
                SelectComboVal(_cmbMaxAge, ((int)Math.Round(s.MaxAgeHours)).ToString(CultureInfo.InvariantCulture));
                SelectComboVal(_cmbMaxShare, ((int)Math.Round(s.MaxBudgetSharePercent)).ToString(CultureInfo.InvariantCulture));

                _txtMinRoi.Text = s.MinRoiPercent.ToString("0.#", FormatHelpers.PtBr);
                _txtMinProfit.Text = s.MinProfitPerUnit.ToString(CultureInfo.InvariantCulture);

                if (s.OriginCities != null && s.OriginCities.Length > 0)
                {
                    HashSet<string> set = new HashSet<string>(s.OriginCities, StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<string, CheckBox> kv in _originChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
                if (s.DestMarkets != null && s.DestMarkets.Length > 0)
                {
                    HashSet<string> set = new HashSet<string>(s.DestMarkets, StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<string, CheckBox> kv in _destChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
                if (s.Categories != null && s.Categories.Length > 0)
                {
                    HashSet<string> set = new HashSet<string>(s.Categories, StringComparer.OrdinalIgnoreCase);
                    foreach (KeyValuePair<string, CheckBox> kv in _catChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
                if (s.Tiers != null && s.Tiers.Length > 0)
                {
                    HashSet<int> set = new HashSet<int>(s.Tiers);
                    foreach (KeyValuePair<int, CheckBox> kv in _tierChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
                if (s.Enchants != null && s.Enchants.Length > 0)
                {
                    HashSet<int> set = new HashSet<int>(s.Enchants);
                    foreach (KeyValuePair<int, CheckBox> kv in _enchChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
                if (s.Qualities != null && s.Qualities.Length > 0)
                {
                    HashSet<int> set = new HashSet<int>(s.Qualities);
                    foreach (KeyValuePair<int, CheckBox> kv in _qualChecks) kv.Value.IsChecked = set.Contains(kv.Key);
                }
            }
            finally
            {
                _suppressPresetSync = false;
            }
        }

        private void UpdatePremiumHint()
        {
            if (_chkPremium.IsChecked == true)
            {
                _lblTaxHint.Text = "Imposto de venda reduzido: 4%";
                _lblTaxHint.Foreground = UiTheme.GreenBrush;
            }
            else
            {
                _lblTaxHint.Text = "Sem Premium — Imposto padrão: 8%";
                _lblTaxHint.Foreground = UiTheme.WarnBrush;
            }
        }

        private Border BuildRouteKpiCardWithMapButton()
        {
            Border card = new Border
            {
                Background = UiTheme.BrushHex("#1C1810"),
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 10, 14, 10)
            };

            StackPanel sp = new StackPanel();
            DockPanel topRow = new DockPanel();
            Button btnMap = new Button
            {
                Content = "🗺 Ver Mapa →",
                Style = (Style)Resources["MiniButton"],
                Foreground = UiTheme.GoldBrush,
                BorderBrush = UiTheme.GoldDarkBrush,
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                ToolTip = "Visualizar o caminho oficial de mapas desta rota no Mapa Interativo"
            };
            btnMap.Click += (s, e) => OpenPlanInInteractiveMap(_activeCityPlan);
            DockPanel.SetDock(btnMap, Dock.Right);
            topRow.Children.Add(btnMap);

            topRow.Children.Add(new TextBlock
            {
                Text = "ROTA SELECIONADA",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(topRow);

            _kpiRoute = new TextBlock
            {
                Text = "—",
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 3, 0, 2),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _kpiRouteSub = new TextBlock
            {
                Text = "Aguardando leitura...",
                FontSize = 11,
                Foreground = UiTheme.TextMutedBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            sp.Children.Add(_kpiRoute);
            sp.Children.Add(_kpiRouteSub);
            card.Child = sp;
            return card;
        }

        private void OpenSingleOpportunityInMap(OpportunityResult opp)
        {
            if (opp == null) return;
            string destPhys = MarketAnalyzer.GetPhysicalCityForMarket(opp.DestMarket);
            bool safeRoute = opp.RedZonesToCross == 0 && !string.Equals(destPhys, "Caerleon", StringComparison.OrdinalIgnoreCase);

            RoutePlanRequest req = new RoutePlanRequest
            {
                OriginCity = opp.OriginCity,
                DestinationCity = destPhys,
                PreferredStrategy = safeRoute ? "safe_only" : "underway",
                CargoValueSilver = Math.Max(opp.UnitBuyCost, FormatHelpers.ParseLongDigits(_txtBudget.Text, 1500000L)),
                ExpectedProfitSilver = opp.UnitNetProfit,
                CargoUnits = 1,
                DistinctItems = 1,
                SourceModuleId = _moduleId,
                SourceTitle = string.Format("Marketflip • {0}: {1} → {2}", opp.NamePt, opp.OriginCity, opp.DestMarketLabel)
            };
            _services.OpenRouteInMap(req);
        }

        private void OpenPlanInInteractiveMap(CityPlanSummary plan)
        {
            RoutePlanRequest req = new RoutePlanRequest();
            req.SourceModuleId = _moduleId;

            long fallbackBudget = FormatHelpers.ParseLongDigits(_txtBudget.Text, 1500000L);

            if (plan != null && plan.Items != null && plan.Items.Count > 0)
            {
                List<string> origins = new List<string>();
                List<string> dests = new List<string>();
                for (int i = 0; i < plan.Items.Count; i++)
                {
                    OpportunityResult o = plan.Items[i].Opportunity;
                    if (o == null) continue;
                    if (!string.IsNullOrEmpty(o.OriginCity) && !origins.Any(x => string.Equals(x, o.OriginCity, StringComparison.OrdinalIgnoreCase)))
                        origins.Add(o.OriginCity);

                    string physDest = MarketAnalyzer.GetPhysicalCityForMarket(o.DestMarket);
                    if (!string.IsNullOrEmpty(physDest) && !dests.Any(x => string.Equals(x, physDest, StringComparison.OrdinalIgnoreCase)))
                        dests.Add(physDest);
                }

                string mainDest = !string.IsNullOrEmpty(plan.PrimaryDestMarket)
                    ? MarketAnalyzer.GetPhysicalCityForMarket(plan.PrimaryDestMarket)
                    : (dests.Count > 0 ? dests[0] : "Caerleon");

                req.OriginCity = origins.Count > 0 ? origins[0] : (!string.IsNullOrEmpty(plan.PrimaryOriginCity) ? plan.PrimaryOriginCity : "Martlock");
                for (int i = 1; i < origins.Count; i++)
                {
                    if (!string.Equals(origins[i], mainDest, StringComparison.OrdinalIgnoreCase))
                        req.Waypoints.Add(origins[i]);
                }
                for (int i = 0; i < dests.Count; i++)
                {
                    if (!string.Equals(dests[i], mainDest, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(dests[i], req.OriginCity, StringComparison.OrdinalIgnoreCase) &&
                        !req.Waypoints.Any(w => string.Equals(w, dests[i], StringComparison.OrdinalIgnoreCase)))
                    {
                        req.Waypoints.Add(dests[i]);
                    }
                }

                req.DestinationCity = mainDest;
                bool isSafe = plan.RedZones == 0 && !string.Equals(mainDest, "Caerleon", StringComparison.OrdinalIgnoreCase);
                req.PreferredStrategy = isSafe ? "safe_only" : "underway";
                req.CargoValueSilver = plan.TotalInvested > 0 ? plan.TotalInvested : fallbackBudget;
                req.ExpectedProfitSilver = plan.ExpectedNetProfit;
                req.CargoUnits = plan.TotalUnits;
                req.DistinctItems = plan.DistinctItems;
                req.SourceTitle = "Marketflip • " + plan.City;
            }
            else
            {
                string defaultOrigin = "Martlock";
                foreach (KeyValuePair<string, CheckBox> kv in _originChecks)
                {
                    if (kv.Value.IsChecked == true) { defaultOrigin = kv.Key; break; }
                }
                string defaultDest = "Caerleon";
                foreach (KeyValuePair<string, CheckBox> kv in _destChecks)
                {
                    if (kv.Value.IsChecked == true) { defaultDest = MarketAnalyzer.GetPhysicalCityForMarket(kv.Key); break; }
                }

                req.OriginCity = defaultOrigin;
                req.DestinationCity = defaultDest;
                req.PreferredStrategy = string.Equals(defaultDest, "Caerleon", StringComparison.OrdinalIgnoreCase) ? "underway" : "safe_only";
                req.CargoValueSilver = fallbackBudget;
                req.SourceTitle = string.Format("Marketflip • {0} → {1}", defaultOrigin, defaultDest);
            }

            _services.OpenRouteInMap(req);
        }

        private void FormatBudgetTextBox()
        {
            long val = FormatHelpers.ParseLongDigits(_txtBudget.Text, 0L);
            _txtBudget.Text = val.ToString("N0", FormatHelpers.PtBr);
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

        private static TextBlock CreateLabel(string text, double topMargin = 0)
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
            return new TextBlock { Text = text, FontSize = 11, Foreground = UiTheme.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) };
        }

        private static ComboBox CreateCombo(ComboOption[] options, int defaultIdx)
        {
            ComboBox cb = new ComboBox();
            for (int i = 0; i < options.Length; i++) cb.Items.Add(options[i]);
            cb.SelectedIndex = defaultIdx;
            return cb;
        }

        private static string GetComboVal(ComboBox cb)
        {
            ComboOption opt = cb.SelectedItem as ComboOption;
            return opt != null ? opt.Value : "";
        }

        private static void SelectComboVal(ComboBox cb, string val)
        {
            if (string.IsNullOrEmpty(val)) return;
            for (int i = 0; i < cb.Items.Count; i++)
            {
                ComboOption opt = cb.Items[i] as ComboOption;
                if (opt != null && string.Equals(opt.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
