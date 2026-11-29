using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using AOToolbox.Core;

namespace AOToolbox.Modules.RoutePlanner
{
    public class InteractiveMapControl : Border
    {
        private readonly RoyalContinentGraph _graph;
        private readonly AppServices _services;
        private readonly Grid _viewportGrid;
        private readonly Canvas _mapCanvas;
        private readonly Canvas _terrainLayer;
        private readonly Canvas _edgeLayer;
        private readonly Canvas _routeLayer;
        private readonly Canvas _highlightLayer;
        private readonly Canvas _nodeLayer;
        private readonly Canvas _badgeLayer;

        private readonly ScaleTransform _scaleTransform;
        private readonly TranslateTransform _translateTransform;

        private readonly TextBlock _inspTitle;
        private readonly TextBlock _inspBadges;
        private readonly TextBlock _inspResources;
        private readonly TextBlock _inspNote;
        private readonly TextBlock _lblZoomPct;
        private readonly TextBlock _lblResourceMatchCount;

        private readonly Dictionary<string, Border> _resFilterButtons = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, Border> _tierFilterButtons = new Dictionary<int, Border>();

        private ComputedRouteResult _currentRoute;
        private string _activeResourceFilter = ""; // "", "WOOD", "ORE", "FIBER", "HIDE", "ROCK"
        private int _activeResourceMinTier = 0;    // 0, 4, 5, 6, 7
        private bool _primaryAbundantOnly = false;

        private int _labelMode = 0; // 0 = Auto (Smart LOD), 1 = All 136 Zones, 2 = Route/Highlighted Only
        private bool _isPanning;
        private Point _panStartMouse;
        private Point _panStartOffset;

        public event Action<RoyalZoneNode, bool> NodeLeftClicked;
        public event Action<RoyalZoneNode> NodeRightClicked;

