# Changelog

## 0.8.5 — chat window fix for Worldfall 0.9.9+ / correção da janela de conversa no Worldfall 0.9.9+


### EN

- Fixed: the chat window did not open with Worldfall 0.9.9 or newer ("Could not show the chat window"; Player.log: "Getting control 0's position in a group with only 0 controls when doing repaint" in ChatWindow.DrawPanel). Worldfall now turns off Unity's GUI layout pass for its own GUI, where GodBox draws the chat. GodBox turns it back on only while the chat is open and gives Worldfall its setting back when the chat closes.
- Worldfall: Fantasy First Person is now a required item.

### PT

- Corrigido: a janela de conversa não abria com o Worldfall 0.9.9 ou mais novo ("Não foi possível mostrar a janela de conversa"; no Player.log: "Getting control 0's position in a group with only 0 controls when doing repaint" em ChatWindow.DrawPanel). O Worldfall agora desliga a etapa de layout da interface do Unity na própria interface, onde o GodBox desenha o chat. O GodBox religa só enquanto o chat está aberto e devolve a configuração do Worldfall quando o chat fecha.
- O Worldfall: Fantasy First Person agora é item obrigatório.

## 0.8.4 — knowledge circles, self-knowledge, world news, prayers, multilanguage / bolhas de conhecimento, autoconhecimento, notícias do mundo, orações, multilíngue


### EN

- Multilanguage: NPCs, prayers, the knowledge block and the help chat answer in the WorldBox language, for all 38 game languages (names of people, cities, kingdoms and gods kept as written; traits and species named as the game names them). The mod UI (tab, powers, buttons, notices, prayers, help, errors, Ollama messages) is translated into English, Portuguese, Spanish, German, French, Russian and Chinese (Simplified and Traditional); other languages show it in English. "reply_language" in config.json still overrides (e.g. "Spanish", "Deutsch", "fr").
- Knowledge circles: each being knows what its groups know (Me, Family, Trade, Army, Clan, City, Religion, Culture, Kingdom, Species, World), all from real game data. The closest circle weighs most; the circle tied to your question comes in detail, the rest summarised (small enough for qwen2.5:7b). Turn off with "knowledge_bubbles": false (= the 0.8.3 prompt).
- Self-knowledge: current real task, hunger, health, stamina and mana, strength compared to the city, own money and home, parents, siblings, living children and spouse, a behaviour guide per trait, the biome shaping the temperament, social class and Worldfall titles/merit/standing.
- City and kingdom: houses and other buildings, happiness, renown, kingdom food. The treasury is known only by leaders, kings, knights, lords and nobles.
- Secrets with access levels (treasury, war plans, the Worldfall spymaster, clan crimes): some know, others only suspect. Divided identities (e.g. an elf in a human kingdom).
- World: legends about what is really on the map (volcanoes, geysers, biomes, peoples); recent disasters with their distance (my city, nearby, my kingdom, another kingdom, far away); news travels and turns into legend; NPCs wonder if they are being punished.
- God: a being recognises God only if God revealed Himself to it or it follows God's religion.
- Prayers: a button on the notice opens the chat with the devotee; "hear prayers" toggle in the GodBox tab; an unanswered prayer is denied after 2 game years; "I bless you" counts as yes.
- Help "?": locates a person (a prophet, a king...) and puts a star on them on the map.
- The "Talk to <name> (F3)" button moved above the name tab of the unit window, opaque.
- True-roots units are never picked as founding prophet; action results and the last untranslated messages now in English too.
- Chat typing fix: F3 or the Talk button opens one window with the cursor already in the text box (no click needed). Another chat mod that also opens on F3 (e.g. "NPC Chat AI") no longer keeps the keyboard; GodBox warns once and opens beside it. Turn the other mod off in the NML mod list.

### PT

