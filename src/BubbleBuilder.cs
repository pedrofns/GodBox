using System;
using System.Collections.Generic;
using System.Linq;

namespace WorldfallAIChat
{
    /// <summary>v0.8.4 (items 1-5, 10): builds the knowledge bubbles of a being from REAL game data only and
    /// assembles them (Bubbles.Assemble) into one prompt block. Group bubbles are cached per group (Bubbles.Get).
    /// Every read is guarded: a missing value is simply left out (the being then says it does not know).</summary>
    public static class BubbleBuilder
    {
        static T G<T>(Func<T> f, T d = default(T)) { try { return f(); } catch { return d; } }
        static string L(bool pt, string p, string e) => pt ? p : e;
        static double Now() => G(() => WorldEvents.Now(), (double)Main.CurrentYear());

        static string TraitNames<TT>(IEnumerable<TT> traits, int max) where TT : BaseTrait<TT>
        {
            var n = new List<string>();
            try { foreach (var t in traits) { string s = G(() => t.getTranslatedName()); if (!string.IsNullOrWhiteSpace(s) && !n.Contains(s)) n.Add(s); if (n.Count >= max) break; } } catch { }
            return n.Count == 0 ? null : string.Join(", ", n);
        }

        static string NameOrDead(Actor a, long id, bool pt)
        {
            if (id < 0) return null;
            var u = G(() => World.world.units.get(id));
            if (u != null && G(() => u.isAlive())) return G(() => u.getName());
            return L(pt, "falecido(a)", "deceased");
        }

        public static int Level(Actor npc, out List<string> rankKinds)
        {
            var ranks = G(() => WorldfallBridge.Ranks(npc), new List<WorldfallBridge.WfRank>());
            rankKinds = ranks.Select(r => r.Kind).ToList();
            bool king = G(() => npc.isKing()), leader = G(() => npc.isCityLeader());
            bool cap = G(() => npc.isArmyGroupLeader()) || G(() => npc.army != null && npc.army.getCaptain() == npc);
            bool soldier = G(() => npc.is_profession_warrior);
            bool noble = rankKinds.Any(k => k == "lord" || k == "heir");
            return Bubbles.SocialLevel(king, leader, cap, noble, soldier, rankKinds);
        }

