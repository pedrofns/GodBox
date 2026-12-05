// GodBox 0.8.4 (bug fix 02/11/2026): pure rules for the chat text box focus and for other chat mods.
// Pedro's log: a second chat mod ("NPC Chat AI", text box "npcchat_input") opened on the same F3, in the same spot,
// under the GodBox window; its hidden box held the keyboard and GodBox refused to take it, so typing went nowhere visible.
using System;

namespace WorldfallAIChat
{
    public static class ChatFocus084
    {
        /// <summary>GodBox's own text box name (unique: older copies of this mod used "aidlg_input").</summary>
        public const string InputName = "godbox084_input";
        public const string OurUid = "pedro.worldfall_ai_chat";

        static string Fold(string s) => (s ?? "").Trim().ToLowerInvariant();
        static string Sym(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in Fold(s)) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
            return sb.ToString();
        }

        /// <summary>Another loaded NML mod that also opens an AI chat window (an older copy of this mod or a fork).</summary>
        public static bool IsRivalMod(string name, string uid)
        {
            if (string.Equals(Sym(uid), Sym(OurUid), StringComparison.Ordinal)) return false;   // NML turns the GUID into PEDRO_WORLDFALL_AI_CHAT
            string n = Fold(name) + " " + Fold(uid);
            return n.Contains("chat ai") || n.Contains("ai chat") || n.Contains("npc chat") || n.Contains("npcchat") || n.Contains("aichat")
                || n.Contains("ai dialogue") || n.Contains("ai_dialogue") || n.Contains("godbox") || n.Contains("worldfall_ai_chat");
        }

        /// <summary>A focused IMGUI control that belongs to another chat mod's text box.</summary>
        public static bool IsRivalField(string focusedName)
        {
            string n = Fold(focusedName);
            if (n.Length == 0 || n == InputName) return false;
            return n == "aidlg_input" || n == "npcchat_input" || (n.Contains("chat") && n.Contains("input"));
        }

        public enum Focus { Keep, Take, Leave }

        /// <summary>What to do with the keyboard on an input pass while the chat is open.
        /// ours: our box has it. userUnfocused: the player clicked elsewhere in our window on purpose.
        /// typed: the player already typed into our box since it opened. framesOpen: frames since opening.</summary>
        public static Focus Decide(string focusedName, int keyboardControl, bool userUnfocused, bool typed, int framesOpen)
        {
            string n = focusedName ?? "";
            if (keyboardControl != 0 && n == InputName) return Focus.Keep;
            if (userUnfocused) return Focus.Leave;                     // a deliberate click elsewhere: don't fight it
            if (keyboardControl == 0 || n.Length == 0) return Focus.Take;   // dropped, or an unnamed control (game, Worldfall)
            if (IsRivalField(n)) return Focus.Take;                    // another chat mod's hidden box: ours is the one on top
            if (!typed && framesOpen <= 30) return Focus.Take;         // just opened with F3/Conversar: the box must be ready to type
            return Focus.Leave;                                        // a real game field (settings search, baby name...)
        }

        /// <summary>The opening key (F3 by default) must not be typed into the box or close it again on the frame it opened.</summary>
        public static bool SwallowOpeningKey(int frame, int openedFrame, bool isHotkey) => isHotkey && frame - openedFrame <= 1;
    }
}
