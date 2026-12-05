using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HarmonyLib;
using Newtonsoft.Json;

namespace WorldfallAIChat
{
    /// <summary>v0.8.4 (item 5): a chronicle of REAL world events, so NPCs talk about disasters, wars and fallen cities
    /// that really happened. Sources (game code only): a Harmony postfix on WorldLogMessageExtensions.add (the game's own
    /// world log: disasters, wars, destroyed cities/kingdoms, revolts) and on Earthquake.startQuake / Meteorite.spawnMeteorite
    /// (God's own powers, which do not always write a world log). Stored per world in memory/&lt;world&gt;/_events.json.</summary>
    public static class WorldEvents
    {
        public class Ev
        {
            [JsonProperty("kind")] public string Kind;
            [JsonProperty("pt")] public string Pt;
            [JsonProperty("en")] public string En;
            [JsonProperty("x")] public int X = -1;
            [JsonProperty("y")] public int Y = -1;
            [JsonProperty("kingdom")] public long KingdomId = -1;
            [JsonProperty("city")] public long CityId = -1;
            [JsonProperty("city_name")] public string CityName;
            [JsonProperty("when")] public double When;   // game year + month/12
            [JsonProperty("disaster")] public bool Disaster;
        }
        class Store { [JsonProperty("events")] public List<Ev> List = new List<Ev>(); }
        static readonly Dictionary<string, Store> Cache = new Dictionary<string, Store>();
        const int Cap = 200;

        public static void Apply(Harmony h)
        {
            Try(h, AccessTools.Method(typeof(WorldLogMessageExtensions), "add", new[] { typeof(WorldLogMessage) }), nameof(LogPostfix), "world log");
            Try(h, AccessTools.Method(typeof(Earthquake), "startQuake"), nameof(QuakePostfix), "Earthquake.startQuake");
            Try(h, AccessTools.Method(typeof(Meteorite), "spawnMeteorite"), nameof(MeteorPostfix), "Meteorite.spawnMeteorite");
        }
        static void Try(Harmony h, System.Reflection.MethodInfo m, string post, string what)
        {
            try
            {
                if (m == null) { Main.LogWarning("[GodBox] " + what + " not found; world events from it are off."); return; }
                h.Patch(m, postfix: new HarmonyMethod(typeof(WorldEvents), post));
            }
            catch (Exception e) { Main.LogWarning("[GodBox] could not patch " + what + ": " + e.Message); }
        }

        public static double Now()
        {
            try { return Date.getCurrentYear() + (Date.getCurrentMonth() - 1) / 12.0; } catch { return 0; }
        }

        // asset id -> (pt, en, disaster)
        static readonly Dictionary<string, (string pt, string en, bool dis)> Names = new Dictionary<string, (string, string, bool)>
        {
            { "worldlog_disaster_tornado", ("um tornado", "a tornado", true) },
            { "worldlog_disaster_meteorite", ("um meteoro caiu do céu", "a meteorite fell from the sky", true) },
            { "worldlog_disaster_hellspawn", ("demônios saíram do inferno", "demons came out of hell", true) },
            { "worldlog_disaster_earthquake", ("um terremoto", "an earthquake", true) },
            { "worldlog_disaster_greg_abominations", ("abominações apareceram", "abominations appeared", true) },
            { "worldlog_disaster_ice_ones", ("os seres de gelo chegaram", "the ice ones came", true) },
            { "worldlog_disaster_sudden_snowman", ("bonecos de neve surgiram de repente", "snowmen suddenly appeared", true) },
            { "worldlog_disaster_garden_surprise", ("plantas monstruosas brotaram", "monstrous plants sprouted", true) },
            { "worldlog_disaster_dragon_from_farlands", ("um dragão veio das terras distantes", "a dragon came from the far lands", true) },
            { "worldlog_disaster_bandits", ("bandidos atacaram", "bandits attacked", true) },
            { "worldlog_disaster_alien_invasion", ("uma invasão alienígena", "an alien invasion", true) },
            { "worldlog_disaster_biomass", ("a biomassa se espalhou", "the biomass spread", true) },
            { "worldlog_disaster_tumor", ("o tumor se espalhou pela terra", "the tumor spread over the land", true) },
            { "worldlog_disaster_heatwave", ("uma onda de calor", "a heatwave", true) },
            { "worldlog_disaster_evil_mage", ("um mago maligno apareceu", "an evil mage appeared", true) },
            { "worldlog_disaster_underground_necromancer", ("um necromante saiu das profundezas", "a necromancer rose from below", true) },
            { "worldlog_disaster_mad_thoughts", ("uma loucura tomou as mentes", "madness took the minds", true) },
            { "city_destroyed", ("a cidade {1} foi destruída", "the city {1} was destroyed", false) },
            { "kingdom_destroyed", ("o reino {1} caiu", "the kingdom {1} fell", false) },
            { "kingdom_shattered", ("o reino {1} se despedaçou", "the kingdom {1} shattered", false) },
            { "log_city_revolted", ("a cidade {1} se revoltou", "the city {1} revolted", false) },
            { "diplomacy_war_started", ("começou a guerra entre {1} e {2}", "war started between {1} and {2}", false) },
            { "total_war_started", ("{1} declarou guerra total", "{1} declared total war", false) },
            { "diplomacy_war_ended", ("terminou a guerra \"{1}\"", "the war \"{1}\" ended", false) },
        };

