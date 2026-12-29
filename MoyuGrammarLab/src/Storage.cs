using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Speech.Synthesis;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace MoyuGrammarLab
{
    public static class Storage
    {
        private const string ThemeRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string DataDir
        {
            get { return Path.Combine(BaseDir, "data"); }
        }

        public static string StudioDataPath
        {
            get { return Path.Combine(DataDir, "studio_data.json"); }
        }

        public static string LessonsPath
        {
            get { return Path.Combine(DataDir, "grammar_lessons.json"); }
        }

        public static string LocalWordsPath
        {
            get { return Path.Combine(DataDir, "words.tsv"); }
        }

        public static string LogPath
        {
            get { return Path.Combine(DataDir, "error.log"); }
        }

        public static string SiblingWordBarDir
        {
            get
            {
                try
                {
                    DirectoryInfo parent = Directory.GetParent(BaseDir.TrimEnd('\\', '/'));
                    if (parent != null)
                    {
                        string candidate = Path.Combine(parent.FullName, "MoyuWordBar");
                        if (Directory.Exists(candidate)) return candidate;
                    }
                }
                catch { }
                return null;
            }
        }

        public static string SiblingWordBarExe
        {
            get
            {
                string d = SiblingWordBarDir;
                if (string.IsNullOrEmpty(d)) return null;
                string exe = Path.Combine(d, "MoyuWordBar.exe");
                return File.Exists(exe) ? exe : null;
            }
        }

        public static string SiblingWordBarDataDir
        {
            get
            {
                string d = SiblingWordBarDir;
                if (string.IsNullOrEmpty(d)) return null;
                string dd = Path.Combine(d, "data");
                return Directory.Exists(dd) ? dd : null;
            }
        }

        public static bool HasWordBarConnection
        {
            get { return !string.IsNullOrEmpty(SiblingWordBarDataDir); }
        }

        public static void EnsureDataDir()
        {
            if (!Directory.Exists(DataDir)) Directory.CreateDirectory(DataDir);
        }

        public static void LogError(string context, Exception ex)
        {
            try
            {
                EnsureDataDir();
                string line = string.Format("[{0}] {1}: {2}{3}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    context,
                    ex != null ? ex.ToString() : "(null)",
                    Environment.NewLine);
                File.AppendAllText(LogPath, line, Utf8NoBom);
            }
            catch { }
        }

        public static bool IsWindowsLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ThemeRegPath, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val == null) val = key.GetValue("SystemUsesLightTheme");
                        if (val != null) return Convert.ToInt32(val) != 0;
                    }
                }
            }
            catch { }
            return false;
        }

        private static void WriteAtomic(string path, string content)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, content, Utf8NoBom);
            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        private static string ReadEmbeddedResource(string name)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(name))
                {
                    if (s == null) return null;
                    using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                    {
                        return sr.ReadToEnd();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("ReadEmbeddedResource:" + name, ex);
                return null;
            }
        }

        public static List<GrammarLesson> LoadLessons()
        {
            string json = null;
            try
            {
                if (File.Exists(LessonsPath)) json = File.ReadAllText(LessonsPath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                LogError("LoadLessonsFile", ex);
            }

            if (string.IsNullOrEmpty(json)) json = ReadEmbeddedResource("grammar_lessons.json");
            if (string.IsNullOrEmpty(json)) return new List<GrammarLesson>();

            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                List<GrammarLesson> list = ser.Deserialize<List<GrammarLesson>>(json);
                return list ?? new List<GrammarLesson>();
            }
            catch (Exception ex)
            {
                LogError("DeserializeLessons", ex);
                return new List<GrammarLesson>();
            }
        }

        public static StudioData LoadStudioData()
        {
            EnsureDataDir();
            try
            {
                if (File.Exists(StudioDataPath))
                {
                    string json = File.ReadAllText(StudioDataPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    StudioData data = ser.Deserialize<StudioData>(json);
                    if (data != null)
                    {
                        if (data.Lessons == null) data.Lessons = new Dictionary<string, LessonProgress>(StringComparer.OrdinalIgnoreCase);
                        else
                        {
                            Dictionary<string, LessonProgress> fixL = new Dictionary<string, LessonProgress>(StringComparer.OrdinalIgnoreCase);
                            foreach (KeyValuePair<string, LessonProgress> kv in data.Lessons) fixL[kv.Key] = kv.Value;
                            data.Lessons = fixL;
                        }
                        if (data.TypingMistakes == null) data.TypingMistakes = new Dictionary<string, TypingMistakeItem>(StringComparer.OrdinalIgnoreCase);
                        else
                        {
                            Dictionary<string, TypingMistakeItem> fixM = new Dictionary<string, TypingMistakeItem>(StringComparer.OrdinalIgnoreCase);
                            foreach (KeyValuePair<string, TypingMistakeItem> kv in data.TypingMistakes) fixM[kv.Key] = kv.Value;
                            data.TypingMistakes = fixM;
                        }
                        if (data.GrammarMistakes == null) data.GrammarMistakes = new List<GrammarMistake>();
                        if (data.TypingHistory == null) data.TypingHistory = new List<TypingRoundRecord>();
                        if (string.IsNullOrEmpty(data.Theme)) data.Theme = "auto";
                        if (string.IsNullOrEmpty(data.LastLessonId)) data.LastLessonId = "L01";
                        if (string.IsNullOrEmpty(data.TypingMode)) data.TypingMode = "zh2en";
                        if (string.IsNullOrEmpty(data.TypingScope)) data.TypingScope = "L1";
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("LoadStudioData", ex);
            }
            return new StudioData();
        }

        public static void SaveStudioData(StudioData data)
        {
            EnsureDataDir();
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                string json = ser.Serialize(data);
                WriteAtomic(StudioDataPath, json);
            }
            catch (Exception ex)
            {
                LogError("SaveStudioData", ex);
            }
        }

        public static List<WordEntry> LoadWords()
        {
            List<WordEntry> result = new List<WordEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string builtin = null;
            string wbData = SiblingWordBarDataDir;
            if (!string.IsNullOrEmpty(wbData))
            {
                string wbWords = Path.Combine(wbData, "words.tsv");
                if (File.Exists(wbWords))
                {
                    try { builtin = File.ReadAllText(wbWords, Encoding.UTF8); } catch { }
                }
            }
            if (string.IsNullOrEmpty(builtin) && File.Exists(LocalWordsPath))
            {
                try { builtin = File.ReadAllText(LocalWordsPath, Encoding.UTF8); } catch { }
            }
            if (string.IsNullOrEmpty(builtin))
            {
                builtin = ReadEmbeddedResource("words.tsv");
            }
            if (!string.IsNullOrEmpty(builtin))
            {
                ParseWords(builtin, false, result, seen);
            }

            if (!string.IsNullOrEmpty(wbData))
            {
                string wbCustom = Path.Combine(wbData, "custom_words.tsv");
                if (File.Exists(wbCustom))
                {
                    try { ParseWords(File.ReadAllText(wbCustom, Encoding.UTF8), true, result, seen); } catch { }
                }
            }
            string localCustom = Path.Combine(DataDir, "custom_words.tsv");
            if (File.Exists(localCustom))
            {
                try { ParseWords(File.ReadAllText(localCustom, Encoding.UTF8), true, result, seen); } catch { }
            }
            return result;
        }

        private static void ParseWords(string content, bool isCustom, List<WordEntry> target, HashSet<string> seen)
        {
            using (StringReader sr = new StringReader(content))
            {
                string line;
                int lineNo = 0;
                while ((line = sr.ReadLine()) != null)
                {
                    lineNo++;
                    string t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("#")) continue;
                    if (lineNo == 1 && t[0] == '\uFEFF') t = t.Substring(1).Trim();

                    string[] cols = line.Split('\t');
                    if (cols.Length < 2) continue;
                    if (lineNo == 1 && (cols[0].Trim().ToLowerInvariant() == "level" || cols[0].Trim().ToLowerInvariant() == "word")) continue;

                    WordEntry e = new WordEntry();
                    e.IsCustom = isCustom;
                    if (cols.Length >= 8)
                    {
                        e.Level = cols[0].Trim().ToUpperInvariant();
                        e.Word = cols[1].Trim();
                        e.Ipa = cols[2].Trim();
                        e.Syllable = cols[3].Trim();
                        e.Pos = cols[4].Trim();
                        e.Meaning = cols[5].Trim();
                        e.Example = cols[6].Trim();
                        e.ExampleZh = cols[7].Trim();
                    }
                    else
                    {
                        e.Level = isCustom ? "CUSTOM" : "L1";
                        e.Word = cols[0].Trim();
                        e.Meaning = cols[cols.Length >= 3 ? 2 : 1].Trim();
                        if (cols.Length >= 3) e.Ipa = cols[1].Trim();
                    }

                    if (string.IsNullOrEmpty(e.Word)) continue;
                    string key = e.Word.ToLowerInvariant();
                    if (seen.Contains(key)) continue;
                    e.Id = key;
                    seen.Add(key);
                    target.Add(e);
                }
            }
        }

        public static WordBarState LoadWordBarState()
        {
            string wbData = SiblingWordBarDataDir;
            if (string.IsNullOrEmpty(wbData)) return new WordBarState();
            string path = Path.Combine(wbData, "progress.json");
            if (!File.Exists(path)) return new WordBarState();
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                WordBarState st = ser.Deserialize<WordBarState>(json);
                if (st != null)
                {
                    Dictionary<string, WordProgress> fixedMap = new Dictionary<string, WordProgress>(StringComparer.OrdinalIgnoreCase);
                    if (st.Progress != null)
                    {
                        foreach (KeyValuePair<string, WordProgress> kv in st.Progress)
                        {
                            if (kv.Value != null)
                            {
                                kv.Value.WordId = kv.Key;
                                fixedMap[kv.Key] = kv.Value;
                            }
                        }
                    }
                    st.Progress = fixedMap;
                    st.EnsureToday();
                    return st;
                }
            }
            catch (Exception ex)
            {
                LogError("LoadWordBarState", ex);
            }
            return new WordBarState();
        }

        public static bool SyncTypingResultsToWordBar(List<TypingRoundItemResult> results)
        {
            string wbData = SiblingWordBarDataDir;
            if (string.IsNullOrEmpty(wbData) || results == null || results.Count == 0) return false;

            try
            {
                WordBarState st = LoadWordBarState();
                st.EnsureToday();
                long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                string today = DateTime.Now.ToString("yyyy-MM-dd");

                for (int i = 0; i < results.Count; i++)
                {
                    TypingRoundItemResult r = results[i];
                    if (r == null || r.Word == null) continue;
                    string id = r.Word.Id;
                    WordProgress p;
                    if (!st.Progress.TryGetValue(id, out p) || p == null)
                    {
                        p = new WordProgress { WordId = id, Status = "new", Weight = 1.0 };
                        st.Progress[id] = p;
                    }
                    bool wasNew = p.Status == "new";
                    p.SeenCount++;
                    p.LastReviewedAtUtc = now;

                    if (r.Passed && !r.UsedHint)
                    {
                        p.KnownCount++;
                        p.Streak++;
                        p.Weight = Math.Max(0.4, p.Weight * 0.72);
                        double hours = p.Streak == 1 ? 24 : (p.Streak == 2 ? 72 : (p.Streak == 3 ? 168 : 336));
                        p.IntervalHours = hours;
                        p.DueAtUtc = now + (long)(hours * 3600);
                        p.Status = p.Streak >= 3 ? "mastered" : "learning";
                    }
                    else
                    {
                        p.UnknownCount++;
                        p.Streak = 0;
                        p.Status = "learning";
                        p.IntervalHours = 0.03;
                        p.DueAtUtc = now + 90;
                        p.Weight = Math.Min(10.0, p.Weight + 1.5);
                    }

                    st.DailyReviewedCount++;
                    st.TotalReviews++;
                    if (wasNew) st.DailyNewCount++;
                }

                if (st.LastStudyDate != today)
                {
                    string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
                    st.DailyStreakDays = (st.LastStudyDate == yesterday) ? Math.Max(1, st.DailyStreakDays + 1) : 1;
                    st.LastStudyDate = today;
                }

                string path = Path.Combine(wbData, "progress.json");
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                WriteAtomic(path, ser.Serialize(st));
                return true;
            }
            catch (Exception ex)
            {
                LogError("SyncTypingResultsToWordBar", ex);
                return false;
            }
        }
    }

    public static class SpeechHelper
    {
        private static SpeechSynthesizer _synth;
        private static bool _tried = false;
        private static bool _ok = false;

        private static void Init()
        {
            if (_tried) return;
            _tried = true;
            try
            {
                _synth = new SpeechSynthesizer();
                _synth.Rate = -1;
                _synth.Volume = 95;
                string pick = null;
                foreach (InstalledVoice v in _synth.GetInstalledVoices())
                {
                    if (!v.Enabled) continue;
                    string c = v.VoiceInfo.Culture != null ? v.VoiceInfo.Culture.Name : "";
                    if (string.Equals(c, "en-US", StringComparison.OrdinalIgnoreCase))
                    {
                        pick = v.VoiceInfo.Name;
                        break;
                    }
                    if (c.StartsWith("en-", StringComparison.OrdinalIgnoreCase) && pick == null)
                    {
                        pick = v.VoiceInfo.Name;
                    }
                }
                if (!string.IsNullOrEmpty(pick)) _synth.SelectVoice(pick);
                _synth.SetOutputToDefaultAudioDevice();
                _ok = true;
            }
            catch (Exception ex)
            {
                _ok = false;
                Storage.LogError("SpeechHelper.Init", ex);
            }
        }

        public static void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            Init();
            if (!_ok || _synth == null) return;
            try
            {
                _synth.SpeakAsyncCancelAll();
                _synth.SpeakAsync(text);
            }
            catch { }
        }

        public static void Dispose()
        {
            try
            {
                if (_synth != null)
                {
                    _synth.SpeakAsyncCancelAll();
                    _synth.Dispose();
                    _synth = null;
                }
            }
            catch { }
        }
    }
}
