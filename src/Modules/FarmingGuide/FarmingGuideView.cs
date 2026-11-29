using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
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

        private TabItem _tabCrops;
        private TabItem _tabAnimals;
        private TabItem _tabGuides;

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

            // 1. Island City & Plots
            Border c1 = CreateCard();
            StackPanel s1 = new StackPanel();
            s1.Children.Add(CreateLabel("🏝️ Localização da Ilha e Terrenos"));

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
            s1.Children.Add(_txtPlots);

            WrapPanel plotBtns = new WrapPanel { Margin = new Thickness(0, 7, 0, 8) };
            int[] pCounts = new int[] { 5, 11, 16, 32, 48 };
            string[] pNames = new string[] { "5 (Nv.4)", "11 (Nv.5)", "16 (1 Ilha Máx)", "32 (2 Ilhas)", "48 (3 Ilhas)" };
            for (int i = 0; i < pCounts.Length; i++)
            {
                int cnt = pCounts[i];
                Button pb = new Button { Content = pNames[i], Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 5, 4), Padding = new Thickness(7, 3, 7, 3) };
                pb.Click += async (s, e) =>
                {
                    _txtPlots.Text = cnt.ToString(CultureInfo.InvariantCulture);
                    if (_cropRows.Count > 0) await RunScanAsync(false);
                };
                plotBtns.Children.Add(pb);
            }
            s1.Children.Add(plotBtns);

            _chkPremium = new CheckBox
            {
                Content = "👑 Conta com Premium (+100% colheita / 22h)",
                IsChecked = true,
                FontWeight = FontWeights.SemiBold
            };
            s1.Children.Add(_chkPremium);

            c1.Child = s1;
            form.Children.Add(c1);

            // 2. Watering / Nurturing Focus
            Border c2 = CreateCard();
            StackPanel s2 = new StackPanel();
            _chkUseFocus = new CheckBox
            {
                Content = "💧 Regar / Nutrir usando Foco Diário",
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
            Button b0 = new Button { Content = "Iniciante (0/0)", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 5, 0) };
            b0.Click += (s, e) => { _txtMastery.Text = "0"; _txtSpec.Text = "0"; UpdateFocusHint(); };
            Button b50 = new Button { Content = "Médio (50/50)", Style = (Style)Resources["MiniButton"], Margin = new Thickness(0, 0, 5, 0) };
            b50.Click += (s, e) => { _txtMastery.Text = "50"; _txtSpec.Text = "50"; UpdateFocusHint(); };
            Button b100 = new Button { Content = "Full (100/100)", Style = (Style)Resources["MiniButton"] };
            b100.Click += (s, e) => { _txtMastery.Text = "100"; _txtSpec.Text = "100"; UpdateFocusHint(); };
            fPresets.Children.Add(b0);
            fPresets.Children.Add(b50);
            fPresets.Children.Add(b100);
            s2.Children.Add(fPresets);

            _lblFocusCostHint = new TextBlock
            {
                Text = "",
                FontSize = 11.5,
                Foreground = UiTheme.GreenBrush,
                TextWrapping = TextWrapping.Wrap
            };
            s2.Children.Add(_lblFocusCostHint);

            c2.Child = s2;
            form.Children.Add(c2);

            // 3. Sale Method
            Border c3 = CreateCard();
            StackPanel s3 = new StackPanel();
            s3.Children.Add(CreateLabel("🏷️ Modo de Venda da Colheita / Produção"));
            _cmbSellMode = CreateCombo(new FarmComboOpt[]
            {
                new FarmComboOpt { Value = "order", Label = "Pedido de Venda (-1 prata, maior retorno)" },
                new FarmComboOpt { Value = "instant", Label = "Venda Instantânea (Buy Order ativo)" }
            }, 0);
            s3.Children.Add(_cmbSellMode);
            c3.Child = s3;
            form.Children.Add(c3);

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
            _btnCalculate = new Button { Content = "🌾 CALCULAR LUCRO DAS FAZENDAS", Style = (Style)Resources["PrimaryButton"], Margin = new Thickness(0, 0, 0, 7) };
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
                Text = "Calculadoras de Hortas, Ervas e Pastos + Guias completos de Ilhas no servidor Americas.",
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
            Border k1 = BuildKpi("MELHOR HORTA / ERVA", out _kpiBestCrop, out _kpiBestCropSub, UiTheme.GoldBrush, false);
            Border k2 = BuildKpi("LUCRO DIÁRIO (SUA ILHA)", out _kpiDailyCropProfit, out _kpiDailyCropSub, UiTheme.GreenBrush, true);
            Border k3 = BuildKpi("MELHOR PASTO ANIMAL", out _kpiBestAnimal, out _kpiBestAnimalSub, Brushes.White, false);
            Border k4 = BuildKpi("PROJEÇÃO MENSAL (30 DIAS)", out _kpiMonthlyBest, out _kpiMonthlySub, UiTheme.BlueBrush, false);
            Grid.SetColumn(k1, 0); kpis.Children.Add(k1);
            Grid.SetColumn(k2, 2); kpis.Children.Add(k2);
            Grid.SetColumn(k3, 4); kpis.Children.Add(k3);
            Grid.SetColumn(k4, 6); kpis.Children.Add(k4);
            Grid.SetRow(kpis, 2);
            right.Children.Add(kpis);

            TabControl tabs = new TabControl();

            // Tab 1: Crops & Herbs
            _tabCrops = new TabItem { Header = "🌱 Hortas & Jardins de Ervas (0)" };
            Grid cropWrap = new Grid { Margin = new Thickness(10) };
            cropWrap.Children.Add(BuildFarmDataGrid(_cropRows));
            _tabCrops.Content = cropWrap;
            tabs.Items.Add(_tabCrops);

            // Tab 2: Animals / Pastures
            _tabAnimals = new TabItem { Header = "🐄 Criação de Animais: Ovos, Leite & Abate (0)" };
            Grid animWrap = new Grid { Margin = new Thickness(10) };
            animWrap.Children.Add(BuildFarmDataGrid(_animalRows));
            _tabAnimals.Content = animWrap;
            tabs.Items.Add(_tabAnimals);

            // Tab 3: Complete Farming & Island Guides
            _tabGuides = new TabItem { Header = "📖 Guias Completos de Ilhas & Fazendas" };
            _tabGuides.Content = BuildInteractiveGuidesView();
            tabs.Items.Add(_tabGuides);

            Grid.SetRow(tabs, 3);
            right.Children.Add(tabs);

            return right;
        }

        private DataGrid BuildFarmDataGrid(ObservableCollection<FarmCalcRow> source)
        {
            DataGrid dg = new DataGrid { ItemsSource = source, IsReadOnly = true };

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "PLANTAÇÃO / CRIAÇÃO & CIDADE DA ILHA",
                Width = new DataGridLength(1.9, DataGridLengthUnitType.Star),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel Orientation='Horizontal'>
                            <Border Width='40' Height='40' CornerRadius='6' Background='#0D1117' BorderBrush='#2B364B' BorderThickness='1' Margin='0,0,9,0'>
                                <Image Source='{Binding Icon.Source}' Width='36' Height='36'/>
                            </Border>
                            <StackPanel VerticalAlignment='Center'>
                                <TextBlock Text='{Binding TitlePt}' FontWeight='Bold' FontSize='12.5' Foreground='White'/>
                                <TextBlock Text='{Binding SubInfo}' FontSize='11' Foreground='#F0B429'/>
                            </StackPanel>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "PRODUÇÃO / TERRENO",
                Width = new DataGridLength(135),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding HarvestText}' FontWeight='SemiBold' FontSize='12.5' Foreground='#F1F5F9'/>
                            <TextBlock Text='{Binding HarvestPriceSub}' FontSize='10.5' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "SEMENTES / RAÇÃO (DINÂMICA)",
                Width = new DataGridLength(1.6, DataGridLengthUnitType.Star),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding CostBreakdownLabel}' FontSize='11.5' Foreground='#CBD5E1' TextWrapping='Wrap'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "LUCRO / TERRENO",
                Width = new DataGridLength(120),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <TextBlock Text='{Binding ProfitPerPlotText}' FontWeight='Bold' FontSize='12.5' Foreground='#86EFAC'/>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "LUCRO TOTAL (SUA ILHA)",
                Width = new DataGridLength(155),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding DailyTotalText}' FontWeight='Bold' FontSize='13' Foreground='#34D399'/>
                            <TextBlock Text='{Binding MonthlySubText}' FontSize='10.5' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            dg.Columns.Add(new DataGridTemplateColumn
            {
                Header = "EFICIÊNCIA DE FOCO",
                Width = new DataGridLength(130),
                CellTemplate = (DataTemplate)XamlReader.Parse(@"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <StackPanel>
                            <TextBlock Text='{Binding FocusEfficiencyText}' FontWeight='Bold' FontSize='12' Foreground='#F0B429'/>
                            <TextBlock Text='{Binding FocusUsedSub}' FontSize='10.5' Foreground='#94A3B8'/>
                        </StackPanel>
                    </DataTemplate>")
            });

            return dg;
        }

        private FrameworkElement BuildInteractiveGuidesView()
        {
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(16)
            };
            StackPanel stack = new StackPanel { MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };

            // Guide 1: City Bonuses
            stack.Children.Add(BuildGuideCard(
                "1️⃣ Tabela Oficial de Bônus de Fazendas por Cidade (+10% de Rendimento)",
                "Ter sua ilha na cidade correspondente concede +10% extras na colheita da planta ou no produto animal (sem custo extra de semente ou ração):\n\n" +
                "• Lymhurst: Cenoura (T1), Abóbora (T8), Bardana Dentada (Erva T4), Ovos de Ganso e Carne de Ganso\n" +
                "• Bridgewatch: Feijão (T2), Milho (T7), Cardo-Dragão (Erva T5), Leite de Cabra e Carne de Cabra\n" +
                "• Martlock: Trigo (T3), Batata (T6), Dedaleira Ilusória (Erva T6), Leite de Vaca e Carne Bovina\n" +
                "• Thetford: Repolho (T5), Agárico Arcano (Erva T2), Verbasco (Erva T7) e Carne de Porco\n" +
                "• Fort Sterling: Nabo (T4), Mil-folhas (Erva T8), Ovos de Galinha, Leite de Ovelha, Carne de Frango e Carneiro\n" +
                "• Brecilien: Concede +10% em TODAS as plantações de Horta (Cenoura até Abóbora)!"));

            // Guide 2: Focus Strategy
            stack.Children.Add(BuildGuideCard(
                "2️⃣ Regar com Foco vs. Plantar Sem Foco — O Segredo da Escala",
                "• Sem especialização (0/0), regar 1 semente custa 1.000 de Foco (9.000 por terreno de 9 espaços).\n" +
                "• Com Maestria 100 e Especialização 100, o custo cai pela metade a cada 10.000 pontos de eficiência, chegando ao mínimo de 125 de Foco por semente (1.125 por terreno = até 80 sementes regadas por dia com seus 10.000 de Foco).\n" +
                "• Dica de Ouro: Sementes de Tier alto (Batata T6 = 86,7%, Milho T7 = 91,1%, Abóbora T8 = 93,3%) já devolvem quase todas as sementes MESMO SEM REGAR! Por isso, jogadores com várias ilhas costumam plantar T6–T8 sem gastar foco (apenas repondo ~1 semente por terreno) e guardam seus 10.000 de Foco diário para Refino ou Crafting (onde a relação Prata/Foco costuma ser maior)."));

            // Guide 3: Pastures & Favorite Food
            stack.Children.Add(BuildGuideCard(
                "3️⃣ Criação de Animais no Pasto e Regra da Comida Favorita (-50% Ração!)",
                "• Todo animal de pasto aceita qualquer planta, mas dar a COMIDA FAVORITA dele corta o consumo pela metade: de 18 unidades para apenas 9 unidades por ciclo de 22h!\n" +
                "  - Galinhas (T3) → Trigo (T3)   |   Cabras (T4) → Nabo (T4)   |   Gansos (T5) → Repolho (T5)\n" +
                "  - Ovelhas (T6) → Batata (T6)   |   Porcos (T7) → Milho (T7)   |   Vacas (T8) → Abóbora (T8)\n" +
                "• Leite/Ovos vs. Abate: Animais adultos mantidos para Leite e Ovos nunca morrem — você não gasta com reposição de filhotes, apenas 9 comidas favoritas a cada 22h (e não precisa gastar Foco!). Já no modo Abate (Carne Crua, único modo para Porcos T7), o animal adulto vira carne no Açougue e você depende da taxa de retorno de filhote."));

            // Guide 4: Island Progression & Premium Warning
            stack.Children.Add(BuildGuideCard(
                "4️⃣ Regra do Premium e Expansão de Ilhas (Nível 1 a 6)",
                "• Nunca cultive fazendas em personagens SEM Premium ativo: o Premium dobra a colheita base (de 4,5 para 9,0 plantas por semente) e reduz o ciclo animal de 44h para 22h. Sem Premium, o custo das sementes/ração frequentemente supera o valor da colheita.\n" +
                "• Uma ilha pessoal em nível máximo (Nível 6) comporta até 16 terrenos agrícolas (144 espaços de plantio/criação). Você pode comprar 1 ilha pessoal em cada Cidade Real (Martlock, Bridgewatch, Lymhurst, Fort Sterling, Thetford e Brecilien) no mesmo personagem para aproveitar todos os bônus de +10%!"));

            sv.Content = stack;
            return sv;
        }

        private Border BuildGuideCard(string title, string body)
        {
            Border b = CreateCard();
            b.Padding = new Thickness(16, 14, 16, 14);
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 0, 0, 8)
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
            _lblStatus.Text = "Consultando preços de plantações, sementes, ervas, leite, ovos e carnes no servidor Americas...";

            try
            {
                FarmingScanOutput res = await Task.Run(() => _engine.Calculate(cfg, forceRefresh));
                if (!res.Ok)
                {
                    MessageBox.Show(_services.OwnerWindow, "Erro ao consultar preços agrícolas:\n" + res.Error, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _cropRows.Clear();
                for (int i = 0; i < res.CropHerbRows.Count; i++) _cropRows.Add(res.CropHerbRows[i]);
                _tabCrops.Header = string.Format("🌱 Hortas & Jardins de Ervas ({0})", _cropRows.Count);

                _animalRows.Clear();
                for (int i = 0; i < res.AnimalRows.Count; i++) _animalRows.Add(res.AnimalRows[i]);
                _tabAnimals.Header = string.Format("🐄 Criação de Animais: Ovos, Leite & Abate ({0})", _animalRows.Count);

                FarmCalcRow topCrop = res.CropHerbRows.FirstOrDefault();
                FarmCalcRow topAnim = res.AnimalRows.FirstOrDefault();
                UpdateKpis(cfg, topCrop, topAnim);

                _lblStatus.Text = string.Format(FormatHelpers.PtBr,
                    "Simulando {0} terrenos ({1} espaços)  •  Calculado em {2:0.00}s  •  {3}",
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

            long bestMonthly = Math.Max(topCrop != null ? topCrop.MonthlyTotalProfit : 0L, topAnim != null ? topAnim.MonthlyTotalProfit : 0L);
            _kpiMonthlyBest.Text = string.Format(FormatHelpers.PtBr, "{0:+0,0;-0,0;0} prata", bestMonthly);
            _kpiMonthlySub.Text = "Estimativa de 30 ciclos diários";
        }

        private void UpdateFocusHint()
        {
            if (_txtMastery == null || _txtSpec == null || _lblFocusCostHint == null) return;
            if (_chkUseFocus.IsChecked != true)
            {
                _lblFocusCostHint.Text = "Foco desativado: calcula apenas o retorno natural de sementes/filhotes.";
                _lblFocusCostHint.Foreground = UiTheme.TextMutedBrush;
                return;
            }
            int m = Math.Max(0, Math.Min(100, (int)FormatHelpers.ParseLongDigits(_txtMastery.Text, 50L)));
            int s = Math.Max(0, Math.Min(100, (int)FormatHelpers.ParseLongDigits(_txtSpec.Text, 50L)));
            int eff = (m * 100) + (s * 200);
            int focusSlot = Math.Max(125, (int)Math.Round(1000.0 * Math.Pow(0.5, eff / 10000.0)));
            int focusPlot = focusSlot * 9;
            _lblFocusCostHint.Text = string.Format(FormatHelpers.PtBr,
                "Custo atual: {0:N0} foco/semente ({1:N0} foco por terreno de 9 slots).", focusSlot, focusPlot);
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
            val = new TextBlock { Text = "—", FontSize = 17, FontWeight = FontWeights.Bold, Foreground = valBrush, Margin = new Thickness(0, 3, 0, 2) };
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
