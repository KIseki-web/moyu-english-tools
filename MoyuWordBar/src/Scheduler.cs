using System;
using System.Collections.Generic;

namespace MoyuWordBar
{
    public class WordScheduler
    {
        private List<WordEntry> _allWords;
        private AppState _state;
        private AppSettings _settings;
        private Stack<UndoRecord> _undoStack = new Stack<UndoRecord>();
        private Dictionary<string, int> _unknownReadyAtStep = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private int _stepCounter = 0;
        private int _dueVsNewCounter = 0;
        private string _lastPickedWordId = "";

        private const int MaxUndo = 40;

        public WordScheduler(List<WordEntry> allWords, AppState state, AppSettings settings)
        {
            _allWords = allWords ?? new List<WordEntry>();
            _state = state ?? new AppState();
            _settings = settings ?? new AppSettings();
        }

        public List<WordEntry> AllWords
        {
            get { return _allWords; }
        }

        public AppState State
        {
            get { return _state; }
        }

        public void ReplaceWords(List<WordEntry> words)
        {
            _allWords = words ?? new List<WordEntry>();
        }

        public bool CanUndo
        {
            get { return _undoStack.Count > 0; }
        }

        public static long NowUnix()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        public WordProgress GetProgress(string wordId)
        {
            if (string.IsNullOrEmpty(wordId)) return new WordProgress();
            WordProgress p;
            if (_state.Progress.TryGetValue(wordId, out p) && p != null)
            {
                return p;
            }
            return new WordProgress { WordId = wordId, Status = WordStatus.New, Weight = 1.0 };
        }

        private WordProgress GetOrCreateProgress(string wordId)
        {
            WordProgress p;
            if (!_state.Progress.TryGetValue(wordId, out p) || p == null)
            {
                p = new WordProgress { WordId = wordId, Status = WordStatus.New, Weight = 1.0 };
                _state.Progress[wordId] = p;
            }
            return p;
        }

