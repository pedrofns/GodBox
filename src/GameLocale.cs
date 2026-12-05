using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace WorldfallAIChat
{
    /// <summary>
    /// v0.8.4 (multilanguage): GameLocalePt generalised to any WorldBox language. Trait, species, profession and item names
    /// come from WorldBox's own texts in the language the NPC answers in: the live LocalizedTextManager when that is the
    /// game's current language, otherwise the game's "locales/&lt;code&gt;" files (read once per code), with English as fallback.
    /// Portuguese keeps using GameLocalePt (unchanged).
    /// </summary>
    public static class GameLocale
    {
        static readonly Dictionary<string, Dictionary<string, string>> _cache = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The WorldBox code of the language the NPCs answer in ("es", "de", "cz"...); the game's code when auto/unknown.</summary>
        public static string ReplyCode(DialogueConfig cfg)
        {
            string game = GbLang.GameCode();
            try
            {
                if (cfg == null || PromptBuilder.LanguageAuto(cfg)) return game ?? "en";
                return Lang084.CodeForName(PromptBuilder.ReplyLanguageName(cfg)) ?? game ?? "en";
            }
            catch { return game ?? "en"; }
        }

        static Dictionary<string, string> Load(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            if (_cache.TryGetValue(code, out var have)) return have;
            Dictionary<string, string> d = null;
            try
            {
                var assets = Resources.LoadAll<TextAsset>("locales/" + code);
                if (assets != null && assets.Length > 0)
                {
                    d = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (var a in assets)
                    {
                        try
                        {
                            var part = JsonConvert.DeserializeObject<Dictionary<string, string>>(a.text);
                            if (part == null) continue;
                            foreach (var kv in part) if (!d.ContainsKey(kv.Key)) d[kv.Key] = kv.Value;
                        }
                        catch { }
                    }
                    Main.LogInfo("[GodBox] WorldBox '" + code + "' locale read for the prompt: " + d.Count + " texts.");
                }
            }
            catch (Exception e) { Main.LogWarning("[GodBox] could not read WorldBox's '" + code + "' locale: " + e.Message); }
            _cache[code] = d;
            return d;
        }

        static string Lookup(Dictionary<string, string> d, string id)
        {
            if (d == null || id == null) return null;
            if (d.TryGetValue(id, out var v) && !string.IsNullOrWhiteSpace(v)) return v;
            string u = null; try { u = id.Underscore(); } catch { }
            if (u != null && d.TryGetValue(u, out v) && !string.IsNullOrWhiteSpace(v)) return v;
            return null;
        }

        /// <summary>WorldBox's text for a locale id in language <paramref name="code"/>; English when that language lacks it; null if none.</summary>
        public static string Text(string code, string localeId)
        {
            if (string.IsNullOrEmpty(localeId)) return null;
            code = string.IsNullOrEmpty(code) ? "en" : code;
            try
            {
                if (string.Equals(code, GbLang.GameCode(), StringComparison.OrdinalIgnoreCase))
                {
                    var t = LocalizedTextManager.getText(localeId);
                    if (!string.IsNullOrWhiteSpace(t) && t != localeId) return t;
                }
            }
            catch { }
            return Lookup(Load(code), localeId) ?? (code != "en" ? Lookup(Load("en"), localeId) : null);
        }

        public static string Trait(ActorTrait t, string code)
        {
            if (t == null) return null;
            string s = null; try { s = Text(code, t.getLocaleID()); } catch { }
            if (!string.IsNullOrWhiteSpace(s)) return s;
            try { var n = t.getTranslatedName(); if (!string.IsNullOrWhiteSpace(n)) return n; } catch { }
            return t.id;
        }

        public static string Species(ActorAsset a, string code)
        {
            if (a == null) return null;
            string s = null; try { s = Text(code, a.getLocaleID()); } catch { }
            if (!string.IsNullOrWhiteSpace(s)) return s;
            try { var n = a.getTranslatedName(); if (!string.IsNullOrWhiteSpace(n) && n.IndexOf('_') < 0) return n; } catch { }
            string id = null; try { id = a.id; } catch { }
            return id != null ? char.ToUpper(id[0]) + id.Substring(1).Replace('_', ' ') : null;
        }
    }
}
