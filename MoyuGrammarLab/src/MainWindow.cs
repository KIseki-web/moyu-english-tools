using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace MoyuGrammarLab
{
    public class MainWindow : Window
    {
        private List<GrammarLesson> _lessons;
        private List<WordEntry> _words;
        private StudioData _data;
        private StudioPalette _p;

        private string _activeNav = "home";
        private string _lastGrammarId = "L01";
        private bool _isCustomMaximized = false;
        private Rect _restoreBounds;

        private Grid _outerPadGrid;
        private Border _shellBorder;
        private Grid _shellClipHost;
        private ContentControl _host;
        private Dictionary<string, Border> _navItems = new Dictionary<string, Border>();
        private Dictionary<string, FrameworkElement> _navIndicators = new Dictionary<string, FrameworkElement>();
        private Dictionary<string, TextBlock> _navIcons = new Dictionary<string, TextBlock>();
        private Dictionary<string, TextBlock> _navLabels = new Dictionary<string, TextBlock>();
        private TextBlock _maxBtnGlyph;

        private TypingView _typingView;
        private GrammarView _grammarView;

        private const double ShadowMargin = 14.0;
        private const double ShellRadius = 16.0;

        public MainWindow(List<GrammarLesson> lessons, List<WordEntry> words, StudioData data)
        {
            _lessons = lessons;
            _words = words;
            _data = data;
            _lastGrammarId = string.IsNullOrEmpty(data.LastLessonId) ? "L01" : data.LastLessonId;
            _p = StudioPalette.Create(_data.Theme);

            Title = "零基础语法与拼写实验室";
            Width = 1152;
            Height = 748;
            MinWidth = 940;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = UiHelpers.MainFont;

            ImageSource appIcon = UiHelpers.CreateAppIcon();
            if (appIcon != null) Icon = appIcon;

            Closed += delegate { SpeechHelper.Dispose(); };
            StateChanged += OnWinStateChanged;

            BuildShell();
            Navigate(_activeNav, null, false);
            Loaded += delegate
            {
                UiHelpers.AnimateIn(_shellBorder, 10, 300);
            };
        }

        private void OnWinStateChanged(object sender, EventArgs e)
        {
            // Keep custom maximize state aligned if minimized/restored via taskbar
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                ToggleMaximize();
            }
        }

        private void ToggleMaximize()
        {
            if (!_isCustomMaximized)
            {
                _restoreBounds = new Rect(Left, Top, Width, Height);
                Rect wa = SystemParameters.WorkArea;
                Left = wa.Left;
                Top = wa.Top;
                Width = wa.Width;
                Height = wa.Height;
                _isCustomMaximized = true;
                _outerPadGrid.Margin = new Thickness(0);
                _shellBorder.CornerRadius = new CornerRadius(0);
                _shellBorder.BorderThickness = new Thickness(0);
                _shellBorder.Effect = null;
                if (_maxBtnGlyph != null) _maxBtnGlyph.Text = "❐";
            }
            else
            {
                Left = _restoreBounds.Left;
                Top = _restoreBounds.Top;
                Width = _restoreBounds.Width;
                Height = _restoreBounds.Height;
                _isCustomMaximized = false;
                _outerPadGrid.Margin = new Thickness(ShadowMargin);
                _shellBorder.CornerRadius = new CornerRadius(ShellRadius);
                _shellBorder.BorderThickness = new Thickness(1);
                _shellBorder.Effect = UiHelpers.MakeSoftShadow(_p, 26, 8, _p.IsDark ? 0.56 : 0.24);
                if (_maxBtnGlyph != null) _maxBtnGlyph.Text = "□";
            }
            UpdateShellClip();
        }

        private void UpdateShellClip()
        {
            if (_shellClipHost == null) return;
            double w = _shellClipHost.ActualWidth;
            double h = _shellClipHost.ActualHeight;
            if (w <= 0 || h <= 0) return;
            double r = _isCustomMaximized ? 0 : (ShellRadius - 1);
            _shellClipHost.Clip = new RectangleGeometry(new Rect(0, 0, w, h), r, r);
        }

        private void BuildShell()
        {
            _p = StudioPalette.Create(_data.Theme);
            UiHelpers.ApplyModernScrollBarResources(Resources, _p);

            _navItems.Clear();
            _navIndicators.Clear();
            _navIcons.Clear();
            _navLabels.Clear();

            _outerPadGrid = new Grid();
            _outerPadGrid.Margin = _isCustomMaximized ? new Thickness(0) : new Thickness(ShadowMargin);

            _shellBorder = new Border();
            _shellBorder.Background = _p.ShellBg;
            _shellBorder.BorderBrush = _p.ShellBorder;
            _shellBorder.BorderThickness = _isCustomMaximized ? new Thickness(0) : new Thickness(1);
            _shellBorder.CornerRadius = _isCustomMaximized ? new CornerRadius(0) : new CornerRadius(ShellRadius);
            _shellBorder.Effect = _isCustomMaximized ? null : UiHelpers.MakeSoftShadow(_p, 26, 8, _p.IsDark ? 0.56 : 0.24);
            _shellBorder.SnapsToDevicePixels = true;

            _shellClipHost = new Grid();
            _shellClipHost.SizeChanged += delegate { UpdateShellClip(); };

            // Layer 0: Atmospheric ambient light orbs for unmistakable frosted 3D depth
            Canvas orbs = new Canvas();
            orbs.IsHitTestVisible = false;

            Ellipse o1 = new Ellipse { Width = 540, Height = 540, Fill = _p.Orb1 };
            Canvas.SetLeft(o1, -130);
            Canvas.SetTop(o1, -140);
            orbs.Children.Add(o1);

            Ellipse o2 = new Ellipse { Width = 620, Height = 620, Fill = _p.Orb2 };
            Canvas.SetLeft(o2, 460);
            Canvas.SetTop(o2, -160);
            orbs.Children.Add(o2);

            Ellipse o3 = new Ellipse { Width = 520, Height = 520, Fill = _p.Orb3 };
            Canvas.SetLeft(o3, 220);
            Canvas.SetTop(o3, 340);
            orbs.Children.Add(o3);
            _shellClipHost.Children.Add(orbs);

            // Subtle specular glass sheen along top edge
            Border sheen = new Border { Height = 86, VerticalAlignment = VerticalAlignment.Top, Background = _p.TopSheen, IsHitTestVisible = false };
            _shellClipHost.Children.Add(sheen);

            // Layer 1: Main app grid (sidebar + right column)
            Grid mainGrid = new Grid();
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(222) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left frosted sidebar
            Border side = new Border();
            side.Background = _p.SidebarBg;
            side.BorderBrush = _p.SidebarBorder;
            side.BorderThickness = new Thickness(0, 0, 1, 0);

            DockPanel sDock = new DockPanel();
            sDock.Margin = new Thickness(12, 16, 12, 14);

            // Allow dragging the window from the top area of the sidebar too
            side.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs ev)
            {
                if (ev.OriginalSource == side || ev.OriginalSource == sDock)
                {
                    SafeDragMove(ev);
                }
            };

            // Bottom utility area
            StackPanel bottom = new StackPanel();
            bottom.Margin = new Thickness(0, 10, 0, 0);

            Border syncPill = new Border
            {
                Background = Storage.HasWordBarConnection ? _p.OkSoft : _p.ChipBg,
                BorderBrush = _p.CardBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 8)
            };
            syncPill.Child = new TextBlock
            {
                Text = Storage.HasWordBarConnection ? "● 已联动桌面单词条" : "● 独立词库模式 (439词)",
                FontSize = 11,
                Foreground = Storage.HasWordBarConnection ? _p.Ok : _p.TextMuted
            };
            bottom.Children.Add(syncPill);

            if (!string.IsNullOrEmpty(Storage.SiblingWordBarExe))
            {
                Button bOpenBar = UiHelpers.MakeFlatButton("打开桌面摸鱼单词条", _p, false, 10, 6, 11.5);
                bOpenBar.Margin = new Thickness(0, 0, 0, 8);
                bOpenBar.HorizontalAlignment = HorizontalAlignment.Stretch;
                bOpenBar.Click += delegate
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(Storage.SiblingWordBarExe);
                        psi.WorkingDirectory = Storage.SiblingWordBarDir;
                        Process.Start(psi);
                    }
                    catch (Exception ex)
                    {
                        Storage.LogError("LaunchWordBar", ex);
                    }
                };
                bottom.Children.Add(bOpenBar);
            }

            Button bTheme = UiHelpers.MakeFlatButton(_p.IsDark ? "☀ 切换浅色磨砂" : "🌙 切换深色磨砂", _p, false, 10, 6, 11.5);
            bTheme.HorizontalAlignment = HorizontalAlignment.Stretch;
            bTheme.Click += delegate { ToggleThemeSmooth(); };
            bottom.Children.Add(bTheme);

            DockPanel.SetDock(bottom, Dock.Bottom);
            sDock.Children.Add(bottom);

            // Top brand + nav items
            StackPanel top = new StackPanel();
            StackPanel brand = new StackPanel { Margin = new Thickness(6, 4, 6, 22), Cursor = Cursors.Arrow };
            brand.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs ev) { SafeDragMove(ev); };

            StackPanel brandRow = new StackPanel { Orientation = Orientation.Horizontal };
            Border logo = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(9),
                Background = _p.AccentGrad,
                BorderBrush = StudioPalette.B("#55FFFFFF"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0),
                Effect = UiHelpers.MakeAccentGlow(_p, 14, _p.IsDark ? 0.5 : 0.3)
            };
            logo.Child = new TextBlock { Text = "G", Foreground = Brushes.White, FontSize = 17, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            brandRow.Children.Add(logo);

            StackPanel bTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            bTxt.Children.Add(new TextBlock { Text = "语法 & 拼写实验室", FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary });
            bTxt.Children.Add(new TextBlock { Text = "零基础成套进阶", FontSize = 10.5, Foreground = _p.TextMuted });
            brandRow.Children.Add(bTxt);
            brand.Children.Add(brandRow);
            top.Children.Add(brand);

            top.Children.Add(MakeNavItem("home", "⌂", "学习总览"));
            top.Children.Add(MakeNavItem("grammar", "▤", "语法课程（12课）"));
            top.Children.Add(MakeNavItem("typing", "⌨", "打字背词测试"));
            top.Children.Add(MakeNavItem("mistakes", "↺", "错词与记录"));

            sDock.Children.Add(top);
            side.Child = sDock;
            Grid.SetColumn(side, 0);
            mainGrid.Children.Add(side);

            // Right column: Custom frameless title bar + page content host
            Grid rightCol = new Grid();
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            rightCol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border titleBar = BuildCustomTitleBar();
            Grid.SetRow(titleBar, 0);
            rightCol.Children.Add(titleBar);

            _host = new ContentControl();
            _host.RenderTransform = new TranslateTransform();
            Grid.SetRow(_host, 1);
            rightCol.Children.Add(_host);

            Grid.SetColumn(rightCol, 1);
            mainGrid.Children.Add(rightCol);

            _shellClipHost.Children.Add(mainGrid);
            _shellBorder.Child = _shellClipHost;
            _outerPadGrid.Children.Add(_shellBorder);

            // Invisible edge resize handles (zero visual clutter, smooth resize from any side!)
            AddResizeHandles(_outerPadGrid);

            Content = _outerPadGrid;
            UpdateNavStyles();
        }

        private Border BuildCustomTitleBar()
        {
            Border bar = new Border();
            bar.Background = Brushes.Transparent;
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2)
                {
                    ToggleMaximize();
                }
                else
                {
                    SafeDragMove(e);
                }
            };

            DockPanel dp = new DockPanel();
            dp.Margin = new Thickness(18, 0, 10, 0);

            // Window control buttons (minimal glass style)
            StackPanel ctrls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            ctrls.Children.Add(MakeWinBtn("─", false, delegate { WindowState = WindowState.Minimized; }));
            ctrls.Children.Add(MakeWinBtn(_isCustomMaximized ? "❐" : "□", false, delegate { ToggleMaximize(); }, out _maxBtnGlyph));
            ctrls.Children.Add(MakeWinBtn("×", true, delegate { Close(); }));
            DockPanel.SetDock(ctrls, Dock.Right);
            dp.Children.Add(ctrls);

            TextBlock miniTitle = new TextBlock
            {
                Text = "零基础英语学习空间",
                FontSize = 11.5,
                Foreground = _p.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0.78
            };
            dp.Children.Add(miniTitle);

            bar.Child = dp;
            return bar;
        }

        private Button MakeWinBtn(string glyph, bool isClose, Action onClick)
        {
            TextBlock dummy;
            return MakeWinBtn(glyph, isClose, onClick, out dummy);
        }

        private Button MakeWinBtn(string glyph, bool isClose, Action onClick, out TextBlock glyphRef)
        {
            TextBlock tb = new TextBlock
            {
                Text = glyph,
                FontSize = isClose ? 15 : 12,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = _p.TextMuted,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            glyphRef = tb;

            Button btn = new Button();
            btn.Content = tb;
            btn.Width = 34;
            btn.Height = 26;
            btn.Margin = new Thickness(2, 0, 0, 0);
            btn.Cursor = Cursors.Hand;
            btn.Background = Brushes.Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Focusable = false;

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            btn.MouseEnter += delegate
            {
                btn.Background = isClose ? _p.CloseHoverBg : _p.HoverBg;
                tb.Foreground = isClose ? Brushes.White : _p.TextPrimary;
            };
            btn.MouseLeave += delegate
            {
                btn.Background = Brushes.Transparent;
                tb.Foreground = _p.TextMuted;
            };
            btn.Click += delegate { onClick(); };
            return btn;
        }

        private void SafeDragMove(MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed && !_isCustomMaximized)
            {
                try { DragMove(); } catch { }
            }
        }

        private void AddResizeHandles(Grid container)
        {
            double edge = 6.0;
            // Right edge
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Right, VerticalAlignment.Stretch, edge, double.NaN, Cursors.SizeWE, 1, 0));
            // Left edge
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Left, VerticalAlignment.Stretch, edge, double.NaN, Cursors.SizeWE, -1, 0));
            // Bottom edge
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Stretch, VerticalAlignment.Bottom, double.NaN, edge, Cursors.SizeNS, 0, 1));
            // Top edge
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Stretch, VerticalAlignment.Top, double.NaN, edge, Cursors.SizeNS, 0, -1));
            // Bottom-Right corner
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Right, VerticalAlignment.Bottom, 14, 14, Cursors.SizeNWSE, 1, 1));
            // Bottom-Left corner
            container.Children.Add(MakeResizeThumb(HorizontalAlignment.Left, VerticalAlignment.Bottom, 14, 14, Cursors.SizeNESW, -1, 1));
        }

        private Thumb MakeResizeThumb(HorizontalAlignment ha, VerticalAlignment va, double w, double h, Cursor cur, int dxMode, int dyMode)
        {
            Thumb t = new Thumb();
            t.HorizontalAlignment = ha;
            t.VerticalAlignment = va;
            if (!double.IsNaN(w)) t.Width = w;
            if (!double.IsNaN(h)) t.Height = h;
            t.Cursor = cur;
            t.Opacity = 0;
            t.DragDelta += delegate(object sender, DragDeltaEventArgs e)
            {
                if (_isCustomMaximized) return;
                if (dxMode == 1)
                {
                    Width = Math.Max(MinWidth, Width + e.HorizontalChange);
                }
                else if (dxMode == -1)
                {
                    double nw = Math.Max(MinWidth, Width - e.HorizontalChange);
                    if (nw != Width)
                    {
                        Left += (Width - nw);
                        Width = nw;
                    }
                }
                if (dyMode == 1)
                {
                    Height = Math.Max(MinHeight, Height + e.VerticalChange);
                }
                else if (dyMode == -1)
                {
                    double nh = Math.Max(MinHeight, Height - e.VerticalChange);
                    if (nh != Height)
                    {
                        Top += (Height - nh);
                        Height = nh;
                    }
                }
            };
            return t;
        }

        private Border MakeNavItem(string key, string icon, string label)
        {
            Border b = new Border();
            b.CornerRadius = new CornerRadius(9);
            b.Padding = new Thickness(11, 10, 11, 10);
            b.Margin = new Thickness(0, 0, 0, 5);
            b.BorderThickness = new Thickness(1);
            b.Cursor = Cursors.Hand;

            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            Border ind = new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), Background = _p.Accent, Margin = new Thickness(0, 0, 9, 0) };
            sp.Children.Add(ind);

            TextBlock ic = new TextBlock { Text = icon, Width = 20, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(ic);

            TextBlock lb = new TextBlock { Text = label, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(lb);

            b.Child = sp;

            _navItems[key] = b;
            _navIndicators[key] = ind;
            _navIcons[key] = ic;
            _navLabels[key] = lb;

            b.MouseEnter += delegate
            {
                if (_activeNav != key)
                {
                    b.Background = _p.HoverBg;
                }
            };
            b.MouseLeave += delegate
            {
                if (_activeNav != key)
                {
                    b.Background = Brushes.Transparent;
                }
            };
            b.MouseLeftButtonUp += delegate
            {
                if (_activeNav != key) Navigate(key, null, true);
            };
            return b;
        }

        private void UpdateNavStyles()
        {
            foreach (KeyValuePair<string, Border> kv in _navItems)
            {
                string key = kv.Key;
                bool active = (_activeNav == key);
                Border b = kv.Value;
                b.Background = active ? _p.NavActiveBg : Brushes.Transparent;
                b.BorderBrush = active ? StudioPalette.B(_p.IsDark ? "#2E60A5FA" : "#302563EB") : Brushes.Transparent;
                _navIndicators[key].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                _navIcons[key].Foreground = active ? _p.Accent : _p.TextMuted;
                _navLabels[key].Foreground = active ? _p.Accent : _p.TextSecondary;
                _navLabels[key].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
            }
        }

        private void ToggleThemeSmooth()
        {
            DoubleAnimation fadeOut = new DoubleAnimation(1.0, 0.35, TimeSpan.FromMilliseconds(120));
            fadeOut.Completed += delegate
            {
                _data.Theme = _p.IsDark ? "light" : "dark";
                Storage.SaveStudioData(_data);
                _grammarView = null;
                _typingView = null;
                BuildShell();
                Navigate(_activeNav, _lastGrammarId, false);
                DoubleAnimation fadeIn = new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(220));
                fadeIn.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                _shellBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            };
            _shellBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        public void Navigate(string viewKey, string lessonId)
        {
            Navigate(viewKey, lessonId, true);
        }

        public void Navigate(string viewKey, string lessonId, bool animate)
        {
            _activeNav = viewKey;
            if (!string.IsNullOrEmpty(lessonId)) _lastGrammarId = lessonId;

            UpdateNavStyles();

            UIElement nextView = null;
            if (viewKey == "home")
            {
                nextView = new HomeView(
                    _lessons, _data, _p,
                    delegate(string lid) { Navigate("grammar", lid, true); },
                    delegate { Navigate("typing", null, true); },
                    delegate { Navigate("mistakes", null, true); });
            }
            else if (viewKey == "grammar")
            {
                _grammarView = new GrammarView(_lessons, _data, _p, _lastGrammarId, delegate { });
                if (!string.IsNullOrEmpty(lessonId))
                {
                    _grammarView.OpenLesson(lessonId, false);
                }
                nextView = _grammarView;
            }
            else if (viewKey == "typing")
            {
                _words = Storage.LoadWords();
                _typingView = new TypingView(_words, _data, _p, delegate { });
                nextView = _typingView;
            }
            else if (viewKey == "mistakes")
            {
                _words = Storage.LoadWords();
                nextView = new MistakeView(
                    _words, _data, _p,
                    delegate(List<WordEntry> wList, string lbl)
                    {
                        _activeNav = "typing";
                        UpdateNavStyles();
                        TypingView tv = new TypingView(_words, _data, _p, delegate { });
                        _host.Content = tv;
                        tv.StartWithCustomWords(wList, lbl);
                        UiHelpers.AnimateIn(_host, 12, 240);
                    },
                    delegate(string lid) { Navigate("grammar", lid, true); },
                    delegate { });
            }

            if (nextView != null)
            {
                _host.Content = nextView;
                if (animate)
                {
                    UiHelpers.AnimateIn(_host, 14, 240);
                }
                else
                {
                    _host.Opacity = 1.0;
                    TranslateTransform tt = _host.RenderTransform as TranslateTransform;
                    if (tt != null) tt.Y = 0;
                }
            }
        }
    }
}