        static void LogPostfix(WorldLogMessage pMessage)
        {
            try
            {
                if (pMessage == null || string.IsNullOrEmpty(pMessage.asset_id) || !Names.TryGetValue(pMessage.asset_id, out var n)) return;
                string s1 = pMessage.special1 ?? "", s2 = pMessage.special2 ?? "";
                string pt = n.pt.Replace("{1}", s1).Replace("{2}", s2), en = n.en.Replace("{1}", s1).Replace("{2}", s2);
                Record(pMessage.asset_id.Replace("worldlog_disaster_", ""), pt, en, pMessage.x ?? -1, pMessage.y ?? -1, pMessage.kingdom_id, n.dis);
            }
            catch { }
        }
        static void QuakePostfix(WorldTile pTile)
        {
            try { if (pTile != null) Record("earthquake", "um terremoto", "an earthquake", pTile.x, pTile.y, -1, true); } catch { }
        }
        static void MeteorPostfix(WorldTile pTile)
        {
            try { if (pTile != null) Record("meteorite", "um meteoro caiu do céu", "a meteorite fell from the sky", pTile.x, pTile.y, -1, true); } catch { }
        }

        static void Record(string kind, string pt, string en, int x, int y, long kingdomId, bool disaster)
        {
            var s = Get(); double now = Now();
            City city = null;
            try { if (x >= 0 && y >= 0) { var t = World.world.GetTile(x, y); city = t?.zone?.city; } } catch { }
            if (city != null) try { if (kingdomId < 0 && city.kingdom != null) kingdomId = city.kingdom.getID(); } catch { }
            // dedupe: the same kind at about the same place within a month (a god power that also writes a world log)
            foreach (var e in s.List.Skip(Math.Max(0, s.List.Count - 20)))
                if (e.Kind == kind && Math.Abs(e.When - now) < 0.09 && (x < 0 || e.X < 0 || Math.Abs(e.X - x) + Math.Abs(e.Y - y) < 25)) return;
            var ev = new Ev { Kind = kind, Pt = pt, En = en, X = x, Y = y, KingdomId = kingdomId, When = now, Disaster = disaster };
            if (city != null) { try { ev.CityId = city.getID(); ev.CityName = city.name; } catch { } }
            s.List.Add(ev);
            if (s.List.Count > Cap) s.List.RemoveRange(0, s.List.Count - Cap);
            Save();
            Main.LogInfo("[GodBox] WORLD EVENT: " + en + (ev.CityName != null ? " near " + ev.CityName : "") + " (x " + x + ", y " + y + ", year " + now.ToString("0.0") + ").");
        }

        public static IReadOnlyList<Ev> All() => Get().List;

        static string Path_(string world) => Path.Combine(MemoryStore.Root, "memory", world, "_events.json");
        static Store Get()
        {
            string world = MemoryStore.CurrentWorldKey();
            if (Cache.TryGetValue(world, out var s)) return s;
            try { var p = Path_(world); if (File.Exists(p)) s = JsonConvert.DeserializeObject<Store>(File.ReadAllText(p)); } catch (Exception e) { Main.LogWarning("[GodBox] events file unreadable: " + e.Message); }
            s ??= new Store(); s.List ??= new List<Ev>();
            Cache[world] = s; return s;
        }
        static void Save()
        {
            try
            {
                string p = Path_(MemoryStore.CurrentWorldKey());
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                File.WriteAllText(p, JsonConvert.SerializeObject(Get(), Formatting.Indented), Encoding.UTF8);
            }
            catch (Exception e) { Main.LogWarning("[GodBox] could not save world events: " + e.Message); }
        }
    }
}
