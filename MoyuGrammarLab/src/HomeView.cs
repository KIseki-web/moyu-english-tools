using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MoyuGrammarLab
{
    public class HomeView : UserControl
    {
        private List<GrammarLesson> _lessons;
        private StudioData _data;
        private StudioPalette _p;
        private Action<string> _openLesson;
        private Action _openTyping;
        private Action _openMistakes;

        public HomeView(List<GrammarLesson> lessons, StudioData data, StudioPalette palette,
            Action<string> openLesson, Action openTyping, Action openMistakes)
        {
            _lessons = lessons;
            _data = data;
            _p = palette;
            _openLesson = openLesson;
            _openTyping = openTyping;
            _openMistakes = openMistakes;

            BuildUi();
        }

        private void BuildUi()
        {
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

            StackPanel root = new StackPanel();
            root.Margin = new Thickness(28, 14, 28, 16);
            root.MaxWidth = 960;
            root.HorizontalAlignment = HorizontalAlignment.Stretch;

            // Hero header
            Grid hero = new Grid();
            hero.Margin = new Thickness(0, 0, 0, 14);
            hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel heroText = new StackPanel();
            TextBlock hTitle = new TextBlock();
            hTitle.Text = "从零开始，把英语句子真正搭起来";
            hTitle.FontSize = 23;
            hTitle.FontWeight = FontWeights.SemiBold;
            hTitle.Foreground = _p.TextPrimary;
            heroText.Children.Add(hTitle);

            TextBlock hSub = new TextBlock();
            hSub.Text = "12 节零基础核心语法 + 72 道闯关练习 + 联动桌面单词条的打字默写测验";
            hSub.FontSize = 13;
            hSub.Foreground = _p.TextMuted;
            hSub.Margin = new Thickness(0, 5, 0, 0);
            heroText.Children.Add(hSub);
            Grid.SetColumn(heroText, 0);
            hero.Children.Add(heroText);

            StackPanel heroBtns = new StackPanel();
            heroBtns.Orientation = Orientation.Horizontal;
            heroBtns.VerticalAlignment = VerticalAlignment.Center;

            string nextId = FindNextLessonId();
            Button btnContinue = UiHelpers.MakeFlatButton("继续学 " + nextId + " →", _p, true, 16, 8, 13);
            btnContinue.Margin = new Thickness(0, 0, 10, 0);
            btnContinue.Click += delegate { _openLesson(nextId); };
            heroBtns.Children.Add(btnContinue);

            Button btnType = UiHelpers.MakeFlatButton("⌨ 开始打字测验", _p, false, 15, 8, 13);
            btnType.Click += delegate { _openTyping(); };
            heroBtns.Children.Add(btnType);

            Grid.SetColumn(heroBtns, 1);
            hero.Children.Add(heroBtns);
            root.Children.Add(hero);

            // KPI row
            int doneCount = 0;
            for (int i = 0; i < _lessons.Count; i++)
            {
                LessonProgress lp;
                if (_data.Lessons.TryGetValue(_lessons[i].id, out lp) && lp != null && lp.Completed) doneCount++;
            }
            string accStr = _data.TotalWordsTyped > 0
                ? string.Format("{0}%", (int)Math.Round(100.0 * _data.TotalWordsCorrect / _data.TotalWordsTyped))
                : "--";
            int mistakeCount = CountCombinedMistakes();

            System.Windows.Controls.Primitives.UniformGrid kpis = new System.Windows.Controls.Primitives.UniformGrid();
            kpis.Columns = 4;
            kpis.Rows = 1;
            kpis.Margin = new Thickness(0, 0, 0, 16);

            kpis.Children.Add(MakeKpi("语法通关进度", string.Format("{0} / {1}", doneCount, _lessons.Count), "完成闯关即点亮", _p.Accent, new Thickness(0, 0, 10, 0), null));
            kpis.Children.Add(MakeKpi("累计打字测试", _data.TotalWordsTyped + " 词", "最佳连对 " + _data.BestStreak + " 词", _p.Ok, new Thickness(0, 0, 10, 0), _openTyping));
            kpis.Children.Add(MakeKpi("拼写正确率", accStr, "看中默写 / 听音拼写", _p.TextPrimary, new Thickness(0, 0, 10, 0), _openTyping));
            kpis.Children.Add(MakeKpi("待强化错词", mistakeCount + " 词", Storage.HasWordBarConnection ? "已联动桌面单词条" : "来自打字错词本", _p.Warn, new Thickness(0), _openMistakes));
            root.Children.Add(kpis);

            // Roadmap header
            DockPanel rmHdr = new DockPanel { Margin = new Thickness(2, 0, 2, 10) };
            TextBlock rmSub = new TextBlock { Text = "点击任意一课直接开始", FontSize = 12, Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(rmSub, Dock.Right);
            rmHdr.Children.Add(rmSub);
            TextBlock rmTitle = new TextBlock { Text = "学习路线图", FontSize = 15.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, VerticalAlignment = VerticalAlignment.Center };
            rmHdr.Children.Add(rmTitle);
            root.Children.Add(rmHdr);

            // Group lessons by stage preserving order
            List<string> stageOrder = new List<string>();
            Dictionary<string, List<GrammarLesson>> byStage = new Dictionary<string, List<GrammarLesson>>();
            for (int i = 0; i < _lessons.Count; i++)
            {
                GrammarLesson l = _lessons[i];
                if (!byStage.ContainsKey(l.stage))
                {
                    stageOrder.Add(l.stage);
                    byStage[l.stage] = new List<GrammarLesson>();
                }
                byStage[l.stage].Add(l);
            }

            // Unified symmetrical 2x2 Frosted Stage Cards (replaces 12 noisy boxes!)
            System.Windows.Controls.Primitives.UniformGrid stageGrid = new System.Windows.Controls.Primitives.UniformGrid();
            stageGrid.Columns = 2;
            for (int s = 0; s < stageOrder.Count; s++)
            {
                string stName = stageOrder[s];
                bool isRightCol = (s % 2 == 1);
                bool isBottomRow = (s >= stageOrder.Count - 2);
                Thickness m = new Thickness(0, 0, isRightCol ? 0 : 12, isBottomRow ? 0 : 12);
                stageGrid.Children.Add(MakeStageCard(stName, byStage[stName], nextId, m));
            }
            root.Children.Add(stageGrid);

            sv.Content = root;
            Content = sv;
        }

        private string FindNextLessonId()
        {
            for (int i = 0; i < _lessons.Count; i++)
            {
                LessonProgress lp;
                if (!_data.Lessons.TryGetValue(_lessons[i].id, out lp) || lp == null || !lp.Completed)
                {
                    return _lessons[i].id;
                }
            }
            return _lessons.Count > 0 ? _lessons[0].id : "L01";
        }

        private int CountCombinedMistakes()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TypingMistakeItem> kv in _data.TypingMistakes) ids.Add(kv.Key);
            WordBarState wb = Storage.LoadWordBarState();
            foreach (KeyValuePair<string, WordProgress> kv in wb.Progress)
            {
                if (kv.Value != null && kv.Value.UnknownCount > 0 && kv.Value.Status != "killed")
                {
                    ids.Add(kv.Key);
                }
            }
            return ids.Count;
        }

        private Border MakeKpi(string label, string val, string sub, Brush valBrush, Thickness margin, Action onClick)
        {
            Border card = UiHelpers.MakeCard(_p, new Thickness(16, 12, 16, 12), margin);
            StackPanel sp = new StackPanel();
            TextBlock l = new TextBlock { Text = label, FontSize = 12, Foreground = _p.TextMuted };
            TextBlock v = new TextBlock { Text = val, FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = valBrush, Margin = new Thickness(0, 6, 0, 2) };
            TextBlock s = new TextBlock { Text = sub, FontSize = 11, Foreground = _p.TextMuted };
            sp.Children.Add(l);
            sp.Children.Add(v);
            sp.Children.Add(s);
            card.Child = sp;

            if (onClick != null)
            {
                card.Cursor = Cursors.Hand;
                card.MouseEnter += delegate { card.Background = _p.CardAltBg; };
                card.MouseLeave += delegate { card.Background = _p.CardBg; };
                card.MouseLeftButtonUp += delegate { onClick(); };
            }
            return card;
        }

        private Border MakeStageCard(string stageName, List<GrammarLesson> group, string nextLessonId, Thickness margin)
        {
            int done = 0;
            for (int i = 0; i < group.Count; i++)
            {
                LessonProgress lp;
                if (_data.Lessons.TryGetValue(group[i].id, out lp) && lp != null && lp.Completed) done++;
            }

            Border card = UiHelpers.MakeCard(_p, new Thickness(18, 13, 18, 10), margin);
            StackPanel sp = new StackPanel();

            // Stage title + concise progress count
            string stageCode = stageName;
            string stageDesc = "";
            int dotIdx = stageName.IndexOf('·');
            if (dotIdx > 0)
            {
                stageCode = stageName.Substring(0, dotIdx).Trim();
                stageDesc = stageName.Substring(dotIdx + 1).Trim();
            }

            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            TextBlock cntTxt = new TextBlock
            {
                Text = string.Format("{0} / {1}", done, group.Count),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = done == group.Count ? _p.Ok : _p.TextMuted,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(cntTxt, Dock.Right);
            hdr.Children.Add(cntTxt);

            StackPanel hLeft = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border stBadge = UiHelpers.MakeBadge(stageCode, _p.AccentSoft, _p.Accent, 11);
            hLeft.Children.Add(stBadge);
            if (!string.IsNullOrEmpty(stageDesc))
            {
                hLeft.Children.Add(new TextBlock
                {
                    Text = stageDesc,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = _p.TextPrimary,
                    Margin = new Thickness(9, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            hdr.Children.Add(hLeft);
            sp.Children.Add(hdr);

            // Slim stage progress bar
            Grid progBg = new Grid { Height = 3, Margin = new Thickness(0, 0, 0, 8) };
            progBg.Children.Add(new Border { Background = _p.Divider, CornerRadius = new CornerRadius(1.5) });
            if (done > 0 && group.Count > 0)
            {
                Grid pct = new Grid();
                pct.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(done, GridUnitType.Star) });
                pct.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, group.Count - done), GridUnitType.Star) });
                Border fill = new Border { Background = done == group.Count ? _p.Ok : _p.Accent, CornerRadius = new CornerRadius(1.5) };
                Grid.SetColumn(fill, 0);
                pct.Children.Add(fill);
                progBg.Children.Add(pct);
            }
            sp.Children.Add(progBg);

            // Clean hairline-separated lesson rows (zero box-in-box noise)
            for (int i = 0; i < group.Count; i++)
            {
                GrammarLesson l = group[i];
                LessonProgress lp;
                _data.Lessons.TryGetValue(l.id, out lp);
                bool completed = lp != null && lp.Completed;
                bool isNext = !completed && string.Equals(l.id, nextLessonId, StringComparison.OrdinalIgnoreCase);

                Border row = new Border
                {
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(9, 6, 9, 6),
                    Margin = new Thickness(0, 1, 0, 1),
                    Background = isNext ? _p.NavActiveBg : Brushes.Transparent,
                    Cursor = Cursors.Hand
                };

                DockPanel rdp = new DockPanel();
                string rightGlyph = completed ? "✓" : (isNext ? "开始 ›" : "›");
                TextBlock rightTxt = new TextBlock
                {
                    Text = rightGlyph,
                    FontSize = isNext ? 11.5 : (completed ? 12.5 : 15),
                    FontWeight = (completed || isNext) ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = completed ? _p.Ok : (isNext ? _p.Accent : _p.TextMuted),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 2, 0)
                };
                DockPanel.SetDock(rightTxt, Dock.Right);
                rdp.Children.Add(rightTxt);

                TextBlock idTxt = new TextBlock
                {
                    Text = l.id,
                    Width = 34,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = completed ? _p.Ok : (isNext ? _p.Accent : _p.TextMuted),
                    VerticalAlignment = VerticalAlignment.Center
                };
                rdp.Children.Add(idTxt);

                TextBlock titleTxt = new TextBlock
                {
                    Text = l.title,
                    FontSize = 12.5,
                    FontWeight = isNext ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = isNext ? _p.TextPrimary : _p.TextSecondary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                rdp.Children.Add(titleTxt);

                row.Child = rdp;

                Brush restBg = row.Background;
                row.MouseEnter += delegate
                {
                    row.Background = _p.HoverBg;
                    titleTxt.Foreground = _p.TextPrimary;
                };
                row.MouseLeave += delegate
                {
                    row.Background = restBg;
                    titleTxt.Foreground = isNext ? _p.TextPrimary : _p.TextSecondary;
                };
                string lid = l.id;
                row.MouseLeftButtonUp += delegate { _openLesson(lid); };

                sp.Children.Add(row);
                if (i < group.Count - 1 && !isNext)
                {
                    sp.Children.Add(new Border { Height = 1, Background = _p.Divider, Margin = new Thickness(9, 0, 9, 0) });
                }
            }

            card.Child = sp;
            return card;
        }
    }
}