        public List<WordEntry> GetActiveWords()
        {
            List<WordEntry> list = new List<WordEntry>();
            string scope = _settings.ActiveScope;
            for (int i = 0; i < _allWords.Count; i++)
            {
                WordEntry w = _allWords[i];
                if (scope == WordLevel.All)
                {
                    list.Add(w);
                }
                else if (scope == WordLevel.Custom)
                {
                    if (w.IsCustom || w.Level == WordLevel.Custom) list.Add(w);
                }
                else if (string.Equals(w.Level, scope, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(w);
                }
            }
            return list;
        }

        public ScopeStats GetScopeStats(string scopeOverride)
        {
            string prev = _settings.ActiveScope;
            if (!string.IsNullOrEmpty(scopeOverride)) _settings.ActiveScope = scopeOverride;
            List<WordEntry> active = GetActiveWords();
            _settings.ActiveScope = prev;

            long now = NowUnix();
            ScopeStats stats = new ScopeStats();
            stats.Total = active.Count;

            for (int i = 0; i < active.Count; i++)
            {
                WordProgress p = GetProgress(active[i].Id);
                if (p.Status == WordStatus.Killed)
                {
                    stats.KilledCount++;
                }
                else if (p.Status == WordStatus.Mastered)
                {
                    stats.MasteredCount++;
                    if (p.DueAtUtc > 0 && p.DueAtUtc <= now) stats.DueCount++;
                }
                else if (p.Status == WordStatus.Learning)
                {
                    stats.LearningCount++;
                    if (p.DueAtUtc <= now) stats.DueCount++;
                }
                else
                {
                    stats.NewCount++;
                }
            }
            return stats;
        }

        public ScopeStats GetCurrentScopeStats()
        {
            return GetScopeStats(null);
        }

        public int CountCustomWords()
        {
            int c = 0;
            for (int i = 0; i < _allWords.Count; i++)
            {
                if (_allWords[i].IsCustom || _allWords[i].Level == WordLevel.Custom) c++;
            }
            return c;
        }

        public WordEntry PickNext(string avoidWordId)
        {
            List<WordEntry> active = GetActiveWords();
            if (active.Count == 0) return null;

            long now = NowUnix();
            List<WordEntry> relearnReady = new List<WordEntry>();
            List<WordEntry> dueList = new List<WordEntry>();
            List<WordEntry> newList = new List<WordEntry>();
            List<WordEntry> upcoming = new List<WordEntry>();

            for (int i = 0; i < active.Count; i++)
            {
                WordEntry w = active[i];
                WordProgress p = GetProgress(w.Id);
                if (p.Status == WordStatus.Killed) continue;

                if (p.Status == WordStatus.New)
                {
                    newList.Add(w);
                    continue;
                }

                int readyStep;
                if (_unknownReadyAtStep.TryGetValue(w.Id, out readyStep) && _stepCounter >= readyStep)
                {
                    relearnReady.Add(w);
                }
                else if (p.DueAtUtc <= now)
                {
                    dueList.Add(w);
                }
                else
                {
                    upcoming.Add(w);
                }
            }

            // Sort relearn and due by higher weight first, then oldest due timestamp
            relearnReady.Sort(CompareByPriority);
            dueList.Sort(CompareByPriority);
            upcoming.Sort(CompareByDueAsc);

            WordEntry picked = null;

            // Priority 1: short-term forgotten words whose cooldown finished
            if (relearnReady.Count > 0)
            {
                picked = PickFirstAvoiding(relearnReady, avoidWordId);
            }

            // Mix due reviews and new words gently (2 reviews : 1 new) so momentum stays positive
            if (picked == null && dueList.Count > 0 && newList.Count > 0)
            {
                _dueVsNewCounter++;
                if (_dueVsNewCounter % 3 == 0)
                {
                    picked = PickFirstAvoiding(newList, avoidWordId);
                }
                else
                {
                    picked = PickFirstAvoiding(dueList, avoidWordId);
                }
            }

            if (picked == null && dueList.Count > 0)
            {
                picked = PickFirstAvoiding(dueList, avoidWordId);
            }

            if (picked == null && newList.Count > 0)
            {
                picked = PickFirstAvoiding(newList, avoidWordId);
            }

            // Fallback: pick soonest upcoming word so the bar stays useful
            if (picked == null && upcoming.Count > 0)
            {
                picked = PickFirstAvoiding(upcoming, avoidWordId);
            }

            if (picked != null)
            {
                _lastPickedWordId = picked.Id;
            }
            return picked;
        }

        private WordEntry PickFirstAvoiding(List<WordEntry> list, string avoidWordId)
        {
            if (list.Count == 0) return null;
            if (!string.IsNullOrEmpty(avoidWordId) && list.Count > 1)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (!string.Equals(list[i].Id, avoidWordId, StringComparison.OrdinalIgnoreCase))
                    {
                        return list[i];
                    }
                }
            }
            return list[0];
        }

        private int CompareByPriority(WordEntry a, WordEntry b)
        {
            WordProgress pa = GetProgress(a.Id);
            WordProgress pb = GetProgress(b.Id);
            int cmpWeight = pb.Weight.CompareTo(pa.Weight);
            if (cmpWeight != 0) return cmpWeight;
            return pa.DueAtUtc.CompareTo(pb.DueAtUtc);
        }

        private int CompareByDueAsc(WordEntry a, WordEntry b)
        {
            WordProgress pa = GetProgress(a.Id);
            WordProgress pb = GetProgress(b.Id);
            return pa.DueAtUtc.CompareTo(pb.DueAtUtc);
        }

