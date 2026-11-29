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

namespace AOToolbox.Modules.RefiningPlanner
{
    public class RefComboOpt
    {
        public string Value { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public class RefiningPlannerView : UserControl
    {
        private readonly AppServices _services;
        private readonly RefiningEngine _engine;
        private readonly string _moduleId;

        private ColumnDefinition _sidebarCol;
        private Border _sidebarBorder;
        private Button _btnToggleSidebar;
        private bool _sidebarVisible = true;

        private TextBox _txtBudget;
        private CheckBox _chkPremium;
        private CheckBox _chkUseFocus;
        private TextBox _txtAvailFocus;
        private TextBox _txtSpec4;
        private TextBox _txtSpec5;
        private TextBox _txtSpec6;
        private TextBox _txtSpec7;
        private TextBox _txtSpec8;
        private TextBox _txtStationFee;
        private ComboBox _cmbDailyBonus;
        private ComboBox _cmbBuyLoc;
        private ComboBox _cmbSellLoc;
        private ComboBox _cmbBuyMode;
        private ComboBox _cmbSellMode;

        private readonly Dictionary<string, CheckBox> _resChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, CheckBox> _tierChecks = new Dictionary<int, CheckBox>();
        private readonly Dictionary<int, CheckBox> _enchChecks = new Dictionary<int, CheckBox>();

        private Button _btnCalculate;
        private Button _btnForce;
        private ProgressBar _progress;
        private TextBlock _lblStatus;

        private TextBlock _kpiBestItem;
        private TextBlock _kpiBestSub;
        private TextBlock _kpiBatchProfit;
        private TextBlock _kpiBatchSub;
        private TextBlock _kpiSilverPerFocus;
        private TextBlock _kpiFocusSub;
        private TextBlock _kpiRrr;
        private TextBlock _kpiRrrSub;

        private TabControl _subTabs;
        private TabItem _tabRanking;
        private TabItem _tabBatch;
        private TextBox _txtSearch;
        private CheckBox _chkOnlyProfitable;
        private DataGrid _grid;

        private StackPanel _batchDetailPanel;
        private List<RefiningResultRow> _lastAllRows = new List<RefiningResultRow>();
        private readonly ObservableCollection<RefiningResultRow> _gridRows = new ObservableCollection<RefiningResultRow>();
        private bool _isBusy;
        private bool _autoLoaded;

        public RefiningPlannerView(AppServices services, RefiningEngine engine, string moduleId)
        {
            _services = services;
            _engine = engine;
            _moduleId = moduleId;

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());
            BuildLayout();
            ApplySettings(_services.Settings.Load<RefiningSettings>(_moduleId));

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
            if (_subTabs != null && _tabRanking != null) _subTabs.SelectedItem = _tabRanking;
            if (_txtSearch != null) _txtSearch.Focus();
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

            // 1. Budget & Premium
            Border c1 = CreateCard();
            StackPanel s1 = new StackPanel();
            s1.Children.Add(CreateLabel("Orçamento para Refinar (Prata)"));
            _txtBudget = new TextBox
            {
                Text = "2.000.000",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _txtBudget.LostFocus += (s, e) => _txtBudget.Text = FormatHelpers.ParseLongDigits(_txtBudget.Text, 2000000L).ToString("N0", FormatHelpers.PtBr);
            _txtBudget.KeyDown += async (s, e) => { if (e.Key == Key.Enter) await RunScanAsync(false); };
            s1.Children.Add(_txtBudget);

            WrapPanel pWrap = new WrapPanel { Margin = new Thickness(0, 7, 0, 6) };
            long[] pVals = new long[] { 500000, 1000000, 2500000, 5000000, 10000000, 25000000 };
            string[] pLbls = new string[] { "500k", "1M", "2.5M", "5M", "10M", "25M" };
            for (int i = 0; i < pVals.Length; i++)
            {
                long v = pVals[i];
                Button pb = new Button { Content = pLbls[i], Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 4) };
                pb.Click += async (s, e) =>
                {
                    _txtBudget.Text = v.ToString("N0", FormatHelpers.PtBr);
                    if (_lastAllRows.Count > 0) await RunScanAsync(false);
                };
                pWrap.Children.Add(pb);
            }
            s1.Children.Add(pWrap);

            _chkPremium = new CheckBox { Content = "Conta com Premium Ativo (Imposto 4%)", IsChecked = true, FontWeight = FontWeights.SemiBold };
            s1.Children.Add(_chkPremium);
            c1.Child = s1;
            form.Children.Add(c1);

            // 2. Focus & Specs
            Border c2 = CreateCard();
            StackPanel s2 = new StackPanel();
            _chkUseFocus = new CheckBox
            {
                Content = "Usar Foco no Refino (RRR sobe p/ 53,9%)",
                IsChecked = true,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            s2.Children.Add(_chkUseFocus);

            Grid focusRow = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            focusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            focusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel fLeft = new StackPanel();
            fLeft.Children.Add(CreateSubLabel("Foco Disponível (máx 30.000):"));
            _txtAvailFocus = new TextBox { Text = "10000" };
            fLeft.Children.Add(_txtAvailFocus);
            Grid.SetColumn(fLeft, 0); focusRow.Children.Add(fLeft);

            StackPanel fQuick = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 0) };
            Button b10k = new Button { Content = "10k", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 4, 0), Padding = new Thickness(7, 5, 7, 5) };
            b10k.Click += (s, e) => _txtAvailFocus.Text = "10000";
            Button b30k = new Button { Content = "30k", Style = (Style)Resources["MiniButton"], Padding = new Thickness(7, 5, 7, 5) };
            b30k.Click += (s, e) => _txtAvailFocus.Text = "30000";
            fQuick.Children.Add(b10k);
            fQuick.Children.Add(b30k);
            Grid.SetColumn(fQuick, 1); focusRow.Children.Add(fQuick);
            s2.Children.Add(focusRow);

