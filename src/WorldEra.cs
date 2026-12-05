using System;
using System.Collections.Generic;

namespace WorldfallAIChat
{
    /// <summary>v0.8.3 (item 6): the world's current era (WorldBox "age") for dialogue: the game's own name and
    /// description, plus the effects the era asset really has. Nothing invented.</summary>
    public static class WorldEra
    {
        static WorldAgeAsset Current()
        {
            try { var a = World.world_era; if (a != null) return a; } catch { }
            try { return MapBox.instance?.era_manager?.getCurrentAge(); } catch { return null; }
        }

        static string Txt(string id, bool pt)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try
            {
                if (pt) { var p = GameLocalePt.Text(id); if (!string.IsNullOrWhiteSpace(p)) return p; }
                var t = LocalizedTextManager.getText(id);
                if (!string.IsNullOrWhiteSpace(t) && t != id) return t;
            }
            catch { }
            return null;
        }

        static string Clean(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "").Replace("\n", " ").Trim();
            return s.Length > 220 ? s.Substring(0, 220) + "…" : s;
        }

        public static string Name(bool pt)
        {
            var a = Current();
            if (a == null) return null;
            string n = null; try { n = Txt(a.getLocaleID(), pt); } catch { }
            return Clean(n);
        }

        /// <summary>The real effects of the era asset, as short phrases.</summary>
        public static List<string> Effects(bool pt)
        {
            var l = new List<string>();
            var a = Current();
            if (a == null) return l;
            void E(bool on, string ptT, string en) { if (on) l.Add(pt ? ptT : en); }
            try
            {
                E(a.flag_winter || a.overlay_winter || a.particles_snow, "inverno: frio e neve", "winter: cold and snow");
                E(a.global_freeze_world, "a água e a terra congelam", "water and land freeze");
                E(a.particles_rain || a.overlay_rain, "chove muito", "a lot of rain");
                E(a.flag_night || a.overlay_night || a.overlay_darkness, "o mundo fica escuro, como uma longa noite", "the world is dark, like a long night");
                E(a.flag_moon || a.overlay_moon, "a lua domina o céu", "the moon rules the sky");
                E(a.flag_chaos || a.overlay_chaos, "caos: a fúria e a discórdia se espalham", "chaos: rage and strife spread");
                E(a.flag_light_age || a.overlay_sun || a.particles_sun, "muita luz e sol", "much light and sun");
                E(a.flag_light_damage, "a luz fere criaturas das trevas", "the light hurts creatures of darkness");
                E(a.particles_ash || a.overlay_ash, "cinzas caem do céu", "ash falls from the sky");
                E(a.particles_magic || a.overlay_magic, "magia no ar", "magic in the air");
                E(!a.flag_crops_grow, "as plantações não crescem", "crops do not grow");
                E(a.range_weapons_multiplier < 1f, "arcos e armas de longe acertam menos", "bows and ranged weapons are weaker");
                E(a.era_disaster_fire_elemental_spawn_on_fire, "elementais de fogo nascem dos incêndios", "fire elementals rise from fires");
                E(a.era_disaster_rage_brings_demons, "a fúria traz demônios", "rage brings demons");
                E(a.era_disaster_snow_turns_babies_into_ice_ones, "a neve gela os recém-nascidos", "snow turns newborns into ice creatures");
                if (a.bonus_loyalty > 0 || a.bonus_opinion > 0) l.Add(pt ? "as pessoas ficam mais leais e contentes" : "people are more loyal and content");
                if (a.bonus_loyalty < 0 || a.bonus_opinion < 0) l.Add(pt ? "as pessoas ficam menos leais e mais descontentes" : "people are less loyal and more discontent");
            }
            catch { }
            return l;
        }

        /// <summary>FACTOS line, e.g. "- Era do mundo agora: Era do Gelo (descrição do jogo). Efeitos reais: ...".</summary>
        public static string FactsLine(bool pt)
        {
            var a = Current();
            if (a == null) return null;
            string name = Name(pt);
            if (name == null) return null;
            string desc = null; try { desc = Clean(Txt(a.getDescriptionID(), pt)); } catch { }
            var eff = Effects(pt);
            string s = (pt ? "- Era do mundo agora: " : "- Current world age: ") + name + (desc != null ? " (" + desc + ")" : "") + ".";
            if (eff.Count > 0) s += (pt ? " Efeitos reais desta era: " : " Real effects of this age: ") + string.Join("; ", eff) + ".";
            s += pt ? " Você pode comentar a era e o que ela faz, só com isto." : " You may talk about the age and what it does, using only this.";
            return s;
        }
    }
}
