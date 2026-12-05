using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace WorldfallAIChat
{
    /// <summary>v0.8.4 (EXPERIMENTAL, config "knowledge_bubbles"): knowledge bubbles. Each group a being belongs to
    /// (world, species, culture, kingdom, city, religion, family, self, clan, profession, army) has ONE bubble built from
    /// real game data, cached per group and refreshed on an interval. The smaller the bubble, the stronger its voice;
    /// distant bubbles are vague. Pure code (no game types) so the rules are unit-tested.</summary>
    public enum BubbleScope { Self, Family, Profession, Army, Clan, City, Religion, Culture, Kingdom, Treasury, Species, World }
    public enum PromptPath { Facts083, Bubbles, Creature }
    public enum Distance { MyCity, Nearby, MyKingdom, OtherKingdom, Far }
    public enum NewsReach { Unknown, Known, Rumour, Legend }
    public enum Access { None, Suspect, Know }

    public class Secret { public string Text; public int Level; }   // Level: 0 everyone ... 4 only the ruler

    public class Bubble
    {
        public BubbleScope Scope; public string GroupId; public string Title;
        public string Summary;            // one short line (always sent)
        public List<string> Detail = new List<string>();   // sent only when the question is about this bubble (or for Self)
        public string Opinion;            // what this group thinks (real data based)
        public List<Secret> Secrets = new List<Secret>();
    }

    public static class Bubbles
    {
        /// <summary>Which prompt path a talk uses: creatures keep their own prompt; the flag off = the unchanged 0.8.3 FACTOS path.</summary>
        public static PromptPath Select(bool knowledgeBubbles, bool creature)
            => creature ? PromptPath.Creature : knowledgeBubbles ? PromptPath.Bubbles : PromptPath.Facts083;

        // ---------------- closeness / voice ----------------
        public static int Closeness(BubbleScope s)
        {
            switch (s)
            {
                case BubbleScope.Self: return 0;
                case BubbleScope.Family: return 1;
                case BubbleScope.Profession: return 2;
                case BubbleScope.Army: return 2;
                case BubbleScope.Clan: return 3;
                case BubbleScope.City: return 4;
                case BubbleScope.Religion: return 5;
                case BubbleScope.Culture: return 6;
                case BubbleScope.Treasury: return 7;
                case BubbleScope.Kingdom: return 7;
                case BubbleScope.Species: return 9;
                default: return 10;
            }
        }
        public static string Voice(BubbleScope s, bool pt)
        {
            int c = Closeness(s);
            if (c <= 2) return pt ? "voz forte" : "strong voice";
            if (c <= 5) return pt ? "voz média" : "medium voice";
            return pt ? "voz fraca: você sabe disso de forma vaga" : "weak voice: you know this only vaguely";
        }

        // ---------------- cache ----------------
        static readonly Dictionary<string, KeyValuePair<double, Bubble>> _cache = new Dictionary<string, KeyValuePair<double, Bubble>>();
        public static int CacheBuilds;   // diagnostics / tests
        public static double TtlSeconds(BubbleScope s)
        {
            switch (s)
            {
                case BubbleScope.Self: return 0;
                case BubbleScope.Family: case BubbleScope.Army: case BubbleScope.Treasury: return 20;
                case BubbleScope.City: return 30;
                case BubbleScope.Profession: case BubbleScope.Clan: case BubbleScope.Religion: case BubbleScope.Kingdom: return 60;
                case BubbleScope.Culture: case BubbleScope.World: return 120;
                default: return 600;
            }
        }
        /// <summary>One bubble per (scope, group): built once, reused by every member until it is older than its TTL.</summary>
        public static Bubble Get(BubbleScope s, string groupId, double now, Func<Bubble> build)
        {
            if (build == null) return null;
            string key = s + ":" + (groupId ?? "");
            double ttl = TtlSeconds(s);
            if (ttl > 0 && _cache.TryGetValue(key, out var hit) && now - hit.Key < ttl) return hit.Value;
            Bubble b = null;
            try { b = build(); } catch { b = null; }
            CacheBuilds++;
            if (b != null) { b.Scope = s; b.GroupId = groupId; if (ttl > 0) _cache[key] = new KeyValuePair<double, Bubble>(now, b); }
            return b;
        }
        public static void ClearCache() { _cache.Clear(); }

        // ---------------- access rules ----------------
        static readonly HashSet<string> TreasuryRanks = new HashSet<string> { "king", "heir", "marshal", "steward", "chancellor", "spymaster", "lord", "captain", "champion", "mage", "leader" };
        /// <summary>Only leaders, kings, captains, lords and nobles know the treasury.</summary>
        public static bool TreasuryAccess(bool king, bool cityLeader, bool armyCaptain, bool noble, IEnumerable<string> ranks)
            => king || cityLeader || armyCaptain || noble || (ranks != null && ranks.Any(r => r != null && TreasuryRanks.Contains(r)));

        /// <summary>Social level 0 commoner, 1 soldier/guard, 2 captain/lord/noble, 3 city leader / court rank, 4 king.</summary>
        public static int SocialLevel(bool king, bool cityLeader, bool armyCaptain, bool noble, bool soldier, IEnumerable<string> ranks)
        {
            var r = new HashSet<string>(ranks ?? Enumerable.Empty<string>());
            if (king || r.Contains("king")) return 4;
            if (cityLeader || r.Overlaps(new[] { "heir", "marshal", "steward", "chancellor", "spymaster", "leader" })) return 3;
            if (armyCaptain || noble || r.Overlaps(new[] { "lord", "captain", "champion", "mage" })) return 2;
            if (soldier || r.Overlaps(new[] { "soldier", "guard" })) return 1;
            return 0;
        }
        /// <summary>Know at or above the secret's level; one level below only suspects; lower knows nothing.</summary>
        public static Access SecretAccess(int secretLevel, int npcLevel)
            => npcLevel >= secretLevel ? Access.Know : npcLevel == secretLevel - 1 ? Access.Suspect : Access.None;

        public static string SocialClass(int level, bool pt)
        {
            switch (level)
            {
                case 4: return pt ? "realeza (governa o reino)" : "royalty (rules the kingdom)";
                case 3: return pt ? "alta classe (governa ou aconselha)" : "upper class (rules or advises)";
                case 2: return pt ? "nobreza / oficiais" : "nobility / officers";
                case 1: return pt ? "soldados e guardas" : "soldiers and guards";
                default: return pt ? "povo comum" : "common folk";
            }
        }

        // ---------------- distance / news ----------------
        public static Distance DistanceTag(bool sameCity, bool sameKingdom, bool hasKingdom, float dist, float near = 70f)
        {
            if (sameCity) return Distance.MyCity;
            if (dist >= 0 && dist <= near) return Distance.Nearby;
            if (sameKingdom) return Distance.MyKingdom;
            if (hasKingdom && (dist < 0 || dist <= near * 4)) return Distance.OtherKingdom;
            return Distance.Far;
        }
        public static string DistanceLabel(Distance d, bool pt)
        {
            switch (d)
            {
                case Distance.MyCity: return pt ? "na minha cidade" : "in my city";
                case Distance.Nearby: return pt ? "perto daqui" : "nearby";
                case Distance.MyKingdom: return pt ? "no meu reino" : "in my kingdom";
                case Distance.OtherKingdom: return pt ? "em outro reino" : "in another kingdom";
                default: return pt ? "muito longe" : "far away";
            }
        }
        /// <summary>News propagation: the city knows at once; the kingdom after months; other kingdoms only as rumour;
        /// after years it becomes a legend (vaguer); elders remember old things exactly.</summary>
        public static NewsReach Reach(Distance d, double ageYears, bool elder)
        {
            if (ageYears < 0) ageYears = 0;
            if (!elder && ageYears > 60) return NewsReach.Unknown;
            switch (d)
            {
                case Distance.MyCity: return ageYears < 10 || elder ? NewsReach.Known : NewsReach.Legend;
                case Distance.Nearby:
                case Distance.MyKingdom:
                    if (ageYears < 0.25) return NewsReach.Unknown;
                    return ageYears < 10 || elder ? NewsReach.Known : NewsReach.Legend;
                case Distance.OtherKingdom:
                    if (ageYears < 0.5) return NewsReach.Unknown;
                    if (ageYears < 3) return NewsReach.Rumour;
                    return elder && ageYears < 10 ? NewsReach.Rumour : NewsReach.Legend;
                default:
                    if (ageYears < 1) return NewsReach.Unknown;
                    return ageYears < 5 ? NewsReach.Rumour : NewsReach.Legend;
            }
        }
        /// <summary>Slight legend distortion WITHOUT inventing: exact numbers become vague words.</summary>
        public static string Legendize(string text, bool pt)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string s = Regex.Replace(text, @"\b\d+\b", m => { int n = int.Parse(m.Value.Length > 6 ? "999999" : m.Value); return n <= 3 ? (pt ? "alguns" : "a few") : n <= 20 ? (pt ? "vários" : "several") : (pt ? "muitos" : "many"); });
            return (pt ? "dizem as lendas que " : "legends say that ") + s;
        }
        public static string ReachText(NewsReach r, string text, bool pt)
        {
            switch (r)
            {
                case NewsReach.Known: return text;
                case NewsReach.Rumour: return (pt ? "boato (não confirmado): " : "rumour (unconfirmed): ") + text;
                case NewsReach.Legend: return Legendize(text, pt);
                default: return null;
            }
        }
        /// <summary>Disasters near the NPC make it wonder whether they are being punished.</summary>
        public static bool WondersPunishment(Distance d, double ageYears) => (d == Distance.MyCity || d == Distance.Nearby || d == Distance.MyKingdom) && ageYears < 5;

        // ---------------- prayers ----------------
        public static bool PrayerExpired(int startYear, int nowYear, int years) => years > 0 && nowYear - startYear >= years;

        // ---------------- strength vs city / kingdom ----------------
        public static string StrengthWord(float mine, float avg, bool pt)
        {
            if (avg <= 0) return pt ? "mediano" : "average";
            float r = mine / avg;
            if (r < 0.8f) return pt ? "fraco" : "weak";
            if (r > 1.2f) return pt ? "forte" : "strong";
            return pt ? "mediano" : "average";
        }

        // ---------------- question weighting ----------------
        static readonly KeyValuePair<BubbleScope, Regex>[] Topics = new[]
        {
            K(BubbleScope.Self, @"\b(voce|vc|te|teu|tua|seu|sua|fome|vida|saude|mana|energia|cansad\w*|forca|forte|fraco|dano|moedas?|ouro|dinheiro|casa|fazendo|tarefa|you|your|hungry|health|stamina|strong|weak|coins?|gold|money|house|doing)\b"),
            K(BubbleScope.Family, @"\b(pai|mae|pais|irmaos?|irmas?|filhos?|filhas?|esposa|esposo|marido|mulher|familia|parents?|father|mother|siblings?|brothers?|sisters?|children|sons?|daughters?|wife|husband|family)\b"),
            K(BubbleScope.Profession, @"\b(trabalho|trabalha|profissao|oficio|emprego|job|work|profession)\b"),
            K(BubbleScope.Army, @"\b(exercito|soldados?|guerreiros?|capitao|patente|batalhao|army|soldiers?|warriors?|captain|rank)\b"),
            K(BubbleScope.Clan, @"\b(cla|clas|linhagem|sangue|clan|lineage|bloodline)\b"),
            K(BubbleScope.City, @"\b(cidade|vila|aldeia|casas|construc\w*|predios?|lider|felicidade|felizes?|comida|city|village|town|houses|buildings|leader|happy|happiness|food)\b"),
            K(BubbleScope.Religion, @"\b(religiao|fe|deus|deuses|templo|culto|oracao|reza|profeta|religion|faith|god|gods|temple|prayer|prophet)\b"),
            K(BubbleScope.Culture, @"\b(cultura|costumes?|tradic\w*|culture|customs?|traditions?)\b"),
            K(BubbleScope.Kingdom, @"\b(reino|rei|rainha|nacao|guerras?|paz|imposto|kingdom|king|queen|nation|wars?|peace|tax)\b"),
            K(BubbleScope.Treasury, @"\b(tesouro|cofre|riqueza|ouro do reino|treasury|coffers|wealth)\b"),
            K(BubbleScope.Species, @"\b(especie|raca|povo|orcs?|elfos?|anoes|humanos?|species|race|elves|dwarves|humans?)\b"),
            K(BubbleScope.World, @"\b(mundo|vulcao|vulcoes|geiser|lendas?|desastres?|terremoto|meteoro|tempestade|castigo|punid\w*|bioma|world|volcano|geyser|legends?|disasters?|earthquake|meteor|storm|punish\w*|biome)\b"),
        };
        static KeyValuePair<BubbleScope, Regex> K(BubbleScope s, string rx) => new KeyValuePair<BubbleScope, Regex>(s, new Regex(rx, RegexOptions.Compiled));

        public static HashSet<BubbleScope> Relevant(string question)
        {
            string f = SafetyRules.Fold(question ?? "");
            var r = new HashSet<BubbleScope>();
            foreach (var t in Topics) if (t.Value.IsMatch(f)) r.Add(t.Key);
            return r;
        }

        /// <summary>Builds the prompt block: closest bubbles first; every bubble summarised, only the relevant ones
        /// (and Self, always) with detail; capped to maxChars (detail of the farthest bubbles is dropped first).</summary>
        public static string Assemble(IEnumerable<Bubble> bubbles, ISet<BubbleScope> relevant, bool pt, int maxChars = 2600)
        {
            var list = (bubbles ?? Enumerable.Empty<Bubble>()).Where(b => b != null && !string.IsNullOrWhiteSpace(b.Summary))
                .OrderBy(b => Closeness(b.Scope)).ToList();
            relevant = relevant ?? new HashSet<BubbleScope>();
            var detailed = new HashSet<Bubble>(list.Where(b => b.Scope == BubbleScope.Self || relevant.Contains(b.Scope)));
            string Render()
            {
                var sb = new StringBuilder();
                foreach (var b in list)
                {
                    sb.Append("[").Append(b.Title ?? b.Scope.ToString()).Append(" | ").Append(Voice(b.Scope, pt)).Append("] ").Append(b.Summary.Trim()).Append('\n');
                    if (detailed.Contains(b))
                        foreach (var d in b.Detail) if (!string.IsNullOrWhiteSpace(d)) sb.Append("  - ").Append(d.Trim()).Append('\n');
                    if (!string.IsNullOrWhiteSpace(b.Opinion)) sb.Append("  ").Append(pt ? "opinião do grupo: " : "group opinion: ").Append(b.Opinion.Trim()).Append('\n');
                }
                return sb.ToString();
            }
            string s = Render();
            foreach (var b in list.OrderByDescending(x => Closeness(x.Scope)).ToList())
            {
                if (s.Length <= maxChars) break;
                if (b.Scope != BubbleScope.Self && detailed.Remove(b)) s = Render();
            }
            if (s.Length > maxChars) s = s.Substring(0, maxChars);
            return s;
        }

        /// <summary>Secrets a being can mention: known ones plainly, suspected ones as a suspicion; others are absent.</summary>
        public static List<string> SecretLines(IEnumerable<Secret> secrets, int npcLevel, bool pt)
        {
            var r = new List<string>();
            foreach (var s in secrets ?? Enumerable.Empty<Secret>())
            {
                var a = SecretAccess(s.Level, npcLevel);
                if (a == Access.Know) r.Add((pt ? "você sabe (segredo, não espalhe à toa): " : "you know (a secret, don't spread it lightly): ") + s.Text);
                else if (a == Access.Suspect) r.Add((pt ? "você só desconfia (não tem certeza, sem números): " : "you only suspect (not sure, no numbers): ") + Legendless(s.Text));
            }
            return r;
        }
        static string Legendless(string t) => Regex.Replace(t ?? "", @"\b\d+\b", "?");

        // ---------------- personality ----------------
        static readonly Dictionary<string, string[]> TraitGuides = new Dictionary<string, string[]>
        {
            { "bloodlust", new[] { "sede de sangue: provoca, fala de luta e de sangue", "bloodlust: provokes, talks of fighting and blood" } },
            { "aggressive", new[] { "agressivo: responde rápido e ríspido, ameaça fácil", "aggressive: quick, harsh answers, threatens easily" } },
            { "evil", new[] { "maligno: cruel e desconfiado, gosta do sofrimento alheio", "evil: cruel and suspicious, enjoys others' suffering" } },
            { "kind", new[] { "bondoso: gentil, oferece ajuda, evita brigas", "kind: gentle, offers help, avoids fights" } },
            { "peaceful", new[] { "pacífico: fala de paz e calma, evita violência", "peaceful: speaks of peace and calm, avoids violence" } },
            { "greedy", new[] { "ganancioso: pensa em ouro e lucro, pede algo em troca", "greedy: thinks of gold and profit, asks for something in return" } },
            { "honest", new[] { "honesto: diz a verdade mesmo quando dói", "honest: tells the truth even when it hurts" } },
            { "deceitful", new[] { "enganador: meias-verdades, esconde o que pensa", "deceitful: half-truths, hides what it thinks" } },
            { "ambitious", new[] { "ambicioso: quer poder e posição, fala de subir na vida", "ambitious: wants power and position, talks of rising" } },
            { "content", new[] { "contente: satisfeito com pouco, tranquilo", "content: satisfied with little, calm" } },
            { "paranoid", new[] { "paranoico: desconfia de tudo e de todos", "paranoid: suspects everything and everyone" } },
            { "madness", new[] { "loucura: frases estranhas e saltos de assunto", "madness: odd sentences and topic jumps" } },
            { "genius", new[] { "gênio: fala com precisão e curiosidade", "genius: speaks precisely and curiously" } },
            { "stupid", new[] { "tolo: frases simples, entende devagar", "stupid: simple sentences, slow to understand" } },
            { "wise", new[] { "sábio: calmo, pondera, dá conselhos", "wise: calm, weighs things, gives advice" } },
            { "brave", new[] { "corajoso: não teme ameaças, encara de frente", "brave: unafraid of threats, faces things head-on" } },
            { "coward", new[] { "covarde: medroso, foge de conflito, gagueja diante de ameaças", "coward: fearful, flees conflict, stammers at threats" } },
            { "strong_minded", new[] { "mente forte: teimoso, não se deixa convencer fácil", "strong minded: stubborn, hard to convince" } },
            { "lustful", new[] { "luxurioso: galanteador, fala de romance", "lustful: flirtatious, talks of romance" } },
            { "blessed", new[] { "abençoado: grato, sente-se protegido", "blessed: grateful, feels protected" } },
            { "cursed", new[] { "amaldiçoado: amargo e pessimista", "cursed: bitter and pessimistic" } },
            { "unlucky", new[] { "azarado: reclama da sorte", "unlucky: complains about luck" } },
            { "lucky", new[] { "sortudo: otimista, confia na sorte", "lucky: optimistic, trusts luck" } },
            { "veteran", new[] { "veterano: conta histórias de batalha, fala com autoridade", "veteran: tells battle stories, speaks with authority" } },
            { "savage", new[] { "selvagem: rude, instintivo", "savage: rough, instinctive" } },
            { "pyromaniac", new[] { "piromaníaco: fascinado por fogo", "pyromaniac: fascinated by fire" } },
            { "nightchild", new[] { "filho da noite: prefere a escuridão, fala da lua", "nightchild: prefers darkness, talks of the moon" } },
            { "light_lamp", new[] { "iluminado: fala de luz e clareza", "light lamp: talks of light and clarity" } },
            { "ugly", new[] { "feio: sensível à aparência", "ugly: touchy about looks" } },
            { "attractive", new[] { "atraente: confiante e vaidoso", "attractive: confident and vain" } },
        };
        public static string TraitGuide(string traitId, bool pt)
            => traitId != null && TraitGuides.TryGetValue(traitId, out var g) ? g[pt ? 0 : 1] : null;

        public static string BiomeTemperament(string biomeId, bool pt)
        {
            string b = (biomeId ?? "").Replace("biome_", "");
            switch (b)
            {
                case "desert": case "sand": return pt ? "terra seca e quente: fala de calor, sede e sol" : "hot dry land: talks of heat, thirst and sun";
                case "permafrost": case "frost": case "tundra": return pt ? "terra gelada: duro, poupa palavras, fala do frio" : "frozen land: hard, few words, talks of cold";
                case "swamp": return pt ? "pântano: úmido, desconfiado, fala de lama e mosquitos" : "swamp: damp, wary, talks of mud and bugs";
                case "jungle": return pt ? "selva: atento aos bichos e ao calor úmido" : "jungle: alert to beasts and humid heat";
                case "savanna": return pt ? "savana: fala de planícies e manadas" : "savanna: talks of plains and herds";
                case "enchanted": return pt ? "terra encantada: sonhador, fala de magia" : "enchanted land: dreamy, talks of magic";
                case "corrupted": case "corruption": return pt ? "terra corrompida: sombrio e inquieto" : "corrupted land: gloomy and uneasy";
                case "infernal": return pt ? "terra infernal: fala de fogo e cinzas" : "infernal land: talks of fire and ashes";
                case "mushroom": return pt ? "terra de cogumelos: estranho e curioso" : "mushroom land: odd and curious";
                case "grass": return pt ? "campos verdes: fala de colheita e tempo bom" : "green fields: talks of harvest and fair weather";
                case "forest": case "birch": case "maple": case "pine": return pt ? "floresta: fala de árvores e caça" : "forest: talks of trees and hunting";
                case "tumor": case "biomass": return pt ? "terra de carne viva: assustado e enojado" : "living-flesh land: scared and disgusted";
                case "candy": return pt ? "terra de doces: alegre e meio bobo" : "candy land: cheerful and a bit silly";
                default: return null;
            }
        }
        public static string BiomeName(string biomeId, bool pt)
        {
            string b = (biomeId ?? "").Replace("biome_", "");
            var map = new Dictionary<string, string[]> {
                { "grass", new[] { "campos", "grassland" } }, { "forest", new[] { "floresta", "forest" } }, { "birch", new[] { "bosque de bétulas", "birch woods" } },
                { "maple", new[] { "bosque de bordos", "maple woods" } }, { "pine", new[] { "pinheiral", "pine forest" } }, { "desert", new[] { "deserto", "desert" } },
                { "sand", new[] { "areal", "sands" } }, { "savanna", new[] { "savana", "savanna" } }, { "jungle", new[] { "selva", "jungle" } }, { "swamp", new[] { "pântano", "swamp" } },
                { "permafrost", new[] { "terras geladas", "permafrost" } }, { "tundra", new[] { "tundra", "tundra" } }, { "enchanted", new[] { "terra encantada", "enchanted land" } },
                { "corrupted", new[] { "terra corrompida", "corrupted land" } }, { "infernal", new[] { "terra infernal", "infernal land" } }, { "mushroom", new[] { "terra de cogumelos", "mushroom land" } },
                { "candy", new[] { "terra de doces", "candy land" } }, { "tumor", new[] { "terra do tumor", "tumor land" } }, { "biomass", new[] { "biomassa", "biomass" } },
                { "crystal", new[] { "terra de cristal", "crystal land" } }, { "lemon", new[] { "terra dos limões", "lemon land" } }, { "wasteland", new[] { "terra devastada", "wasteland" } },
                { "rocklands", new[] { "terras rochosas", "rocklands" } }, { "garlic", new[] { "terra do alho", "garlic land" } }, { "flower", new[] { "campos floridos", "flower fields" } },
                { "clover", new[] { "campos de trevo", "clover fields" } }, { "celestial", new[] { "terra celestial", "celestial land" } }, { "singularity", new[] { "singularidade", "singularity" } },
                { "paradox", new[] { "paradoxo", "paradox" } }, { "sand_dunes", new[] { "dunas", "dunes" } },
            };
            return map.TryGetValue(b, out var n) ? n[pt ? 0 : 1] : null;
        }

        /// <summary>Species lore blended with the game's own species voice. The orc line is Pedro's approved example.</summary>
        public static string SpeciesLore(string speciesStem, bool pt)
        {
            switch (speciesStem)
            {
                case "orc": return pt ? "orcs: povo de guerra e de clã; força vale mais que palavras; desprezam a paz dos elfos. Jeito de falar (exemplo aprovado, não copie): \"Hah! Você fala muito. Fala de paz? Paz é pra elfo. Meu machado tá com fome, a lua tá alta e o sangue ferve. Se teu deus quer respeito, que mande guerra.\""
                                      : "orcs: a people of war and clans; strength beats words; they scorn elven peace. Voice example (do not copy): \"Hah! You talk too much. Peace? Peace is for elves. My axe is hungry, the moon is high and the blood boils. If your god wants respect, let him send war.\"";
                case "elf": return pt ? "elfos: antigos, ligados à floresta e à magia; falam com calma e certo desdém pelos povos de vida curta" : "elves: ancient, bound to forest and magic; calm, a bit disdainful of short-lived peoples";
                case "dwarf": return pt ? "anões: mineiros e ferreiros; teimosos, orgulhosos do trabalho e do ouro; rancor longo" : "dwarves: miners and smiths; stubborn, proud of craft and gold; long grudges";
                case "human": return pt ? "humanos: práticos e ambiciosos; falam de colheita, comércio e família" : "humans: practical and ambitious; talk of harvest, trade and family";
                default: return null;
            }
        }

        /// <summary>Identity conflicts: the being's species/religion/culture differs from the city's or kingdom's.</summary>
        public static List<string> IdentityConflicts(string mySpecies, string kingdomSpecies, string myReligion, string cityReligion, string myCulture, string cityCulture, bool atWarWithOwnSpecies, bool pt)
        {
            var r = new List<string>();
            if (!string.IsNullOrEmpty(mySpecies) && !string.IsNullOrEmpty(kingdomSpecies) && mySpecies != kingdomSpecies)
                r.Add(pt ? "você é " + mySpecies + " vivendo num reino de " + kingdomSpecies + ": sente-se um pouco estrangeiro" : "you are " + mySpecies + " living in a kingdom of " + kingdomSpecies + ": you feel a bit foreign");
            if (!string.IsNullOrEmpty(cityReligion) && myReligion != cityReligion)
                r.Add(pt ? (string.IsNullOrEmpty(myReligion) ? "você não segue a religião da cidade (" + cityReligion + ")" : "sua fé (" + myReligion + ") não é a da cidade (" + cityReligion + ")") + ": isso pesa nas conversas"
                         : (string.IsNullOrEmpty(myReligion) ? "you don't follow the city's religion (" + cityReligion + ")" : "your faith (" + myReligion + ") is not the city's (" + cityReligion + ")") + ": it weighs on you");
            if (!string.IsNullOrEmpty(cityCulture) && !string.IsNullOrEmpty(myCulture) && myCulture != cityCulture)
                r.Add(pt ? "seus costumes (" + myCulture + ") não são os da cidade (" + cityCulture + ")" : "your customs (" + myCulture + ") are not the city's (" + cityCulture + ")");
            if (atWarWithOwnSpecies)
                r.Add(pt ? "seu reino está em guerra contra gente da sua própria espécie: sentimento dividido" : "your kingdom is at war with your own species: divided feelings");
            return r;
        }

        /// <summary>Words/ids that must never reach a Portuguese prompt from a bubble (no AI / token / model / "conhecimento comum").</summary>
        static readonly Regex Banned = new Regex(@"\b(token|tokens|modelo de linguagem|language model|llm|conhecimento comum|common knowledge|prompt)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public static bool HasBannedWords(string s) => Banned.IsMatch(s ?? "");
    }
}