- Multilíngue: NPCs, orações, o bloco de conhecimento e o chat de ajuda respondem no idioma do WorldBox, nos 38 idiomas do jogo (nomes de pessoas, cidades, reinos e deuses ficam como estão; traços e espécies com o nome que o jogo usa). A interface do mod (aba, poderes, botões, avisos, orações, ajuda, erros, mensagens do Ollama) foi traduzida para inglês, português, espanhol, alemão, francês, russo e chinês (simplificado e tradicional); nos outros idiomas aparece em inglês. "reply_language" no config.json continua valendo mais (ex.: "Spanish", "Deutsch", "fr").
- Bolhas de conhecimento: cada ser sabe o que os seus grupos sabem (Eu, Família, Ofício, Exército, Clã, Cidade, Religião, Cultura, Reino, Espécie, Mundo), sempre com dados reais do jogo. A bolha mais próxima pesa mais; a da pergunta vem detalhada e as outras resumidas (cabe no qwen2.5:7b). Desligue com "knowledge_bubbles": false (= texto da 0.8.3).
- Autoconhecimento: tarefa real do momento, fome, vida, vigor e mana, força comparada à da cidade, dinheiro e casa, pais, irmãos, filhos vivos e cônjuge, guia de comportamento por traço, bioma moldando o temperamento, classe social e títulos/mérito/reputação do Worldfall.
- Cidade e reino: casas e outros edifícios, felicidade, renome e comida do reino. O tesouro só é conhecido por líderes, reis, cavaleiros, lordes e nobres.
- Segredos com nível de acesso (tesouro, planos de guerra, o espião-mor do Worldfall, crimes do clã): uns sabem, outros só desconfiam. Identidades divididas (ex.: um elfo num reino humano).
- Mundo: lendas sobre o que existe de verdade no mapa (vulcões, gêiseres, biomas, povos); desastres recentes com a distância (minha cidade, perto, meu reino, outro reino, longe); notícias viajam e viram lenda; os NPCs se perguntam se estão sendo punidos.
- Deus: um ser só reconhece Deus se Deus se revelou a ele ou se ele segue a religião de Deus.
- Orações: botão no aviso abre o chat com o devoto; opção "ouvir orações" na aba GodBox; oração sem resposta por 2 anos do jogo é negada; "eu te abençoo" conta como sim.
- Ajuda "?": localiza uma pessoa (um profeta, um rei...) e põe uma estrela nela no mapa.
- O botão "Conversar com <nome> (F3)" subiu para cima da aba do nome na janela da unidade, opaco.
- Quem tem raízes verdadeiras não é escolhido como profeta fundador; resultados das ações e as últimas mensagens sem tradução agora também em inglês.
- Correção da digitação no chat: F3 ou o botão Conversar abre uma janela só, já com o cursor na caixa de texto (sem clicar). Outro mod de chat que também abre com F3 (ex.: "NPC Chat AI") não segura mais o teclado; o GodBox avisa uma vez e abre ao lado dele. Desative o outro mod na lista de mods do NML.

## 0.8.3 — idioma do jogo, ajuda, orações e correções / game language, help, prayers and fixes


### PT

- Interface e respostas seguem o idioma do WorldBox (português se o jogo estiver em português, inglês nos demais). Novo padrão "reply_language": "game"; o idioma do Worldfall não muda; configs antigas continuam valendo.
- Botão "?" (Ajuda) na aba GodBox: chat de ajuda com IA baseado só no texto de ajuda do mod.
- Orações dos devotos: pedidos reais (comida, cura, armadura, arma, bênção; misericórdia perto da morte), um por vez, no máximo a cada 5 anos do jogo por devoto; aviso na tela; resposta sim/não no chat; só o "sim" tem efeito. Desligue com "prayers": false.
- Raízes da cultura (true_roots): nunca convertem e não entram na contagem; religião nova começa só com o profeta.
- Corpo possuído: só aquela pessoa, sem identidade nem poderes de Deus.
- Animais falam como a sua espécie (guia de voz por espécie); eras do mundo nas conversas.
- Correções do teste de 26/10: NPC repetindo a voz de Deus, animais falando como gente, adoção da fé pela cidade (só com maioria real), rótulo de ação, profeta mal classificado, dica de oferta, homônimo do líder, nomes de Deus repetidos, boatos inventados e o vazamento "Poderoso being".

### EN

- UI and replies follow the WorldBox language (Portuguese if the game is in Portuguese, English otherwise). New default "reply_language": "game"; Worldfall's own language is untouched; old configs keep working.
- "?" Help button in the GodBox tab: an AI help chat grounded only in the mod's own help text.
- Devotee prayers: real needs (food, healing, armour, weapon, blessing; mercy near death), one at a time, at most once per 5 game years per devotee; on-screen notice; yes/no in the chat; only "yes" has an effect. Turn off with "prayers": false.
- True roots never convert and are not counted; a new religion starts with only the prophet.
- A possessed body is just that person, with no God identity or powers.
- Animals talk like their species (per-species voice guide); world eras in dialogue.
- Fixes from the 26/10 test: NPCs echoing God's voice, animals talking like people, city faith adoption (real majority only), action label, make-prophet misclassification, offer hint, leader namesake, God-name collisions, invented hearsay and the "Poderoso being" leak.

## 0.8.2-alpha — primeira versão pública (ALPHA) / first public release (ALPHA)

### PT

- Padrão agora é o Ollama local (http://localhost:11434/v1, qwen2.5:7b, sem chave); a chave de API (OpenAI-compatível) é opcional.
- Mensagens claras no chat quando o Ollama não está rodando, o modelo não foi baixado, falta a chave ou não há conexão (checagem rápida de 2 s, sem travar o jogo).
- Novo "debug_log" (padrão false): logs detalhados só quando ligado; avisos e erros sempre.
- Desempenho: reflexão em cache, nada é feito por frame com o chat fechado, varreduras do Avatar mais raras.
- Inclui as novidades da 0.8.2 (religião de Deus, profetas, templos, livros sagrados) — ainda não testadas a fundo no jogo.

### EN

- Defaults to local Ollama (http://localhost:11434/v1, qwen2.5:7b, no key); an OpenAI-compatible API key is optional.
- Clear in-chat messages when Ollama isn't running, the model isn't pulled, the key is missing or there's no connection (quick 2 s check, no freeze).
- New "debug_log" (default false): verbose logs only when on; warnings and errors always.
- Performance: cached reflection, no per-frame work while the chat is closed, fewer Avatar sweeps.
- Includes the 0.8.2 features (God's religion, prophets, temples, holy books) — not yet thoroughly tested in-game.