        /// <summary>The full bubble block for this being and this question (null when nothing could be read).</summary>
        public static string Build(Actor npc, Actor you, string question, bool pt, int maxChars)
        {
            if (npc == null) return null;
            double now = Now();
            int level = Level(npc, out var rankKinds);
            var list = new List<Bubble>();
            void Add(Func<Bubble> f, string what) { try { var b = f(); if (b != null) list.Add(b); } catch (Exception e) { Main.LogWarning("[GodBox] bubble " + what + " failed: " + e.Message); } }
            Add(() => Self(npc, you, pt, level, rankKinds), "self");
            Add(() => Family(npc, pt), "family");
            Add(() => Profession(npc, pt), "profession");
            if (G(() => npc.army) != null) Add(() => Bubbles.Get(BubbleScope.Army, "a" + npc.army.getID() + pt, now, () => Army(npc.army, pt)), "army");
            if (G(() => npc.hasClan())) Add(() => Bubbles.Get(BubbleScope.Clan, "c" + npc.clan.getID() + pt, now, () => Clan(npc.clan, pt)), "clan");
            if (npc.city != null) Add(() => Bubbles.Get(BubbleScope.City, "y" + npc.city.getID() + pt, now, () => City(npc.city, pt)), "city");
            if (G(() => npc.hasReligion())) Add(() => Bubbles.Get(BubbleScope.Religion, "r" + npc.religion.getID() + pt, now, () => Religion(npc.religion, pt)), "religion");
            if (G(() => npc.hasCulture())) Add(() => Bubbles.Get(BubbleScope.Culture, "u" + npc.culture.getID() + pt, now, () => Culture(npc.culture, pt)), "culture");
            var k = G(() => npc.kingdom);
            if (k != null && G(() => k.isCiv()))
            {
                Add(() => Bubbles.Get(BubbleScope.Kingdom, "k" + k.getID() + pt, now, () => Kingdom(k, pt)), "kingdom");
                if (Bubbles.TreasuryAccess(level >= 4, level >= 3, level >= 2, level >= 2, rankKinds))
                    Add(() => Bubbles.Get(BubbleScope.Treasury, "t" + k.getID() + pt, now, () => Treasury(k, pt)), "treasury");
            }
            Add(() => Bubbles.Get(BubbleScope.Species, "s" + G(() => npc.asset.id) + pt, now, () => Species(npc, pt)), "species");
            Add(() => WorldB(npc, pt), "world");   // per being: distance tags depend on where it lives (events are cached by WorldEvents)
            // secrets by access level
            var secrets = new List<Secret>();
            foreach (var b in list) secrets.AddRange(b.Secrets);
            var sl = Bubbles.SecretLines(secrets, level, pt);
            var conflicts = Conflicts(npc, pt);
            string block = Bubbles.Assemble(list, Bubbles.Relevant(question), pt, maxChars);
            if (string.IsNullOrWhiteSpace(block)) return null;
            var sb = new System.Text.StringBuilder();
            sb.Append(pt ? "O QUE VOCÊ SABE (bolhas de conhecimento; a mais próxima pesa mais; só use estes dados reais, nunca invente números, nomes ou acontecimentos):\n"
                         : "WHAT YOU KNOW (knowledge circles; the closest weighs most; use only these real facts, never invent numbers, names or events):\n");
            sb.Append(block);
            if (sl.Count > 0) sb.Append(pt ? "Segredos (guarde; só revele a quem confia): " : "Secrets (keep them; reveal only to someone you trust): ").Append(string.Join("; ", sl)).Append('\n');
            if (conflicts.Count > 0) sb.Append(pt ? "Identidade dividida: " : "Divided identity: ").Append(string.Join("; ", conflicts)).Append('\n');
            sb.Append(pt ? "Bolhas distantes você conhece de ouvir dizer: fale delas com dúvida (\"ouvi dizer\", \"contam as lendas\")."
                         : "Distant circles you know by hearsay: speak of them with doubt (\"I heard\", \"legends say\").");
            if (!pt)
            {   // v0.8.4 (multilanguage): the facts are in English, the words must be in the reply language
                string ln = null; try { if (!PromptBuilder.LanguageAuto(Main.Cfg)) ln = PromptBuilder.ReplyLanguageName(Main.Cfg); } catch { }
                if (ln != null && !Lang084.IsEnglish(ln) && !SafetyRules083.IsPtName(ln)) sb.Append(" Say all of this only in ").Append(ln).Append('.');
            }
            string s = sb.ToString();
            if (Bubbles.HasBannedWords(s)) s = System.Text.RegularExpressions.Regex.Replace(s, @"\b(token|tokens|llm|prompt)\b", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return s;
        }

        // ---------------- Self ----------------
        static Bubble Self(Actor a, Actor you, bool pt, int level, List<string> rankKinds)
        {
            var b = new Bubble { Scope = BubbleScope.Self, GroupId = "self", Title = L(pt, "Eu", "Me") };
            string name = G(() => a.getName()) ?? "?";
            b.Summary = name + ", " + G(() => a.getAge()) + L(pt, " anos, ", " years old, ") + Bubbles.SocialClass(level, pt);
            // current real task
            string task = G(() => a.hasTask() ? a.ai.task.getLocalizedText() : null);
            if (!string.IsNullOrWhiteSpace(task) && task != "???") b.Detail.Add(L(pt, "fazendo agora: ", "doing now: ") + System.Text.RegularExpressions.Regex.Replace(task, "<[^>]+>", "").Trim());
            // body
            var body = new List<string>();
            float hp = G(() => a.getHealthRatio(), -1f), nu = G(() => a.getNutritionRatio(), -1f), st = G(() => a.getStaminaRatio(), -1f);
            int mmax = G(() => a.getMaxMana()); float mn = G(() => a.getManaRatio(), -1f);
            if (hp >= 0) body.Add(L(pt, "vida ", "health ") + Word(hp, pt));
            if (nu >= 0) body.Add(nu < 0.3f ? L(pt, "com fome", "hungry") : nu > 0.7f ? L(pt, "bem alimentado", "well fed") : L(pt, "fome moderada", "a bit hungry"));
            if (st >= 0) body.Add(L(pt, "vigor ", "stamina ") + Word(st, pt));
            if (mmax > 0 && mn >= 0) body.Add(L(pt, "mana ", "mana ") + Word(mn, pt));
            if (body.Count > 0) b.Detail.Add(L(pt, "corpo: ", "body: ") + string.Join(", ", body));
            // strength vs city / kingdom
            float dmg = G(() => a.stats["damage"]);
            if (dmg > 0)
            {
                var pool = G(() => a.city != null ? a.city.units.ToList() : null) ?? new List<Actor>();
                var vals = pool.Where(u => u != null && G(() => u.isAlive() && u.isAdult())).Select(u => G(() => u.stats["damage"])).Where(v => v > 0).ToList();
                if (vals.Count >= 3)
                {
                    float avg = vals.Average(), max = vals.Max();
                    b.Detail.Add(L(pt, "força: ", "strength: ") + Bubbles.StrengthWord(dmg, avg, pt) + L(pt, " comparado à gente da cidade", " compared to the city's people")
                        + (dmg >= max ? L(pt, " (o mais forte da cidade)", " (the strongest in the city)") : ""));
                }
            }
            int money = G(() => a.money), loot = G(() => a.loot);
            if (money > 0 || loot > 0) b.Detail.Add(L(pt, "dinheiro próprio: ", "own money: ") + money + L(pt, " moedas", " coins") + (loot > 0 ? L(pt, ", saque ", ", loot ") + loot : ""));
            else b.Detail.Add(L(pt, "não tem dinheiro próprio", "has no money of its own"));
            var home = G(() => a.getHomeBuilding());
            b.Detail.Add(home != null ? L(pt, "tem casa (", "has a home (") + (G(() => GameLocalePt.Text(home.asset.id)) is string hn && hn.Length > 0 && !hn.Contains("_") ? hn : L(pt, "moradia", "dwelling")) + ")"
                                      : L(pt, "não tem casa", "has no home"));
            // traits -> behaviour guide
            var guides = new List<string>();
            try { foreach (var t in a.traits) { var g = Bubbles.TraitGuide(t.id, pt); if (g != null) guides.Add(g); if (guides.Count >= 5) break; } } catch { }
            if (guides.Count > 0) b.Detail.Add(L(pt, "como você age (pelos seus traços): ", "how you act (from your traits): ") + string.Join("; ", guides));
            // biome
            string biome = G(() => a.current_tile.getBiome()?.id);
            string bn = Bubbles.BiomeName(biome, pt), bt = Bubbles.BiomeTemperament(biome, pt);
            if (bn != null) b.Detail.Add(L(pt, "vive em ", "lives in ") + bn + (bt != null ? ": " + bt : ""));
            // Worldfall standing
            try
            {
                var ranks = WorldfallBridge.Ranks(a);
                if (ranks.Count > 0) b.Detail.Add(L(pt, "títulos: ", "titles: ") + string.Join(", ", ranks.Select(r => pt ? r.Pt ?? r.En : r.En)));
                if (WorldfallBridge.ServiceInfo(a, out bool so, out bool ca, out float merit, out int kills) && (so || ca))
                    b.Detail.Add(L(pt, "serviço militar: ", "military service: ") + (ca ? L(pt, "capitão", "captain") : L(pt, "soldado", "soldier")) + L(pt, ", mérito ", ", merit ") + merit.ToString("0") + L(pt, ", abates ", ", kills ") + kills);
                string ts = a.city != null ? WorldfallBridge.TownStanding(a, a.city) : null;
                if (!string.IsNullOrEmpty(ts)) b.Detail.Add(L(pt, "reputação na cidade: ", "town standing: ") + StandingPt(ts, pt));
            }
            catch { }
            return b;
        }
        static string Word(float r, bool pt) => r < 0.3f ? L(pt, "baixa", "low") : r > 0.7f ? L(pt, "boa", "good") : L(pt, "média", "medium");
        static string StandingPt(string s, bool pt)
        {
            if (!pt) return s;
            switch (s) { case "Outlaw": return "fora da lei"; case "Distrusted": return "malvisto"; case "Stranger": return "estranho"; case "Trusted": return "de confiança"; case "Honored": return "honrado"; case "Champion": return "campeão"; default: return "conhecido"; }
        }

        // ---------------- Family ----------------
        static Bubble Family(Actor a, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Family, GroupId = "fam", Title = L(pt, "Família", "Family") };
            var parts = new List<string>();
            string p1 = NameOrDead(a, G(() => a.data.parent_id_1, -1L), pt), p2 = NameOrDead(a, G(() => a.data.parent_id_2, -1L), pt);
            var par = new[] { p1, p2 }.Where(x => x != null).ToList();
            if (par.Count > 0) b.Detail.Add(L(pt, "pais: ", "parents: ") + string.Join(", ", par));
            string lover = G(() => a.lover != null && a.lover.isAlive() ? a.lover.getName() : null);
            if (lover != null) b.Detail.Add(L(pt, "cônjuge: ", "spouse: ") + lover);
            var kids = G(() => a.getChildren(false).Where(c => c != null && c.isAlive()).Select(c => c.getName()).Take(8).ToList(), new List<string>());
            if (kids.Count > 0) b.Detail.Add(L(pt, "filhos vivos: ", "living children: ") + string.Join(", ", kids));
            long i1 = G(() => a.data.parent_id_1, -1L), i2 = G(() => a.data.parent_id_2, -1L);
            if (i1 >= 0 || i2 >= 0)
            {
                var sib = new List<string>();
                try
                {
                    var pool = a.city != null ? a.city.units : (a.hasFamily() ? a.family.units : null);
                    if (pool != null) foreach (var u in pool)
                        if (u != null && u != a && u.isAlive() && ((i1 >= 0 && (u.data.parent_id_1 == i1 || u.data.parent_id_2 == i1)) || (i2 >= 0 && (u.data.parent_id_1 == i2 || u.data.parent_id_2 == i2)))) { sib.Add(u.getName()); if (sib.Count >= 6) break; }
                }
                catch { }
                if (sib.Count > 0) b.Detail.Add(L(pt, "irmãos vivos: ", "living siblings: ") + string.Join(", ", sib));
            }
            if (b.Detail.Count == 0) return null;
            string fam = G(() => a.hasFamily() ? a.family.name : null);
            b.Summary = (fam != null ? L(pt, "família ", "family ") + fam + ": " : "") + b.Detail.Count + L(pt, " laços conhecidos", " known ties");
            return b;
        }

