using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace AOToolbox.Core
{
    internal class SingleColumnFilterRule
    {
        public string SortMemberPath { get; set; }
        public string OriginalHeader { get; set; }
        public string TextQuery { get; set; }
        public HashSet<string> AllowedFormattedValues { get; set; } // null means all allowed

        public bool IsActive
        {
            get
            {
                return !string.IsNullOrEmpty(TextQuery) || AllowedFormattedValues != null;
            }
        }
    }

    internal class DataGridFilterContext
    {
        public readonly Dictionary<string, SingleColumnFilterRule> Rules =
            new Dictionary<string, SingleColumnFilterRule>(StringComparer.Ordinal);
    }

    public static class UiControls
    {
        private static bool _globalHeaderHandlersRegistered;
        private static Popup _activeHeaderPopup;

        private static readonly DependencyProperty FilterContextProperty =
            DependencyProperty.RegisterAttached(
                "FilterContext",
                typeof(DataGridFilterContext),
                typeof(UiControls),
                new PropertyMetadata(null));

        public static void InitializeGlobalColumnMenus()
        {
            if (_globalHeaderHandlersRegistered) return;
            _globalHeaderHandlersRegistered = true;

            EventManager.RegisterClassHandler(
                typeof(DataGrid),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnDataGridLoaded));

            EventManager.RegisterClassHandler(
                typeof(DataGridColumnHeader),
                ButtonBase.ClickEvent,
                new RoutedEventHandler(OnColumnHeaderClicked));
        }

        private static void OnDataGridLoaded(object sender, RoutedEventArgs e)
        {
            DataGrid dg = sender as DataGrid;
            if (dg != null)
            {
                dg.Sorting -= OnDataGridSortingIntercept;
                dg.Sorting += OnDataGridSortingIntercept;
            }
        }

        private static void OnDataGridSortingIntercept(object sender, DataGridSortingEventArgs e)
        {
            // Prevent default single-click toggle sorting; sorting and filtering are chosen explicitly in the header popup
            e.Handled = true;
        }

        private static void OnColumnHeaderClicked(object sender, RoutedEventArgs e)
        {
            DataGridColumnHeader header = sender as DataGridColumnHeader;
            if (header == null || header.Column == null) return;

            string sortPath = header.Column.SortMemberPath;
            if (string.IsNullOrEmpty(sortPath)) return;

            DataGrid grid = FindParentDataGrid(header);
            if (grid == null || grid.ItemsSource == null) return;

            grid.Sorting -= OnDataGridSortingIntercept;
            grid.Sorting += OnDataGridSortingIntercept;

            e.Handled = true;
            OpenColumnMenuPopup(grid, header, header.Column, sortPath);
        }

        private static DataGrid FindParentDataGrid(DependencyObject start)
        {
            DependencyObject curr = start;
            while (curr != null)
            {
                DataGrid dg = curr as DataGrid;
                if (dg != null) return dg;
                curr = VisualTreeHelper.GetParent(curr);
            }
            return null;
        }

        private static DataGridFilterContext GetOrCreateContext(DataGrid grid)
        {
            DataGridFilterContext ctx = grid.GetValue(FilterContextProperty) as DataGridFilterContext;
            if (ctx == null)
            {
                ctx = new DataGridFilterContext();
                grid.SetValue(FilterContextProperty, ctx);
            }
            return ctx;
        }

        private static void OpenColumnMenuPopup(
            DataGrid grid,
            DataGridColumnHeader header,
            DataGridColumn column,
            string sortPath)
        {
            if (_activeHeaderPopup != null)
            {
                _activeHeaderPopup.IsOpen = false;
                _activeHeaderPopup = null;
            }

            DataGridFilterContext ctx = GetOrCreateContext(grid);
            SingleColumnFilterRule rule;
            if (!ctx.Rules.TryGetValue(sortPath, out rule))
            {
                string rawHdr = column.Header != null ? column.Header.ToString() : sortPath;
                if (rawHdr.StartsWith("⧩ ", StringComparison.Ordinal)) rawHdr = rawHdr.Substring(2);
                rule = new SingleColumnFilterRule
                {
                    SortMemberPath = sortPath,
                    OriginalHeader = rawHdr,
                    TextQuery = "",
                    AllowedFormattedValues = null
                };
                ctx.Rules[sortPath] = rule;
            }

            // Collect distinct formatted values present in this column (ignoring this column's own rule, keeping other columns' rules)
            Dictionary<string, int> distinctCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (object rowObj in grid.ItemsSource)
            {
                if (rowObj == null) continue;
                if (!PassesOtherColumnRules(rowObj, ctx, sortPath)) continue;

                string disp = ExtractFormattedValue(rowObj, sortPath);
                int c;
                if (distinctCounts.TryGetValue(disp, out c)) distinctCounts[disp] = c + 1;
                else distinctCounts[disp] = 1;
            }

            List<string> sortedValues = distinctCounts.Keys.ToList();
            sortedValues.Sort(CompareDisplayStringsNaturally);

            Popup popup = new Popup
            {
                PlacementTarget = header,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade
            };

            Border outer = new Border
            {
                Background = UiTheme.BrushHex("#F8101723"),
                BorderBrush = UiTheme.GoldBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 10, 11, 10),
                Width = 288,
                Margin = new Thickness(0, 2, 0, 0)
            };

            StackPanel root = new StackPanel();

            // Title row
            DockPanel titleRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button btnCloseX = new Button
            {
                Content = "✕",
                FontSize = 10,
                Foreground = UiTheme.TextMutedBrush,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            btnCloseX.Click += (s, e) => popup.IsOpen = false;
            DockPanel.SetDock(btnCloseX, Dock.Right);
            titleRow.Children.Add(btnCloseX);

            titleRow.Children.Add(new TextBlock
            {
                Text = "Coluna: " + rule.OriginalHeader,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                VerticalAlignment = VerticalAlignment.Center
            });
            root.Children.Add(titleRow);

            // Section 1: Two Separate Explicit Sort Buttons (A -> Z and Z -> A)
            bool isAsc = column.SortDirection == ListSortDirection.Ascending;
            bool isDesc = column.SortDirection == ListSortDirection.Descending;

            Button btnSortAz = CreatePopupSortButton(
                "▲   Ordenar de A → Z  (Menor → Maior)",
                isAsc);
            btnSortAz.Margin = new Thickness(0, 0, 0, 5);
            btnSortAz.Click += (s, e) =>
            {
                ApplyColumnSort(grid, sortPath, ListSortDirection.Ascending);
                popup.IsOpen = false;
            };
            root.Children.Add(btnSortAz);

            Button btnSortZa = CreatePopupSortButton(
                "▼   Ordenar de Z → A  (Maior → Menor)",
                isDesc);
            btnSortZa.Margin = new Thickness(0, 0, 0, 9);
            btnSortZa.Click += (s, e) =>
            {
                ApplyColumnSort(grid, sortPath, ListSortDirection.Descending);
                popup.IsOpen = false;
            };
            root.Children.Add(btnSortZa);

            // Divider
            root.Children.Add(new Border
            {
                Height = 1,
                Background = UiTheme.BorderBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            // Section 2: Text & Displayed Values Filter
            root.Children.Add(new TextBlock
            {
                Text = "Filtro de texto / valores demonstrados:",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });

            TextBox txtColFilter;
            Border filterInputBorder = CreateSearchBox("Digite texto ou número p/ filtrar...", out txtColFilter);
            txtColFilter.Text = rule.TextQuery ?? "";
            filterInputBorder.Margin = new Thickness(0, 0, 0, 7);
            root.Children.Add(filterInputBorder);

            // Checklist of distinct values
            Border listBoxBorder = new Border
            {
                Background = UiTheme.BgInputBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 5, 7, 5),
                Margin = new Thickness(0, 0, 0, 9)
            };
            ScrollViewer listScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 158
            };
            StackPanel checkStack = new StackPanel();
            listScroll.Content = checkStack;
            listBoxBorder.Child = listScroll;
            root.Children.Add(listBoxBorder);

            CheckBox chkSelectAll = new CheckBox
            {
                Content = "(Marcar / Desmarcar Todos)",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                IsChecked = rule.AllowedFormattedValues == null,
                Margin = new Thickness(0, 0, 0, 5)
            };

            List<KeyValuePair<string, CheckBox>> valueCheckboxes = new List<KeyValuePair<string, CheckBox>>();
            bool suppressCheckSync = false;

            Action rebuildChecklist = () =>
            {
                suppressCheckSync = true;
                checkStack.Children.Clear();
                valueCheckboxes.Clear();

                string subQuery = NormalizeSearch(txtColFilter.Text);
                List<string> matchingDistinct = new List<string>();
                for (int i = 0; i < sortedValues.Count; i++)
                {
                    if (string.IsNullOrEmpty(subQuery) || NormalizeSearch(sortedValues[i]).Contains(subQuery))
                    {
                        matchingDistinct.Add(sortedValues[i]);
                    }
                }

                if (matchingDistinct.Count == 0)
                {
                    checkStack.Children.Add(new TextBlock
                    {
                        Text = "Nenhum valor correspondente nesta coluna.",
                        FontSize = 11,
                        Foreground = UiTheme.TextMutedBrush,
                        Margin = new Thickness(2, 4, 2, 4)
                    });
                    suppressCheckSync = false;
                    return;
                }

                checkStack.Children.Add(chkSelectAll);

                int limit = Math.Min(120, matchingDistinct.Count);
                bool allChecked = true;
                for (int i = 0; i < limit; i++)
                {
                    string val = matchingDistinct[i];
                    int cnt = distinctCounts[val];
                    bool isChecked = rule.AllowedFormattedValues == null || rule.AllowedFormattedValues.Contains(val);
                    if (!isChecked) allChecked = false;

                    string displayLabel = string.IsNullOrEmpty(val) ? "(Vazio)" : val;
                    CheckBox cb = new CheckBox
                    {
                        Content = string.Format("{0}  ({1})", displayLabel, cnt),
                        FontSize = 11.5,
                        Foreground = UiTheme.TextMainBrush,
                        IsChecked = isChecked,
                        Margin = new Thickness(0, 0, 0, 3)
                    };
                    cb.Checked += (s, ev) =>
                    {
                        if (suppressCheckSync) return;
                        UpdateSelectAllState(chkSelectAll, valueCheckboxes, ref suppressCheckSync);
                    };
                    cb.Unchecked += (s, ev) =>
                    {
                        if (suppressCheckSync) return;
                        UpdateSelectAllState(chkSelectAll, valueCheckboxes, ref suppressCheckSync);
                    };
                    valueCheckboxes.Add(new KeyValuePair<string, CheckBox>(val, cb));
                    checkStack.Children.Add(cb);
                }

                chkSelectAll.IsChecked = allChecked;
                suppressCheckSync = false;
            };

            chkSelectAll.Checked += (s, ev) =>
            {
                if (suppressCheckSync) return;
                suppressCheckSync = true;
                for (int i = 0; i < valueCheckboxes.Count; i++) valueCheckboxes[i].Value.IsChecked = true;
                suppressCheckSync = false;
            };
            chkSelectAll.Unchecked += (s, ev) =>
            {
                if (suppressCheckSync) return;
                suppressCheckSync = true;
                for (int i = 0; i < valueCheckboxes.Count; i++) valueCheckboxes[i].Value.IsChecked = false;
                suppressCheckSync = false;
            };

            rebuildChecklist();

            Action applyCurrentSelection = () =>
            {
                rule.TextQuery = (txtColFilter.Text ?? "").Trim();

                if (valueCheckboxes.Count > 0)
                {
                    int checkedCount = 0;
                    HashSet<string> chosen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < valueCheckboxes.Count; i++)
                    {
                        if (valueCheckboxes[i].Value.IsChecked == true)
                        {
                            checkedCount++;
                            chosen.Add(valueCheckboxes[i].Key);
                        }
                    }

                    // If user unchecked specific items, enforce AllowedFormattedValues; if all visible are checked, rely on TextQuery
                    if (checkedCount < valueCheckboxes.Count)
                    {
                        rule.AllowedFormattedValues = chosen;
                    }
                    else
                    {
                        rule.AllowedFormattedValues = null;
                    }
                }
                else
                {
                    rule.AllowedFormattedValues = null;
                }

                RefreshGridColumnFilters(grid, ctx);
            };

            txtColFilter.TextChanged += (s, ev) =>
            {
                rule.AllowedFormattedValues = null;
                rebuildChecklist();
                rule.TextQuery = (txtColFilter.Text ?? "").Trim();
                RefreshGridColumnFilters(grid, ctx);
            };

            txtColFilter.KeyDown += (s, ev) =>
            {
                if (ev.Key == Key.Enter)
                {
                    applyCurrentSelection();
                    popup.IsOpen = false;
                    ev.Handled = true;
                }
            };

            // Bottom Action Buttons
            DockPanel actions = new DockPanel();

            Button btnApply = CreatePopupActionButton("Aplicar", true);
            btnApply.Click += (s, ev) =>
            {
                applyCurrentSelection();
                popup.IsOpen = false;
            };

            Button btnClearCol = CreatePopupActionButton("Limpar Coluna", false);
            btnClearCol.Margin = new Thickness(5, 0, 0, 0);
            btnClearCol.Click += (s, ev) =>
            {
                rule.TextQuery = "";
                rule.AllowedFormattedValues = null;
                RefreshGridColumnFilters(grid, ctx);
                popup.IsOpen = false;
            };

            int totalActiveCols = ctx.Rules.Values.Count(r => r.IsActive);
            Button btnClearAll = CreatePopupActionButton("Limpar Tudo", false);
            btnClearAll.Margin = new Thickness(5, 0, 0, 0);
            btnClearAll.Visibility = totalActiveCols > 1 ? Visibility.Visible : Visibility.Collapsed;
            btnClearAll.Click += (s, ev) =>
            {
                foreach (SingleColumnFilterRule r in ctx.Rules.Values)
                {
                    r.TextQuery = "";
                    r.AllowedFormattedValues = null;
                }
                RefreshGridColumnFilters(grid, ctx);
                popup.IsOpen = false;
            };

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal };
            btnRow.Children.Add(btnApply);
            btnRow.Children.Add(btnClearCol);
            btnRow.Children.Add(btnClearAll);
            actions.Children.Add(btnRow);
            root.Children.Add(actions);

            outer.Child = root;
            popup.Child = outer;
            _activeHeaderPopup = popup;
            popup.Opened += (s, ev) => txtColFilter.Focus();
            popup.IsOpen = true;
        }

        private static void UpdateSelectAllState(
            CheckBox chkSelectAll,
            List<KeyValuePair<string, CheckBox>> boxes,
            ref bool suppress)
        {
            suppress = true;
            bool all = true;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].Value.IsChecked != true) { all = false; break; }
            }
            chkSelectAll.IsChecked = all;
            suppress = false;
        }

        private static Button CreatePopupSortButton(string text, bool active)
        {
            Border bd = new Border
            {
                Background = active ? UiTheme.BrushHex("#282112") : UiTheme.BrushHex("#172030"),
                BorderBrush = active ? UiTheme.GoldBrush : UiTheme.BrushHex("#2C3B55"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 6, 10, 6)
            };
            bd.Child = new TextBlock
            {
                Text = text,
                FontSize = 11.5,
                FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold,
                Foreground = active ? UiTheme.GoldBrush : UiTheme.TextMainBrush
            };

            Button btn = new Button
            {
                Content = bd,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            return btn;
        }

        private static Button CreatePopupActionButton(string text, bool primary)
        {
            Border bd = new Border
            {
                Background = primary ? UiTheme.GoldBrush : UiTheme.BrushHex("#1A2333"),
                BorderBrush = primary ? UiTheme.GoldBrush : UiTheme.BrushHex("#2E3E59"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(9, 4, 9, 4)
            };
            bd.Child = new TextBlock
            {
                Text = text,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = primary ? UiTheme.BgDarkBrush : UiTheme.TextMainBrush
            };

            return new Button
            {
                Content = bd,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Cursor = Cursors.Hand
            };
        }

        private static void RefreshGridColumnFilters(DataGrid grid, DataGridFilterContext ctx)
        {
            if (grid == null || grid.ItemsSource == null) return;

            // Update Header visual funnel indicator ("⧩ ")
            for (int i = 0; i < grid.Columns.Count; i++)
            {
                DataGridColumn col = grid.Columns[i];
                if (string.IsNullOrEmpty(col.SortMemberPath)) continue;

                SingleColumnFilterRule r;
                if (ctx.Rules.TryGetValue(col.SortMemberPath, out r))
                {
                    col.Header = r.IsActive ? ("⧩ " + r.OriginalHeader) : r.OriginalHeader;
                }
            }

            ICollectionView view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
            if (view == null) return;

            bool anyActive = ctx.Rules.Values.Any(r => r.IsActive);
            if (!anyActive)
            {
                view.Filter = null;
            }
            else
            {
                view.Filter = item => PassesAllColumnRules(item, ctx);
            }
            view.Refresh();
        }

        private static bool PassesOtherColumnRules(object rowObj, DataGridFilterContext ctx, string ignoredSortPath)
        {
            foreach (KeyValuePair<string, SingleColumnFilterRule> kv in ctx.Rules)
            {
                if (string.Equals(kv.Key, ignoredSortPath, StringComparison.Ordinal)) continue;
                if (!kv.Value.IsActive) continue;
                if (!MatchesSingleRule(rowObj, kv.Value)) return false;
            }
            return true;
        }

        private static bool PassesAllColumnRules(object rowObj, DataGridFilterContext ctx)
        {
            if (rowObj == null) return false;
            foreach (KeyValuePair<string, SingleColumnFilterRule> kv in ctx.Rules)
            {
                if (!kv.Value.IsActive) continue;
                if (!MatchesSingleRule(rowObj, kv.Value)) return false;
            }
            return true;
        }

        private static bool MatchesSingleRule(object rowObj, SingleColumnFilterRule rule)
        {
            string formatted = ExtractFormattedValue(rowObj, rule.SortMemberPath);

            if (rule.AllowedFormattedValues != null && !rule.AllowedFormattedValues.Contains(formatted))
                return false;

            if (!string.IsNullOrEmpty(rule.TextQuery))
            {
                string normQuery = NormalizeSearch(rule.TextQuery);
                string normFormatted = NormalizeSearch(formatted);
                string digitsOnlyFormatted = formatted.Replace(".", "").Replace(",", "");
                string digitsOnlyQuery = rule.TextQuery.Replace(".", "").Replace(",", "").Trim();

                bool match = normFormatted.Contains(normQuery) ||
                             (!string.IsNullOrEmpty(digitsOnlyQuery) && digitsOnlyFormatted.IndexOf(digitsOnlyQuery, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!match) return false;
            }

            return true;
        }

        private static string ExtractFormattedValue(object obj, string propertyPath)
        {
            if (obj == null || string.IsNullOrEmpty(propertyPath)) return "";

            object curr = obj;
            string[] segments = propertyPath.Split('.');
            for (int i = 0; i < segments.Length; i++)
            {
                if (curr == null) return "";
                PropertyInfo prop = curr.GetType().GetProperty(segments[i], BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) return "";
                curr = prop.GetValue(curr, null);
            }

            if (curr == null) return "";
            if (curr is string) return (string)curr;
            if (curr is bool) return ((bool)curr) ? "Sim" : "Não";
            if (curr is int || curr is long)
            {
                return Convert.ToInt64(curr, CultureInfo.InvariantCulture).ToString("N0", FormatHelpers.PtBr);
            }
            if (curr is double || curr is float || curr is decimal)
            {
                return Convert.ToDouble(curr, CultureInfo.InvariantCulture).ToString("0.0", FormatHelpers.PtBr);
            }
            return curr.ToString();
        }

        private static int CompareDisplayStringsNaturally(string a, string b)
        {
            double na;
            double nb;
            bool pa = TryParsePtBrNumber(a, out na);
            bool pb = TryParsePtBrNumber(b, out nb);
            if (pa && pb) return na.CompareTo(nb);
            return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
        }

        private static bool TryParsePtBrNumber(string s, out double val)
        {
            val = 0;
            if (string.IsNullOrEmpty(s)) return false;
            string clean = s.Replace(".", "").Replace("%", "").Replace("+", "").Trim().Replace(',', '.');
            return double.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out val);
        }

        private static string NormalizeSearch(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string normD = text.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder(normD.Length);
            for (int i = 0; i < normD.Length; i++)
            {
                UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(normD[i]);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(char.ToLowerInvariant(normD[i]));
                }
            }
            return sb.ToString();
        }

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
                FontSize = 12,
                Foreground = UiTheme.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Margin = new Thickness(2, 0, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(watermark, 1);
            g.Children.Add(watermark);

            TextBox tb = new TextBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(2, 6, 2, 6),
                FontSize = 12,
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
