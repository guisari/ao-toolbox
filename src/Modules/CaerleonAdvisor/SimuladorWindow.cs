using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using AOToolbox.Core;

namespace AOToolbox.Modules.CaerleonAdvisor
{
    public class SimuladorWindow : Window
    {
        public SimuladorWindow(
            OpportunityResult opp,
            IconCache iconCache,
            Action<string> onCopyToast,
            Action<OpportunityResult> onOpenRouteMap = null)
        {
            Title = "Simulador de Marketflip — " + opp.NamePt;
            Width = 650;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            Background = UiTheme.BgPanelBrush;
            Foreground = UiTheme.TextMainBrush;
            Icon = UiTheme.CreateAppIcon();
            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());

            StackPanel root = new StackPanel { Margin = new Thickness(20) };

            Grid header = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border iconBorder = new Border
            {
                Width = 58,
                Height = 58,
                CornerRadius = new CornerRadius(8),
                Background = UiTheme.BgInputBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 14, 0)
            };
            AsyncItemIcon asyncIcon = iconCache.GetIcon(opp.ItemId, opp.BuyQuality, opp.IconUrl);
            Image img = new Image { Width = 52, Height = 52 };
            img.SetBinding(Image.SourceProperty, new Binding("Source") { Source = asyncIcon });
            iconBorder.Child = img;
            Grid.SetColumn(iconBorder, 0);
            header.Children.Add(iconBorder);

