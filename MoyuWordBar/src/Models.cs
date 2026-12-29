using System;
using System.Collections.Generic;

namespace MoyuWordBar
{
    public static class WordStatus
    {
        public const string New = "new";
        public const string Learning = "learning";
        public const string Mastered = "mastered";
        public const string Killed = "killed";

        public static string ToDisplay(string status)
        {
            if (status == Learning) return "学习中";
            if (status == Mastered) return "已掌握";
            if (status == Killed) return "已斩词";
            return "新词";
        }
    }

    public static class WordLevel
    {
        public const string L1 = "L1";
        public const string L2 = "L2";
        public const string L3 = "L3";
        public const string Custom = "CUSTOM";
        public const string All = "ALL";

        public static string ToShortLabel(string level)
        {
            if (level == L1) return "L1";
            if (level == L2) return "L2";
            if (level == L3) return "L3";
            if (level == Custom) return "自";
            return "全";
        }

        public static string ToDisplay(string scope)
        {
            if (scope == L1) return "L1 零基础生活词";
            if (scope == L2) return "L2 日常实用词";
            if (scope == L3) return "L3 高频短语";
            if (scope == Custom) return "自定义词库";
            return "全部混刷";
        }
    }

    public class WordEntry
    {
        public string Id { get; set; }
        public string Level { get; set; }
        public string Word { get; set; }
        public string Ipa { get; set; }
        public string Syllable { get; set; }
        public string Pos { get; set; }
        public string Meaning { get; set; }
        public string Example { get; set; }
        public string ExampleZh { get; set; }
        public bool IsCustom { get; set; }

        public WordEntry()
        {
            Id = "";
            Level = WordLevel.L1;
            Word = "";
            Ipa = "";
            Syllable = "";
            Pos = "";
            Meaning = "";
            Example = "";
            ExampleZh = "";
            IsCustom = false;
        }
    }

    public class WordProgress
    {
        public string WordId { get; set; }
        public string Status { get; set; }
        public int SeenCount { get; set; }
        public int KnownCount { get; set; }
        public int UnknownCount { get; set; }
        public int Streak { get; set; }
        public double IntervalHours { get; set; }
        public double Weight { get; set; }
        public long DueAtUtc { get; set; }
        public long LastReviewedAtUtc { get; set; }

        public WordProgress()
        {
            WordId = "";
            Status = WordStatus.New;
            SeenCount = 0;
            KnownCount = 0;
            UnknownCount = 0;
            Streak = 0;
            IntervalHours = 0;
            Weight = 1.0;
            DueAtUtc = 0;
            LastReviewedAtUtc = 0;
        }

        public WordProgress Clone()
        {
            WordProgress copy = new WordProgress();
            copy.WordId = this.WordId;
            copy.Status = this.Status;
            copy.SeenCount = this.SeenCount;
            copy.KnownCount = this.KnownCount;
            copy.UnknownCount = this.UnknownCount;
            copy.Streak = this.Streak;
            copy.IntervalHours = this.IntervalHours;
            copy.Weight = this.Weight;
            copy.DueAtUtc = this.DueAtUtc;
            copy.LastReviewedAtUtc = this.LastReviewedAtUtc;
            return copy;
        }
    }

    public class AppSettings
    {
        public string ActiveScope { get; set; }
        public string DockEdge { get; set; }           // "bottom", "top", "free"
        public string HorizontalAlign { get; set; }    // "left", "center", "right"
        public double CustomX { get; set; }
        public double CustomY { get; set; }
        public string BarWidthMode { get; set; }       // "auto", "fixed"
        public double BarFixedWidth { get; set; }
        public double BarHeight { get; set; }
        public double Opacity { get; set; }
        public double FontSize { get; set; }
        public string Theme { get; set; }              // "auto", "dark", "light"
        public bool ShowIpa { get; set; }
        public bool ShowPos { get; set; }
        public bool PeekMode { get; set; }
        public bool ShowProgress { get; set; }
        public bool ShowExamplePopup { get; set; }
        public bool SpeakOnClick { get; set; }
        public bool HideFromAltTab { get; set; }
        public string BossKey { get; set; }
        public int DailyTarget { get; set; }
        public bool AutoStart { get; set; }
        public bool AutoNextOnSpeak { get; set; }

        public AppSettings()
        {
            ActiveScope = WordLevel.L1;
            DockEdge = "bottom";
            HorizontalAlign = "right";
            CustomX = -1;
            CustomY = -1;
            BarWidthMode = "auto";
            BarFixedWidth = 480;
            BarHeight = 30;
            Opacity = 0.96;
            FontSize = 12.5;
            Theme = "auto";
            ShowIpa = true;
            ShowPos = false;
            PeekMode = false;
            ShowProgress = true;
            ShowExamplePopup = true;
            SpeakOnClick = true;
            HideFromAltTab = true;
            BossKey = "Ctrl+Alt+Q";
            DailyTarget = 20;
            AutoStart = false;
            AutoNextOnSpeak = false;
        }
    }

    public class AppState
    {
        public string DailyDate { get; set; }
        public int DailyReviewedCount { get; set; }
        public int DailyNewCount { get; set; }
        public int DailyStreakDays { get; set; }
        public string LastStudyDate { get; set; }
        public int TotalReviews { get; set; }
        public Dictionary<string, WordProgress> Progress { get; set; }

        public AppState()
        {
            DailyDate = DateTime.Now.ToString("yyyy-MM-dd");
            DailyReviewedCount = 0;
            DailyNewCount = 0;
            DailyStreakDays = 0;
            LastStudyDate = "";
            TotalReviews = 0;
            Progress = new Dictionary<string, WordProgress>(StringComparer.OrdinalIgnoreCase);
        }

        public void EnsureToday()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (DailyDate != today)
            {
                DailyDate = today;
                DailyReviewedCount = 0;
                DailyNewCount = 0;
            }
            if (Progress == null)
            {
                Progress = new Dictionary<string, WordProgress>(StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    public class UndoRecord
    {
        public string WordId { get; set; }
        public WordProgress PreviousProgress { get; set; }
        public bool ExistedBefore { get; set; }
        public int PreviousDailyReviewed { get; set; }
        public int PreviousDailyNew { get; set; }
        public int PreviousTotalReviews { get; set; }
        public int PreviousStreakDays { get; set; }
        public string PreviousLastStudyDate { get; set; }
        public int PreviousCooldown { get; set; }
        public bool HadCooldown { get; set; }
    }

    public class ActionResult
    {
        public string ToastText { get; set; }
        public string ActionType { get; set; } // "known", "unknown", "killed", "undo"
    }

    public class ScopeStats
    {
        public int Total { get; set; }
        public int NewCount { get; set; }
        public int LearningCount { get; set; }
        public int MasteredCount { get; set; }
        public int KilledCount { get; set; }
        public int DueCount { get; set; }
    }
}
