using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace MoyuWordBar
{
    public class MainBarWindow : Window
    {
        private AppSettings _settings;
        private WordScheduler _scheduler;
        private ThemePalette _palette;
        private WordEntry _currentWord;

        private Border _rootBorder;
        private Ellipse _statusDot;
        private TextBlock _tbWord;
        private TextBlock _tbIpa;
        private TextBlock _tbPos;
        private TextBlock _tbSep;
        private TextBlock _tbMeaning;
        private TextBlock _tbProgress;
        private TextBlock _tbToast;

        private System.Windows.Controls.Button _btnKnown;
        private System.Windows.Controls.Button _btnUnknown;
        private System.Windows.Controls.Button _btnKill;

        private Popup _detailPopup;
        private Border _popupCard;
        private TextBlock _pWord;
        private TextBlock _pSyllable;
        private TextBlock _pLevel;
        private TextBlock _pIpa;
        private TextBlock _pMeaning;
        private TextBlock _pExample;
        private TextBlock _pExampleZh;
        private TextBlock _pStats;
        private TextBlock _pHint;

        private DispatcherTimer _toastTimer;
        private DispatcherTimer _popupHideTimer;
        private DispatcherTimer _popupShowTimer;

        private NotifyIcon _trayIcon;
        private HwndSource _hwndSource;
        private bool _isPointerOverBar = false;
        private bool _isPointerOverPopup = false;
        private bool _isDragging = false;
        private System.Windows.Point _dragStartScreen;
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _isExiting = false;

        private ManagerWindow _managerWindow;
        private SettingsWindow _settingsWindow;

        public MainBarWindow(AppSettings settings, WordScheduler scheduler)
        {
            _settings = settings;
            _scheduler = scheduler;
            _palette = ThemePalette.Create(settings.Theme);

            Title = "MoyuWordBar";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Width;
            Height = _settings.BarHeight;
            Opacity = _settings.Opacity;
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI, Microsoft YaHei UI");

            BuildBarUi();
            BuildDetailPopup();
            BuildContextMenu();
            InitTrayIcon();
            InitTimers();

            Loaded += OnLoaded;
            Closing += OnClosing;
            MouseEnter += OnBarMouseEnter;
            MouseLeave += OnBarMouseLeave;
            MouseLeftButtonDown += OnBarMouseLeftDown;
            MouseMove += OnBarMouseMove;
            MouseLeftButtonUp += OnBarMouseLeftUp;
            KeyDown += OnBarKeyDown;
            SizeChanged += delegate { RepositionIfDocked(); };

            SystemEvents.DisplaySettingsChanged += OnSystemDisplayChanged;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            ShowNextWord(false);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
            }

            NativeInterop.ApplyToolWindowStyle(this, _settings.HideFromAltTab);
            RegisterBossKey();
            ApplyThemeAndSettings();
            RepositionNow();
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                HideBar();
                return;
            }
            Cleanup();
        }

        public void ForceExit()
        {
            _isExiting = true;
            Cleanup();
            System.Windows.Application.Current.Shutdown();
        }

        private void Cleanup()
        {
            try
            {
                SystemEvents.DisplaySettingsChanged -= OnSystemDisplayChanged;
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                UnregisterBossKey();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
                SpeechHelper.Dispose();
            }
            catch
            {
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeInterop.WM_HOTKEY && wParam.ToInt32() == NativeInterop.BOSS_HOTKEY_ID)
            {
                ToggleVisibility();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void RegisterBossKey()
        {
            UnregisterBossKey();
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            uint mods, vk;
            if (NativeInterop.ParseHotKey(_settings.BossKey, out mods, out vk))
            {
                bool ok = NativeInterop.RegisterHotKey(hwnd, NativeInterop.BOSS_HOTKEY_ID, mods, vk);
                if (!ok)
                {
                    Storage.LogError("RegisterHotKey", new Exception("Hotkey busy: " + _settings.BossKey));
                }
            }
        }

        private void UnregisterBossKey()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    NativeInterop.UnregisterHotKey(hwnd, NativeInterop.BOSS_HOTKEY_ID);
                }
            }
            catch
            {
            }
        }

        private void BuildBarUi()
        {
            _rootBorder = new Border();
            _rootBorder.CornerRadius = new CornerRadius(4);
            _rootBorder.BorderThickness = new Thickness(1);
            _rootBorder.Padding = new Thickness(10, 0, 8, 0);
            _rootBorder.SnapsToDevicePixels = true;

            Grid grid = new Grid();
            grid.VerticalAlignment = VerticalAlignment.Center;

            StackPanel left = new StackPanel();
            left.Orientation = System.Windows.Controls.Orientation.Horizontal;
            left.VerticalAlignment = VerticalAlignment.Center;

            // Minimal tier/state dot (5px)
            _statusDot = new Ellipse();
            _statusDot.Width = 6;
            _statusDot.Height = 6;
            _statusDot.Margin = new Thickness(0, 0, 8, 0);
            _statusDot.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(_statusDot);

            // Word (click to speak offline en-US TTS)
            _tbWord = new TextBlock();
            _tbWord.FontWeight = FontWeights.SemiBold;
            _tbWord.VerticalAlignment = VerticalAlignment.Center;
            _tbWord.Cursor = System.Windows.Input.Cursors.Hand;
            _tbWord.ToolTip = null;
            _tbWord.MouseLeftButtonUp += OnWordClick;
            left.Children.Add(_tbWord);

            // Optional POS tag
            _tbPos = new TextBlock();
            _tbPos.Margin = new Thickness(5, 0, 0, 0);
            _tbPos.VerticalAlignment = VerticalAlignment.Center;
            _tbPos.Opacity = 0.78;
            left.Children.Add(_tbPos);

            // IPA
            _tbIpa = new TextBlock();
            _tbIpa.Margin = new Thickness(6, 0, 0, 0);
            _tbIpa.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(_tbIpa);

            // Hairline separator dot
            _tbSep = new TextBlock();
            _tbSep.Text = "·";
            _tbSep.Margin = new Thickness(7, 0, 7, 0);
            _tbSep.VerticalAlignment = VerticalAlignment.Center;
            left.Children.Add(_tbSep);

            // Meaning (or masked in PeekMode)
            _tbMeaning = new TextBlock();
            _tbMeaning.VerticalAlignment = VerticalAlignment.Center;
            _tbMeaning.TextTrimming = TextTrimming.CharacterEllipsis;
            _tbMeaning.MaxWidth = 210;
            left.Children.Add(_tbMeaning);

            // Tiny inline toast text (shown briefly after action)
            _tbToast = new TextBlock();
            _tbToast.Margin = new Thickness(8, 0, 0, 0);
            _tbToast.VerticalAlignment = VerticalAlignment.Center;
            _tbToast.Visibility = Visibility.Collapsed;
            left.Children.Add(_tbToast);

            // Subtle spacer before micro buttons
            Border spacer = new Border { Width = 10 };
            left.Children.Add(spacer);

            // Action micro buttons (low-key monochrome until hover)
            _btnKnown = MakeIconButton("✓", 11.5, "认识（Space / 1）");
            _btnKnown.Click += delegate { DoMarkKnown(); };
            AttachHoverColors(_btnKnown, true, false, false);
            left.Children.Add(_btnKnown);

            _btnUnknown = MakeIconButton("?", 11.5, "不认识（2）· 约3词后再复习");
            _btnUnknown.Click += delegate { DoMarkUnknown(); };
            AttachHoverColors(_btnUnknown, false, true, false);
            left.Children.Add(_btnUnknown);

            _btnKill = MakeIconButton("×", 14.0, "斩词（3）· 不再出现，可在词库恢复");
            _btnKill.Click += delegate { DoMarkKilled(); };
            AttachHoverColors(_btnKill, false, false, true);
            left.Children.Add(_btnKill);

            // Compact progress badge (click to open manager)
            _tbProgress = new TextBlock();
            _tbProgress.Margin = new Thickness(6, 0, 2, 0);
            _tbProgress.VerticalAlignment = VerticalAlignment.Center;
            _tbProgress.Cursor = System.Windows.Input.Cursors.Hand;
            _tbProgress.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs ev)
            {
                ev.Handled = true;
                OpenManager();
            };
            left.Children.Add(_tbProgress);

            grid.Children.Add(left);
            _rootBorder.Child = grid;
            Content = _rootBorder;
        }

        private System.Windows.Controls.Button MakeIconButton(string glyph, double fontSize, string tip)
        {
            System.Windows.Controls.Button btn = new System.Windows.Controls.Button();
            btn.Content = glyph;
            btn.Width = 22;
            btn.Height = 20;
            btn.Margin = new Thickness(1, 0, 1, 0);
            btn.Padding = new Thickness(0, -1, 0, 0);
            btn.FontSize = fontSize;
            btn.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            btn.FontWeight = FontWeights.Normal;
            btn.Background = System.Windows.Media.Brushes.Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Cursor = System.Windows.Input.Cursors.Hand;
            btn.Focusable = false;
            btn.VerticalAlignment = VerticalAlignment.Center;
            btn.ToolTip = tip;

            // Minimal flat button template (no ugly Windows 3D chrome!)
            ControlTemplate tpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.Name = "bd";
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Button.BackgroundProperty));
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            return btn;
        }

        private void AttachHoverColors(System.Windows.Controls.Button btn, bool isOk, bool isWarn, bool isKill)
        {
            btn.MouseEnter += delegate
            {
                if (isOk)
                {
                    btn.Background = _palette.OkHoverBg;
                    btn.Foreground = _palette.OkColor;
                }
                else if (isWarn)
                {
                    btn.Background = _palette.WarnHoverBg;
                    btn.Foreground = _palette.WarnColor;
                }
                else if (isKill)
                {
                    btn.Background = _palette.KillHoverBg;
                    btn.Foreground = _palette.KillColor;
                }
            };
            btn.MouseLeave += delegate
            {
                btn.Background = System.Windows.Media.Brushes.Transparent;
                btn.Foreground = _palette.TextMuted;
            };
        }

        private void BuildDetailPopup()
        {
            _detailPopup = new Popup();
            _detailPopup.AllowsTransparency = true;
            _detailPopup.StaysOpen = true;
            _detailPopup.Focusable = false;
            _detailPopup.PopupAnimation = PopupAnimation.Fade;
            _detailPopup.PlacementTarget = this;
            _detailPopup.Placement = PlacementMode.Top;
            _detailPopup.VerticalOffset = -4;

            _popupCard = new Border();
            _popupCard.CornerRadius = new CornerRadius(6);
            _popupCard.BorderThickness = new Thickness(1);
            _popupCard.Padding = new Thickness(12, 10, 12, 9);
            _popupCard.MaxWidth = 360;
            _popupCard.MinWidth = 240;

            _popupCard.MouseEnter += delegate
            {
                _isPointerOverPopup = true;
                _popupHideTimer.Stop();
            };
            _popupCard.MouseLeave += delegate
            {
                _isPointerOverPopup = false;
                _popupHideTimer.Start();
            };

            StackPanel sp = new StackPanel();

            // Row 1: word + syllable + level
            DockPanel r1 = new DockPanel();
            r1.Margin = new Thickness(0, 0, 0, 2);

            _pLevel = new TextBlock();
            _pLevel.FontSize = 10.5;
            _pLevel.Padding = new Thickness(5, 1, 5, 1);
            _pLevel.VerticalAlignment = VerticalAlignment.Center;
            Border lvlBadge = new Border { CornerRadius = new CornerRadius(3), Margin = new Thickness(6, 0, 0, 0) };
            lvlBadge.Child = _pLevel;
            lvlBadge.Tag = "badge";
            DockPanel.SetDock(lvlBadge, Dock.Right);
            r1.Children.Add(lvlBadge);

            StackPanel wLeft = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            _pWord = new TextBlock();
            _pWord.FontSize = 15;
            _pWord.FontWeight = FontWeights.SemiBold;
            _pWord.Cursor = System.Windows.Input.Cursors.Hand;
            _pWord.MouseLeftButtonUp += delegate
            {
                if (_currentWord != null) SpeechHelper.Speak(_currentWord.Word);
            };
            wLeft.Children.Add(_pWord);

            _pSyllable = new TextBlock();
            _pSyllable.FontSize = 11.5;
            _pSyllable.Margin = new Thickness(7, 2, 0, 0);
            _pSyllable.VerticalAlignment = VerticalAlignment.Center;
            wLeft.Children.Add(_pSyllable);

            TextBlock spk = new TextBlock { Text = "🔊", FontSize = 11, Margin = new Thickness(6, 1, 0, 0), Cursor = System.Windows.Input.Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
            spk.ToolTip = "点击朗读单词";
            spk.MouseLeftButtonUp += delegate
            {
                if (_currentWord != null) SpeechHelper.Speak(_currentWord.Word);
            };
            wLeft.Children.Add(spk);

            r1.Children.Add(wLeft);
            sp.Children.Add(r1);

            // Row 2: IPA + meaning
            StackPanel r2 = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            _pIpa = new TextBlock { FontSize = 11.5, Margin = new Thickness(0, 0, 8, 0) };
            _pMeaning = new TextBlock { FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
            r2.Children.Add(_pIpa);
            r2.Children.Add(_pMeaning);
            sp.Children.Add(r2);

            // Divider
            Border div = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 6), Tag = "div" };
            sp.Children.Add(div);

            // Row 3: Example sentence (clickable to speak)
            _pExample = new TextBlock();
            _pExample.FontSize = 12;
            _pExample.TextWrapping = TextWrapping.Wrap;
            _pExample.Cursor = System.Windows.Input.Cursors.Hand;
            _pExample.ToolTip = "点击朗读例句";
            _pExample.MouseLeftButtonUp += delegate
            {
                if (_currentWord != null && !string.IsNullOrEmpty(_currentWord.Example))
                {
                    SpeechHelper.Speak(_currentWord.Example);
                }
            };
            sp.Children.Add(_pExample);

            _pExampleZh = new TextBlock();
            _pExampleZh.FontSize = 11.5;
            _pExampleZh.Margin = new Thickness(0, 2, 0, 7);
            _pExampleZh.TextWrapping = TextWrapping.Wrap;
            sp.Children.Add(_pExampleZh);

            // Row 4: tiny footer stats + hint
            _pStats = new TextBlock { FontSize = 10.5 };
            sp.Children.Add(_pStats);

            _pHint = new TextBlock { FontSize = 10, Margin = new Thickness(0, 2, 0, 0), Opacity = 0.72 };
            sp.Children.Add(_pHint);

            _popupCard.Child = sp;
            _detailPopup.Child = _popupCard;
        }

        private void BuildContextMenu()
        {
            ContextMenu = null;
            // Using a fresh WPF ContextMenu built on open so checkmarks are always up to date
            MouseRightButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                e.Handled = true;
                System.Windows.Controls.ContextMenu menu = CreateWpfMenu();
                menu.IsOpen = true;
            };
        }

        private System.Windows.Controls.ContextMenu CreateWpfMenu()
        {
            System.Windows.Controls.ContextMenu m = new System.Windows.Controls.ContextMenu();

            AddMenuItem(m, IsVisible ? "隐藏状态栏" : "显示状态栏", delegate { ToggleVisibility(); }, false);
            AddMenuItem(m, "朗读当前单词", delegate { if (_currentWord != null) SpeechHelper.Speak(_currentWord.Word); }, false);
            System.Windows.Controls.MenuItem undoItem = AddMenuItem(m, "撤回上次标记", delegate { DoUndo(); }, false);
            undoItem.IsEnabled = _scheduler.CanUndo;
            m.Items.Add(new Separator());

            System.Windows.Controls.MenuItem scopeMenu = new System.Windows.Controls.MenuItem { Header = "切换词库" };
            AddScopeSubItem(scopeMenu, WordLevel.L1);
            AddScopeSubItem(scopeMenu, WordLevel.L2);
            AddScopeSubItem(scopeMenu, WordLevel.L3);
            AddScopeSubItem(scopeMenu, WordLevel.All);
            if (_scheduler.CountCustomWords() > 0)
            {
                AddScopeSubItem(scopeMenu, WordLevel.Custom);
            }
            m.Items.Add(scopeMenu);

            System.Windows.Controls.MenuItem dockMenu = new System.Windows.Controls.MenuItem { Header = "停靠位置" };
            AddMenuItem(dockMenu, "底部贴任务栏", delegate { SetDock("bottom", _settings.HorizontalAlign); }, _settings.DockEdge == "bottom");
            AddMenuItem(dockMenu, "顶部边缘", delegate { SetDock("top", _settings.HorizontalAlign); }, _settings.DockEdge == "top");
            AddMenuItem(dockMenu, "自由拖动", delegate { SetDock("free", _settings.HorizontalAlign); }, _settings.DockEdge == "free");
            dockMenu.Items.Add(new Separator());
            AddMenuItem(dockMenu, "靠左", delegate { SetDock(_settings.DockEdge == "free" ? "bottom" : _settings.DockEdge, "left"); }, _settings.DockEdge != "free" && _settings.HorizontalAlign == "left");
            AddMenuItem(dockMenu, "居中", delegate { SetDock(_settings.DockEdge == "free" ? "bottom" : _settings.DockEdge, "center"); }, _settings.DockEdge != "free" && _settings.HorizontalAlign == "center");
            AddMenuItem(dockMenu, "靠右", delegate { SetDock(_settings.DockEdge == "free" ? "bottom" : _settings.DockEdge, "right"); }, _settings.DockEdge != "free" && _settings.HorizontalAlign == "right");
            m.Items.Add(dockMenu);

            System.Windows.Controls.MenuItem themeMenu = new System.Windows.Controls.MenuItem { Header = "外观主题" };
            AddMenuItem(themeMenu, "跟随系统任务栏", delegate { SetTheme("auto"); }, _settings.Theme == "auto");
            AddMenuItem(themeMenu, "暗色", delegate { SetTheme("dark"); }, _settings.Theme == "dark");
            AddMenuItem(themeMenu, "浅色", delegate { SetTheme("light"); }, _settings.Theme == "light");
            m.Items.Add(themeMenu);

            AddMenuItem(m, "防窥模式（悬停显示释义）", delegate
            {
                _settings.PeekMode = !_settings.PeekMode;
                Storage.SaveSettings(_settings);
                RenderCurrentWord();
            }, _settings.PeekMode);

            m.Items.Add(new Separator());
            AddMenuItem(m, "词库与进度管理...", delegate { OpenManager(); }, false);
            AddMenuItem(m, "外观与设置...", delegate { OpenSettings(); }, false);
            AddMenuItem(m, "打开数据文件夹", delegate
            {
                Storage.EnsureDataDir();
                Process.Start("explorer.exe", Storage.DataDir);
            }, false);
            m.Items.Add(new Separator());
            AddMenuItem(m, "退出", delegate { ForceExit(); }, false);
            return m;
        }

        private System.Windows.Controls.MenuItem AddMenuItem(ItemsControl parent, string text, Action onClick, bool isChecked)
        {
            System.Windows.Controls.MenuItem item = new System.Windows.Controls.MenuItem();
            item.Header = text;
            item.IsChecked = isChecked;
            item.Click += delegate { onClick(); };
            parent.Items.Add(item);
            return item;
        }

        private void AddScopeSubItem(System.Windows.Controls.MenuItem parent, string scope)
        {
            ScopeStats stats = _scheduler.GetScopeStats(scope);
            string label = string.Format("{0}  ({1}词)", WordLevel.ToDisplay(scope), stats.Total);
            AddMenuItem(parent, label, delegate
            {
                _settings.ActiveScope = scope;
                Storage.SaveSettings(_settings);
                ShowNextWord(false);
            }, string.Equals(_settings.ActiveScope, scope, StringComparison.OrdinalIgnoreCase));
        }

        private void InitTrayIcon()
        {
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = CreateTrayIconBitmap();
            _trayIcon.Text = "摸鱼背单词 · 点击显隐";
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object sender, System.Windows.Forms.MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    ToggleVisibility();
                }
            };

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Opening += delegate
            {
                trayMenu.Items.Clear();
                ToolStripMenuItem tToggle = new ToolStripMenuItem(IsVisible ? "隐藏状态栏" : "显示状态栏");
                tToggle.Click += delegate { ToggleVisibility(); };
                trayMenu.Items.Add(tToggle);

                ToolStripMenuItem tUndo = new ToolStripMenuItem("撤回上次标记");
                tUndo.Enabled = _scheduler.CanUndo;
                tUndo.Click += delegate { DoUndo(); };
                trayMenu.Items.Add(tUndo);

                trayMenu.Items.Add(new ToolStripSeparator());

                ToolStripMenuItem tPeek = new ToolStripMenuItem("防窥模式（悬停显示释义）");
                tPeek.Checked = _settings.PeekMode;
                tPeek.Click += delegate
                {
                    _settings.PeekMode = !_settings.PeekMode;
                    Storage.SaveSettings(_settings);
                    RenderCurrentWord();
                };
                trayMenu.Items.Add(tPeek);

                ToolStripMenuItem tMgr = new ToolStripMenuItem("词库与进度管理...");
                tMgr.Click += delegate { OpenManager(); };
                trayMenu.Items.Add(tMgr);

                ToolStripMenuItem tSet = new ToolStripMenuItem("外观与设置...");
                tSet.Click += delegate { OpenSettings(); };
                trayMenu.Items.Add(tSet);

                ToolStripMenuItem tDir = new ToolStripMenuItem("打开数据文件夹");
                tDir.Click += delegate
                {
                    Storage.EnsureDataDir();
                    Process.Start("explorer.exe", Storage.DataDir);
                };
                trayMenu.Items.Add(tDir);

                trayMenu.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem tExit = new ToolStripMenuItem("退出");
                tExit.Click += delegate { ForceExit(); };
                trayMenu.Items.Add(tExit);
            };
            _trayIcon.ContextMenuStrip = trayMenu;
        }

        private System.Drawing.Icon CreateTrayIconBitmap()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(System.Drawing.Color.Transparent);

                    using (SolidBrush bg = new SolidBrush(System.Drawing.Color.FromArgb(245, 36, 44, 56)))
                    using (GraphicsPath path = RoundedRect(new System.Drawing.Rectangle(2, 2, 28, 28), 7))
                    {
                        g.FillPath(bg, path);
                    }
                    using (System.Drawing.Pen border = new System.Drawing.Pen(System.Drawing.Color.FromArgb(180, 96, 165, 250), 2f))
                    using (GraphicsPath path = RoundedRect(new System.Drawing.Rectangle(3, 3, 26, 26), 6))
                    {
                        g.DrawPath(border, path);
                    }
                    using (Font f = new Font("Segoe UI", 14, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel))
                    using (SolidBrush fg = new SolidBrush(System.Drawing.Color.White))
                    {
                        StringFormat sf = new StringFormat();
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString("W", f, fg, new RectangleF(0, 1, 32, 31), sf);
                    }
                }
                IntPtr hIcon = bmp.GetHicon();
                return System.Drawing.Icon.FromHandle(hIcon);
            }
        }

        private GraphicsPath RoundedRect(System.Drawing.Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void InitTimers()
        {
            _toastTimer = new DispatcherTimer();
            _toastTimer.Interval = TimeSpan.FromMilliseconds(1200);
            _toastTimer.Tick += delegate
            {
                _toastTimer.Stop();
                _tbToast.Visibility = Visibility.Collapsed;
                _tbProgress.Visibility = _settings.ShowProgress ? Visibility.Visible : Visibility.Collapsed;
            };

            _popupShowTimer = new DispatcherTimer();
            _popupShowTimer.Interval = TimeSpan.FromMilliseconds(260);
            _popupShowTimer.Tick += delegate
            {
                _popupShowTimer.Stop();
                if (_isPointerOverBar && _settings.ShowExamplePopup && _currentWord != null)
                {
                    UpdatePopupPlacement();
                    _detailPopup.IsOpen = true;
                }
            };

            _popupHideTimer = new DispatcherTimer();
            _popupHideTimer.Interval = TimeSpan.FromMilliseconds(200);
            _popupHideTimer.Tick += delegate
            {
                _popupHideTimer.Stop();
                if (!_isPointerOverBar && !_isPointerOverPopup)
                {
                    _detailPopup.IsOpen = false;
                }
            };
        }

        public void ApplyThemeAndSettings()
        {
            _palette = ThemePalette.Create(_settings.Theme);
            Height = _settings.BarHeight;
            Opacity = _settings.Opacity;

            if (_settings.BarWidthMode == "fixed")
            {
                SizeToContent = SizeToContent.Manual;
                Width = _settings.BarFixedWidth;
            }
            else
            {
                SizeToContent = SizeToContent.Width;
                MinWidth = 220;
                MaxWidth = 860;
            }

            _rootBorder.Background = _palette.BarBg;
            _rootBorder.BorderBrush = _palette.BarBorder;

            _tbWord.FontSize = _settings.FontSize + 0.5;
            _tbWord.Foreground = _palette.TextPrimary;
            _tbPos.FontSize = Math.Max(9.5, _settings.FontSize - 2);
            _tbPos.Foreground = _palette.TextMuted;
            _tbIpa.FontSize = Math.Max(10, _settings.FontSize - 1.5);
            _tbIpa.Foreground = _palette.TextMuted;
            _tbSep.Foreground = _palette.TextMuted;
            _tbMeaning.FontSize = _settings.FontSize - 0.5;
            _tbMeaning.Foreground = _palette.TextSecondary;
            _tbProgress.FontSize = Math.Max(10, _settings.FontSize - 2);
            _tbProgress.Foreground = _palette.TextMuted;
            _tbToast.FontSize = Math.Max(10, _settings.FontSize - 2);

            _btnKnown.Foreground = _palette.TextMuted;
            _btnUnknown.Foreground = _palette.TextMuted;
            _btnKill.Foreground = _palette.TextMuted;

            // Popup colors
            _popupCard.Background = _palette.PopupBg;
            _popupCard.BorderBrush = _palette.PopupBorder;
            _pWord.Foreground = _palette.TextPrimary;
            _pSyllable.Foreground = _palette.AccentBlue;
            _pLevel.Foreground = _palette.AccentBlue;
            _pIpa.Foreground = _palette.TextMuted;
            _pMeaning.Foreground = _palette.TextPrimary;
            _pExample.Foreground = _palette.TextPrimary;
            _pExampleZh.Foreground = _palette.TextSecondary;
            _pStats.Foreground = _palette.TextMuted;
            _pHint.Foreground = _palette.TextMuted;

            // Update tagged inner elements in popup
            StackPanel sp = _popupCard.Child as StackPanel;
            if (sp != null)
            {
                foreach (UIElement el in sp.Children)
                {
                    Border b = el as Border;
                    if (b != null && (b.Tag as string) == "div")
                    {
                        b.Background = _palette.Divider;
                    }
                    DockPanel dp = el as DockPanel;
                    if (dp != null)
                    {
                        foreach (UIElement child in dp.Children)
                        {
                            Border badge = child as Border;
                            if (badge != null && (badge.Tag as string) == "badge")
                            {
                                badge.Background = _palette.BadgeBg;
                            }
                        }
                    }
                }
            }

            NativeInterop.ApplyToolWindowStyle(this, _settings.HideFromAltTab);
            RegisterBossKey();
            RenderCurrentWord();
            RepositionNow();
        }

        private void SetDock(string edge, string align)
        {
            _settings.DockEdge = edge;
            _settings.HorizontalAlign = align;
            if (edge != "free")
            {
                _settings.CustomX = -1;
            }
            Storage.SaveSettings(_settings);
            RepositionNow();
        }

        private void SetTheme(string theme)
        {
            _settings.Theme = theme;
            Storage.SaveSettings(_settings);
            ApplyThemeAndSettings();
        }

        private void RepositionIfDocked()
        {
            if (_isDragging) return;
            if (_settings.DockEdge != "free")
            {
                RepositionNow();
            }
        }

        public void RepositionNow()
        {
            Rect wa = NativeInterop.GetWorkingAreaInDips(this);
            double w = ActualWidth > 10 ? ActualWidth : (_settings.BarWidthMode == "fixed" ? _settings.BarFixedWidth : 380);
            double h = ActualHeight > 10 ? ActualHeight : _settings.BarHeight;

            if (_settings.DockEdge == "free" && _settings.CustomX >= 0 && _settings.CustomY >= 0)
            {
                Left = Clamp(_settings.CustomX, wa.Left, wa.Right - w);
                Top = Clamp(_settings.CustomY, wa.Top, wa.Bottom - h);
                UpdatePopupPlacement();
                return;
            }

            double marginX = 8;
            double marginY = 2;

            if (_settings.HorizontalAlign == "left")
            {
                Left = wa.Left + marginX;
            }
            else if (_settings.HorizontalAlign == "center")
            {
                Left = wa.Left + (wa.Width - w) / 2.0;
            }
            else
            {
                Left = wa.Right - w - marginX;
            }

            if (_settings.DockEdge == "top")
            {
                Top = wa.Top + marginY;
            }
            else
            {
                Top = wa.Bottom - h - marginY;
            }

            if (_settings.CustomX >= 0 && _settings.DockEdge != "free")
            {
                // Keep user's horizontal slide position when docked top/bottom
                Left = Clamp(_settings.CustomX, wa.Left + 4, wa.Right - w - 4);
            }

            UpdatePopupPlacement();
        }

        private void UpdatePopupPlacement()
        {
            Rect wa = NativeInterop.GetWorkingAreaInDips(this);
            double midY = Top + (ActualHeight / 2.0);
            if (midY < wa.Top + (wa.Height / 2.0))
            {
                _detailPopup.Placement = PlacementMode.Bottom;
                _detailPopup.VerticalOffset = 4;
            }
            else
            {
                _detailPopup.Placement = PlacementMode.Top;
                _detailPopup.VerticalOffset = -4;
            }
        }

        private double Clamp(double val, double min, double max)
        {
            if (max < min) return min;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private void ShowNextWord(bool avoidCurrent)
        {
            string avoid = avoidCurrent && _currentWord != null ? _currentWord.Id : "";
            _currentWord = _scheduler.PickNext(avoid);
            RenderCurrentWord();
        }

        private void RenderCurrentWord()
        {
            _scheduler.State.EnsureToday();
            if (_currentWord == null)
            {
                _tbWord.Text = "当前词库已清空或全部斩词";
                _tbIpa.Visibility = Visibility.Collapsed;
                _tbPos.Visibility = Visibility.Collapsed;
                _tbSep.Visibility = Visibility.Collapsed;
                _tbMeaning.Text = "右键切换词库";
                _statusDot.Fill = _palette.TextMuted;
                UpdateProgressText();
                return;
            }

            WordProgress p = _scheduler.GetProgress(_currentWord.Id);

            // Subtle dot color indicating status/tier
            if (p.UnknownCount > 0 && p.Status == WordStatus.Learning)
            {
                _statusDot.Fill = _palette.WarnColor;
            }
            else if (p.Status == WordStatus.Mastered)
            {
                _statusDot.Fill = _palette.OkColor;
            }
            else if (_currentWord.IsCustom || _currentWord.Level == WordLevel.Custom)
            {
                _statusDot.Fill = ThemePalette.BrushFrom("#A78BFA");
            }
            else
            {
                _statusDot.Fill = _palette.AccentBlue;
            }

            _tbWord.Text = _currentWord.Word;

            if (_settings.ShowPos && !string.IsNullOrEmpty(_currentWord.Pos))
            {
                _tbPos.Text = _currentWord.Pos;
                _tbPos.Visibility = Visibility.Visible;
            }
            else
            {
                _tbPos.Visibility = Visibility.Collapsed;
            }

            if (_settings.ShowIpa && !string.IsNullOrEmpty(_currentWord.Ipa))
            {
                _tbIpa.Text = _currentWord.Ipa;
                _tbIpa.Visibility = Visibility.Visible;
            }
            else
            {
                _tbIpa.Visibility = Visibility.Collapsed;
            }

            _tbSep.Visibility = Visibility.Visible;

            bool hideMeaning = _settings.PeekMode && !_isPointerOverBar && !_isPointerOverPopup;
            if (hideMeaning)
            {
                _tbMeaning.Text = "•••";
                _tbMeaning.Foreground = _palette.TextMuted;
            }
            else
            {
                _tbMeaning.Text = _currentWord.Meaning;
                _tbMeaning.Foreground = _palette.TextSecondary;
            }

            UpdateProgressText();
            UpdatePopupContent(p);
        }

        private void UpdateProgressText()
        {
            if (!_settings.ShowProgress)
            {
                _tbProgress.Visibility = Visibility.Collapsed;
                return;
            }
            if (_toastTimer.IsEnabled)
            {
                _tbProgress.Visibility = Visibility.Collapsed;
                return;
            }
            _tbProgress.Visibility = Visibility.Visible;
            _tbProgress.Text = string.Format("{0}/{1}", _scheduler.State.DailyReviewedCount, _settings.DailyTarget);
        }

        private void UpdatePopupContent(WordProgress p)
        {
            if (_currentWord == null) return;
            _pWord.Text = _currentWord.Word;
            _pSyllable.Text = !string.IsNullOrEmpty(_currentWord.Syllable)
                ? ("[" + _currentWord.Syllable + "]")
                : "";
            _pLevel.Text = _currentWord.IsCustom
                ? "自定义"
                : WordLevel.ToDisplay(_currentWord.Level);
            _pIpa.Text = string.IsNullOrEmpty(_currentWord.Ipa) ? "" : _currentWord.Ipa;
            _pMeaning.Text = (!string.IsNullOrEmpty(_currentWord.Pos) ? (_currentWord.Pos + " ") : "") + _currentWord.Meaning;

            if (!string.IsNullOrEmpty(_currentWord.Example))
            {
                _pExample.Text = _currentWord.Example;
                _pExample.Visibility = Visibility.Visible;
                _pExampleZh.Text = _currentWord.ExampleZh;
                _pExampleZh.Visibility = string.IsNullOrEmpty(_currentWord.ExampleZh) ? Visibility.Collapsed : Visibility.Visible;
            }
            else
            {
                _pExample.Text = "（暂无例句，可在自定义词库中补充）";
                _pExample.Visibility = Visibility.Visible;
                _pExampleZh.Visibility = Visibility.Collapsed;
            }

            _pStats.Text = string.Format("状态：{0} · 已看 {1} 次（✓{2} / ?{3}）· {4}",
                WordStatus.ToDisplay(p.Status),
                p.SeenCount,
                p.KnownCount,
                p.UnknownCount,
                _scheduler.GetNextReviewLabel(p));

            string boss = string.IsNullOrEmpty(_settings.BossKey) ? "未设" : _settings.BossKey;
            _pHint.Text = string.Format("点击单词/例句可朗读 · 右键菜单 · 老板键 {0}", boss);
        }

        private void ShowToast(string text, System.Windows.Media.Brush color)
        {
            _tbToast.Text = text;
            _tbToast.Foreground = color;
            _tbToast.Visibility = Visibility.Visible;
            _tbProgress.Visibility = Visibility.Collapsed;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void DoMarkKnown()
        {
            if (_currentWord == null) return;
            ActionResult res = _scheduler.MarkKnown(_currentWord);
            ShowNextWord(true);
            ShowToast(res.ToastText, _palette.OkColor);
            RefreshManagerIfOpen();
        }

        private void DoMarkUnknown()
        {
            if (_currentWord == null) return;
            ActionResult res = _scheduler.MarkUnknown(_currentWord);
            ShowNextWord(true);
            ShowToast(res.ToastText, _palette.WarnColor);
            RefreshManagerIfOpen();
        }

        private void DoMarkKilled()
        {
            if (_currentWord == null) return;
            ActionResult res = _scheduler.MarkKilled(_currentWord);
            ShowNextWord(true);
            ShowToast(res.ToastText, _palette.KillColor);
            RefreshManagerIfOpen();
        }

        private void DoUndo()
        {
            WordEntry prev = _scheduler.UndoLast();
            if (prev != null)
            {
                _currentWord = prev;
                RenderCurrentWord();
                ShowToast("已撤回", _palette.AccentBlue);
                RefreshManagerIfOpen();
            }
        }

        private void OnWordClick(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging) return;
            e.Handled = true;
            if (_currentWord != null && _settings.SpeakOnClick)
            {
                SpeechHelper.Speak(_currentWord.Word);
            }
        }

        private void OnBarMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            _isPointerOverBar = true;
            _popupHideTimer.Stop();
            if (_settings.PeekMode)
            {
                RenderCurrentWord();
            }
            if (_settings.ShowExamplePopup && _currentWord != null && !_isDragging)
            {
                _popupShowTimer.Stop();
                _popupShowTimer.Start();
            }
        }

        private void OnBarMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            _isPointerOverBar = false;
            _popupShowTimer.Stop();
            if (_settings.PeekMode)
            {
                RenderCurrentWord();
            }
            _popupHideTimer.Start();
        }

        private void OnBarMouseLeftDown(object sender, MouseButtonEventArgs e)
        {
            // Ignore clicks starting on buttons or clickable word/progress
            DependencyObject src = e.OriginalSource as DependencyObject;
            if (IsDescendantOfButton(src)) return;

            _isDragging = false;
            System.Drawing.Point cur = System.Windows.Forms.Cursor.Position;
            _dragStartScreen = new System.Windows.Point(cur.X, cur.Y);
            _dragStartLeft = Left;
            _dragStartTop = Top;
            CaptureMouse();
        }

        private void OnBarMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (!IsMouseCaptured) return;
            System.Drawing.Point cur = System.Windows.Forms.Cursor.Position;
            double dx = cur.X - _dragStartScreen.X;
            double dy = cur.Y - _dragStartScreen.Y;
            if (!_isDragging && (Math.Abs(dx) > 4 || Math.Abs(dy) > 4))
            {
                _isDragging = true;
                _detailPopup.IsOpen = false;
                _popupShowTimer.Stop();
            }

            if (_isDragging)
            {
                double dpiX = 1.0, dpiY = 1.0;
                PresentationSource src = PresentationSource.FromVisual(this);
                if (src != null && src.CompositionTarget != null)
                {
                    dpiX = src.CompositionTarget.TransformToDevice.M11;
                    dpiY = src.CompositionTarget.TransformToDevice.M22;
                }
                Rect wa = NativeInterop.GetWorkingAreaInDips(this);
                Left = Clamp(_dragStartLeft + dx / dpiX, wa.Left + 2, wa.Right - ActualWidth - 2);
                if (_settings.DockEdge == "free")
                {
                    Top = Clamp(_dragStartTop + dy / dpiY, wa.Top + 2, wa.Bottom - ActualHeight - 2);
                }
            }
        }

        private void OnBarMouseLeftUp(object sender, MouseButtonEventArgs e)
        {
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }
            if (_isDragging)
            {
                _isDragging = false;
                _settings.CustomX = Left;
                if (_settings.DockEdge == "free")
                {
                    _settings.CustomY = Top;
                }
                Storage.SaveSettings(_settings);
                UpdatePopupPlacement();
            }
        }

        private bool IsDescendantOfButton(DependencyObject obj)
        {
            while (obj != null)
            {
                if (obj is System.Windows.Controls.Button) return true;
                if (ReferenceEquals(obj, _tbWord) || ReferenceEquals(obj, _tbProgress)) return true;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return false;
        }

        private void OnBarKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Space || e.Key == Key.D1 || e.Key == Key.Right)
            {
                DoMarkKnown();
                e.Handled = true;
            }
            else if (e.Key == Key.D2 || e.Key == Key.Down)
            {
                DoMarkUnknown();
                e.Handled = true;
            }
            else if (e.Key == Key.D3 || e.Key == Key.Delete)
            {
                DoMarkKilled();
                e.Handled = true;
            }
            else if (e.Key == Key.Z || e.Key == Key.Left)
            {
                DoUndo();
                e.Handled = true;
            }
            else if (e.Key == Key.S)
            {
                if (_currentWord != null) SpeechHelper.Speak(_currentWord.Word);
                e.Handled = true;
            }
        }

        public void ToggleVisibility()
        {
            if (IsVisible)
            {
                HideBar();
            }
            else
            {
                ShowBar();
            }
        }

        public void HideBar()
        {
            _detailPopup.IsOpen = false;
            _popupShowTimer.Stop();
            Hide();
        }

        public void ShowBar()
        {
            Show();
            RepositionNow();
            Topmost = true;
            RenderCurrentWord();
        }

        public void OpenManager()
        {
            if (_managerWindow != null && _managerWindow.IsLoaded)
            {
                _managerWindow.RefreshAll();
                _managerWindow.Activate();
                return;
            }

            _managerWindow = new ManagerWindow(
                _scheduler,
                _settings,
                delegate
                {
                    if (_currentWord == null || _scheduler.GetProgress(_currentWord.Id).Status == WordStatus.Killed)
                    {
                        ShowNextWord(false);
                    }
                    else
                    {
                        RenderCurrentWord();
                    }
                },
                delegate(WordEntry w)
                {
                    _currentWord = w;
                    if (!IsVisible) ShowBar();
                    RenderCurrentWord();
                    ShowToast("已切换", _palette.AccentBlue);
                });
            _managerWindow.Closed += delegate { _managerWindow = null; };
            _managerWindow.Show();
        }

        public void OpenSettings()
        {
            if (_settingsWindow != null && _settingsWindow.IsLoaded)
            {
                _settingsWindow.Activate();
                return;
            }

            _settingsWindow = new SettingsWindow(
                _settings,
                _scheduler,
                delegate
                {
                    ApplyThemeAndSettings();
                    if (_currentWord != null)
                    {
                        bool inScope = _settings.ActiveScope == WordLevel.All
                            || (_settings.ActiveScope == WordLevel.Custom && (_currentWord.IsCustom || _currentWord.Level == WordLevel.Custom))
                            || string.Equals(_currentWord.Level, _settings.ActiveScope, StringComparison.OrdinalIgnoreCase);
                        if (!inScope)
                        {
                            ShowNextWord(false);
                        }
                    }
                    else
                    {
                        ShowNextWord(false);
                    }
                },
                delegate
                {
                    ShowNextWord(false);
                    RefreshManagerIfOpen();
                });
            _settingsWindow.Closed += delegate { _settingsWindow = null; };
            _settingsWindow.Show();
        }

        private void RefreshManagerIfOpen()
        {
            if (_managerWindow != null && _managerWindow.IsLoaded)
            {
                _managerWindow.RefreshAll();
            }
        }

        private void OnSystemDisplayChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate { RepositionNow(); }));
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (_settings.Theme == "auto")
            {
                Dispatcher.BeginInvoke(new Action(delegate { ApplyThemeAndSettings(); }));
            }
        }
    }
}
