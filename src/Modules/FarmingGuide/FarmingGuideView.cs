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

namespace AOToolbox.Modules.FarmingGuide
{
    public class FarmComboOpt
    {
        public string Value { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public class FarmingGuideView : UserControl
    {
        private readonly AppServices _services;
        private readonly FarmingEngine _engine;
        private readonly string _moduleId;

        private ColumnDefinition _sidebarCol;
        private Border _sidebarBorder;
        private Button _btnToggleSidebar;
        private bool _sidebarVisible = true;

        private ComboBox _cmbCity;
        private TextBox _txtPlots;
        private CheckBox _chkPremium;
        private CheckBox _chkUseFocus;
        private TextBox _txtAvailFocus;
        private TextBox _txtMastery;
        private TextBox _txtSpec;
        private TextBlock _lblFocusCostHint;
        private ComboBox _cmbSellMode;

        private Button _btnCalculate;
        private Button _btnForce;
        private ProgressBar _progress;
        private TextBlock _lblStatus;

        private TextBlock _kpiBestCrop;
        private TextBlock _kpiBestCropSub;
        private TextBlock _kpiDailyCropProfit;
        private TextBlock _kpiDailyCropSub;
        private TextBlock _kpiBestAnimal;
        private TextBlock _kpiBestAnimalSub;
        private TextBlock _kpiMonthlyBest;
        private TextBlock _kpiMonthlySub;

        private TabControl _tabs;
        private TabItem _tabCrops;
        private TabItem _tabAnimals;
        private TabItem _tabGuides;

        private TextBox _txtSearchCrops;
        private TextBox _txtSearchAnimals;
        private DataGrid _gridCrops;
        private DataGrid _gridAnimals;

        private TextBox _txtIslandInvestCost;
        private TextBlock _lblPaybackResult;
        private long _bestDailyOverall;

        private List<FarmCalcRow> _allCropRows = new List<FarmCalcRow>();
        private List<FarmCalcRow> _allAnimalRows = new List<FarmCalcRow>();
        private readonly ObservableCollection<FarmCalcRow> _cropRows = new ObservableCollection<FarmCalcRow>();
        private readonly ObservableCollection<FarmCalcRow> _animalRows = new ObservableCollection<FarmCalcRow>();
        private bool _isBusy;
        private bool _autoLoaded;

        public FarmingGuideView(AppServices services, FarmingEngine engine, string moduleId)
        {
            _services = services;
            _engine = engine;
            _moduleId = moduleId;

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());
            BuildLayout();
            ApplySettings(_services.Settings.Load<FarmingSettings>(_moduleId));
            UpdateFocusHint();

            Loaded += async (s, e) =>
            {
                if (!_autoLoaded)
                {
                    _autoLoaded = true;
                    await RunScanAsync(false);
                }
            };
        }

        public void TriggerScan(bool forceLive)
        {
            var unused = RunScanAsync(forceLive);
        }

        public void FocusSearch()
        {
            if (_tabs != null && _tabs.SelectedItem == _tabAnimals && _txtSearchAnimals != null)
            {
                _txtSearchAnimals.Focus();
            }
            else if (_txtSearchCrops != null)
            {
                if (_tabs != null) _tabs.SelectedItem = _tabCrops;
                _txtSearchCrops.Focus();
            }
        }

        public void SaveCurrentSettings()
        {
            _services.Settings.Save(_moduleId, ReadSettings());
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Background = UiTheme.BgDarkBrush };
            _sidebarCol = new ColumnDefinition { Width = new GridLength(332) };
            root.ColumnDefinitions.Add(_sidebarCol);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _sidebarBorder = BuildSidebar();
            Grid.SetColumn(_sidebarBorder, 0);
            root.Children.Add(_sidebarBorder);

            Grid main = BuildRightMain();
            Grid.SetColumn(main, 1);
            root.Children.Add(main);

            Content = root;
        }

