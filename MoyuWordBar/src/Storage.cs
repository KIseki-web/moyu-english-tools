using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace MoyuWordBar
{
    public static class Storage
    {
        private const string AutoStartRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "MoyuWordBar";
        private const string ThemeRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly Encoding Utf8WithBom = new UTF8Encoding(true);

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string DataDir
        {
            get { return Path.Combine(BaseDir, "data"); }
        }

        public static string BuiltinWordsPath
        {
            get { return Path.Combine(DataDir, "words.tsv"); }
        }

        public static string CustomWordsPath
        {
            get { return Path.Combine(DataDir, "custom_words.tsv"); }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(DataDir, "settings.json"); }
        }

        public static string ProgressPath
        {
            get { return Path.Combine(DataDir, "progress.json"); }
        }

        public static string LogPath
        {
            get { return Path.Combine(DataDir, "error.log"); }
        }

        public static void EnsureDataDir()
        {
            if (!Directory.Exists(DataDir))
            {
                Directory.CreateDirectory(DataDir);
            }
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
            catch
            {
            }
        }

        public static AppSettings LoadSettings()
        {
            EnsureDataDir();
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    AppSettings loaded = ser.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        NormalizeSettings(loaded);
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("LoadSettings", ex);
            }
            return new AppSettings();
        }

        private static void NormalizeSettings(AppSettings s)
        {
            if (string.IsNullOrEmpty(s.ActiveScope)) s.ActiveScope = WordLevel.L1;
            if (string.IsNullOrEmpty(s.DockEdge)) s.DockEdge = "bottom";
            if (string.IsNullOrEmpty(s.HorizontalAlign)) s.HorizontalAlign = "right";
            if (string.IsNullOrEmpty(s.BarWidthMode)) s.BarWidthMode = "auto";
            if (s.BarFixedWidth < 280) s.BarFixedWidth = 480;
            if (s.BarHeight < 26 || s.BarHeight > 42) s.BarHeight = 30;
            if (s.Opacity < 0.35 || s.Opacity > 1.0) s.Opacity = 0.92;
            if (s.FontSize < 11 || s.FontSize > 16) s.FontSize = 12.5;
            if (string.IsNullOrEmpty(s.Theme)) s.Theme = "auto";
            if (s.DailyTarget < 5 || s.DailyTarget > 500) s.DailyTarget = 20;
            if (s.BossKey == null) s.BossKey = "Ctrl+Alt+Q";
        }

        public static void SaveSettings(AppSettings settings)
        {
            EnsureDataDir();
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(settings);
                WriteAtomic(SettingsPath, json, Utf8NoBom);
            }
            catch (Exception ex)
            {
                LogError("SaveSettings", ex);
            }
        }

        public static AppState LoadState()
        {
            EnsureDataDir();
            try
            {
                if (File.Exists(ProgressPath))
                {
                    string json = File.ReadAllText(ProgressPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue;
                    AppState loaded = ser.Deserialize<AppState>(json);
                    if (loaded != null)
                    {
                        Dictionary<string, WordProgress> fixedMap =
                            new Dictionary<string, WordProgress>(StringComparer.OrdinalIgnoreCase);
                        if (loaded.Progress != null)
                        {
                            foreach (KeyValuePair<string, WordProgress> kv in loaded.Progress)
                            {
                                if (kv.Value != null)
                                {
                                    kv.Value.WordId = kv.Key;
                                    fixedMap[kv.Key] = kv.Value;
                                }
                            }
                        }
                        loaded.Progress = fixedMap;
                        loaded.EnsureToday();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("LoadState", ex);
            }
            return new AppState();
        }

        public static void SaveState(AppState state)
        {
            EnsureDataDir();
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                string json = ser.Serialize(state);
                WriteAtomic(ProgressPath, json, Utf8NoBom);
            }
            catch (Exception ex)
            {
                LogError("SaveState", ex);
            }
        }

        private static void WriteAtomic(string path, string content, Encoding encoding)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, content, encoding);
            if (File.Exists(path))
            {
                File.Replace(tmp, path, null);
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        public static List<WordEntry> LoadAllWords()
        {
            EnsureDataDir();
            List<WordEntry> result = new List<WordEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string builtinContent = null;
            if (File.Exists(BuiltinWordsPath))
            {
                try
                {
                    builtinContent = File.ReadAllText(BuiltinWordsPath, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    LogError("LoadBuiltinFile", ex);
                }
            }

            if (string.IsNullOrEmpty(builtinContent))
            {
                builtinContent = ReadEmbeddedResource("words.tsv");
            }

            if (!string.IsNullOrEmpty(builtinContent))
            {
                ParseWordContent(builtinContent, false, result, seen);
            }

            if (File.Exists(CustomWordsPath))
            {
                try
                {
                    string customContent = File.ReadAllText(CustomWordsPath, Encoding.UTF8);
                    ParseWordContent(customContent, true, result, seen);
                }
                catch (Exception ex)
                {
                    LogError("LoadCustomWords", ex);
                }
            }

            return result;
        }

        private static string ReadEmbeddedResource(string resourceName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(resourceName))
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
                LogError("ReadEmbeddedResource", ex);
                return null;
            }
        }

        private static void ParseWordContent(string content, bool isCustom, List<WordEntry> target, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(content)) return;
            using (StringReader sr = new StringReader(content))
            {
                string line;
                int lineNo = 0;
                while ((line = sr.ReadLine()) != null)
                {
                    lineNo++;
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#")) continue;

                    // Strip UTF-8 BOM if present on line 1
                    if (lineNo == 1 && trimmed.Length > 0 && trimmed[0] == '\uFEFF')
                    {
                        trimmed = trimmed.Substring(1).Trim();
                    }

                    bool hasTab = trimmed.IndexOf('\t') >= 0;
                    List<string> cols = hasTab
                        ? SplitByTab(line)
                        : SplitCsvLine(trimmed);

                    if (cols.Count < 2) continue;

                    // Skip header line
                    string firstLower = cols[0].Trim().ToLowerInvariant();
                    string secondLower = cols[1].Trim().ToLowerInvariant();
                    if (lineNo == 1 && (firstLower == "level" || firstLower == "word" || firstLower == "级别" || firstLower == "单词" || secondLower == "word"))
                    {
                        continue;
                    }

                    WordEntry entry = BuildEntryFromColumns(cols, isCustom);
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Word)) continue;

                    string key = entry.Word.Trim().ToLowerInvariant();
                    if (seen.Contains(key))
                    {
                        // Allow custom word to override metadata while keeping unique id
                        if (isCustom)
                        {
                            for (int i = 0; i < target.Count; i++)
                            {
                                if (string.Equals(target[i].Id, key, StringComparison.OrdinalIgnoreCase))
                                {
                                    target[i].IsCustom = true;
                                    if (!string.IsNullOrEmpty(entry.Meaning)) target[i].Meaning = entry.Meaning;
                                    if (!string.IsNullOrEmpty(entry.Ipa)) target[i].Ipa = entry.Ipa;
                                    if (!string.IsNullOrEmpty(entry.Example)) target[i].Example = entry.Example;
                                    if (!string.IsNullOrEmpty(entry.ExampleZh)) target[i].ExampleZh = entry.ExampleZh;
                                    break;
                                }
                            }
                        }
                        continue;
                    }

                    entry.Id = key;
                    seen.Add(key);
                    target.Add(entry);
                }
            }
        }

        private static WordEntry BuildEntryFromColumns(List<string> cols, bool isCustom)
        {
            WordEntry e = new WordEntry();
            e.IsCustom = isCustom;

            if (cols.Count >= 8)
            {
                e.Level = Clean(cols[0]).ToUpperInvariant();
                if (e.Level != WordLevel.L1 && e.Level != WordLevel.L2 && e.Level != WordLevel.L3 && e.Level != WordLevel.Custom)
                {
                    e.Level = isCustom ? WordLevel.Custom : WordLevel.L1;
                }
                e.Word = Clean(cols[1]);
                e.Ipa = Clean(cols[2]);
                e.Syllable = Clean(cols[3]);
                e.Pos = Clean(cols[4]);
                e.Meaning = Clean(cols[5]);
                e.Example = Clean(cols[6]);
                e.ExampleZh = Clean(cols[7]);
            }
            else if (cols.Count == 5)
            {
                e.Level = isCustom ? WordLevel.Custom : WordLevel.L1;
                e.Word = Clean(cols[0]);
                e.Ipa = Clean(cols[1]);
                e.Meaning = Clean(cols[2]);
                e.Example = Clean(cols[3]);
                e.ExampleZh = Clean(cols[4]);
            }
            else if (cols.Count == 4)
            {
                e.Level = isCustom ? WordLevel.Custom : WordLevel.L1;
                e.Word = Clean(cols[0]);
                e.Ipa = Clean(cols[1]);
                e.Meaning = Clean(cols[2]);
                e.Example = Clean(cols[3]);
            }
            else if (cols.Count == 3)
            {
                e.Level = isCustom ? WordLevel.Custom : WordLevel.L1;
                e.Word = Clean(cols[0]);
                e.Ipa = Clean(cols[1]);
                e.Meaning = Clean(cols[2]);
            }
            else
            {
                e.Level = isCustom ? WordLevel.Custom : WordLevel.L1;
                e.Word = Clean(cols[0]);
                e.Meaning = Clean(cols[1]);
            }

            return e;
        }

        private static string Clean(string s)
        {
            return s == null ? "" : s.Trim();
        }

        private static List<string> SplitByTab(string line)
        {
            string[] parts = line.Split('\t');
            List<string> list = new List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                list.Add(parts[i]);
            }
            return list;
        }

        private static List<string> SplitCsvLine(string line)
        {
            List<string> result = new List<string>();
            StringBuilder sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if ((c == ',' || c == '，') && !inQuotes)
                {
                    result.Add(sb.ToString());
                    sb.Length = 0;
                }
                else
                {
                    sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result;
        }

        public static int ImportCustomWords(string filePath)
        {
            EnsureDataDir();
            string text = ReadTextAutoEncoding(filePath);
            List<WordEntry> parsed = new List<WordEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            ParseWordContent(text, true, parsed, seen);

            if (parsed.Count == 0) return 0;

            Dictionary<string, WordEntry> merged = new Dictionary<string, WordEntry>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(CustomWordsPath))
            {
                string existing = File.ReadAllText(CustomWordsPath, Encoding.UTF8);
                List<WordEntry> existingList = new List<WordEntry>();
                HashSet<string> exSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                ParseWordContent(existing, true, existingList, exSeen);
                for (int i = 0; i < existingList.Count; i++)
                {
                    merged[existingList[i].Word.ToLowerInvariant()] = existingList[i];
                }
            }

            for (int i = 0; i < parsed.Count; i++)
            {
                WordEntry e = parsed[i];
                e.Level = WordLevel.Custom;
                e.IsCustom = true;
                merged[e.Word.ToLowerInvariant()] = e;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("level\tword\tipa\tsyllable\tpos\tmeaning\texample\texample_zh");
            foreach (KeyValuePair<string, WordEntry> kv in merged)
            {
                WordEntry e = kv.Value;
                sb.AppendFormat("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}{8}",
                    WordLevel.Custom,
                    SanitizeTsv(e.Word),
                    SanitizeTsv(e.Ipa),
                    SanitizeTsv(e.Syllable),
                    SanitizeTsv(e.Pos),
                    SanitizeTsv(e.Meaning),
                    SanitizeTsv(e.Example),
                    SanitizeTsv(e.ExampleZh),
                    Environment.NewLine);
            }
            WriteAtomic(CustomWordsPath, sb.ToString(), Utf8NoBom);
            return parsed.Count;
        }

        private static string ReadTextAutoEncoding(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            }
            try
            {
                UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
                return strictUtf8.GetString(bytes);
            }
            catch
            {
                return Encoding.Default.GetString(bytes);
            }
        }

        private static string SanitizeTsv(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        public static void ExportProgressCsv(string filePath, List<WordEntry> words, AppState state)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("级别,单词,音标,释义,状态,已看次数,认识次数,不认识次数,连对次数,例句,例句中文");
            for (int i = 0; i < words.Count; i++)
            {
                WordEntry w = words[i];
                WordProgress p;
                if (!state.Progress.TryGetValue(w.Id, out p))
                {
                    p = new WordProgress();
                }
                sb.AppendFormat("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10}{11}",
                    CsvEsc(w.Level),
                    CsvEsc(w.Word),
                    CsvEsc(w.Ipa),
                    CsvEsc(w.Meaning),
                    CsvEsc(WordStatus.ToDisplay(p.Status)),
                    p.SeenCount,
                    p.KnownCount,
                    p.UnknownCount,
                    p.Streak,
                    CsvEsc(w.Example),
                    CsvEsc(w.ExampleZh),
                    Environment.NewLine);
            }
            File.WriteAllText(filePath, sb.ToString(), Utf8WithBom);
        }

        private static string CsvEsc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0)
            {
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            }
            return s;
        }

        public static bool IsWindowsLightTaskbar()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ThemeRegPath, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("SystemUsesLightTheme");
                        if (val != null)
                        {
                            return Convert.ToInt32(val) != 0;
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static void SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exePath = Assembly.GetExecutingAssembly().Location;
                        key.SetValue(AutoStartValueName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        if (key.GetValue(AutoStartValueName) != null)
                        {
                            key.DeleteValue(AutoStartValueName, false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("SetAutoStart", ex);
            }
        }
    }
}
