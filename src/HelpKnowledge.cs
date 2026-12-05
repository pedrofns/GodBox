using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3 (item 5): the built-in knowledge the help chat ("?" button) answers from. Only GodBox and the
    /// Worldfall features GodBox uses; nothing about other mods. Pure (no game types) for the tests.</summary>
    public static class HelpKnowledge
    {
        public class Topic { public string Id; public string[] Keys; public string Pt, En; }

        public static readonly Topic[] Topics =
        {
            new Topic { Id = "overview", Keys = new[] { "godbox", "mod", "o que", "what", "deus", "god" },
                Pt = "GodBox: você é Deus no mundo do WorldBox. Fala com qualquer criatura por uma IA (LLM), abençoa, amaldiçoa, declara guerras e pazes, cria a sua religião e a espalha por profetas, e caminha entre os mortais como Avatar. Cada criatura responde de acordo com quem ela é no jogo (espécie, idade, trabalho, reino, cidade, família, traços, guerras) e lembra das conversas. Com o Worldfall instalado (recomendado) também dá para conversar em primeira pessoa e usar o Avatar; sem ele, só a voz de Deus.",
                En = "GodBox: you are God inside the WorldBox world. Talk to any creature through an AI model (LLM), bless, curse, declare wars and peace, create your religion and spread it through prophets, and walk among mortals as an Avatar. Each creature answers as who it really is in the game (species, age, job, kingdom, city, family, traits, wars) and remembers your talks. With Worldfall installed (recommended) you can also talk in first person and use the Avatar; without it, only God's voice works." },
            new Topic { Id = "open_chat", Keys = new[] { "conversar", "abrir", "chat", "f3", "falar", "talk", "open", "button", "botao", "tecla", "hotkey" },
                Pt = "Como abrir a conversa: (1) clique numa criatura para abrir a janela de inspeção e use o botão \"Conversar com <nome> (F3)\"; (2) com uma criatura selecionada aperte F3 (F3 ou Esc fecham); (3) no Worldfall, possua uma criatura (G), chegue perto de alguém, aperte E e escolha a opção de conversa livre (IA). Enquanto o chat está aberto o mundo pausa e as teclas do jogo ficam bloqueadas para você digitar.",
                En = "How to open a chat: (1) click a creature to open its inspect window and use the \"Talk to <name> (F3)\" button; (2) with a creature selected press F3 (F3 or Esc close it); (3) in Worldfall, possess a creature (G), walk up to someone, press E and pick the free talk (AI) option. While the chat is open the world pauses and game keys are blocked so you can type." },
            new Topic { Id = "who_speaks", Keys = new[] { "quem", "voz", "ceu", "possuir", "possuido", "primeira pessoa", "voice", "possess", "first person", "corpo", "body" },
                Pt = "Quem fala: sem possuir ninguém, você é a voz de Deus, uma voz na cabeça da criatura (ela não vê nada). Possuindo um corpo no Worldfall (primeira pessoa), você é aquela pessoa: os outros falam com ela, não com Deus, e ela não tem poderes divinos. Deus age no mundo só pela voz do chat e pelo Avatar de Deus.",
                En = "Who speaks: when you possess no one, you are God's voice, a voice in the creature's head (it sees nothing). When you possess a body in Worldfall (first person), you ARE that person: others talk to that person, not to God, and it has no divine powers. God acts in the world only through the chat voice and the Avatar of God." },
            new Topic { Id = "powers", Keys = new[] { "poder", "poderes", "abencoar", "amaldicoar", "curar", "matar", "raio", "traco", "arma", "armadura", "power", "bless", "curse", "heal", "kill", "trait", "weapon", "armor" },
                Pt = "Poderes de Deus (pela voz no chat): dar ou tirar traços, abençoar, amaldiçoar e tirar a maldição, dar arma ou armadura (materiais reais do jogo), curar e matar (raio). Ações fortes pedem confirmação (sim/não). A maldição usa o estado real \"amaldiçoado\" do jogo e o traço azarado. Personalidades rebeldes podem desobedecer ordens (não poderes).",
                En = "God's powers (through the chat voice): give or remove traits, bless, curse and lift a curse, give a weapon or armour (real game materials), heal and kill (lightning). Strong actions ask for confirmation (yes/no). The curse uses the game's real \"cursed\" status and the unlucky trait. Rebellious personalities may defy orders (not powers)." },
            new Topic { Id = "orders", Keys = new[] { "ordem", "ordens", "guerra", "paz", "atacar", "seguir", "guiar", "onde", "chamar", "recado", "vila", "trabalho", "order", "war", "peace", "attack", "follow", "guide", "where", "summon", "message", "village", "job" },
                Pt = "Ordens pelo chat: mudar nome (só Deus ou o rei), seguir/parar, me leve até X, onde está X (câmera + estrela), atacar alguém, mudar trabalho, fundar vila, chamar/trazer alguém, levar recado, declarar guerra, fazer paz e atacar cidade (com confirmação). NPCs podem recusar se forem rebeldes, inimigos ou de posição mais alta. Os números e nomes vêm do jogo de verdade.",
                En = "Orders in chat: rename (only God or the king), follow/stop, take me to X, where is X (camera + star), attack someone, change job, found a village, summon someone, carry a message, declare war, make peace and attack a city (with confirmation). NPCs may refuse if rebellious, enemies or of higher rank. Numbers and names come from the real game." },
            new Topic { Id = "religion", Keys = new[] { "religiao", "fe", "profeta", "profetisa", "pregar", "converter", "templo", "livro", "religion", "faith", "prophet", "preach", "convert", "temple", "book", "raizes", "roots" },
                Pt = "Religião de Deus: crie pela janela \"Religião de Deus\" (aba GodBox) ou fazendo o primeiro profeta (\"você será meu profeta\"); é sempre uma religião NOVA do jogo e começa só com o profeta. Profetas pregam de verdade: cada pessoa tem uma chance de se converter; quem tem cultura com \"raízes verdadeiras\" (por exemplo os elfos) nunca troca de fé. Uma cidade adota a fé quando a maioria a segue, e o reino quando a maioria das cidades adota. Também dá para pedir um templo e um livro sagrado (com confirmação) e retirar o dom de profeta.",
                En = "God's religion: create it in the \"God's Religion\" window (GodBox tab) or by making the first prophet (\"you will be my prophet\"); it is always a NEW game religion and starts with only the prophet. Prophets really preach: each person has a chance to convert; people whose culture has \"true roots\" (elves, for example) never change faith. A city adopts the faith when most of its people follow it, and the kingdom when most of its cities adopt it. You can also ask for a temple and a holy book (with confirmation) and revoke a prophet." },
            new Topic { Id = "prayers", Keys = new[] { "oracao", "oracoes", "rezar", "pedido", "pedidos", "devoto", "devotos", "prayer", "pray", "devotee", "misericordia", "mercy" },
                Pt = "Orações dos devotos: quem segue a religião de Deus às vezes reza pedindo algo de que precisa de verdade (comida, cura, armadura, arma, bênção); quem está quase morrendo pode implorar misericórdia. Cada devoto reza no máximo uma vez a cada 5 anos do jogo, um pedido por vez. Aparece um aviso na tela (no mapa e no modo Avatar) e o chat pergunta se você atende (sim/não). Só no \"sim\" o mod dá o item ou o efeito real do jogo.",
                En = "Devotee prayers: followers of God's religion sometimes pray for something they really need (food, healing, armour, a weapon, a blessing); someone close to death may beg for mercy. Each devotee prays at most once every 5 game years, one request at a time. A notice appears on screen (on the map and in Avatar mode) and the chat asks whether you grant it (yes/no). Only on \"yes\" does the mod give the real game item or effect." },
            new Topic { Id = "avatar", Keys = new[] { "avatar", "orbe", "luz", "magia", "magias", "spell", "spells", "imortal", "light orb" },
                Pt = "Avatar de Deus (aba GodBox, precisa do Worldfall): Deus caminha no mundo num corpo de Orbe de Luz, imortal e invencível, com as 12 magias reais do jogo (teleporte, raio, tornado, maldição, fogo, silêncio, chuva de sangue, sementes, vegetação, esqueleto, escudo, cura). Para lançar: Tab > Magia no Worldfall, escolha a magia e aperte X. Com o Avatar, os NPCs veem Deus em pessoa.",
                En = "Avatar of God (GodBox tab, needs Worldfall): God walks the world in a Light Orb body, immortal and invincible, with the game's 12 real spells (teleport, lightning, tornado, curse, fire, silence, blood rain, seeds, vegetation, skeleton, shield, cure). To cast: Tab > Magic in Worldfall, pick the spell and press X. With the Avatar, NPCs see God in person." },
            new Topic { Id = "worldfall", Keys = new[] { "worldfall", "primeira pessoa", "menu e", "cronica", "opiniao", "first person", "chronicle", "opinion", "possuir", "possess" },
                Pt = "Worldfall (mod opcional, recomendado): deixa você possuir uma criatura (G) e jogar em primeira pessoa, com menu de conversa na tecla E. O GodBox acrescenta a opção de conversa livre (IA) nesse menu e usa a crônica do Worldfall (família, memórias e opinião do NPC sobre você). Possuindo alguém, o que você pede no chat pode virar uma ação real do menu E do Worldfall (dar ouro, comprar, casar, pedir trabalho...), com as regras e recusas do próprio Worldfall.",
                En = "Worldfall (optional mod, recommended): lets you possess a creature (G) and play in first person, with a talk menu on E. GodBox adds the free talk (AI) option to that menu and uses Worldfall's chronicle (family, memories and the NPC's opinion of you). While possessing someone, what you ask in chat can become a real Worldfall E-menu action (give gold, buy, marry, ask for work...), with Worldfall's own rules and refusals." },
            new Topic { Id = "language", Keys = new[] { "idioma", "lingua", "portugues", "ingles", "language", "english", "portuguese", "reply_language" },
                Pt = "Idioma: a interface do GodBox segue o idioma escolhido no WorldBox (português quando o jogo está em português, inglês nos outros). As respostas dos NPCs também seguem o idioma do jogo (\"reply_language\": \"game\" no config.json); dá para fixar outro idioma (por exemplo \"English\") ou usar \"auto\" (o idioma em que você escreve). O idioma do Worldfall não é alterado.",
                En = "Language: GodBox's interface follows the language chosen in WorldBox (Portuguese when the game is in Portuguese, English otherwise). NPC replies also follow the game language (\"reply_language\": \"game\" in config.json); you can force another language (for example \"English\") or use \"auto\" (the language you type in). Worldfall's own language is not changed." },
            new Topic { Id = "setup", Keys = new[] { "ollama", "modelo", "model", "config", "chave", "api", "key", "instalar", "install", "erro", "error", "lento", "slow", "qwen" },
                Pt = "Modelo de IA: por padrão o Ollama local (http://localhost:11434/v1) com qwen2.5:7b, grátis e sem chave. Instale o Ollama, rode \"ollama pull qwen2.5:7b\" e deixe-o aberto. O config.json fica em AppData\\LocalLow\\mkarpenko\\WorldBox\\WorldfallAIChat (botão \"Abrir pasta\" no chat); depois de editar, use \"Recarregar config\". Também dá para usar uma API compatível com OpenAI com a sua própria chave.",
                En = "AI model: by default local Ollama (http://localhost:11434/v1) with qwen2.5:7b, free and with no key. Install Ollama, run \"ollama pull qwen2.5:7b\" and keep it open. config.json lives in AppData\\LocalLow\\mkarpenko\\WorldBox\\WorldfallAIChat (\"Open folder\" button in the chat); after editing, use \"Reload config\". You can also use any OpenAI-compatible API with your own key." },
            new Topic { Id = "memory", Keys = new[] { "memoria", "lembrar", "esquecer", "boato", "boatos", "rumor", "memory", "remember", "forget", "mortes", "deaths" },
                Pt = "Memória: cada criatura lembra das conversas (resumidas quando ficam longas); \"Esquecer memória\" apaga o que ela lembra de você. Acontecimentos marcantes viram boatos na cidade, e a crônica de mortes registra mortes de gente notável. Na primeira pessoa, cada NPC só sabe de você o que a sua fama permite.",
                En = "Memory: each creature remembers your talks (summarized when long); \"Forget memory\" clears what it remembers of you. Notable events become rumours in the city, and the death chronicle records notable deaths. In first person, each NPC only knows about you what your fame allows." },
            new Topic { Id = "eras", Keys = new[] { "era", "eras", "idade", "age", "ages", "epoca" },
                Pt = "Eras do mundo: os NPCs sabem em que era do WorldBox o mundo está (nome real do jogo) e o que ela faz de verdade (por exemplo noite, inverno, chuva, caos), e comentam isso nas conversas.",
                En = "World ages: NPCs know which WorldBox age the world is in (the game's real name) and what it really does (night, winter, rain, chaos...), and mention it in conversation." },
        };

        static string Fold(string s) => SafetyRules.Fold(s ?? "");

        /// <summary>The topics most related to a question (always includes the overview), best first.</summary>
        public static List<Topic> Relevant(string question, int max = 4)
        {
            string q = " " + Regex.Replace(Fold(question), @"[^\p{L}\p{N}_ ]", " ") + " ";
            var scored = Topics.Select(t => new { t, s = t.Keys.Count(k => q.Contains(" " + Fold(k) + " ") || (k.Length >= 5 && q.Contains(Fold(k)))) })
                .Where(x => x.s > 0).OrderByDescending(x => x.s).Select(x => x.t).Take(max).ToList();
            var ov = Topics[0];
            if (!scored.Contains(ov)) { if (scored.Count >= max) scored.RemoveAt(scored.Count - 1); scored.Insert(0, ov); }
            return scored;
        }

        /// <summary>Knowledge text to give the model for a question.</summary>
        public static string For(string question, bool pt)
            => string.Join("\n", Relevant(question).Select(t => "- " + (pt ? t.Pt : t.En)));
    }
}
