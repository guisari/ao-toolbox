using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using AOToolbox.Core;

namespace AOToolbox.Modules.RoutePlanner
{
    public class InteractiveMapControl : Border
    {
        private readonly RoyalContinentGraph _graph;
        private readonly Grid _viewportGrid;
        private readonly Canvas _mapCanvas;
        private readonly Canvas _biomeLayer;
        private readonly Canvas _edgeLayer;
        private readonly Canvas _routeLayer;
        private readonly Canvas _nodeLayer;
        private readonly Canvas _badgeLayer;

        private readonly ScaleTransform _scaleTransform;
        private readonly TranslateTransform _translateTransform;

        private readonly Border _inspectorCard;
        private readonly TextBlock _inspTitle;
        private readonly TextBlock _inspBadges;
        private readonly TextBlock _inspNote;
        private readonly TextBlock _lblZoomPct;

        private ComputedRouteResult _currentRoute;
        private int _labelMode = 0; // 0 = Auto (Smart LOD), 1 = All 136 Zones, 2 = Active Route Only
        private bool _isPanning;
        private Point _panStartMouse;
        private Point _panStartOffset;

        public event Action<RoyalZoneNode, bool> NodeLeftClicked; // (node, ctrlPressed)
        public event Action<RoyalZoneNode> NodeRightClicked;

        public InteractiveMapControl(RoyalContinentGraph graph)
        {
            _graph = graph;
            Background = UiTheme.BrushHex("#080C12");
            BorderBrush = UiTheme.BorderBrush;
            BorderThickness = new Thickness(1);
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

            _biomeLayer = new Canvas { IsHitTestVisible = false };
            _edgeLayer = new Canvas { IsHitTestVisible = false };
            _routeLayer = new Canvas { IsHitTestVisible = false };
            _nodeLayer = new Canvas();
            _badgeLayer = new Canvas { IsHitTestVisible = false };

            _mapCanvas.Children.Add(_biomeLayer);
            _mapCanvas.Children.Add(_edgeLayer);
            _mapCanvas.Children.Add(_routeLayer);
            _mapCanvas.Children.Add(_nodeLayer);
            _mapCanvas.Children.Add(_badgeLayer);

            _viewportGrid.Children.Add(_mapCanvas);

            // Top-Left Legend Overlay
            Border legendOverlay = BuildLegendOverlay();
            _viewportGrid.Children.Add(legendOverlay);

            // Top-Right Zoom & Labels Toolbar
            Border zoomToolbar = BuildZoomToolbar(out _lblZoomPct);
            _viewportGrid.Children.Add(zoomToolbar);

            // Bottom-Left Hover Zone Inspector Card
            _inspectorCard = BuildInspectorCard(out _inspTitle, out _inspBadges, out _inspNote);
            _viewportGrid.Children.Add(_inspectorCard);

            Child = _viewportGrid;

            DrawBiomesAndGrid();
            DrawBaseEdges();
            DrawNodes();

            _viewportGrid.MouseWheel += OnViewportMouseWheel;
            _viewportGrid.MouseLeftButtonDown += OnViewportMouseLeftDown;
            _viewportGrid.MouseMove += OnViewportMouseMove;
            _viewportGrid.MouseLeftButtonUp += OnViewportMouseLeftUp;
            SizeChanged += (s, e) => FitMapToViewport();
        }

        public void RenderRoute(ComputedRouteResult route)
        {
            _currentRoute = route;
            DrawActiveRouteOverlay();
            DrawNodes();
        }

        public void FitMapToViewport()
        {
            double vw = _viewportGrid.ActualWidth;
            double vh = _viewportGrid.ActualHeight;
            if (vw < 100 || vh < 100) return;

            double sx = (vw - 24.0) / RoyalContinentGraph.MapWidth;
            double sy = (vh - 24.0) / RoyalContinentGraph.MapHeight;
            double scale = Math.Min(sx, sy);
            scale = Math.Max(0.32, Math.Min(1.8, scale));

            _scaleTransform.ScaleX = scale;
            _scaleTransform.ScaleY = scale;
            _translateTransform.X = (vw - RoyalContinentGraph.MapWidth * scale) / 2.0;
            _translateTransform.Y = (vh - RoyalContinentGraph.MapHeight * scale) / 2.0;
            UpdateZoomLabel();
        }

