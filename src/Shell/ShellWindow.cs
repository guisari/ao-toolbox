using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AOToolbox.Core;

namespace AOToolbox.Shell
{
    public class ShellWindow : Window
    {
        private readonly AppServices _services;
        private readonly List<IToolboxModule> _modules;
        private readonly Dictionary<string, FrameworkElement> _moduleViews = new Dictionary<string, FrameworkElement>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Border> _navButtons = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);

        private StackPanel _moduleNavBar;
        private Grid _contentHost;
        private Border _toastBorder;
        private TextBlock _lblToast;
        private TextBlock _lblCatalogBadge;
        private Button _btnSyncGlobal;
        private DispatcherTimer _toastTimer;
        private string _activeTabKey;

        private const string HubTabKey = "__system_hub__";

        public ShellWindow(AppServices services, List<IToolboxModule> modules)
        {
            _services = services;
            _modules = modules ?? new List<IToolboxModule>();

            _services.OwnerWindow = this;
            _services.ToastCallback = ShowToast;
            _services.NavigateModuleCallback = ActivateModuleTab;
            _services.OpenRouteInMapCallback = HandleOpenRouteInMap;

            Title = AppVersion.FullTitle;
            Width = 1460;
            Height = 890;
            MinWidth = 1080;
            MinHeight = 700;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = UiTheme.BgDarkBrush;
            Foreground = UiTheme.TextMainBrush;
            Icon = UiTheme.CreateAppIcon();

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());

            BuildShellLayout();
            PreviewKeyDown += OnShellPreviewKeyDown;

            _services.Catalog.CatalogUpdated += () =>
            {
                Dispatcher.BeginInvoke(new Action(UpdateCatalogBadge));
            };
            UpdateCatalogBadge();

            if (_modules.Count > 0)
            {
                ActivateModuleTab(_modules[0].Id);
            }
            else
            {
                ActivateModuleTab(HubTabKey);
            }

