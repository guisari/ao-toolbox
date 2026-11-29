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

namespace AOToolbox.Modules.CraftingPlanner
{
    public class CraftComboOpt
    {
        public string Value { get; set; }
        public string Label { get; set; }
        public override string ToString() { return Label; }
    }

    public class CraftingPlannerView : UserControl
    {
        private readonly AppServices _services;
        private readonly CraftingEngine _engine;
        private readonly string _moduleId;

        private ColumnDefinition _sidebarCol;
        private Border _sidebarBorder;
        private Button _btnToggleSidebar;
        private bool _sidebarVisible = true;

        private TextBox _txtBudget;
        private CheckBox _chkPremium;
        private CheckBox _chkUseFocus;
        private TextBox _txtAvailFocus;
        private TextBox _txtMastery;
        private TextBox _txtSpec;
        private TextBox _txtStationFee;
        private ComboBox _cmbDailyBonus;
        private TextBox _txtCustomRrr;
        private ComboBox _cmbBuyMatsMode;
        private ComboBox _cmbSellTarget;
        private ComboBox _cmbBuyOrder;
        private ComboBox _cmbSellOrder;

        private readonly Dictionary<string, CheckBox> _grpChecks = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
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
        private StackPanel _batchPanel;

        private List<CraftingResultRow> _lastRows = new List<CraftingResultRow>();
        private readonly ObservableCollection<CraftingResultRow> _gridRows = new ObservableCollection<CraftingResultRow>();
        private bool _isBusy;
        private bool _autoLoaded;

        public CraftingPlannerView(AppServices services, CraftingEngine engine, string moduleId)
        {
            _services = services;
            _engine = engine;
            _moduleId = moduleId;

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());
            BuildLayout();
            ApplySettings(_services.Settings.Load<CraftingSettings>(_moduleId));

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
            s1.Children.Add(CreateLabel("Orçamento para Crafting (Prata)"));
            _txtBudget = new TextBox
            {
                Text = "2.500.000",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _txtBudget.LostFocus += (s, e) => _txtBudget.Text = FormatHelpers.ParseLongDigits(_txtBudget.Text, 2500000L).ToString("N0", FormatHelpers.PtBr);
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
                    if (_lastRows.Count > 0) await RunScanAsync(false);
                };
                pWrap.Children.Add(pb);
            }
            s1.Children.Add(pWrap);

            _chkPremium = new CheckBox { Content = "Conta com Premium Ativo (Imposto 4%)", IsChecked = true, FontWeight = FontWeights.SemiBold };
            s1.Children.Add(_chkPremium);
            c1.Child = s1;
            form.Children.Add(c1);

