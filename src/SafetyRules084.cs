using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WorldfallAIChat
{
    /// <summary>v0.8.4: pure helpers (no game types; unit-tested): prayer answers, God reveal, help-chat language and
    /// "locate" questions, looser name matching, leader tracking by unit id and English for internal action results.</summary>
    public static class SafetyRules084
    {
        static string F(string s) => SafetyRules.Fold(s ?? "");

        // ---------- item 11: "eu te abençoo" without "sim" answers the prayer ----------
        static readonly Regex GrantRx = new Regex(
            @"\b(eu )?te (abencoo|abencoarei|curo|curarei|protejo|protegerei|concedo|perdoo)\b|\b(concedido|concedida|atendido|atendida|esta concedido|seja (curado|curada|abencoado|abencoada|protegido|protegida))\b"
          + @"|\b(atendo|concedo|ouvi) (a |o )?(tua|sua|teu|seu)? ?(prece|pedido|oracao|suplica)\b|\brecebe (a )?minha bencao\b|\bminha bencao\b"
          + @"|\bi (bless|heal|protect|grant|forgive) (you|thee)\b|\b(granted|so be it|be healed|be blessed)\b",
            RegexOptions.Compiled);
        static readonly Regex NegRx = new Regex(@"\b(nao|nunca|jamais|nem|recuso|nego|no|never|refuse|deny|not)\b", RegexOptions.Compiled);

        /// <summary>The player's free text clearly grants the prayer (no negation in the same message).</summary>
        public static bool GrantsPrayer(string text)
        {
            string f = F(text);
            return GrantRx.IsMatch(f) && !NegRx.IsMatch(f);
        }

        // ---------- item 6: God reveals himself to a being ----------
        static readonly Regex RevealRx = new Regex(
            @"\b(eu )?sou (o )?(teu |seu |vosso )?(deus|criador|senhor dos ceus|deus deste mundo)\b|\bquem (te )?fala (aqui )?e (o )?(teu |seu )?deus\b|\beu me revelo\b|\bme revelo a (ti|voce)\b|\bsou eu, (o )?(teu |seu )?deus\b"
          + @"|\bi am (your |thy |the )?(god|creator)\b|\bi reveal myself\b|\bthis is (your )?god speaking\b",
            RegexOptions.Compiled);
        public static bool IsGodReveal(string text) => RevealRx.IsMatch(F(text));

        // ---------- log bug (d): help chat language from the question itself ----------
        static readonly HashSet<string> PtW = new HashSet<string>("como onde que qual quais quem voce eu meu minha esta estao fazer funciona porque para pra nao sim isso essa esse ajuda posso tem profeta reino rei cidade oracao oracoes preces templo idioma mudar abrir".Split(' '));
        static readonly HashSet<string> EnW = new HashSet<string>("how where what which who you my is are do does the to why can help open change language prophet kingdom king city prayer prayers temple".Split(' '));
        /// <summary>true = Portuguese, false = English, null = cannot tell.</summary>
        public static bool? QuestionLanguage(string text)
        {
            string raw = (text ?? "").ToLowerInvariant();
            int pt = Regex.IsMatch(raw, "[ãõçáéíóúâêô]") ? 2 : 0, en = 0;
            foreach (var w in Regex.Split(F(text), @"[^a-z]+")) { if (w.Length == 0) continue; if (PtW.Contains(w)) pt++; if (EnW.Contains(w)) en++; }
            if (pt == en) return null;
            return pt > en;
        }

        // ---------- item 8: "onde está meu profeta?" / "onde fica o rei de X?" in the help chat ----------
        public class LocateQ { public string Kind; public string Name; }   // Kind: prophet | king | leader | person
        static readonly Regex LocRx = new Regex(@"\b(onde (esta|fica|anda|mora)|cade|localiz\w*|encontr\w*|ache|achar|marc\w*|mostr\w*|where is|where's|find|locate|show me|mark)\b", RegexOptions.Compiled);
        static readonly Regex ProphetRx = new Regex(@"\b(meus? profetas?|minhas? profetisas?|o profeta|a profetisa|my prophets?|the prophet)\b", RegexOptions.Compiled);
        static readonly Regex KingRx = new Regex(@"\b(rei|rainha|king|queen)\b (de |do |da |of (the )?)?([a-z][a-z' -]{1,30})", RegexOptions.Compiled);
        static readonly Regex LeaderRx = new Regex(@"\b(lider|leader|chefe)\b (de |do |da |of (the )?)?([a-z][a-z' -]{1,30})", RegexOptions.Compiled);
        static readonly Regex PersonRx = new Regex(@"\b(onde (esta|fica|anda|mora)|cade|where is|find|locate)\b (o |a |the )?([a-z][a-z'-]{2,30})", RegexOptions.Compiled);
        static readonly HashSet<string> NotNames = new HashSet<string>("o a meu minha seu sua the my your chat botao button janela window menu modelo model ollama config arquivo file opcao option tecla key aba tab templo temple religiao religion idioma language ajuda help".Split(' '));

        public static LocateQ ParseLocate(string text)
        {
            string f = F(text).Replace("?", " ").Replace("!", " ").Trim();
            if (!LocRx.IsMatch(f)) return null;
            if (ProphetRx.IsMatch(f)) return new LocateQ { Kind = "prophet" };
            var m = KingRx.Match(f);
            if (m.Success) return new LocateQ { Kind = "king", Name = Clean(m.Groups[4].Value) };
            m = LeaderRx.Match(f);
            if (m.Success) return new LocateQ { Kind = "leader", Name = Clean(m.Groups[4].Value) };
            m = PersonRx.Match(f);
            if (m.Success) { var n = Clean(m.Groups[4].Value); if (n.Length >= 3 && !NotNames.Contains(n.Split(' ')[0])) return new LocateQ { Kind = "person", Name = n }; }
            return null;
        }
        static string Clean(string s)
        {
            s = Regex.Replace(s ?? "", @"\b(reino|kingdom|cidade|city|nacao|nation|povo)\b", " ");
            s = Regex.Split(s, @"\b(e|and|no|na|in|com|with|pra|para|por favor|please|agora|now)\b")[0];
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        // ---------- log bug (g): looser name match ("aethina" -> "Aethatina") ----------
        /// <summary>Same first 3 letters and every letter of the query appears in order in the name (at most 3 extra letters).</summary>
        public static bool LooseName(string q, string name)
        {
            q = F(q); name = F(name);
            if (q.Length < 5 || name.Length < q.Length) return false;
            foreach (var w in name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries).Concat(new[] { name }))
            {
                if (w.Length < q.Length || w.Length - q.Length > 3 || !w.StartsWith(q.Substring(0, 3))) continue;
                int i = 0; foreach (char c in w) if (i < q.Length && c == q[i]) i++;
                if (i == q.Length) return true;
            }
            return false;
        }

        // ---------- log bug (a): rulers tracked by unit id (a rename is not a new leader) ----------
        public static string LeaderKey(long id, string name) => id + "|" + (name ?? "");
        /// <summary>0 = same person, same name; 1 = a different person; 2 = same person renamed; 3 = first sighting / old-format entry (no news).</summary>
        public static int LeaderChange(string stored, long id, string name, out string prevName, out bool prevDead)
        {
            prevName = null; prevDead = false;
            if (string.IsNullOrEmpty(stored)) return 3;
            string s = stored;
            if (s.StartsWith("(morto) ")) { prevDead = true; s = s.Substring(8); }
            int bar = s.IndexOf('|');
            if (bar <= 0 || !long.TryParse(s.Substring(0, bar), out long oldId)) { prevName = s; return 3; }
            prevName = s.Substring(bar + 1);
            if (oldId == id) return prevName == name ? 0 : 2;
            return 1;
        }

        // ---------- item 11: internal action result text in English ----------
        static readonly KeyValuePair<string, string>[] PtEn = new[]
        {
            P("só anda com o mundo rodando", "only walks while the world is running"), P("ação desconhecida", "unknown action"), P("só em parte", "only partly"),
            P("não mora em nenhuma cidade", "does not live in any city"), P("não consegue atacar", "cannot attack"), P("é criança", "is a child"),
            P("worldfall indisponível ou sem unidade possuída", "Worldfall unavailable or no possessed unit"), P("só os deuses podem teletransportar alguém", "only the gods can teleport someone"),
            P("só os deuses podem fazer isso", "only the gods can do that"), P("só deus pode mandar erguer um templo assim", "only God can order a temple like that"),
            P("sem unidade possuída para seguir", "no possessed unit to follow"), P("sem reino", "no kingdom"), P("quem pediu já está aqui", "whoever asked is already here"),
            P("precisa da segunda confirmação", "needs the second confirmation"), P("o personagem já morreu", "the character already died"), P("o personagem morreu", "the character died"),
            P("o jogo não", "the game did not"), P("não vai atacar quem deu a ordem", "will not attack whoever gave the order"), P("não tem religião para pregar", "has no religion to preach"),
            P("não segue a religião de deus", "does not follow God's religion"), P("não pertence a um reino", "does not belong to a kingdom"), P("não está amaldiçoado", "is not cursed"),
            P("não estava seguindo ninguém", "was not following anyone"), P("não estamos em guerra com", "we are not at war with"), P("já estamos em guerra com", "we are already at war with"),
            P("nome inválido ou não dito", "invalid or missing name"), P("nenhum guerreiro do reino alcança", "no warrior of the kingdom can reach"), P("não existe nenhuma cidade", "there is no city"),
            P("não existe cidade chamada", "there is no city called"), P("não há adulto disponível para ser colono", "no adult available as a settler"), P("já é profeta de", "is already a prophet of"),
            P("já é guerreiro", "is already a warrior"), P("já trabalha como", "already works as"), P("já se chama assim", "already has that name"), P("já está em", "is already in"),
            P("já estava com a saúde cheia", "was already at full health"), P("função desconhecida", "unknown job"), P("esta espécie não pode ter religião", "this species cannot have a religion"),
            P("deus ainda não tem religião no mundo", "God has no religion in the world yet"), P("guerra declarada", "war declared"), P("paz feita entre", "peace made between"),
            P("saúde restaurada", "health restored"), P("recado entregue a", "message delivered to"), P("vai levar o recado a", "will take the message to"), P("passa a seguir", "now follows"),
            P("parou de seguir", "stopped following"), P("ganhou o traço", "gained the trait"), P("ganhou o(s) traço(s)", "gained the trait(s)"), P("perdeu o traço", "lost the trait"), P("perdeu", "lost"),
            P("tornou-se", "became"), P("indo até", "walking to"), P("guiando até", "guiding to"), P("atributos", "stats"), P("vida", "health"), P("dano", "damage"),
            P("abençoado", "blessed"), P("amaldiçoado", "cursed"), P("azarado", "unlucky"), P("feito", "done"), P("recusado", "refused"), P("falhou", "failed"), P("sem_efeito", "no effect"),
            P("em_andamento", "in progress"), P("cidade", "city"), P("reino", "kingdom"), P("contra", "against"), P(" e ", " and "), P(" de ", " of "), P(" com ", " with "), P(" não ", " not "),
            P("guerreiros", "warriors"), P("erro", "error"),
            P("tem raízes verdadeiras (traço da cultura): nunca troca de fé, nem para ser profeta", "has true roots (culture trait): never changes faith, not even to be a prophet"),
            P("atender a prece", "answer the prayer"), P("comida", "food"), P("fome saciada", "hunger sated"),
        };
        static KeyValuePair<string, string> P(string a, string b) => new KeyValuePair<string, string>(a, b);

        /// <summary>Best-effort English for the mod's own Portuguese result text (phrase table, longest first; names untouched).</summary>
        public static string ResultTextEn(string pt)
        {
            if (string.IsNullOrEmpty(pt)) return pt;
            string s = pt;
            foreach (var kv in PtEn.OrderByDescending(k => k.Key.Length))
                s = Regex.Replace(s, (char.IsLetter(kv.Key[0]) ? @"\b" : "") + Regex.Escape(kv.Key) + (char.IsLetter(kv.Key[kv.Key.Length - 1]) || kv.Key.EndsWith(")") ? @"(?!\w)" : ""), kv.Value.Replace("$", "$$"), RegexOptions.IgnoreCase);
            return s;
        }
    }
}
