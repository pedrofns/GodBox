using System;
using System.Collections.Generic;
using System.Linq;
using NeoModLoader.General;
using UnityEngine;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3 (item 5): the "?" button in the GodBox power-bar tab opens a small help chat.
    /// Answers come from the configured model, grounded ONLY in HelpKnowledge (the mod's own help text);
    /// UI and answers follow WorldBox's language. Does not pause the world; game keys are blocked while it is open.</summary>
    public class HelpWindow : MonoBehaviour
    {
        public static bool IsOpen;
        static HelpWindow _inst;
        Rect _rect = new Rect(80, 80, 480, 460);
        Vector2 _scroll;
        string _input = "";
        bool _waiting, _focus;
        readonly List<KeyValuePair<bool, string>> _lines = new List<KeyValuePair<bool, string>>();   // (isAnswer, text)
        public static Rect ScreenRect;

        void Awake() { _inst = this; }

        public static void Open()
        {
            if (_inst == null) return;
            if (ChatWindow.IsOpen || GodFaithWindow.IsOpen) { ChatWindow.Toast(GbLang.T("Feche a outra janela do GodBox antes de abrir a Ajuda.", "Close the other GodBox window before opening Help.")); return; }
            IsOpen = true; _inst._focus = true;
            if (_inst._lines.Count == 0)
                _inst._lines.Add(new KeyValuePair<bool, string>(true, GbLang.T(
                    "Olá! Pergunte qualquer coisa sobre o GodBox: como abrir o chat, o modelo de IA, a voz de Deus, profetas, religião, templos, preces, idioma...",
                    "Hi! Ask anything about GodBox: how to open the chat, the AI model, God's voice, prophets, religion, temples, prayers, language...")));
            Main.LogInfo("[GodBox] help window opened.");
        }

        public static void Close() { IsOpen = false; Main.LogInfo("[GodBox] help window closed."); }

        void Update()
        {
            if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        void Ask()
        {
            string q = (_input ?? "").Trim();
            if (q.Length == 0 || _waiting || Main.Cfg == null) return;
            _input = "";
            _lines.Add(new KeyValuePair<bool, string>(false, q));
            _waiting = true; _scroll.y = float.MaxValue;
            // v0.8.4 (multilanguage): a game in Spanish, German, Chinese... -> the help answers in the game's language
            string gameName = Lang084.Name(GbLang.GameCode());
            bool other = !GbLang.IsPt && gameName != null && !Lang084.IsEnglish(gameName);
            bool pt = !other && (SafetyRules084.QuestionLanguage(q) ?? GbLang.IsPt);   // v0.8.4 (log bug d): answer in the language of the question
            string kb = HelpKnowledge.For(q, pt);
            string found = null;
            try { found = Locate(q, pt); } catch (Exception e) { Main.LogWarning("[GodBox] HELP locate failed: " + e.Message); }
            if (found != null) kb = (pt ? "LOCALIZAÇÃO (fato do jogo, agora; a pessoa foi marcada com estrela): " : "LOCATION (game fact, now; the person was starred): ") + found + "\n" + kb;
            string sys = pt
                ? "Você é o assistente de AJUDA do mod GodBox para WorldBox. Responda SOMENTE em português do Brasil, em no máximo 5 frases curtas e práticas.\n"
                  + "Use SÓ o CONHECIMENTO abaixo (texto oficial do mod). Se a resposta não estiver nele, diga que não sabe e sugira o README do mod. Nunca invente botões, teclas, comandos ou opções. Nunca peça nem mostre chaves de API.\n"
                  + "CONHECIMENTO:\n" + kb
                : "You are the HELP assistant of the GodBox mod for WorldBox. Reply ONLY in " + (other ? gameName : "English") + ", in at most 5 short, practical sentences.\n"
                  + (other ? Lang084.ReplyRule(gameName) + " Keep button and key names as the game shows them.\n" : "")
                  + "Use ONLY the KNOWLEDGE below (the mod's official text). If the answer is not there, say you don't know and point to the mod's README. Never invent buttons, keys, commands or options. Never ask for or show API keys.\n"
                  + "KNOWLEDGE:\n" + kb;
            var msgs = new List<ChatMessage> { new ChatMessage("system", sys) };
            foreach (var l in _lines.Skip(Math.Max(1, _lines.Count - 7)).Take(Math.Max(0, Math.Min(6, _lines.Count - 1))))
                msgs.Add(new ChatMessage(l.Key ? "assistant" : "user", l.Value));
            if (msgs.Count == 1 || msgs[msgs.Count - 1].Content != q) msgs.Add(new ChatMessage("user", q));
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Main.LogInfo("[GodBox] HELP question (" + (pt ? "pt" : other ? GbLang.GameCode() : "en") + "): " + q + " | topics: " + string.Join(", ", HelpKnowledge.Relevant(q).Select(t => t.Id)));
            LlmClient.Complete(Main.Cfg, Main.Cfg.Model, msgs, 300,
                r => { _waiting = false; r = LlmClient.CleanReply(r); _lines.Add(new KeyValuePair<bool, string>(true, string.IsNullOrWhiteSpace(r) ? GbLang.T("(sem resposta)", "(no answer)") : r.Trim())); _scroll.y = float.MaxValue; Main.LogInfo("[GodBox] HELP answer (" + sw.ElapsedMilliseconds + " ms, " + (r?.Length ?? 0) + " chars)."); },
                e => { _waiting = false; _lines.Add(new KeyValuePair<bool, string>(true, GbLang.T("Erro: ", "Error: ") + e)); _scroll.y = float.MaxValue; Main.LogWarning("[GodBox] HELP error: " + e); },
                false, 0.2f);
        }

        GUIStyle _wrap, _ans;
        void OnGUI()
        {
            if (!IsOpen || Main.Cfg == null) return;
            GUI.depth = Main.Cfg.GuiDepth;
            var oldM = GUI.matrix; var oldSkin = GUI.skin;
            try
            {
                GUI.skin = null;
                float scale = Mathf.Clamp(Main.Cfg.UiScale, 0.5f, 3f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
                float sw = Screen.width / scale, sh = Screen.height / scale;
                _rect.width = Mathf.Min(480, sw - 10); _rect.height = Mathf.Min(460, sh - 10);
                _rect.x = Mathf.Clamp(_rect.x, 0, Mathf.Max(0, sw - _rect.width)); _rect.y = Mathf.Clamp(_rect.y, 0, Mathf.Max(0, sh - _rect.height));
                ScreenRect = new Rect(_rect.x * scale, _rect.y * scale, _rect.width * scale, _rect.height * scale);
                if (_wrap == null) { _wrap = new GUIStyle(GUI.skin.label) { wordWrap = true, richText = false }; _ans = new GUIStyle(_wrap); _ans.normal.textColor = new Color(1f, 0.92f, 0.6f); }
                var e = Event.current;
                if (e.type == EventType.Repaint)
                {
                    GUI.skin.box.Draw(_rect, GUIContent.none, false, false, false, false);
                    GUI.skin.box.Draw(_rect, GUIContent.none, false, false, false, false);
                    GUI.skin.window.Draw(_rect, new GUIContent(GbLang.T("GodBox · Ajuda", "GodBox · Help")), false, false, false, false);
                }
                if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "gb_help_input") { Ask(); e.Use(); }
                GUILayout.BeginArea(new Rect(_rect.x + 8, _rect.y + 24, _rect.width - 16, _rect.height - 32));
                _scroll = GUILayout.BeginScrollView(_scroll);
                foreach (var l in _lines)
                    GUILayout.Label((l.Key ? GbLang.T("Ajuda: ", "Help: ") : GbLang.T("Você: ", "You: ")) + l.Value, l.Key ? _ans : _wrap);
                if (_waiting) GUILayout.Label(GbLang.T("pensando...", "thinking..."), _wrap);
                GUILayout.EndScrollView();
                GUILayout.BeginHorizontal();
                GUI.SetNextControlName("gb_help_input");
                _input = GUILayout.TextField(_input ?? "", 400, GUILayout.ExpandWidth(true), GUILayout.Height(26));
                if (GUILayout.Button(GbLang.T("Perguntar", "Ask"), GUILayout.Width(90), GUILayout.Height(26))) Ask();
                GUILayout.EndHorizontal();
                if (GUILayout.Button(GbLang.T("Fechar (Esc)", "Close (Esc)"))) Close();
                GUILayout.EndArea();
                if (_focus && e.type == EventType.Repaint) { GUI.FocusControl("gb_help_input"); _focus = false; }
            }
            catch (Exception ex) { Main.LogWarning("[GodBox] help window GUI error: " + ex.Message); }
            finally { GUI.matrix = oldM; GUI.skin = oldSkin; }
        }

        // ------------------------------------------------------------------ v0.8.4 (item 8): locate + star ----
        /// <summary>"onde está meu profeta?", "onde está o rei de X?", "encontre Y": finds the real unit(s), stars them
        /// (the game's favourite star) and returns a fact line with where they are. Null when the question is not a locate one.</summary>
        static string Locate(string q, bool pt)
        {
            var lq = SafetyRules084.ParseLocate(q);
            if (lq == null) return null;
            var found = new List<Actor>();
            string missing = null;
            if (lq.Kind == "prophet")
            {
                found.AddRange(GodFaith.LivingProphets().Take(5));
                if (found.Count == 0) missing = pt ? "Deus não tem nenhum profeta vivo agora." : "God has no living prophet now.";
            }
            else if (lq.Kind == "king" || lq.Kind == "leader")
            {
                Kingdom bk = null; City bc = null; int best = 0;
                foreach (Kingdom k in World.world.kingdoms)
                {
                    if (k == null || !k.isAlive() || !k.isCiv()) continue;
                    int s = NameLookup.Score(lq.Name, k.name ?? ""); if (s > best) { best = s; bk = k; bc = null; }
                    if (lq.Kind == "leader") foreach (City c in k.getCities()) { int sc = NameLookup.Score(lq.Name, c.name ?? ""); if (sc > best) { best = sc; bc = c; bk = null; } }
                }
                Actor who = bc != null ? bc.leader : bk != null ? (lq.Kind == "king" ? bk.king : bk.capital?.leader) : null;
                if (who != null && who.isAlive()) found.Add(who);
                else missing = bk == null && bc == null
                    ? (pt ? "Não existe reino ou cidade chamado \"" + lq.Name + "\" neste mundo." : "There is no kingdom or city called \"" + lq.Name + "\" in this world.")
                    : (pt ? (bc != null ? bc.name : bk.name) + " não tem " + (lq.Kind == "king" ? "rei" : "líder") + " agora." : (bc != null ? bc.name : bk.name) + " has no " + (lq.Kind == "king" ? "king" : "leader") + " now.");
            }
            else
            {
                var who = NativeActions.FindUnit(lq.Name, null, null, out int amb);
                if (who != null) found.Add(who);
                else missing = amb > 1 ? (pt ? "Há mais de uma pessoa chamada \"" + lq.Name + "\"." : "There is more than one person called \"" + lq.Name + "\".")
                    : (pt ? "Ninguém chamado \"" + lq.Name + "\" vive neste mundo." : "Nobody called \"" + lq.Name + "\" lives in this world.");
            }
            if (found.Count == 0) { Main.LogInfo("[GodBox] HELP locate (" + lq.Kind + " " + lq.Name + "): " + missing); return missing; }
            var parts = new List<string>();
            foreach (var a in found)
            {
                NativeActions.MarkStar(a, false, out bool added, out _);
                string where = a.city != null ? (pt ? "na cidade " : "in the city ") + a.city.name : (pt ? "fora de qualquer cidade" : "outside any city");
                if (a.kingdom != null && a.kingdom.isCiv()) where += (pt ? ", reino " : ", kingdom ") + a.kingdom.name;
                try { var t = a.current_tile; if (t != null) where += " (x " + t.x + ", y " + t.y + ")"; } catch { }
                parts.Add(a.getName() + " " + (pt ? "está " : "is ") + where);
                Main.LogInfo("[GodBox] HELP locate: starred " + a.getName() + " (" + where + ")" + (added ? "" : ", already starred") + ".");
            }
            ChatWindow.Toast("⭐ " + (pt || GbLang.UiCode == "en" ? string.Join("; ", parts) : string.Join("; ", found.Select(x => x.getName() + (x.city != null ? " (" + x.city.name + ")" : ""))))
                + (pt ? ". Marcado(s) com estrela (veja os favoritos)." : ". " + GbLang.T("Marcado(s) com estrela (veja os favoritos).", "Starred (see favourites).")), 8f);
            return string.Join("; ", parts) + (pt ? ". Diga que a pessoa foi marcada com uma estrela (favoritos do jogo)." : ". Say the person was marked with a star (the game's favourites).");
        }

        // ------------------------------------------------------------------ tab button ----
        public static void AddButton(PowersTab tab)
        {
            if (tab == null) return;
            GbLang.AddLocale("godbox_help", "Ajuda do GodBox (?)", "GodBox Help (?)");
            GbLang.AddLocale("godbox_help_description", "Pergunte como o GodBox funciona: um chat de ajuda com IA baseado no texto de ajuda do próprio mod.", "Ask how GodBox works: an AI help chat grounded in the mod's own help text.");
            LM.ApplyLocale();
            Sprite icon = null;
            try { icon = QuestionIcon(); } catch (Exception e) { Main.LogWarning("[GodBox] help icon not drawn: " + e.Message); }
            if (icon == null) icon = Avatar.GameIcon(() => "ui/Icons/iconBooks", "help icon");
            var btn = NeoModLoader.General.PowerButtonCreator.CreateSimpleButton("godbox_help", () => Open(), icon);
            NeoModLoader.General.UI.Tab.PowersTabExtension.AddPowerButton(tab, "more", btn);
            Main.LogInfo("[GodBox] Help (?) button added to the GodBox tab.");
        }

        /// <summary>A "?" icon drawn at runtime (nothing extra shipped in the zip).</summary>
        static Sprite QuestionIcon()
        {
            string[] g = {
                ".XXXX.",
                "XX..XX",
                "....XX",
                "...XX.",
                "..XX..",
                "..XX..",
                "......",
                "..XX..",
            };
            const int S = 32, cell = 3;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[S * S];
            int ox = (S - g[0].Length * cell) / 2, oy = (S - g.Length * cell) / 2;
            var fill = new Color32(255, 230, 120, 255); var edge = new Color32(40, 30, 10, 255);
            bool On(int gx, int gy) => gy >= 0 && gy < g.Length && gx >= 0 && gx < g[0].Length && g[gy][gx] == 'X';
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int ty = S - 1 - y;   // texture rows go bottom-up
                    int gx = (x - ox) >= 0 ? (x - ox) / cell : -1, gy = (ty - oy) >= 0 ? (ty - oy) / cell : -1;
                    bool on = On(gx, gy);
                    bool near = false;
                    if (!on) for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1 && !near; dx++)
                    {
                        int nx = x + dx, nty = ty + dy;
                        int ngx = (nx - ox) >= 0 ? (nx - ox) / cell : -1, ngy = (nty - oy) >= 0 ? (nty - oy) / cell : -1;
                        near = On(ngx, ngy);
                    }
                    px[y * S + x] = on ? fill : near ? edge : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