        private Border BuildSidebar()
        {
            Border b = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 1, 0)
            };

            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(12, 12, 12, 12)
            };
            StackPanel form = new StackPanel();

            // 1. Island City & Plots
            Border c1 = CreateCard();
            StackPanel s1 = new StackPanel();
            s1.Children.Add(CreateLabel("Localização da Ilha e Terrenos"));

            s1.Children.Add(CreateSubLabel("Cidade da sua Ilha (Bônus +10%):"));
            _cmbCity = CreateCombo(new FarmComboOpt[]
            {
                new FarmComboOpt { Value = "best_auto", Label = "Melhor Cidade Ideal p/ Cada Item (+10%)" },
                new FarmComboOpt { Value = "Lymhurst", Label = "Lymhurst (Cenoura, Abóbora, Bardana, Ganso)" },
                new FarmComboOpt { Value = "Bridgewatch", Label = "Bridgewatch (Feijão, Milho, Cardo, Cabra)" },
                new FarmComboOpt { Value = "Martlock", Label = "Martlock (Trigo, Batata, Dedaleira, Vaca)" },
                new FarmComboOpt { Value = "Thetford", Label = "Thetford (Repolho, Agárico, Verbasco, Porco)" },
                new FarmComboOpt { Value = "Fort Sterling", Label = "Fort Sterling (Nabo, Mil-folhas, Galinha, Ovelha)" },
                new FarmComboOpt { Value = "Brecilien", Label = "Brecilien (+10% em Todas as Hortas)" },
                new FarmComboOpt { Value = "Caerleon", Label = "Caerleon (Ervas selecionadas)" }
            }, 0);
            _cmbCity.Margin = new Thickness(0, 0, 0, 10);
            s1.Children.Add(_cmbCity);

            s1.Children.Add(CreateSubLabel("Quantidade de Terrenos Agrícolas (9 slots cada):"));
            _txtPlots = new TextBox
            {
                Text = "16",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _txtPlots.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await RunScanAsync(false); };
            s1.Children.Add(_txtPlots);

            WrapPanel plotBtns = new WrapPanel { Margin = new Thickness(0, 7, 0, 8) };
            int[] pCounts = new int[] { 5, 11, 16, 32, 48 };
            string[] pNames = new string[] { "5 (Nv.4)", "11 (Nv.5)", "16 (1 Ilha)", "32 (2 Ilhas)", "48 (3 Ilhas)" };
            for (int i = 0; i < pCounts.Length; i++)
            {
                int cnt = pCounts[i];
                Button pb = new Button { Content = pNames[i], Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 4) };
                pb.Click += async (s, e) =>
                {
                    _txtPlots.Text = cnt.ToString(CultureInfo.InvariantCulture);
                    if (_allCropRows.Count > 0) await RunScanAsync(false);
                };
                plotBtns.Children.Add(pb);
            }
            s1.Children.Add(plotBtns);

            _chkPremium = new CheckBox
            {
                Content = "Conta com Premium (+100% colheita / 22h)",
                IsChecked = true,
                FontWeight = FontWeights.SemiBold
            };
            s1.Children.Add(_chkPremium);
            c1.Child = s1;
            form.Children.Add(c1);

            // 2. Focus & Specialization
            Border c2 = CreateCard();
            StackPanel s2 = new StackPanel();
            _chkUseFocus = new CheckBox
            {
                Content = "Regar / Nutrir usando Foco Diário",
                IsChecked = true,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _chkUseFocus.Checked += (s, e) => UpdateFocusHint();
            _chkUseFocus.Unchecked += (s, e) => UpdateFocusHint();
            s2.Children.Add(_chkUseFocus);

            Grid fGrid = new Grid { Margin = new Thickness(0, 8, 0, 6) };
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel colF = new StackPanel();
            colF.Children.Add(CreateSubLabel("Foco Diário"));
            _txtAvailFocus = new TextBox { Text = "10000" };
            colF.Children.Add(_txtAvailFocus);
            Grid.SetColumn(colF, 0); fGrid.Children.Add(colF);

            StackPanel colM = new StackPanel();
            colM.Children.Add(CreateSubLabel("Maestria (0-100)"));
            _txtMastery = new TextBox { Text = "50" };
            _txtMastery.TextChanged += (s, e) => UpdateFocusHint();
            colM.Children.Add(_txtMastery);
            Grid.SetColumn(colM, 2); fGrid.Children.Add(colM);

            StackPanel colS = new StackPanel();
            colS.Children.Add(CreateSubLabel("Spec (0-100)"));
            _txtSpec = new TextBox { Text = "50" };
            _txtSpec.TextChanged += (s, e) => UpdateFocusHint();
            colS.Children.Add(_txtSpec);
            Grid.SetColumn(colS, 4); fGrid.Children.Add(colS);
            s2.Children.Add(fGrid);

            WrapPanel fPresets = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            Button b0 = new Button { Content = "0/0", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 0) };
            b0.Click += (s, e) => { _txtMastery.Text = "0"; _txtSpec.Text = "0"; UpdateFocusHint(); };
            Button b50 = new Button { Content = "50/50", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 0) };
            b50.Click += (s, e) => { _txtMastery.Text = "50"; _txtSpec.Text = "50"; UpdateFocusHint(); };
            Button b100 = new Button { Content = "Full 100/100", Style = (Style)Resources["MiniButton"] };
            b100.Click += (s, e) => { _txtMastery.Text = "100"; _txtSpec.Text = "100"; UpdateFocusHint(); };
            fPresets.Children.Add(b0); fPresets.Children.Add(b50); fPresets.Children.Add(b100);
            s2.Children.Add(fPresets);

            _lblFocusCostHint = new TextBlock
            {
                Text = "",
                FontSize = 11,
                Foreground = UiTheme.GreenBrush,
                TextWrapping = TextWrapping.Wrap
            };
            s2.Children.Add(_lblFocusCostHint);
            c2.Child = s2;
            form.Children.Add(c2);

            // 3. Collapsible: Sale Mode & Payback Simulator
            StackPanel s3 = new StackPanel();
            s3.Children.Add(CreateSubLabel("Modo de Venda da Colheita:"));
            _cmbSellMode = CreateCombo(new FarmComboOpt[]
            {
                new FarmComboOpt { Value = "order", Label = "Pedido de Venda (-1 prata)" },
                new FarmComboOpt { Value = "instant", Label = "Venda Instantânea (Buy Order)" }
            }, 0);
            _cmbSellMode.Margin = new Thickness(0, 0, 0, 10);
            s3.Children.Add(_cmbSellMode);

            s3.Children.Add(CreateSubLabel("Simular Payback de Compra/Upgrade da Ilha:"));
            _txtIslandInvestCost = new TextBox { Text = "6.500.000" };
            _txtIslandInvestCost.LostFocus += (s, e) =>
            {
                long c = FormatHelpers.ParseLongDigits(_txtIslandInvestCost.Text, 6500000L);
                _txtIslandInvestCost.Text = c.ToString("N0", FormatHelpers.PtBr);
                UpdatePaybackLabel();
            };
            _txtIslandInvestCost.TextChanged += (s, e) => UpdatePaybackLabel();
            s3.Children.Add(_txtIslandInvestCost);

            _lblPaybackResult = new TextBlock
            {
                Text = "Calcule as fazendas para ver em quantos dias sua ilha se paga.",
                FontSize = 11,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 5, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            s3.Children.Add(_lblPaybackResult);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Venda e Calculadora de Payback",
                "Tipo de ordem e retorno do custo de upgrade da ilha",
                s3,
                true));

            sv.Content = form;
            Grid.SetRow(sv, 0);
            g.Children.Add(sv);

            Border bottom = new Border
            {
                Padding = new Thickness(12, 10, 12, 12),
                Background = UiTheme.BrushHex("#0E131C"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            StackPanel btns = new StackPanel();
            _btnCalculate = new Button { Content = "Calcular Lucro das Fazendas", Style = (Style)Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 6) };
            _btnCalculate.Click += async (s, e) => await RunScanAsync(false);
            _btnForce = new Button { Content = "Atualizar Preços ao Vivo (F5)", Style = (Style)Resources["SecondaryButton"] };
            _btnForce.Click += async (s, e) => await RunScanAsync(true);
            btns.Children.Add(_btnCalculate);
            btns.Children.Add(_btnForce);
            bottom.Child = btns;
            Grid.SetRow(bottom, 1);
            g.Children.Add(bottom);

            b.Child = g;
            return b;
        }

        private Grid BuildRightMain()
        {
            Grid right = new Grid { Margin = new Thickness(16, 10, 16, 14) };
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel metaBar = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _btnToggleSidebar = new Button
            {
                Content = "◀ Ocultar Filtros",
                Style = (Style)Resources["MiniButton"],
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 10, 0)
            };
            _btnToggleSidebar.Click += (s, e) =>
            {
                _sidebarVisible = !_sidebarVisible;
                _sidebarBorder.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
                _sidebarCol.Width = _sidebarVisible ? new GridLength(332) : new GridLength(0);
                _btnToggleSidebar.Content = _sidebarVisible ? "◀ Ocultar Filtros" : "▶ Mostrar Filtros";
            };
            DockPanel.SetDock(_btnToggleSidebar, Dock.Left);
            metaBar.Children.Add(_btnToggleSidebar);

            _lblStatus = new TextBlock
            {
                Text = "Hortas, Ervas, Criação de Animais e Guias • Clique em qualquer cabeçalho para ordenar (A–Z / Z–A).",
                FontSize = 11.5,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            metaBar.Children.Add(_lblStatus);
            Grid.SetRow(metaBar, 0);
            right.Children.Add(metaBar);

            _progress = new ProgressBar
            {
                Height = 3,
                IsIndeterminate = true,
                Foreground = UiTheme.GoldBrush,
                Background = UiTheme.BgInputBrush,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_progress, 1);
            right.Children.Add(_progress);

            Grid kpis = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            for (int c = 0; c < 4; c++)
            {
                kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 3) kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }
            Border k1 = UiControls.CreateKpiCard("MELHOR HORTA / ERVA", out _kpiBestCrop, out _kpiBestCropSub, UiTheme.GoldBrush, false);
            Border k2 = UiControls.CreateKpiCard("LUCRO DIÁRIO (SUA ILHA)", out _kpiDailyCropProfit, out _kpiDailyCropSub, UiTheme.GreenBrush, true);
            Border k3 = UiControls.CreateKpiCard("MELHOR PASTO ANIMAL", out _kpiBestAnimal, out _kpiBestAnimalSub, Brushes.White, false);
            Border k4 = UiControls.CreateKpiCard("PROJEÇÃO MENSAL (30 DIAS)", out _kpiMonthlyBest, out _kpiMonthlySub, UiTheme.BlueBrush, false);
            Grid.SetColumn(k1, 0); kpis.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpis.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpis.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpis.Children.Add(k4);
            Grid.SetRow(kpis, 2);
            right.Children.Add(kpis);

            _tabs = new TabControl();

            // Tab 1: Crops & Herbs
            _tabCrops = new TabItem { Header = "Hortas & Jardins de Ervas (0)" };
            _tabCrops.Content = BuildTabWithToolbar(_cropRows, true, out _txtSearchCrops, out _gridCrops);
            _tabs.Items.Add(_tabCrops);

            // Tab 2: Animals
            _tabAnimals = new TabItem { Header = "Criação de Animais: Ovos, Leite & Abate (0)" };
            _tabAnimals.Content = BuildTabWithToolbar(_animalRows, false, out _txtSearchAnimals, out _gridAnimals);
            _tabs.Items.Add(_tabAnimals);

            // Tab 3: Guides
            _tabGuides = new TabItem { Header = "Guias Completos de Ilhas & Fazendas" };
            _tabGuides.Content = BuildInteractiveGuidesView();
            _tabs.Items.Add(_tabGuides);

            Grid.SetRow(_tabs, 3);
            right.Children.Add(_tabs);

            return right;
        }

        private Grid BuildTabWithToolbar(
            ObservableCollection<FarmCalcRow> boundRows,
            bool isCrops,
            out TextBox searchBoxOut,
            out DataGrid gridOut)
        {
            Grid container = new Grid { Margin = new Thickness(10) };
            container.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            container.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid toolbar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border sbBorder = UiControls.CreateSearchBox(
                isCrops ? "Buscar planta, erva ou cidade (ex: Cenoura, Abóbora, Martlock)..." : "Buscar animal, produto ou cidade (ex: Galinha, Leite, Porco)...",
                out searchBoxOut);
            TextBox capturedSearch = searchBoxOut;
            capturedSearch.TextChanged += (s, e) => RefreshFilteredRows(isCrops);
            sbBorder.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(sbBorder, 0);
            toolbar.Children.Add(sbBorder);

            DataGrid dg = BuildFarmDataGrid(boundRows);
            gridOut = dg;

            StackPanel azStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
            Button bAz = new Button { Content = "A→Z", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
            bAz.Click += (s, e) => UiControls.ApplyColumnSort(dg, "TitlePt", ListSortDirection.Ascending);
            Button bZa = new Button { Content = "Z→A", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5) };
            bZa.Click += (s, e) => UiControls.ApplyColumnSort(dg, "TitlePt", ListSortDirection.Descending);
            azStack.Children.Add(bAz);
            azStack.Children.Add(bZa);
            Grid.SetColumn(azStack, 1);
            toolbar.Children.Add(azStack);

            Button btnCsv = new Button { Content = "Exportar CSV", Style = (Style)Resources["SecondaryButton"] };
            btnCsv.Click += (s, e) => ExportCsv(boundRows, isCrops ? "hortas_ervas" : "animais_pastos");
            Grid.SetColumn(btnCsv, 2);
            toolbar.Children.Add(btnCsv);

            Grid.SetRow(toolbar, 0);
            container.Children.Add(toolbar);

            Grid.SetRow(dg, 1);
            container.Children.Add(dg);
            return container;
        }

        private DataGrid BuildFarmDataGrid(ObservableCollection<FarmCalcRow> source)
        {
            DataGrid dg = new DataGrid { ItemsSource = source, IsReadOnly = true };
            dg.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                Button btn = e.OriginalSource as Button;
                if (btn != null && Equals(btn.Tag, "CopyItem"))
                {
                    FarmCalcRow r = btn.DataContext as FarmCalcRow;
                    if (r != null)
                    {
                        string clean = r.TitlePt;
                        int arrow = clean.IndexOf('→');
                        if (arrow >= 0) clean = clean.Substring(arrow + 1).Trim();
                        FormatHelpers.SafeSetClipboard(clean);
                        _services.ShowToast("Copiado: \"" + clean + "\"");
                    }
                }
            }));

            dg.Columns.Add(UiControls.CreateColumn("CULTIVO / CRIAÇÃO", "TitlePt", new DataGridLength(1.85, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Border Width='38' Height='38' CornerRadius='6' Background='#0B0F15' BorderBrush='#243044' BorderThickness='1' Margin='0,0,9,0'>
                            <Image Source='{Binding Icon.Source}' Width='34' Height='34'/>
                        </Border>
                        <StackPanel VerticalAlignment='Center'>
                            <TextBlock Text='{Binding TitlePt}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                <TextBlock Text='{Binding KindLabel}' FontSize='10.5' Foreground='#8B9BB4' VerticalAlignment='Center' Margin='0,0,7,0'/>
                                <Button Content='Copiar Nome' Tag='CopyItem' Style='{DynamicResource MiniButton}'/>
                            </StackPanel>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CIDADE ILHA", "ChosenCity", new DataGridLength(125), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding ChosenCity}' FontWeight='SemiBold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding Tier, StringFormat=Tier {0}}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("PRODUÇÃO / TERR.", "AvgUnitsPerPlot", new DataGridLength(128), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding HarvestText}' FontWeight='SemiBold' FontSize='12' Foreground='#F1F5F9'/>
                        <TextBlock Text='{Binding HarvestPriceSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("SEMENTES / RAÇÃO", "SeedOrFeedCostPerPlot", new DataGridLength(1.55, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding CostBreakdownLabel}' FontSize='11' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO / TERRENO", "NetProfitPerPlot", new DataGridLength(116), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding ProfitPerPlotText}' FontWeight='Bold' FontSize='12.5' Foreground='#86EFAC'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO DIÁRIO TOTAL", "DailyTotalProfit", new DataGridLength(148), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding DailyTotalText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                        <TextBlock Text='{Binding MonthlySubText}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("PRATA / FOCO", "SilverPerFocus", new DataGridLength(122), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding FocusEfficiencyText}' FontWeight='Bold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding FocusUsedSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            return dg;
        }

        private FrameworkElement BuildInteractiveGuidesView()
        {
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(14)
            };
            StackPanel stack = new StackPanel { MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };

            stack.Children.Add(BuildGuideCard(
                "1. Tabela Oficial de Bônus de Fazendas por Cidade (+10% de Rendimento)",
                "Ter sua ilha na cidade correspondente concede +10% extras na colheita da planta ou no produto animal (sem custo extra de semente ou ração):\n\n" +
                "• Lymhurst: Cenoura (T1), Abóbora (T8), Bardana Dentada (Erva T4), Ovos de Ganso e Carne de Ganso\n" +
                "• Bridgewatch: Feijão (T2), Milho (T7), Cardo-Dragão (Erva T5), Leite de Cabra e Carne de Cabra\n" +
                "• Martlock: Trigo (T3), Batata (T6), Dedaleira Ilusória (Erva T6), Leite de Vaca e Carne Bovina\n" +
                "• Thetford: Repolho (T5), Agárico Arcano (Erva T2), Verbasco (Erva T7) e Carne de Porco\n" +
                "• Fort Sterling: Nabo (T4), Mil-folhas (Erva T8), Ovos de Galinha, Leite de Ovelha, Carne de Frango e Carneiro\n" +
                "• Brecilien: Concede +10% em TODAS as plantações de Horta (Cenoura até Abóbora)."));

            stack.Children.Add(BuildGuideCard(
                "2. Regar com Foco vs. Plantar Sem Foco — Como Escalar Várias Ilhas",
                "• Sem especialização (0/0), regar 1 semente custa 1.000 de Foco (9.000 por terreno de 9 espaços).\n" +
                "• Com Maestria 100 e Especialização 100, o custo cai para 125 de Foco por semente (1.125 por terreno = até 80 sementes regadas por dia com 10.000 de Foco).\n" +
                "• Estratégia Avançada: Sementes T6–T8 (Batata = 86,7%, Milho = 91,1%, Abóbora = 93,3%) já devolvem quase todas as sementes mesmo sem regar. Muitos jogadores plantam T6–T8 sem gastar foco em vários terrenos e reservam o Foco diário para as abas de Refino ou Crafting."));

            stack.Children.Add(BuildGuideCard(
                "3. Criação de Animais no Pasto e Regra da Comida Favorita (-50% Ração)",
                "• Alimentar o animal com sua comida favorita corta o consumo pela metade: de 18 para 9 unidades a cada 22h:\n" +
                "  Galinhas (T3) → Trigo   |   Cabras (T4) → Nabo   |   Gansos (T5) → Repolho\n" +
                "  Ovelhas (T6) → Batata   |   Porcos (T7) → Milho   |   Vacas (T8) → Abóbora\n" +
                "• Leite/Ovos vs. Abate: Animais mantidos para Leite e Ovos permanecem vivos indefinidamente (zero gasto com reposição de filhotes e zero gasto de foco). Já no modo Abate (Carne Crua), o animal vira carne no Açougue e depende da taxa de retorno de cria."));

            stack.Children.Add(BuildGuideCard(
                "4. Importância do Premium e Expansão de Ilhas (Nível 1 a 6)",
                "• Sempre opere fazendas em personagens com Premium ativo: o Premium dobra a colheita (de 4,5 para 9,0 plantas por semente) e reduz o ciclo animal de 44h para 22h.\n" +
                "• Uma ilha pessoal Nível 6 comporta até 16 terrenos agrícolas (144 slots). Use o simulador de Payback na barra lateral esquerda para verificar em quantos dias o lucro diário paga o investimento de compra ou expansão da ilha."));

            sv.Content = stack;
            return sv;
        }

        private Border BuildGuideCard(string title, string body)
        {
            Border b = CreateCard();
            b.Padding = new Thickness(16, 13, 16, 13);
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 0, 0, 7)
            });
            sp.Children.Add(new TextBlock
            {
                Text = body,
                FontSize = 12.5,
                LineHeight = 20,
                Foreground = UiTheme.TextMainBrush,
                TextWrapping = TextWrapping.Wrap
            });
            b.Child = sp;
            return b;
        }

        private async Task RunScanAsync(bool forceRefresh)
        {
            if (_isBusy) return;
            _isBusy = true;

            FarmingSettings cfg = ReadSettings();
            _services.Settings.Save(_moduleId, cfg);

            _btnCalculate.IsEnabled = false;
            _btnForce.IsEnabled = false;
            _progress.Visibility = Visibility.Visible;
            _lblStatus.Text = "Consultando preços agrícolas no servidor Americas...";

            try
            {
                FarmingScanOutput res = await Task.Run(() => _engine.Calculate(cfg, forceRefresh));
                if (!res.Ok)
                {
                    MessageBox.Show(_services.OwnerWindow, "Erro ao consultar preços agrícolas:\n" + res.Error, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _allCropRows = res.CropHerbRows;
                _allAnimalRows = res.AnimalRows;
                RefreshFilteredRows(true);
                RefreshFilteredRows(false);

                FarmCalcRow topCrop = _allCropRows.FirstOrDefault();
                FarmCalcRow topAnim = _allAnimalRows.FirstOrDefault();
                UpdateKpis(cfg, topCrop, topAnim);
                UpdatePaybackLabel();

                _lblStatus.Text = string.Format(FormatHelpers.PtBr,
                    "Simulando {0} terrenos ({1} slots) em {2:0.00}s  •  {3}  •  Clique em qualquer coluna para ordenar (A–Z / Z–A)",
                    cfg.PlotCount, cfg.PlotCount * 9, res.ElapsedMs / 1000.0,
                    res.UsedCache ? "Cache recente (<2 min)" : "Dados ao vivo da API Americas");
            }
            finally
            {
                _progress.Visibility = Visibility.Collapsed;
                _btnCalculate.IsEnabled = true;
                _btnForce.IsEnabled = true;
                _isBusy = false;
            }
        }

        private void RefreshFilteredRows(bool crops)
        {
            if (crops)
            {
                _cropRows.Clear();
                string q = (_txtSearchCrops != null ? _txtSearchCrops.Text : "").Trim().ToLowerInvariant();
                for (int i = 0; i < _allCropRows.Count; i++)
                {
                    FarmCalcRow r = _allCropRows[i];
                    if (string.IsNullOrEmpty(q) ||
                        r.TitlePt.ToLowerInvariant().Contains(q) ||
                        r.ChosenCity.ToLowerInvariant().Contains(q) ||
                        r.KindLabel.ToLowerInvariant().Contains(q))
                    {
                        _cropRows.Add(r);
                    }
                }
                _tabCrops.Header = string.Format("Hortas & Jardins de Ervas ({0})", _cropRows.Count);
            }
            else
            {
                _animalRows.Clear();
                string q = (_txtSearchAnimals != null ? _txtSearchAnimals.Text : "").Trim().ToLowerInvariant();
                for (int i = 0; i < _allAnimalRows.Count; i++)
                {
                    FarmCalcRow r = _allAnimalRows[i];
                    if (string.IsNullOrEmpty(q) ||
                        r.TitlePt.ToLowerInvariant().Contains(q) ||
                        r.ChosenCity.ToLowerInvariant().Contains(q) ||
                        r.KindLabel.ToLowerInvariant().Contains(q))
                    {
                        _animalRows.Add(r);
                    }
                }
                _tabAnimals.Header = string.Format("Criação de Animais: Ovos, Leite & Abate ({0})", _animalRows.Count);
            }
        }

        private void ExportCsv(ObservableCollection<FarmCalcRow> rows, string suffix)
        {
            if (rows.Count == 0)
            {
                _services.ShowToast("Nenhum resultado para exportar.");
                return;
            }
            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Salvar Calculadora de Fazendas em CSV",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = "ao_toolbox_" + suffix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dlg.ShowDialog(_services.OwnerWindow) == true)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Cultivo_Criacao;Tipo;Tier;Cidade_Ilha;Producao_Terreno;Venda_Liquida_Unit;Lucro_Por_Terreno;Lucro_Diario_Total;Lucro_30_Dias;Prata_Por_Foco");
                for (int i = 0; i < rows.Count; i++)
                {
                    FarmCalcRow r = rows[i];
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "\"{0}\";\"{1}\";{2};{3};{4};{5};{6};{7};{8};{9}",
                        r.TitlePt.Replace("\"", "\"\""), r.KindLabel, r.Tier, r.ChosenCity,
                        r.AvgUnitsPerPlot, r.UnitNetSellPrice, r.NetProfitPerPlot,
                        r.DailyTotalProfit, r.MonthlyTotalProfit, Math.Round(r.SilverPerFocus, 1));
                    sb.AppendLine();
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                _services.ShowToast("CSV salvo: " + Path.GetFileName(dlg.FileName));
            }
        }

        private void UpdateKpis(FarmingSettings cfg, FarmCalcRow topCrop, FarmCalcRow topAnim)
        {
            if (topCrop != null)
            {
                _kpiBestCrop.Text = topCrop.TitlePt;
                _kpiBestCropSub.Text = string.Format("Ilha em {0}{1}", topCrop.ChosenCity, topCrop.HasCityBonus ? " (+10%)" : "");
                _kpiDailyCropProfit.Text = string.Format(FormatHelpers.PtBr, "{0:+0,0;-0,0;0} prata/dia", topCrop.DailyTotalProfit);
                _kpiDailyCropSub.Text = string.Format(FormatHelpers.PtBr, "Em {0} terrenos ({1:+0,0;-0,0;0}/terreno)", cfg.PlotCount, topCrop.NetProfitPerPlot);
            }
            else
            {
                _kpiBestCrop.Text = "—";
                _kpiDailyCropProfit.Text = "—";
            }

            if (topAnim != null)
            {
                _kpiBestAnimal.Text = topAnim.TitlePt;
                _kpiBestAnimalSub.Text = string.Format(FormatHelpers.PtBr, "{0:+0,0;-0,0;0}/dia em {1}", topAnim.DailyTotalProfit, topAnim.ChosenCity);
            }
            else
            {
                _kpiBestAnimal.Text = "—";
            }

            _bestDailyOverall = Math.Max(topCrop != null ? topCrop.DailyTotalProfit : 0L, topAnim != null ? topAnim.DailyTotalProfit : 0L);
            long bestMonthly = _bestDailyOverall * 30L;
            _kpiMonthlyBest.Text = string.Format(FormatHelpers.PtBr, "{0:+0,0;-0,0;0} prata", bestMonthly);
            _kpiMonthlySub.Text = "Estimativa de 30 ciclos diários";
        }

        private void UpdatePaybackLabel()
        {
            if (_txtIslandInvestCost == null || _lblPaybackResult == null) return;
            long invest = FormatHelpers.ParseLongDigits(_txtIslandInvestCost.Text, 0L);
            if (invest <= 0 || _bestDailyOverall <= 0)
            {
                _lblPaybackResult.Text = "Informe o custo da ilha e calcule os preços para estimar o retorno.";
                return;
            }
            double days = (double)invest / _bestDailyOverall;
            _lblPaybackResult.Text = string.Format(FormatHelpers.PtBr,
                "Retorno estimado (Payback): {0:0.1} dias com o melhor cultivo atual ({1:N0}/dia).",
                days, _bestDailyOverall);
        }

        private void UpdateFocusHint()
        {
            if (_txtMastery == null || _txtSpec == null || _lblFocusCostHint == null) return;
            if (_chkUseFocus.IsChecked != true)
            {
                _lblFocusCostHint.Text = "Foco desativado: calcula apenas o retorno natural.";
                _lblFocusCostHint.Foreground = UiTheme.TextMutedBrush;
                return;
            }
            int m = Math.Max(0, Math.Min(100, (int)FormatHelpers.ParseLongDigits(_txtMastery.Text, 50L)));
            int s = Math.Max(0, Math.Min(100, (int)FormatHelpers.ParseLongDigits(_txtSpec.Text, 50L)));
            int eff = (m * 100) + (s * 200);
            int focusSlot = Math.Max(125, (int)Math.Round(1000.0 * Math.Pow(0.5, eff / 10000.0)));
            int focusPlot = focusSlot * 9;
            _lblFocusCostHint.Text = string.Format(FormatHelpers.PtBr,
                "Custo atual: {0:N0} foco/slot ({1:N0} foco por terreno).", focusSlot, focusPlot);
            _lblFocusCostHint.Foreground = UiTheme.GreenBrush;
        }

        private FarmingSettings ReadSettings()
        {
            int plots = (int)FormatHelpers.ParseLongDigits(_txtPlots.Text, 16L);
            if (plots < 1) plots = 1;
            if (plots > 96) plots = 96;

            return new FarmingSettings
            {
                IslandCity = GetComboVal(_cmbCity),
                PlotCount = plots,
                HasPremium = _chkPremium.IsChecked == true,
                UseFocus = _chkUseFocus.IsChecked == true,
                AvailableDailyFocus = (int)FormatHelpers.ParseLongDigits(_txtAvailFocus.Text, 10000L),
                MasteryLevel = (int)FormatHelpers.ParseLongDigits(_txtMastery.Text, 50L),
                SpecLevel = (int)FormatHelpers.ParseLongDigits(_txtSpec.Text, 50L),
                SellOrderMode = GetComboVal(_cmbSellMode)
            };
        }

        private void ApplySettings(FarmingSettings s)
        {
            if (s == null) return;
            SelectComboVal(_cmbCity, s.IslandCity);
            _txtPlots.Text = s.PlotCount.ToString(CultureInfo.InvariantCulture);
            _chkPremium.IsChecked = s.HasPremium;
            _chkUseFocus.IsChecked = s.UseFocus;
            _txtAvailFocus.Text = s.AvailableDailyFocus.ToString(CultureInfo.InvariantCulture);
            _txtMastery.Text = s.MasteryLevel.ToString(CultureInfo.InvariantCulture);
            _txtSpec.Text = s.SpecLevel.ToString(CultureInfo.InvariantCulture);
            SelectComboVal(_cmbSellMode, s.SellOrderMode);
        }

        private static Border CreateCard()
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

        private static TextBlock CreateLabel(string t)
        {
            return new TextBlock { Text = t, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = UiTheme.TextMainBrush, Margin = new Thickness(0, 0, 0, 5) };
        }

        private static TextBlock CreateSubLabel(string t)
        {
            return new TextBlock { Text = t, FontSize = 11, Foreground = UiTheme.TextMutedBrush, Margin = new Thickness(0, 0, 0, 4) };
        }

        private static ComboBox CreateCombo(FarmComboOpt[] opts, int def)
        {
            ComboBox cb = new ComboBox();
            for (int i = 0; i < opts.Length; i++) cb.Items.Add(opts[i]);
            cb.SelectedIndex = def;
            return cb;
        }

        private static string GetComboVal(ComboBox cb)
        {
            FarmComboOpt o = cb.SelectedItem as FarmComboOpt;
            return o != null ? o.Value : "";
        }

        private static void SelectComboVal(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                FarmComboOpt o = cb.Items[i] as FarmComboOpt;
                if (o != null && string.Equals(o.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