            StackPanel titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = opp.NamePt,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = string.Format("{0}  •  Qualidade: {1}  •  ID: {2}", opp.NameEn, opp.BuyQualityName, opp.ItemId),
                FontSize = 12,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 3, 0, 6)
            });

            WrapPanel copyBtns = new WrapPanel();
            Button btnCopyPt = new Button
            {
                Content = "📋 Copiar Nome PT-BR (" + opp.SearchNamePt + ")",
                Style = (Style)Resources["MiniButton"],
                Margin = new Thickness(0, 0, 8, 0),
                Padding = new Thickness(8, 4, 8, 4)
            };
            btnCopyPt.Click += (s, e) =>
            {
                FormatHelpers.SafeSetClipboard(opp.SearchNamePt);
                if (onCopyToast != null) onCopyToast("✅ Copiado: \"" + opp.SearchNamePt + "\"");
            };
            Button btnCopyEn = new Button
            {
                Content = "📋 Copiar Nome EN-US (" + opp.SearchNameEn + ")",
                Style = (Style)Resources["MiniButton"],
                Padding = new Thickness(8, 4, 8, 4)
            };
            btnCopyEn.Click += (s, e) =>
            {
                FormatHelpers.SafeSetClipboard(opp.SearchNameEn);
                if (onCopyToast != null) onCopyToast("✅ Copiado: \"" + opp.SearchNameEn + "\"");
            };
            copyBtns.Children.Add(btnCopyPt);
            copyBtns.Children.Add(btnCopyEn);
            titleStack.Children.Add(copyBtns);

            Grid.SetColumn(titleStack, 1);
            header.Children.Add(titleStack);
            root.Children.Add(header);

            if (!string.IsNullOrEmpty(opp.WarningReason))
            {
                Border warnBox = new Border
                {
                    Background = UiTheme.WarnBadgeBg,
                    BorderBrush = UiTheme.WarnBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 14)
                };
                warnBox.Child = new TextBlock
                {
                    Text = "⚠️ " + opp.WarningReason,
                    Foreground = UiTheme.WarnBrush,
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap
                };
                root.Children.Add(warnBox);
            }

            Grid cols = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            cols.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border buyBox = CreateCardBox();
            StackPanel buyStack = new StackPanel();
            string routeDetail = opp.TotalJumps == 0
                ? "MESMA CIDADE (SEM VIAGEM)"
                : string.Format("{0} SALTOS • {1} ZV", opp.TotalJumps, opp.RedZonesToCross);
            buyStack.Children.Add(CreateBoxHeader(string.Format("COMPRA EM {0} ({1})", opp.OriginCity.ToUpperInvariant(), routeDetail)));
            buyStack.Children.Add(CreateKvRow("Método de compra:", opp.BuyMethodLabel, Brushes.White));
            buyStack.Children.Add(CreateKvRow("Preço base da ordem:", opp.RawBuyPrice.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.TextMainBrush));
            buyStack.Children.Add(CreateKvRow("Taxa de criação (2,5%):", "+" + opp.BuySetupFee.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.TextMutedBrush));
            buyStack.Children.Add(CreateKvRow("Custo final / unidade:", opp.UnitBuyCost.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.GoldBrush, true));
            buyStack.Children.Add(CreateKvRow("Atualizado na API:", FormatHelpers.FormatAge(opp.BuyAgeMinutes), UiTheme.TextMutedBrush));
            buyBox.Child = buyStack;
            Grid.SetColumn(buyBox, 0);
            cols.Children.Add(buyBox);

            Border sellBox = CreateCardBox();
            StackPanel sellStack = new StackPanel();
            sellStack.Children.Add(CreateBoxHeader("VENDA EM " + opp.DestMarketLabel.ToUpperInvariant()));
            sellStack.Children.Add(CreateKvRow("Método de venda:", opp.SellMethodLabel, Brushes.White));
            sellStack.Children.Add(CreateKvRow("Preço bruto de venda:", opp.RawSellPrice.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.TextMainBrush));
            sellStack.Children.Add(CreateKvRow("Taxa de listagem:", "-" + opp.SellSetupFee.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.TextMutedBrush));
            sellStack.Children.Add(CreateKvRow("Imposto do mercado:", "-" + opp.SellTax.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.TextMutedBrush));
            sellStack.Children.Add(CreateKvRow("Receita líquida / un.:", opp.UnitNetRevenue.ToString("N0", FormatHelpers.PtBr) + " prata", UiTheme.GreenBrush, true));
            string histInfo = opp.HistoryChecked
                ? string.Format(FormatHelpers.PtBr, "{0:0.0}/dia (Méd 7d: {1:N0})", opp.AvgDailyVolume, opp.AvgPrice7d)
                : "Não verificado";
            sellStack.Children.Add(CreateKvRow("Volume 7d (Americas):", histInfo, UiTheme.TextMutedBrush));
            sellBox.Child = sellStack;
            Grid.SetColumn(sellBox, 2);
            cols.Children.Add(sellBox);

            root.Children.Add(cols);

            int maxSim = Math.Max(1, Math.Min(100, opp.MaxAffordableUnits > 0 ? opp.MaxAffordableUnits : 20));
            int initQty = Math.Max(1, Math.Min(3, maxSim));

            Border simBorder = new Border
            {
                Background = UiTheme.BrushHex("#1D2636"),
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            StackPanel simStack = new StackPanel();

            TextBlock lblQtyHeader = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = UiTheme.GoldBrush };
            simStack.Children.Add(lblQtyHeader);

            Slider slider = new Slider
            {
                Minimum = 1,
                Maximum = maxSim,
                Value = initQty,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Margin = new Thickness(0, 8, 0, 8),
                Cursor = Cursors.Hand
            };
            simStack.Children.Add(slider);

            Grid simTotals = new Grid();
            simTotals.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            simTotals.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            simTotals.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock txtSimCost = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            TextBlock txtSimRev = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = UiTheme.TextMainBrush, HorizontalAlignment = HorizontalAlignment.Center };
            TextBlock txtSimProfit = new TextBlock { FontSize = 14, FontWeight = FontWeights.Bold, Foreground = UiTheme.GreenBrush, HorizontalAlignment = HorizontalAlignment.Right };

            Grid.SetColumn(txtSimCost, 0);
            Grid.SetColumn(txtSimRev, 1);
            Grid.SetColumn(txtSimProfit, 2);
            simTotals.Children.Add(txtSimCost);
            simTotals.Children.Add(txtSimRev);
            simTotals.Children.Add(txtSimProfit);
            simStack.Children.Add(simTotals);

            Action updateSim = () =>
            {
                int q = (int)Math.Round(slider.Value);
                lblQtyHeader.Text = string.Format(FormatHelpers.PtBr, "🧮 Simulador de Quantidade: {0} unid.  (Máximo com sua banca: {1:N0} unid.)", q, opp.MaxAffordableUnits);
                txtSimCost.Text = "Custo: " + (q * opp.UnitBuyCost).ToString("N0", FormatHelpers.PtBr);
                txtSimRev.Text = "Receita Líq.: " + (q * opp.UnitNetRevenue).ToString("N0", FormatHelpers.PtBr);
                txtSimProfit.Text = string.Format(FormatHelpers.PtBr, "Lucro: +{0:N0} (+{1:0.0}%)", q * opp.UnitNetProfit, opp.RoiPercent);
            };
            slider.ValueChanged += (s, e) => updateSim();
            updateSim();

            simBorder.Child = simStack;
            root.Children.Add(simBorder);

            DockPanel bottomBtns = new DockPanel();
            if (onOpenRouteMap != null)
            {
                Button btnMap = new Button
                {
                    Content = "🗺 Demonstrar Rota no Mapa Interativo",
                    Style = (Style)Resources["SecondaryButton"],
                    Foreground = UiTheme.GoldBrush,
                    BorderBrush = UiTheme.GoldDarkBrush
                };
                btnMap.Click += (s, e) =>
                {
                    Close();
                    onOpenRouteMap(opp);
                };
                DockPanel.SetDock(btnMap, Dock.Left);
                bottomBtns.Children.Add(btnMap);
            }

            Button btnClose = new Button
            {
                Content = "Fechar",
                Style = (Style)Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Right,
                Width = 110
            };
            btnClose.Click += (s, e) => Close();
            bottomBtns.Children.Add(btnClose);
            root.Children.Add(bottomBtns);

            Content = root;
        }

        private static Border CreateCardBox()
        {
            return new Border
            {
                Background = UiTheme.BgInputBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12)
            };
        }

        private static TextBlock CreateBoxHeader(string title)
        {
            return new TextBlock
            {
                Text = title,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 8)
            };
        }

        private static Grid CreateKvRow(string label, string val, Brush valBrush, bool bold = false)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock k = new TextBlock { Text = label, FontSize = 12, Foreground = UiTheme.TextMutedBrush };
            TextBlock v = new TextBlock
            {
                Text = val,
                FontSize = 12,
                Foreground = valBrush,
                FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold
            };
            Grid.SetColumn(k, 0);
            Grid.SetColumn(v, 1);
            g.Children.Add(k);
            g.Children.Add(v);
            return g;
        }
    }
}
