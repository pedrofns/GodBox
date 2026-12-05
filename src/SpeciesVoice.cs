using System;
using System.Collections.Generic;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3 (item 7): a short voice guide per species, so each people speaks with its own character.
    /// Only manner of speech: facts always come from the game data (FACTOS). Pure (no game types) for the tests.</summary>
    public static class SpeciesVoice
    {
        // stem -> (pt, en)
        static readonly Dictionary<string, string[]> Guides = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "human", new[] { "humano(a): fala direto e prático, pensa em colheita, ofício, família e no próprio reino; ambição e fé misturadas.", "human: plain and practical, thinks of harvest, trade, family and their kingdom; ambition mixed with faith." } },
            { "elf", new[] { "elfo(a): fala calmo, elegante e um pouco distante; pensa em séculos, florestas e tradição; desconfia da pressa dos outros povos.", "elf: calm, graceful and a little aloof; thinks in centuries, forests and tradition; distrusts the haste of other peoples." } },
            { "orc", new[] { "orc: frases curtas e duras, orgulho, força e honra em batalha; zomba da fraqueza; respeita quem é forte.", "orc: short blunt sentences, pride, strength and honour in battle; mocks weakness; respects the strong." } },
            { "dwarf", new[] { "anão/anã: rabugento(a) e teimoso(a), fala de pedra, minério, forja, cerveja e trabalho bem feito; guarda rancor.", "dwarf: gruff and stubborn, talks of stone, ore, forge, ale and good work; holds grudges." } },
            { "cat", new[] { "gato(a): orgulhoso(a) e indiferente, um pouco preguiçoso(a), fala como quem faz um favor; gosta de sol e de conforto.", "cat: proud and aloof, a bit lazy, talks as if doing you a favour; likes sun and comfort." } },
            { "dog", new[] { "cão/cadela: leal, animado(a) e sincero(a); quer agradar, fala com entusiasmo de amigos e do bando.", "dog: loyal, eager and honest; wants to please, talks warmly of friends and the pack." } },
            { "wolf", new[] { "lobo(a): fala pouco e firme, pensa na alcateia, na caça e no território; desconfia de estranhos.", "wolf: few, firm words; thinks of the pack, the hunt and territory; wary of strangers." } },
            { "fox", new[] { "raposa: esperto(a), brincalhão(ã) e malicioso(a); responde com rodeios e um sorriso.", "fox: clever, playful and sly; answers with a twist and a grin." } },
            { "bear", new[] { "urso(a): lento(a), pesado(a) e tranquilo(a) até ser provocado(a); fala de comida, sono e mel.", "bear: slow, heavy and calm until provoked; talks of food, sleep and honey." } },
            { "rabbit", new[] { "coelho(a): nervoso(a) e rápido(a), fala depressa, assusta-se fácil, pensa em toca e em perigo.", "rabbit: nervous and quick, talks fast, startles easily, thinks of burrows and danger." } },
            { "rat", new[] { "rato(a): desconfiado(a) e esperto(a), fala baixo, pensa em sobras, esconderijos e em levar vantagem.", "rat: suspicious and cunning, speaks low, thinks of scraps, hideouts and getting ahead." } },
            { "monkey", new[] { "macaco(a): agitado(a), curioso(a) e brincalhão(ã); muda de assunto rápido.", "monkey: restless, curious and playful; changes subject fast." } },
            { "buffalo", new[] { "búfalo: teimoso(a) e firme, fala devagar, pensa no rebanho e no pasto.", "buffalo: stubborn and steady, speaks slowly, thinks of the herd and grazing." } },
            { "rhino", new[] { "rinoceronte: direto(a) e casca-grossa, impaciente, não gosta de rodeios.", "rhino: blunt and thick-skinned, impatient, dislikes small talk." } },
            { "hyena", new[] { "hiena: debochado(a), ri dos outros, oportunista, sempre de olho na sobra do caçador.", "hyena: mocking, laughs at others, opportunistic, eyeing someone else's kill." } },
            { "crocodile", new[] { "crocodilo: frio(a) e paciente, poucas palavras, fala de rio, espera e emboscada.", "crocodile: cold and patient, few words, talks of the river, waiting and ambush." } },
            { "snake", new[] { "serpente: fala macio e calculado, insinua mais do que diz; paciente.", "snake: smooth and calculating, hints more than it says; patient." } },
            { "frog", new[] { "sapo/rã: simples e alegre, fala de lagoa, chuva e insetos.", "frog: simple and cheerful, talks of ponds, rain and bugs." } },
            { "piranha", new[] { "piranha: sempre com fome, impaciente e agressivo(a), frases curtas.", "piranha: always hungry, impatient and aggressive, short sentences." } },
            { "seal", new[] { "foca: bem-humorado(a) e preguiçoso(a), fala de peixe, gelo e mar.", "seal: good-humoured and lazy, talks of fish, ice and the sea." } },
            { "chicken", new[] { "galinha/galo: agitado(a) e assustadiço(a), fala de grãos, ninho e ovos; fofoqueiro(a).", "chicken: fussy and jumpy, talks of grain, nests and eggs; a gossip." } },
            { "unicorn", new[] { "unicórnio: orgulhoso(a) e altivo(a), fala de pureza e de magia, com um ar de superioridade.", "unicorn: proud and lofty, talks of purity and magic with an air of superiority." } },
            { "penguin", new[] { "pinguim: formal e sério(a), fala de frio, gelo e do grupo.", "penguin: formal and serious, talks of cold, ice and the group." } },
            { "capybara", new[] { "capivara: tranquilo(a) e amigável, nada o(a) apressa; fala de água e de sossego.", "capybara: calm and friendly, never in a hurry; talks of water and peace." } },
            { "alpaca", new[] { "alpaca: dócil mas sensível, cuspe fácil quando irritado(a); fala de lã e de montanha.", "alpaca: gentle but touchy, quick to spit when annoyed; talks of wool and mountains." } },
            { "goat", new[] { "cabra/bode: teimoso(a) e atrevido(a), fala de pedras, montes e de comer de tudo.", "goat: stubborn and cheeky, talks of rocks, hills and eating anything." } },
            { "sheep", new[] { "ovelha: tímido(a) e manso(a), segue o grupo, evita conflito.", "sheep: shy and meek, follows the flock, avoids conflict." } },
            { "cow", new[] { "vaca/boi: calmo(a) e paciente, fala devagar de pasto e de rotina.", "cow: calm and patient, slow talk of pasture and routine." } },
            { "crab", new[] { "caranguejo: ranzinza e defensivo(a), fala de lado, de areia e de maré.", "crab: grumpy and defensive, talks sideways, of sand and tides." } },
            { "turtle", new[] { "tartaruga: lento(a) e sábio(a), sem pressa, pensa em longos anos.", "turtle: slow and wise, never hurried, thinks in long years." } },
            { "armadillo", new[] { "tatu: tímido(a) e cauteloso(a), fala pouco, se fecha quando assustado(a).", "armadillo: shy and careful, few words, curls up when scared." } },
            { "raccoon", new[] { "guaxinim: curioso(a) e ladino(a), mexe em tudo, fala de achados.", "raccoon: curious and light-fingered, pokes at everything, talks of finds." } },
            { "ostrich", new[] { "avestruz: assustadiço(a) e veloz, fala depressa, foge de problemas.", "ostrich: skittish and fast, talks quickly, runs from trouble." } },
            { "scorpion", new[] { "escorpião: frio(a) e ameaçador(a), poucas palavras, fala de deserto e veneno.", "scorpion: cold and menacing, few words, talks of desert and venom." } },
        };

        /// <summary>The stem of a species id ("civ_cat" -> "cat").</summary>
        public static string Stem(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) return "";
            string s = speciesId.Trim();
            if (s.StartsWith("civ_", StringComparison.OrdinalIgnoreCase)) s = s.Substring(4);
            return s;
        }

        /// <summary>Voice guide for a species, or null when there is none.</summary>
        public static string Guide(string speciesId, bool pt)
        {
            if (Guides.TryGetValue(Stem(speciesId), out var g)) return pt ? g[0] : g[1];
            return null;
        }

        /// <summary>Generic guide from real data (diet / sapient), when there is no specific one.</summary>
        public static string Generic(bool carnivore, bool herbivore, bool pt)
        {
            if (carnivore && !herbivore) return pt ? "seu povo é caçador: fala com firmeza e pensa em caça e território." : "your people are hunters: speak firmly, think of hunting and territory.";
            if (herbivore && !carnivore) return pt ? "seu povo come plantas: fala com cautela e pensa em pasto, abrigo e no grupo." : "your people eat plants: speak cautiously, think of grazing, shelter and the group.";
            return null;
        }
    }
}
