using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MoyuGrammarLab
{
    public class MistakeView : UserControl
    {
        private List<WordEntry> _allWords;
        private StudioData _data;
        private StudioPalette _p;
        private Action<List<WordEntry>, string> _startTypingMistakes;
        private Action<string> _openLesson;
        private Action _onDataChanged;

        private int _tab = 0; // 0: typing mistakes, 1: grammar mistakes, 2: history
        private StackPanel _content;

        public MistakeView(List<WordEntry> allWords, StudioData data, StudioPalette palette,
            Action<List<WordEntry>, string> startTypingMistakes, Action<string> openLesson, Action onDataChanged)
        {
            _allWords = allWords;
            _data = data;
            _p = palette;
            _startTypingMistakes = startTypingMistakes;
            _openLesson = openLesson;
            _onDataChanged = onDataChanged;

            BuildUi();
        }

        private void BuildUi()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel { Margin = new Thickness(28, 22, 28, 28), MaxWidth = 900 };

            TextBlock title = new TextBlock { Text = "错词本与练习记录", FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary };
            root.Children.Add(title);
            TextBlock sub = new TextBlock { Text = "把拼错的词和做错的语法题集中在一起，随时针对性复习", FontSize = 12.5, Foreground = _p.TextMuted, Margin = new Thickness(0, 4, 0, 14) };
            root.Children.Add(sub);

            StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            Button t0 = UiHelpers.MakeFlatButton(string.Format("拼写错词本 ({0})", _data.TypingMistakes.Count), _p, _tab == 0, 14, 7, 12.5);
            t0.Margin = new Thickness(0, 0, 8, 0);
            t0.Click += delegate { _tab = 0; BuildUi(); };
            tabs.Children.Add(t0);

            Button t1 = UiHelpers.MakeFlatButton(string.Format("语法错题 ({0})", _data.GrammarMistakes.Count), _p, _tab == 1, 14, 7, 12.5);
            t1.Margin = new Thickness(0, 0, 8, 0);
            t1.Click += delegate { _tab = 1; BuildUi(); };
            tabs.Children.Add(t1);

            Button t2 = UiHelpers.MakeFlatButton(string.Format("打字测试历史 ({0})", _data.TypingHistory.Count), _p, _tab == 2, 14, 7, 12.5);
            t2.Click += delegate { _tab = 2; BuildUi(); };
            tabs.Children.Add(t2);
            root.Children.Add(tabs);

            _content = new StackPanel();
            root.Children.Add(_content);

            if (_tab == 0) RenderTypingMistakes();
            else if (_tab == 1) RenderGrammarMistakes();
            else RenderHistory();

            sv.Content = root;
            Content = sv;
            UiHelpers.AnimateIn(_content, 8, 200);
        }

        private WordEntry FindWord(string id)
        {
            for (int i = 0; i < _allWords.Count; i++)
            {
                if (string.Equals(_allWords[i].Id, id, StringComparison.OrdinalIgnoreCase)) return _allWords[i];
            }
            return null;
        }

        private void RenderTypingMistakes()
        {
            if (_data.TypingMistakes.Count == 0)
            {
                _content.Children.Add(MakeEmpty("目前没有拼写错词 🎉  去「打字背词测试」练一轮吧！"));
                return;
            }

            DockPanel bar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button bPractice = UiHelpers.MakeFlatButton("⌨ 专练全部错词", _p, true, 14, 6, 12.5);
            bPractice.Click += delegate
            {
                List<WordEntry> words = new List<WordEntry>();
                foreach (KeyValuePair<string, TypingMistakeItem> kv in _data.TypingMistakes)
                {
                    WordEntry w = FindWord(kv.Key);
                    if (w != null) words.Add(w);
                }
                _startTypingMistakes(words, "错词本专练");
            };
            DockPanel.SetDock(bPractice, Dock.Right);
            bar.Children.Add(bPractice);
            bar.Children.Add(new TextBlock { Text = "已记录 " + _data.TypingMistakes.Count + " 个常拼错单词", Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
            _content.Children.Add(bar);

            List<TypingMistakeItem> sorted = new List<TypingMistakeItem>(_data.TypingMistakes.Values);
            sorted.Sort(delegate(TypingMistakeItem a, TypingMistakeItem b) { return b.WrongCount.CompareTo(a.WrongCount); });

            for (int i = 0; i < sorted.Count; i++)
            {
                TypingMistakeItem item = sorted[i];
                Border row = UiHelpers.MakeCard(_p, new Thickness(14, 10, 14, 10), new Thickness(0, 0, 0, 6));
                DockPanel dp = new DockPanel();

                StackPanel rBtns = new StackPanel { Orientation = Orientation.Horizontal };
                Button bSpk = UiHelpers.MakeFlatButton("🔊", _p, false, 9, 4, 11.5);
                bSpk.Margin = new Thickness(0, 0, 6, 0);
                string wText = item.Word;
                bSpk.Click += delegate { SpeechHelper.Speak(wText); };
                rBtns.Children.Add(bSpk);

                Button bDel = UiHelpers.MakeFlatButton("已掌握移除", _p, false, 10, 4, 11.5);
                string delKey = item.WordId;
                bDel.Click += delegate
                {
                    _data.TypingMistakes.Remove(delKey);
                    Storage.SaveStudioData(_data);
                    if (_onDataChanged != null) _onDataChanged();
                    BuildUi();
                };
                rBtns.Children.Add(bDel);
                DockPanel.SetDock(rBtns, Dock.Right);
                dp.Children.Add(rBtns);

                StackPanel info = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock { Text = item.Word, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Width = 140 });
                info.Children.Add(new TextBlock { Text = item.Meaning, FontSize = 13, Foreground = _p.TextSecondary, Width = 160 });
                info.Children.Add(UiHelpers.MakeBadge("错 " + item.WrongCount + " 次", _p.DangerSoft, _p.Danger, 11));
                info.Children.Add(new TextBlock { Text = "   上次输入：" + item.LastTyped + "  (" + item.LastTime + ")", FontSize = 11.5, Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center });
                dp.Children.Add(info);
                row.Child = dp;
                _content.Children.Add(row);
            }
        }

        private void RenderGrammarMistakes()
        {
            if (_data.GrammarMistakes.Count == 0)
            {
                _content.Children.Add(MakeEmpty("目前没有语法错题 🎉  去闯关练习试试身手吧！"));
                return;
            }

            DockPanel bar = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Button bClear = UiHelpers.MakeFlatButton("清空记录", _p, false, 12, 5, 12);
            bClear.Click += delegate
            {
                _data.GrammarMistakes.Clear();
                Storage.SaveStudioData(_data);
                if (_onDataChanged != null) _onDataChanged();
                BuildUi();
            };
            DockPanel.SetDock(bClear, Dock.Right);
            bar.Children.Add(bClear);
            bar.Children.Add(new TextBlock { Text = "最近 " + _data.GrammarMistakes.Count + " 条语法错题记录", Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 });
            _content.Children.Add(bar);

            for (int i = 0; i < _data.GrammarMistakes.Count; i++)
            {
                GrammarMistake m = _data.GrammarMistakes[i];
                Border card = UiHelpers.MakeCard(_p, new Thickness(16, 12, 16, 12), new Thickness(0, 0, 0, 8));
                StackPanel sp = new StackPanel();
                DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                Button bGo = UiHelpers.MakeFlatButton("回看 " + m.LessonId, _p, false, 10, 3, 11);
                string lid = m.LessonId;
                bGo.Click += delegate { _openLesson(lid); };
                DockPanel.SetDock(bGo, Dock.Right);
                top.Children.Add(bGo);

                StackPanel tags = new StackPanel { Orientation = Orientation.Horizontal };
                tags.Children.Add(UiHelpers.MakeBadge(m.LessonId, _p.AccentSoft, _p.Accent, 10.5));
                tags.Children.Add(new TextBlock { Text = "  " + m.LessonTitle + "  ·  " + m.Time, FontSize = 11.5, Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center });
                top.Children.Add(tags);
                sp.Children.Add(top);

                sp.Children.Add(new TextBlock { Text = m.Prompt, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
                sp.Children.Add(new TextBlock { Text = "✗ 你的选择：" + m.WrongAnswer, FontSize = 12, Foreground = _p.Danger, TextWrapping = TextWrapping.Wrap });
                sp.Children.Add(new TextBlock { Text = "✓ 正确答案：" + m.CorrectAnswer, FontSize = 12.5, Foreground = _p.Ok, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 3) });
                sp.Children.Add(new TextBlock { Text = m.Explain, FontSize = 11.5, Foreground = _p.TextMuted, TextWrapping = TextWrapping.Wrap });
                card.Child = sp;
                _content.Children.Add(card);
            }
        }

        private void RenderHistory()
        {
            if (_data.TypingHistory.Count == 0)
            {
                _content.Children.Add(MakeEmpty("还没有测试历史，完成一轮「打字背词测试」后会自动记录在这里。"));
                return;
            }

            Border tbl = UiHelpers.MakeCard(_p, new Thickness(14, 12, 14, 12), new Thickness(0));
            Grid g = new Grid();
            double[] widths = new double[] { 110, 100, 160, 80, 80, 90, 70 };
            for (int c = 0; c < widths.Length; c++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = c == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(widths[c]) });
            }
            string[] headers = new string[] { "时间", "模式", "词库", "对/总", "正确率", "速度", "用时" };
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Border hBg = new Border { Background = _p.ChipBg, CornerRadius = new CornerRadius(5) };
            Grid.SetRow(hBg, 0);
            Grid.SetColumnSpan(hBg, headers.Length);
            g.Children.Add(hBg);
            for (int c = 0; c < headers.Length; c++)
            {
                TextBlock h = new TextBlock { Text = headers[c], FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Padding = new Thickness(8, 7, 8, 7) };
                Grid.SetRow(h, 0);
                Grid.SetColumn(h, c);
                g.Children.Add(h);
            }

            for (int r = 0; r < _data.TypingHistory.Count; r++)
            {
                TypingRoundRecord rec = _data.TypingHistory[r];
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Border rowBg = new Border { BorderBrush = _p.Divider, BorderThickness = new Thickness(0, 0, 0, 1) };
                Grid.SetRow(rowBg, r + 1);
                Grid.SetColumnSpan(rowBg, headers.Length);
                g.Children.Add(rowBg);

                string[] vals = new string[] { rec.Time, rec.Mode, rec.Scope, rec.Correct + "/" + rec.Total, rec.Accuracy + "%", rec.Wpm + " WPM", rec.Seconds + "s" };
                for (int c = 0; c < vals.Length; c++)
                {
                    Brush fg = _p.TextSecondary;
                    if (c == 4) fg = rec.Accuracy >= 80 ? _p.Ok : _p.Warn;
                    TextBlock cell = new TextBlock { Text = vals[c], FontSize = 12, Foreground = fg, Padding = new Thickness(8, 7, 8, 7) };
                    Grid.SetRow(cell, r + 1);
                    Grid.SetColumn(cell, c);
                    g.Children.Add(cell);
                }
            }
            tbl.Child = g;
            _content.Children.Add(tbl);
        }

        private Border MakeEmpty(string text)
        {
            Border b = UiHelpers.MakeCard(_p, new Thickness(28, 36, 28, 36), new Thickness(0));
            b.Child = new TextBlock { Text = text, FontSize = 13.5, Foreground = _p.TextMuted, HorizontalAlignment = HorizontalAlignment.Center };
            return b;
        }
    }
}
