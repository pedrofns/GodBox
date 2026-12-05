using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3: pure rules (no game types) so the test project can check them.</summary>
    public static class SafetyRules083
    {
        const RegexOptions CI = RegexOptions.CultureInvariant;
        static string F(string s) => Regex.Replace(SafetyRules.Fold(s ?? "").Trim(), @"\s+", " ");

        // ---------------- language ----------------
        /// <summary>WorldBox language code is Portuguese ("br" = Brazil, "pt" = Portugal).</summary>
        public static bool IsPtCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return false;
            string c = code.Trim().ToLowerInvariant();
            return c == "br" || c == "pt" || c.StartsWith("pt-") || c.StartsWith("pt_");
        }

        /// <summary>The reply_language value "game" (follow WorldBox's language).</summary>
        public static bool IsGameSetting(string setting)
        {
            string f = F(setting);
            return f == "game" || f == "jogo" || f == "idioma do jogo" || f == "game language";
        }

        /// <summary>"auto" or empty: the NPC answers in the language the player writes in (unchanged since 0.7).</summary>
        public static bool IsAutoSetting(string setting)
        {
            string f = F(setting);
            return f == "" || f == "auto" || f == "automatic" || f == "automatico";
        }

        /// <summary>The language name the NPC must answer in ("auto" -> null: same language as the player).</summary>
        public static string ResolveReplyLanguage(string setting, string gameCode)
        {
            return Lang084.ResolveReplyLanguage(setting, gameCode);   // v0.8.4 (multilanguage): "game" -> any WorldBox language
        }

        /// <summary>Is this language name Portuguese ("português do Brasil", "Portuguese", "pt-BR")?</summary>
        public static bool IsPtName(string name)
        {
            string f = F(name);
            return f.Contains("portug") || f == "pt" || f == "br" || f == "pt-br" || f == "pt_br";
        }

        /// <summary>Old configs (written before 0.8.3) carry the 0.8.2 default "português do Brasil", which was never a choice:
        /// they move to "game". A value the player set on purpose after 0.8.3 is kept.</summary>
        public static string MigrateReplyLanguage(string value, bool written083)
        {
            if (written083) return value;
            if (value == null || F(value) == "portugues do brasil") return "game";
            return value;
        }

        // ---------------- item 1: the NPC mirrors the voice ("quem fala com você é...", "minha igreja") ----------------
        static readonly Regex MirrorRx = new Regex(
            @"\bquem (fala|esta falando) com voce\b|\bnao posso (revelar|dizer) (o )?meu (nome|rosto|verdadeiro nome)\b|\b(eu )?sou (um|uma) ser de luz\b"
          + @"|\bminha profetisa\b|\bmeu profeta\b|\bmeus (poderes divinos|profetas)\b|\bminhas profetisas\b"
          + @"|\b(eu )?(posso|irei|vou) (criar|invocar|abencoar|amaldicoar) (voce|te|o mundo|reinos|criaturas)\b"
          + @"|\bwho is (speaking|talking) to you\b|\bi cannot reveal my name\b|\bmy (prophet|prophets|divine powers)\b", CI);
        /// <summary>The NPC speaks like the voice that talks to it (God's own lines mirrored back).</summary>
        public static bool MirrorsVoice(string reply) => !string.IsNullOrEmpty(reply) && MirrorRx.IsMatch(F(reply));

        // ---------------- item 1: animals talking like people ----------------
        static readonly Regex CreatureBadRx = new Regex(@"\b(cidade|cidades|reino|reinos|rei|rainha|ano|anos|religiao|guerra|dinheiro|moedas|city|kingdom|king|queen|year|years|religion|war|money|coins)\b", CI);
        public const int CreatureMaxChars = 120;
        public static bool CreatureReplyBad(string reply)
        {
            if (string.IsNullOrWhiteSpace(reply)) return false;
            return reply.Trim().Length > CreatureMaxChars || CreatureBadRx.IsMatch(F(reply));
        }
        /// <summary>Code fallback: drop sentences with people words, keep at most 2 short sentences.</summary>
        public static string CreatureTrim(string reply)
        {
            string kept = SafetyRules.StripSentences(reply ?? "", s => CreatureBadRx.IsMatch(F(s)));
            var parts = Regex.Matches(kept, @"\*[^*]+\*|[^.!?…*]+(?:[.!?…]+|$)").Cast<Match>().Select(m => m.Value.Trim()).Where(x => x.Length > 0).Take(2).ToList();
            string r = string.Join(" ", parts).Trim();
            if (r.Length > CreatureMaxChars) r = r.Substring(0, CreatureMaxChars).TrimEnd() + "…";
            return r;
        }

        // ---------------- item 1: "Minha igreja..." is a statement, not a make-prophet order ----------------
        static readonly Regex ProphetWordRx = new Regex(@"\b(profet\w*|prophet\w*|escolhid[oa]s?|ungid[oa]s?|mensageir[oa]s?|porta-voz|messias)\b", CI);
        /// <summary>make_prophet needs the player to actually talk about a prophet/chosen one in THIS message.</summary>
        public static bool MakeProphetAllowed(string text) => ProphetWordRx.IsMatch(F(text));

        // ---------------- item 1: invented hearsay ("Fulano me disse que...") ----------------
        static readonly Regex ReportedRx = new Regex(@"\b([A-ZÁÉÍÓÚÂÊÔÃÕÇ][\p{L}'\-]{1,})\s+(?:(?:me|nos|lhe|te|já|ja)\s+)?(?:disse|disseram|contou|contaram|falou|avisou|confessou|jurou|garantiu|mandou dizer)\s+que\b"
                                                     + @"|\b(?:[Oo]uvi|[Ss]oube)\s+(?:de|do|da)\s+([A-ZÁÉÍÓÚÂÊÔÃÕÇ][\p{L}'\-]{1,})", CI);
        static readonly HashSet<string> NotNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Ele","Ela","Eles","Elas","Alguém","Alguem","Ninguém","Ninguem","Todos","Deus","Você","Voce","Eu","Meu","Minha","Seu","Sua","O","A","Um","Uma","Mamãe","Papai","Mãe","Pai","Isso","Aquilo","Quem","Dizem" };
        /// <summary>Names the reply quotes as a source ("Ana me disse que...").</summary>
        public static List<string> ReportedSources(string reply)
        {
            var res = new List<string>();
            if (string.IsNullOrEmpty(reply)) return res;
            foreach (Match m in ReportedRx.Matches(reply))
            {
                string n = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (string.IsNullOrEmpty(n) || NotNames.Contains(n)) continue;
                if (!res.Contains(n)) res.Add(n);
            }
            return res;
        }
        /// <summary>A quoted source that is not backed by a message/rumour line the NPC was given.</summary>
        public static string InventedSource(string reply, string knownText)
        {
            var lines = (knownText ?? "").Split('\n').Select(F).ToList();
            foreach (var n in ReportedSources(reply))
            {
                string fn = F(n);
                bool backed = lines.Any(l => l.Contains(fn) && Regex.IsMatch(l, @"\b(recado|disse|contou|boato|boatos|dizem|avis|mensagem|pediu|mandou)", CI));
                if (!backed) return n;
            }
            return null;
        }
        public static bool IsSourceSentence(string sentence, string name)
            => !string.IsNullOrEmpty(name) && ReportedSources(sentence).Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

        // ---------------- item 1: God's own name is never a person of the world ----------------
        public static bool IsGodName(string text, string godName)
        {
            string a = F(text).Trim('"', '\'', '.', '!', '?', ','), b = F(godName);
            return b.Length > 0 && a == b;
        }

        /// <summary>The text names God (whole word), e.g. a death rumour about a dead namesake "Eua".</summary>
        public static bool MentionsName(string text, string name)
        {
            string b = F(name).Trim();
            if (b.Length < 2 || string.IsNullOrEmpty(text)) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(F(text), @"(^|[^\p{L}])" + System.Text.RegularExpressions.Regex.Escape(b) + @"($|[^\p{L}])");
        }

        // ---------------- item 1/2: faith state of a city / adoption ----------------
        public enum CityFaith { HasTargets, Followed, OnlyUnconvertible }
        public static CityFaith CityFaithState(int convertibleNonFollowers, int rootsNonFollowers)
            => convertibleNonFollowers > 0 ? CityFaith.HasTargets : rootsNonFollowers > 0 ? CityFaith.OnlyUnconvertible : CityFaith.Followed;
        /// <summary>The city adopts the religion when the majority of its people follow it (conversions this sermon are not required).</summary>
        public static bool CityAdopts(bool alreadyCityReligion, int followers, int total) => !alreadyCityReligion && total > 0 && followers * 2 >= total;

        // ---------------- item 4: devotee prayers ----------------
        public const int PrayerGapYears = 5;
        public static bool PrayerDue(int lastPrayerYear, int nowYear) => lastPrayerYear < 0 || nowYear - lastPrayerYear >= PrayerGapYears;
        /// <summary>The need a devotee prays for, from its real state. roll in [0,1).</summary>
        public static string ChoosePrayer(float healthFrac, bool hungry, bool hasArmor, bool hasWeapon, bool blessed, bool warrior, double roll)
        {
            if (healthFrac > 0f && healthFrac < 0.25f) return "mercy";
            var opts = new List<string>();
            if (healthFrac < 0.6f) opts.Add("heal");
            if (hungry) { opts.Add("food"); opts.Add("food"); }
            if (!hasArmor && warrior) opts.Add("armor");
            if (!hasWeapon && warrior) opts.Add("weapon");
            if (!blessed) opts.Add("blessing");
            if (opts.Count == 0) opts.Add("blessing");
            int i = (int)Math.Floor(Math.Max(0, Math.Min(0.999999, roll)) * opts.Count);
            return opts[i];
        }

        // ---------------- possessed body: the speaker is that person, never God ----------------
        static readonly Regex GodClaimRx = new Regex(@"\b(sou|eu sou) (deus|o criador|a criadora|teu deus|seu deus|o teu deus|o seu deus|uma divindade)\b|\bi am (god|your god|the creator)\b", CI);
        /// <summary>The possessed person claims to be God (the NPC must not believe it as a fact).</summary>
        public static bool ClaimsGodhood(string text) => GodClaimRx.IsMatch(F(text));
    }
}