        // ---------------- Profession ----------------
        static Bubble Profession(Actor a, bool pt)
        {
            string job = G(() => FactsBuilder.Job(a, pt));
            if (string.IsNullOrWhiteSpace(job)) return null;
            var b = new Bubble { Scope = BubbleScope.Profession, GroupId = "job", Title = L(pt, "Ofício", "Trade"), Summary = job };
            b.Detail.Add(L(pt, "o ofício molda o que você sabe e de que fala; fale do seu trabalho com as palavras dele", "your trade shapes what you know and talk about; speak of your work in its own words"));
            return b;
        }

        // ---------------- Army ----------------
        static Bubble Army(Army ar, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Army, GroupId = "army", Title = L(pt, "Exército", "Army") };
            int n = G(() => ar.countUnits());
            string cap = G(() => ar.getCaptain()?.getName());
            b.Summary = L(pt, "tropa com ", "troop of ") + n + L(pt, " guerreiros", " warriors") + (cap != null ? L(pt, ", capitão ", ", captain ") + cap : "");
            var k = G(() => ar.getKingdom());
            if (k != null && G(() => k.hasEnemies()))
            {
                var en = new List<string>();
                try { using (var l = k.getEnemiesKingdoms()) foreach (var e in l) { en.Add(e.name); if (en.Count >= 3) break; } } catch { }
                if (en.Count > 0) { b.Detail.Add(L(pt, "em guerra contra: ", "at war with: ") + string.Join(", ", en)); b.Opinion = L(pt, "o inimigo de guerra é ", "the war enemy is ") + en[0]; b.Secrets.Add(new Secret { Level = 2, Text = L(pt, "os planos de marcha da tropa contra " + en[0], "the troop's marching plans against " + en[0]) }); }
            }
            return b;
        }

