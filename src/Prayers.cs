using System;
using System.Collections.Generic;
using UnityEngine;
using NeoModLoader.General;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3 (item 4): devotees of God's religion pray. One prayer at a time in the whole world, each devotee at most
    /// once every SafetyRules083.PrayerGapYears game years; a devotee near death is heard first (mercy). The prayer is shown on
    /// screen; God answers in the chat with that devotee (sim/não). Nothing happens in the game unless God says yes.</summary>
    public static class Prayers
    {
        public class Prayer { public Actor Npc; public long Id; public string Need, Name; public int Year; public float Since; }
        public static Prayer Active;
        static readonly Dictionary<long, int> _last = new Dictionary<long, int>();
        static float _nextCheck, _lastEnded = -999f;
        const float CheckEvery = 6f;        // real seconds between checks
        const float MinGapReal = 90f;       // real seconds of quiet between two prayers in the world
        const int ExpireYears = 2;          // an unanswered prayer fades after this many game years
        static readonly System.Random Rng = new System.Random();

        static long Id(Actor a) { try { return a.getID(); } catch { return 0; } }
        static string Name(Actor a) { try { return a.getName(); } catch { return "?"; } }
        static bool Alive(Actor a) { try { return a != null && a.isAlive(); } catch { return false; } }

        public static void Tick()
        {
            if (Main.Cfg == null || !Main.Cfg.Prayers) return;
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + CheckEvery;
            bool paused = false; try { paused = World.world == null || World.world.isPaused(); } catch { paused = true; }
            if (paused) return;
            int year = Main.CurrentYear();
            if (Active != null)
            {
                if (!Alive(Active.Npc)) { Main.LogInfo("[GodBox] PRAYER: " + Active.Name + " died before God answered (" + Active.Need + ")."); End(); }
                else if (Bubbles.PrayerExpired(Active.Year, year, Main.Cfg.PrayerExpireYears > 0 ? Main.Cfg.PrayerExpireYears : ExpireYears) && !(ChatWindow.IsOpen && ChatWindow.Instance != null && ChatWindow.Instance.TalkingTo == Active.Npc))
                    AutoDeny(year);   // v0.8.4 (item 7): unanswered for 2 game years -> denied
                return;
            }
            if (!Main.Cfg.HearPrayers) return;   // v0.8.4 (item 7): "hear prayers" off in the GodBox tab = no prayer is announced
            if (ChatWindow.IsOpen || Time.unscaledTime - _lastEnded < MinGapReal) return;
            var rel = GodPowers.CurrentReligion();
            if (rel == null) return;
            Actor best = null; float bestHp = 2f; var pool = new List<Actor>();
            try
            {
                foreach (Actor a in World.world.units)
                {
                    try
                    {
                        if (a == null || !a.isAlive() || a.religion != rel || !a.isSapient()) continue;
                        if (Avatar.IsAvatar(a) || a == ChatWindow.PossessedNow()) continue;
                        long id = Id(a);
                        if (!SafetyRules083.PrayerDue(_last.TryGetValue(id, out var ly) ? ly : -1, year)) continue;
                        float hp = 1f; try { hp = a.getHealthRatio(); } catch { }
                        if (hp > 0f && hp < 0.25f && hp < bestHp) { best = a; bestHp = hp; }   // mercy near death comes first
                        pool.Add(a);
                    }
                    catch { }
                }
            }
            catch (Exception e) { Main.LogWarning("[GodBox] PRAYER scan: " + e.Message); return; }
            if (best == null)
            {
                if (pool.Count == 0) return;
                if (Rng.NextDouble() > 0.25) return;   // not every check: prayers come now and then
                best = pool[Rng.Next(pool.Count)];
            }
            Start(best, year);
        }

        static void Start(Actor a, int year)
        {
            float hp = 1f; bool hungry = false, armor = true, weapon = true, blessed = false, warrior = false;
            try { hp = a.getHealthRatio(); } catch { }
            try { hungry = a.isHungry(); } catch { }
            try { if (a.equipment != null) { armor = !a.equipment.getSlot(EquipmentType.Armor).isEmpty(); weapon = !a.equipment.getSlot(EquipmentType.Weapon).isEmpty(); } } catch { }
            try { blessed = a.hasTrait("blessed"); } catch { }
            try { warrior = a.isWarrior(); } catch { }
            string need = SafetyRules083.ChoosePrayer(hp, hungry, armor, weapon, blessed, warrior, Rng.NextDouble());
            if (need == "blessing" && blessed)
            {   // v0.8.4 (log bug f): an already-blessed devotee does not pray for a blessing
                _last[Id(a)] = year;
                Main.LogInfo("[GodBox] PRAYER: " + Name(a) + " is already blessed and needs nothing; no prayer.");
                return;
            }
            Active = new Prayer { Npc = a, Id = Id(a), Need = need, Name = Name(a), Year = year, Since = Time.unscaledTime };
            _last[Active.Id] = year;
            bool inPerson = Avatar.Current != null && Alive(Avatar.Current);
            string msg = inPerson   // v0.8.4 (multilanguage): templates, translated for the game's language
                ? GbLang.F("🙏 {0} reza a Deus e pede {1}. Vá até {0} com o Avatar e fale com ele(a) para responder (sim/não).", "🙏 {0} prays to God for {1}. Walk to {0} with the Avatar and talk to answer (yes/no).", Active.Name, NeedUi(need))
                : GbLang.F("🙏 {0} reza a Deus e pede {1}. Selecione {0} e abra o chat ({2}) para responder (sim/não).", "🙏 {0} prays to God for {1}. Select {0} and open the chat ({2}) to answer (yes/no).", Active.Name, NeedUi(need), Main.Cfg?.Hotkey ?? "F3");
            ChatWindow.Toast(msg, 10f);
            Main.LogInfo("[GodBox] PRAYER: " + Active.Name + " prays for " + need + " (health " + Mathf.RoundToInt(hp * 100) + "%, hungry " + hungry + ", year " + year + ", next possible in " + SafetyRules083.PrayerGapYears + " years).");
        }

        /// <summary>v0.8.4 (item 7): God never answered -> the prayer is denied (logged, announced, remembered by the city).</summary>
        static void AutoDeny(int year)
        {
            var p = Active; if (p == null) return;
            Main.LogInfo("[GodBox] PRAYER: " + p.Name + "'s prayer (" + p.Need + ") went unanswered for " + (year - p.Year) + " years: denied automatically.");
            try { if (Main.Cfg.HearPrayers) ChatWindow.Toast(GbLang.F("A prece de {0} ({1}) ficou sem resposta e foi negada.", "{0}'s prayer ({1}) went unanswered and was denied.", p.Name, NeedUi(p.Need)), 6f); } catch { }
            try { Rumors.Add(p.Npc.city, p.Name + " rezou pedindo " + NeedPt(p.Need) + " e Deus não respondeu"); } catch { }
            End();
        }

        // ---- v0.8.4 (item 7): "Ouvir preces" on/off button in the GodBox tab (a toggle: dimmed icon = off) ----
        static PowerButton _toggle;
        public static void AddToggleButton(PowersTab tab)
        {
            if (tab == null) return;
            GbLang.AddLocale("godbox_hear_prayers", "Ouvir preces (liga/desliga)", "Hear prayers (on/off)");
            GbLang.AddLocale("godbox_hear_prayers_description", "Liga ou desliga ouvir as preces dos devotos de Deus. Desligado: nenhuma prece é anunciada.", "Turn on or off hearing the prayers of God's devotees. Off: no prayer is announced.");
            LM.ApplyLocale();
            var icon = Avatar.GameIcon(() => "ui/Icons/iconReligion", "hear prayers icon");
            _toggle = NeoModLoader.General.PowerButtonCreator.CreateSimpleButton("godbox_hear_prayers", () => ToggleHear(), icon);
            NeoModLoader.General.UI.Tab.PowersTabExtension.AddPowerButton(tab, "more", _toggle);
            Paint();
            Main.LogInfo("[GodBox] Hear-prayers toggle added to the GodBox tab (now " + (Main.Cfg != null && Main.Cfg.HearPrayers ? "on" : "off") + ").");
        }

        static void ToggleHear()
        {
            var cfg = Main.Cfg; if (cfg == null) return;
            cfg.HearPrayers = !cfg.HearPrayers;
            try { cfg.Save(); } catch (Exception e) { Main.LogWarning("[GodBox] config not saved: " + e.Message); }
            Paint();
            ChatWindow.Toast(cfg.HearPrayers ? GbLang.T("☑ Ouvir preces: LIGADO", "☑ Hear prayers: ON") : GbLang.T("☐ Ouvir preces: DESLIGADO (nenhuma prece será anunciada)", "☐ Hear prayers: OFF (no prayer will be announced)"), 4f);
            Main.LogInfo("[GodBox] hear_prayers = " + cfg.HearPrayers + " (GodBox tab).");
        }

        static void Paint()
        {
            try { if (_toggle != null && _toggle.icon != null) _toggle.icon.color = Main.Cfg != null && Main.Cfg.HearPrayers ? Color.white : new Color(1f, 1f, 1f, 0.35f); } catch { }
        }

        public static void End() { Active = null; _lastEnded = Time.unscaledTime; }

        public static string NeedPt(string n) => n == "mercy" ? "misericórdia (está à beira da morte)" : n == "heal" ? "cura para as feridas" : n == "food" ? "comida (está com fome)"
            : n == "armor" ? "uma armadura" : n == "weapon" ? "uma arma" : "uma bênção";
        /// <summary>v0.8.4: the need in the game's language (UI).</summary>
        public static string NeedUi(string n) => GbLang.T(NeedPt(n), NeedEn(n));

        public static string NeedEn(string n) => n == "mercy" ? "mercy (near death)" : n == "heal" ? "healing" : n == "food" ? "food (hungry)"
            : n == "armor" ? "armour" : n == "weapon" ? "a weapon" : "a blessing";

        /// <summary>The words the devotee says when God opens the chat (stored as its turn).</summary>
        public static string PrayerLine(Prayer p, bool pt)
        {
            string n = p.Need;
            if (pt)
                return n == "mercy" ? "*cai de joelhos, sem forças* Deus... tenha misericórdia de mim. Não me deixe morrer assim. Tu me ouves?"
                    : n == "heal" ? "*ajoelha-se* Deus, minhas feridas doem. Eu te peço: cura-me. Tu me ouves?"
                    : n == "food" ? "*ajoelha-se, com fome* Deus, não tenho o que comer. Dá-me o pão de hoje. Tu me ouves?"
                    : n == "armor" ? "*ajoelha-se* Deus, vou para a luta sem proteção. Dá-me uma armadura. Tu me ouves?"
                    : n == "weapon" ? "*ajoelha-se* Deus, não tenho com que me defender. Dá-me uma arma. Tu me ouves?"
                    : "*ajoelha-se* Deus, eu te sigo com fé. Abençoa-me, eu te peço. Tu me ouves?";
            string rc = "en"; try { rc = GameLocale.ReplyCode(Main.Cfg); } catch { }   // v0.8.4 (multilanguage): the devotee's words in the reply language
            return Lang084.Ui(rc, n == "mercy" ? "*falls to their knees, weak* God... have mercy on me. Don't let me die like this. Do you hear me?"
                : n == "heal" ? "*kneels* God, my wounds hurt. I beg you: heal me. Do you hear me?"
                : n == "food" ? "*kneels, hungry* God, I have nothing to eat. Give me today's bread. Do you hear me?"
                : n == "armor" ? "*kneels* God, I go to battle unprotected. Give me armour. Do you hear me?"
                : n == "weapon" ? "*kneels* God, I have nothing to defend myself with. Give me a weapon. Do you hear me?"
                : "*kneels* God, I follow you in faith. Bless me, I pray. Do you hear me?");
        }

        /// <summary>The real effect, only after God said yes (kind "prayer" in the chat's pending offer).</summary>
        public static WorldfallActions.Result Grant(Actor npc, WorldfallActions.Request req, DialogueConfig cfg)
        {
            string need = req?.Target ?? "blessing";
            WorldfallActions.Result res;
            if (need == "food")
            {
                res = new WorldfallActions.Result { Id = "prayer_food", Pt = "atender a prece (comida)", En = "answer the prayer (food)" };
                try
                {
                    int before = npc.data.nutrition;
                    npc.setNutrition(npc.getMaxNutrition());
                    try { npc.setHappiness(npc.data.happiness + 20, true); } catch { }
                    res.Outcome = "feito"; res.Changes.Add("fome saciada (nutrição " + before + " → " + npc.getMaxNutrition() + ")");
                }
                catch (Exception e) { res.Reason = "o jogo não aceitou: " + e.Message; }
            }
            else
            {
                var r2 = new WorldfallActions.Request
                {
                    Id = need == "mercy" || need == "heal" ? "heal" : need == "armor" || need == "weapon" ? "give_item" : "bless",
                    Target = need == "armor" ? "armadura de ferro" : need == "weapon" ? "espada de ferro" : "",
                    GodDecided = true
                };
                res = GodPowers.Execute(npc, null, r2, cfg);
            }
            Main.LogInfo("[GodBox] PRAYER answered YES for " + Name(npc) + " (" + need + "): " + res.Outcome + (string.IsNullOrEmpty(res.Reason) ? "" : " — " + res.Reason) + ".");
            if (Active != null && Active.Npc == npc) End();
            return res;
        }

        public static void Declined(Actor npc)
        {
            if (Active != null && Active.Npc == npc) { Main.LogInfo("[GodBox] PRAYER: God said no to " + Name(npc) + " (" + Active.Need + "); nothing done."); End(); }
        }
    }
}