            // 2. Focus & Strategy
            Border c2 = CreateCard();
            StackPanel s2 = new StackPanel();
            _chkUseFocus = new CheckBox
            {
                Content = "Usar Foco no Craft (RRR sobe p/ 47,9%)",
                IsChecked = false,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            s2.Children.Add(_chkUseFocus);

            Grid fGrid = new Grid { Margin = new Thickness(0, 7, 0, 8) };
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            fGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel colF = new StackPanel();
            colF.Children.Add(CreateSubLabel("Foco Disp."));
            _txtAvailFocus = new TextBox { Text = "10000" };
            colF.Children.Add(_txtAvailFocus);
            Grid.SetColumn(colF, 0); fGrid.Children.Add(colF);

            StackPanel colM = new StackPanel();
            colM.Children.Add(CreateSubLabel("Maestria (0-100)"));
            _txtMastery = new TextBox { Text = "50" };
            colM.Children.Add(_txtMastery);
            Grid.SetColumn(colM, 2); fGrid.Children.Add(colM);

            StackPanel colS = new StackPanel();
            colS.Children.Add(CreateSubLabel("Spec Item (0-100)"));
            _txtSpec = new TextBox { Text = "50" };
            colS.Children.Add(_txtSpec);
            Grid.SetColumn(colS, 4); fGrid.Children.Add(colS);
            s2.Children.Add(fGrid);

            s2.Children.Add(CreateSubLabel("Onde Vender os Itens Fabricados:"));
            _cmbSellTarget = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "all_markets", Label = "Melhor Mercado (Reais + Mercado Negro)" },
                new CraftComboOpt { Value = "black_market", Label = "Apenas Mercado Negro (Caerleon NPC)" },
                new CraftComboOpt { Value = "royals_only", Label = "Apenas Cidades Reais (Zero Risco ZV)" }
            }, 0);
            s2.Children.Add(_cmbSellTarget);
            c2.Child = s2;
            form.Children.Add(c2);

            // 3. Collapsible: Logistics, Station Fee & Hideout RRR
            StackPanel s3 = new StackPanel();
            s3.Children.Add(CreateSubLabel("Onde Comprar Materiais / Ingredientes:"));
            _cmbBuyMatsMode = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "cheapest_royal", Label = "Cidade Mais Barata" },
                new CraftComboOpt { Value = "craft_city", Label = "Na Própria Cidade de Craft" }
            }, 0);
            _cmbBuyMatsMode.Margin = new Thickness(0, 0, 0, 7);
            s3.Children.Add(_cmbBuyMatsMode);

            Grid stGrid = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            stGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            stGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            stGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            stGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel st1 = new StackPanel();
            st1.Children.Add(CreateSubLabel("Taxa Estação"));
            _txtStationFee = new TextBox { Text = "400" };
            st1.Children.Add(_txtStationFee);
            Grid.SetColumn(st1, 0); stGrid.Children.Add(st1);

            StackPanel st2 = new StackPanel();
            st2.Children.Add(CreateSubLabel("Bônus Diário"));
            _cmbDailyBonus = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "0", Label = "0%" },
                new CraftComboOpt { Value = "10", Label = "+10%" },
                new CraftComboOpt { Value = "20", Label = "+20%" }
            }, 0);
            st2.Children.Add(_cmbDailyBonus);
            Grid.SetColumn(st2, 2); stGrid.Children.Add(st2);

            StackPanel st3 = new StackPanel();
            st3.Children.Add(CreateSubLabel("HO RRR% (0=Auto)"));
            _txtCustomRrr = new TextBox { Text = "0", ToolTip = "Deixe 0 para Cidade Bônus Oficial (24,8% / 47,9%), ou digite o RRR do seu Hideout" };
            st3.Children.Add(_txtCustomRrr);
            Grid.SetColumn(st3, 4); stGrid.Children.Add(st3);
            s3.Children.Add(stGrid);

            Grid ordGrid = new Grid();
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            ordGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel boCol = new StackPanel();
            boCol.Children.Add(CreateSubLabel("Compra Mat."));
            _cmbBuyOrder = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "instant", Label = "Instantânea" },
                new CraftComboOpt { Value = "order", Label = "Pedido (+2,5%)" }
            }, 0);
            boCol.Children.Add(_cmbBuyOrder);
            Grid.SetColumn(boCol, 0); ordGrid.Children.Add(boCol);

            StackPanel soCol = new StackPanel();
            soCol.Children.Add(CreateSubLabel("Venda Item"));
            _cmbSellOrder = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "order", Label = "Pedido (-1)" },
                new CraftComboOpt { Value = "instant", Label = "Instantânea" }
            }, 0);
            soCol.Children.Add(_cmbSellOrder);
            Grid.SetColumn(soCol, 2); ordGrid.Children.Add(soCol);
            s3.Children.Add(ordGrid);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Estação, Hideout e Ordens",
                "Taxa por nutrição, bônus diário e RRR customizado",
                s3,
                false));

            // 4. Collapsible: Groups, Tiers, Enchantments
            StackPanel s4 = new StackPanel();
            string[][] grps = new string[][]
            {
                new string[] { "plate", "Armaduras Placa" },
                new string[] { "leather", "Armaduras Couro" },
                new string[] { "cloth", "Armaduras Tecido" },
                new string[] { "warrior", "Armas Guerreiro" },
                new string[] { "hunter", "Armas Caçador" },
                new string[] { "mage", "Armas Mago" },
                new string[] { "bags_capes_off", "Bolsas/Capas/Off" },
                new string[] { "consumables", "Culinária/Alquimia" }
            };
            WrapPanel gWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < grps.Length; i++)
            {
                CheckBox cb = new CheckBox { Content = grps[i][1], IsChecked = true, Width = 136, Margin = new Thickness(0, 2, 4, 2) };
                _grpChecks[grps[i][0]] = cb;
                gWrap.Children.Add(cb);
            }
            s4.Children.Add(gWrap);

            s4.Children.Add(CreateSubLabel("Tiers:"));
            WrapPanel tWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            for (int t = 4; t <= 8; t++)
            {
                CheckBox cb = new CheckBox { Content = "T" + t, IsChecked = true, Margin = new Thickness(0, 0, 10, 2) };
                _tierChecks[t] = cb;
                tWrap.Children.Add(cb);
            }
            s4.Children.Add(tWrap);

            s4.Children.Add(CreateSubLabel("Encantamentos:"));
            WrapPanel eWrap = new WrapPanel();
            for (int en = 0; en <= 3; en++)
            {
                CheckBox cb = new CheckBox { Content = "." + en, IsChecked = true, Margin = new Thickness(0, 0, 10, 2) };
                _enchChecks[en] = cb;
                eWrap.Children.Add(cb);
            }
            s4.Children.Add(eWrap);

            form.Children.Add(UiControls.CreateFilterExpander(
                "Árvores, Consumíveis e Tiers",
                "Equipamentos, Culinária (Caerleon) e Alquimia (Brecilien)",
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
            _btnCalculate = new Button { Content = "Analisar Crafts Lucrativos", Style = (Style)Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 6) };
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
                Text = "Equipamentos, Culinária e Alquimia • Clique em qualquer coluna da tabela para ordenar (A–Z / Z–A).",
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
            Border k1 = UiControls.CreateKpiCard("MELHOR ITEM P/ CRAFTAR", out _kpiBestItem, out _kpiBestSub, UiTheme.GoldBrush, false);
            Border k2 = UiControls.CreateKpiCard("LUCRO LÍQUIDO DO LOTE", out _kpiBatchProfit, out _kpiBatchSub, UiTheme.GreenBrush, true);
            Border k3 = UiControls.CreateKpiCard("EFICIÊNCIA DE FOCO", out _kpiSilverPerFocus, out _kpiFocusSub, Brushes.White, false);
            Border k4 = UiControls.CreateKpiCard("TAXA DE RETORNO (RRR)", out _kpiRrr, out _kpiRrrSub, UiTheme.BlueBrush, false);
            Grid.SetColumn(k1, 0); kpis.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpis.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpis.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpis.Children.Add(k4);
            Grid.SetRow(kpis, 2);
            right.Children.Add(kpis);

            _subTabs = new TabControl();

            // Tab 1: Ranking
            _tabRanking = new TabItem { Header = "Ranking de Crafting (0)" };
            Grid rGrid = new Grid { Margin = new Thickness(10) };
            rGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid toolbar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border searchBox = UiControls.CreateSearchBox("Buscar item, categoria ou cidade (ex: Montante, Guisado, Brecilien)...", out _txtSearch);
            _txtSearch.TextChanged += (s, e) => RefreshGrid();
            searchBox.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(searchBox, 0);
            toolbar.Children.Add(searchBox);

            StackPanel azBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
            Button bAz = new Button { Content = "A→Z", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(0, 0, 4, 0) };
            bAz.Click += (s, e) => UiControls.ApplyColumnSort(_grid, "ItemTitle", ListSortDirection.Ascending);
            Button bZa = new Button { Content = "Z→A", Style = (Style)Resources["MiniButton"], Padding = new Thickness(8, 5, 8, 5) };
            bZa.Click += (s, e) => UiControls.ApplyColumnSort(_grid, "ItemTitle", ListSortDirection.Descending);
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
            rGrid.Children.Add(toolbar);

            _grid = BuildGrid();
            Grid.SetRow(_grid, 1);
            rGrid.Children.Add(_grid);
            _tabRanking.Content = rGrid;
            _subTabs.Items.Add(_tabRanking);

            // Tab 2: Batch Recipe Calculator & City Bonus Guide
            _tabBatch = new TabItem { Header = "Calculadora de Materiais & Guia de Cidades" };
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(14)
            };
            _batchPanel = new StackPanel();
            RenderBatchCalculator(null);
            sv.Content = _batchPanel;
            _tabBatch.Content = sv;
            _subTabs.Items.Add(_tabBatch);

            Grid.SetRow(_subTabs, 3);
            right.Children.Add(_subTabs);

            return right;
        }

        private DataGrid BuildGrid()
        {
            DataGrid dg = new DataGrid { ItemsSource = _gridRows, IsReadOnly = true };
            dg.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                Button btn = e.OriginalSource as Button;
                if (btn == null) return;
                CraftingResultRow row = btn.DataContext as CraftingResultRow;
                if (row == null) return;

                if (Equals(btn.Tag, "CopyPt"))
                {
                    FormatHelpers.SafeSetClipboard(row.Recipe.SearchNamePt);
                    _services.ShowToast("Copiado: \"" + row.Recipe.SearchNamePt + "\"");
                }
                else if (Equals(btn.Tag, "PlanBatch"))
                {
                    RenderBatchCalculator(row);
                    _subTabs.SelectedItem = _tabBatch;
                }
            }));
            dg.MouseDoubleClick += (s, e) =>
            {
                CraftingResultRow row = dg.SelectedItem as CraftingResultRow;
                if (row != null)
                {
                    RenderBatchCalculator(row);
                    _subTabs.SelectedItem = _tabBatch;
                }
            };

            dg.Columns.Add(UiControls.CreateColumn("ITEM FABRICADO", "ItemTitle", new DataGridLength(1.85, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Orientation='Horizontal'>
                        <Border Width='38' Height='38' CornerRadius='6' Background='#0B0F15' BorderBrush='#243044' BorderThickness='1' Margin='0,0,9,0'>
                            <Image Source='{Binding Icon.Source}' Width='34' Height='34'/>
                        </Border>
                        <StackPanel VerticalAlignment='Center'>
                            <TextBlock Text='{Binding ItemTitle}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                <TextBlock Text='{Binding GroupLabel}' FontSize='10.5' Foreground='#8B9BB4' VerticalAlignment='Center' Margin='0,0,7,0'/>
                                <Button Content='Copiar PT' Tag='CopyPt' Style='{DynamicResource MiniButton}'/>
                            </StackPanel>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CRAFTAR EM", "CraftCity", new DataGridLength(112), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding CraftCity}' FontWeight='SemiBold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding RrrPercent, StringFormat=RRR {0:0.0}%}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("MATERIAIS (COMPRA)", "MaterialsSummary", new DataGridLength(1.85, DataGridLengthUnitType.Star), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding MaterialsSummary}' FontSize='11' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("CUSTO LÍQ.", "TotalCraftCost", new DataGridLength(105), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding TotalCostText}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                        <TextBlock Text='{Binding FeeSubText}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("MELHOR VENDA", "SellMarketDisplay", new DataGridLength(128), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding SellMarketDisplay}' FontWeight='SemiBold' FontSize='12' Foreground='#F1F5F9'/>
                        <TextBlock Text='{Binding SellSubText}' FontSize='10.5' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LUCRO / UN.", "NetProfitPerItem", new DataGridLength(102), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding UnitProfitText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("ROI %", "RoiPercent", new DataGridLength(78), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding RoiText}' FontWeight='Bold' FontSize='12' Foreground='#86EFAC'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("PRATA / FOCO", "SilverPerFocus", new DataGridLength(114), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel>
                        <TextBlock Text='{Binding FocusMainText}' FontWeight='Bold' FontSize='12' Foreground='#F0B429'/>
                        <TextBlock Text='{Binding FocusSubText}' FontSize='10' Foreground='#8B9BB4'/>
                    </StackPanel>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("LOTE BANCA", "BatchNetProfit", new DataGridLength(126), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <TextBlock Text='{Binding BatchSummaryText}' FontWeight='SemiBold' FontSize='12' Foreground='#60A5FA'/>
                </DataTemplate>"));

            dg.Columns.Add(UiControls.CreateColumn("", null, new DataGridLength(76), @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Button Content='Lote' Tag='PlanBatch' Style='{DynamicResource MiniButton}' Padding='7,4'/>
                </DataTemplate>"));

            return dg;
        }

        private async Task RunScanAsync(bool forceRefresh)
        {
            if (_isBusy) return;
            _isBusy = true;

            CraftingSettings cfg = ReadSettings();
            _services.Settings.Save(_moduleId, cfg);

            _btnCalculate.IsEnabled = false;
            _btnForce.IsEnabled = false;
            _progress.Visibility = Visibility.Visible;
            _lblStatus.Text = "Consultando preços de materiais, equipamentos e consumíveis no servidor Americas...";

            try
            {
                CraftingScanOutput res = await Task.Run(() => _engine.Calculate(cfg, forceRefresh));
                if (!res.Ok)
                {
                    MessageBox.Show(_services.OwnerWindow, "Erro ao analisar crafting:\n" + res.Error, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _lastRows = res.Rows;
                RefreshGrid();

                CraftingResultRow top = _lastRows.FirstOrDefault(r => r.NetProfitPerItem > 0);
                RenderBatchCalculator(top);
                UpdateKpis(cfg, top);

                _lblStatus.Text = string.Format(FormatHelpers.PtBr,
                    "{0} itens avaliados em {1:0.00}s  •  {2}  •  Clique em qualquer coluna para ordenar (A–Z / Z–A)",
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

        private void UpdateKpis(CraftingSettings cfg, CraftingResultRow top)
        {
            double rrrVal = cfg.CustomRrrPercent > 0
                ? cfg.CustomRrrPercent
                : ((0.33 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0)) / (1.33 + (cfg.UseFocus ? 0.59 : 0.0) + (cfg.DailyBonusPercent / 100.0))) * 100.0;

            _kpiRrr.Text = string.Format(FormatHelpers.PtBr, "{0:0.0}%", rrrVal);
            _kpiRrrSub.Text = cfg.CustomRrrPercent > 0 ? "RRR Hideout Customizado" : (cfg.UseFocus ? "Cidade Bônus (+15%) + Foco" : "Cidade Bônus (+15%) sem Foco");

            if (top == null)
            {
                _kpiBestItem.Text = "Nenhum lucrativo";
                _kpiBestSub.Text = "Tente ativar foco ou mudar mercado";
                _kpiBatchProfit.Text = "0 prata";
                _kpiBatchSub.Text = "—";
                _kpiSilverPerFocus.Text = "—";
                _kpiFocusSub.Text = "—";
                return;
            }

            _kpiBestItem.Text = top.ItemTitle;
            _kpiBestSub.Text = string.Format(FormatHelpers.PtBr, "{0} → {1} (+{2:0.0}%)", top.CraftCity, top.SellMarketDisplay, top.RoiPercent);
            _kpiBatchProfit.Text = "+" + top.BatchNetProfit.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiBatchSub.Text = string.Format(FormatHelpers.PtBr, "Produzindo {0:N0} un. (Investe {1:N0})", top.BatchQty, top.BatchInvestment);
            _kpiSilverPerFocus.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "+{0:N0} prata/foco", Math.Round(top.SilverPerFocus))
                : "Sem Foco (24,8% RRR)";
            _kpiFocusSub.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "{0:0.0} foco por unidade", top.FocusPerItem)
                : "Ideal p/ craft em massa";
        }

        private void RefreshGrid()
        {
            _gridRows.Clear();
            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            bool onlyProf = _chkOnlyProfitable.IsChecked == true;

            int count = 0;
            for (int i = 0; i < _lastRows.Count; i++)
            {
                CraftingResultRow r = _lastRows[i];
                if (onlyProf && r.NetProfitPerItem <= 0) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    if (!r.ItemTitle.ToLowerInvariant().Contains(q) &&
                        !r.CraftCity.ToLowerInvariant().Contains(q) &&
                        !r.SellMarketDisplay.ToLowerInvariant().Contains(q) &&
                        !r.GroupLabel.ToLowerInvariant().Contains(q))
                    {
                        continue;
                    }
                }
                _gridRows.Add(r);
                count++;
            }
            _tabRanking.Header = string.Format("Ranking de Crafting ({0})", count);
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
                Title = "Salvar Ranking de Crafting em CSV",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = "ao_toolbox_crafting_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dlg.ShowDialog(_services.OwnerWindow) == true)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Item;Categoria;Cidade_Craft;RRR_Pct;Custo_Liquido_Unit;Mercado_Venda;Receita_Liquida_Unit;Lucro_Unit;ROI_Pct;Prata_Por_Foco;Lote_Qtd;Lote_Lucro");
                for (int i = 0; i < _gridRows.Count; i++)
                {
                    CraftingResultRow r = _gridRows[i];
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "\"{0}\";\"{1}\";{2};{3};{4};{5};{6};{7};{8};{9};{10};{11}",
                        r.ItemTitle.Replace("\"", "\"\""), r.GroupLabel, r.CraftCity, r.RrrPercent,
                        r.TotalCraftCost, r.SellMarketDisplay, r.NetSellRevenue, r.NetProfitPerItem,
                        r.RoiPercent, r.SilverPerFocus, r.BatchQty, r.BatchNetProfit);
                    sb.AppendLine();
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                _services.ShowToast("CSV salvo: " + Path.GetFileName(dlg.FileName));
            }
        }

        private void RenderBatchCalculator(CraftingResultRow row)
        {
            _batchPanel.Children.Clear();

            Border guideCard = CreateCard();
            StackPanel gStack = new StackPanel();
            gStack.Children.Add(new TextBlock
            {
                Text = "Cidades com Bônus Oficial de Crafting (+15% → 24,8% RRR sem Foco | 47,9% RRR com Foco)",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 0, 0, 6)
            });
            gStack.Children.Add(new TextBlock
            {
                Text = "• Fort Sterling: Martelos, Lanças, Cajados Sagrados, Elmos de Placa, Robes de Tecido\n" +
                       "• Lymhurst: Espadas, Arcos, Cajados Arcanos, Capuzes de Couro, Sapatos de Couro\n" +
                       "• Bridgewatch: Bestas, Adagas, Cajados Amaldiçoados, Armaduras de Placa, Sandálias de Tecido\n" +
                       "• Martlock: Machados, Bordões, Cajados de Gelo, Botas de Placa, Secundárias (Off-hands)\n" +
                       "• Thetford: Maças, Cajados da Natureza, Cajados de Fogo, Casacos de Couro, Hábitos de Tecido\n" +
                       "• Caerleon: Luvas de Guerra, Metamorfos, Coleta, Culinária   •   Brecilien: Bolsas, Capas, Alquimia (Poções)",
                FontSize = 12,
                LineHeight = 19,
                Foreground = UiTheme.TextMainBrush,
                TextWrapping = TextWrapping.Wrap
            });
            guideCard.Child = gStack;
            _batchPanel.Children.Add(guideCard);

            if (row == null)
            {
                _batchPanel.Children.Add(new TextBlock
                {
                    Text = "Clique em 'Lote' (ou dê duplo clique) em qualquer item da aba Ranking de Crafting para gerar a lista exata de materiais.",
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
                Text = "Calculadora de Lote — " + row.ItemTitle,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 4)
            });

            int step = Math.Max(1, row.Recipe.OutputPerCraft);
            int initCrafts = Math.Max(1, (row.BatchQty > 0 ? row.BatchQty : step * 5) / step);
            int maxCrafts = Math.Max(30, initCrafts * 3);

            TextBlock lblQty = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = UiTheme.GoldBrush };
            cStack.Children.Add(lblQty);

            Slider slider = new Slider
            {
                Minimum = 1,
                Maximum = maxCrafts,
                Value = initCrafts,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Margin = new Thickness(0, 8, 0, 12),
                Cursor = Cursors.Hand
            };
            cStack.Children.Add(slider);

            TextBlock detailsTxt = new TextBlock
            {
                FontSize = 12.5,
                LineHeight = 22,
                Foreground = UiTheme.TextMainBrush,
                TextWrapping = TextWrapping.Wrap
            };
            cStack.Children.Add(detailsTxt);

            Button btnCopy = new Button
            {
                Content = "Copiar Lista de Materiais do Lote",
                Style = (Style)Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 12, 0, 0)
            };
            cStack.Children.Add(btnCopy);

            string copyPayload = "";
            Action recalc = () =>
            {
                int crafts = (int)Math.Round(slider.Value);
                int totalUnitsOut = crafts * step;
                double netFactor = 1.0 - (row.RrrPercent / 100.0);

                lblQty.Text = string.Format(FormatHelpers.PtBr, "Meta: {0:N0}x {1} ({2:N0} receitas • RRR {3:0.0}%)",
                    totalUnitsOut, row.ItemTitle, crafts, row.RrrPercent);

                StringBuilder sb = new StringBuilder();
                long matsTotal = 0;
                for (int i = 0; i < row.ResolvedIngredients.Count; i++)
                {
                    ResolvedIngredientBuy ri = row.ResolvedIngredients[i];
                    int buyQty = (int)Math.Ceiling(crafts * ri.Ingredient.QtyPerCraft * netFactor);
                    long subCost = buyQty * ri.UnitPrice;
                    matsTotal += subCost;
                    sb.AppendFormat(FormatHelpers.PtBr, "{0}. Comprar {1:N0}x {2} em {3} ({4:N0}/un. → {5:N0} prata)\n",
                        i + 1, buyQty, ri.Ingredient.LabelPt, ri.BuyCity, ri.UnitPrice, subCost);
                }

                long feeTot = totalUnitsOut * row.StationFeePerOutput;
                long totalInv = matsTotal + feeTot;
                long totalRev = totalUnitsOut * row.NetSellRevenue;
                long totalProf = totalRev - totalInv;

                sb.AppendFormat(FormatHelpers.PtBr, "\nFabricar em {0}: Taxa da estação: {1:N0} prata  •  Foco total: {2:N0}\n",
                    row.CraftCity, feeTot, (int)Math.Round(totalUnitsOut * row.FocusPerItem));
                sb.AppendFormat(FormatHelpers.PtBr, "Vender em {0} ({1}): Receita Líquida Total: {2:N0} prata\n",
                    row.SellMarketDisplay, row.SellMethodLabel, totalRev);
                sb.AppendFormat(FormatHelpers.PtBr, "Custo Total: {0:N0} prata   |   Lucro Líquido Final: {1:+0,0;-0,0;0} prata ({2:+0.0;-0.0;0.0}% ROI)",
                    totalInv, totalProf, totalInv > 0 ? (totalProf * 100.0) / totalInv : 0.0);

                detailsTxt.Text = sb.ToString();
                copyPayload = sb.ToString();
            };

            slider.ValueChanged += (s, e) => recalc();
            btnCopy.Click += (s, e) =>
            {
                FormatHelpers.SafeSetClipboard(copyPayload);
                _services.ShowToast("Lista de materiais copiada.");
            };
            recalc();

            calcCard.Child = cStack;
            _batchPanel.Children.Add(calcCard);
        }

        private CraftingSettings ReadSettings()
        {
            double customRrr;
            if (!double.TryParse((_txtCustomRrr.Text ?? "0").Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out customRrr))
                customRrr = 0;

            return new CraftingSettings
            {
                Budget = FormatHelpers.ParseLongDigits(_txtBudget.Text, 2500000L),
                HasPremium = _chkPremium.IsChecked == true,
                UseFocus = _chkUseFocus.IsChecked == true,
                AvailableFocus = (int)FormatHelpers.ParseLongDigits(_txtAvailFocus.Text, 10000L),
                MasteryLevel = (int)FormatHelpers.ParseLongDigits(_txtMastery.Text, 50L),
                SpecLevel = (int)FormatHelpers.ParseLongDigits(_txtSpec.Text, 50L),
                StationFeePer100 = (int)FormatHelpers.ParseLongDigits(_txtStationFee.Text, 400L),
                DailyBonusPercent = int.Parse(GetComboVal(_cmbDailyBonus), CultureInfo.InvariantCulture),
                CustomRrrPercent = customRrr,
                BuyMaterialsMode = GetComboVal(_cmbBuyMatsMode),
                SellTargetMode = GetComboVal(_cmbSellTarget),
                BuyOrderMode = GetComboVal(_cmbBuyOrder),
                SellOrderMode = GetComboVal(_cmbSellOrder),
                Groups = _grpChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray(),
                Tiers = _tierChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray(),
                Enchants = _enchChecks.Where(kv => kv.Value.IsChecked == true).Select(kv => kv.Key).ToArray()
            };
        }

        private void ApplySettings(CraftingSettings s)
        {
            if (s == null) return;
            _txtBudget.Text = s.Budget.ToString("N0", FormatHelpers.PtBr);
            _chkPremium.IsChecked = s.HasPremium;
            _chkUseFocus.IsChecked = s.UseFocus;
            _txtAvailFocus.Text = s.AvailableFocus.ToString(CultureInfo.InvariantCulture);
            _txtMastery.Text = s.MasteryLevel.ToString(CultureInfo.InvariantCulture);
            _txtSpec.Text = s.SpecLevel.ToString(CultureInfo.InvariantCulture);
            _txtStationFee.Text = s.StationFeePer100.ToString(CultureInfo.InvariantCulture);
            _txtCustomRrr.Text = s.CustomRrrPercent.ToString("0.#", CultureInfo.InvariantCulture);

            SelectComboVal(_cmbDailyBonus, s.DailyBonusPercent.ToString(CultureInfo.InvariantCulture));
            SelectComboVal(_cmbBuyMatsMode, s.BuyMaterialsMode);
            SelectComboVal(_cmbSellTarget, s.SellTargetMode);
            SelectComboVal(_cmbBuyOrder, s.BuyOrderMode);
            SelectComboVal(_cmbSellOrder, s.SellOrderMode);

            if (s.Groups != null && s.Groups.Length > 0)
            {
                HashSet<string> set = new HashSet<string>(s.Groups, StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, CheckBox> kv in _grpChecks) kv.Value.IsChecked = set.Contains(kv.Key);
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

        private static ComboBox CreateCombo(CraftComboOpt[] opts, int def)
        {
            ComboBox cb = new ComboBox();
            for (int i = 0; i < opts.Length; i++) cb.Items.Add(opts[i]);
            cb.SelectedIndex = def;
            return cb;
        }

        private static string GetComboVal(ComboBox cb)
        {
            CraftComboOpt o = cb.SelectedItem as CraftComboOpt;
            return o != null ? o.Value : "";
        }

        private static void SelectComboVal(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                CraftComboOpt o = cb.Items[i] as CraftComboOpt;
                if (o != null && string.Equals(o.Value, val, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }
    }
}
