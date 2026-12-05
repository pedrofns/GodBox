using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WorldfallAIChat
{
    /// <summary>
    /// v0.8.4 (multilanguage), pure: every WorldBox language code -> the language the NPCs answer in, the strong
    /// "reply ONLY in X" rule for non-English/non-Portuguese prompts, yes/no words per language, and the mod's UI
    /// strings (tables in Lang084Ui.cs, keyed by the English text; English is the fallback).
    /// </summary>
    public static class Lang084
    {
        /// <summary>WorldBox's language codes (Settings > Language), with the English and native names.</summary>
        public static readonly string[][] Table =
        {
            new[] { "en", "English", "English" },
            new[] { "br", "Brazilian Portuguese", "Português do Brasil" },
            new[] { "pt", "Portuguese", "Português" },
            new[] { "es", "Spanish", "Español" },
            new[] { "de", "German", "Deutsch" },
            new[] { "fr", "French", "Français" },
            new[] { "ru", "Russian", "Русский" },
            new[] { "cz", "Simplified Chinese", "简体中文" },
            new[] { "ch", "Traditional Chinese", "繁體中文" },
            new[] { "ja", "Japanese", "日本語" },
            new[] { "ko", "Korean", "한국어" },
            new[] { "pl", "Polish", "Polski" },
            new[] { "it", "Italian", "Italiano" },
            new[] { "ua", "Ukrainian", "Українська" },
            new[] { "by", "Belarusian", "Беларуская" },
            new[] { "th", "Thai", "ไทย" },
            new[] { "vn", "Vietnamese", "Tiếng Việt" },
            new[] { "ro", "Romanian", "Română" },
            new[] { "hr", "Croatian", "Hrvatski" },
            new[] { "tr", "Turkish", "Türkçe" },
            new[] { "gr", "Greek", "Ελληνικά" },
            new[] { "ka", "Georgian", "ქართული" },
            new[] { "sk", "Slovak", "Slovenčina" },
            new[] { "cs", "Czech", "Čeština" },
            new[] { "hu", "Hungarian", "Magyar" },
            new[] { "nl", "Dutch", "Nederlands" },
            new[] { "id", "Indonesian", "Bahasa Indonesia" },
            new[] { "sv", "Swedish", "Svenska" },
            new[] { "no", "Norwegian", "Norsk" },
            new[] { "da", "Danish", "Dansk" },
            new[] { "fn", "Finnish", "Suomi" },
            new[] { "fa", "Persian", "فارسی" },
            new[] { "ar", "Arabic", "العربية" },
            new[] { "he", "Hebrew", "עברית" },
            new[] { "ph", "Tagalog (Filipino)", "Tagalog" },
            new[] { "hi", "Hindi", "हिन्दी" },
            new[] { "lb", "Luxembourgish", "Lëtzebuergesch" },
            new[] { "lt", "Lithuanian", "Lietuvių" },
        };

        /// <summary>Codes with a translated mod UI (besides en/pt/br).</summary>
        public static readonly string[] UiCodes = { "es", "de", "fr", "ru", "cz", "ch" };

        static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "zh", "cz" }, { "zh-hans", "cz" }, { "zh-cn", "cz" }, { "zh_cn", "cz" }, { "cn", "cz" }, { "chs", "cz" },
            { "zh-hant", "ch" }, { "zh-tw", "ch" }, { "zh_tw", "ch" }, { "zh-hk", "ch" }, { "tw", "ch" }, { "cht", "ch" },
            { "pt-br", "br" }, { "pt_br", "br" }, { "pt-pt", "pt" }, { "uk", "ua" }, { "be", "by" }, { "vi", "vn" }, { "el", "gr" },
            { "fi", "fn" }, { "tl", "ph" }, { "fil", "ph" }, { "nb", "no" }, { "nn", "no" }, { "jp", "ja" }, { "kr", "ko" },
            { "es-es", "es" }, { "es-mx", "es" }, { "de-de", "de" }, { "fr-fr", "fr" }, { "ru-ru", "ru" }, { "en-us", "en" }, { "en-gb", "en" },
        };

        static string[] Row(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            string c = code.Trim().ToLowerInvariant();
            if (Aliases.TryGetValue(c, out var a)) c = a;
            foreach (var r in Table) if (r[0] == c) return r;
            return null;
        }

        /// <summary>Normalised WorldBox code ("zh-Hans" -> "cz"), or null when unknown.</summary>
        public static string Normalize(string code) => Row(code)?[0];

        /// <summary>The language name the model is told to answer in, e.g. "Spanish (Español)"; "English" for en; null when unknown.</summary>
        public static string Name(string code)
        {
            var r = Row(code); if (r == null) return null;
            if (r[0] == "en") return "English";
            if (r[0] == "br" || r[0] == "pt") return "português do Brasil";
            return r[1] + " (" + r[2] + ")";
        }

        /// <summary>The code for a reply_language name or code ("Spanish", "Español", "Spanish (Español)", "es"); null when unknown.</summary>
        public static string CodeForName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            string n = name.Trim();
            if (SafetyRules083.IsPtName(n)) return "br";
            var byCode = Row(n); if (byCode != null) return byCode[0];
            string head = n; int p = n.IndexOf('('); if (p > 0) head = n.Substring(0, p).Trim();
            foreach (var r in Table)
                if (string.Equals(r[1], head, StringComparison.OrdinalIgnoreCase) || string.Equals(r[2], head, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r[1], n, StringComparison.OrdinalIgnoreCase) || string.Equals(r[2], n, StringComparison.OrdinalIgnoreCase)) return r[0];
            if (head.Equals("Chinese", StringComparison.OrdinalIgnoreCase) || head == "中文") return "cz";
            return null;
        }

        /// <summary>The UI table to use for a game code: one of UiCodes, "pt" for br/pt, else "en".</summary>
        public static string UiCode(string code)
        {
            string c = Normalize(code);
            if (c == "br" || c == "pt") return "pt";
            return c != null && UiCodes.Contains(c) ? c : "en";
        }

        /// <summary>reply_language "game" -> the game's language name (any WorldBox language; English when unknown);
        /// "auto"/empty -> null; any other text is kept as the player wrote it.</summary>
        public static string ResolveReplyLanguage(string setting, string gameCode)
        {
            if (SafetyRules083.IsAutoSetting(setting)) return null;
            if (SafetyRules083.IsGameSetting(setting)) return SafetyRules083.IsPtCode(gameCode) ? "português do Brasil" : (Name(gameCode) ?? "English");
            return setting.Trim();
        }

        /// <summary>True when the language name is English (or empty).</summary>
        public static bool IsEnglish(string name) => string.IsNullOrWhiteSpace(name) || CodeForName(name) == "en" || name.Trim().Equals("English", StringComparison.OrdinalIgnoreCase);

        /// <summary>The strong rule for a non-English, non-Portuguese reply language (the prompt itself stays in English); null for English/Portuguese.</summary>
        public static string ReplyRule(string name)
        {
            if (IsEnglish(name) || SafetyRules083.IsPtName(name)) return null;
            return "LANGUAGE: reply ONLY in " + name + ". Every word you write must be in " + name + ", even though these instructions and the data are in English. " +
                   "Keep the names of people, cities, kingdoms, wars and gods exactly as written." + ScriptNote(CodeForName(name));
        }

        /// <summary>The short last reminder (just before the player's words) for a non-English, non-Portuguese language; null otherwise.</summary>
        public static string LastLine(string name)
        {
            if (IsEnglish(name) || SafetyRules083.IsPtName(name)) return null;
            return "LANGUAGE: reply ONLY in " + name + "." + ScriptNote(CodeForName(name));
        }

        static string ScriptNote(string code)
        {
            switch (code)
            {
                case "cz": return " Use simplified Chinese characters only.";
                case "ch": return " Use traditional Chinese characters only.";
                case "ru": case "ua": case "by": return " Use the Cyrillic alphabet.";
                default: return "";
            }
        }

        // ---- yes / no in the game's language (only for that language, so "ja" never confirms in Portuguese) ----
        static readonly Dictionary<string, Regex> YesRx = new Dictionary<string, Regex>
        {
            { "es", new Regex(@"^\W*(si|claro|vale|de acuerdo|hazlo|acepto|confirmo|por supuesto)\b", RegexOptions.CultureInvariant) },
            { "de", new Regex(@"^\W*(ja|jawohl|klar|genau|einverstanden|mach es|tu es|bestatige|natürlich|naturlich)\b", RegexOptions.CultureInvariant) },
            { "fr", new Regex(@"^\W*(oui|d'accord|daccord|bien sur|vas-y|fais-le|je confirme|confirme|entendu)\b", RegexOptions.CultureInvariant) },
            { "ru", new Regex(@"^\W*(да|конечно|согласен|согласна|подтверждаю|делай)(?!\w)", RegexOptions.CultureInvariant) },
            { "cz", new Regex(@"^\W*(是|好|对|行|可以|确认|同意|没问题)", RegexOptions.CultureInvariant) },
            { "ch", new Regex(@"^\W*(是|好|對|行|可以|確認|同意|沒問題)", RegexOptions.CultureInvariant) },
        };
        static readonly Dictionary<string, Regex> NoRx = new Dictionary<string, Regex>
        {
            { "es", new Regex(@"^\W*(no|nunca|cancela|cancelar|mejor no|olvidalo)\b", RegexOptions.CultureInvariant) },
            { "de", new Regex(@"^\W*(nein|nie|abbrechen|lieber nicht|vergiss es)\b", RegexOptions.CultureInvariant) },
            { "fr", new Regex(@"^\W*(non|jamais|annule|annuler|laisse tomber)\b", RegexOptions.CultureInvariant) },
            { "ru", new Regex(@"^\W*(нет|никогда|отмена|отменить|не надо)(?!\w)", RegexOptions.CultureInvariant) },
            { "cz", new Regex(@"^\W*(不|否|取消|算了|别)", RegexOptions.CultureInvariant) },
            { "ch", new Regex(@"^\W*(不|否|取消|算了|別)", RegexOptions.CultureInvariant) },
        };

        /// <summary>A folded (lower-case, accents removed) player answer is a plain yes in the game language.</summary>
        public static bool IsYes(string code, string folded)
        {
            string c = UiCode(code);
            return folded != null && YesRx.TryGetValue(c, out var y) && y.IsMatch(folded) && !IsNo(code, folded);
        }

        public static bool IsNo(string code, string folded)
        {
            string c = UiCode(code);
            return folded != null && NoRx.TryGetValue(c, out var n) && n.IsMatch(folded);
        }

        /// <summary>The mod's UI text in the game's language: translated table for es/de/fr/ru/cz/ch, else the English text.</summary>
        public static string Ui(string code, string en)
        {
            if (en == null) return null;
            string c = UiCode(code);
            if (c == "en" || c == "pt") return en;
            var t = Lang084Ui.For(c);
            return t != null && t.TryGetValue(en, out var s) && !string.IsNullOrEmpty(s) ? s : en;
        }

        /// <summary>True when the UI table of <paramref name="code"/> has a translation for this English text.</summary>
        public static bool Has(string code, string en)
        {
            var t = Lang084Ui.For(UiCode(code));
            return t != null && en != null && t.ContainsKey(en);
        }
    }
}