        public InteractiveMapControl(RoyalContinentGraph graph, AppServices services)
        {
            _graph = graph;
            _services = services;
            Background = UiTheme.BrushHex("#102233");
            BorderBrush = UiTheme.GoldDarkBrush;
            BorderThickness = new Thickness(1.2);
            CornerRadius = new CornerRadius(8);
            ClipToBounds = true;

            _viewportGrid = new Grid { Background = Brushes.Transparent, ClipToBounds = true };

            _mapCanvas = new Canvas
            {
                Width = RoyalContinentGraph.MapWidth,
                Height = RoyalContinentGraph.MapHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            TransformGroup tg = new TransformGroup();
            _scaleTransform = new ScaleTransform(1.0, 1.0);
            _translateTransform = new TranslateTransform(0.0, 0.0);
            tg.Children.Add(_scaleTransform);
            tg.Children.Add(_translateTransform);
            _mapCanvas.RenderTransform = tg;

            _terrainLayer = new Canvas { IsHitTestVisible = false };
            _edgeLayer = new Canvas { IsHitTestVisible = false };
            _routeLayer = new Canvas { IsHitTestVisible = false };
            _highlightLayer = new Canvas { IsHitTestVisible = false };
            _nodeLayer = new Canvas();
            _badgeLayer = new Canvas { IsHitTestVisible = false };

            _mapCanvas.Children.Add(_terrainLayer);
            _mapCanvas.Children.Add(_edgeLayer);
            _mapCanvas.Children.Add(_routeLayer);
            _mapCanvas.Children.Add(_highlightLayer);
            _mapCanvas.Children.Add(_nodeLayer);
            _mapCanvas.Children.Add(_badgeLayer);

            _viewportGrid.Children.Add(_mapCanvas);

            // Top Resource Filter Bar (In-Game Style with Albion Icons)
            Border resFilterOverlay = BuildResourceFilterOverlay(out _lblResourceMatchCount);
            _viewportGrid.Children.Add(resFilterOverlay);

            // Bottom-Right Legend Overlay
            Border legendOverlay = BuildLegendOverlay();
            _viewportGrid.Children.Add(legendOverlay);

            // Top-Right Zoom & Labels Toolbar
            Border zoomToolbar = BuildZoomToolbar(out _lblZoomPct);
            _viewportGrid.Children.Add(zoomToolbar);

            // Bottom-Left Hover Zone Inspector Card
            Border inspectorCard = BuildInspectorCard(out _inspTitle, out _inspBadges, out _inspResources, out _inspNote);
            _viewportGrid.Children.Add(inspectorCard);

            Child = _viewportGrid;

            DrawPaintedTerrainAndCompass();
            DrawCobblestoneRoads();
            RedrawDynamicLayers();

            _viewportGrid.MouseWheel += OnViewportMouseWheel;
            _viewportGrid.MouseLeftButtonDown += OnViewportMouseLeftDown;
            _viewportGrid.MouseMove += OnViewportMouseMove;
            _viewportGrid.MouseLeftButtonUp += OnViewportMouseLeftUp;
            SizeChanged += (s, e) => FitMapToViewport();
        }

        public void RenderRoute(ComputedRouteResult route)
        {
            _currentRoute = route;
            RedrawDynamicLayers();
        }

        public void SetResourceFilter(string resourceCode, int minTier, bool primaryOnly)
        {
            _activeResourceFilter = resourceCode ?? "";
            _activeResourceMinTier = minTier;
            _primaryAbundantOnly = primaryOnly;
            UpdateFilterButtonsVisualState();
            RedrawDynamicLayers();
        }

        public void FitMapToViewport()
        {
            double vw = _viewportGrid.ActualWidth;
            double vh = _viewportGrid.ActualHeight;
            if (vw < 100 || vh < 100) return;

            double sx = (vw - 20.0) / RoyalContinentGraph.MapWidth;
            double sy = (vh - 54.0) / RoyalContinentGraph.MapHeight;
            double scale = Math.Min(sx, sy);
            scale = Math.Max(0.32, Math.Min(1.85, scale));

            _scaleTransform.ScaleX = scale;
            _scaleTransform.ScaleY = scale;
            _translateTransform.X = (vw - RoyalContinentGraph.MapWidth * scale) / 2.0;
            _translateTransform.Y = 38.0 + (vh - 46.0 - RoyalContinentGraph.MapHeight * scale) / 2.0;
            UpdateZoomLabel();
            RedrawDynamicLayers();
        }

        private Border BuildResourceFilterOverlay(out TextBlock matchCountLabel)
        {
            Border bar = new Border
            {
                Background = UiTheme.BrushHex("#EC0D131E"),
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(10, 8, 220, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };

            WrapPanel wrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };

            wrap.Children.Add(new TextBlock
            {
                Text = "DESTACAR RECURSOS:",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 7, 0)
            });

            string[][] resDefs = new string[][]
            {
                new string[] { "", "Todos", "" },
                new string[] { "WOOD", "Madeira", "T6_WOOD" },
                new string[] { "ORE", "Minério", "T6_ORE" },
                new string[] { "FIBER", "Fibra", "T6_FIBER" },
                new string[] { "HIDE", "Pelego", "T6_HIDE" },
                new string[] { "ROCK", "Pedra", "T6_ROCK" }
            };

            for (int i = 0; i < resDefs.Length; i++)
            {
                string code = resDefs[i][0];
                string label = resDefs[i][1];
                string iconId = resDefs[i][2];

                Border pill = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(7, 3, 8, 3),
                    Margin = new Thickness(0, 1, 4, 1),
                    Cursor = Cursors.Hand
                };

                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
                if (!string.IsNullOrEmpty(iconId) && _services != null && _services.Icons != null)
                {
                    string url = "https://render.albiononline.com/v1/item/" + iconId + ".png?size=48";
                    AsyncItemIcon asyncIcon = _services.Icons.GetIcon(iconId, 1, url);
                    Image img = new Image
                    {
                        Width = 17,
                        Height = 17,
                        Margin = new Thickness(0, 0, 4, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    img.SetBinding(Image.SourceProperty, new Binding("Source") { Source = asyncIcon });
                    sp.Children.Add(img);
                }

                sp.Children.Add(new TextBlock
                {
                    Text = label,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiTheme.TextMainBrush,
                    VerticalAlignment = VerticalAlignment.Center
                });
                pill.Child = sp;

                string capCode = code;
                pill.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    string next = string.Equals(_activeResourceFilter, capCode, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(capCode)
                        ? ""
                        : capCode;
                    SetResourceFilter(next, _activeResourceMinTier, _primaryAbundantOnly);
                };

                _resFilterButtons[code] = pill;
                wrap.Children.Add(pill);
            }

            // Separator
            wrap.Children.Add(new Border
            {
                Width = 1,
                Height = 18,
                Background = UiTheme.BorderBrush,
                Margin = new Thickness(4, 0, 7, 0)
            });

            int[] tiers = new int[] { 0, 4, 5, 6, 7 };
            string[] tierLabels = new string[] { "T2+", "T4+", "T5+", "T6+", "Só T7" };
            for (int i = 0; i < tiers.Length; i++)
            {
                int tVal = tiers[i];
                Border tPill = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 1, 3, 1),
                    Cursor = Cursors.Hand,
                    ToolTip = "Filtrar mapas que possuam este Tier de recurso"
                };
                tPill.Child = new TextBlock
                {
                    Text = tierLabels[i],
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = UiTheme.TextMainBrush
                };
                int capTier = tVal;
                tPill.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    SetResourceFilter(_activeResourceFilter, capTier, _primaryAbundantOnly);
                };
                _tierFilterButtons[tVal] = tPill;
                wrap.Children.Add(tPill);
            }