        private void PushUndo(string wordId)
        {
            UndoRecord rec = new UndoRecord();
            rec.WordId = wordId;
            WordProgress existing;
            if (_state.Progress.TryGetValue(wordId, out existing) && existing != null)
            {
                rec.ExistedBefore = true;
                rec.PreviousProgress = existing.Clone();
            }
            else
            {
                rec.ExistedBefore = false;
                rec.PreviousProgress = new WordProgress { WordId = wordId };
            }
            rec.PreviousDailyReviewed = _state.DailyReviewedCount;
            rec.PreviousDailyNew = _state.DailyNewCount;
            rec.PreviousTotalReviews = _state.TotalReviews;
            rec.PreviousStreakDays = _state.DailyStreakDays;
            rec.PreviousLastStudyDate = _state.LastStudyDate;

            int cd;
            if (_unknownReadyAtStep.TryGetValue(wordId, out cd))
            {
                rec.HadCooldown = true;
                rec.PreviousCooldown = cd;
            }

            _undoStack.Push(rec);
            if (_undoStack.Count > MaxUndo)
            {
                // Trim oldest
                UndoRecord[] arr = _undoStack.ToArray();
                _undoStack.Clear();
                for (int i = MaxUndo - 1; i >= 0; i--)
                {
                    _undoStack.Push(arr[i]);
                }
            }
        }

        private void BumpDailyCounters(bool wasNew)
        {
            _state.EnsureToday();
            _state.DailyReviewedCount++;
            _state.TotalReviews++;
            if (wasNew) _state.DailyNewCount++;

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (_state.LastStudyDate != today)
            {
                string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                if (_state.LastStudyDate == yesterday)
                {
                    _state.DailyStreakDays = Math.Max(1, _state.DailyStreakDays + 1);
                }
                else
                {
                    _state.DailyStreakDays = 1;
                }
                _state.LastStudyDate = today;
            }
        }

        public ActionResult MarkKnown(WordEntry word)
        {
            if (word == null) return new ActionResult { ToastText = "" };
            _stepCounter++;
            PushUndo(word.Id);

            long now = NowUnix();
            WordProgress p = GetOrCreateProgress(word.Id);
            bool wasNew = p.Status == WordStatus.New;

            p.SeenCount++;
            p.KnownCount++;
            p.Streak++;
            p.LastReviewedAtUtc = now;
            p.Weight = Math.Max(0.4, p.Weight * 0.72);
            _unknownReadyAtStep.Remove(word.Id);

            double hours;
            string toast;
            if (p.Streak == 1)
            {
                if (p.UnknownCount > 0)
                {
                    hours = 4.0;
                    toast = "认识 · 4h后再看";
                }
                else
                {
                    hours = 24.0;
                    toast = "认识 · 明天复习";
                }
            }
            else if (p.Streak == 2)
            {
                hours = 72.0;
                toast = "认识 · 3天后复习";
            }
            else if (p.Streak == 3)
            {
                hours = 168.0;
                toast = "已掌握 · 7天后巩固";
            }
            else if (p.Streak == 4)
            {
                hours = 336.0;
                toast = "已掌握 · 14天后巩固";
            }
            else
            {
                hours = 720.0;
                toast = "已牢记 · 30天后见";
            }

            p.IntervalHours = hours;
            p.DueAtUtc = now + (long)(hours * 3600);
            p.Status = (p.Streak >= 3) ? WordStatus.Mastered : WordStatus.Learning;

            BumpDailyCounters(wasNew);
            Storage.SaveState(_state);

            return new ActionResult { ToastText = toast, ActionType = "known" };
        }

        public ActionResult MarkUnknown(WordEntry word)
        {
            if (word == null) return new ActionResult { ToastText = "" };
            _stepCounter++;
            PushUndo(word.Id);

            long now = NowUnix();
            WordProgress p = GetOrCreateProgress(word.Id);
            bool wasNew = p.Status == WordStatus.New;

            p.SeenCount++;
            p.UnknownCount++;
            p.Streak = 0;
            p.Status = WordStatus.Learning;
            p.IntervalHours = 0.03;
            p.DueAtUtc = now + 90;
            p.LastReviewedAtUtc = now;
            p.Weight = Math.Min(10.0, p.Weight + 1.5);

            // Reappear cleanly after 3 other cards
            _unknownReadyAtStep[word.Id] = _stepCounter + 3;

            BumpDailyCounters(wasNew);
            Storage.SaveState(_state);

            return new ActionResult { ToastText = "已标记 · 约3词后再见", ActionType = "unknown" };
        }