        private Border BuildLegendOverlay()
        {
            Border b = new Border
            {
                Background = UiTheme.BrushHex("#D90C111B"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(10, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                IsHitTestVisible = false
            };

            StackPanel sp = new StackPanel();
            WrapPanel row1 = new WrapPanel();
            row1.Children.Add(CreateLegendDot("#F0B429", "Cidade Real"));
            row1.Children.Add(CreateLegendDot("#3B82F6", "Azul (Segura)"));
            row1.Children.Add(CreateLegendDot("#F59E0B", "Amarela (Nocaute)"));
            row1.Children.Add(CreateLegendDot("#EF4444", "Vermelha (Full-Loot)"));
            row1.Children.Add(CreateLegendDot("#A855F7", "Subterrâneo (Túnel)"));
            sp.Children.Add(row1);

            sp.Children.Add(new TextBlock
            {
                Text = "Clique Esq.: Origem  •  Ctrl+Clique: +Parada  •  Clique Dir.: Destino  •  Arrastar/Scroll: Mover e Zoom",
                FontSize = 10,
                Foreground = UiTheme.TextMutedBrush,
                Margin = new Thickness(0, 3, 0, 0)
            });

            b.Child = sp;
            return b;
        }

        private static StackPanel CreateLegendDot(string hex, string label)
        {
            StackPanel sp = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 10, 0)
            };
            sp.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = UiTheme.BrushHex(hex),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush
            });
            return sp;
        }

        private Border BuildZoomToolbar(out TextBlock zoomLabel)
        {
            Border bar = new Border
            {
                Background = UiTheme.BrushHex("#E00C111B"),
                BorderBrush = UiTheme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 10, 10, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top
            };

            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };

            Button btnLabels = CreateMapToolButton("Nomes: Auto");
            btnLabels.Margin = new Thickness(0, 0, 6, 0);
            btnLabels.Click += (s, e) =>
            {
                _labelMode = (_labelMode + 1) % 3;
                btnLabels.Content = _labelMode == 0 ? "Nomes: Auto" : (_labelMode == 1 ? "Nomes: Todos (136)" : "Nomes: Só Rota");
                DrawNodes();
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
                Margin = new Thickness(7, 0, 7, 0)
            };

            Button btnPlus = CreateMapToolButton(" + ");
            btnPlus.Click += (s, e) => ZoomAroundCenter(1.18);

            Button btnReset = CreateMapToolButton("⟲ Centralizar");
            btnReset.Margin = new Thickness(6, 0, 0, 0);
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
            Button b = new Button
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
            return b;
        }

        private static Border BuildInspectorCard(out TextBlock title, out TextBlock badges, out TextBlock note)
        {
            Border card = new Border
            {
                Background = UiTheme.BrushHex("#EA0E1522"),
                BorderBrush = UiTheme.GoldDarkBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(11, 8, 11, 8),
                Margin = new Thickness(10, 0, 0, 10),
                MaxWidth = 420,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };

            StackPanel sp = new StackPanel();
            title = new TextBlock
            {
                Text = "Continente Real de Albion Online",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.GoldBrush
            };
            badges = new TextBlock
            {
                Text = "Passe o mouse sobre qualquer zona para inspecionar segurança, bioma e entradas do Subterrâneo.",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextMainBrush,
                Margin = new Thickness(0, 2, 0, 2),
                TextWrapping = TextWrapping.Wrap
            };
            note = new TextBlock
            {
                Text = "Clique com o botão esquerdo para definir a Origem ou botão direito para definir o Destino.",
                FontSize = 10.5,
                Foreground = UiTheme.TextMutedBrush,
                TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(title);
            sp.Children.Add(badges);
            sp.Children.Add(note);
            card.Child = sp;
            return card;
        }

        private void DrawBiomesAndGrid()
        {
            _biomeLayer.Children.Clear();

            SolidColorBrush gridStroke = UiTheme.BrushHex("#101926");
            for (double x = 0; x <= RoyalContinentGraph.MapWidth; x += 120)
            {
                _biomeLayer.Children.Add(new Line
                {
                    X1 = x, Y1 = 0, X2 = x, Y2 = RoyalContinentGraph.MapHeight,
                    Stroke = gridStroke, StrokeThickness = 1
                });
            }
            for (double y = 0; y <= RoyalContinentGraph.MapHeight; y += 120)
            {
                _biomeLayer.Children.Add(new Line
                {
                    X1 = 0, Y1 = y, X2 = RoyalContinentGraph.MapWidth, Y2 = y,
                    Stroke = gridStroke, StrokeThickness = 1
                });
            }

            // Continent Island Silhouette Backdrop matching 1680x1480 world.xml layout
            Ellipse continentBase = new Ellipse
            {
                Width = 1520,
                Height = 1340,
                Fill = UiTheme.BrushHex("#0D141F"),
                Stroke = UiTheme.BrushHex("#1A2639"),
                StrokeThickness = 2
            };
            Canvas.SetLeft(continentBase, 80);
            Canvas.SetTop(continentBase, 65);
            _biomeLayer.Children.Add(continentBase);

            // Real world.xml Biome Regions:
            // Fort Sterling (Top/North: ~732, 259), Thetford (West/NW: ~274, 558), Martlock (SW: ~498, 1045),
            // Bridgewatch (SE/South: ~1186, 1160), Lymhurst (East/NE: ~1274, 461), Caerleon (Center: ~837, 782)
            AddBiomeAura(440, 80, 650, 410, "#1C1E3350", "MONTANHA (FORT STERLING)");
            AddBiomeAura(95, 340, 460, 560, "#18103329", "PÂNTANO (THETFORD)");
            AddBiomeAura(320, 860, 560, 510, "#1A222D3D", "PLANALTO (MARTLOCK)");
            AddBiomeAura(860, 860, 660, 520, "#1D382612", "ESTEPE (BRIDGEWATCH)");
            AddBiomeAura(960, 180, 620, 600, "#19153620", "FLORESTA (LYMHURST)");

            // Central Red Zone Danger Ring Aura around Caerleon
            Ellipse redRing = new Ellipse
            {
                Width = 680,
                Height = 600,
                Fill = UiTheme.BrushHex("#194B1117"),
                Stroke = UiTheme.BrushHex("#367F1D1D"),
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection(new double[] { 6, 4 })
            };
            Canvas.SetLeft(redRing, 495);
            Canvas.SetTop(redRing, 465);
            _biomeLayer.Children.Add(redRing);

            TextBlock redRingLabel = new TextBlock
            {
                Text = "ANEL CENTRAL VERMELHO FULL-LOOT (CAERLEON)",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.BrushHex("#7DF87171")
            };
            Canvas.SetLeft(redRingLabel, 700);
            Canvas.SetTop(redRingLabel, 478);
            _biomeLayer.Children.Add(redRingLabel);

            // Brecilien Mists Inset Box (Top-Left)
            Border mistsBox = new Border
            {
                Width = 152,
                Height = 92,
                CornerRadius = new CornerRadius(8),
                Background = UiTheme.BrushHex("#1C2B193E"),
                BorderBrush = UiTheme.BrushHex("#4E6B21A8"),
                BorderThickness = new Thickness(1)
            };
            Canvas.SetLeft(mistsBox, 22);
            Canvas.SetTop(mistsBox, 50);
            _biomeLayer.Children.Add(mistsBox);
        }

        private void AddBiomeAura(double left, double top, double width, double height, string argbHex, string label)
        {
            Ellipse el = new Ellipse
            {
                Width = width,
                Height = height,
                Fill = UiTheme.BrushHex(argbHex)
            };
            Canvas.SetLeft(el, left);
            Canvas.SetTop(el, top);
            _biomeLayer.Children.Add(el);

            TextBlock txt = new TextBlock
            {
                Text = label,
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.BrushHex("#488B9BB4")
            };
            Canvas.SetLeft(txt, left + width * 0.26);
            Canvas.SetTop(txt, top + 16);
            _biomeLayer.Children.Add(txt);
        }

        private void DrawBaseEdges()
        {
            _edgeLayer.Children.Clear();
            IList<RoyalZoneEdge> edges = _graph.AllEdges;

            for (int i = 0; i < edges.Count; i++)
            {
                RoyalZoneEdge e = edges[i];
                RoyalZoneNode a = _graph.GetNode(e.FromId);
                RoyalZoneNode b = _graph.GetNode(e.ToId);
                if (a == null || b == null) continue;

                Line line = new Line
                {
                    X1 = a.X,
                    Y1 = a.Y,
                    X2 = b.X,
                    Y2 = b.Y,
                    StrokeThickness = e.IsUnderwayTunnel ? 1.7 : 1.5
                };

                if (e.IsUnderwayTunnel)
                {
                    line.Stroke = UiTheme.BrushHex("#7E6B21A8");
                    line.StrokeDashArray = new DoubleCollection(new double[] { 4, 3 });
                }
                else if (e.IsMistsPortal)
                {
                    line.Stroke = UiTheme.BrushHex("#558B5CF6");
                    line.StrokeDashArray = new DoubleCollection(new double[] { 2, 4 });
                }
                else if (a.IsLethal || b.IsLethal)
                {
                    line.Stroke = UiTheme.BrushHex("#487F1D1D");
                }
                else
                {
                    line.Stroke = UiTheme.BrushHex("#38334A6B");
                }

                _edgeLayer.Children.Add(line);
            }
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
                    ? UiTheme.BrushHex("#55C084FC")
                    : (isLethalSeg ? UiTheme.BrushHex("#55F87171") : UiTheme.BrushHex("#50F0B429"));

                Brush coreBrush = isTunnel
                    ? UiTheme.BrushHex("#C084FC")
                    : (isLethalSeg ? UiTheme.BrushHex("#F87171") : UiTheme.GoldBrush);

                Line glowLine = new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = glowBrush,
                    StrokeThickness = 10,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                _routeLayer.Children.Add(glowLine);

                Line coreLine = new Line
                {
                    X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
                    Stroke = coreBrush,
                    StrokeThickness = 3.4,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                if (isTunnel)
                {
                    coreLine.StrokeDashArray = new DoubleCollection(new double[] { 3, 2 });
                }
                _routeLayer.Children.Add(coreLine);

                // Directional arrow chevron at midpoint
                Polygon arrow = CreateDirectionArrow(a.X, a.Y, b.X, b.Y, coreBrush);
                _routeLayer.Children.Add(arrow);
            }

            // Step number pills along active route
            for (int i = 0; i < _currentRoute.Nodes.Count; i++)
            {
                RoyalZoneNode n = _currentRoute.Nodes[i];
                bool isEndpoint = (i == 0 || i == _currentRoute.Nodes.Count - 1);
                Border stepBadge = new Border
                {
                    Background = isEndpoint ? UiTheme.GoldBrush : UiTheme.BrushHex("#0F172A"),
                    BorderBrush = UiTheme.GoldBrush,
                    BorderThickness = new Thickness(1.2),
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

                double offset = n.IsMajorDestination ? 15 : 10;
                Canvas.SetLeft(stepBadge, n.X + offset - 4);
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
                    new Point(6, 0),
                    new Point(-5, -4.5),
                    new Point(-2.5, 0),
                    new Point(-5, 4.5)
                },
                Fill = fill,
                Stroke = UiTheme.BgDarkBrush,
                StrokeThickness = 0.8
            };

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new RotateTransform(angle));
            tg.Children.Add(new TranslateTransform(mx, my));
            poly.RenderTransform = tg;
            return poly;
        }

        private void DrawNodes()
        {
            _nodeLayer.Children.Clear();

            HashSet<string> activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string originId = null;
            string destId = null;
            if (_currentRoute != null && _currentRoute.Nodes.Count > 0)
            {
                for (int i = 0; i < _currentRoute.Nodes.Count; i++)
                    activeIds.Add(_currentRoute.Nodes[i].Id);
                originId = _currentRoute.Nodes[0].Id;
                destId = _currentRoute.Nodes[_currentRoute.Nodes.Count - 1].Id;
            }

            IList<RoyalZoneNode> nodes = _graph.AllNodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                RoyalZoneNode node = nodes[i];
                bool onRoute = activeIds.Contains(node.Id);
                bool isOrigin = string.Equals(node.Id, originId, StringComparison.OrdinalIgnoreCase);
                bool isDest = string.Equals(node.Id, destId, StringComparison.OrdinalIgnoreCase);

                double size = node.IsMajorDestination ? 24.0 : (onRoute ? 16.0 : 12.5);
                Brush fillBrush = GetZoneFillBrush(node);
                Brush strokeBrush = (isOrigin || isDest)
                    ? Brushes.White
                    : (onRoute ? UiTheme.GoldBrush : UiTheme.BrushHex("#0B0F15"));

                Grid hitTarget = new Grid
                {
                    Width = size + 10,
                    Height = size + 10,
                    Background = Brushes.Transparent,
                    Cursor = Cursors.Hand
                };

                if (node.HasUnderwayEntrance)
                {
                    Ellipse tunnelHalo = new Ellipse
                    {
                        Width = size + 7,
                        Height = size + 7,
                        Stroke = UiTheme.BrushHex("#C084FC"),
                        StrokeThickness = 1.4,
                        StrokeDashArray = new DoubleCollection(new double[] { 2, 1.5 }),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    hitTarget.Children.Add(tunnelHalo);
                }

                Ellipse circle = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = fillBrush,
                    Stroke = strokeBrush,
                    StrokeThickness = node.IsMajorDestination ? 2.4 : (onRoute ? 2.2 : 1.4),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                hitTarget.Children.Add(circle);

                if (node.IsMajorDestination)
                {
                    Ellipse innerDot = new Ellipse
                    {
                        Width = 7,
                        Height = 7,
                        Fill = string.Equals(node.Id, "Caerleon", StringComparison.OrdinalIgnoreCase)
                            ? UiTheme.RedBrush
                            : UiTheme.BgDarkBrush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    hitTarget.Children.Add(innerDot);
                }

                RoyalZoneNode captured = node;
                hitTarget.MouseEnter += (s, e) =>
                {
                    circle.Stroke = Brushes.White;
                    ShowNodeInInspector(captured);
                };
                hitTarget.MouseLeave += (s, e) =>
                {
                    circle.Stroke = strokeBrush;
                };
                hitTarget.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
                    Action<RoyalZoneNode, bool> cb = NodeLeftClicked;
                    if (cb != null) cb(captured, ctrl);
                };
                hitTarget.MouseRightButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    Action<RoyalZoneNode> cb = NodeRightClicked;
                    if (cb != null) cb(captured);
                };

                Canvas.SetLeft(hitTarget, node.X - (size + 10) / 2.0);
                Canvas.SetTop(hitTarget, node.Y - (size + 10) / 2.0);
                _nodeLayer.Children.Add(hitTarget);

                bool showLabel = _labelMode == 1 ||
                                 node.IsMajorDestination ||
                                 onRoute ||
                                 (_labelMode == 0 && (node.IsStarterCross || node.HasUnderwayEntrance || _scaleTransform.ScaleX >= 0.72));

                if (showLabel)
                {
                    Border lblBg = new Border
                    {
                        Background = node.IsMajorDestination
                            ? UiTheme.BrushHex("#E50B1019")
                            : (onRoute ? UiTheme.BrushHex("#DC131B29") : UiTheme.BrushHex("#980B0F16")),
                        BorderBrush = node.IsMajorDestination
                            ? UiTheme.GoldDarkBrush
                            : (onRoute ? UiTheme.GoldDarkBrush : Brushes.Transparent),
                        BorderThickness = new Thickness(node.IsMajorDestination || onRoute ? 1 : 0),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(node.IsMajorDestination ? 6 : 4, 1, node.IsMajorDestination ? 6 : 4, 1),
                        IsHitTestVisible = false
                    };

                    TextBlock lbl = new TextBlock
                    {
                        Text = node.Name,
                        FontSize = node.IsMajorDestination ? 11.5 : (onRoute ? 10.5 : 9.5),
                        FontWeight = (node.IsMajorDestination || onRoute) ? FontWeights.Bold : FontWeights.Medium,
                        Foreground = node.IsMajorDestination
                            ? (string.Equals(node.Id, "Caerleon", StringComparison.OrdinalIgnoreCase) ? UiTheme.GoldBrush : Brushes.White)
                            : (onRoute ? UiTheme.GoldBrush : UiTheme.BrushHex("#CBD5E1"))
                    };
                    lblBg.Child = lbl;

                    double approxWidth = node.Name.Length * (node.IsMajorDestination ? 6.6 : 5.4) + 10.0;
                    Canvas.SetLeft(lblBg, node.X - approxWidth / 2.0);
                    Canvas.SetTop(lblBg, node.Y + size * 0.52 + 2.0);
                    _nodeLayer.Children.Add(lblBg);
                }
            }
        }

        private static Brush GetZoneFillBrush(RoyalZoneNode node)
        {
            if (string.Equals(node.Id, "Caerleon", StringComparison.OrdinalIgnoreCase))
                return UiTheme.GoldBrush;

            switch (node.Security)
            {
                case ZoneSecurity.City: return UiTheme.GoldBrush;
                case ZoneSecurity.Blue: return UiTheme.BrushHex("#3B82F6");
                case ZoneSecurity.Yellow: return UiTheme.BrushHex("#F59E0B");
                case ZoneSecurity.Red: return UiTheme.BrushHex("#EF4444");
                case ZoneSecurity.Underway: return UiTheme.BrushHex("#A855F7");
                case ZoneSecurity.Mists: return UiTheme.BrushHex("#8B5CF6");
                default: return UiTheme.TextMutedBrush;
            }
        }

        private void ShowNodeInInspector(RoyalZoneNode node)
        {
            _inspTitle.Text = string.Format("{0}  [{1} • {2}]", node.Name, node.TierLabel, node.Biome);
            string uwTag = node.HasUnderwayEntrance ? "  •  🚇 Entrada do Subterrâneo (Underway)" : "";
            _inspBadges.Text = node.SecurityLabel + uwTag;
            _inspBadges.Foreground = node.IsLethal ? UiTheme.RedBrush : (node.Security == ZoneSecurity.Yellow ? UiTheme.WarnBrush : UiTheme.GreenBrush);
            _inspNote.Text = !string.IsNullOrEmpty(node.Note)
                ? node.Note
                : "Clique Esq. define Origem • Ctrl+Clique adiciona Parada • Clique Dir. define Destino.";
        }

        private void OnViewportMouseWheel(object sender, MouseWheelEventArgs e)
        {
            double factor = e.Delta > 0 ? 1.15 : (1.0 / 1.15);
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
            double newScale = Math.Max(0.32, Math.Min(2.60, oldScale * factor));
            double ratio = newScale / oldScale;

            _translateTransform.X = viewportPoint.X - (viewportPoint.X - _translateTransform.X) * ratio;
            _translateTransform.Y = viewportPoint.Y - (viewportPoint.Y - _translateTransform.Y) * ratio;
            _scaleTransform.ScaleX = newScale;
            _scaleTransform.ScaleY = newScale;
            UpdateZoomLabel();

            if (_labelMode == 0 && ((oldScale < 0.72 && newScale >= 0.72) || (oldScale >= 0.72 && newScale < 0.72)))
            {
                DrawNodes();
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
