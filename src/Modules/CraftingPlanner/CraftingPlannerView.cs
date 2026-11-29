using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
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

        public void SaveCurrentSettings()
        {
            _services.Settings.Save(_moduleId, ReadSettings());
        }

        private void BuildLayout()
        {
            Grid root = new Grid { Background = UiTheme.BgDarkBrush };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(346) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border sidebar = BuildSidebar();
            Grid.SetColumn(sidebar, 0);
            root.Children.Add(sidebar);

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
                Padding = new Thickness(14, 12, 14, 12)
            };
            StackPanel form = new StackPanel();

            // 1. Budget & Premium
            Border c1 = CreateCard();
            StackPanel s1 = new StackPanel();
            s1.Children.Add(CreateLabel("💰 Orçamento para Crafting (Prata)"));
            _txtBudget = new TextBox
            {
                Text = "2.500.000",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            _txtBudget.LostFocus += (s, e) => _txtBudget.Text = FormatHelpers.ParseLongDigits(_txtBudget.Text, 2500000L).ToString("N0", FormatHelpers.PtBr);
            s1.Children.Add(_txtBudget);

            WrapPanel pWrap = new WrapPanel { Margin = new Thickness(0, 7, 0, 6) };
            long[] pVals = new long[] { 500000, 1000000, 2500000, 5000000, 10000000, 25000000 };
            string[] pLbls = new string[] { "500k", "1M", "2.5M", "5M", "10M", "25M" };
            for (int i = 0; i < pVals.Length; i++)
            {
                long v = pVals[i];
                Button pb = new Button { Content = pLbls[i], Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 5, 4), Padding = new Thickness(7, 3, 7, 3) };
                pb.Click += async (s, e) =>
                {
                    _txtBudget.Text = v.ToString("N0", FormatHelpers.PtBr);
                    if (_lastRows.Count > 0) await RunScanAsync(false);
                };
                pWrap.Children.Add(pb);
            }
            s1.Children.Add(pWrap);

            _chkPremium = new CheckBox { Content = "👑 Conta com Premium Ativo (Imposto 4%)", IsChecked = true, FontWeight = FontWeights.SemiBold };
            s1.Children.Add(_chkPremium);
            c1.Child = s1;
            form.Children.Add(c1);

            // 2. Focus & Mastery
            Border c2 = CreateCard();
            StackPanel s2 = new StackPanel();
            _chkUseFocus = new CheckBox
            {
                Content = "🔥 Usar Foco no Craft (RRR sobe p/ 47,9%)",
                IsChecked = false,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            s2.Children.Add(_chkUseFocus);

            Grid fGrid = new Grid { Margin = new Thickness(0, 7, 0, 0) };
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
            c2.Child = s2;
            form.Children.Add(c2);

            // 3. Markets, Station & Hideout RRR
            Border c3 = CreateCard();
            StackPanel s3 = new StackPanel();
            s3.Children.Add(CreateLabel("🎯 Mercado de Venda, Estação e RRR"));

            s3.Children.Add(CreateSubLabel("Onde Vender os Equipamentos Fabricados:"));
            _cmbSellTarget = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "all_markets", Label = "Melhor Mercado (Reais + Mercado Negro)" },
                new CraftComboOpt { Value = "black_market", Label = "Apenas Mercado Negro (Caerleon NPC)" },
                new CraftComboOpt { Value = "royals_only", Label = "Apenas Cidades Reais (Zero Risco ZV)" }
            }, 0);
            _cmbSellTarget.Margin = new Thickness(0, 0, 0, 7);
            s3.Children.Add(_cmbSellTarget);

            s3.Children.Add(CreateSubLabel("Onde Comprar Tábuas / Barras / Couros / Tecidos:"));
            _cmbBuyMatsMode = CreateCombo(new CraftComboOpt[]
            {
                new CraftComboOpt { Value = "cheapest_royal", Label = "Cidade Real Mais Barata" },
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
            _txtCustomRrr = new TextBox { Text = "0", ToolTip = "Deixe 0 para usar a Cidade Bônus Oficial (24,8% / 47,9%), ou digite o RRR do seu Hideout na Zona Preta (ex: 38.5)" };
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

            c3.Child = s3;
            form.Children.Add(c3);

            // 4. Equipment Groups, Tiers, Enchantments
            Border c4 = CreateCard();
            StackPanel s4 = new StackPanel();
            s4.Children.Add(CreateLabel("⚔️ Árvores de Crafting, Tiers e Encant."));

            string[][] grps = new string[][]
            {
                new string[] { "plate", "Armaduras Placa" },
                new string[] { "leather", "Armaduras Couro" },
                new string[] { "cloth", "Armaduras Tecido" },
                new string[] { "warrior", "Armas Guerreiro" },
                new string[] { "hunter", "Armas Caçador" },
                new string[] { "mage", "Armas Mago" },
                new string[] { "bags_capes_off", "Bolsas/Capas/Off" }
            };
            WrapPanel gWrap = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            for (int i = 0; i < grps.Length; i++)
            {
                CheckBox cb = new CheckBox { Content = grps[i][1], IsChecked = true, Width = 142, Margin = new Thickness(0, 2, 4, 2) };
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

            c4.Child = s4;
            form.Children.Add(c4);

            sv.Content = form;
            Grid.SetRow(sv, 0);
            g.Children.Add(sv);

            Border bottom = new Border
            {
                Padding = new Thickness(14, 12, 14, 14),
                Background = UiTheme.BrushHex("#111620"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            StackPanel btns = new StackPanel();
            _btnCalculate = new Button { Content = "🔨 ANALISAR CRAFTS LUCRATIVOS", Style = (Style)Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 7) };
            _btnCalculate.Click += async (s, e) => await RunScanAsync(false);
            _btnForce = new Button { Content = "⚡ Atualizar Preços ao Vivo", Style = (Style)Resources["SecondaryButton"] };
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

            _lblStatus = new TextBlock
            {
                Text = "Pronto para comparar custos de materiais refinados contra preços de venda nas Cidades Reais e Mercado Negro.",
                FontSize = 12,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(_lblStatus, 0);
            right.Children.Add(_lblStatus);

            _progress = new ProgressBar
            {
                Height = 4,
                IsIndeterminate = true,
                Foreground = UiTheme.GoldBrush,
                Background = UiTheme.BgInputBrush,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_progress, 1);
            right.Children.Add(_progress);

            Grid kpis = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            for (int c = 0; c < 4; c++)
            {
                kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 3) kpis.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }
            Border k1 = BuildKpi("MELHOR ITEM P/ CRAFTAR", out _kpiBestItem, out _kpiBestSub, UiTheme.GoldBrush, false);
            Border k2 = BuildKpi("LUCRO LÍQUIDO DO LOTE", out _kpiBatchProfit, out _kpiBatchSub, UiTheme.GreenBrush, true);
            Border k3 = BuildKpi("EFICIÊNCIA DE FOCO", out _kpiSilverPerFocus, out _kpiFocusSub, Brushes.White, false);
            Border k4 = BuildKpi("TAXA DE RETORNO (RRR)", out _kpiRrr, out _kpiRrrSub, UiTheme.BlueBrush, false);
            Grid.SetColumn(k1, 0); kpis.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpis.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpis.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpis.Children.Add(k4);
            Grid.SetRow(kpis, 2);
            right.Children.Add(kpis);

            _subTabs = new TabControl();

            // Tab 1: Ranking
            _tabRanking = new TabItem { Header = "🔨 Ranking de Crafting (0)" };
            Grid rGrid = new Grid { Margin = new Thickness(10) };
            rGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel bar = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            _chkOnlyProfitable = new CheckBox
            {
                Content = "Apenas crafts lucrativos",
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            _chkOnlyProfitable.Checked += (s, e) => RefreshGrid();
            _chkOnlyProfitable.Unchecked += (s, e) => RefreshGrid();
            DockPanel.SetDock(_chkOnlyProfitable, Dock.Right);
            bar.Children.Add(_chkOnlyProfitable);

            _txtSearch = new TextBox { ToolTip = "Buscar por item, material ou cidade bônus (ex: Montante, Bolsa, Martlock)" };
            _txtSearch.TextChanged += (s, e) => RefreshGrid();
            bar.Children.Add(_txtSearch);
            Grid.SetRow(bar, 0);
            rGrid.Children.Add(bar);

            _grid = BuildGrid();
            Grid.SetRow(_grid, 1);
            rGrid.Children.Add(_grid);
            _tabRanking.Content = rGrid;
            _subTabs.Items.Add(_tabRanking);

            // Tab 2: Batch Recipe Calculator & City Bonus Guide
            _tabBatch = new TabItem { Header = "📐 Lista de Materiais do Lote & Bônus por Cidade" };
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(16)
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
                    _services.ShowToast("✅ Copiado: \"" + row.Recipe.SearchNamePt + "\"");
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

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "EQUIPAMENTO & CIDADE BÔNUS (+15%)",
                Width = new DataGridLength(1.85, DataGridLengthUnitType.Star),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel Orientation='Horizontal'>
                            <Border Width='40' Height='40' CornerRadius='6' Background='#0D1117' BorderBrush='#2B364B' BorderThickness='1' Margin='0,0,9,0'>
                                <Image Source='{Binding Icon.Source}' Width='36' Height='36'/>
                            </Border>
                            <StackPanel VerticalAlignment='Center'>
                                <TextBlock Text='{Binding ItemTitle}' FontWeight='Bold' FontSize='12.5' Foreground='White'/>
                                <StackPanel Orientation='Horizontal' Margin='0,2,0,0'>
                                    <TextBlock Text='{Binding CraftCitySub}' FontSize='11' Foreground='#F0B429' VerticalAlignment='Center' Margin='0,0,7,0'/>
                                    <Button Content='Copiar PT' Tag='CopyPt' Style='{DynamicResource MiniButton}'/>
                                </StackPanel>
                            </StackPanel>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "RECEITA (COMPRA MAIS BARATA)",
                Width = new DataGridLength(1.85, DataGridLengthUnitType.Star),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <TextBlock Text='{Binding MaterialsSummary}' FontSize='11.5' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "CUSTO LÍQ. CRAFT",
                Width = new DataGridLength(120),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding TotalCostText}' FontWeight='SemiBold' FontSize='12.5' Foreground='White'/>
                            <TextBlock Text='{Binding FeeSubText}' FontSize='10.5' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "MELHOR VENDA",
                Width = new DataGridLength(1.3, DataGridLengthUnitType.Star),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding SellMainText}' FontWeight='SemiBold' FontSize='12.5' Foreground='#F1F5F9'/>
                            <TextBlock Text='{Binding SellSubText}' FontSize='11' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "LUCRO / ITEM",
                Width = new DataGridLength(108),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding UnitProfitText}' FontWeight='Bold' FontSize='12.5' Foreground='#34D399'/>
                            <TextBlock Text='{Binding RoiText}' FontSize='11' Foreground='#86EFAC'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "PRATA / FOCO",
                Width = new DataGridLength(115),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding FocusMainText}' FontWeight='Bold' FontSize='12' Foreground='#F0B429'/>
                            <TextBlock Text='{Binding FocusSubText}' FontSize='10.5' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "LOTE BANCA",
                Width = new DataGridLength(125),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <TextBlock Text='{Binding BatchSummaryText}' FontWeight='SemiBold' FontSize='12' Foreground='#60A5FA'/>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "",
                Width = new DataGridLength(90),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <Button Content='📐 Lote' Tag='PlanBatch' Style='{DynamicResource MiniButton}' Padding='7,4'/>
                    </DataTemplate>")
            });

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
            _lblStatus.Text = "Consultando preços de materiais refinados e equipamentos no servidor Americas...";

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
                    "{0} itens avaliados em {1:0.00}s  •  {2}",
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
            _kpiBestSub.Text = string.Format(FormatHelpers.PtBr, "{0} → {1} (+{2:0.0}%)", top.CraftCity, top.SellMarket, top.RoiPercent);
            _kpiBatchProfit.Text = "+" + top.BatchNetProfit.ToString("N0", FormatHelpers.PtBr) + " prata";
            _kpiBatchSub.Text = string.Format(FormatHelpers.PtBr, "Fabricando {0:N0}x (Investe {1:N0})", top.BatchQty, top.BatchInvestment);
            _kpiSilverPerFocus.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "+{0:N0} prata/foco", Math.Round(top.SilverPerFocus))
                : "Sem Foco (24,8% RRR)";
            _kpiFocusSub.Text = cfg.UseFocus
                ? string.Format(FormatHelpers.PtBr, "{0:0} foco por item fabricado", top.FocusPerItem)
                : "Ótimo para craft em volume p/ Black Market!";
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
                        !r.SellMarket.ToLowerInvariant().Contains(q) &&
                        !r.Recipe.GroupLabel.ToLowerInvariant().Contains(q))
                    {
                        continue;
                    }
                }
                _gridRows.Add(r);
                count++;
            }
            _tabRanking.Header = string.Format("🔨 Ranking de Crafting ({0})", count);
        }

        private void RenderBatchCalculator(CraftingResultRow row)
        {
            _batchPanel.Children.Clear();

            Border guideCard = CreateCard();
            StackPanel gStack = new StackPanel();
            gStack.Children.Add(new TextBlock
            {
                Text = "🗺️ Tabela Oficial de Bônus de Crafting por Cidade (+15% → 24,8% RRR sem Foco | 47,9% RRR com Foco)",
                FontSize = 13.5,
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
                       "• Caerleon: Luvas de Guerra, Metamorfos, Roupas/Ferramentas de Coleta, Comidas   |   • Brecilien: Bolsas, Capas, Poções",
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
                    Text = "Clique em '📐 Lote' em qualquer equipamento da aba Ranking de Crafting para calcular a lista exata de materiais do lote.",
                    FontSize = 13,
                    Foreground = UiTheme.TextMutedBrush,
                    Margin = new Thickness(0, 12, 0, 0)
                });
                return;
            }

            Border calcCard = CreateCard();
            StackPanel cStack = new StackPanel();
            cStack.Children.Add(new TextBlock
            {
                Text = "📐 Calculadora de Lote — " + row.ItemTitle,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 4)
            });

            int initQty = Math.Max(1, row.BatchQty > 0 ? row.BatchQty : 10);
            int maxSlider = Math.Max(50, initQty * 3);

            TextBlock lblQty = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = UiTheme.GoldBrush };
            cStack.Children.Add(lblQty);

            Slider slider = new Slider
            {
                Minimum = 1,
                Maximum = maxSlider,
                Value = initQty,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Margin = new Thickness(0, 8, 0, 12),
                Cursor = Cursors.Hand
            };
            cStack.Children.Add(slider);

            TextBlock detailsTxt = new TextBlock
            {
                FontSize = 13,
                LineHeight = 22,
                Foreground = UiTheme.TextMainBrush,
                TextWrapping = TextWrapping.Wrap
            };
            cStack.Children.Add(detailsTxt);

            Button btnCopy = new Button
            {
                Content = "📋 Copiar Lista de Materiais do Lote",
                Style = (Style)Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 12, 0, 0)
            };
            cStack.Children.Add(btnCopy);

            string copyPayload = "";
            Action recalc = () =>
            {
                int q = (int)Math.Round(slider.Value);
                double netFactor = 1.0 - (row.RrrPercent / 100.0);
                int buyM1 = (int)Math.Ceiling(q * row.Recipe.Mat1Qty * netFactor);
                int buyM2 = row.Recipe.Mat2Qty > 0 ? (int)Math.Ceiling(q * row.Recipe.Mat2Qty * netFactor) : 0;

                long costM1 = buyM1 * row.Mat1UnitPrice;
                long costM2 = buyM2 * row.Mat2UnitPrice;
                long feeTot = q * row.StationFee;
                long totalInv = costM1 + costM2 + feeTot;
                long totalRev = q * row.NetSellRevenue;
                long totalProf = totalRev - totalInv;

                lblQty.Text = string.Format(FormatHelpers.PtBr, "Quantidade Final a Produzir: {0:N0}x {1} (RRR {2:0.0}%)", q, row.ItemTitle, row.RrrPercent);

                StringBuilder sb = new StringBuilder();
                sb.AppendFormat(FormatHelpers.PtBr, "1️⃣ COMPRAR MATERIAL 1: {0:N0}x {1} em {2} ({3:N0} un. → {4:N0} prata)\n",
                    buyM1, row.Recipe.Mat1Label, row.Mat1BuyCity, row.Mat1UnitPrice, costM1);
                if (buyM2 > 0)
                {
                    sb.AppendFormat(FormatHelpers.PtBr, "2️⃣ COMPRAR MATERIAL 2: {0:N0}x {1} em {2} ({3:N0} un. → {4:N0} prata)\n",
                        buyM2, row.Recipe.Mat2Label, row.Mat2BuyCity, row.Mat2UnitPrice, costM2);
                }
                sb.AppendFormat(FormatHelpers.PtBr, "🔨 FABRICAR EM {0}: Taxa estimada na estação: {1:N0} prata  |  Foco total: {2:N0}\n",
                    row.CraftCity.ToUpperInvariant(), feeTot, (int)Math.Round(q * row.FocusPerItem));
                sb.AppendFormat(FormatHelpers.PtBr, "🏷️ VENDER EM {0} ({1}): Receita Líquida Total: {2:N0} prata\n",
                    row.SellMarket.ToUpperInvariant(), row.SellMethodLabel, totalRev);
                sb.AppendFormat(FormatHelpers.PtBr, "💰 CUSTO TOTAL: {0:N0} prata   |   LUCRO LÍQUIDO FINAL: {1:+0,0;-0,0;0} prata ({2:+0.0;-0.0;0.0}% ROI)",
                    totalInv, totalProf, totalInv > 0 ? (totalProf * 100.0) / totalInv : 0.0);

                detailsTxt.Text = sb.ToString();
                copyPayload = sb.ToString();
            };

            slider.ValueChanged += (s, e) => recalc();
            btnCopy.Click += (s, e) =>
            {
                FormatHelpers.SafeSetClipboard(copyPayload);
                _services.ShowToast("✅ Lista de materiais de craft copiada!");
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
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private static Border BuildKpi(string title, out TextBlock val, out TextBlock sub, Brush valBrush, bool greenCard)
        {
            Border b = new Border
            {
                Background = greenCard ? UiTheme.BrushHex("#132622") : UiTheme.BgPanelBrush,
                BorderBrush = greenCard ? UiTheme.BrushHex("#28664B") : UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 11, 14, 11)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = UiTheme.TextMutedBrush });
            val = new TextBlock { Text = "—", FontSize = 17.5, FontWeight = FontWeights.Bold, Foreground = valBrush, Margin = new Thickness(0, 3, 0, 2) };
            sub = new TextBlock { Text = "Aguardando...", FontSize = 11, Foreground = UiTheme.TextMutedBrush };
            sp.Children.Add(val);
            sp.Children.Add(sub);
            b.Child = sp;
            return b;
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
