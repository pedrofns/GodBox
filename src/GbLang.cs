using System;
using NeoModLoader.General;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3: the mod's own UI language follows WorldBox's chosen language (never Worldfall's setting).
    /// v0.8.4 (multilanguage): Portuguese ("br"/"pt"), English, and translated tables for Spanish, German, French,
    /// Russian and Chinese (game codes "cz" = Simplified, "ch" = Traditional); any other language falls back to English.</summary>
    public static class GbLang
    {
        /// <summary>The game's current language code ("en", "br", "es", "cz"...), or null when the game is not ready.</summary>
        public static string GameCode()
        {
            try { var l = LocalizedTextManager.instance?.language; if (!string.IsNullOrEmpty(l) && l != "not_set") return l; } catch { }
            try { var id = LocalizedTextManager.current_language?.id; if (!string.IsNullOrEmpty(id)) return id; } catch { }
            return null;
        }

        /// <summary>The game runs in Portuguese.</summary>
        public static bool IsPt => SafetyRules083.IsPtCode(GameCode());

        /// <summary>The UI table in use: "pt", "en", "es", "de", "fr", "ru", "cz" or "ch".</summary>
        public static string UiCode => Lang084.UiCode(GameCode());

        /// <summary>UI text in the game's language (the English text is the key of the translation tables).</summary>
        public static string T(string pt, string en) => IsPt ? pt : Lang084.Ui(GameCode(), en);

        /// <summary>Like T, with {0}.. placeholders filled after translating.</summary>
        public static string F(string pt, string en, params object[] args)
        {
            string t = T(pt, en);
            try { return string.Format(t, args); } catch { try { return string.Format(IsPt ? pt : en, args); } catch { return t; } }
        }

        /// <summary>Registers a power/tab text in every language the mod knows (en, pt, br and the translated tables),
        /// so it switches with the game's language. Call LM.ApplyLocale() afterwards.</summary>
        public static void AddLocale(string key, string pt, string en)
        {
            LM.Add("en", key, en);
            LM.Add("pt", key, pt);
            LM.Add("br", key, pt);
            foreach (var c in Lang084.UiCodes) LM.Add(c, key, Lang084.Ui(c, en));
        }
    }
}
