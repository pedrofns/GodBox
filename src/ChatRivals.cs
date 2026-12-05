// GodBox 0.8.4 (bug fix 02/11/2026): detect another chat mod that opens on the same key (Pedro's log: "NPC Chat AI" 0.1.0-alpha).
// Two windows were stacked in the same spot; the hidden one took the keyboard and the clicks. GodBox cannot turn that mod off,
// so it says so once, moves its own window beside the other one, and takes the keyboard back from the other mod's text box.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldfallAIChat
{
    public static class ChatRivals
    {
        static bool _scanned, _warned, _fieldLogged;
        static readonly List<string> _names = new List<string>();

        public static bool Present { get { Scan(); return _names.Count > 0; } }
        public static string Names { get { Scan(); return string.Join(", ", _names.ToArray()); } }

        public static void Scan()
        {
            if (_scanned) return;
            _scanned = true;
            try
            {
                foreach (var m in NeoModLoader.WorldBoxMod.LoadedMods)
                {
                    if (m == null || m is Main) continue;   // ourselves
                    var d = m.GetDeclaration();
                    if (d == null) continue;
                    if (ChatFocus084.IsRivalMod(d.Name, d.UID) && !_names.Contains(d.Name)) _names.Add(d.Name);
                }
            }
            catch (Exception e) { Main.LogWarning("[GodBox] could not read the NML mod list: " + e.Message); }
            if (_names.Count > 0)
                Main.LogWarning("[GodBox] another chat mod is loaded: " + string.Join(", ", _names.ToArray())
                    + ". It also opens a chat window (same hotkey/talk menu), so two windows open and it can take the keyboard. Turn it off in the NML mod list.");
        }

        /// <summary>Seen at runtime: another chat mod's text box holds the keyboard.</summary>
        public static void SawField(string field)
        {
            if (_fieldLogged) return;
            _fieldLogged = true;
            Scan();
            if (_names.Count == 0) _names.Add(field);
            Main.LogWarning("[GodBox] another chat mod's text box ('" + field + "') had the keyboard; GodBox takes it back while its chat is open.");
        }

        /// <summary>On open: returns a one-time warning for the toast (null when none), and puts our window beside the other one.</summary>
        public static string OnOpen(ref Rect rect)
        {
            if (!Present) return null;
            // the other mod draws at (40,60,520,460) like ours did; don't stack ours on top of it (its buttons would get the clicks)
            if (Mathf.Approximately(rect.x, 40f) && Mathf.Approximately(rect.y, 60f))
            {
                float x = 40f + 520f + 20f;
                if (x + rect.width > Screen.width) x = Mathf.Max(0f, Screen.width - rect.width);
                rect.x = x;
                Main.LogInfo("[GodBox] window moved to x=" + x + " so it does not sit on top of the other chat mod's window.");
            }
            if (_warned) return null;
            _warned = true;
            string hk = Main.Cfg?.Hotkey ?? "F3";
            return GbLang.F("Outro mod de chat ({0}) também abre com {1}: são duas janelas. Desative-o na lista de mods do NML.",
                "Another chat mod ({0}) also opens on {1}, so two windows open. Turn it off in the NML mod list.", Names, hk);
        }
    }
}
