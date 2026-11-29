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

            Title = AppVersion.FullTitle;
            Width = 1440;
            Height = 890;
            MinWidth = 1080;
            MinHeight = 700;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = UiTheme.BgDarkBrush;
            Foreground = UiTheme.TextMainBrush;
            Icon = UiTheme.CreateAppIcon();

            Resources.MergedDictionaries.Add(UiTheme.BuildThemeResources());

            BuildShellLayout();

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

        private void BuildShellLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top Shell Navigation Bar (Global Module Switcher)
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
                Margin = new Thickness(0, 0, 22, 8)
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
                FontSize = 14,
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
                Margin = new Thickness(7, 0, 0, 0),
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
                Text = "Albion Online • Americas",
                FontSize = 10.5,
                Foreground = UiTheme.TextMutedBrush
            });
            brandPanel.Children.Add(titleCol);
            DockPanel.SetDock(brandPanel, Dock.Left);
            topDock.Children.Add(brandPanel);

            // Right: Global Toast + Catalog Status + Sync Button
            StackPanel rightBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(10, 0, 0, 8)
            };
            _lblToast = new TextBlock
            {
                Text = "",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            };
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

            rightBar.Children.Add(_lblToast);
            rightBar.Children.Add(_lblCatalogBadge);
            rightBar.Children.Add(_btnSyncGlobal);
            DockPanel.SetDock(rightBar, Dock.Right);
            topDock.Children.Add(rightBar);

            // Center: Top-level Module Tabs
            _moduleNavBar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            for (int i = 0; i < _modules.Count; i++)
            {
                IToolboxModule mod = _modules[i];
                Border tabBtn = CreateTopModuleTab(mod.Id, mod.IconGlyph + "  " + mod.Title, mod.Subtitle);
                _navButtons[mod.Id] = tabBtn;
                _moduleNavBar.Children.Add(tabBtn);
            }

            Border hubBtn = CreateTopModuleTab(HubTabKey, "🧩  Módulos & Sobre", "Gerenciar módulos instalados, cache e informações da v1.0.0");
            _navButtons[HubTabKey] = hubBtn;
            _moduleNavBar.Children.Add(hubBtn);

            topDock.Children.Add(_moduleNavBar);
            topShell.Child = topDock;
            Grid.SetRow(topShell, 0);
            root.Children.Add(topShell);

            // Module Content Host
            _contentHost = new Grid { Background = UiTheme.BgDarkBrush };
            Grid.SetRow(_contentHost, 1);
            root.Children.Add(_contentHost);

            Content = root;
        }

        private Border CreateTopModuleTab(string key, string label, string tooltip)
        {
            Border tab = new Border
            {
                CornerRadius = new CornerRadius(8, 8, 0, 0),
                Padding = new Thickness(12, 8, 12, 9),
                Margin = new Thickness(0, 2, 5, 0),
                BorderThickness = new Thickness(1, 1, 1, 0),
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Background = UiTheme.BrushHex("#121722"),
                BorderBrush = UiTheme.BorderBrush
            };

            TextBlock txt = new TextBlock
            {
                Text = label,
                FontSize = 12.5,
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
                kv.Value.Background = active ? UiTheme.BgPanelBrush : UiTheme.BrushHex("#121722");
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
                Padding = new Thickness(28, 24, 28, 28)
            };

            StackPanel main = new StackPanel { MaxWidth = 960, HorizontalAlignment = HorizontalAlignment.Left };

            main.Children.Add(new TextBlock
            {
                Text = "🧩 Central de Módulos — AO Toolbox v" + AppVersion.Version,
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 6)
            });
            main.Children.Add(new TextBlock
            {
                Text = "O AO Toolbox foi projetado com arquitetura modular aberta (MIT License): cada ferramenta funciona em sua própria aba isolada, compartilhando o catálogo oficial em PT-BR/EN-US e o cache local de ícones.",
                FontSize = 13,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 20)
            });

            main.Children.Add(new TextBlock
            {
                Text = "MÓDULOS ATIVOS NESTA VERSÃO",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(0, 0, 0, 10)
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
                    Padding = new Thickness(16, 14, 16, 14),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                DockPanel dp = new DockPanel();
                Button btnOpen = new Button
                {
                    Content = "Abrir Aba →",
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
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                });
                info.Children.Add(new TextBlock
                {
                    Text = m.Subtitle,
                    FontSize = 12.5,
                    Foreground = UiTheme.TextMutedBrush,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                dp.Children.Add(info);
                modCard.Child = dp;
                main.Children.Add(modCard);
            }

            // Future Expansion Card
            Border futureCard = new Border
            {
                Background = UiTheme.BrushHex("#121824"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 8, 0, 20)
            };
            StackPanel fStack = new StackPanel();
            fStack.Children.Add(new TextBlock
            {
                Text = "➕ Arquitetura Pronta para Próximos Módulos",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            });
            fStack.Children.Add(new TextBlock
            {
                Text = "Novas abas (ex.: Calculadora de Refino com Foco, Crafting nas Reais/HO, Ilhas & Fazendas, Custo de Builds ou Contrabandistas) podem ser adicionadas em src/Modules/<NomeDoModulo>/ implementando IToolboxModule, sem alterar os módulos existentes.",
                FontSize = 12.5,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            futureCard.Child = fStack;
            main.Children.Add(futureCard);

            // Cache & Shared Services Card
            Border sysCard = new Border
            {
                Background = UiTheme.BgPanelBrush,
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 14, 16, 14)
            };
            StackPanel sysStack = new StackPanel();
            sysStack.Children.Add(new TextBlock
            {
                Text = "⚙️ Recursos Compartilhados & Manutenção Local",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 8)
            });

            TextBlock lblCacheDetails = new TextBlock
            {
                FontSize = 12.5,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Action refreshSysText = () =>
            {
                lblCacheDetails.Text = string.Format(FormatHelpers.PtBr,
                    "Servidor de Dados: {0}\nItens no Catálogo Oficial PT-BR/EN-US: {1:N0} itens\nÍcones salvos em disco (cache/icons): {2:N0} arquivos PNG\nLicença: {3}",
                    AppVersion.DefaultServerLabel,
                    _services.Catalog.Count,
                    _services.Icons.CachedDiskFilesCount,
                    AppVersion.LicenseName);
            };
            refreshSysText();
            sv.IsVisibleChanged += (s, e) => refreshSysText();
            sysStack.Children.Add(lblCacheDetails);

            WrapPanel sysBtns = new WrapPanel();
            Button btnClearIcons = new Button
            {
                Content = "🗑️ Limpar Cache de Ícones",
                Style = (Style)Resources["SecondaryButton"],
                Margin = new Thickness(0, 0, 10, 0)
            };
            btnClearIcons.Click += (s, e) =>
            {
                _services.Icons.ClearDiskCache();
                refreshSysText();
                ShowToast("✅ Cache de ícones em disco limpo.");
            };
            sysBtns.Children.Add(btnClearIcons);
            sysStack.Children.Add(sysBtns);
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
                ShowToast(ok
                    ? "✅ Catálogo global PT-BR atualizado!"
                    : "⚠️ Falha ao baixar catálogo agora; mantendo cache atual.");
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
            _lblToast.Text = message ?? "";
            if (_toastTimer == null)
            {
                _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
                _toastTimer.Tick += (s, e) =>
                {
                    _lblToast.Text = "";
                    _toastTimer.Stop();
                };
            }
            _toastTimer.Stop();
            _toastTimer.Start();
        }
    }
}
