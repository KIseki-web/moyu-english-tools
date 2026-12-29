using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MoyuGrammarLab
{
    public class GrammarView : UserControl
    {
        private List<GrammarLesson> _lessons;
        private StudioData _data;
        private StudioPalette _p;
        private Action _onDataChanged;

        private GrammarLesson _currentLesson;
        private bool _inQuizMode = false;

        private StackPanel _lessonNavPanel;
        private ContentControl _mainArea;
        private ScrollViewer _mainScroll;

        // Quiz state
        private int _quizIdx = 0;
        private int _quizCorrect = 0;
        private bool _quizAnswered = false;
        private bool _quizFinished = false;
        private string _selectedChoice = "";
        private List<string> _shuffledPool = new List<string>();
        private List<int> _chosenTokenIndices = new List<int>();
        private Random _rng = new Random();

        public GrammarView(List<GrammarLesson> lessons, StudioData data, StudioPalette palette, string initialLessonId, Action onDataChanged)
        {
            _lessons = lessons;
            _data = data;
            _p = palette;
            _onDataChanged = onDataChanged;

            _currentLesson = FindLesson(initialLessonId) ?? (lessons.Count > 0 ? lessons[0] : null);
            BuildShell();
            RefreshNav();
            RenderLesson();
        }

        private GrammarLesson FindLesson(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _lessons.Count; i++)
            {
                if (string.Equals(_lessons[i].id, id, StringComparison.OrdinalIgnoreCase)) return _lessons[i];
            }
            return null;
        }

        public void OpenLesson(string lessonId, bool startQuiz)
        {
            GrammarLesson found = FindLesson(lessonId);
            if (found != null) _currentLesson = found;
            _inQuizMode = startQuiz;
            if (startQuiz) ResetQuiz();
            _data.LastLessonId = _currentLesson != null ? _currentLesson.id : "L01";
            Storage.SaveStudioData(_data);
            RefreshNav();
            RenderLesson();
        }

        private void BuildShell()
        {
            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left lesson list rail (frosted translucent pane)
            Border leftBorder = new Border();
            leftBorder.Background = _p.SidebarBg;
            leftBorder.BorderBrush = _p.Divider;
            leftBorder.BorderThickness = new Thickness(0, 0, 1, 0);

            ScrollViewer navScroll = new ScrollViewer();
            navScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            navScroll.Padding = new Thickness(10, 14, 10, 14);
            _lessonNavPanel = new StackPanel();
            navScroll.Content = _lessonNavPanel;
            leftBorder.Child = navScroll;
            Grid.SetColumn(leftBorder, 0);
            root.Children.Add(leftBorder);

            // Right lesson content area
            _mainScroll = new ScrollViewer();
            _mainScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _mainScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _mainArea = new ContentControl();
            _mainScroll.Content = _mainArea;
            Grid.SetColumn(_mainScroll, 1);
            root.Children.Add(_mainScroll);

            Content = root;
        }

        private void RefreshNav()
        {
            _lessonNavPanel.Children.Clear();
            string lastStage = "";
            for (int i = 0; i < _lessons.Count; i++)
            {
                GrammarLesson l = _lessons[i];
                if (l.stage != lastStage)
                {
                    lastStage = l.stage;
                    TextBlock st = new TextBlock();
                    st.Text = lastStage;
                    st.FontSize = 11;
                    st.FontWeight = FontWeights.SemiBold;
                    st.Foreground = _p.TextMuted;
                    st.Margin = new Thickness(8, i == 0 ? 2 : 12, 6, 5);
                    _lessonNavPanel.Children.Add(st);
                }

                bool active = _currentLesson != null && _currentLesson.id == l.id;
                LessonProgress lp;
                _data.Lessons.TryGetValue(l.id, out lp);
                bool done = lp != null && lp.Completed;

                Border item = new Border();
                item.CornerRadius = new CornerRadius(7);
                item.Padding = new Thickness(8, 7, 8, 7);
                item.Margin = new Thickness(0, 1, 0, 1);
                item.Cursor = Cursors.Hand;
                item.Background = active ? _p.NavActiveBg : Brushes.Transparent;

                DockPanel dp = new DockPanel();
                if (done)
                {
                    TextBlock chk = new TextBlock { Text = "✓", Foreground = _p.Ok, FontWeight = FontWeights.Bold, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
                    DockPanel.SetDock(chk, Dock.Right);
                    dp.Children.Add(chk);
                }

                TextBlock idTxt = new TextBlock { Text = l.id, Foreground = active ? _p.Accent : _p.TextMuted, FontWeight = FontWeights.SemiBold, FontSize = 11, Width = 28, VerticalAlignment = VerticalAlignment.Center };
                dp.Children.Add(idTxt);

                TextBlock tTxt = new TextBlock
                {
                    Text = ShortTitle(l.title),
                    Foreground = active ? _p.TextPrimary : _p.TextSecondary,
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                };
                dp.Children.Add(tTxt);

                item.Child = dp;
                string lid = l.id;
                item.MouseEnter += delegate { if (!active) item.Background = _p.HoverBg; };
                item.MouseLeave += delegate { if (!active) item.Background = Brushes.Transparent; };
                item.MouseLeftButtonUp += delegate { OpenLesson(lid, false); };
                _lessonNavPanel.Children.Add(item);
            }
        }

        private string ShortTitle(string title)
        {
            int idx = title.IndexOf('：');
            return idx > 0 ? title.Substring(0, idx) : title;
        }

        private void RenderLesson()
        {
            if (_currentLesson == null) return;
            _mainScroll.ScrollToTop();

            StackPanel wrap = new StackPanel();
            wrap.Margin = new Thickness(28, 20, 28, 28);
            wrap.MaxWidth = 860;
            wrap.HorizontalAlignment = HorizontalAlignment.Stretch;

            // Header
            StackPanel hdr = new StackPanel();
            hdr.Margin = new Thickness(0, 0, 0, 14);
            StackPanel topRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            topRow.Children.Add(UiHelpers.MakeBadge(_currentLesson.id, _p.AccentSoft, _p.Accent, 11));
            TextBlock stTxt = new TextBlock { Text = _currentLesson.stage, Foreground = _p.TextMuted, FontSize = 12, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            topRow.Children.Add(stTxt);
            hdr.Children.Add(topRow);

            TextBlock title = new TextBlock { Text = _currentLesson.title, FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap };
            hdr.Children.Add(title);

            TextBlock sub = new TextBlock { Text = _currentLesson.subtitle, FontSize = 13, Foreground = _p.TextMuted, Margin = new Thickness(0, 4, 0, 12) };
            hdr.Children.Add(sub);

            // Tabs
            StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal };
            Button tabLearn = UiHelpers.MakeFlatButton("📖 精讲与例句", _p, !_inQuizMode, 16, 7, 12.5);
            tabLearn.Margin = new Thickness(0, 0, 8, 0);
            tabLearn.Click += delegate
            {
                _inQuizMode = false;
                RenderLesson();
            };
            tabs.Children.Add(tabLearn);

            int qCount = _currentLesson.exercises != null ? _currentLesson.exercises.Count : 0;
            Button tabQuiz = UiHelpers.MakeFlatButton(string.Format("✏️ 闯关练习（{0}题）", qCount), _p, _inQuizMode, 16, 7, 12.5);
            tabQuiz.Click += delegate
            {
                _inQuizMode = true;
                ResetQuiz();
                RenderLesson();
            };
            tabs.Children.Add(tabQuiz);
            hdr.Children.Add(tabs);
            wrap.Children.Add(hdr);

            if (_inQuizMode)
            {
                BuildQuizContent(wrap);
            }
            else
            {
                BuildLectureContent(wrap);
            }

            _mainArea.Content = wrap;
            UiHelpers.AnimateIn(_mainArea, 10, 220);
        }

        private void BuildLectureContent(StackPanel wrap)
        {
            GrammarLesson l = _currentLesson;

            // Formula Card
            Border formulaCard = new Border();
            formulaCard.Background = _p.AccentSoft;
            formulaCard.BorderBrush = _p.CardBorderSpecular;
            formulaCard.BorderThickness = new Thickness(1);
            formulaCard.CornerRadius = new CornerRadius(12);
            formulaCard.Padding = new Thickness(18, 13, 18, 13);
            formulaCard.Margin = new Thickness(0, 0, 0, 14);
            formulaCard.Effect = UiHelpers.MakeAccentGlow(_p, 16, _p.IsDark ? 0.22 : 0.12);
            StackPanel fsp = new StackPanel();
            fsp.Children.Add(new TextBlock { Text = "核心公式", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = _p.Accent });
            fsp.Children.Add(new TextBlock { Text = l.formula, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
            fsp.Children.Add(new TextBlock { Text = "💡 " + l.mnemonic, FontSize = 12.5, Foreground = _p.TextSecondary, TextWrapping = TextWrapping.Wrap });
            formulaCard.Child = fsp;
            wrap.Children.Add(formulaCard);

            // Rules Card
            Border rulesCard = UiHelpers.MakeCard(_p, new Thickness(16, 14, 16, 10), new Thickness(0, 0, 0, 14));
            StackPanel rsp = new StackPanel();
            rsp.Children.Add(new TextBlock { Text = "人话拆解", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Margin = new Thickness(0, 0, 0, 8) });
            if (l.rules != null)
            {
                for (int i = 0; i < l.rules.Count; i++)
                {
                    DockPanel row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                    Border num = new Border
                    {
                        Width = 20, Height = 20, CornerRadius = new CornerRadius(10),
                        Background = _p.ChipBg, Margin = new Thickness(0, 1, 9, 0), VerticalAlignment = VerticalAlignment.Top
                    };
                    num.Child = new TextBlock { Text = (i + 1).ToString(), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = _p.Accent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                    row.Children.Add(num);
                    row.Children.Add(new TextBlock { Text = l.rules[i], FontSize = 13, Foreground = _p.TextSecondary, TextWrapping = TextWrapping.Wrap, LineHeight = 20 });
                    rsp.Children.Add(row);
                }
            }
            rulesCard.Child = rsp;
            wrap.Children.Add(rulesCard);

            // Reference Table
            if (l.tableHeaders != null && l.tableRows != null && l.tableRows.Count > 0)
            {
                Border tblCard = UiHelpers.MakeCard(_p, new Thickness(16, 14, 16, 14), new Thickness(0, 0, 0, 14));
                StackPanel tsp = new StackPanel();
                tsp.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(l.tableTitle) ? "速查对照" : l.tableTitle, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Margin = new Thickness(0, 0, 0, 10) });

                Grid grid = new Grid();
                int cols = l.tableHeaders.Count;
                for (int c = 0; c < cols; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                // Header row
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Border hBg = new Border { Background = _p.ChipBg, CornerRadius = new CornerRadius(5, 5, 0, 0) };
                Grid.SetRow(hBg, 0);
                Grid.SetColumnSpan(hBg, cols);
                grid.Children.Add(hBg);
                for (int c = 0; c < cols; c++)
                {
                    TextBlock ht = new TextBlock { Text = l.tableHeaders[c], FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Padding = new Thickness(10, 7, 10, 7) };
                    Grid.SetRow(ht, 0);
                    Grid.SetColumn(ht, c);
                    grid.Children.Add(ht);
                }

                for (int r = 0; r < l.tableRows.Count; r++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    Border rBg = new Border { Background = (r % 2 == 1) ? _p.CardAltBg : Brushes.Transparent, BorderBrush = _p.Divider, BorderThickness = new Thickness(0, 0, 0, 1) };
                    Grid.SetRow(rBg, r + 1);
                    Grid.SetColumnSpan(rBg, cols);
                    grid.Children.Add(rBg);

                    List<string> rowVals = l.tableRows[r];
                    for (int c = 0; c < cols && c < rowVals.Count; c++)
                    {
                        TextBlock ct = new TextBlock { Text = rowVals[c], FontSize = 12, Foreground = c == 0 ? _p.TextPrimary : _p.TextSecondary, Padding = new Thickness(10, 7, 10, 7), TextWrapping = TextWrapping.Wrap };
                        Grid.SetRow(ct, r + 1);
                        Grid.SetColumn(ct, c);
                        grid.Children.Add(ct);
                    }
                }
                tsp.Children.Add(grid);
                tblCard.Child = tsp;
                wrap.Children.Add(tblCard);
            }

            // Examples (click to pronounce!)
            if (l.examples != null && l.examples.Count > 0)
            {
                Border exCard = UiHelpers.MakeCard(_p, new Thickness(16, 14, 16, 12), new Thickness(0, 0, 0, 14));
                StackPanel esp = new StackPanel();
                esp.Children.Add(new TextBlock { Text = "实用例句（点击任意句子可离线朗读）", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Margin = new Thickness(0, 0, 0, 10) });
                for (int i = 0; i < l.examples.Count; i++)
                {
                    GrammarExample ex = l.examples[i];
                    Border item = new Border();
                    item.Background = _p.CardAltBg;
                    item.BorderBrush = _p.Divider;
                    item.BorderThickness = new Thickness(1);
                    item.CornerRadius = new CornerRadius(7);
                    item.Padding = new Thickness(12, 9, 12, 9);
                    item.Margin = new Thickness(0, 0, 0, 6);
                    item.Cursor = Cursors.Hand;

                    DockPanel dp = new DockPanel();
                    if (!string.IsNullOrEmpty(ex.focus))
                    {
                        Border tag = UiHelpers.MakeBadge(ex.focus, _p.AccentSoft, _p.Accent, 10.5);
                        tag.Margin = new Thickness(8, 0, 0, 0);
                        DockPanel.SetDock(tag, Dock.Right);
                        dp.Children.Add(tag);
                    }

                    StackPanel txt = new StackPanel();
                    txt.Children.Add(new TextBlock { Text = "🔊  " + ex.en, FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap });
                    txt.Children.Add(new TextBlock { Text = "      " + ex.zh, FontSize = 12, Foreground = _p.TextMuted, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap });
                    dp.Children.Add(txt);
                    item.Child = dp;

                    string sentence = ex.en;
                    item.MouseEnter += delegate { item.BorderBrush = _p.Accent; };
                    item.MouseLeave += delegate { item.BorderBrush = _p.Divider; };
                    item.MouseLeftButtonUp += delegate { SpeechHelper.Speak(sentence); };
                    esp.Children.Add(item);
                }
                exCard.Child = esp;
                wrap.Children.Add(exCard);
            }

            // Pitfalls
            if (l.pitfalls != null && l.pitfalls.Count > 0)
            {
                Border pfCard = UiHelpers.MakeCard(_p, new Thickness(16, 14, 16, 10), new Thickness(0, 0, 0, 16));
                StackPanel psp = new StackPanel();
                psp.Children.Add(new TextBlock { Text = "常见踩坑（避开中式英语）", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, Margin = new Thickness(0, 0, 0, 10) });
                for (int i = 0; i < l.pitfalls.Count; i++)
                {
                    GrammarPitfall pf = l.pitfalls[i];
                    Border row = new Border { Background = _p.CardAltBg, CornerRadius = new CornerRadius(7), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 7) };
                    StackPanel rowSp = new StackPanel();
                    rowSp.Children.Add(new TextBlock { Text = "✗  " + pf.wrong, Foreground = _p.Danger, FontSize = 13, TextWrapping = TextWrapping.Wrap });
                    rowSp.Children.Add(new TextBlock { Text = "✓  " + pf.right, Foreground = _p.Ok, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 3), TextWrapping = TextWrapping.Wrap });
                    rowSp.Children.Add(new TextBlock { Text = pf.note, Foreground = _p.TextMuted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
                    row.Child = rowSp;
                    psp.Children.Add(row);
                }
                pfCard.Child = psp;
                wrap.Children.Add(pfCard);
            }

            // Footer CTA
            DockPanel footer = new DockPanel();
            Button btnGoQuiz = UiHelpers.MakeFlatButton("理解啦，去闯关练习 →", _p, true, 18, 9, 13.5);
            btnGoQuiz.Click += delegate
            {
                _inQuizMode = true;
                ResetQuiz();
                RenderLesson();
            };
            DockPanel.SetDock(btnGoQuiz, Dock.Right);
            footer.Children.Add(btnGoQuiz);

            Button btnPrev = MakeSiblingNavButton(-1);
            if (btnPrev != null) footer.Children.Add(btnPrev);
            wrap.Children.Add(footer);
        }

        private Button MakeSiblingNavButton(int offset)
        {
            int idx = _lessons.IndexOf(_currentLesson);
            int target = idx + offset;
            if (idx < 0 || target < 0 || target >= _lessons.Count) return null;
            GrammarLesson t = _lessons[target];
            string label = offset < 0 ? ("← 上一课 " + t.id) : ("进入下一课 " + t.id + " →");
            Button b = UiHelpers.MakeFlatButton(label, _p, offset > 0, 16, 9, 13);
            b.Click += delegate { OpenLesson(t.id, false); };
            return b;
        }

        private void ResetQuiz()
        {
            _quizIdx = 0;
            _quizCorrect = 0;
            _quizAnswered = false;
            _quizFinished = false;
            _selectedChoice = "";
            PrepareCurrentOrderTokens();
        }

        private void PrepareCurrentOrderTokens()
        {
            _chosenTokenIndices.Clear();
            _shuffledPool.Clear();
            if (_currentLesson == null || _currentLesson.exercises == null) return;
            if (_quizIdx < 0 || _quizIdx >= _currentLesson.exercises.Count) return;
            GrammarExercise ex = _currentLesson.exercises[_quizIdx];
            if (ex.type == "order" && ex.tokens != null)
            {
                for (int i = 0; i < ex.tokens.Count; i++) _shuffledPool.Add(ex.tokens[i]);
                for (int i = _shuffledPool.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    string tmp = _shuffledPool[i];
                    _shuffledPool[i] = _shuffledPool[j];
                    _shuffledPool[j] = tmp;
                }
            }
        }

        private void BuildQuizContent(StackPanel wrap)
        {
            List<GrammarExercise> list = _currentLesson.exercises;
            if (list == null || list.Count == 0) return;

            if (_quizFinished)
            {
                bool passed = _quizCorrect >= Math.Max(4, list.Count - 1);
                Border doneCard = UiHelpers.MakeCard(_p, new Thickness(28, 26, 28, 26), new Thickness(0, 8, 0, 12));
                StackPanel dsp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

                TextBlock emoji = new TextBlock { Text = passed ? "🎉 本课闯关成功！" : "💪 差一点点就通关啦", FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = passed ? _p.Ok : _p.Warn, HorizontalAlignment = HorizontalAlignment.Center };
                dsp.Children.Add(emoji);

                TextBlock score = new TextBlock { Text = string.Format("得分：{0} / {1}", _quizCorrect, list.Count), FontSize = 28, FontWeight = FontWeights.Bold, Foreground = _p.TextPrimary, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 6) };
                dsp.Children.Add(score);

                TextBlock tip = new TextBlock
                {
                    Text = passed ? "语法骨架已稳稳掌握，答错的题目也已收入「错词与记录」。" : "再重做一遍看看解析，答对 5 题以上即可点亮本课通关标记。",
                    FontSize = 13, Foreground = _p.TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 18)
                };
                dsp.Children.Add(tip);

                StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                Button bRetry = UiHelpers.MakeFlatButton("再练一遍", _p, false, 16, 8, 13);
                bRetry.Margin = new Thickness(0, 0, 10, 0);
                bRetry.Click += delegate { ResetQuiz(); RenderLesson(); };
                btns.Children.Add(bRetry);

                Button bLecture = UiHelpers.MakeFlatButton("回看讲解", _p, false, 16, 8, 13);
                bLecture.Margin = new Thickness(0, 0, 10, 0);
                bLecture.Click += delegate { _inQuizMode = false; RenderLesson(); };
                btns.Children.Add(bLecture);

                Button bNext = MakeSiblingNavButton(1);
                if (bNext != null) btns.Children.Add(bNext);
                dsp.Children.Add(btns);

                doneCard.Child = dsp;
                wrap.Children.Add(doneCard);
                return;
            }

            GrammarExercise ex = list[_quizIdx];

            // Progress strip
            DockPanel pRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            TextBlock cTxt = new TextBlock { Text = string.Format("已答对 {0} 题", _quizCorrect), Foreground = _p.Ok, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(cTxt, Dock.Right);
            pRow.Children.Add(cTxt);
            TextBlock pTxt = new TextBlock { Text = string.Format("第 {0} / {1} 题  ·  {2}", _quizIdx + 1, list.Count, ex.type == "order" ? "句子拼图" : "单项选择"), Foreground = _p.TextMuted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
            pRow.Children.Add(pTxt);
            wrap.Children.Add(pRow);

            // Progress bar
            Border pBg = new Border { Height = 6, Background = _p.ChipBg, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 0, 16) };
            Border pFill = new Border { Height = 6, Background = _p.Accent, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = Math.Max(18, 700.0 * (_quizIdx + (_quizAnswered ? 1 : 0)) / list.Count) };
            pBg.Child = pFill;
            wrap.Children.Add(pBg);

            Border card = UiHelpers.MakeCard(_p, new Thickness(22, 20, 22, 20), new Thickness(0, 0, 0, 14));
            StackPanel qsp = new StackPanel();

            TextBlock prompt = new TextBlock { Text = ex.prompt, FontSize = 16.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) };
            qsp.Children.Add(prompt);

            bool isRight = false;
            string userDisplay = "";

            if (ex.type == "choice")
            {
                string[] letters = new string[] { "A", "B", "C", "D" };
                for (int i = 0; i < ex.options.Count; i++)
                {
                    string opt = ex.options[i];
                    bool isAnswer = opt == ex.answer;
                    bool isPicked = opt == _selectedChoice;

                    Brush bg = _p.CardAltBg;
                    Brush bd = _p.CardBorder;
                    Brush fg = _p.TextPrimary;
                    if (_quizAnswered)
                    {
                        if (isAnswer) { bg = _p.OkSoft; bd = _p.Ok; fg = _p.Ok; }
                        else if (isPicked) { bg = _p.DangerSoft; bd = _p.Danger; fg = _p.Danger; }
                    }

                    Border ob = new Border { Background = bg, BorderBrush = bd, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 11, 14, 11), Margin = new Thickness(0, 0, 0, 8), Cursor = _quizAnswered ? Cursors.Arrow : Cursors.Hand };
                    StackPanel osp = new StackPanel { Orientation = Orientation.Horizontal };
                    osp.Children.Add(new TextBlock { Text = (i < letters.Length ? letters[i] : "•") + ".", Width = 26, FontWeight = FontWeights.SemiBold, Foreground = _quizAnswered ? fg : _p.Accent, FontSize = 13.5 });
                    osp.Children.Add(new TextBlock { Text = opt, Foreground = fg, FontSize = 14, TextWrapping = TextWrapping.Wrap });
                    ob.Child = osp;

                    if (!_quizAnswered)
                    {
                        string chosenOpt = opt;
                        ob.MouseEnter += delegate { ob.BorderBrush = _p.Accent; };
                        ob.MouseLeave += delegate { ob.BorderBrush = _p.CardBorder; };
                        ob.MouseLeftButtonUp += delegate
                        {
                            _selectedChoice = chosenOpt;
                            _quizAnswered = true;
                            bool ok = chosenOpt == ex.answer;
                            if (ok) _quizCorrect++;
                            else RecordGrammarMistake(ex, chosenOpt);
                            RenderLesson();
                        };
                    }
                    qsp.Children.Add(ob);
                }
                isRight = _selectedChoice == ex.answer;
                userDisplay = _selectedChoice;
            }
            else
            {
                // Sentence Builder (order)
                qsp.Children.Add(new TextBlock { Text = "已拼句子（点击已选词块可撤回）：", FontSize = 12, Foreground = _p.TextMuted, Margin = new Thickness(0, 0, 0, 6) });
                Border ansBox = new Border { Background = _p.InputBg, BorderBrush = _p.CardBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 10, 10, 6), MinHeight = 52, Margin = new Thickness(0, 0, 0, 12) };
                WrapPanel chosenWrap = new WrapPanel();
                if (_chosenTokenIndices.Count == 0)
                {
                    chosenWrap.Children.Add(new TextBlock { Text = "点击下方词块按顺序拼出句子…", Foreground = _p.TextMuted, FontSize = 12.5, Margin = new Thickness(4, 5, 0, 0) });
                }
                else
                {
                    for (int k = 0; k < _chosenTokenIndices.Count; k++)
                    {
                        int poolIdx = _chosenTokenIndices[k];
                        int removePos = k;
                        Border chip = MakeWordChip(_shuffledPool[poolIdx], true);
                        if (!_quizAnswered)
                        {
                            chip.MouseLeftButtonUp += delegate
                            {
                                _chosenTokenIndices.RemoveAt(removePos);
                                RenderLesson();
                            };
                        }
                        chosenWrap.Children.Add(chip);
                    }
                }
                ansBox.Child = chosenWrap;
                qsp.Children.Add(ansBox);

                qsp.Children.Add(new TextBlock { Text = "备选词块：", FontSize = 12, Foreground = _p.TextMuted, Margin = new Thickness(0, 0, 0, 6) });
                WrapPanel poolWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
                for (int i = 0; i < _shuffledPool.Count; i++)
                {
                    if (_chosenTokenIndices.Contains(i)) continue;
                    int pIdx = i;
                    Border chip = MakeWordChip(_shuffledPool[i], false);
                    if (!_quizAnswered)
                    {
                        chip.MouseLeftButtonUp += delegate
                        {
                            _chosenTokenIndices.Add(pIdx);
                            RenderLesson();
                        };
                    }
                    poolWrap.Children.Add(chip);
                }
                qsp.Children.Add(poolWrap);

                string built = BuildSentenceFromChosen();
                isRight = NormalizeSentence(built) == NormalizeSentence(ex.answer);
                userDisplay = built;

                if (!_quizAnswered)
                {
                    StackPanel actRow = new StackPanel { Orientation = Orientation.Horizontal };
                    Button bClear = UiHelpers.MakeFlatButton("清空重排", _p, false, 14, 7, 12.5);
                    bClear.Margin = new Thickness(0, 0, 8, 0);
                    bClear.Click += delegate { _chosenTokenIndices.Clear(); RenderLesson(); };
                    actRow.Children.Add(bClear);

                    Button bSubmit = UiHelpers.MakeFlatButton("提交答案", _p, true, 16, 7, 12.5);
                    bSubmit.IsEnabled = _chosenTokenIndices.Count == _shuffledPool.Count;
                    bSubmit.Click += delegate
                    {
                        _quizAnswered = true;
                        string attempt = BuildSentenceFromChosen();
                        bool ok = NormalizeSentence(attempt) == NormalizeSentence(ex.answer);
                        if (ok) _quizCorrect++;
                        else RecordGrammarMistake(ex, attempt);
                        RenderLesson();
                    };
                    actRow.Children.Add(bSubmit);
                    qsp.Children.Add(actRow);
                }
            }

            if (_quizAnswered)
            {
                Border fb = new Border
                {
                    Background = isRight ? _p.OkSoft : _p.DangerSoft,
                    BorderBrush = isRight ? _p.Ok : _p.Danger,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(14, 11, 14, 11),
                    Margin = new Thickness(0, 12, 0, 0)
                };
                StackPanel fsp = new StackPanel();
                fsp.Children.Add(new TextBlock
                {
                    Text = isRight ? "✓ 回答正确！" : ("✗ 再看看：正确答案是  " + ex.answer),
                    Foreground = isRight ? _p.Ok : _p.Danger,
                    FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap
                });
                fsp.Children.Add(new TextBlock { Text = ex.explain, Foreground = _p.TextSecondary, FontSize = 12.5, Margin = new Thickness(0, 4, 0, 8), TextWrapping = TextWrapping.Wrap });

                StackPanel fBtns = new StackPanel { Orientation = Orientation.Horizontal };
                string readText = ex.type == "order" ? ex.answer : (ex.prompt.Contains("____") ? ex.prompt.Replace("____", ex.answer) : ex.answer);
                Button bSpeak = UiHelpers.MakeFlatButton("🔊 朗读", _p, false, 12, 5, 12);
                bSpeak.Margin = new Thickness(0, 0, 8, 0);
                bSpeak.Click += delegate { SpeechHelper.Speak(readText); };
                fBtns.Children.Add(bSpeak);

                bool isLast = _quizIdx >= list.Count - 1;
                Button bNext = UiHelpers.MakeFlatButton(isLast ? "查看本课成绩 →" : "下一题 →", _p, true, 16, 5, 12.5);
                bNext.Click += delegate
                {
                    if (isLast)
                    {
                        FinishQuiz(list.Count);
                    }
                    else
                    {
                        _quizIdx++;
                        _quizAnswered = false;
                        _selectedChoice = "";
                        PrepareCurrentOrderTokens();
                    }
                    RenderLesson();
                };
                fBtns.Children.Add(bNext);
                fsp.Children.Add(fBtns);
                fb.Child = fsp;
                qsp.Children.Add(fb);
            }

            card.Child = qsp;
            wrap.Children.Add(card);
        }

        private Border MakeWordChip(string text, bool chosen)
        {
            Border chip = new Border();
            chip.Background = chosen ? _p.AccentSoft : _p.ChipBg;
            chip.BorderBrush = chosen ? _p.Accent : _p.ChipBorder;
            chip.BorderThickness = new Thickness(1);
            chip.CornerRadius = new CornerRadius(6);
            chip.Padding = new Thickness(12, 6, 12, 6);
            chip.Margin = new Thickness(0, 0, 8, 8);
            chip.Cursor = Cursors.Hand;
            chip.Child = new TextBlock { Text = text, Foreground = chosen ? _p.Accent : _p.TextPrimary, FontSize = 13.5, FontWeight = FontWeights.SemiBold };
            return chip;
        }

        private string BuildSentenceFromChosen()
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < _chosenTokenIndices.Count; i++) parts.Add(_shuffledPool[_chosenTokenIndices[i]]);
            return string.Join(" ", parts.ToArray());
        }

        private string NormalizeSentence(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string t = s.Trim().ToLowerInvariant();
            while (t.EndsWith(".") || t.EndsWith("?") || t.EndsWith("!") || t.EndsWith(","))
            {
                t = t.Substring(0, t.Length - 1).Trim();
            }
            while (t.IndexOf("  ") >= 0) t = t.Replace("  ", " ");
            return t;
        }

        private void RecordGrammarMistake(GrammarExercise ex, string wrong)
        {
            GrammarMistake m = new GrammarMistake
            {
                LessonId = _currentLesson.id,
                LessonTitle = _currentLesson.title,
                Prompt = ex.prompt,
                WrongAnswer = wrong,
                CorrectAnswer = ex.answer,
                Explain = ex.explain,
                Time = DateTime.Now.ToString("MM-dd HH:mm")
            };
            _data.GrammarMistakes.Insert(0, m);
            if (_data.GrammarMistakes.Count > 100) _data.GrammarMistakes.RemoveRange(100, _data.GrammarMistakes.Count - 100);
            Storage.SaveStudioData(_data);
        }

        private void FinishQuiz(int total)
        {
            _quizFinished = true;
            LessonProgress lp;
            if (!_data.Lessons.TryGetValue(_currentLesson.id, out lp) || lp == null)
            {
                lp = new LessonProgress { LessonId = _currentLesson.id };
                _data.Lessons[_currentLesson.id] = lp;
            }
            lp.Attempts++;
            lp.TotalQuestions = total;
            if (_quizCorrect > lp.BestCorrect) lp.BestCorrect = _quizCorrect;
            if (_quizCorrect >= Math.Max(4, total - 1)) lp.Completed = true;
            lp.LastStudiedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            Storage.SaveStudioData(_data);
            RefreshNav();
            if (_onDataChanged != null) _onDataChanged();
        }
    }
}
