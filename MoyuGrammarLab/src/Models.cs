using System;
using System.Collections.Generic;

namespace MoyuGrammarLab
{
    public class GrammarPitfall
    {
        public string wrong { get; set; }
        public string right { get; set; }
        public string note { get; set; }
    }

    public class GrammarExample
    {
        public string en { get; set; }
        public string zh { get; set; }
        public string focus { get; set; }
    }

    public class GrammarExercise
    {
        public string type { get; set; }       // "choice" or "order"
        public string prompt { get; set; }
        public List<string> options { get; set; }
        public List<string> tokens { get; set; }
        public string answer { get; set; }
        public string explain { get; set; }
    }

    public class GrammarLesson
    {
        public string id { get; set; }
        public string stage { get; set; }
        public string title { get; set; }
        public string subtitle { get; set; }
        public string formula { get; set; }
        public string mnemonic { get; set; }
        public List<string> rules { get; set; }
        public string tableTitle { get; set; }
        public List<string> tableHeaders { get; set; }
        public List<List<string>> tableRows { get; set; }
        public List<GrammarPitfall> pitfalls { get; set; }
        public List<GrammarExample> examples { get; set; }
        public List<GrammarExercise> exercises { get; set; }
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
            Level = "L1";
            Word = "";
            Ipa = "";
            Syllable = "";
            Pos = "";
            Meaning = "";
            Example = "";
            ExampleZh = "";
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
            Status = "new";
            Weight = 1.0;
        }
    }

    public class WordBarState
    {
        public string DailyDate { get; set; }
        public int DailyReviewedCount { get; set; }
        public int DailyNewCount { get; set; }
        public int DailyStreakDays { get; set; }
        public string LastStudyDate { get; set; }
        public int TotalReviews { get; set; }
        public Dictionary<string, WordProgress> Progress { get; set; }

        public WordBarState()
        {
            DailyDate = DateTime.Now.ToString("yyyy-MM-dd");
            LastStudyDate = "";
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

    public class LessonProgress
    {
        public string LessonId { get; set; }
        public bool Completed { get; set; }
        public int BestCorrect { get; set; }
        public int TotalQuestions { get; set; }
        public int Attempts { get; set; }
        public string LastStudiedAt { get; set; }
    }

    public class GrammarMistake
    {
        public string LessonId { get; set; }
        public string LessonTitle { get; set; }
        public string Prompt { get; set; }
        public string WrongAnswer { get; set; }
        public string CorrectAnswer { get; set; }
        public string Explain { get; set; }
        public string Time { get; set; }
    }

    public class TypingMistakeItem
    {
        public string WordId { get; set; }
        public string Word { get; set; }
        public string Meaning { get; set; }
        public string LastTyped { get; set; }
        public int WrongCount { get; set; }
        public string LastTime { get; set; }
    }

    public class TypingRoundRecord
    {
        public string Time { get; set; }
        public string Mode { get; set; }
        public string Scope { get; set; }
        public int Total { get; set; }
        public int Correct { get; set; }
        public int Accuracy { get; set; }
        public int Wpm { get; set; }
        public int Seconds { get; set; }
    }

    public class StudioData
    {
        public string Theme { get; set; } // "auto", "dark", "light"
        public string LastLessonId { get; set; }
        public string TypingMode { get; set; } // "zh2en", "copy", "listen"
        public string TypingScope { get; set; } // "L1", "L2", "L3", "MISTAKE", "LEARNING", "CUSTOM", "ALL"
        public int TypingCount { get; set; } // 10, 20, 30, 0(unlimited)
        public bool TypingShowSlots { get; set; }
        public bool TypingAutoSpeak { get; set; }
        public bool TypingSoundEffect { get; set; }
        public bool TypingSyncWordBar { get; set; }

        public int TotalWordsTyped { get; set; }
        public int TotalWordsCorrect { get; set; }
        public int BestStreak { get; set; }

        public Dictionary<string, LessonProgress> Lessons { get; set; }
        public Dictionary<string, TypingMistakeItem> TypingMistakes { get; set; }
        public List<GrammarMistake> GrammarMistakes { get; set; }
        public List<TypingRoundRecord> TypingHistory { get; set; }

        public StudioData()
        {
            Theme = "auto";
            LastLessonId = "L01";
            TypingMode = "zh2en";
            TypingScope = "L1";
            TypingCount = 10;
            TypingShowSlots = true;
            TypingAutoSpeak = true;
            TypingSoundEffect = false;
            TypingSyncWordBar = true;
            Lessons = new Dictionary<string, LessonProgress>(StringComparer.OrdinalIgnoreCase);
            TypingMistakes = new Dictionary<string, TypingMistakeItem>(StringComparer.OrdinalIgnoreCase);
            GrammarMistakes = new List<GrammarMistake>();
            TypingHistory = new List<TypingRoundRecord>();
        }
    }

    public class TypingRoundItemResult
    {
        public WordEntry Word { get; set; }
        public string Typed { get; set; }
        public bool Passed { get; set; }
        public bool UsedHint { get; set; }
    }
}
