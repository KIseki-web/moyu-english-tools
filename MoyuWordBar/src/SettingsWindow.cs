using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MoyuWordBar
{
    public class SettingsWindow : Window
    {
        private AppSettings _settings;
        private WordScheduler _scheduler;
        private Action _onChanged;
        private Action _onResetProgress;
        private ThemePalette _palette;
        private bool _loading = true;

        private ComboBox _cbScope;
        private ComboBox _cbDock;
        private ComboBox _cbAlign;
        private ComboBox _cbWidthMode;
        private Slider _slWidth;
        private TextBlock _lblWidthVal;
        private Slider _slHeight;
        private TextBlock _lblHeightVal;
        private Slider _slOpacity;
        private TextBlock _lblOpacityVal;
        private Slider _slFont;
        private TextBlock _lblFontVal;
        private ComboBox _cbTheme;
        private ComboBox _cbBossKey;
        private TextBox _tbDailyTarget;

        private CheckBox _chkIpa;
        private CheckBox _chkPos;
        private CheckBox _chkPeek;
        private CheckBox _chkProgress;
        private CheckBox _chkPopup;
        private CheckBox _chkSpeak;
        private CheckBox _chkHideAltTab;
        private CheckBox _chkAutoStart;

        public SettingsWindow(AppSettings settings, WordScheduler scheduler, Action onChanged, Action onResetProgress)
        {
            _settings = settings;
            _scheduler = scheduler;
            _onChanged = onChanged;
            _onResetProgress = onResetProgress;
            _palette = ThemePalette.Create(settings.Theme);

            Title = "摸鱼背单词 · 外观与设置";
            Width = 460;
            Height = 610;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = _palette.WindowBg;
            Foreground = _palette.TextPrimary;
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            FontSize = 12.5;

            BuildUi();
            LoadValues();
            _loading = false;
        }

        private void BuildUi()
        {
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.Padding = new Thickness(18, 14, 18, 14);

            StackPanel root = new StackPanel();
            sv.Content = root;

            TextBlock title = new TextBlock();
            title.Text = "外观与行为设置";
            title.FontSize = 17;
            title.FontWeight = FontWeights.SemiBold;
            title.Foreground = _palette.TextPrimary;
            root.Children.Add(title);

            TextBlock sub = new TextBlock();
            sub.Text = "修改后立即生效并自动保存";
            sub.FontSize = 11.5;
            sub.Foreground = _palette.TextMuted;
            sub.Margin = new Thickness(0, 2, 0, 12);
            root.Children.Add(sub);

            // Section: 词库与目标
            StackPanel secWord = AddCard(root, "词库与每日目标");
            _cbScope = MakeCombo(new string[,] {
                { WordLevel.L1, "L1 零基础生活词（推荐起点）" },
                { WordLevel.L2, "L2 日常实用场景词" },
                { WordLevel.L3, "L3 高频口语短语" },
                { WordLevel.All, "全部混刷（L1+L2+L3+自定义）" },
                { WordLevel.Custom, "仅自定义导入词库" }
            });
            AddRow(secWord, "当前词库", _cbScope);

            _tbDailyTarget = new TextBox();
            _tbDailyTarget.Width = 76;
            _tbDailyTarget.Padding = new Thickness(6, 3, 6, 3);
            _tbDailyTarget.Background = _palette.InputBg;
            _tbDailyTarget.Foreground = _palette.TextPrimary;
            _tbDailyTarget.BorderBrush = _palette.CardBorder;
            _tbDailyTarget.TextChanged += OnDailyTargetChanged;
            AddRow(secWord, "每日目标词数", _tbDailyTarget);

            // Section: 停靠与尺寸
            StackPanel secPos = AddCard(root, "状态栏位置与尺寸");
            _cbDock = MakeCombo(new string[,] {
                { "bottom", "底部贴合任务栏上方（最隐蔽）" },
                { "top", "顶部贴合屏幕边缘" },
                { "free", "自由拖动（可放屏幕任意位置）" }
            });
            AddRow(secPos, "停靠方式", _cbDock);

            _cbAlign = MakeCombo(new string[,] {
                { "right", "靠右（靠近系统托盘/时间）" },
                { "center", "居中" },
                { "left", "靠左" }
            });
            AddRow(secPos, "水平对齐", _cbAlign);

            _cbWidthMode = MakeCombo(new string[,] {
                { "auto", "自适应单词宽度" },
                { "fixed", "固定宽度" }
            });
            AddRow(secPos, "宽度模式", _cbWidthMode);

            _slWidth = MakeSlider(300, 760, 10, out _lblWidthVal);
            AddRow(secPos, "固定宽度", WrapSlider(_slWidth, _lblWidthVal));

            _slHeight = MakeSlider(26, 40, 1, out _lblHeightVal);
            AddRow(secPos, "栏高 (px)", WrapSlider(_slHeight, _lblHeightVal));

            // Section: 外观
            StackPanel secLook = AddCard(root, "外观与防窥");
            _cbTheme = MakeCombo(new string[,] {
                { "auto", "跟随 Windows 任务栏主题" },
                { "dark", "暗色状态栏" },
                { "light", "浅色状态栏" }
            });
            AddRow(secLook, "主题配色", _cbTheme);

            _slOpacity = MakeSlider(35, 100, 5, out _lblOpacityVal);
            AddRow(secLook, "透明度 (%)", WrapSlider(_slOpacity, _lblOpacityVal));

            _slFont = MakeSlider(11, 16, 0.5, out _lblFontVal);
            AddRow(secLook, "字号 (pt)", WrapSlider(_slFont, _lblFontVal));

            _cbBossKey = MakeCombo(new string[,] {
                { "Ctrl+Alt+Q", "Ctrl + Alt + Q（默认）" },
                { "Ctrl+Alt+W", "Ctrl + Alt + W" },
                { "Ctrl+Alt+E", "Ctrl + Alt + E" },
                { "Alt+Shift+Q", "Alt + Shift + Q" },
                { "Alt+~", "Alt + ~（波浪键）" },
                { "", "关闭老板键" }
            });
            AddRow(secLook, "老板键隐藏", _cbBossKey);

            // Section: 显示开关
            StackPanel secToggle = AddCard(root, "显示与交互开关");
            _chkIpa = AddCheck(secToggle, "显示音标（零基础推荐开启）");
            _chkPos = AddCheck(secToggle, "在状态栏显示词性标签（如 n. / v.）");
            _chkPeek = AddCheck(secToggle, "防窥模式：平时隐藏释义，鼠标悬停时显示");
            _chkProgress = AddCheck(secToggle, "在右侧显示今日进度（如 8/20）");
            _chkPopup = AddCheck(secToggle, "悬停时弹出简易例句与音节拆分卡");
            _chkSpeak = AddCheck(secToggle, "点击单词调用本地离线美式发音");
            _chkHideAltTab = AddCheck(secToggle, "从 Alt+Tab 窗口列表中隐藏（更低存在感）");
            _chkAutoStart = AddCheck(secToggle, "开机自动启动");

            // Bottom buttons
            Grid bottom = new Grid();
            bottom.Margin = new Thickness(0, 6, 0, 4);
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel leftBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnReset = MakeButton("重置学习进度", false);
            btnReset.Foreground = _palette.KillColor;
            btnReset.Margin = new Thickness(0, 0, 8, 0);
            btnReset.Click += OnResetClick;
            leftBtns.Children.Add(btnReset);

            Button btnDefault = MakeButton("恢复默认设置", false);
            btnDefault.Click += OnRestoreDefaultClick;
            leftBtns.Children.Add(btnDefault);
            Grid.SetColumn(leftBtns, 0);
            bottom.Children.Add(leftBtns);

            Button btnDone = MakeButton("完成", true);
            btnDone.Width = 78;
            btnDone.Click += delegate { Close(); };
            Grid.SetColumn(btnDone, 1);
            bottom.Children.Add(btnDone);

            root.Children.Add(bottom);

            Content = sv;
        }

        private StackPanel AddCard(StackPanel parent, string header)
        {
            Border card = new Border();
            card.Background = _palette.CardBg;
            card.BorderBrush = _palette.CardBorder;
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(6);
            card.Padding = new Thickness(12, 10, 12, 10);
            card.Margin = new Thickness(0, 0, 0, 10);

            StackPanel sp = new StackPanel();
            TextBlock h = new TextBlock();
            h.Text = header;
            h.FontSize = 12;
            h.FontWeight = FontWeights.SemiBold;
            h.Foreground = _palette.AccentBlue;
            h.Margin = new Thickness(0, 0, 0, 8);
            sp.Children.Add(h);

            card.Child = sp;
            parent.Children.Add(card);
            return sp;
        }

        private void AddRow(StackPanel card, string labelText, FrameworkElement control)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 0, 0, 7);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl = new TextBlock();
            lbl.Text = labelText;
            lbl.Foreground = _palette.TextSecondary;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            control.HorizontalAlignment = HorizontalAlignment.Stretch;
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            card.Children.Add(g);
        }

        private ComboBox MakeCombo(string[,] items)
        {
            ComboBox cb = new ComboBox();
            cb.Padding = new Thickness(6, 3, 6, 3);
            cb.Background = _palette.CardBg;
            cb.Foreground = Brushes.Black;
            for (int i = 0; i < items.GetLength(0); i++)
            {
                ComboBoxItem item = new ComboBoxItem();
                item.Tag = items[i, 0];
                item.Content = items[i, 1];
                cb.Items.Add(item);
            }
            cb.SelectionChanged += delegate { ApplyChanges(); };
            return cb;
        }

        private Slider MakeSlider(double min, double max, double tick, out TextBlock valueLabel)
        {
            Slider sl = new Slider();
            sl.Minimum = min;
            sl.Maximum = max;
            sl.TickFrequency = tick;
            sl.IsSnapToTickEnabled = true;
            sl.VerticalAlignment = VerticalAlignment.Center;

            TextBlock vl = new TextBlock();
            vl.Width = 42;
            vl.TextAlignment = TextAlignment.Right;
            vl.Foreground = _palette.TextMuted;
            vl.VerticalAlignment = VerticalAlignment.Center;
            valueLabel = vl;

            sl.ValueChanged += delegate
            {
                UpdateSliderLabels();
                ApplyChanges();
            };
            return sl;
        }

        private Grid WrapSlider(Slider sl, TextBlock lbl)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(sl, 0);
            Grid.SetColumn(lbl, 1);
            g.Children.Add(sl);
            g.Children.Add(lbl);
            return g;
        }

        private CheckBox AddCheck(StackPanel card, string text)
        {
            CheckBox chk = new CheckBox();
            chk.Content = text;
            chk.Foreground = _palette.TextSecondary;
            chk.Margin = new Thickness(0, 0, 0, 6);
            chk.Checked += delegate { ApplyChanges(); };
            chk.Unchecked += delegate { ApplyChanges(); };
            card.Children.Add(chk);
            return chk;
        }

        private Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Content = text;
            b.Padding = new Thickness(12, 5, 12, 5);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            if (primary)
            {
                b.Background = _palette.AccentBlue;
                b.Foreground = Brushes.White;
                b.BorderBrush = _palette.AccentBlue;
            }
            else
            {
                b.Background = _palette.CardBg;
                b.Foreground = _palette.TextSecondary;
                b.BorderBrush = _palette.CardBorder;
            }
            return b;
        }

        private void SelectCombo(ComboBox cb, string tagValue)
        {
            string target = tagValue ?? "";
            for (int i = 0; i < cb.Items.Count; i++)
            {
                ComboBoxItem item = cb.Items[i] as ComboBoxItem;
                if (item != null && string.Equals(item.Tag as string, target, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private string GetComboTag(ComboBox cb)
        {
            ComboBoxItem item = cb.SelectedItem as ComboBoxItem;
            return item != null ? (item.Tag as string ?? "") : "";
        }

        private void LoadValues()
        {
            SelectCombo(_cbScope, _settings.ActiveScope);
            SelectCombo(_cbDock, _settings.DockEdge);
            SelectCombo(_cbAlign, _settings.HorizontalAlign);
            SelectCombo(_cbWidthMode, _settings.BarWidthMode);
            _slWidth.Value = _settings.BarFixedWidth;
            _slHeight.Value = _settings.BarHeight;
            _slOpacity.Value = Math.Round(_settings.Opacity * 100.0);
            _slFont.Value = _settings.FontSize;
            SelectCombo(_cbTheme, _settings.Theme);
            SelectCombo(_cbBossKey, _settings.BossKey);
            _tbDailyTarget.Text = _settings.DailyTarget.ToString();

            _chkIpa.IsChecked = _settings.ShowIpa;
            _chkPos.IsChecked = _settings.ShowPos;
            _chkPeek.IsChecked = _settings.PeekMode;
            _chkProgress.IsChecked = _settings.ShowProgress;
            _chkPopup.IsChecked = _settings.ShowExamplePopup;
            _chkSpeak.IsChecked = _settings.SpeakOnClick;
            _chkHideAltTab.IsChecked = _settings.HideFromAltTab;
            _chkAutoStart.IsChecked = _settings.AutoStart;

            UpdateSliderLabels();
            UpdateEnabledStates();
        }

        private void UpdateSliderLabels()
        {
            if (_lblWidthVal != null) _lblWidthVal.Text = ((int)_slWidth.Value).ToString();
            if (_lblHeightVal != null) _lblHeightVal.Text = ((int)_slHeight.Value).ToString();
            if (_lblOpacityVal != null) _lblOpacityVal.Text = ((int)_slOpacity.Value) + "%";
            if (_lblFontVal != null) _lblFontVal.Text = _slFont.Value.ToString("0.0");
        }

        private void UpdateEnabledStates()
        {
            string mode = GetComboTag(_cbWidthMode);
            _slWidth.IsEnabled = (mode == "fixed");
            string dock = GetComboTag(_cbDock);
            _cbAlign.IsEnabled = (dock != "free");
        }

        private void OnDailyTargetChanged(object sender, TextChangedEventArgs e)
        {
            if (_loading) return;
            int val;
            if (int.TryParse(_tbDailyTarget.Text.Trim(), out val) && val >= 5 && val <= 500)
            {
                _settings.DailyTarget = val;
                Storage.SaveSettings(_settings);
                if (_onChanged != null) _onChanged();
            }
        }

        private void ApplyChanges()
        {
            if (_loading) return;

            bool prevAutoStart = _settings.AutoStart;

            _settings.ActiveScope = GetComboTag(_cbScope);
            _settings.DockEdge = GetComboTag(_cbDock);
            _settings.HorizontalAlign = GetComboTag(_cbAlign);
            _settings.BarWidthMode = GetComboTag(_cbWidthMode);
            _settings.BarFixedWidth = _slWidth.Value;
            _settings.BarHeight = _slHeight.Value;
            _settings.Opacity = _slOpacity.Value / 100.0;
            _settings.FontSize = _slFont.Value;
            _settings.Theme = GetComboTag(_cbTheme);
            _settings.BossKey = GetComboTag(_cbBossKey);

            _settings.ShowIpa = _chkIpa.IsChecked == true;
            _settings.ShowPos = _chkPos.IsChecked == true;
            _settings.PeekMode = _chkPeek.IsChecked == true;
            _settings.ShowProgress = _chkProgress.IsChecked == true;
            _settings.ShowExamplePopup = _chkPopup.IsChecked == true;
            _settings.SpeakOnClick = _chkSpeak.IsChecked == true;
            _settings.HideFromAltTab = _chkHideAltTab.IsChecked == true;
            _settings.AutoStart = _chkAutoStart.IsChecked == true;

            if (_settings.AutoStart != prevAutoStart)
            {
                Storage.SetAutoStart(_settings.AutoStart);
            }

            UpdateEnabledStates();
            Storage.SaveSettings(_settings);
            if (_onChanged != null) _onChanged();
        }

        private void OnResetClick(object sender, RoutedEventArgs e)
        {
            MessageBoxResult res = MessageBox.Show(
                this,
                "确定要清空全部学习记录（包括认识/不认识次数、已掌握、已斩词、打卡天数）吗？\n\n词库本身不会被删除。",
                "重置学习进度",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                _scheduler.ResetAllProgress();
                if (_onResetProgress != null) _onResetProgress();
                MessageBox.Show(this, "学习进度已重置。", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnRestoreDefaultClick(object sender, RoutedEventArgs e)
        {
            AppSettings d = new AppSettings();
            _loading = true;
            _settings.DockEdge = d.DockEdge;
            _settings.HorizontalAlign = d.HorizontalAlign;
            _settings.CustomX = d.CustomX;
            _settings.CustomY = d.CustomY;
            _settings.BarWidthMode = d.BarWidthMode;
            _settings.BarFixedWidth = d.BarFixedWidth;
            _settings.BarHeight = d.BarHeight;
            _settings.Opacity = d.Opacity;
            _settings.FontSize = d.FontSize;
            _settings.Theme = d.Theme;
            _settings.ShowIpa = d.ShowIpa;
            _settings.ShowPos = d.ShowPos;
            _settings.PeekMode = d.PeekMode;
            _settings.ShowProgress = d.ShowProgress;
            _settings.ShowExamplePopup = d.ShowExamplePopup;
            _settings.SpeakOnClick = d.SpeakOnClick;
            _settings.HideFromAltTab = d.HideFromAltTab;
            _settings.BossKey = d.BossKey;
            _settings.DailyTarget = d.DailyTarget;
            LoadValues();
            _loading = false;
            ApplyChanges();
        }
    }
}