            CheckBox chkPrimary = new CheckBox
            {
                Content = "Só ★★★ (Abundante)",
                FontSize = 10.5,
                Foreground = UiTheme.GoldBrush,
                Margin = new Thickness(6, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Mostrar apenas mapas onde o recurso é PRIMÁRIO (maior densidade e monstros de recurso)"
            };
            chkPrimary.Checked += (s, e) => SetResourceFilter(_activeResourceFilter, _activeResourceMinTier, true);
            chkPrimary.Unchecked += (s, e) => SetResourceFilter(_activeResourceFilter, _activeResourceMinTier, false);
            wrap.Children.Add(chkPrimary);

            matchCountLabel = new TextBlock
            {
                Text = "",
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GreenBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            wrap.Children.Add(matchCountLabel);

            bar.Child = wrap;
            UpdateFilterButtonsVisualState();
            return bar;
        }

        private void UpdateFilterButtonsVisualState()
        {
            foreach (KeyValuePair<string, Border> kv in _resFilterButtons)
            {
                bool active = string.Equals(kv.Key, _activeResourceFilter ?? "", StringComparison.OrdinalIgnoreCase);
                kv.Value.Background = active ? UiTheme.BrushHex("#2D2412") : UiTheme.BrushHex("#162030");
                kv.Value.BorderBrush = active ? UiTheme.GoldBrush : UiTheme.BrushHex("#2A3B56");
            }
            foreach (KeyValuePair<int, Border> kv in _tierFilterButtons)
            {
                bool active = kv.Key == _activeResourceMinTier;
                kv.Value.Background = active ? UiTheme.BrushHex("#2D2412") : UiTheme.BrushHex("#162030");
                kv.Value.BorderBrush = active ? UiTheme.GoldBrush : UiTheme.BrushHex("#2A3B56");
                TextBlock tb = kv.Value.Child as TextBlock;
                if (tb != null) tb.Foreground = active ? UiTheme.GoldBrush : UiTheme.TextMutedBrush;
            }
        }

        private static Border BuildLegendOverlay()
        {
            Border b = new Border
            {
                Background = UiTheme.BrushHex("#E20C111B"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 10, 10),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };

            StackPanel sp = new StackPanel();
            WrapPanel row1 = new WrapPanel();
            row1.Children.Add(CreateLegendDiamond("#F0B429", "Cidade"));
            row1.Children.Add(CreateLegendDiamond("#2563EB", "Azul (Segura)"));
            row1.Children.Add(CreateLegendDiamond("#D97706", "Amarela (Nocaute)"));
            row1.Children.Add(CreateLegendDiamond("#DC2626", "Vermelha (Full-Loot)"));
            row1.Children.Add(CreateLegendDiamond("#9333EA", "Túnel / Underway"));
            sp.Children.Add(row1);

            sp.Children.Add(new TextBlock
            {
                Text = "Clique Esq.: Origem  •  Ctrl+Clique: +Parada  •  Clique Dir.: Destino  •  Scroll/Arrastar: Zoom e Mover",
                FontSize = 9.5,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 3, 0, 0)
            });

            b.Child = sp;
            return b;
        }

