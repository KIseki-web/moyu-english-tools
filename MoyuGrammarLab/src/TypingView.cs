using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace MoyuGrammarLab
{
    public class TypingView : UserControl
    {
        private List<WordEntry> _allWords;
        private StudioData _data;
        private StudioPalette _p;
        private Action _onDataChanged;

        private List<WordEntry> _sessionQueue = new List<WordEntry>();
        private int _index = 0;
        private List<TypingRoundItemResult> _results = new List<TypingRoundItemResult>();
        private bool _currentGraded = false;
        private bool _currentPassed = false;
        private bool _usedHint = false;
        private bool _showSyllableHint = false;
        private int _currentStreak = 0;
        private int _bestRoundStreak = 0;
        private int _totalCharsTyped = 0;
        private Stopwatch _stopwatch = new Stopwatch();
        private bool _lastSyncedOk = false;
        private string _lastTypedText = "";
        private string _customQueueLabel = "";

        private TextBox _typingInput;
        private TextBlock _displayRuns;
        private TextBlock _liveStatsText;
        private TextBlock _feedbackText;
        private Border _feedbackBox;
        private Button _actionBtn;
        private bool _updatingInput = false;

        private ContentControl _stageHost;

        public TypingView(List<WordEntry> allWords, StudioData data, StudioPalette palette, Action onDataChanged)
        {
            _allWords = allWords;
            _data = data;
            _p = palette;
            _onDataChanged = onDataChanged;

            _stageHost = new ContentControl();
            Content = _stageHost;
            RenderSetup();
        }

        public void StartWithCustomWords(List<WordEntry> words, string label)
        {
            if (words == null || words.Count == 0)
            {
                MessageBox.Show("当前没有可练习的错词。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _customQueueLabel = label;
            _sessionQueue = Shuffle(new List<WordEntry>(words));
            BeginSessionInternal();
        }

        private void BeginSession()
        {
            _customQueueLabel = "";
            List<WordEntry> pool = BuildPool(_data.TypingScope);
            if (pool.Count == 0)
            {
                MessageBox.Show(
                    string.Format("「{0}」当前没有可用词条。\n\n可以先去背几个词，或切换为「L1 零基础生活词」。", UiHelpers.ScopeLabel(_data.TypingScope)),
                    "词库为空",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }
            pool = Shuffle(pool);
            int limit = _data.TypingCount;
            if (limit > 0 && pool.Count > limit)
            {
                pool = pool.GetRange(0, limit);
            }
            _sessionQueue = pool;
            BeginSessionInternal();
        }

        private void BeginSessionInternal()
        {
            _index = 0;
            _results.Clear();
            _currentStreak = 0;
            _bestRoundStreak = 0;
            _totalCharsTyped = 0;
            _currentGraded = false;
            _currentPassed = false;
            _usedHint = false;
            _showSyllableHint = false;
            _lastSyncedOk = false;
            _stopwatch.Reset();
            _stopwatch.Start();
            RenderSession();
        }

        private List<WordEntry> BuildPool(string scope)
        {
            List<WordEntry> list = new List<WordEntry>();
            WordBarState wb = Storage.LoadWordBarState();

            for (int i = 0; i < _allWords.Count; i++)
            {
                WordEntry w = _allWords[i];
                if (scope == "ALL") list.Add(w);
                else if (scope == "L1" || scope == "L2" || scope == "L3")
                {
                    if (string.Equals(w.Level, scope, StringComparison.OrdinalIgnoreCase)) list.Add(w);
                }
                else if (scope == "CUSTOM")
                {
                    if (w.IsCustom || w.Level == "CUSTOM") list.Add(w);
                }
                else if (scope == "MISTAKE")
                {
                    bool inLocal = _data.TypingMistakes.ContainsKey(w.Id);
                    WordProgress wp;
                    bool inWb = wb.Progress.TryGetValue(w.Id, out wp) && wp != null && wp.UnknownCount > 0 && wp.Status != "killed";
                    if (inLocal || inWb) list.Add(w);
                }
                else if (scope == "LEARNING")
                {
                    WordProgress wp;
                    if (wb.Progress.TryGetValue(w.Id, out wp) && wp != null && wp.Status == "learning") list.Add(w);
                }
            }
            return list;
        }

        private List<WordEntry> Shuffle(List<WordEntry> src)
        {
            Random rng = new Random();
            for (int i = src.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                WordEntry tmp = src[i];
                src[i] = src[j];
                src[j] = tmp;
            }
            return src;
        }

        private void RenderSetup()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel { Margin = new Thickness(32, 26, 32, 28), MaxWidth = 820, HorizontalAlignment = HorizontalAlignment.Center };

            TextBlock title = new TextBlock { Text = "打字背词测试", FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, HorizontalAlignment = HorizontalAlignment.Center };
            root.Children.Add(title);

            TextBlock sub = new TextBlock { Text = "从“眼熟”升级到“会拼会打”，测试结果可一键同步回桌面摸鱼单词条", FontSize = 13, Foreground = _p.TextMuted, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 22) };
            root.Children.Add(sub);

            // Mode Cards (3 columns)
            System.Windows.Controls.Primitives.UniformGrid modeGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 18) };
            modeGrid.Children.Add(MakeModeCard("zh2en", "看中默写", "看中文与例句挖空\n凭记忆打出英文", new Thickness(0, 0, 10, 0)));
            modeGrid.Children.Add(MakeModeCard("copy", "跟打巩固", "显示淡淡的字母底稿\n零基础热身练肌肉记忆", new Thickness(0, 0, 10, 0)));
            modeGrid.Children.Add(MakeModeCard("listen", "听音拼写", "自动播放离线美式发音\n边听耳朵边练拼写", new Thickness(0)));
            root.Children.Add(modeGrid);

            // Settings card
            Border cfg = UiHelpers.MakeCard(_p, new Thickness(22, 18, 22, 18), new Thickness(0, 0, 0, 20));
            StackPanel csp = new StackPanel();

            // Scope chips
            csp.Children.Add(new TextBlock { Text = "选择测试词库", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextSecondary, Margin = new Thickness(0, 0, 0, 8) });
            WrapPanel scopeWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            string[] scopes = new string[] { "L1", "L2", "L3", "MISTAKE", "LEARNING", "CUSTOM", "ALL" };
            for (int i = 0; i < scopes.Length; i++)
            {
                string sc = scopes[i];
                int cnt = BuildPool(sc).Count;
                if (sc == "CUSTOM" && cnt == 0) continue;
                bool sel = _data.TypingScope == sc;
                string label = string.Format("{0} ({1})", UiHelpers.ScopeLabel(sc), cnt);
                Button chip = UiHelpers.MakeFlatButton(label, _p, sel, 12, 6, 12);
                chip.Margin = new Thickness(0, 0, 8, 8);
                chip.Click += delegate
                {
                    _data.TypingScope = sc;
                    Storage.SaveStudioData(_data);
                    RenderSetup();
                };
                scopeWrap.Children.Add(chip);
            }
            csp.Children.Add(scopeWrap);

            // Count chips
            csp.Children.Add(new TextBlock { Text = "本轮词数", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = _p.TextSecondary, Margin = new Thickness(0, 0, 0, 8) });
            WrapPanel cntWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            int[] counts = new int[] { 10, 20, 30, 0 };
            for (int i = 0; i < counts.Length; i++)
            {
                int c = counts[i];
                bool sel = _data.TypingCount == c;
                string label = c == 0 ? "不限（刷完本组）" : (c + " 词");
                Button chip = UiHelpers.MakeFlatButton(label, _p, sel, 14, 6, 12);
                chip.Margin = new Thickness(0, 0, 8, 6);
                chip.Click += delegate
                {
                    _data.TypingCount = c;
                    Storage.SaveStudioData(_data);
                    RenderSetup();
                };
                cntWrap.Children.Add(chip);
            }
            csp.Children.Add(cntWrap);

            // Checkboxes
            WrapPanel toggles = new WrapPanel();
            toggles.Children.Add(MakeToggle("显示字母长度下划线（_ _ _）", _data.TypingShowSlots, delegate(bool v) { _data.TypingShowSlots = v; Storage.SaveStudioData(_data); }));
            toggles.Children.Add(MakeToggle("切词/答对后自动美式发音", _data.TypingAutoSpeak, delegate(bool v) { _data.TypingAutoSpeak = v; Storage.SaveStudioData(_data); }));
            toggles.Children.Add(MakeToggle("答题提示音（摸鱼建议关）", _data.TypingSoundEffect, delegate(bool v) { _data.TypingSoundEffect = v; Storage.SaveStudioData(_data); }));
            if (Storage.HasWordBarConnection)
            {
                toggles.Children.Add(MakeToggle("完成后同步结果到桌面摸鱼单词条", _data.TypingSyncWordBar, delegate(bool v) { _data.TypingSyncWordBar = v; Storage.SaveStudioData(_data); }));
            }
            csp.Children.Add(toggles);

            cfg.Child = csp;
            root.Children.Add(cfg);

            Button btnStart = UiHelpers.MakeFlatButton("开始测试 →", _p, true, 36, 11, 15);
            btnStart.HorizontalAlignment = HorizontalAlignment.Center;
            btnStart.Click += delegate { BeginSession(); };
            root.Children.Add(btnStart);

            if (Storage.HasWordBarConnection)
            {
                TextBlock syncNote = new TextBlock
                {
                    Text = "✓ 已自动连接桌面摸鱼单词条词库：单词条里标记为「不认识」的词会自动出现在上方「错词/不认识专练」中",
                    FontSize = 11.5, Foreground = _p.Ok, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 14, 0, 0), TextWrapping = TextWrapping.Wrap
                };
                root.Children.Add(syncNote);
            }

            sv.Content = root;
            _stageHost.Content = sv;
            UiHelpers.AnimateIn(_stageHost, 10, 220);
        }

        private Border MakeModeCard(string mode, string title, string desc, Thickness margin)
        {
            bool sel = _data.TypingMode == mode;
            Border card = new Border();
            card.Background = sel ? _p.AccentSoft : _p.CardBg;
            card.BorderBrush = sel ? _p.Accent : _p.CardBorderSpecular;
            card.BorderThickness = new Thickness(sel ? 1.5 : 1);
            card.CornerRadius = new CornerRadius(12);
            card.Padding = new Thickness(16, 16, 16, 16);
            card.Margin = margin;
            card.Cursor = Cursors.Hand;
            card.Effect = sel
                ? UiHelpers.MakeAccentGlow(_p, 16, _p.IsDark ? 0.34 : 0.20)
                : UiHelpers.MakeSoftShadow(_p, 14, 3, _p.ShadowOpacity * 0.55);

            StackPanel sp = new StackPanel();
            DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            if (sel)
            {
                Border badge = UiHelpers.MakeBadge("已选", _p.Accent, Brushes.White, 10.5);
                DockPanel.SetDock(badge, Dock.Right);
                top.Children.Add(badge);
            }
            top.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = sel ? _p.Accent : _p.TextPrimary });
            sp.Children.Add(top);
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 12, Foreground = _p.TextMuted, LineHeight = 18, TextWrapping = TextWrapping.Wrap });
            card.Child = sp;

            card.MouseLeftButtonUp += delegate
            {
                _data.TypingMode = mode;
                Storage.SaveStudioData(_data);
                RenderSetup();
            };
            return card;
        }

        private CheckBox MakeToggle(string label, bool val, Action<bool> onChange)
        {
            CheckBox cb = new CheckBox();
            cb.Content = label;
            cb.IsChecked = val;
            cb.Foreground = _p.TextSecondary;
            cb.FontSize = 12;
            cb.Margin = new Thickness(0, 0, 20, 6);
            cb.Checked += delegate { onChange(true); };
            cb.Unchecked += delegate { onChange(false); };
            return cb;
        }

        private void RenderSession()
        {
            if (_index >= _sessionQueue.Count)
            {
                FinishSession();
                return;
            }

            WordEntry w = _sessionQueue[_index];
            _currentGraded = false;
            _currentPassed = false;
            _usedHint = false;
            _showSyllableHint = false;
            _lastTypedText = "";

            Grid outer = new Grid { Margin = new Thickness(32, 20, 32, 24) };
            outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            outer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            outer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top bar: Exit + live stats
            DockPanel topBar = new DockPanel();
            Button btnBack = UiHelpers.MakeFlatButton("← 返回设置", _p, false, 12, 5, 12);
            btnBack.Click += delegate { RenderSetup(); };
            topBar.Children.Add(btnBack);

            _liveStatsText = new TextBlock { FontSize = 12.5, Foreground = _p.TextMuted, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(_liveStatsText, Dock.Right);
            topBar.Children.Add(_liveStatsText);

            TextBlock modePill = new TextBlock
            {
                Text = string.Format("  ·  {0}  ·  {1}", UiHelpers.ModeLabel(_data.TypingMode), string.IsNullOrEmpty(_customQueueLabel) ? UiHelpers.ScopeLabel(_data.TypingScope) : _customQueueLabel),
                Foreground = _p.TextMuted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center
            };
            topBar.Children.Add(modePill);
            Grid.SetRow(topBar, 0);
            outer.Children.Add(topBar);

            // Center typing focus card
            StackPanel center = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Width = 680 };

            Border card = UiHelpers.MakeCard(_p, new Thickness(32, 28, 32, 26), new Thickness(0, 0, 0, 14));
            StackPanel csp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

            // Prompt area (depends on mode)
            string mode = _data.TypingMode;
            if (mode == "listen")
            {
                Button bReplay = UiHelpers.MakeFlatButton("🔊  点击听发音（快捷键 Tab）", _p, true, 18, 9, 13.5);
                bReplay.HorizontalAlignment = HorizontalAlignment.Center;
                bReplay.Margin = new Thickness(0, 0, 0, 10);
                bReplay.Click += delegate { SpeechHelper.Speak(w.Word); RefocusInput(); };
                csp.Children.Add(bReplay);

                TextBlock listenHint = new TextBlock { Text = _showSyllableHint ? ("提示：" + w.Meaning + (string.IsNullOrEmpty(w.Ipa) ? "" : "  " + w.Ipa)) : "请根据听到的英文单词/短语拼写", Foreground = _p.TextMuted, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 14) };
                listenHint.Name = "ListenHint";
                csp.Children.Add(listenHint);
            }
            else
            {
                StackPanel meanRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 6) };
                if (!string.IsNullOrEmpty(w.Pos))
                {
                    Border posBadge = UiHelpers.MakeBadge(w.Pos, _p.ChipBg, _p.TextMuted, 11.5);
                    posBadge.Margin = new Thickness(0, 0, 8, 0);
                    meanRow.Children.Add(posBadge);
                }
                TextBlock meaning = new TextBlock { Text = w.Meaning, FontSize = 26, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, TextWrapping = TextWrapping.Wrap };
                meanRow.Children.Add(meaning);
                csp.Children.Add(meanRow);

                // Optional IPA / syllable line
                TextBlock subInfo = new TextBlock { FontSize = 13, Foreground = _p.Accent, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 12) };
                if (mode == "copy")
                {
                    subInfo.Text = (string.IsNullOrEmpty(w.Ipa) ? "" : w.Ipa + "   ") + (string.IsNullOrEmpty(w.Syllable) ? "" : "[" + w.Syllable + "]");
                }
                else
                {
                    subInfo.Text = _showSyllableHint ? ((string.IsNullOrEmpty(w.Ipa) ? "" : w.Ipa + "   ") + (string.IsNullOrEmpty(w.Syllable) ? "" : "[" + w.Syllable + "]")) : "";
                }
                csp.Children.Add(subInfo);

                // Cloze sentence hint in zh2en mode
                if (!string.IsNullOrEmpty(w.Example))
                {
                    string maskedEx = MaskWordInSentence(w.Example, w.Word);
                    TextBlock exBlock = new TextBlock
                    {
                        Text = maskedEx + (string.IsNullOrEmpty(w.ExampleZh) ? "" : ("\n" + w.ExampleZh)),
                        FontSize = 12.5, Foreground = _p.TextMuted, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18), LineHeight = 19
                    };
                    csp.Children.Add(exBlock);
                }
            }

            // Giant live per-letter colored display (clicks focus hidden typing box!)
            Border typeStage = new Border
            {
                Background = _p.InputBg,
                BorderBrush = _p.CardBorderSpecular,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 16, 18, 16),
                MinWidth = 420,
                Cursor = Cursors.IBeam,
                Margin = new Thickness(0, 0, 0, 12),
                Effect = UiHelpers.MakeSoftShadow(_p, 14, 2, _p.ShadowOpacity * 0.45)
            };

            Grid stageInner = new Grid();
            _displayRuns = new TextBlock
            {
                FontFamily = UiHelpers.MonoFont,
                FontSize = 30,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            stageInner.Children.Add(_displayRuns);

            _typingInput = new TextBox
            {
                Opacity = 0.01,
                CaretBrush = Brushes.Transparent,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                FontSize = 1,
                Width = 400,
                Height = 36,
                AcceptsReturn = false
            };
            // Critical UX for Chinese Windows users: auto-turn off Pinyin IME inside typing box!
            InputMethod.SetIsInputMethodEnabled(_typingInput, false);
            InputMethod.SetPreferredImeState(_typingInput, InputMethodState.Off);

            _typingInput.TextChanged += OnTypingTextChanged;
            _typingInput.PreviewKeyDown += OnTypingPreviewKeyDown;
            stageInner.Children.Add(_typingInput);
            typeStage.Child = stageInner;
            typeStage.MouseLeftButtonDown += delegate { RefocusInput(); };
            csp.Children.Add(typeStage);

            // Hint strip (syllable / first letter / speak / show answer)
            StackPanel hintRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 10) };
            Button bSpeak = UiHelpers.MakeFlatButton("🔊 朗读 (Tab)", _p, false, 11, 5, 11.5);
            bSpeak.Margin = new Thickness(0, 0, 8, 0);
            bSpeak.Click += delegate { SpeechHelper.Speak(w.Word); RefocusInput(); };
            hintRow.Children.Add(bSpeak);

            if (mode != "copy")
            {
                Button bSyl = UiHelpers.MakeFlatButton("💡 提示音标/音节", _p, false, 11, 5, 11.5);
                bSyl.Margin = new Thickness(0, 0, 8, 0);
                bSyl.Click += delegate
                {
                    _usedHint = true;
                    _showSyllableHint = true;
                    if (mode == "listen")
                    {
                        TextBlock h = FindListenHint(csp);
                        if (h != null) h.Text = "提示：" + w.Meaning + (string.IsNullOrEmpty(w.Ipa) ? "" : "  " + w.Ipa);
                    }
                    else
                    {
                        ShowFeedback("提示：" + (string.IsNullOrEmpty(w.Ipa) ? "" : w.Ipa + "  ") + (string.IsNullOrEmpty(w.Syllable) ? "" : "[" + w.Syllable + "]"), false, true);
                    }
                    RefocusInput();
                };
                hintRow.Children.Add(bSyl);

                Button bFirst = UiHelpers.MakeFlatButton("提示首字母", _p, false, 11, 5, 11.5);
                bFirst.Margin = new Thickness(0, 0, 8, 0);
                bFirst.Click += delegate
                {
                    if (_currentGraded) return;
                    _usedHint = true;
                    if (_typingInput.Text.Length == 0 && w.Word.Length > 0)
                    {
                        _updatingInput = true;
                        _typingInput.Text = w.Word.Substring(0, 1);
                        _typingInput.CaretIndex = _typingInput.Text.Length;
                        _updatingInput = false;
                        UpdateDisplayRuns();
                    }
                    RefocusInput();
                };
                hintRow.Children.Add(bFirst);
            }

            Button bReveal = UiHelpers.MakeFlatButton("看答案", _p, false, 11, 5, 11.5);
            bReveal.Margin = new Thickness(0, 0, 8, 0);
            bReveal.Click += delegate
            {
                if (!_currentGraded)
                {
                    _usedHint = true;
                    GradeCurrent(true);
                }
            };
            hintRow.Children.Add(bReveal);

            _actionBtn = UiHelpers.MakeFlatButton("提交 (Enter)", _p, true, 16, 5, 12);
            _actionBtn.Click += delegate
            {
                if (_currentGraded) NextWord();
                else GradeCurrent(false);
            };
            hintRow.Children.Add(_actionBtn);
            csp.Children.Add(hintRow);

            // Feedback area (revealed on hint or submit)
            _feedbackBox = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(3, 0, 0, 0),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 8, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                MinWidth = 420
            };
            _feedbackText = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, LineHeight = 20 };
            _feedbackBox.Child = _feedbackText;
            csp.Children.Add(_feedbackBox);

            card.Child = csp;
            center.Children.Add(card);

            // Keyboard shortcut hint
            TextBlock tipBar = new TextBlock
            {
                Text = "提示：直接打字即可（已自动切换英文输入） · Enter 提交 / 下一词 · Tab 重听发音 · Esc 跳过",
                FontSize = 11.5, Foreground = _p.TextMuted, HorizontalAlignment = HorizontalAlignment.Center
            };
            center.Children.Add(tipBar);

            Grid.SetRow(center, 1);
            outer.Children.Add(center);

            // Bottom progress bar
            Border pBg = new Border { Height = 5, Background = _p.ChipBg, CornerRadius = new CornerRadius(2.5), Margin = new Thickness(0, 12, 0, 0) };
            pBg.Child = new Border
            {
                Height = 5,
                Background = _p.Accent,
                CornerRadius = new CornerRadius(2.5),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = _sessionQueue.Count > 0 ? Math.Max(8, 720.0 * _index / _sessionQueue.Count) : 0
            };
            Grid.SetRow(pBg, 2);
            outer.Children.Add(pBg);

            _stageHost.Content = outer;
            UiHelpers.AnimateIn(_stageHost, 10, 200);
            UpdateLiveStats();
            UpdateDisplayRuns();

            if (_data.TypingAutoSpeak || mode == "listen")
            {
                SpeechHelper.Speak(w.Word);
            }

            Dispatcher.BeginInvoke(new Action(delegate { RefocusInput(); }));
        }

        private TextBlock FindListenHint(StackPanel sp)
        {
            for (int i = 0; i < sp.Children.Count; i++)
            {
                TextBlock tb = sp.Children[i] as TextBlock;
                if (tb != null && tb.Name == "ListenHint") return tb;
            }
            return null;
        }

        private void RefocusInput()
        {
            if (_typingInput != null)
            {
                _typingInput.Focus();
                Keyboard.Focus(_typingInput);
            }
        }

        private string MaskWordInSentence(string example, string word)
        {
            if (string.IsNullOrEmpty(example) || string.IsNullOrEmpty(word)) return example;
            int idx = example.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                return example.Substring(0, idx) + "______" + example.Substring(idx + word.Length);
            }
            return example;
        }

        private void UpdateLiveStats()
        {
            if (_liveStatsText == null) return;
            int done = _results.Count;
            int ok = 0;
            for (int i = 0; i < _results.Count; i++) if (_results[i].Passed) ok++;
            string acc = done > 0 ? ((int)Math.Round(100.0 * ok / done) + "%") : "--";
            double mins = Math.Max(0.1, _stopwatch.Elapsed.TotalMinutes);
            int wpm = (int)Math.Round((_totalCharsTyped / 5.0) / mins);
            _liveStatsText.Text = string.Format("进度 {0}/{1}   ·   正确率 {2}   ·   速度 {3} WPM   ·   连对 {4}",
                _index + 1, _sessionQueue.Count, acc, wpm, _currentStreak);
        }

        private void UpdateDisplayRuns()
        {
            if (_displayRuns == null || _index >= _sessionQueue.Count) return;
            WordEntry w = _sessionQueue[_index];
            string target = w.Word;
            string typed = _typingInput != null ? _typingInput.Text : "";
            string mode = _data.TypingMode;

            _displayRuns.Inlines.Clear();

            int len = Math.Max(target.Length, typed.Length);
            bool showGhost = (mode == "copy" || _currentGraded);
            bool showSlots = _data.TypingShowSlots || showGhost;

            if (!showSlots && typed.Length == 0)
            {
                Run placeholder = new Run("输入英文单词…");
                placeholder.Foreground = _p.TextMuted;
                placeholder.FontSize = 18;
                _displayRuns.Inlines.Add(placeholder);
                return;
            }

            for (int i = 0; i < len; i++)
            {
                if (i < typed.Length)
                {
                    char tc = typed[i];
                    bool match = i < target.Length && char.ToLowerInvariant(tc) == char.ToLowerInvariant(target[i]);
                    string disp = (tc == ' ') ? "␣" : tc.ToString();
                    Run r = new Run(disp);
                    r.Foreground = match ? _p.Ok : _p.Danger;
                    _displayRuns.Inlines.Add(r);
                }
                else if (i < target.Length)
                {
                    char ec = target[i];
                    string disp;
                    if (showGhost)
                    {
                        disp = (ec == ' ') ? "␣" : ec.ToString();
                    }
                    else
                    {
                        disp = (ec == ' ') ? "  " : "_";
                    }
                    Run r = new Run(disp);
                    r.Foreground = showGhost ? _p.TextMuted : _p.ChipBorder;
                    if (!showGhost && ec != ' ') r.Text = "_ ";
                    _displayRuns.Inlines.Add(r);
                }
                if (i == typed.Length - 1 && !_currentGraded)
                {
                    Run caret = new Run("▏");
                    caret.Foreground = _p.Accent;
                    _displayRuns.Inlines.Add(caret);
                }
            }
            if (typed.Length == 0 && !_currentGraded && _displayRuns.Inlines.FirstInline != null)
            {
                // subtle leading caret at index 0
                Run lead = new Run("▏");
                lead.Foreground = _p.Accent;
                _displayRuns.Inlines.InsertBefore(_displayRuns.Inlines.FirstInline, lead);
            }
        }

        private void OnTypingPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (_currentGraded) NextWord();
                else GradeCurrent(false);
            }
            else if (e.Key == Key.Tab)
            {
                e.Handled = true;
                if (_index < _sessionQueue.Count) SpeechHelper.Speak(_sessionQueue[_index].Word);
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                if (!_currentGraded) GradeCurrent(true);
                else NextWord();
            }
        }

        private void OnTypingTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_updatingInput || _currentGraded || _index >= _sessionQueue.Count) return;
            UpdateDisplayRuns();

            WordEntry w = _sessionQueue[_index];
            string typed = _typingInput.Text;
            // Auto-complete cleanly when exact match is typed in copy mode
            if (_data.TypingMode == "copy" && string.Equals(typed.Trim(), w.Word, StringComparison.OrdinalIgnoreCase))
            {
                GradeCurrent(false);
            }
        }

        private void GradeCurrent(bool forceReveal)
        {
            if (_currentGraded || _index >= _sessionQueue.Count) return;
            WordEntry w = _sessionQueue[_index];
            string typed = (_typingInput.Text ?? "").Trim();
            _lastTypedText = typed;
            bool exactMatch = !forceReveal && string.Equals(typed, w.Word, StringComparison.OrdinalIgnoreCase);

            _currentGraded = true;
            _currentPassed = exactMatch;
            _totalCharsTyped += typed.Length;

            _results.Add(new TypingRoundItemResult
            {
                Word = w,
                Typed = forceReveal ? "(查看答案)" : typed,
                Passed = exactMatch,
                UsedHint = _usedHint || forceReveal
            });

            _data.TotalWordsTyped++;
            if (exactMatch)
            {
                _data.TotalWordsCorrect++;
                _currentStreak++;
                if (_currentStreak > _bestRoundStreak) _bestRoundStreak = _currentStreak;
                if (_currentStreak > _data.BestStreak) _data.BestStreak = _currentStreak;
                if (_data.TypingSoundEffect) try { SystemSounds.Asterisk.Play(); } catch { }
            }
            else
            {
                _currentStreak = 0;
                RecordTypingMistake(w, forceReveal ? "(查看答案)" : typed);
                if (_data.TypingSoundEffect) try { SystemSounds.Hand.Play(); } catch { }
            }

            Storage.SaveStudioData(_data);
            if (_onDataChanged != null) _onDataChanged();

            if (_data.TypingAutoSpeak)
            {
                SpeechHelper.Speak(w.Word);
            }

            string msg = exactMatch
                ? string.Format("✓ 拼写正确！  {0}  {1}  ·  {2}", w.Word, w.Ipa, w.Meaning)
                : string.Format("✗ 正确拼写：{0}  {1}  ·  {2}\n你的输入：{3}", w.Word, w.Ipa, w.Meaning, string.IsNullOrEmpty(typed) ? "（空）" : typed);

            if (!string.IsNullOrEmpty(w.Example))
            {
                msg += string.Format("\n例句：{0}  （{1}）", w.Example, w.ExampleZh);
            }
            ShowFeedback(msg, exactMatch, false);

            _actionBtn.Content = (_index >= _sessionQueue.Count - 1) ? "查看成绩 (Enter)" : "下一词 (Enter)";
            UpdateLiveStats();
            UpdateDisplayRuns();
            RefocusInput();
        }

        private void ShowFeedback(string text, bool isOk, bool isNeutral)
        {
            _feedbackBox.Visibility = Visibility.Visible;
            if (isNeutral)
            {
                _feedbackBox.Background = _p.AccentSoft;
                _feedbackBox.BorderBrush = _p.Accent;
                _feedbackText.Foreground = _p.TextPrimary;
            }
            else if (isOk)
            {
                _feedbackBox.Background = _p.OkSoft;
                _feedbackBox.BorderBrush = _p.Ok;
                _feedbackText.Foreground = _p.Ok;
            }
            else
            {
                _feedbackBox.Background = _p.DangerSoft;
                _feedbackBox.BorderBrush = _p.Danger;
                _feedbackText.Foreground = _p.Danger;
            }
            _feedbackText.Text = text;
        }

        private void RecordTypingMistake(WordEntry w, string typed)
        {
            TypingMistakeItem item;
            if (!_data.TypingMistakes.TryGetValue(w.Id, out item) || item == null)
            {
                item = new TypingMistakeItem { WordId = w.Id, Word = w.Word, Meaning = w.Meaning };
                _data.TypingMistakes[w.Id] = item;
            }
            item.Word = w.Word;
            item.Meaning = w.Meaning;
            item.LastTyped = typed;
            item.WrongCount++;
            item.LastTime = DateTime.Now.ToString("MM-dd HH:mm");
        }

        private void NextWord()
        {
            _index++;
            if (_index >= _sessionQueue.Count)
            {
                FinishSession();
            }
            else
            {
                RenderSession();
            }
        }

        private void FinishSession()
        {
            _stopwatch.Stop();

            int total = _results.Count;
            int ok = 0;
            List<WordEntry> missedWords = new List<WordEntry>();
            for (int i = 0; i < total; i++)
            {
                if (_results[i].Passed) ok++;
                else missedWords.Add(_results[i].Word);
            }
            int acc = total > 0 ? (int)Math.Round(100.0 * ok / total) : 0;
            double mins = Math.Max(0.08, _stopwatch.Elapsed.TotalMinutes);
            int wpm = (int)Math.Round((_totalCharsTyped / 5.0) / mins);
            int secs = Math.Max(1, (int)Math.Round(_stopwatch.Elapsed.TotalSeconds));

            _data.TypingHistory.Insert(0, new TypingRoundRecord
            {
                Time = DateTime.Now.ToString("MM-dd HH:mm"),
                Mode = UiHelpers.ModeLabel(_data.TypingMode),
                Scope = string.IsNullOrEmpty(_customQueueLabel) ? UiHelpers.ScopeLabel(_data.TypingScope) : _customQueueLabel,
                Total = total,
                Correct = ok,
                Accuracy = acc,
                Wpm = wpm,
                Seconds = secs
            });
            if (_data.TypingHistory.Count > 100) _data.TypingHistory.RemoveRange(100, _data.TypingHistory.Count - 100);
            Storage.SaveStudioData(_data);

            _lastSyncedOk = false;
            if (_data.TypingSyncWordBar && Storage.HasWordBarConnection)
            {
                _lastSyncedOk = Storage.SyncTypingResultsToWordBar(_results);
            }
            if (_onDataChanged != null) _onDataChanged();

            RenderSummary(total, ok, acc, wpm, secs, missedWords);
        }

        private void RenderSummary(int total, int ok, int acc, int wpm, int secs, List<WordEntry> missedWords)
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel root = new StackPanel { Margin = new Thickness(32, 26, 32, 28), MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Center };

            TextBlock title = new TextBlock
            {
                Text = acc >= 85 ? "🎉 本轮测试完成，表现超棒！" : (acc >= 60 ? "👍 完成测试，再巩固一下错词就稳了" : "💪 没关系，多敲两遍就记牢了"),
                FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = _p.TextPrimary, HorizontalAlignment = HorizontalAlignment.Center
            };
            root.Children.Add(title);

            if (_lastSyncedOk)
            {
                TextBlock syn = new TextBlock
                {
                    Text = "✓ 已自动同步本轮结果到桌面摸鱼单词条（拼对推进复习间隔，拼错加入重点复习）",
                    FontSize = 12, Foreground = _p.Ok, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 16)
                };
                root.Children.Add(syn);
            }
            else
            {
                root.Children.Add(new Border { Height = 16 });
            }

            // KPI row
            System.Windows.Controls.Primitives.UniformGrid kpis = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 18) };
            kpis.Children.Add(MakeSumKpi("答对 / 总数", string.Format("{0} / {1}", ok, total), _p.Accent, new Thickness(0, 0, 10, 0)));
            kpis.Children.Add(MakeSumKpi("正确率", acc + "%", acc >= 80 ? _p.Ok : _p.Warn, new Thickness(0, 0, 10, 0)));
            kpis.Children.Add(MakeSumKpi("平均速度", wpm + " WPM", _p.TextPrimary, new Thickness(0, 0, 10, 0)));
            kpis.Children.Add(MakeSumKpi("用时 / 最高连对", string.Format("{0}s / {1}", secs, _bestRoundStreak), _p.TextPrimary, new Thickness(0)));
            root.Children.Add(kpis);

            // Wrong words list
            if (missedWords.Count > 0)
            {
                Border wCard = UiHelpers.MakeCard(_p, new Thickness(18, 14, 18, 12), new Thickness(0, 0, 0, 18));
                StackPanel wsp = new StackPanel();
                wsp.Children.Add(new TextBlock { Text = string.Format("本轮需要加强的词（{0} 个）", missedWords.Count), FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.Danger, Margin = new Thickness(0, 0, 0, 10) });

                for (int i = 0; i < _results.Count; i++)
                {
                    TypingRoundItemResult r = _results[i];
                    if (r.Passed) continue;
                    Border row = new Border { Background = _p.CardAltBg, CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 6) };
                    DockPanel dp = new DockPanel();
                    Button spk = UiHelpers.MakeFlatButton("🔊", _p, false, 8, 3, 11);
                    WordEntry captured = r.Word;
                    spk.Click += delegate { SpeechHelper.Speak(captured.Word); };
                    DockPanel.SetDock(spk, Dock.Right);
                    dp.Children.Add(spk);

                    StackPanel txt = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    txt.Children.Add(new TextBlock { Text = r.Word.Word, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = _p.Ok, Width = 140 });
                    txt.Children.Add(new TextBlock { Text = r.Word.Meaning, FontSize = 12.5, Foreground = _p.TextSecondary, Width = 160 });
                    txt.Children.Add(new TextBlock { Text = "你的输入：" + r.Typed, FontSize = 12, Foreground = _p.Danger });
                    dp.Children.Add(txt);
                    row.Child = dp;
                    wsp.Children.Add(row);
                }
                wCard.Child = wsp;
                root.Children.Add(wCard);
            }

            StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            if (missedWords.Count > 0)
            {
                Button bRetryWrong = UiHelpers.MakeFlatButton(string.Format("专练本轮错词 ({0})", missedWords.Count), _p, true, 18, 9, 13);
                bRetryWrong.Margin = new Thickness(0, 0, 10, 0);
                bRetryWrong.Click += delegate { StartWithCustomWords(missedWords, "本轮错词复测"); };
                btns.Children.Add(bRetryWrong);
            }
            Button bAgain = UiHelpers.MakeFlatButton("再来一轮", _p, missedWords.Count == 0, 18, 9, 13);
            bAgain.Margin = new Thickness(0, 0, 10, 0);
            bAgain.Click += delegate { BeginSession(); };
            btns.Children.Add(bAgain);

            Button bSetup = UiHelpers.MakeFlatButton("返回词库与模式设置", _p, false, 16, 9, 13);
            bSetup.Click += delegate { RenderSetup(); };
            btns.Children.Add(bSetup);
            root.Children.Add(btns);

            sv.Content = root;
            _stageHost.Content = sv;
            UiHelpers.AnimateIn(_stageHost, 12, 240);
        }

        private Border MakeSumKpi(string label, string val, Brush brush, Thickness m)
        {
            Border c = UiHelpers.MakeCard(_p, new Thickness(14, 12, 14, 12), m);
            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock { Text = label, FontSize = 11.5, Foreground = _p.TextMuted, HorizontalAlignment = HorizontalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = brush, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) });
            c.Child = sp;
            return c;
        }
    }
}
