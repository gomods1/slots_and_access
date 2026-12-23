using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace SlotsAndAccess.Core
{
    /// <summary>
    /// The mod's own strings: one keyed table per language, embedded from Lang/*.txt ("key = text",
    /// {0} placeholders, "\n" for a line break). The game's own language option (Unity Localization's selected locale)
    /// picks the table: en, de, fr, it, es, pt-br, ru, zh-hans, ja, ko. English fills gaps and logs the missing key once.
    /// Game text always comes from the game's own localization.
    /// </summary>
    internal static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Tables = new Dictionary<string, Dictionary<string, string>>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static void Init()
        {
            var asm = Assembly.GetExecutingAssembly();
            foreach (var res in asm.GetManifestResourceNames())
            {
                if (!res.EndsWith(".txt")) continue;
                string lang = res.Substring(0, res.Length - 4);
                lang = lang.Substring(lang.LastIndexOf('.') + 1).ToLowerInvariant();
                var table = new Dictionary<string, string>();
                using (var s = asm.GetManifestResourceStream(res))
                using (var r = new StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        table[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
                    }
                }
                Tables[lang] = table;
                Log.Info("Loaded " + table.Count + " mod strings for language " + lang);
            }
        }

        /// <summary>False until the game has applied its saved language: nothing localized may be spoken before that.</summary>
        public static bool Ready
        {
            get
            {
                var init = UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation;
                return init.IsDone && UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale != null
                    && Main.SettingsManager != null && Main.SettingsManager.Settings != null;
            }
        }

        /// <summary>The game's language code, or the player's override.</summary>
        public static string LangCode
        {
            get
            {
                string forced = ModConfig.LanguageOverride;
                if (!string.IsNullOrEmpty(forced) && forced != "auto") return forced;
                return Ready ? UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale.Identifier.Code.ToLowerInvariant() : "en";
            }
        }

        /// <summary>Chinese and Japanese end a sentence with their own full stop, without a space.</summary>
        public static bool FullWidth => LangCode == "zh-hans" || LangCode == "ja";

        public static System.Globalization.CultureInfo Culture => System.Globalization.CultureInfo.InvariantCulture;

        public static string T(string key, params object[] args)
        {
            string s = null;
            string lang = LangCode;
            if (Tables.TryGetValue(lang, out var t)) t.TryGetValue(key, out s);
            if (s == null && Tables.TryGetValue("en", out var en))
            {
                en.TryGetValue(key, out s);
                if (s != null && lang != "en" && Warned.Add(lang + ":" + key))
                    Log.Warn("String " + key + " missing in " + lang + "; using English.");
            }
            if (s == null)
            {
                if (Warned.Add("?:" + key)) Log.Warn("Missing string: " + key);
                return key;
            }
            if (args != null && args.Length > 0)
            {
                try { s = string.Format(s, args); }
                catch (FormatException) { Log.Warn("Bad format for string " + key); }
            }
            return s;
        }

        /// <summary>Count-aware lookup: "key_1" when n is 1 and that string exists, else "key".</summary>
        public static string N(string key, int n, params object[] more)
        {
            var args = new object[1 + (more?.Length ?? 0)];
            args[0] = n;
            if (more != null) Array.Copy(more, 0, args, 1, more.Length);
            return n == 1 && Has(key + "_1") ? T(key + "_1", args) : T(key, args);
        }

        /// <summary>Gendered lookup: "key_f" for a female subject when the current language has it (Spanish adjectives).</summary>
        public static string G(string key, bool female, params object[] args)
        {
            if (female && Tables.TryGetValue(LangCode, out var t) && t.ContainsKey(key + "_f")) return T(key + "_f", args);
            return T(key, args);
        }

        public static bool Has(string key)
        {
            if (Tables.TryGetValue(LangCode, out var t) && t.ContainsKey(key)) return true;
            return Tables.TryGetValue("en", out var en) && en.ContainsKey(key);
        }

        /// <summary>Every language table and its keys, for the release check.</summary>
        public static IEnumerable<KeyValuePair<string, Dictionary<string, string>>> AllTables => Tables;
    }
}