        // ---------------- Clan ----------------
        static Bubble Clan(Clan c, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Clan, GroupId = "clan", Title = L(pt, "Clã", "Clan") };
            b.Summary = L(pt, "clã ", "clan ") + G(() => c.name) + ", " + G(() => c.countUnits()) + L(pt, " membros", " members");
            string tr = G(() => TraitNames(c.getTraits(), 4));
            if (tr != null) b.Detail.Add(L(pt, "tradições do clã: ", "clan traditions: ") + tr);
            long kills = G(() => c.data.total_kills);
            if (kills > 20) b.Secrets.Add(new Secret { Level = 2, Text = L(pt, "o clã tem sangue nas mãos (muitas mortes)", "the clan has blood on its hands (many killings)") });
            return b;
        }

        // ---------------- City ----------------
        static Bubble City(City c, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.City, GroupId = "city", Title = L(pt, "Cidade", "City") };
            int pop = G(() => c.getPopulationPeople()), bl = G(() => c.countBuildings()), houses = G(() => c.countBuildingsType("type_house", false));
            b.Summary = c.name + ": " + pop + L(pt, " habitantes, ", " people, ") + houses + L(pt, " casas e ", " houses and ") + Math.Max(0, bl - houses) + L(pt, " outros edifícios", " other buildings");
            int happy = G(() => c.countHappyUnits()), units = G(() => c.countUnits());
            if (units > 0) b.Detail.Add(L(pt, "felicidade: ", "happiness: ") + (happy * 100 / units) + L(pt, "% do povo está feliz", "% of the people are happy"));
            int food = G(() => c.getTotalFood()); b.Detail.Add(L(pt, "comida guardada: ", "stored food: ") + food);
            string lead = G(() => c.leader != null && c.leader.isAlive() ? c.leader.getName() : null);
            b.Detail.Add(lead != null ? L(pt, "líder: ", "leader: ") + lead : L(pt, "a cidade está sem líder", "the city has no leader"));
            int ren = G(() => c.getRenown()); if (ren > 0) b.Detail.Add(L(pt, "renome da cidade: ", "city renown: ") + ren);
            int gold = G(() => c.amount_gold);
            b.Secrets.Add(new Secret { Level = 3, Text = L(pt, "o cofre da cidade tem " + gold + " de ouro", "the city coffers hold " + gold + " gold") });
            if (units > 0 && happy * 2 < units) b.Opinion = L(pt, "o povo anda descontente", "the people are discontent");
            return b;
        }

        // ---------------- Religion ----------------
        static Bubble Religion(Religion r, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Religion, GroupId = "rel", Title = L(pt, "Religião", "Religion") };
            bool gods = G(() => GodPowers.CurrentReligion() == r);
            b.Summary = r.name + ", " + G(() => r.countUnits()) + L(pt, " fiéis", " faithful") + (gods ? L(pt, " (a religião do Deus verdadeiro)", " (the true God's religion)") : "");
            string tr = G(() => TraitNames(r.getTraits(), 4)); if (tr != null) b.Detail.Add(L(pt, "doutrina: ", "doctrine: ") + tr);
            string god = G(() => Gods.NameOf(r)); if (!string.IsNullOrEmpty(god)) b.Detail.Add(L(pt, "deus adorado: ", "god worshipped: ") + god);
            b.Opinion = gods ? L(pt, "quem segue outros deuses está no erro", "followers of other gods are mistaken") : L(pt, "desconfiança de hereges e de outras fés", "distrust of heretics and other faiths");
            return b;
        }

        // ---------------- Culture ----------------
        static Bubble Culture(Culture c, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Culture, GroupId = "cul", Title = L(pt, "Cultura", "Culture") };
            b.Summary = L(pt, "cultura ", "culture ") + c.name;
            string tr = G(() => TraitNames(c.getTraits(), 5)); if (tr != null) b.Detail.Add(L(pt, "costumes: ", "customs: ") + tr);
            if (G(() => c.hasTrait("true_roots"))) b.Opinion = L(pt, "raízes verdadeiras: fiéis à fé dos antepassados, nunca trocam de religião", "true roots: loyal to the ancestors' faith, never change religion");
            return b;
        }

        // ---------------- Kingdom ----------------
        static Bubble Kingdom(Kingdom k, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Kingdom, GroupId = "kin", Title = L(pt, "Reino", "Kingdom") };
            string king = G(() => k.king != null && k.king.isAlive() ? k.king.getName() : null);
            int cities = G(() => k.countCities()), pop = G(() => k.getPopulationPeople());
            b.Summary = k.name + ": " + cities + L(pt, " cidades, ", " cities, ") + pop + L(pt, " habitantes", " people") + (king != null ? L(pt, ", rei ", ", king ") + king : L(pt, ", sem rei", ", no king"));
            int food = 0, houses = 0, bl = G(() => k.countBuildings());
            try { foreach (var c in k.getCities()) { food += G(() => c.getTotalFood()); houses += G(() => c.countBuildingsType("type_house", false)); } } catch { }
            b.Detail.Add(L(pt, "comida do reino inteiro: ", "food in the whole kingdom: ") + food + L(pt, "; casas: ", "; houses: ") + houses + L(pt, "; outros edifícios: ", "; other buildings: ") + Math.Max(0, bl - houses));
            int ren = G(() => k.getRenown()); if (ren > 0) b.Detail.Add(L(pt, "renome: ", "renown: ") + ren);
            int hu = G(() => k.countHappyUnits()), un = G(() => k.countUnits()); if (un > 0) b.Detail.Add(L(pt, "felicidade: ", "happiness: ") + (hu * 100 / un) + "%");
            if (G(() => k.hasEnemies()))
            {
                var en = new List<string>();
                try { using (var l = k.getEnemiesKingdoms()) foreach (var e in l) { en.Add(e.name); if (en.Count >= 3) break; } } catch { }
                if (en.Count > 0) { b.Detail.Add(L(pt, "guerras: ", "wars: ") + string.Join(", ", en)); b.Opinion = L(pt, "ódio ao inimigo de guerra (", "hatred of the war enemy (") + en[0] + ")"; b.Secrets.Add(new Secret { Level = 3, Text = L(pt, "os planos de guerra do rei contra " + en[0], "the king's war plans against " + en[0]) }); }
            }
            b.Secrets.Add(new Secret { Level = 4, Text = L(pt, "quem é o mestre-espião do reino", "who the kingdom's spymaster is") });
            return b;
        }
        static Bubble Treasury(Kingdom k, bool pt)
        {
            int gold = 0; try { foreach (var c in k.getCities()) gold += G(() => c.amount_gold); } catch { }
            return new Bubble { Scope = BubbleScope.Treasury, GroupId = "tre", Title = L(pt, "Tesouro (só a elite)", "Treasury (elite only)"),
                Summary = L(pt, "o tesouro do reino soma ", "the kingdom treasury totals ") + gold + L(pt, " de ouro (assunto da elite; não espalhe)", " gold (elite matter; do not spread it)") };
        }

        // ---------------- Species ----------------
        static Bubble Species(Actor a, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.Species, GroupId = "sp", Title = L(pt, "Espécie", "Species") };
            string sp = G(() => FactsBuilder.Species(a)) ?? "?";
            b.Summary = sp;
            string id = G(() => a.asset.id);
            string lore = Bubbles.SpeciesLore(SpeciesVoice.Stem(id), pt); if (lore != null) b.Detail.Add(lore);
            string voice = SpeciesVoice.Guide(id, pt); if (voice != null) b.Detail.Add(voice);
            if (G(() => a.subspecies) != null) { string tr = G(() => TraitNames(a.subspecies.getTraits(), 5)); if (tr != null) b.Detail.Add(L(pt, "natureza do seu povo: ", "nature of your people: ") + tr); }
            if (G(() => a.language) != null) { string tr = G(() => TraitNames(a.language.getTraits(), 3)); b.Detail.Add(L(pt, "idioma: ", "language: ") + a.language.name + (tr != null ? " (" + tr + ")" : "")); }
            return b;
        }

        // ---------------- World ----------------
        static Bubble WorldB(Actor a, bool pt)
        {
            var b = new Bubble { Scope = BubbleScope.World, GroupId = "world", Title = L(pt, "Mundo", "World") };
            string era = G(() => WorldEra.Name(pt));
            b.Summary = L(pt, "ano ", "year ") + Main.CurrentYear() + (string.IsNullOrEmpty(era) ? "" : ", " + era);
            double now = Now(); bool elder = G(() => a.getAgeRatio()) > 0.7f;
            var t = G(() => a.current_tile); long myK = G(() => a.kingdom != null ? a.kingdom.getID() : -1L), myC = G(() => a.city != null ? a.city.getID() : -1L);
            bool punish = false; int n = 0;
            foreach (var e in G(() => WorldEvents.All().Reverse().Take(40).ToList(), new List<WorldEvents.Ev>()))
            {
                float dist = t != null && e.X >= 0 ? (float)Math.Sqrt((e.X - t.x) * (e.X - t.x) + (e.Y - t.y) * (e.Y - t.y)) : -1f;
                var d = Bubbles.DistanceTag(myC >= 0 && e.CityId == myC, myK >= 0 && e.KingdomId == myK, e.KingdomId >= 0, dist);
                double age = now - e.When;
                var r = Bubbles.Reach(d, age, elder);
                string txt = Bubbles.ReachText(r, (pt ? e.Pt : e.En) + (e.CityName != null ? L(pt, " perto de ", " near ") + e.CityName : "") + " (" + Bubbles.DistanceLabel(d, pt) + ")", pt);
                if (txt == null) continue;
                b.Detail.Add(txt); n++;
                if (e.Disaster && Bubbles.WondersPunishment(d, age)) punish = true;
                if (n >= 5) break;
            }
            if (punish) b.Opinion = L(pt, "desastres recentes perto de casa: você se pergunta se estão sendo punidos pelos deuses", "recent disasters near home: you wonder whether you are being punished by the gods");
            string legends = G(() => Legends(a, pt)); if (!string.IsNullOrEmpty(legends)) b.Detail.Add(legends);
            return b;
        }
        static string _legKey, _leg;
        static string Legends(Actor a, bool pt)
        {
            string key = Main.CurrentYear() / 5 + "|" + pt;
            if (_legKey == key && _leg != null) return _leg;
            var biomes = new Dictionary<string, int>();
            int volc = 0, gey = 0;
            try
            {
                foreach (var tile in World.world.tiles_list)
                {
                    string bid = tile.Type?.biome_asset?.id; if (bid != null) { biomes.TryGetValue(bid, out int c); biomes[bid] = c + 1; }
                    var bld = tile.building; if (bld != null && bld.asset != null) { string id = bld.asset.id; if (id.Contains("volcano")) volc++; else if (id.Contains("geyser")) gey++; }
                }
            }
            catch { }
            var parts = new List<string>();
            if (volc > 0) parts.Add(L(pt, "montanhas de fogo (vulcões) existem no mundo", "fire mountains (volcanoes) exist in the world"));
            if (gey > 0) parts.Add(L(pt, "fontes que cospem vapor (gêiseres)", "springs that spit steam (geysers)"));
            var top = biomes.OrderByDescending(x => x.Value).Select(x => Bubbles.BiomeName(x.Key, pt)).Where(x => x != null).Distinct().Take(4).ToList();
            if (top.Count > 0) parts.Add(L(pt, "terras conhecidas: ", "known lands: ") + string.Join(", ", top));
            var sps = new List<string>();
            try { foreach (Kingdom k in World.world.kingdoms) { if (k == null || !k.isAlive() || !k.isCiv()) continue; string s = FactsBuilder.KingdomSpecies(k, pt); if (s != null && !sps.Contains(s)) sps.Add(s); if (sps.Count >= 5) break; } } catch { }
            if (sps.Count > 1) parts.Add(L(pt, "povos do mundo: ", "peoples of the world: ") + string.Join(", ", sps));
            _legKey = key; _leg = parts.Count == 0 ? null : L(pt, "lendas e coisas que se contam: ", "legends and tales: ") + string.Join("; ", parts);
            return _leg;
        }

        // ---------------- identity conflicts ----------------
        static List<string> Conflicts(Actor a, bool pt)
        {
            string my = G(() => FactsBuilder.Species(a)), ks = G(() => a.kingdom != null && a.kingdom.isCiv() ? FactsBuilder.KingdomSpecies(a.kingdom, pt) : null);
            string myR = G(() => a.hasReligion() ? a.religion.name : null), cR = G(() => a.city?.getReligion()?.name);
            string myC = G(() => a.hasCulture() ? a.culture.name : null), cC = G(() => a.city?.getCulture()?.name);
            var r = Bubbles.IdentityConflicts(my, ks, myR, cR, myC, cC, false, pt);
            if (G(() => Gods.IsAdherent(a)) && G(() => GodFaith.TrueRoots(a)))
                r.Add(L(pt, "você segue Deus mas vem de um povo de raízes verdadeiras", "you follow God but come from a true-roots people"));
            return r;
        }
    }
}