            DockPanel specHead = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            specHead.Children.Add(CreateSubLabel("Specs na Tábua do Destino (0–100):"));
            StackPanel specPresets = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button sp0 = new Button { Content = "0", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 3, 0) };
            sp0.Click += (s, e) => SetAllSpecs(0);
            Button sp50 = new Button { Content = "50", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 3, 0) };
            sp50.Click += (s, e) => SetAllSpecs(50);
            Button sp100 = new Button { Content = "100", Style = (Style)Resources["MiniButton"] };
            sp100.Click += (s, e) => SetAllSpecs(100);
            specPresets.Children.Add(sp0); specPresets.Children.Add(sp50); specPresets.Children.Add(sp100);
            specHead.Children.Add(specPresets);
            s2.Children.Add(specHead);

            Grid specGrid = new Grid();
            for (int c = 0; c < 5; c++)
            {
                specGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 4) specGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            }
            _txtSpec4 = AddSpecCol(specGrid, 0, "T4", "50");
            _txtSpec5 = AddSpecCol(specGrid, 2, "T5", "50");
            _txtSpec6 = AddSpecCol(specGrid, 4, "T6", "30");
            _txtSpec7 = AddSpecCol(specGrid, 6, "T7", "10");
            _txtSpec8 = AddSpecCol(specGrid, 8, "T8", "0");
            s2.Children.Add(specGrid);
            c2.Child = s2;
            form.Children.Add(c2);

            // 3. Collapsible: Logistics & Station Fee
            StackPanel s3 = new StackPanel();
            Grid feeRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            feeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            feeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            feeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel feeCol = new StackPanel();
            feeCol.Children.Add(CreateSubLabel("Taxa / 100 Nutrição"));
            _txtStationFee = new TextBox { Text = "350" };
            feeCol.Children.Add(_txtStationFee);
            Grid.SetColumn(feeCol, 0); feeRow.Children.Add(feeCol);

            StackPanel bonCol = new StackPanel();
            bonCol.Children.Add(CreateSubLabel("Bônus Diário Ativo"));
            _cmbDailyBonus = CreateCombo(new RefComboOpt[]
            {
                new RefComboOpt { Value = "0", Label = "Sem bônus diário" },
                new RefComboOpt { Value = "10", Label = "+10% Bônus Diário" },
                new RefComboOpt { Value = "20", Label = "+20% Bônus Diário" }
            }, 0);
            bonCol.Children.Add(_cmbDailyBonus);
            Grid.SetColumn(bonCol, 2); feeRow.Children.Add(bonCol);
            s3.Children.Add(feeRow);

            s3.Children.Add(CreateSubLabel("Onde Comprar Bruto & T-Anterior:"));
            _cmbBuyLoc = CreateCombo(new RefComboOpt[]
            {
                new RefComboOpt { Value = "cheapest_royal", Label = "Cidade Real Mais Barata (Maior Lucro)" },
                new RefComboOpt { Value = "refine_city", Label = "Na Própria Cidade de Refino (Sem Viagem)" }
            }, 0);
            _cmbBuyLoc.Margin = new Thickness(0, 0, 0, 7);
            s3.Children.Add(_cmbBuyLoc);

            s3.Children.Add(CreateSubLabel("Onde Vender o Refinado:"));
            _cmbSellLoc = CreateCombo(new RefComboOpt[]
            {
                new RefComboOpt { Value = "best_market", Label = "Melhor Cidade Real / Caerleon" },
                new RefComboOpt { Value = "refine_city", Label = "Na Própria Cidade de Refino" }
            }, 0);
            _cmbSellLoc.Margin = new Thickness(0, 0, 0, 7);
            s3.Children.Add(_cmbSellLoc);

            Grid ordGrid = new Grid();
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel bmCol = new StackPanel();
            bmCol.Children.Add(CreateSubLabel("Modo Compra"));
            _cmbBuyMode = CreateCombo(new RefComboOpt[]
            {
                new RefComboOpt { Value = "instant", Label = "Instantânea" },
                new RefComboOpt { Value = "order", Label = "Pedido (+2,5%)" }
            }, 0);
            bmCol.Children.Add(_cmbBuyMode);
            Grid.SetColumn(bmCol, 0); ordGrid.Children.Add(bmCol);

            StackPanel smCol = new StackPanel();
            smCol.Children.Add(CreateSubLabel("Modo Venda"));
            _cmbSellMode = CreateCombo(new RefComboOpt[]
            {
                new RefComboOpt { Value = "order", Label = "Pedido (-1)" },
                new RefComboOpt { Value = "instant", Label = "Instantânea" }
            }, 0);
            smCol.Children.Add(_cmbSellMode);
            Grid.SetColumn(smCol, 2); ordGrid.Children.Add(smCol);
            s3.Children.Add(ordGrid);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Logística, Estação e Ordens",
                "Taxa de nutrição, cidades de compra/venda e tipo de ordem",
                s3,
                false));

            // 4. Collapsible: Materials, Tiers, Enchantments
            StackPanel s4 = new StackPanel();
            string[][] resDefs = new string[][]
            {
                new string[] { "WOOD", "Tábuas (FS)" },
                new string[] { "ORE", "Barras (Thetford)" },
                new string[] { "HIDE", "Couro (Martlock)" },
                new string[] { "FIBER", "Tecido (Lymhurst)" },
                new string[] { "ROCK", "Blocos (Bridgew.)" }
            };
            WrapPanel resWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < resDefs.Length; i++)
            {
                CheckBox cb = new CheckBox { Content = resDefs[i][1], IsChecked = true, Width = 136, Margin = new Thickness(0, 2, 4, 2) };
                _resChecks[resDefs[i][0]] = cb;
                resWrap.Children.Add(cb);
            }
            s4.Children.Add(resWrap);

            s4.Children.Add(CreateSubLabel("Tiers:"));
            WrapPanel tWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            for (int t = 3; t <= 8; t++)
            {
                CheckBox cb = new CheckBox { Content = "T" + t, IsChecked = t >= 4, Margin = new Thickness(0, 0, 10, 2) };
                _tierChecks[t] = cb;
                tWrap.Children.Add(cb);
            }
            s4.Children.Add(tWrap);

            s4.Children.Add(CreateSubLabel("Encantamentos:"));
            WrapPanel eWrap = new WrapPanel();
            for (int en = 0; en <= 4; en++)
            {
                CheckBox cb = new CheckBox { Content = "." + en, IsChecked = en <= 3, Margin = new Thickness(0, 0, 10, 2) };
                _enchChecks[en] = cb;
                eWrap.Children.Add(cb);
            }
            s4.Children.Add(eWrap);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Recursos, Tiers e Encantamentos",
                "Selecione quais linhas de refino avaliar",
                s4,
                false));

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
            _btnCalculate = new Button { Content = "Calcular Lucro de Refino", Style = (Style)Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 6) };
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
                Text = "Configure suas especializações e orçamento • Clique em qualquer cabeçalho da tabela para ordenar (A–Z / Z–A).",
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
            Border k1 = UiControls.CreateKpiCard("MELHOR REFINO ATUAL", out _kpiBestItem, out _kpiBestSub, UiTheme.GoldBrush, false);
            Border k2 = UiControls.CreateKpiCard("LUCRO LÍQUIDO DO LOTE", out _kpiBatchProfit, out _kpiBatchSub, UiTheme.GreenBrush, true);
            Border k3 = UiControls.CreateKpiCard("MELHOR PRATA / FOCO", out _kpiSilverPerFocus, out _kpiFocusSub, Brushes.White, false);
            Border k4 = UiControls.CreateKpiCard("TAXA DE RETORNO (RRR)", out _kpiRrr, out _kpiRrrSub, UiTheme.BlueBrush, false);
            Grid.SetColumn(k1, 0); kpis.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpis.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpis.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpis.Children.Add(k4);
            Grid.SetRow(kpis, 2);
            right.Children.Add(kpis);

            _subTabs = new TabControl();

            // Tab 1: Ranking
            _tabRanking = new TabItem { Header = "Ranking de Refinos (0)" };
            Grid rankGrid = new Grid { Margin = new Thickness(10) };
            rankGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rankGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid toolbar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBox = UiControls.CreateSearchBox("Buscar material, cidade bônus ou tier (ex: Couro, 6.1, Martlock)...", out _txtSearch);
            _txtSearch.TextChanged += (s, e) => RefreshGrid();
            searchBox.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(searchBox, 0);
            toolbar.Children.Add(searchBox);

            StackPanel azBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
            Button bAz = new Button { Content = "A→Z", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
            bAz.Click += (s, e) => UiControls.ApplyColumnSort(_grid, "OutputTitle", ListSortDirection.Ascending);
            Button bZa = new Button { Content = "Z→A", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5) };
            bZa.Click += (s, e) => UiControls.ApplyColumnSort(_grid, "OutputTitle", ListSortDirection.Descending);
            azBtns.Children.Add(bAz);
            azBtns.Children.Add(bZa);
            Grid.SetColumn(azBtns, 1);
            toolbar.Children.Add(azBtns);

            _chkOnlyProfitable = new CheckBox
            {
                Content = "Só lucrativos",
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            _chkOnlyProfitable.Checked += (s, e) => RefreshGrid();
            _chkOnlyProfitable.Unchecked += (s, e) => RefreshGrid();
            Grid.SetColumn(_chkOnlyProfitable, 2);
            toolbar.Children.Add(_chkOnlyProfitable);

            Button btnCsv = new Button { Content = "Exportar CSV", Style = (Style)Resources["SecondaryButton"] };
            btnCsv.Click += (s, e) => ExportCsv();
            Grid.SetColumn(btnCsv, 3);
            toolbar.Children.Add(btnCsv);

            Grid.SetRow(toolbar, 0);
            rankGrid.Children.Add(toolbar);

            _grid = BuildDataGrid();
            Grid.SetRow(_grid, 1);
            rankGrid.Children.Add(_grid);
            _tabRanking.Content = rankGrid;
            _subTabs.Items.Add(_tabRanking);

            // Tab 2: Batch Planner
            _tabBatch = new TabItem { Header = "Calculadora de Lote & Guia de Cidades" };
            ScrollViewer batchScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(14)
            };
            _batchDetailPanel = new StackPanel();
            RenderBatchPlanner(null);
            batchScroll.Content = _batchDetailPanel;
            _tabBatch.Content = batchScroll;
            _subTabs.Items.Add(_tabBatch);

            Grid.SetRow(_subTabs, 3);
            right.Children.Add(_subTabs);

            return right;
        }

        private DataGrid BuildDataGrid()
        {
            DataGrid dg = new DataGrid { ItemsSource = _gridRows, IsReadOnly = true };
            dg.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                Button btn = e.OriginalSource as Button;
                if (btn == null) return;
                RefiningResultRow row = btn.DataContext as RefiningResultRow;
                if (row == null) return;

                if (Equals(btn.Tag, "PlanBatch"))
                {
                    RenderBatchPlanner(row);
                    _subTabs.SelectedItem = _tabBatch;
                }
                else if (Equals(btn.Tag, "CopyOut"))
                {
                    FormatHelpers.SafeSetClipboard(row.Recipe.SearchOutputPt);
                    _services.ShowToast("Copiado: \"" + row.Recipe.SearchOutputPt + "\"");
                }
                else if (Equals(btn.Tag, "CopyRaw"))
                {
                    FormatHelpers.SafeSetClipboard(row.Recipe.SearchRawPt);
                    _services.ShowToast("Copiado: \"" + row.Recipe.SearchRawPt + "\"");
                }
            }));
            dg.MouseDoubleClick += (s, e) =>
            {
                RefiningResultRow row = dg.SelectedItem as RefiningResultRow;
                if (row != null)
                {
                    RenderBatchPlanner(row);
                    _subTabs.SelectedItem = _tabBatch;
                }
            };

            dg.Columns.Add(UiControls.CreateColumn("MATERIAL REFINADO", "OutputTitle", new DataGridLength(1.85, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Border Width='38' Height='38' CornerRadius='6' Background='#0B0F15' BorderBrush='#243044' BorderThickness='1' Margin='0,0,9,0'>
                            <Image Source='{Binding Icon.Source}' Width='34' Height='34'/>
                        </Border>
                        <StackPanel VerticalAlignment='Center'>
                            <TextBlock Text='{Binding OutputTitle}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                <Button Content='Copiar Refinado' Tag='CopyOut' Style='{DynamicResource MiniButton}' Margin='0,0,4,0'/>
                                <Button Content='Copiar Bruto' Tag='CopyRaw' Style='{DynamicResource MiniButton}'/>
                            </StackPanel>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("REFINAR EM", "RefineCity", new DataGridLength(110), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding RefineCity}' FontWeight='SemiBold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding RrrPercent, StringFormat=RRR {0:0.0}%}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("INGREDIENTES (COMPRA)", "RawBuyCity", new DataGridLength(1.8, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding InputsSummary}' FontSize='11' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CUSTO LÍQ.", "TotalUnitCost", new DataGridLength(104), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding EffectiveCostText}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                        <TextBlock Text='{Binding StationFeeSub}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("VENDER EM", "SellCity", new DataGridLength(118), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding SellCity}' FontWeight='SemiBold' FontSize='12' Foreground='#F1F5F9'/>
                        <TextBlock Text='{Binding SellInfoSub}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO / UN.", "NetProfitPerUnit", new DataGridLength(100), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding UnitProfitText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("ROI %", "RoiPercent", new DataGridLength(78), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding RoiText}' FontWeight='Bold' FontSize='12' Foreground='#86EFAC'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("PRATA / FOCO", "SilverPerFocus", new DataGridLength(116), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding SilverPerFocusText}' FontWeight='Bold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding FocusInfoMain}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LOTE BANCA", "BatchTotalNetProfit", new DataGridLength(132), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding BatchProfitText}' FontWeight='SemiBold' FontSize='12' Foreground='#60A5FA'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("", null, new DataGridLength(80), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Button Content='Planejar' Tag='PlanBatch' Style='{DynamicResource MiniButton}' Padding='7,4'/>
                </DataTemplate>"));

            return dg;
        }

        private async Task RunScanAsync(bool forceRefresh)
        {
            if (_isBusy) return;
            _isBusy = true;

            RefiningSettings cfg = ReadSettings();
            _services.Settings.Save(_moduleId, cfg);

            _btnCalculate.IsEnabled = false;
            _btnForce.IsEnabled = false;
            _progress.Visibility = Visibility.Visible;
            _lblStatus.Text = "Consultando preços de recursos brutos e refinados no servidor Americas...";

            try
            {
                RefiningScanOutput res = await Task.Run(() => _engine.Calculate(cfg, forceRefresh));
                if (!res.Ok)
                {
                    MessageBox.Show(_services.OwnerWindow, "Erro ao calcular refinos:\n" + res.Error, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                for (int i = 0; i < res.Rows.Count; i++)
                {
                    CatalogItem catOut = _services.Catalog.GetById(res.Rows[i].Recipe.OutputId);
                    if (catOut != null && !string.IsNullOrEmpty(catOut.NamePt))
                    {
                        res.Rows[i].Recipe.OutputNamePt = catOut.NamePt;
                        res.Rows[i].Recipe.SearchOutputPt = catOut.SearchNamePt;
                    }
                    CatalogItem catRaw = _services.Catalog.GetById(res.Rows[i].Recipe.RawId);
                    if (catRaw != null && !string.IsNullOrEmpty(catRaw.SearchNamePt))
                    {
                        res.Rows[i].Recipe.SearchRawPt = catRaw.SearchNamePt;
                    }
                }

                _lastAllRows = res.Rows;
                RefreshGrid();

                RefiningResultRow top = _lastAllRows.FirstOrDefault(r => r.NetProfitPerUnit > 0);
                RenderBatchPlanner(top);
                UpdateKpis(cfg, top);

                _lblStatus.Text = string.Format(FormatHelpers.PtBr,
                    "{0} receitas avaliadas em {1:0.00}s  •  {2}  •  Clique em qualquer coluna para ordenar (A–Z / Z–A)",
                    res.Rows.Count, res.ElapsedMs / 1000.0, res.UsedCache ? "Cache recente (<2 min)" : "Dados ao vivo da API Americas");
            }
            finally
            {
                _progress.Visibility = Visibility.Collapsed;
                _btnCalculate.IsEnabled = true;
                _btnForce.IsEnabled = true;
                _isBusy = false;
            }
        }

        private void UpdateKpis(RefiningSettings cfg, RefiningResultRow top)
        {
            double bonus = 0.18 + 0.40 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0);
            double rrr = (bonus / (1.0 + bonus)) * 100.0;
            _kpiRrr.Text = string.Format(FormatHelpers.PtBr, "{0:0.0}%", rrr);
            _kpiRrrSub.Text = cfg.UseFocus ? "Cidade Bônus (+40%) + Foco" : "Cidade Bônus (+40%) sem Foco";

            if (top == null)
            {
                _kpiBestItem.Text = "Nenhum lucrativo";
                _kpiBestSub.Text = "Ajuste modo de compra/venda ou specs";
                _kpiBatchProfit.Text = "0 prata";
                _kpiBatchSub.Text = "—";
                _kpiSilverPerFocus.Text = "—";
                _kpiFocusSub.Text = "—";
                return;
            }

            _kpiBestItem.Text = top.OutputTitle;
            _kpiBestSub.Text = string.Format(FormatHelpers.PtBr, "Refinar em {0} (+{1:0.0}% ROI)", top.RefineCity, top.RoiPercent);
            _kpiBatchProfit.Text = "+" + top.BatchTotalNetProfit.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiBatchSub.Text = string.Format(FormatHelpers.PtBr, "Produzindo {0:N0} un. (Investe {1:N0})", top.BatchOutputQty, top.BatchTotalInvestment);
            _kpiSilverPerFocus.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "+{0:N0} prata/foco", Math.Round(top.SilverPerFocus))
                : "Foco Desativado";
            _kpiFocusSub.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "Consome {0:N0} de {1:N0} foco", top.BatchTotalFocusUsed, cfg.AvailableFocus)
                : "Ative o foco à esquerda p/ comparar";
        }

        private void RefreshGrid()
        {
            _gridRows.Clear();
            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            bool onlyProf = _chkOnlyProfitable.IsChecked == true;

            int count = 0;
            for (int i = 0; i < _lastAllRows.Count; i++)
            {
                RefiningResultRow r = _lastAllRows[i];
                if (onlyProf && r.NetProfitPerUnit <= 0) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    if (!r.OutputTitle.ToLowerInvariant().Contains(q) &&
                        !r.RefineCity.ToLowerInvariant().Contains(q) &&
                        !r.SellCity.ToLowerInvariant().Contains(q) &&
                        !r.Recipe.ResourceGroupLabel.ToLowerInvariant().Contains(q))
                    {
                        continue;
                    }
                }
                _gridRows.Add(r);
                count++;
            }
            _tabRanking.Header = string.Format("Ranking de Refinos ({0})", count);
        }

        private void ExportCsv()
        {
            if (_gridRows.Count == 0)
            {
                _services.ShowToast("Nenhum resultado para exportar.");
                return;
            }

            SaveFileDialog dlg = new SaveFileDialog
            {
                Title = "Salvar Ranking de Refino em CSV",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = "ao_toolbox_refino_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dlg.ShowDialog(_services.OwnerWindow) == true)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Material_Refinado;Cidade_Refino;RRR_Pct;Compra_Bruto_Cidade;Preco_Bruto;Custo_Liquido_Unit;Cidade_Venda;Venda_Liquida;Lucro_Unit;ROI_Pct;Prata_Por_Foco;Lote_Qtd;Lote_Lucro");
                for (int i = 0; i < _gridRows.Count; i++)
                {
                    RefiningResultRow r = _gridRows[i];
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "\"{0}\";{1};{2};{3};{4};{5};{6};{7};{8};{9};{10};{11};{12}",
                        r.OutputTitle.Replace("\"", "\"\""), r.RefineCity, r.RrrPercent,
                        r.RawBuyCity, r.RawUnitPrice, r.TotalUnitCost, r.SellCity,
                        r.NetSellRevenue, r.NetProfitPerUnit, r.RoiPercent,
                        r.SilverPerFocus, r.BatchOutputQty, r.BatchTotalNetProfit);
                    sb.AppendLine();
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                _services.ShowToast("CSV salvo: " + Path.GetFileName(dlg.FileName));
            }
        }

        private void RenderBatchPlanner(RefiningResultRow row)
        {
            _batchDetailPanel.Children.Clear();

            Border guideCard = CreateCard();
            StackPanel gStack = new StackPanel();
            gStack.Children.Add(new TextBlock
            {
                Text = "Cidades com Bônus Oficial de Refino (+40% Produção → 36,7% sem Foco | 53,9% com Foco)",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });
            gStack.Children.Add(new TextBlock
            {
                Text = "Fort Sterling: Madeira → Tábuas   •   Thetford: Minério → Barras   •   Martlock: Pelegos → Couro   •   Lymhurst: Fibra → Tecido   •   Bridgewatch: Pedra → Blocos",
                FontSize = 12,
                Foreground = UiTheme.TextMainBrush,
                TextWrapping = TextWrapping.Wrap
            });
            guideCard.Child = gStack;
            _batchDetailPanel.Children.Add(guideCard);

            if (row == null)
            {
                _batchDetailPanel.Children.Add(new TextBlock
                {
                    Text = "Clique em 'Planejar' (ou dê duplo clique) em qualquer linha da aba Ranking de Refinos para montar a lista de compras do lote.",
                    FontSize = 12.5,
                    Foreground = UiTheme.TextMutedBrush,
                    Margin = new Thickness(0, 12, 0, 0)
                });
                return;
            }

            Border calcCard = CreateCard();
            StackPanel cStack = new StackPanel();
            cStack.Children.Add(new TextBlock
            {
                Text = "Planejador de Lote — " + row.OutputTitle,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 3)
            });
            cStack.Children.Add(new TextBlock
            {
                Text = string.Format(FormatHelpers.PtBr, "Refinar em {0} (RRR atual: {1:0.0}%) — já considera a reutilização de todos os materiais devolvidos até finalizar o lote.", row.RefineCity, row.RrrPercent),
                FontSize = 12,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 10)
            });

            int initTarget = Math.Max(1, row.BatchOutputQty > 0 ? row.BatchOutputQty : 50);
            int maxSlider = Math.Max(100, initTarget * 3);

            TextBlock lblTarget = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = UiTheme.GoldBrush };
            cStack.Children.Add(lblTarget);

            Slider qtySlider = new Slider
            {
                Minimum = 1,
                Maximum = maxSlider,
                Value = initTarget,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Margin = new Thickness(0, 8, 0, 12),
                Cursor = Cursors.Hand
            };
            cStack.Children.Add(qtySlider);

            TextBlock stepsBlock = new TextBlock
            {
                FontSize = 12.5,
                Foreground = UiTheme.TextMainBrush,
                LineHeight = 22,
                TextWrapping = TextWrapping.Wrap
            };
            cStack.Children.Add(stepsBlock);

            Button btnCopyPlan = new Button
            {
                Content = "Copiar Lista de Compra deste Lote",
                Style = (Style)Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 12, 0, 0)
            };
            cStack.Children.Add(btnCopyPlan);

            string latestCopyText = "";
            Action recalc = () =>
            {
                int targetOut = (int)Math.Round(qtySlider.Value);
                double netFactor = 1.0 - (row.RrrPercent / 100.0);
                int buyRaw = (int)Math.Ceiling(targetOut * row.Recipe.RawQty * netFactor);
                int buyLower = (int)Math.Ceiling(targetOut * 1.0 * netFactor);
                long rawSubtotal = buyRaw * row.RawUnitPrice;
                long lowerSubtotal = buyLower * row.LowerUnitPrice;
                long stationTotal = targetOut * row.StationFeeCost;
                long totalInvest = rawSubtotal + lowerSubtotal + stationTotal;
                long totalNetRev = targetOut * row.NetSellRevenue;
                long totalProfit = totalNetRev - totalInvest;
                int totalFocus = (int)Math.Round(targetOut * row.FocusPerUnit);

                // Also compute comparison without Focus (36.7% RRR)
                long noFocusUnitMat = (long)Math.Round(row.GrossRecipeInputCost * (1.0 - (0.58 / 1.58)));
                long noFocusProfit = targetOut * (row.NetSellRevenue - (noFocusUnitMat + row.StationFeeCost));

                lblTarget.Text = string.Format(FormatHelpers.PtBr, "Meta de Produção Final: {0:N0}x {1}", targetOut, row.OutputTitle);

                StringBuilder sb = new StringBuilder();
                sb.AppendFormat(FormatHelpers.PtBr, "1. Comprar Matéria-Prima Bruta: {0:N0}x {1} em {2} ({3:N0}/un. → {4:N0} prata)\n",
                    buyRaw, row.Recipe.RawNamePt, row.RawBuyCity, row.RawUnitPrice, rawSubtotal);
                sb.AppendFormat(FormatHelpers.PtBr, "2. Comprar Refinado Anterior: {0:N0}x {1} em {2} ({3:N0}/un. → {4:N0} prata)\n",
                    buyLower, row.Recipe.LowerRefinedNamePt, row.LowerBuyCity, row.LowerUnitPrice, lowerSubtotal);
                sb.AppendFormat(FormatHelpers.PtBr, "3. Refinar em {0}: Taxa da estação: {1:N0} prata  •  Foco necessário: {2:N0} pontos\n",
                    row.RefineCity, stationTotal, totalFocus);
                sb.AppendFormat(FormatHelpers.PtBr, "4. Vender em {0} ({1}): Receita Líquida Total: {2:N0} prata\n\n",
                    row.SellCity, row.SellMethodLabel, totalNetRev);
                sb.AppendFormat(FormatHelpers.PtBr, "Investimento Total: {0:N0} prata   |   Lucro Líquido (Config. Atual): {1:+0,0;-0,0;0} prata ({2:+0.0;-0.0;0.0}% ROI)\n",
                    totalInvest, totalProfit, totalInvest > 0 ? (totalProfit * 100.0) / totalInvest : 0.0);
                sb.AppendFormat(FormatHelpers.PtBr, "Comparativo Sem Foco (RRR 36,7%): {0:+0,0;-0,0;0} prata", noFocusProfit);

                stepsBlock.Text = sb.ToString();
                latestCopyText = sb.ToString();
            };

            qtySlider.ValueChanged += (s, e) => recalc();
            btnCopyPlan.Click += (s, e) =>
            {
                FormatHelpers.SafeSetClipboard(latestCopyText);
                _services.ShowToast("Plano de refino copiado.");
            };
            recalc();

            calcCard.Child = cStack;
            _batchDetailPanel.Children.Add(calcCard);
        }

        private RefiningSettings ReadSettings()
        {
            return new RefiningSettings
            {
                Budget = FormatHelpers.ParseLongDigits(_txtBudget.Text, 2000000L),
                HasPremium = _chkPremium.IsChecked == true,
                UseFocus = _chkUseFocus.IsChecked == true,
                AvailableFocus = (int)FormatHelpers.ParseLongDigits(_txtAvailFocus.Text, 10000L),
                StationFeePer100 = (int)FormatHelpers.ParseLongDigits(_txtStationFee.Text, 350L),
                DailyBonusPercent = int.Parse(GetComboVal(_cmbDailyBonus), CultureInfo.InvariantCulture),
                BuyLocationMode = GetComboVal(_cmbBuyLoc),
                SellLocationMode = GetComboVal(_cmbSellLoc),
                BuyOrderMode = GetComboVal(_cmbBuyMode),
                SellOrderMode = GetComboVal(_cmbSellMode),
                SpecT4 = (int)FormatHelpers.ParseLongDigits(_txtSpec4.Text, 0L),
                SpecT5 = (int)FormatHelpers.ParseLongDigits(_txtSpec5.Text, 0L),
                SpecT6 = (int)FormatHelpers.ParseLongDigits(_txtSpec6.Text, 0L),
                SpecT7 = (int)FormatHelpers.ParseLongDigits(_txtSpec7.Text, 0L),
                SpecT8 = (int)FormatHelpers.ParseLongDigits(_txtSpec8.Text, 0L),
                ResourceTypes = _resChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray(),
                Tiers = _tierChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray(),
                Enchants = _enchChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray()
            };
        }

        private void ApplySettings(RefiningSettings s)
        {
            if (s == null) return;
            _txtBudget.Text = s.Budget.ToString("N0", FormatHelpers.PtBr);
            _chkPremium.IsChecked = s.HasPremium;
            _chkUseFocus.IsChecked = s.UseFocus;
            _txtAvailFocus.Text = s.AvailableFocus.ToString(CultureInfo.InvariantCulture);
            _txtStationFee.Text = s.StationFeePer100.ToString(CultureInfo.InvariantCulture);

            SelectComboVal(_cmbDailyBonus, s.DailyBonusPercent.ToString(CultureInfo.InvariantCulture));
            SelectComboVal(_cmbBuyLoc, s.BuyLocationMode);
            SelectComboVal(_cmbSellLoc, s.SellLocationMode);
            SelectComboVal(_cmbBuyMode, s.BuyOrderMode);
            SelectComboVal(_cmbSellMode, s.SellOrderMode);

            _txtSpec4.Text = s.SpecT4.ToString(CultureInfo.InvariantCulture);
            _txtSpec5.Text = s.SpecT5.ToString(CultureInfo.InvariantCulture);
            _txtSpec6.Text = s.SpecT6.ToString(CultureInfo.InvariantCulture);
            _txtSpec7.Text = s.SpecT7.ToString(CultureInfo.InvariantCulture);
            _txtSpec8.Text = s.SpecT8.ToString(CultureInfo.InvariantCulture);

            if (s.ResourceTypes != null && s.ResourceTypes.Length > 0)
            {
                HashSet<string> set = new HashSet<string>(s.ResourceTypes, StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, CheckBox> kv in _resChecks) kv.Value.IsChecked = set.Contains(kv.Key);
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
        }

        private void SetAllSpecs(int val)
        {
            string s = val.ToString(CultureInfo.InvariantCulture);
            _txtSpec4.Text = s; _txtSpec5.Text = s; _txtSpec6.Text = s; _txtSpec7.Text = s; _txtSpec8.Text = s;
        }

        private static TextBox AddSpecCol(Grid g, int col, string label, string defVal)
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 10.5, Foreground = UiTheme.TextMutedBrush, HorizontalAlignment = HorizontalAlignment.Center });
            TextBox tb = new TextBox { Text = defVal, Padding = new Thickness(4, 5, 4, 5), TextAlignment = TextAlignment.Center };
            sp.Children.Add(tb);
            Grid.SetColumn(sp, col);
            g.Children.Add(sp);
            return tb;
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

        private static ComboBox CreateCombo(RefComboOpt[] opts, int def)
        {
            ComboBox cb = new ComboBox();
            for (int i = 0; i < opts.Length; i++) cb.Items.Add(opts[i]);
            cb.SelectedIndex = def;
            return cb;
        }

        private static string GetComboVal(ComboBox cb)
        {
            RefComboOpt o = cb.SelectedItem as RefComboOpt;
            return o != null ? o.Value : "";
        }

        private static void SelectComboVal(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                RefComboOpt o = cb.Items[i] as RefComboOpt;
                if (o != null && string.Equals(o.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