            Closing += (s, e) =>
            {
                for (int i = 0; i < _modules.Count; i++)
                {
                    try { _modules[i].OnClosing(); } catch { }
                }
            };
        }

        private void OnShellPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F5)
            {
                IToolboxModule active = _modules.Find(m => string.Equals(m.Id, _activeTabKey, StringComparison.OrdinalIgnoreCase));
                if (active != null)
                {
                    active.RefreshModuleData(true);
                    ShowToast("Atualizando preços ao vivo (" + active.Title + ")...");
                    e.Handled = true;
                }
                return;
            }

            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.F)
                {
                    IToolboxModule active = _modules.Find(m => string.Equals(m.Id, _activeTabKey, StringComparison.OrdinalIgnoreCase));
                    if (active != null)
                    {
                        active.FocusSearchBox();
                        e.Handled = true;
                    }
                    return;
                }

                int idx = -1;
                if (e.Key == Key.D1 || e.Key == Key.NumPad1) idx = 0;
                else if (e.Key == Key.D2 || e.Key == Key.NumPad2) idx = 1;
                else if (e.Key == Key.D3 || e.Key == Key.NumPad3) idx = 2;
                else if (e.Key == Key.D4 || e.Key == Key.NumPad4) idx = 3;
                else if (e.Key == Key.D5 || e.Key == Key.NumPad5) idx = 4;
                else if (e.Key == Key.D6 || e.Key == Key.NumPad6)
                {
                    ActivateModuleTab(HubTabKey);
                    e.Handled = true;
                    return;
                }

                if (idx >= 0 && idx < _modules.Count)
                {
                    ActivateModuleTab(_modules[idx].Id);
                    e.Handled = true;
                }
            }
        }

        private void HandleOpenRouteInMap(RoutePlanRequest request)
        {
            if (request == null) return;
            for (int i = 0; i < _modules.Count; i++)
            {
                IRoutePlannerModule routeMod = _modules[i] as IRoutePlannerModule;
                if (routeMod != null)
                {
                    ActivateModuleTab(routeMod.Id);
                    routeMod.OpenRoute(request);
                    ShowToast("Rota carregada no Mapa Interativo: " + (request.OriginCity ?? "") + " → " + (request.DestinationCity ?? "Caerleon"));
                    return;
                }
            }
        }

        private void BuildShellLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border topShell = new Border
            {
                Background = UiTheme.BgShellBarBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 8, 16, 0)
            };

            DockPanel topDock = new DockPanel();

            // Left: Brand + Version
            StackPanel brandPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 20, 8)
            };
            Border logoBadge = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(7),
                Background = UiTheme.BrushHex("#7F1D1D"),
                BorderBrush = UiTheme.GoldBrush,
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(0, 0, 9, 0)
            };
            logoBadge.Child = new TextBlock
            {
                Text = "AO",
                FontSize = 11.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = UiTheme.GoldBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            brandPanel.Children.Add(logoBadge);

            StackPanel titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            StackPanel nameRow = new StackPanel { Orientation = Orientation.Horizontal };
            nameRow.Children.Add(new TextBlock
            {
                Text = "AO TOOLBOX",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            Border verPill = new Border
            {
                Background = UiTheme.CaerBadgeBg,
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            verPill.Child = new TextBlock
            {
                Text = "v" + AppVersion.Version,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            nameRow.Children.Add(verPill);
            titleCol.Children.Add(nameRow);
            titleCol.Children.Add(new TextBlock
            {
                Text = "Americas • F5 Atualiza • Ctrl+F Busca",
                FontSize = 10,
                Foreground = UiTheme.TextMutedBrush
            });
            brandPanel.Children.Add(titleCol);
            DockPanel.SetDock(brandPanel, Dock.Left);
            topDock.Children.Add(brandPanel);

            // Right: Toast Pill + Catalog Status + Sync Button
            StackPanel rightBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(8, 0, 0, 8)
            };

            _toastBorder = new Border
            {
                Background = UiTheme.CaerBadgeBg,
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(9, 3, 9, 3),
                Margin = new Thickness(0, 0, 10, 0),
                Visibility = Visibility.Collapsed
            };
            _lblToast = new TextBlock
            {
                Text = "",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.GoldBrush
            };
            _toastBorder.Child = _lblToast;

            _lblCatalogBadge = new TextBlock
            {
                Text = "● Americas",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.GreenBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            _btnSyncGlobal = new Button
            {
                Content = "↻ Catálogo PT-BR",
                Style = (Style)Resources["SecondaryButton"],
                Padding = new Thickness(9, 4, 9, 4),
                FontSize = 11.5
            };
            _btnSyncGlobal.Click += async (s, e) => await SyncGlobalCatalogAsync();

            rightBar.Children.Add(_toastBorder);
            rightBar.Children.Add(_lblCatalogBadge);
            rightBar.Children.Add(_btnSyncGlobal);
            DockPanel.SetDock(rightBar, Dock.Right);
            topDock.Children.Add(rightBar);

            // Center: Top-level Module Tabs (wrapped in horizontal ScrollViewer for narrow screens)
            _moduleNavBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            for (int i = 0; i < _modules.Count; i++)
            {
                IToolboxModule mod = _modules[i];
                string tip = string.Format("{0} (Atalho: Ctrl+{1})", mod.Subtitle, i + 1);
                Border tabBtn = CreateTopModuleTab(mod.Id, mod.IconGlyph + "  " + mod.Title, tip);
                _navButtons[mod.Id] = tabBtn;
                _moduleNavBar.Children.Add(tabBtn);
            }

            Border hubBtn = CreateTopModuleTab(HubTabKey, "⚙  Módulos", "Gerenciar módulos instalados, atalhos e cache (Ctrl+6)");
            _navButtons[HubTabKey] = hubBtn;
            _moduleNavBar.Children.Add(hubBtn);

            ScrollViewer navScroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _moduleNavBar
            };

            topDock.Children.Add(navScroll);
            topShell.Child = topDock;
            Grid.SetRow(topShell, 0);
            root.Children.Add(topShell);

            _contentHost = new Grid { Background = UiTheme.BgDarkBrush };
            Grid.SetRow(_contentHost, 1);
            root.Children.Add(_contentHost);

            Content = root;
        }

        private Border CreateTopModuleTab(string key, string label, string tooltip)
        {
            Border tab = new Border
            {
                CornerRadius = new CornerRadius(7, 7, 0, 0),
                Padding = new Thickness(11, 8, 11, 9),
                Margin = new Thickness(0, 2, 4, 0),
                BorderThickness = new Thickness(1, 1, 1, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Background = UiTheme.BrushHex("#0E131D"),
                BorderBrush = UiTheme.BorderBrush
            };

            TextBlock txt = new TextBlock
            {
                Text = label,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMutedBrush
            };
            tab.Child = txt;

            tab.MouseLeftButtonUp += (s, e) => ActivateModuleTab(key);
            return tab;
        }

        private void ActivateModuleTab(string key)
        {
            _activeTabKey = key;

            foreach (KeyValuePair<string, Border> kv in _navButtons)
            {
                bool active = string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase);
                kv.Value.Background = active ? UiTheme.BgPanelBrush : UiTheme.BrushHex("#0E131D");
                kv.Value.BorderBrush = active ? UiTheme.GoldBrush : UiTheme.BorderBrush;
                TextBlock tb = kv.Value.Child as TextBlock;
                if (tb != null)
                {
                    tb.Foreground = active ? UiTheme.GoldBrush : UiTheme.TextMutedBrush;
                    tb.FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold;
                }
            }

            FrameworkElement targetView;
            if (!_moduleViews.TryGetValue(key, out targetView))
            {
                if (string.Equals(key, HubTabKey, StringComparison.OrdinalIgnoreCase))
                {
                    targetView = BuildModulesHubView();
                }
                else
                {
                    IToolboxModule mod = _modules.Find(m => string.Equals(m.Id, key, StringComparison.OrdinalIgnoreCase));
                    if (mod != null)
                    {
                        targetView = mod.CreateView(_services);
                    }
                }
                if (targetView != null)
                {
                    _moduleViews[key] = targetView;
                    _contentHost.Children.Add(targetView);
                }
            }

            foreach (UIElement child in _contentHost.Children)
            {
                child.Visibility = ReferenceEquals(child, targetView) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private FrameworkElement BuildModulesHubView()
        {
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(28, 22, 28, 28)
            };

            StackPanel main = new StackPanel { MaxWidth = 960, HorizontalAlignment = HorizontalAlignment.Left };

            main.Children.Add(new TextBlock
            {
                Text = "Central de Módulos — AO Toolbox v" + AppVersion.Version,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            });
            main.Children.Add(new TextBlock
            {
                Text = "Atalhos globais: F5 atualiza os preços ao vivo da aba aberta  •  Ctrl+F foca a barra de busca  •  Ctrl+1 a Ctrl+5 alterna entre as ferramentas  •  Clique em qualquer cabeçalho de coluna para abrir as opções de Ordenar (A→Z ou Z→A) e Filtrar por Texto/Valores.",
                FontSize = 12.5,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 18)
            });

            for (int i = 0; i < _modules.Count; i++)
            {
                IToolboxModule m = _modules[i];
                Border modCard = new Border
                {
                    Background = UiTheme.BgPanelBrush,
                    BorderBrush = UiTheme.BorderBrush,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(16, 12, 16, 12),
                    Margin = new Thickness(0, 0, 0, 9)
                };
                DockPanel dp = new DockPanel();
                Button btnOpen = new Button
                {
                    Content = string.Format("Abrir (Ctrl+{0}) →", i + 1),
                    Style = (Style)Resources["SecondaryButton"],
                    VerticalAlignment = VerticalAlignment.Center
                };
                string modId = m.Id;
                btnOpen.Click += (s, e) => ActivateModuleTab(modId);
                DockPanel.SetDock(btnOpen, Dock.Right);
                dp.Children.Add(btnOpen);

                StackPanel info = new StackPanel();
                info.Children.Add(new TextBlock
                {
                    Text = string.Format("{0}  {1}  (v{2})", m.IconGlyph, m.Title, m.Version),
                    FontSize = 14.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                });
                info.Children.Add(new TextBlock
                {
                    Text = m.Subtitle,
                    FontSize = 12,
                    Foreground = UiTheme.TextMutedBrush,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                dp.Children.Add(info);
                modCard.Child = dp;
                main.Children.Add(modCard);
            }

            Border sysCard = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 8, 0, 0)
            };
            StackPanel sysStack = new StackPanel();
            sysStack.Children.Add(new TextBlock
            {
                Text = "Recursos Compartilhados & Cache Local",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            });

            TextBlock lblCacheDetails = new TextBlock
            {
                FontSize = 12,
                LineHeight = 19,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Action refreshSysText = () =>
            {
                lblCacheDetails.Text = string.Format(FormatHelpers.PtBr,
                    "Servidor: {0}\nCatálogo Oficial PT-BR/EN-US: {1:N0} itens em cache\nÍcones salvos em disco (cache/icons): {2:N0} arquivos PNG\nLicença: {3}",
                    AppVersion.DefaultServerLabel,
                    _services.Catalog.Count,
                    _services.Icons.CachedDiskFilesCount,
                    AppVersion.LicenseName);
            };
            refreshSysText();
            sv.IsVisibleChanged += (s, e) => refreshSysText();
            sysStack.Children.Add(lblCacheDetails);

            Button btnClearIcons = new Button
            {
                Content = "Limpar Cache de Ícones",
                Style = (Style)Resources["SecondaryButton"],
                HorizontalAlignment = HorizontalAlignment.Left
            };
            btnClearIcons.Click += (s, e) =>
            {
                _services.Icons.ClearDiskCache();
                refreshSysText();
                ShowToast("Cache de ícones em disco limpo.");
            };
            sysStack.Children.Add(btnClearIcons);
            sysCard.Child = sysStack;
            main.Children.Add(sysCard);

            sv.Content = main;
            return sv;
        }

        private async Task SyncGlobalCatalogAsync()
        {
            _btnSyncGlobal.IsEnabled = false;
            _btnSyncGlobal.Content = "Sincronizando...";
            try
            {
                bool ok = await Task.Run(() => _services.Catalog.SyncFromGitHub(_services.Http));
                UpdateCatalogBadge();
                ShowToast(ok ? "Catálogo global PT-BR atualizado!" : "Falha ao sincronizar agora; mantendo cache atual.");
            }
            finally
            {
                _btnSyncGlobal.IsEnabled = true;
                _btnSyncGlobal.Content = "↻ Catálogo PT-BR";
            }
        }

        private void UpdateCatalogBadge()
        {
            _lblCatalogBadge.Text = string.Format(FormatHelpers.PtBr, "● Americas • {0:N0} itens", _services.Catalog.Count);
        }

        private void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                _toastBorder.Visibility = Visibility.Collapsed;
                return;
            }
            _lblToast.Text = message;
            _toastBorder.Visibility = Visibility.Visible;

            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.0) };
                _toastTimer.Tick += (s, e) =>
                {
                    _lblToast.Text = "";
                    _toastBorder.Visibility = Visibility.Collapsed;
                    _toastTimer.Stop();
                };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }
    }
}