        public ActionResult MarkKilled(WordEntry word)
        {
            if (word == null) return new ActionResult { ToastText = "" };
            _stepCounter++;
            PushUndo(word.Id);

            long now = NowUnix();
            WordProgress p = GetOrCreateProgress(word.Id);
            bool wasNew = p.Status == WordStatus.New;

            p.SeenCount++;
            p.Status = WordStatus.Killed;
            p.DueAtUtc = 0;
            p.Weight = 0.1;
            p.LastReviewedAtUtc = now;
            _unknownReadyAtStep.Remove(word.Id);

            BumpDailyCounters(wasNew);
            Storage.SaveState(_state);

            return new ActionResult { ToastText = "已斩词 · 可在词库恢复", ActionType = "killed" };
        }

        public WordEntry UndoLast()
        {
            if (_undoStack.Count == 0) return null;
            UndoRecord rec = _undoStack.Pop();

            if (rec.ExistedBefore)
            {
                _state.Progress[rec.WordId] = rec.PreviousProgress;
            }
            else
            {
                _state.Progress.Remove(rec.WordId);
            }

            _state.DailyReviewedCount = rec.PreviousDailyReviewed;
            _state.DailyNewCount = rec.PreviousDailyNew;
            _state.TotalReviews = rec.PreviousTotalReviews;
            _state.DailyStreakDays = rec.PreviousStreakDays;
            _state.LastStudyDate = rec.PreviousLastStudyDate;

            if (rec.HadCooldown)
            {
                _unknownReadyAtStep[rec.WordId] = rec.PreviousCooldown;
            }
            else
            {
                _unknownReadyAtStep.Remove(rec.WordId);
            }

            Storage.SaveState(_state);

            for (int i = 0; i < _allWords.Count; i++)
            {
                if (string.Equals(_allWords[i].Id, rec.WordId, StringComparison.OrdinalIgnoreCase))
                {
                    return _allWords[i];
                }
            }
            return null;
        }

        public void SetWordStatusManual(string wordId, string newStatus)
        {
            long now = NowUnix();
            WordProgress p = GetOrCreateProgress(wordId);
            p.Status = newStatus;
            p.LastReviewedAtUtc = now;

            if (newStatus == WordStatus.New)
            {
                p.Streak = 0;
                p.IntervalHours = 0;
                p.Weight = 1.0;
                p.DueAtUtc = 0;
                _unknownReadyAtStep.Remove(wordId);
            }
            else if (newStatus == WordStatus.Mastered)
            {
                p.Streak = Math.Max(3, p.Streak);
                p.IntervalHours = 168;
                p.Weight = 0.5;
                p.DueAtUtc = now + 7 * 24 * 3600;
                _unknownReadyAtStep.Remove(wordId);
            }
            else if (newStatus == WordStatus.Learning)
            {
                p.Weight = Math.Max(1.2, p.Weight);
                p.DueAtUtc = now;
            }
            else if (newStatus == WordStatus.Killed)
            {
                p.DueAtUtc = 0;
                p.Weight = 0.1;
                _unknownReadyAtStep.Remove(wordId);
            }

            Storage.SaveState(_state);
        }

        public void ResetAllProgress()
        {
            _state.Progress.Clear();
            _state.DailyReviewedCount = 0;
            _state.DailyNewCount = 0;
            _state.DailyStreakDays = 0;
            _state.LastStudyDate = "";
            _state.TotalReviews = 0;
            _undoStack.Clear();
            _unknownReadyAtStep.Clear();
            Storage.SaveState(_state);
        }

        public string GetNextReviewLabel(WordProgress p)
        {
            if (p == null || p.Status == WordStatus.New) return "待新学";
            if (p.Status == WordStatus.Killed) return "不再出现";
            long diff = p.DueAtUtc - NowUnix();
            if (diff <= 60) return "现在复习";
            if (diff < 3600) return string.Format("{0} 分钟后", Math.Max(1, diff / 60));
            if (diff < 86400) return string.Format("{0} 小时后", Math.Max(1, diff / 3600));
            return string.Format("{0} 天后", Math.Max(1, diff / 86400));
        }

        public string LastPickedWordId
        {
            get { return _lastPickedWordId; }
        }
    }
}
