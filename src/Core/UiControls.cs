using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace AOToolbox.Core
{
    public static class UiControls
    {
        public static DataGridTemplateColumn CreateColumn(
            string header,
            string sortMemberPath,
            DataGridLength width,
            string cellTemplateXaml)
        {
            DataGridTemplateColumn col = new DataGridTemplateColumn
            {
                Header = header,
                Width = width,
                CanUserSort = !string.IsNullOrEmpty(sortMemberPath),
                SortMemberPath = sortMemberPath,
                CellTemplate = (DataTemplate)XamlReader.Parse(cellTemplateXaml)
            };
            return col;
        }

        public static void ApplyColumnSort(DataGrid grid, string sortMemberPath, ListSortDirection direction)
        {
            if (grid == null || grid.ItemsSource == null || string.IsNullOrEmpty(sortMemberPath)) return;

            ICollectionView view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
            if (view == null) return;

            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new SortDescription(sortMemberPath, direction));

            for (int i = 0; i < grid.Columns.Count; i++)
            {
                DataGridColumn c = grid.Columns[i];
                if (string.Equals(c.SortMemberPath, sortMemberPath, StringComparison.Ordinal))
                {
                    c.SortDirection = direction;
                }
                else
                {
                    c.SortDirection = null;
                }
            }
            view.Refresh();
        }

        public static Border CreateSearchBox(string placeholderText, out TextBox innerBox)
        {
            Border wrap = new Border
            {
                Background = UiTheme.BgInputBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(9, 0, 6, 0)
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock icon = new TextBlock
            {
                Text = "⌕",
                FontSize = 14,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 1)
            };
            Grid.SetColumn(icon, 0);
            g.Children.Add(icon);

            TextBlock watermark = new TextBlock
            {
                Text = placeholderText,
                FontSize = 12.5,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Margin = new Thickness(2, 0, 0, 0)
            };
            Grid.SetColumn(watermark, 1);
            g.Children.Add(watermark);

            TextBox tb = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(2, 6, 2, 6),
                FontSize = 12.5,
                Foreground = UiTheme.TextMainBrush
            };
            Grid.SetColumn(tb, 1);
            g.Children.Add(tb);

            Button clearBtn = new Button
            {
                Content = "✕",
                FontSize = 10.5,
                Foreground = UiTheme.TextMutedBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(5, 2, 5, 2),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Limpar busca"
            };
            Grid.SetColumn(clearBtn, 2);
            g.Children.Add(clearBtn);

            tb.TextChanged += (s, e) =>
            {
                bool empty = string.IsNullOrEmpty(tb.Text);
                watermark.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                clearBtn.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            };
            tb.GotKeyboardFocus += (s, e) => wrap.BorderBrush = UiTheme.GoldBrush;
            tb.LostKeyboardFocus += (s, e) => wrap.BorderBrush = UiTheme.BorderBrush;

            clearBtn.Click += (s, e) =>
            {
                tb.Text = "";
                tb.Focus();
            };

            innerBox = tb;
            wrap.Child = g;
            return wrap;
        }

        public static Expander CreateFilterExpander(string title, string subtitle, UIElement content, bool expanded = false)
        {
            StackPanel headerStack = new StackPanel();
            headerStack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush
            });
            if (!string.IsNullOrEmpty(subtitle))
            {
                headerStack.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    FontSize = 10.5,
                    Foreground = UiTheme.TextMutedBrush,
                    Margin = new Thickness(0, 1, 0, 0)
                });
            }

            return new Expander
            {
                Header = headerStack,
                Content = content,
                IsExpanded = expanded,
                Margin = new Thickness(0, 0, 0, 9)
            };
        }

        public static Border CreateKpiCard(string kicker, out TextBlock valueBlock, out TextBlock subBlock, Brush accentBrush, bool emphasized = false)
        {
            Border card = new Border
            {
                Background = emphasized ? UiTheme.BrushHex("#11231F") : UiTheme.BgPanelBrush,
                BorderBrush = emphasized ? UiTheme.BrushHex("#245C46") : UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 10, 14, 10)
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = kicker,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.TextMutedBrush
            });
            valueBlock = new TextBlock
            {
                Text = "—",
                FontSize = 17.5,
                FontWeight = FontWeights.Bold,
                Foreground = accentBrush,
                Margin = new Thickness(0, 3, 0, 2),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            subBlock = new TextBlock
            {
                Text = "Aguardando leitura...",
                FontSize = 11,
                Foreground = UiTheme.TextMutedBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            sp.Children.Add(valueBlock);
            sp.Children.Add(subBlock);
            card.Child = sp;
            return card;
        }
    }
}