        private static StackPanel CreateLegendDiamond(string hex, string label)
        {
            StackPanel sp = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 9, 0)
            };
            Rectangle rect = new Rectangle
            {
                Width = 8,
                Height = 8,
                Fill = UiTheme.BrushHex(hex),
                Stroke = Brushes.Black,
                StrokeThickness = 0.8,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 5, 0),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(45)
            };
            sp.Children.Add(rect);
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush
            });
            return sp;
        }

        private Border BuildZoomToolbar(out TextBlock zoomLabel)
        {
            Border bar = new Border
            {
                Background = UiTheme.BrushHex("#EC0D131E"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 8, 10, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top
            };

            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };

            Button btnLabels = CreateMapToolButton("Nomes: Auto");
            btnLabels.Margin = new Thickness(0, 0, 5, 0);
            btnLabels.Click += (s, e) =>
            {
                _labelMode = (_labelMode + 1) % 3;
                btnLabels.Content = _labelMode == 0 ? "Nomes: Auto" : (_labelMode == 1 ? "Nomes: Todos" : "Nomes: Foco");
                RedrawDynamicLayers();
            };

            Button btnMinus = CreateMapToolButton(" − ");
            btnMinus.Click += (s, e) => ZoomAroundCenter(1.0 / 1.18);

            zoomLabel = new TextBlock
            {
                Text = "100%",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.GoldBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };

            Button btnPlus = CreateMapToolButton(" + ");
            btnPlus.Click += (s, e) => ZoomAroundCenter(1.18);

            Button btnReset = CreateMapToolButton("⟲");
            btnReset.ToolTip = "Centralizar Continente Real";
            btnReset.Margin = new Thickness(5, 0, 0, 0);
            btnReset.Click += (s, e) => FitMapToViewport();

            row.Children.Add(btnLabels);
            row.Children.Add(btnMinus);
            row.Children.Add(zoomLabel);
            row.Children.Add(btnPlus);
            row.Children.Add(btnReset);

            bar.Child = row;
            return bar;
        }

        private static Button CreateMapToolButton(string text)
        {
            return new Button
            {
                Content = text,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush,
                Background = UiTheme.BrushHex("#182233"),
                BorderBrush = UiTheme.BrushHex("#2B3B55"),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 3, 7, 3),
                Cursor = Cursors.Hand
            };
        }

        private static Border BuildInspectorCard(
            out TextBlock title,
            out TextBlock badges,
            out TextBlock resources,
            out TextBlock note)
        {
            Border card = new Border
            {
                Background = UiTheme.BrushHex("#EE0D1420"),
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(10, 0, 0, 10),
                MaxWidth = 435,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };

            StackPanel sp = new StackPanel();
            title = new TextBlock
            {
                Text = "Continente Real — Mapa Oficial",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            badges = new TextBlock
            {
                Text = "Passe o mouse sobre qualquer mapa para ver segurança, recursos e conexões.",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush,
                Margin = new Thickness(0, 2, 0, 2),
                TextWrapping = TextWrapping.Wrap
            };
            resources = new TextBlock
            {
                Text = "Use a barra superior para destacar onde encontrar Madeira, Minério, Fibra, Pelego ou Pedra!",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.GreenBrush,
                Margin = new Thickness(0, 0, 0, 2),
                TextWrapping = TextWrapping.Wrap
            };
            note = new TextBlock
            {
                Text = "Clique Esq. = Origem  •  Ctrl+Clique = +Parada  •  Clique Dir. = Destino.",
                FontSize = 10.5,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(title);
            sp.Children.Add(badges);
            sp.Children.Add(resources);
            sp.Children.Add(note);
            card.Child = sp;
            return card;
        }

        private void DrawPaintedTerrainAndCompass()
        {
            _terrainLayer.Children.Clear();

            string baseDir = _services != null ? _services.BaseDir : null;
            BitmapSource bmp = RoyalTerrainRenderer.GetOrCreateTerrainImage(baseDir, _graph);

            Image terrainImg = new Image
            {
                Source = bmp,
                Width = RoyalContinentGraph.MapWidth,
                Height = RoyalContinentGraph.MapHeight,
                Stretch = Stretch.Fill
            };
            RenderOptions.SetBitmapScalingMode(terrainImg, BitmapScalingMode.HighQuality);
            Canvas.SetLeft(terrainImg, 0);
            Canvas.SetTop(terrainImg, 0);
            _terrainLayer.Children.Add(terrainImg);

            // Cartographic Region Watermarks in Ocean / Biomes
            AddMapWatermark("OCEANO REAL", 1360, 185, 16, "#3894A3B8");
            AddMapWatermark("PÂNTANOS DE THETFORD", 430, 225, 12, "#55CBD5E1");
            AddMapWatermark("MONTANHAS DE FORT STERLING", 965, 220, 12, "#65F1F5F9");
            AddMapWatermark("FLORESTAS DE LYMHURST", 1320, 995, 12, "#55CBD5E1");
            AddMapWatermark("ESTEPES DE BRIDGEWATCH", 760, 1295, 12, "#55FDE68A");
            AddMapWatermark("PLANALTOS DE MARTLOCK", 195, 835, 12, "#55CBD5E1");

            // Medieval Compass Rose (Bottom-Left Ocean)
            Canvas compass = BuildCompassRose();
            Canvas.SetLeft(compass, 145);
            Canvas.SetTop(compass, 1210);
            _terrainLayer.Children.Add(compass);
        }

        private void AddMapWatermark(string text, double x, double y, double fontSize, string hexColor)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                FontWeight = FontWeights.ExtraBold,
                Foreground = UiTheme.BrushHex(hexColor)
            };
            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            _terrainLayer.Children.Add(tb);
        }

        private static Canvas BuildCompassRose()
        {
            Canvas c = new Canvas { Width = 90, Height = 90 };
            Ellipse outer = new Ellipse
            {
                Width = 76,
                Height = 76,
                Stroke = UiTheme.BrushHex("#66F0B429"),
                StrokeThickness = 1.4,
                Fill = UiTheme.BrushHex("#280B121C")
            };
            Canvas.SetLeft(outer, 7);
            Canvas.SetTop(outer, 7);
            c.Children.Add(outer);

            Polygon northStar = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(45, 10), new Point(51, 39), new Point(80, 45), new Point(51, 51),
                    new Point(45, 80), new Point(39, 51), new Point(10, 45), new Point(39, 39)
                },
                Fill = UiTheme.BrushHex("#60F0B429"),
                Stroke = UiTheme.BrushHex("#99F0B429"),
                StrokeThickness = 1
            };
            c.Children.Add(northStar);

            TextBlock nLbl = new TextBlock
            {
                Text = "N",
                FontSize = 11,
                FontWeight = FontWeights.ExtraBold,
                Foreground = UiTheme.GoldBrush
            };
            Canvas.SetLeft(nLbl, 40.5);
            Canvas.SetTop(nLbl, -4);
            c.Children.Add(nLbl);
            return c;
        }

        private void DrawCobblestoneRoads()
        {
            _edgeLayer.Children.Clear();
            IList<RoyalZoneEdge> edges = _graph.AllEdges;

            for (int i = 0; i < edges.Count; i++)
            {
                RoyalZoneEdge e = edges[i];
                RoyalZoneNode a = _graph.GetNode(e.FromId);
                RoyalZoneNode b = _graph.GetNode(e.ToId);
                if (a == null || b == null) continue;

                if (e.IsUnderwayTunnel)
                {
                    Line tunnelLine = new Line
                    {
                        X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                        Stroke = UiTheme.BrushHex("#95A855F7"),
                        StrokeThickness = 2.0,
                        StrokeDashArray = new DoubleCollection(new double[] { 4, 3 })
                    };
                    _edgeLayer.Children.Add(tunnelLine);
                }
                else if (e.IsMistsPortal)
                {
                    Line mistsLine = new Line
                    {
                        X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                        Stroke = UiTheme.BrushHex("#66A78BFA"),
                        StrokeThickness = 1.6,
                        StrokeDashArray = new DoubleCollection(new double[] { 2, 4 })
                    };
                    _edgeLayer.Children.Add(mistsLine);
                }
                else
                {
                    // Albion-style dark road casing + warm cobblestone/dirt center
                    Line casing = new Line
                    {
                        X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                        Stroke = UiTheme.BrushHex("#B814100C"),
                        StrokeThickness = 4.2
                    };
                    _edgeLayer.Children.Add(casing);

                    bool redRoad = a.IsLethal || b.IsLethal;
                    Line roadCore = new Line
                    {
                        X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                        Stroke = redRoad ? UiTheme.BrushHex("#B88E4A42") : UiTheme.BrushHex("#C4B59E7A"),
                        StrokeThickness = 2.0
                    };
                    _edgeLayer.Children.Add(roadCore);
                }
            }
        }

        private void RedrawDynamicLayers()
        {
            DrawActiveRouteOverlay();
            DrawResourceHighlightsAndNodes();
        }

        private void DrawActiveRouteOverlay()
        {
            _routeLayer.Children.Clear();
            _badgeLayer.Children.Clear();

            if (_currentRoute == null || !_currentRoute.Found || _currentRoute.Nodes.Count < 2)
                return;

            for (int i = 0; i < _currentRoute.Nodes.Count - 1; i++)
            {
                RoyalZoneNode a = _currentRoute.Nodes[i];
                RoyalZoneNode b = _currentRoute.Nodes[i + 1];
                RoyalZoneEdge edge = _currentRoute.Edges[i];

                bool isTunnel = edge.IsUnderwayTunnel;
                bool isLethalSeg = b.IsLethal || a.IsLethal;

                Brush glowBrush = isTunnel
                    ? UiTheme.BrushHex("#75C084FC")
                    : (isLethalSeg ? UiTheme.BrushHex("#75EF4444") : UiTheme.BrushHex("#75F0B429"));

                Brush coreBrush = isTunnel
                    ? UiTheme.BrushHex("#D8B4FE")
                    : (isLethalSeg ? UiTheme.BrushHex("#FCA5A5") : UiTheme.BrushHex("#FDE047"));

                Line glowLine = new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = glowBrush,
                    StrokeThickness = 12,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _routeLayer.Children.Add(glowLine);

                Line coreLine = new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = coreBrush,
                    StrokeThickness = 3.8,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                if (isTunnel)
                {
                    coreLine.StrokeDashArray = new DoubleCollection(new double[] { 3, 2 });
                }
                _routeLayer.Children.Add(coreLine);

                Polygon arrow = CreateDirectionArrow(a.X, a.Y, b.X, b.Y, coreBrush);
                _routeLayer.Children.Add(arrow);
            }

            for (int i = 0; i < _currentRoute.Nodes.Count; i++)
            {
                RoyalZoneNode n = _currentRoute.Nodes[i];
                bool isEndpoint = (i == 0 || i == _currentRoute.Nodes.Count - 1);
                Border stepBadge = new Border
                {
                    Background = isEndpoint ? UiTheme.GoldBrush : UiTheme.BrushHex("#0F172A"),
                    BorderBrush = UiTheme.GoldBrush,
                    BorderThickness = new Thickness(1.3),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(5, 0, 5, 0),
                    MinWidth = 18,
                    Height = 17
                };
                stepBadge.Child = new TextBlock
                {
                    Text = (i + 1).ToString(),
                    FontSize = 9.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = isEndpoint ? UiTheme.BgDarkBrush : UiTheme.GoldBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                double offset = n.IsMajorDestination ? 17 : 11;
                Canvas.SetLeft(stepBadge, n.X + offset - 3);
                Canvas.SetTop(stepBadge, n.Y - offset - 9);
                _badgeLayer.Children.Add(stepBadge);
            }
        }

        private static Polygon CreateDirectionArrow(double x1, double y1, double x2, double y2, Brush fill)
        {
            double mx = (x1 + x2) * 0.5;
            double my = (y1 + y2) * 0.5;
            double angle = Math.Atan2(y2 - y1, x2 - x1) * 180.0 / Math.PI;

            Polygon poly = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(6.5, 0),
                    new Point(-5.5, -5.0),
                    new Point(-2.5, 0),
                    new Point(-5.5, 5.0)
                },
                Fill = fill,
                Stroke = Brushes.Black,
                StrokeThickness = 1.0
            };

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new RotateTransform(angle));
            tg.Children.Add(new TranslateTransform(mx, my));
            poly.RenderTransform = tg;
            return poly;
        }

        private void DrawResourceHighlightsAndNodes()
        {
            _highlightLayer.Children.Clear();
            _nodeLayer.Children.Clear();

            HashSet<string> activeRouteIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string originId = null;
            string destId = null;
            if (_currentRoute != null && _currentRoute.Nodes.Count > 0)
            {
                for (int i = 0; i < _currentRoute.Nodes.Count; i++)
                    activeRouteIds.Add(_currentRoute.Nodes[i].Id);
                originId = _currentRoute.Nodes[0].Id;
                destId = _currentRoute.Nodes[_currentRoute.Nodes.Count - 1].Id;
            }

            bool hasResFilter = !string.IsNullOrEmpty(_activeResourceFilter);
            Brush resAccentBrush = GetResourceHighlightBrush(_activeResourceFilter);
            Brush resHaloFill = GetResourceHaloFill(_activeResourceFilter);
            int matchedCount = 0;

            AsyncItemIcon activeResIcon = null;
            if (hasResFilter && _services != null && _services.Icons != null)
            {
                string iconId = RoyalZoneNode.ResourceItemIconId(_activeResourceFilter);
                string url = "https://render.albiononline.com/v1/item/" + iconId + ".png?size=48";
                activeResIcon = _services.Icons.GetIcon(iconId, 1, url);
            }

            IList<RoyalZoneNode> nodes = _graph.AllNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                RoyalZoneNode node = nodes[i];
                bool onRoute = activeRouteIds.Contains(node.Id);
                bool isOrigin = string.Equals(node.Id, originId, StringComparison.OrdinalIgnoreCase);
                bool isDest = string.Equals(node.Id, destId, StringComparison.OrdinalIgnoreCase);

                int resRank = hasResFilter
                    ? node.GetResourceAbundanceRank(_activeResourceFilter, _activeResourceMinTier, _primaryAbundantOnly)
                    : 0;

                if (resRank > 0)
                {
                    matchedCount++;
                    double haloDiam = resRank == 3 ? 42.0 : (resRank == 2 ? 33.0 : 26.0);
                    Rectangle diamondHalo = new Rectangle
                    {
                        Width = haloDiam,
                        Height = haloDiam,
                        Fill = resHaloFill,
                        Stroke = resAccentBrush,
                        StrokeThickness = resRank == 3 ? 2.6 : 1.7,
                        RadiusX = 4,
                        RadiusY = 4,
                        RenderTransformOrigin = new Point(0.5, 0.5),
                        RenderTransform = new RotateTransform(45)
                    };
                    Canvas.SetLeft(diamondHalo, node.X - haloDiam / 2.0);
                    Canvas.SetTop(diamondHalo, node.Y - haloDiam / 2.0);
                    _highlightLayer.Children.Add(diamondHalo);
                }

                double nodeOpacity = 1.0;
                if (hasResFilter && resRank == 0 && !onRoute && !node.IsMajorDestination)
                {
                    nodeOpacity = 0.24;
                }

                Shape hoverStrokeTarget;
                Brush baseStroke;
                FrameworkElement marker = BuildZoneVisualMarker(node, onRoute, isOrigin || isDest, resRank > 0, out hoverStrokeTarget, out baseStroke);
                marker.Opacity = nodeOpacity;

                RoyalZoneNode captured = node;
                marker.MouseEnter += (s, e) =>
                {
                    marker.Opacity = 1.0;
                    if (hoverStrokeTarget != null) hoverStrokeTarget.Stroke = Brushes.White;
                    ShowNodeInInspector(captured);
                };
                marker.MouseLeave += (s, e) =>
                {
                    marker.Opacity = nodeOpacity;
                    if (hoverStrokeTarget != null) hoverStrokeTarget.Stroke = baseStroke;
                };
                marker.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
                    Action<RoyalZoneNode, bool> cb = NodeLeftClicked;
                    if (cb != null) cb(captured, ctrl);
                };
                marker.MouseRightButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    Action<RoyalZoneNode> cb = NodeRightClicked;
                    if (cb != null) cb(captured);
                };

                double hitW = marker.Width;
                double hitH = marker.Height;
                Canvas.SetLeft(marker, node.X - hitW / 2.0);
                Canvas.SetTop(marker, node.Y - hitH / 2.0);
                _nodeLayer.Children.Add(marker);

                // Resource Badge above highlighted zone
                if (resRank > 0)
                {
                    Border resTag = new Border
                    {
                        Background = UiTheme.BrushHex("#EA0C121D"),
                        BorderBrush = resAccentBrush,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(4, 1, 5, 1),
                        IsHitTestVisible = false
                    };
                    StackPanel tagRow = new StackPanel { Orientation = Orientation.Horizontal };
                    if (activeResIcon != null)
                    {
                        Image rImg = new Image { Width = 13, Height = 13, Margin = new Thickness(0, 0, 3, 0) };
                        rImg.SetBinding(Image.SourceProperty, new Binding("Source") { Source = activeResIcon });
                        tagRow.Children.Add(rImg);
                    }
                    string stars = resRank == 3 ? "★★★" : (resRank == 2 ? "★★" : "★");
                    tagRow.Children.Add(new TextBlock
                    {
                        Text = string.Format("T{0}–{1} {2}", node.ResourceMinTier, node.ResourceMaxTier, stars),
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        Foreground = resAccentBrush,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    resTag.Child = tagRow;

                    Canvas.SetLeft(resTag, node.X - 30);
                    Canvas.SetTop(resTag, node.Y - 26);
                    _nodeLayer.Children.Add(resTag);
                }

                // Zone Name Label
                bool showLabel = _labelMode == 1 ||
                                 node.IsMajorDestination ||
                                 onRoute ||
                                 resRank >= 2 ||
                                 (_labelMode == 0 && (resRank > 0 || node.IsStarterCross || node.HasUnderwayEntrance || _scaleTransform.ScaleX >= 0.68));

                if (showLabel)
                {
                    Border lblBg = new Border
                    {
                        Background = node.IsMajorDestination
                            ? UiTheme.BrushHex("#EE14100C")
                            : (onRoute || resRank > 0 ? UiTheme.BrushHex("#E00E1522") : UiTheme.BrushHex("#B00B0F16")),
                        BorderBrush = node.IsMajorDestination
                            ? UiTheme.GoldBrush
                            : (onRoute ? UiTheme.GoldDarkBrush : (resRank > 0 ? resAccentBrush : Brushes.Transparent)),
                        BorderThickness = new Thickness(node.IsMajorDestination ? 1.3 : (onRoute || resRank > 0 ? 1.0 : 0)),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(node.IsMajorDestination ? 7 : 4, 1, node.IsMajorDestination ? 7 : 4, 1),
                        Opacity = nodeOpacity,
                        IsHitTestVisible = false
                    };

                    TextBlock lbl = new TextBlock
                    {
                        Text = node.Name,
                        FontSize = node.IsMajorDestination ? 12 : (onRoute || resRank > 0 ? 10 : 9),
                        FontWeight = (node.IsMajorDestination || onRoute || resRank > 0) ? FontWeights.Bold : FontWeights.SemiBold,
                        Foreground = node.IsMajorDestination
                            ? UiTheme.GoldBrush
                            : (onRoute ? UiTheme.BrushHex("#FDE047") : (resRank > 0 ? Brushes.White : UiTheme.BrushHex("#E2E8F0")))
                    };
                    lblBg.Child = lbl;

                    double approxWidth = node.Name.Length * (node.IsMajorDestination ? 6.9 : 5.3) + 10.0;
                    double yOffset = node.IsMajorDestination ? 17.0 : 11.5;
                    Canvas.SetLeft(lblBg, node.X - approxWidth / 2.0);
                    Canvas.SetTop(lblBg, node.Y + yOffset);
                    _nodeLayer.Children.Add(lblBg);
                }
            }

            if (_lblResourceMatchCount != null)
            {
                _lblResourceMatchCount.Text = hasResFilter
                    ? string.Format("• {0} mapas encontrados", matchedCount)
                    : "";
            }
        }

        private static FrameworkElement BuildZoneVisualMarker(
            RoyalZoneNode node,
            bool onRoute,
            bool isEndpoint,
            bool resHighlighted,
            out Shape strokeShape,
            out Brush defaultStroke)
        {
            if (node.IsMajorDestination)
            {
                Grid g = new Grid
                {
                    Width = 36,
                    Height = 36,
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand
                };

                Brush crestFill = GetCityFactionBrush(node.Name);
                defaultStroke = isEndpoint ? Brushes.White : UiTheme.GoldBrush;

                Ellipse outerShield = new Ellipse
                {
                    Width = 28,
                    Height = 28,
                    Fill = UiTheme.BrushHex("#171310"),
                    Stroke = defaultStroke,
                    StrokeThickness = 2.4,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                g.Children.Add(outerShield);

                Rectangle innerDiamond = new Rectangle
                {
                    Width = 15,
                    Height = 15,
                    Fill = crestFill,
                    Stroke = UiTheme.GoldBrush,
                    StrokeThickness = 1.2,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new RotateTransform(45)
                };
                g.Children.Add(innerDiamond);

                strokeShape = outerShield;
                return g;
            }

            // Open-world zone: Albion 45-degree tilted Diamond Plate with Roman Tier numeral
            double boxSize = onRoute || resHighlighted ? 28.0 : 24.0;
            double diamondSize = onRoute || resHighlighted ? 16.5 : 13.5;

            Grid wrap = new Grid
            {
                Width = boxSize,
                Height = boxSize,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            if (node.HasUnderwayEntrance)
            {
                Ellipse uwRing = new Ellipse
                {
                    Width = diamondSize + 9,
                    Height = diamondSize + 9,
                    Stroke = UiTheme.BrushHex("#D8B4FE"),
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection(new double[] { 2, 1.5 }),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                wrap.Children.Add(uwRing);
            }

            defaultStroke = isEndpoint
                ? Brushes.White
                : (onRoute ? UiTheme.BrushHex("#FDE047") : UiTheme.BrushHex("#14100C"));

            Rectangle diamond = new Rectangle
            {
                Width = diamondSize,
                Height = diamondSize,
                Fill = GetZoneSecurityBrush(node.Security),
                Stroke = defaultStroke,
                StrokeThickness = onRoute ? 2.0 : 1.4,
                RadiusX = 2,
                RadiusY = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(45)
            };
            wrap.Children.Add(diamond);

            string roman = GetRomanTier(node.TierLabel);
            if (!string.IsNullOrEmpty(roman))
            {
                wrap.Children.Add(new TextBlock
                {
                    Text = roman,
                    FontSize = 7.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false
                });
            }

            strokeShape = diamond;
            return wrap;
        }

        private static string GetRomanTier(string tierLabel)
        {
            switch (tierLabel)
            {
                case "T3": return "III";
                case "T4": return "IV";
                case "T5": return "V";
                case "T6": return "VI";
                case "T7": return "VII";
                case "Cross": return "⚓";
                default: return "";
            }
        }

        private static Brush GetCityFactionBrush(string cityName)
        {
            if (string.IsNullOrEmpty(cityName)) return UiTheme.GoldBrush;
            switch (cityName.ToLowerInvariant())
            {
                case "thetford": return UiTheme.BrushHex("#9333EA");      // Swamp Purple
                case "fort sterling": return UiTheme.BrushHex("#F8FAFC"); // Mountain White
                case "lymhurst": return UiTheme.BrushHex("#16A34A");      // Forest Green
                case "bridgewatch": return UiTheme.BrushHex("#EA580C");   // Steppe Orange
                case "martlock": return UiTheme.BrushHex("#2563EB");      // Highland Blue
                case "caerleon": return UiTheme.BrushHex("#DC2626");      // Outlaw Crimson
                default: return UiTheme.BrushHex("#8B5CF6");              // Brecilien Violet
            }
        }

        private static Brush GetZoneSecurityBrush(ZoneSecurity sec)
        {
            switch (sec)
            {
                case ZoneSecurity.Blue: return UiTheme.BrushHex("#2563EB");
                case ZoneSecurity.Yellow: return UiTheme.BrushHex("#D97706");
                case ZoneSecurity.Red: return UiTheme.BrushHex("#DC2626");
                case ZoneSecurity.Underway: return UiTheme.BrushHex("#9333EA");
                case ZoneSecurity.Mists: return UiTheme.BrushHex("#7C3AED");
                default: return UiTheme.GoldBrush;
            }
        }

        private static Brush GetResourceHighlightBrush(string resCode)
        {
            if (string.IsNullOrEmpty(resCode)) return UiTheme.GoldBrush;
            switch (resCode.ToUpperInvariant())
            {
                case "WOOD": return UiTheme.BrushHex("#4ADE80");
                case "ORE": return UiTheme.BrushHex("#38BDF8");
                case "FIBER": return UiTheme.BrushHex("#FACC15");
                case "HIDE": return UiTheme.BrushHex("#FB923C");
                case "ROCK": return UiTheme.BrushHex("#E2E8F0");
                default: return UiTheme.GoldBrush;
            }
        }

        private static Brush GetResourceHaloFill(string resCode)
        {
            if (string.IsNullOrEmpty(resCode)) return Brushes.Transparent;
            switch (resCode.ToUpperInvariant())
            {
                case "WOOD": return UiTheme.BrushHex("#4222C55E");
                case "ORE": return UiTheme.BrushHex("#450EA5E9");
                case "FIBER": return UiTheme.BrushHex("#42EAB308");
                case "HIDE": return UiTheme.BrushHex("#45F97316");
                case "ROCK": return UiTheme.BrushHex("#40CBD5E1");
                default: return UiTheme.BrushHex("#40F0B429");
            }
        }

        private void ShowNodeInInspector(RoyalZoneNode node)
        {
            _inspTitle.Text = string.Format("{0}  [{1} • {2}]", node.Name, node.TierLabel, node.Biome);
            string uwTag = node.HasUnderwayEntrance ? "  •  🚇 Entrada p/ The Underway" : "";
            _inspBadges.Text = node.SecurityLabel + uwTag;
            _inspBadges.Foreground = node.IsLethal ? UiTheme.RedBrush : (node.Security == ZoneSecurity.Yellow ? UiTheme.WarnBrush : UiTheme.BlueBrush);
            _inspResources.Text = node.GetResourcesSummaryPt();
            _inspNote.Text = !string.IsNullOrEmpty(node.Note)
                ? node.Note
                : "Clique Esq. define Origem • Ctrl+Clique adiciona Parada • Clique Dir. define Destino.";
        }

        private void OnViewportMouseWheel(object sender, MouseWheelEventArgs e)
        {
            double factor = e.Delta > 0 ? 1.16 : (1.0 / 1.16);
            Point mousePos = e.GetPosition(_viewportGrid);
            ZoomAtPoint(factor, mousePos);
            e.Handled = true;
        }

        private void ZoomAroundCenter(double factor)
        {
            Point center = new Point(_viewportGrid.ActualWidth / 2.0, _viewportGrid.ActualHeight / 2.0);
            ZoomAtPoint(factor, center);
        }

        private void ZoomAtPoint(double factor, Point viewportPoint)
        {
            double oldScale = _scaleTransform.ScaleX;
            double newScale = Math.Max(0.32, Math.Min(2.70, oldScale * factor));
            double ratio = newScale / oldScale;

            _translateTransform.X = viewportPoint.X - (viewportPoint.X - _translateTransform.X) * ratio;
            _translateTransform.Y = viewportPoint.Y - (viewportPoint.Y - _translateTransform.Y) * ratio;
            _scaleTransform.ScaleX = newScale;
            _scaleTransform.ScaleY = newScale;
            UpdateZoomLabel();

            if (_labelMode == 0 && ((oldScale < 0.68 && newScale >= 0.68) || (oldScale >= 0.68 && newScale < 0.68)))
            {
                RedrawDynamicLayers();
            }
        }

        private void UpdateZoomLabel()
        {
            if (_lblZoomPct != null)
            {
                _lblZoomPct.Text = string.Format("{0:0}%", _scaleTransform.ScaleX * 100.0);
            }
        }

        private void OnViewportMouseLeftDown(object sender, MouseButtonEventArgs e)
        {
            _isPanning = true;
            _panStartMouse = e.GetPosition(_viewportGrid);
            _panStartOffset = new Point(_translateTransform.X, _translateTransform.Y);
            _viewportGrid.CaptureMouse();
            _viewportGrid.Cursor = Cursors.SizeAll;
        }

        private void OnViewportMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isPanning) return;
            Point pos = e.GetPosition(_viewportGrid);
            double dx = pos.X - _panStartMouse.X;
            double dy = pos.Y - _panStartMouse.Y;

            _translateTransform.X = _panStartOffset.X + dx;
            _translateTransform.Y = _panStartOffset.Y + dy;
        }

        private void OnViewportMouseLeftUp(object sender, MouseButtonEventArgs e)
        {
            if (_isPanning)
            {
                _isPanning = false;
                _viewportGrid.ReleaseMouseCapture();
                _viewportGrid.Cursor = Cursors.Arrow;
            }
        }
    }
}
