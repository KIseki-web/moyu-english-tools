using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace MoyuWordBar
{
    public class WordRowView
    {
        public string Id { get; set; }
        public string Level { get; set; }
        public string Word { get; set; }
        public string Ipa { get; set; }
        public string Meaning { get; set; }
        public string StatusText { get; set; }
        public string StatusCode { get; set; }
        public string CountsText { get; set; }
        public string NextReviewText { get; set; }
        public string Example { get; set; }
    }

    public class ManagerWindow : Window
    {
        private WordScheduler _scheduler;
        private AppSettings _settings;
        private Action _onDataChanged;
        private Action<WordEntry> _onJumpToWord;
        private ThemePalette _palette;

        private TextBlock _kpiToday;
        private TextBlock _kpiStreak;
        private TextBlock _kpiMastered;
        private TextBlock _kpiLearning;
        private TextBlock _kpiNew;
        private TextBlock _kpiKilled;

        private ComboBox _cbLevelFilter;
        private ComboBox _cbStatusFilter;
        private TextBox _tbSearch;
        private ListView _listView;
        private TextBlock _lblCount;

        public ManagerWindow(WordScheduler scheduler, AppSettings settings, Action onDataChanged, Action<WordEntry> onJumpToWord)
        {
            _scheduler = scheduler;
            _settings = settings;
            _onDataChanged = onDataChanged;
            _onJumpToWord = onJumpToWord;
            _palette = ThemePalette.Create(settings.Theme);

            Title = "摸鱼背单词 · 词库与学习进度";
            Width = 860;
            Height = 560;
            MinWidth = 720;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = _palette.WindowBg;
            Foreground = _palette.TextPrimary;
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            FontSize = 12;

            BuildUi();
            RefreshAll();
        }

        private void BuildUi()
        {
            Grid root = new Grid();
            root.Margin = new Thickness(14);
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // KPIs
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Filter toolbar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // List
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom actions

            // Row 0: KPI strip
            UniformGridKpi kpiStrip = new UniformGridKpi(6);
            kpiStrip.Margin = new Thickness(0, 0, 0, 10);
            _kpiToday = AddKpi(kpiStrip, "今日进度", _palette.AccentBlue);
            _kpiStreak = AddKpi(kpiStrip, "连续打卡", _palette.WarnColor);
            _kpiMastered = AddKpi(kpiStrip, "已掌握", _palette.OkColor);
            _kpiLearning = AddKpi(kpiStrip, "学习中", _palette.WarnColor);
            _kpiNew = AddKpi(kpiStrip, "待新学", _palette.TextSecondary);
            _kpiKilled = AddKpi(kpiStrip, "已斩词", _palette.KillColor);
            Grid.SetRow(kpiStrip, 0);
            root.Children.Add(kpiStrip);

            // Row 1: Filter & Import/Export toolbar
            Grid bar = new Grid();
            bar.Margin = new Thickness(0, 0, 0, 10);
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel leftFilters = new StackPanel { Orientation = Orientation.Horizontal };

            TextBlock l1 = new TextBlock { Text = "词库：", Foreground = _palette.TextMuted, VerticalAlignment = VerticalAlignment.Center };
            leftFilters.Children.Add(l1);

            _cbLevelFilter = new ComboBox { Width = 148, Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(6, 3, 6, 3), Foreground = Brushes.Black };
            AddComboItem(_cbLevelFilter, WordLevel.All, "全部词条");
            AddComboItem(_cbLevelFilter, WordLevel.L1, "L1 零基础生活词");
            AddComboItem(_cbLevelFilter, WordLevel.L2, "L2 日常实用词");
            AddComboItem(_cbLevelFilter, WordLevel.L3, "L3 高频短语");
            AddComboItem(_cbLevelFilter, WordLevel.Custom, "自定义词库");
            _cbLevelFilter.SelectedIndex = 0;
            _cbLevelFilter.SelectionChanged += delegate { RefreshTable(); };
            leftFilters.Children.Add(_cbLevelFilter);

            TextBlock l2 = new TextBlock { Text = "状态：", Foreground = _palette.TextMuted, VerticalAlignment = VerticalAlignment.Center };
            leftFilters.Children.Add(l2);

            _cbStatusFilter = new ComboBox { Width = 102, Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(6, 3, 6, 3), Foreground = Brushes.Black };
            AddComboItem(_cbStatusFilter, "ALL", "全部状态");
            AddComboItem(_cbStatusFilter, WordStatus.New, "新词");
            AddComboItem(_cbStatusFilter, WordStatus.Learning, "学习中");
            AddComboItem(_cbStatusFilter, WordStatus.Mastered, "已掌握");
            AddComboItem(_cbStatusFilter, WordStatus.Killed, "已斩词");
            _cbStatusFilter.SelectedIndex = 0;
            _cbStatusFilter.SelectionChanged += delegate { RefreshTable(); };
            leftFilters.Children.Add(_cbStatusFilter);

            TextBlock l3 = new TextBlock { Text = "搜索：", Foreground = _palette.TextMuted, VerticalAlignment = VerticalAlignment.Center };
            leftFilters.Children.Add(l3);

            _tbSearch = new TextBox
            {
                Width = 156,
                Padding = new Thickness(6, 3, 6, 3),
                Background = _palette.InputBg,
                Foreground = _palette.TextPrimary,
                BorderBrush = _palette.CardBorder,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _tbSearch.TextChanged += delegate { RefreshTable(); };
            leftFilters.Children.Add(_tbSearch);

            Grid.SetColumn(leftFilters, 0);
            bar.Children.Add(leftFilters);

            StackPanel rightIo = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnImport = MakeButton("导入词库 (.txt/.csv)", false);
            btnImport.Margin = new Thickness(0, 0, 6, 0);
            btnImport.Click += OnImportClick;
            rightIo.Children.Add(btnImport);

            Button btnExport = MakeButton("导出进度 (.csv)", false);
            btnExport.Click += OnExportClick;
            rightIo.Children.Add(btnExport);
            Grid.SetColumn(rightIo, 1);
            bar.Children.Add(rightIo);

            Grid.SetRow(bar, 1);
            root.Children.Add(bar);

            // Row 2: ListView Table
            _listView = new ListView();
            _listView.Background = _palette.CardBg;
            _listView.Foreground = _palette.TextPrimary;
            _listView.BorderBrush = _palette.CardBorder;
            _listView.BorderThickness = new Thickness(1);
            _listView.SelectionMode = SelectionMode.Extended;
            _listView.MouseDoubleClick += OnRowDoubleClick;

            GridView gv = new GridView();
            gv.Columns.Add(MakeCol("级别", "Level", 54));
            gv.Columns.Add(MakeCol("单词 / 短语", "Word", 130));
            gv.Columns.Add(MakeCol("音标", "Ipa", 110));
            gv.Columns.Add(MakeCol("中文释义", "Meaning", 128));
            gv.Columns.Add(MakeCol("状态", "StatusText", 68));
            gv.Columns.Add(MakeCol("看/对/错", "CountsText", 74));
            gv.Columns.Add(MakeCol("下次复习", "NextReviewText", 80));
            gv.Columns.Add(MakeCol("简易例句", "Example", 190));
            _listView.View = gv;

            // Keep item foreground legible against dark/light theme
            Style itemStyle = new Style(typeof(ListViewItem));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty, _palette.TextPrimary));
            itemStyle.Setters.Add(new Setter(Control.BackgroundProperty, _palette.CardBg));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(2, 3, 2, 3)));
            itemStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
            itemStyle.Setters.Add(new Setter(Control.BorderBrushProperty, _palette.Divider));
            Trigger selTrigger = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
            selTrigger.Setters.Add(new Setter(Control.BackgroundProperty, _palette.SelectedBg));
            selTrigger.Setters.Add(new Setter(Control.ForegroundProperty, _palette.TextPrimary));
            itemStyle.Triggers.Add(selTrigger);
            _listView.ItemContainerStyle = itemStyle;

            Grid.SetRow(_listView, 2);
            root.Children.Add(_listView);

            // Row 3: Bottom actions
            Grid bottom = new Grid();
            bottom.Margin = new Thickness(0, 10, 0, 0);
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal };
            Button bSpeak = MakeButton("朗读发音", false);
            bSpeak.Margin = new Thickness(0, 0, 6, 0);
            bSpeak.Click += OnSpeakSelected;
            actions.Children.Add(bSpeak);

            Button bJump = MakeButton("放到状态栏背诵", true);
            bJump.Margin = new Thickness(0, 0, 6, 0);
            bJump.Click += OnJumpSelected;
            actions.Children.Add(bJump);

            Button bMaster = MakeButton("设为已掌握", false);
            bMaster.Margin = new Thickness(0, 0, 6, 0);
            bMaster.Click += delegate { BatchSetStatus(WordStatus.Mastered); };
            actions.Children.Add(bMaster);

            Button bLearn = MakeButton("设为复习中", false);
            bLearn.Margin = new Thickness(0, 0, 6, 0);
            bLearn.Click += delegate { BatchSetStatus(WordStatus.Learning); };
            actions.Children.Add(bLearn);

            Button bRestore = MakeButton("恢复为新词", false);
            bRestore.Margin = new Thickness(0, 0, 6, 0);
            bRestore.Click += delegate { BatchSetStatus(WordStatus.New); };
            actions.Children.Add(bRestore);

            Button bKill = MakeButton("斩词", false);
            bKill.Foreground = _palette.KillColor;
            bKill.Click += delegate { BatchSetStatus(WordStatus.Killed); };
            actions.Children.Add(bKill);

            Grid.SetColumn(actions, 0);
            bottom.Children.Add(actions);

            _lblCount = new TextBlock
            {
                Foreground = _palette.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_lblCount, 1);
            bottom.Children.Add(_lblCount);

            Grid.SetRow(bottom, 3);
            root.Children.Add(bottom);

            Content = root;
        }

        private class UniformGridKpi : System.Windows.Controls.Primitives.UniformGrid
        {
            public UniformGridKpi(int cols)
            {
                Columns = cols;
                Rows = 1;
            }
        }

        private TextBlock AddKpi(Panel parent, string label, Brush valueBrush)
        {
            Border card = new Border();
            card.Background = _palette.CardBg;
            card.BorderBrush = _palette.CardBorder;
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(6);
            card.Padding = new Thickness(10, 8, 10, 8);
            card.Margin = new Thickness(0, 0, 6, 0);

            StackPanel sp = new StackPanel();
            TextBlock lbl = new TextBlock { Text = label, FontSize = 11, Foreground = _palette.TextMuted };
            TextBlock val = new TextBlock { Text = "0", FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = valueBrush, Margin = new Thickness(0, 2, 0, 0) };
            sp.Children.Add(lbl);
            sp.Children.Add(val);
            card.Child = sp;
            parent.Children.Add(card);
            return val;
        }

        private void AddComboItem(ComboBox cb, string tag, string text)
        {
            ComboBoxItem item = new ComboBoxItem { Tag = tag, Content = text };
            cb.Items.Add(item);
        }

        private GridViewColumn MakeCol(string header, string prop, double width)
        {
            GridViewColumn col = new GridViewColumn();
            col.Header = header;
            col.Width = width;
            col.DisplayMemberBinding = new Binding(prop);
            return col;
        }

        private Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Content = text;
            b.Padding = new Thickness(10, 4, 10, 4);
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

        public void RefreshAll()
        {
            AppState st = _scheduler.State;
            st.EnsureToday();
            ScopeStats allStats = _scheduler.GetScopeStats(WordLevel.All);

            _kpiToday.Text = string.Format("{0} / {1}", st.DailyReviewedCount, _settings.DailyTarget);
            _kpiStreak.Text = st.DailyStreakDays + " 天";
            _kpiMastered.Text = allStats.MasteredCount.ToString();
            _kpiLearning.Text = allStats.LearningCount.ToString();
            _kpiNew.Text = allStats.NewCount.ToString();
            _kpiKilled.Text = allStats.KilledCount.ToString();

            RefreshTable();
        }

        private void RefreshTable()
        {
            string lvl = GetTag(_cbLevelFilter);
            string stFilter = GetTag(_cbStatusFilter);
            string q = (_tbSearch.Text ?? "").Trim().ToLowerInvariant();

            List<WordRowView> rows = new List<WordRowView>();
            List<WordEntry> all = _scheduler.AllWords;
            for (int i = 0; i < all.Count; i++)
            {
                WordEntry w = all[i];
                if (lvl == WordLevel.Custom)
                {
                    if (!w.IsCustom && w.Level != WordLevel.Custom) continue;
                }
                else if (lvl != WordLevel.All && !string.Equals(w.Level, lvl, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                WordProgress p = _scheduler.GetProgress(w.Id);
                if (stFilter != "ALL" && p.Status != stFilter) continue;

                if (q.Length > 0)
                {
                    bool hit = w.Word.ToLowerInvariant().IndexOf(q) >= 0
                        || w.Meaning.ToLowerInvariant().IndexOf(q) >= 0
                        || w.Example.ToLowerInvariant().IndexOf(q) >= 0;
                    if (!hit) continue;
                }

                rows.Add(new WordRowView
                {
                    Id = w.Id,
                    Level = w.IsCustom ? "自定义" : w.Level,
                    Word = w.Word,
                    Ipa = w.Ipa,
                    Meaning = w.Meaning,
                    StatusCode = p.Status,
                    StatusText = WordStatus.ToDisplay(p.Status),
                    CountsText = string.Format("{0}/{1}/{2}", p.SeenCount, p.KnownCount, p.UnknownCount),
                    NextReviewText = _scheduler.GetNextReviewLabel(p),
                    Example = w.Example
                });
            }

            _listView.ItemsSource = rows;
            _lblCount.Text = string.Format("共 {0} 条", rows.Count);
        }

        private string GetTag(ComboBox cb)
        {
            ComboBoxItem item = cb.SelectedItem as ComboBoxItem;
            return item != null ? (item.Tag as string ?? "ALL") : "ALL";
        }

        private WordEntry FindWordById(string id)
        {
            List<WordEntry> all = _scheduler.AllWords;
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].Id, id, StringComparison.OrdinalIgnoreCase)) return all[i];
            }
            return null;
        }

        private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
        {
            OnJumpSelected(sender, e);
        }

        private void OnSpeakSelected(object sender, RoutedEventArgs e)
        {
            WordRowView row = _listView.SelectedItem as WordRowView;
            if (row != null)
            {
                SpeechHelper.Speak(row.Word);
            }
        }

        private void OnJumpSelected(object sender, RoutedEventArgs e)
        {
            WordRowView row = _listView.SelectedItem as WordRowView;
            if (row == null) return;
            WordEntry w = FindWordById(row.Id);
            if (w != null && _onJumpToWord != null)
            {
                _onJumpToWord(w);
            }
        }

        private void BatchSetStatus(string newStatus)
        {
            if (_listView.SelectedItems.Count == 0) return;
            foreach (object obj in _listView.SelectedItems)
            {
                WordRowView row = obj as WordRowView;
                if (row != null)
                {
                    _scheduler.SetWordStatusManual(row.Id, newStatus);
                }
            }
            RefreshAll();
            if (_onDataChanged != null) _onDataChanged();
        }

        private void OnImportClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择自定义词库文件";
            dlg.Filter = "文本/表格词库 (*.txt;*.csv;*.tsv)|*.txt;*.csv;*.tsv|所有文件 (*.*)|*.*";
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                int count = Storage.ImportCustomWords(dlg.FileName);
                if (count == 0)
                {
                    MessageBox.Show(this,
                        "未解析到有效词条。\n\n支持的每行格式：\n1) 单词,中文释义\n2) 单词,音标,中文释义\n3) 单词,音标,中文释义,例句,例句中文\n也支持制表符分隔的 8 列 TSV。",
                        "导入提示",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                List<WordEntry> reloaded = Storage.LoadAllWords();
                _scheduler.ReplaceWords(reloaded);
                RefreshAll();
                if (_onDataChanged != null) _onDataChanged();

                MessageBoxResult switchAsk = MessageBox.Show(this,
                    string.Format("成功导入 {0} 个词条！\n\n是否立即切换到「自定义词库」开始背诵？", count),
                    "导入成功",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (switchAsk == MessageBoxResult.Yes)
                {
                    _settings.ActiveScope = WordLevel.Custom;
                    Storage.SaveSettings(_settings);
                    if (_onDataChanged != null) _onDataChanged();
                }
            }
            catch (Exception ex)
            {
                Storage.LogError("ImportCustomWords", ex);
                MessageBox.Show(this, "导入失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnExportClick(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Title = "导出学习记录";
            dlg.Filter = "CSV 表格 (*.csv)|*.csv";
            dlg.FileName = "moyu_words_progress_" + DateTime.Now.ToString("yyyyMMdd") + ".csv";
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                Storage.ExportProgressCsv(dlg.FileName, _scheduler.AllWords, _scheduler.State);
                MessageBox.Show(this, "已导出至：\n" + dlg.FileName, "导出成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Storage.LogError("ExportProgressCsv", ex);
                MessageBox.Show(this, "导出失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
