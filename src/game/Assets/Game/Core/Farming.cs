using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>One kind of seed. Seasons = periods of the year (Year.cs, 0..9) in which it grows at full speed.</summary>
    public sealed class SeedDef
    {
        public string Id = "", Name = "", Kind = "", Story = ""; public int Rarity, Level, Yield, SeedPrice, Value; public float Minutes; public int[] Seasons = new int[0]; /// <summary>Belongs to the moon garden.</summary>
        public bool Moon; /// <summary>Grows only while it is dark.</summary>
        public bool Night; /// <summary>Plants in a bed: along the row, rows.</summary>
        public int Across = 5, Rows = 3; public string Needs = "";
        public string SeedItem => "seed_" + Id; public string CropItem => "crop_" + Id;
    }
    /// <summary>One thing that is made at a place of work: thresh, quern, oven, hearth, still.</summary>
    public sealed class FarmRecipe { public string Id = "", Station = "", Out = ""; public (string item, int n)[] In = new (string, int)[0]; public int Count = 1, Level = 1, Xp; public float Seconds = 6; public string Needs = ""; public bool Moon; }
    /// <summary>One node of the farmin skills. Text: {0} = the value at the next rank.</summary>
    public sealed class FarmNode { public string Id = "", Name = "", Branch = "", Text = "", Requires = ""; public int Tier, Max = 1; public float Per; public bool Percent = true; }
    /// <summary>Something that is rented by the month.</summary>
    public sealed class Tenancy { public string Id = "", Name = "", Gives = ""; public int Rent; }

    public enum BedStep { Plough, Feed, Sow, Water, Weed, Wait, Harvest, Shut }

    /// <summary>
    /// The data of the farmin skills: seeds, recipes, nodes, contracts. One line = one thing: to add a crop, add a line here, a model "crop_id" in tools/blender/farm.py and an icon. docs/FARMING.md explains the rules and has the sources.
    /// </summary>
    public static class Farming
    {
        public const int MaxLevel = 50, Beds = 13, Dome = 12, FreeBeds = 6, Slots = 8; public const float Month = 600f, Wage = 35f; public const int DomeLevel = 10;
        static SeedDef S(string id, string name, string kind, int rarity, int level, float min, int yield, int price, int value, int[] seasons, int across, int rows, string story, bool moon = false, bool night = false, string needs = "") => new SeedDef { Id = id, Name = name, Kind = kind, Rarity = rarity, Level = level, Minutes = min, Yield = yield, SeedPrice = price, Value = value, Seasons = seasons, Across = across, Rows = rows, Story = story, Moon = moon, Night = night, Needs = needs };
        static int[] P(params int[] p) => p;
        // 0 thaw, 1 sowing, 2 blossom, 3 early summer, 4 high summer, 5 harvest, 6 feast, 7 leaf fall, 8 first frost, 9 deep winter
        public static readonly SeedDef[] Seeds =
        {
            S("carrot",     "Candlepeak carrot",  "root",  0, 1,  3,  6, 4,   3,   P(0,1,2,3,4,5,7), 6, 4, "Sweet, short and stubborn. The mountain grips it with both hands."),
            S("wheat",      "Monk's wheat",       "grain", 0, 1,  5,  8, 5,   3,   P(1,2,3,4,5),     5, 3, "The monks sowed one ear in four again, and ate the rest. So will you."),
            S("cabbage",    "Frostleaf cabbage",  "leaf",  0, 3,  6,  5, 6,   6,   P(1,2,6,7,8),     4, 3, "A night of frost makes it sweet. It has been known to creak."),
            S("corn",       "Golden corn",        "grain", 0, 5,  8,  7, 8,   5,   P(3,4,5),         4, 3, "Came up the mountain with a caravan and refused to leave."),
            S("berry",      "Red mountain berry", "fruit", 0, 7,  7, 10, 9,   4,   P(2,3,4),         5, 3, "Count them before the children come. Count them again after."),
            S("herb",       "Healer's yarrow",    "herb",  1, 8,  8,  6, 14,  8,   P(1,2,3,4,5),     5, 3, "Closes wounds, opens arguments between healers."),
            S("pepper",     "Ember pepper",       "magic", 2, 10, 14, 6, 40,  20,  P(4,5),           4, 3, "It glows. Do not touch your eyes. Do not touch anybody's eyes.", true),
            S("pumpkin",    "Lantern pumpkin",    "fruit", 1, 12, 12, 4, 18,  16,  P(5,6,7),         3, 2, "The bigger ones hum when the great candle flickers."),
            S("sunflower",  "Sunwheel",           "flower",1, 14, 12, 6, 20,  11,  P(3,4,5),         4, 3, "Turns to the sun by day, and to the great candle by night."),
            S("moonlily",   "Moon lily",          "magic", 2, 16, 14, 4, 70,  34,  P(0,1,2,3,4,5,6,7,8,9), 4, 3, "Sleeps in the light. Grows only while you should be asleep.", true, true),
            S("grape",      "Abbey grape",        "fruit", 1, 18, 16, 9, 30,  11,  P(4,5,6),         2, 3, "The abbot's own vine. He never found out who took the cutting."),
            S("frostmelon", "Frost melon",        "magic", 3, 24, 22, 3, 150, 70,  P(8,9,0),         3, 2, "Only winter can wake it. Knock on it and it knocks back.", true),
            S("starfruit",  "Star fruit",         "magic", 3, 32, 28, 4, 200, 90,  P(6,7,8),         2, 2, "Where a star fell, a tree stood in the morning. It still points up.", true),
            S("candletree", "Candle tree",        "magic", 4, 45, 40, 3, 900, 320, P(0,1,2,3,4,5,6,7,8,9), 2, 1, "The first light of the mountain was not lit. It was grown.", true, false, "m_candle"),
        };
        public static SeedDef Seed(string id) => Seeds.FirstOrDefault(s => s.Id == id);

        static FarmRecipe R(string station, string id, int count, int level, float sec, int xp, string needs, params (string, int)[] from) => new FarmRecipe { Id = id, Out = id, Station = station, Count = count, Level = level, Seconds = sec, Xp = xp, Needs = needs, In = from, Moon = from.Any(f => Seeds.Any(s => s.Moon && s.CropItem == f.Item1)) };
        public static readonly FarmRecipe[] Recipes =
        {
            R("thresh", "good_grain",      3, 1,  5, 6,   "", ("crop_wheat", 4)),
            R("quern",  "good_flour",      2, 1,  5, 6,   "", ("good_grain", 2)),
            R("quern",  "good_meal",       2, 5,  5, 9,   "", ("crop_corn", 3)),
            R("quern",  "good_oil",        1, 14, 6, 14,  "", ("crop_sunflower", 3)),
            R("oven",   "dish_loaf",       2, 1,  7, 10,  "", ("good_flour", 2)),
            R("hearth", "dish_soup",       1, 3,  7, 14,  "", ("crop_carrot", 3), ("crop_cabbage", 1)),
            R("oven",   "dish_berrypie",   1, 7,  9, 24,  "", ("good_flour", 2), ("crop_berry", 4)),
            R("still",  "med_yarrow",      2, 8,  8, 26,  "", ("crop_herb", 3)),
            R("still",  "med_cordial",     2, 9,  8, 26,  "", ("crop_berry", 5), ("crop_herb", 1)),
            R("oven",   "dish_cornbread",  1, 10, 9, 34,  "", ("good_meal", 2), ("crop_pepper", 1)),
            R("oven",   "dish_pumpkinpie", 1, 12, 9, 34,  "", ("good_flour", 2), ("crop_pumpkin", 1)),
            R("hearth", "dish_stew",       1, 14, 10, 40, "", ("crop_pumpkin", 1), ("crop_carrot", 2), ("good_oil", 1)),
            R("still",  "oil_ember",       1, 15, 10, 44, "", ("good_oil", 1), ("crop_pepper", 2)),
            R("hearth", "dish_dragon",     1, 16, 10, 48, "", ("crop_pepper", 2), ("crop_cabbage", 1), ("good_oil", 1)),
            R("still",  "med_moon",        1, 17, 10, 60, "", ("crop_moonlily", 2), ("crop_herb", 1)),
            R("still",  "dish_wine",       2, 18, 12, 50, "", ("crop_grape", 5)),
            R("still",  "oil_moon",        1, 20, 10, 64, "", ("good_oil", 1), ("crop_moonlily", 1)),
            R("hearth", "dish_feast",      2, 22, 14, 90, "k_feast", ("dish_loaf", 2), ("dish_stew", 1), ("dish_pumpkinpie", 1), ("dish_wine", 1)),
            R("hearth", "dish_sorbet",     1, 25, 10, 90, "", ("crop_frostmelon", 1), ("crop_berry", 3)),
            R("still",  "med_frost",       1, 27, 10, 95, "", ("crop_frostmelon", 1), ("crop_herb", 2)),
            R("still",  "dish_starwine",   1, 33, 14, 130,"", ("crop_starfruit", 1), ("crop_grape", 3)),
            R("still",  "med_ninth",       1, 46, 20, 400,"", ("crop_candletree", 1), ("crop_moonlily", 1), ("crop_starfruit", 1)),
        };

        static FarmNode N(string branch, int tier, string id, string name, int max, float per, string text, string req = "", bool pct = true) => new FarmNode { Branch = branch, Tier = tier, Id = id, Name = name, Max = max, Per = per, Text = text, Requires = req, Percent = pct };
        public static readonly string[] Branches = { "Field", "Kitchen", "Moon" }; public const int PerTier = 3;
        public static readonly FarmNode[] Nodes =
        {
            N("Field", 0, "f_hands",  "Good hands",      3, .12f, "Work on a bed goes {0} faster"),
            N("Field", 0, "f_soil",   "Living soil",     3, .07f, "Quality of the harvest +{0}"),
            N("Field", 1, "f_rain",   "Rain barrel",     2, .40f, "Beds stay wet {0} longer", "f_hands"),
            N("Field", 1, "f_yield",  "Full ears",       3, .10f, "Harvest +{0}", "f_soil"),
            N("Field", 2, "f_hired",  "Foreman",         2, 1f,   "{0} more hired hand(s), and each costs 5 ashes less", "f_rain", false),
            N("Field", 2, "f_seed",   "Seed keeper",     2, .20f, "{0} chance to get the seed back", "f_yield"),
            N("Field", 3, "f_season", "Under straw",     2, .30f, "Out of season crops grow {0} faster", "f_hired"),
            N("Field", 3, "f_giant",  "Giant crop",      1, .10f, "{0} chance that a bed grows giants: three times the harvest", "f_seed"),
            N("Kitchen", 0, "k_knife",  "Quick knife",     3, .15f, "Mill, oven, hearth and still work {0} faster"),
            N("Kitchen", 0, "k_salt",   "Salt and time",   3, .15f, "What food does lasts {0} longer"),
            N("Kitchen", 1, "k_thrift", "Nothing wasted",  2, .10f, "{0} chance to keep what you cooked with", "k_knife"),
            N("Kitchen", 1, "k_market", "Market voice",    3, .06f, "Your stand gets {0} better prices", "k_salt"),
            N("Kitchen", 2, "k_double", "Second helping",  2, .15f, "{0} chance to make two instead of one", "k_thrift"),
            N("Kitchen", 2, "k_still",  "Still master",    2, .15f, "Medicine heals {0} more", "k_market"),
            N("Kitchen", 3, "k_feast",  "Lay the long table", 1, 1f, "You learn the Harvest feast: strength, armour, speed and healing at once", "k_double", false),
            N("Kitchen", 3, "k_regular","Regulars",        2, .20f, "Customers come {0} more often", "k_still"),
            N("Moon", 0, "m_dew",     "Moon dew",        3, .12f, "Magic crops grow {0} faster"),
            N("Moon", 0, "m_soil",    "Moon soil",       1, 1f,   "Magic seeds grow in every bed, not only under the glass", "", false),
            N("Moon", 1, "m_lights",  "Garden lights",   2, 1f,   "{0} small light(s) fly over the beds and water them at night", "m_dew", false),
            N("Moon", 1, "m_song",    "Song of growing", 1, .15f, "Once a month you may sing: every bed grows {0} at once", "m_soil"),
            N("Moon", 2, "m_charm",   "Enchanted harvest", 2, .15f, "What magic food and oils do is {0} stronger", "m_lights"),
            N("Moon", 2, "m_twin",    "Twin moon",       2, .15f, "{0} chance that a magic bed gives double", "m_song"),
            N("Moon", 3, "m_winter",  "Winter garden",   1, 1f,   "Snow no longer stops your beds", "m_charm", false),
            N("Moon", 3, "m_candle",  "Candle wood",     1, 1f,   "You may sow the legendary Candle tree", "m_twin", false),
        };
        public static FarmNode Node(string id) => Nodes.FirstOrDefault(n => n.Id == id);

        public static readonly Tenancy[] Lets =
        {
            new Tenancy { Id = "stand", Name = "The stand on the square", Rent = 60, Gives = "Eight places for goods. People buy by day, also while you are away. You pay the town for the ground." },
            new Tenancy { Id = "field", Name = "The six far beds",         Rent = 45, Gives = "Beds 7 to 12, behind the first six." },
            new Tenancy { Id = "room",  Name = "The room in the kitchen house", Rent = 50, Gives = "A bed and a chest that shares your stash. Who sleeps there wakes up rested: 20% more farmin experience for a month." },
        };
        public static Tenancy Let(string id) => Lets.First(l => l.Id == id);

        // ---------------------------------------------------------------- items
        public static readonly Dictionary<string, (string name, int rarity, float heal, float mana, float stam, string boost, float dur, int value, string text)> Made = new Dictionary<string, (string, int, float, float, float, string, float, int, string)>
        {
            ["good_grain"] = ("Threshed grain", 0, 0, 0, 0, "", 0, 5, "Clean grain. The quern in the great barn makes flour of it."), ["good_flour"] = ("Stone-ground flour", 0, 0, 0, 0, "", 0, 8, "Flour, with a little of the stone in it. The oven waits."), ["good_meal"] = ("Corn meal", 0, 0, 0, 0, "", 0, 10, "Yellow meal for bread that bites back."), ["good_oil"] = ("Sunwheel oil", 1, 0, 0, 0, "", 0, 40, "Pressed sun. For the pan, and for the blade."),
            ["dish_loaf"] = ("Farm loaf", 0, 40, 0, 60, "", 0, 14, "Bread you grew yourself. It tastes of work."), ["dish_soup"] = ("Farmhand's soup", 0, 50, 0, 40, "regen:1.5", 240, 26, "Everything the bed gave, in one bowl."), ["dish_berrypie"] = ("Mountain berry pie", 1, 30, 0, 100, "speed:0.10", 300, 48, "You will want to run. Everybody does."), ["dish_cornbread"] = ("Ember cornbread", 2, 30, 0, 40, "fire:0.15", 240, 62, "Your blade gets warm just watching you eat."),
            ["dish_pumpkinpie"] = ("Lantern pie", 1, 60, 0, 60, "regen:3", 300, 50, "It glows a little in the dark of the mouth."), ["dish_stew"] = ("Lantern stew", 1, 80, 0, 60, "def:14", 420, 95, "So thick that arrows think twice."), ["dish_dragon"] = ("Dragon stew", 2, 60, 0, 60, "dmg:0.15", 420, 120, "No dragon in it. It only feels like that."), ["dish_wine"] = ("Abbey wine", 1, 0, 30, 0, "crit:0.08", 600, 45, "One glass for courage, one for aim. Stop there."),
            ["dish_feast"] = ("Harvest feast", 3, 200, 80, 100, "dmg:0.12;def:18;speed:0.08;regen:2", 900, 240, "A whole table in one basket. Eat it with somebody."), ["dish_sorbet"] = ("Winter sorbet", 3, 60, 60, 60, "def:30;regen:2", 480, 170, "Ice that does not melt, only thinks about it."), ["dish_starwine"] = ("Star wine", 3, 0, 100, 0, "speed:0.18;crit:0.10", 600, 260, "Drink, look up, find that you know the way."),
            ["med_yarrow"] = ("Yarrow tonic", 1, 110, 0, 0, "", 0, 24, "Medicine: closes a wound before you have finished swearing."), ["med_cordial"] = ("Berry cordial", 1, 0, 80, 20, "", 0, 22, "Medicine: clears the head, stains the teeth."), ["med_moon"] = ("Moon draught", 2, 60, 140, 0, "crit:0.12", 300, 150, "Medicine of the moon garden. The world gets quiet and exact."), ["med_frost"] = ("Frost balm", 3, 220, 0, 0, "def:24", 300, 180, "Medicine: cold enough to make pain change its mind."),
            ["oil_ember"] = ("Ember oil", 2, 0, 0, 0, "fire:0.25", 900, 110, "Enchantment: rub it on the blade. It burns for a long time."), ["oil_moon"] = ("Moon oil", 2, 0, 0, 0, "crit:0.15", 900, 120, "Enchantment: a blade with this on it finds the gap by itself."), ["med_ninth"] = ("Elixir of the Ninth Candle", 4, 300, 200, 100, "dmg:0.25;fire:0.20;crit:0.15;def:30;speed:0.15;regen:5", 900, 1400, "The mountain remembers what light was for, and for a quarter of an hour so do you."),
        };
        static string Word(string key, float a) => key switch { "dmg" => $"+{a * 100:0}% damage", "fire" => $"your weapon burns, +{a * 100:0}%", "def" => $"+{a:0} defence", "crit" => $"+{a * 100:0}% critical hits", "speed" => $"{a * 100:0}% faster", "regen" => $"heals {a.ToString("0.#", Inv)} a second", _ => key };
        public static IEnumerable<(string key, float amount)> Boosts(string boost) { foreach (var b in (boost ?? "").Split(';')) { var q = b.Split(':'); if (q.Length == 2) yield return (q[0], float.Parse(q[1], Inv)); } }
        public static string Does(ItemDef d) { var l = new List<string>(); if (d.heal > 0) l.Add($"{d.heal:0} health"); if (d.mana > 0) l.Add($"{d.mana:0} mana"); if (d.stamina > 0) l.Add($"{d.stamina:0} stamina"); string s = l.Count > 0 ? "Restores " + string.Join(", ", l) + ". " : ""; var b = Boosts(d.boost).Select(x => Word(x.key, x.amount)).ToList(); if (b.Count > 0) { var t = string.Join(", ", b); s += char.ToUpper(t[0]) + t.Substring(1) + $" for {d.dur / 60f:0.#} minutes. "; } return s; }
        /// <summary>All things of the farm as items of the backpack. They are no "material": the smith cannot melt your seeds.</summary>
        public static IEnumerable<ItemDef> Items()
        {
            foreach (var s in Seeds)
            {
                yield return new ItemDef { id = s.SeedItem, name = s.Name + " seed", type = "seed", icon = "farm_seed_" + s.Id, rarity = s.Rarity, stack = 50, value = Math.Max(1, s.SeedPrice / 3), desc = $"Seed. Farmin level {s.Level}, {s.Minutes:0} minutes in the ground. {s.Story}" };
                yield return new ItemDef { id = s.CropItem, name = s.Name, type = "crop", icon = "farm_crop_" + s.Id, rarity = s.Rarity, stack = 99, value = s.Value, desc = "Harvest. " + s.Story };
            }
            foreach (var kv in Made) { var m = kv.Value; bool eat = !kv.Key.StartsWith("good_"); var d = new ItemDef { id = kv.Key, name = m.name, type = eat ? "potion" : "crop", icon = "farm_" + kv.Key, rarity = m.rarity, heal = m.heal, mana = m.mana, stamina = m.stam, boost = m.boost, dur = m.dur, stack = eat ? 20 : 99, value = m.value }; d.desc = Does(d) + m.text; yield return d; }
        }
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static float XpTo(int level) => 40f + 14f * (float)Math.Pow(level, 1.45);
    }

    public sealed class Bed
    {
        public bool Ploughed, Fed, Giant; public string Seed = ""; public float Grown, Water, Weeds, Care, Hours; public SeedDef Def => Farming.Seed(Seed);
        public bool Ripe => Seed != "" && Grown >= 1f; public string Line() => string.Join(",", new[] { Ploughed ? "1" : "0", Fed ? "1" : "0", Giant ? "1" : "0", Seed, F(Grown), F(Water), F(Weeds), F(Care), F(Hours) }); static string F(float v) => v.ToString("0.###", Farming.Inv);
        public void Read(string s) { var p = s.Split(','); if (p.Length < 9) return; float G(int i) => float.Parse(p[i], Farming.Inv); Ploughed = p[0] == "1"; Fed = p[1] == "1"; Giant = p[2] == "1"; Seed = Farming.Seed(p[3]) != null ? p[3] : ""; Grown = G(4); Water = G(5); Weeds = G(6); Care = G(7); Hours = G(8); }
        public void Clear() { Ploughed = Fed = Giant = false; Seed = ""; Grown = Water = Weeds = Care = Hours = 0; }
    }
    public sealed class Offer { public string Item = ""; public int Count, Sold; /// <summary>0.8 cheap, 1 fair, 1.3 dear.</summary>
        public float Ask = 1f; }
    public sealed class Job { public string Recipe = ""; public float Left, All; }

    /// <summary>The farm of the hero: beds, skill, stand, contracts. No engine types, so tests can run a year in a moment.</summary>
    public sealed class FarmState
    {
        public int Level = 1, Points; public float Xp, Clock; public readonly Dictionary<string, int> Ranks = new Dictionary<string, int>(); public readonly HashSet<string> Known = new HashSet<string>(); public readonly Bed[] Beds = Enumerable.Range(0, Farming.Beds).Select(_ => new Bed()).ToArray();
        /// <summary>Contract -> clock until which it is paid. Not there = not rented.</summary>
        public readonly Dictionary<string, float> Paid = new Dictionary<string, float>(); public readonly Offer[] Stand = Enumerable.Range(0, Farming.Slots).Select(_ => new Offer()).ToArray(); public readonly Dictionary<string, float> Demand = new Dictionary<string, float>();
        public int Till, Hands, Sales, Harvests; public float HandsPaid, Rested, Sung = -9999f; public string LastSeed = "wheat"; float _buyer = 20f, _hand = 10f, _light = 8f; public Action<string> Say = _ => { }; /// <summary>Takes ashes from the purse; false = not enough.</summary>
        /// <summary>What auto farmin works on, also while it is stopped. null = nothing.</summary>
        public FarmGoal Goal; public Func<int, bool> Pay = _ => true; public Action<string, int> Sold = (_, __) => { }; public Func<float> Luck = () => 0.5f;

        // ---------------------------------------------------------------- skill
        public int Rank(string id) => Ranks.TryGetValue(id, out var r) ? r : 0; public float Of(string id) => Rank(id) * (Farming.Node(id)?.Per ?? 0f); public int Spent(string branch) => Farming.Nodes.Where(n => n.Branch == branch).Sum(n => Rank(n.Id));
        public bool CanLearn(FarmNode n, out string why)
        {
            why = ""; if (Rank(n.Id) >= n.Max) { why = "mastered"; return false; } int need = n.Tier * Farming.PerTier - Spent(n.Branch); if (need > 0) { why = $"{need} more in {n.Branch}"; return false; } if (n.Requires != "" && Rank(n.Requires) == 0) { why = "needs " + Farming.Node(n.Requires).Name; return false; } if (Points < 1) { why = "no point left"; return false; } return true;
        }
        public bool Learn(string id) { var n = Farming.Node(id); if (n == null || !CanLearn(n, out _)) return false; Points--; Ranks[id] = Rank(id) + 1; return true; }
        public int Forget() { int n = Ranks.Values.Sum(); Ranks.Clear(); Points += n; while (Hands > MaxHands) Hands--; return n; }
        /// <summary>Returns the levels gained.</summary>
        public int Gain(float xp) { if (Level >= Farming.MaxLevel) return 0; if (Clock < Rested) xp *= 1.2f; Xp += xp; int up = 0; while (Level < Farming.MaxLevel && Xp >= Farming.XpTo(Level)) { Xp -= Farming.XpTo(Level); Level++; Points++; up++; } if (Level >= Farming.MaxLevel) Xp = 0; return up; }
        /// <summary>The first time of anything teaches the most: one extra point.</summary>
        public bool First(string id) { if (!Known.Add(id)) return false; Points++; return true; }

        // ---------------------------------------------------------------- beds
        public bool Rented(string id) => Paid.TryGetValue(id, out var t) && Clock < t + Farming.Month; /* one month of patience */ public bool Late(string id) => Paid.TryGetValue(id, out var t) && Clock >= t; public float DueIn(string id) => Paid.TryGetValue(id, out var t) ? t - Clock : 0f;
        public string Shut(int bed) => bed == Farming.Dome ? Level < Farming.DomeLevel ? $"The moon bed opens at farmin level {Farming.DomeLevel}" : "" : bed >= Farming.FreeBeds && !Rented("field") ? "This bed is to let: ask at the board of the farm" : "";
        public bool CanSow(int bed, SeedDef s, out string why) { why = ""; if (s.Level > Level) { why = $"farmin level {s.Level}"; return false; } if (s.Needs != "" && Rank(s.Needs) == 0) { why = "needs " + Farming.Node(s.Needs).Name; return false; } if (s.Moon && bed != Farming.Dome && Rank("m_soil") == 0) { why = "only under the glass, or with Moon soil"; return false; } return true; }
        public BedStep Next(int bed) { if (Shut(bed) != "") return BedStep.Shut; var b = Beds[bed]; if (!b.Ploughed) return BedStep.Plough; if (b.Seed == "") return b.Fed ? BedStep.Sow : BedStep.Feed; if (b.Ripe) return BedStep.Harvest; if (b.Weeds > 0.45f) return BedStep.Weed; if (b.Water < 0.25f) return BedStep.Water; return BedStep.Wait; }
        /// <summary>Growth per second at this moment, 1 = as fast as the seed can.</summary>
        public float Speed(int bed, int season, bool dark)
        {
            var b = Beds[bed]; var s = b.Def; if (s == null || b.Ripe) return 0f; if (s.Night && !dark) return 0f; bool dome = bed == Farming.Dome, right = dome || s.Seasons.Contains(season); float v = right ? 1f : 0.4f + Of("f_season") * 0.5f; if (!dome && season == 9 && !right && Rank("m_winter") == 0) v = 0.08f; else if (Rank("m_winter") > 0 && season is 8 or 9 or 0 && !right) v = Math.Max(v, 0.8f);
            v *= b.Water > 0.02f ? 1f : 0.3f; v *= b.Weeds > 0.7f ? 0.6f : 1f; v *= b.Fed ? 1f : 0.8f; if (s.Moon) v *= 1f + Of("m_dew"); if (s.Night) v *= 2f; return v;
        }
        /// <summary>Does the next step. xp and what came out of it.</summary>
        public bool Do(int bed, BedStep step, string seed, bool together, List<(string item, int n)> got, out float xp)
        {
            xp = 0f; var b = Beds[bed]; if (Shut(bed) != "") return false; float mate = together ? 1.15f : 1f;
            switch (step)
            {
                case BedStep.Plough: if (b.Ploughed) return false; b.Clear(); b.Ploughed = true; b.Care = together ? 0.1f : 0f; xp = 4; break;
                case BedStep.Feed: if (!b.Ploughed || b.Fed) return false; b.Fed = true; b.Care += 0.25f; xp = 4; break;
                case BedStep.Sow: { var s = Farming.Seed(seed); if (s == null || !b.Ploughed || b.Seed != "" || !CanSow(bed, s, out _)) return false; b.Seed = s.Id; b.Grown = 0; b.Weeds = 0; b.Giant = Luck() < Of("f_giant"); LastSeed = s.Id; xp = 5 + s.Rarity * 4; break; }
                case BedStep.Water: if (b.Seed == "" || b.Ripe || b.Water > 0.85f) return false; if (b.Water < 0.6f) { b.Care += 0.10f; xp = 3; } b.Water = 1f; break;
                case BedStep.Weed: if (b.Seed == "" || b.Weeds < 0.15f) return false; b.Care += 0.12f * b.Weeds * 2f; b.Weeds = 0f; xp = 5; break;
                case BedStep.Harvest:
                    {
                        if (!b.Ripe) return false; var s = b.Def; int q = Quality(b); float n = s.Yield * (1f + Of("f_yield")) * (0.8f + 0.2f * q) * (b.Giant ? 3f : 1f); if (s.Moon && Luck() < Of("m_twin")) n *= 2f; got?.Add((s.CropItem, Math.Max(1, (int)Math.Round(n)))); if (Luck() < Of("f_seed") + (q == 3 ? 0.15f : 0f)) got?.Add((s.SeedItem, 1));
                        xp = (10 + s.Level * 2 + s.Minutes * 3) * (0.9f + 0.1f * q); Harvests++; b.Clear(); break;
                    }
                default: return false;
            }
            xp *= mate; return true;
        }
        /// <summary>0 poor, 1 good, 2 fine, 3 golden: soil, water, weeding, skill.</summary>
        public int Quality(Bed b) { float v = b.Care + Of("f_soil") + Level * 0.004f - (b.Weeds > 0.5f ? 0.15f : 0f); return v < 0.2f ? 0 : v < 0.45f ? 1 : v < 0.75f ? 2 : 3; }
        public static readonly string[] Qualities = { "Poor", "Good", "Fine", "Golden" };
        public bool CanSing => Rank("m_song") > 0 && Clock - Sung >= Farming.Month; public bool Sing() { if (!CanSing) return false; Sung = Clock; foreach (var b in Beds) if (b.Seed != "" && !b.Ripe) b.Grown = Math.Min(1f, b.Grown + Of("m_song")); return true; }

        // ---------------------------------------------------------------- kitchen
        public bool CanMake(FarmRecipe r, Func<string, int> have, out string why) { why = ""; if (Level < r.Level) { why = $"farmin level {r.Level}"; return false; } if (r.Needs != "" && Rank(r.Needs) == 0) { why = "needs " + Farming.Node(r.Needs).Name; return false; } foreach (var (item, n) in r.In) if (have(item) < n) { why = "not enough " + (ItemDb.Get(item)?.name ?? item); return false; } return true; }
        public float Seconds(FarmRecipe r) => r.Seconds / (1f + Of("k_knife"));
        /// <summary>How long and how strong the food works for this cook.</summary>
        public float Lasts => 1f + Of("k_salt"); public float Strong(bool moon) => moon ? 1f + Of("m_charm") : 1f; public float Heals => 1f + Of("k_still");

        // ---------------------------------------------------------------- stand, rent, wages
        public float Fresh(string item) => Demand.TryGetValue(item, out var d) ? d : 1f; public int Price(string item, float ask = 1f) { var d = ItemDb.Get(item); return d == null ? 0 : Math.Max(1, (int)Math.Round(d.value * 1.5f * Fresh(item) * ask * (1f + Of("k_market")))); }
        public bool Rent(string id) { var l = Farming.Let(id); if (!Pay(l.Rent)) return false; Paid[id] = Math.Max(Clock, Paid.TryGetValue(id, out var t) && t > Clock - Farming.Month ? t : Clock) + Farming.Month; return true; }
        /// <summary>Hands the key back. What lies on the stand is returned.</summary>
        public List<(string, int)> Leave(string id) { Paid.Remove(id); return id == "stand" ? Clear() : new List<(string, int)>(); }
        List<(string, int)> Clear() { var l = new List<(string, int)>(); foreach (var o in Stand) { if (o.Count > 0) l.Add((o.Item, o.Count)); o.Item = ""; o.Count = 0; } return l; } /// <summary>Goods of a stand that was taken back by the town: they go to the stash, never lost.</summary>
        public Action<List<(string, int)>> Returned = _ => { };
        public int MaxHands => 1 + Rank("f_hired"); public int WageOf => (int)Farming.Wage - 5 * Rank("f_hired"); public bool Hire() { if (Hands >= MaxHands || !Pay(WageOf)) return false; if (Hands == 0) HandsPaid = Clock + Farming.Month; Hands++; return true; }

        public void Tick(float dt, int season, bool dark, bool rain)
        {
            if (dt <= 0f) return; Clock += dt; float wet = dt / (240f * (1f + Of("f_rain")));
            for (int i = 0; i < Beds.Length; i++)
            {
                var b = Beds[i]; if (b.Seed == "" || b.Ripe) continue; bool dome = i == Farming.Dome; b.Grown = Math.Min(1f, b.Grown + dt * Speed(i, season, dark) / (b.Def.Minutes * 60f)); b.Water = rain && !dome ? Math.Min(1f, b.Water + dt / 20f) : Math.Max(0f, b.Water - wet); b.Weeds = Math.Min(1f, b.Weeds + dt / (dome ? 900f : season == 9 ? 2000f : 420f)); b.Hours += dt; if (b.Ripe) Say($"{b.Def.Name} is ripe");
            }
            foreach (var k in Demand.Keys.ToList()) { Demand[k] = Math.Min(1f, Demand[k] + dt / 500f); if (Demand[k] >= 1f) Demand.Remove(k); }
            // hired hands water and weed
            if (Hands > 0) { if (Clock > HandsPaid) { int w = Hands * WageOf; if (Pay(w)) { HandsPaid = Clock + Farming.Month; Say($"Wages paid: {w} ashes"); } else { Hands = 0; Say("No ashes for the wages. The hired hands went home"); } } _hand -= dt * Hands; if (_hand <= 0f) { _hand = 14f; Help(false); } }
            if (dark && Rank("m_lights") > 0) { _light -= dt * Rank("m_lights"); if (_light <= 0f) { _light = 10f; Help(true); } }
            // rent
            foreach (var l in Farming.Lets) if (Paid.TryGetValue(l.Id, out var t)) { if (Clock >= t && Clock - dt < t) { if (Pay(l.Rent)) { Paid[l.Id] = t + Farming.Month; Say($"Rent paid: {l.Name}, {l.Rent} ashes"); } else Say($"The rent is late: {l.Name}. You have one month"); } else if (Clock >= t + Farming.Month) { Paid.Remove(l.Id); if (l.Id == "stand") Returned(Clear()); Say($"{l.Name} was taken back by the town"); } }
            // customers
            if (!dark && Rented("stand")) { _buyer -= dt * (1f + Of("k_regular")); if (_buyer <= 0f) { _buyer = 12f + 16f * Luck(); Buy(); } }
        }
        public bool LightOn; void Help(bool lights) { Bed best = null; float need = 0.3f; for (int i = 0; i < Beds.Length; i++) { var b = Beds[i]; if (b.Seed == "" || b.Ripe || Shut(i) != "") continue; float w = 1f - b.Water, g = lights ? 0f : b.Weeds * 0.9f, m = Math.Max(w, g); if (m > need) { need = m; best = b; } } if (best == null) return; if (lights || 1f - best.Water >= best.Weeds * 0.9f) { best.Water = 1f; best.Care += 0.03f; } else { best.Weeds = 0f; best.Care += 0.04f; } }
        /// <summary>One customer: looks at everything, prefers what is fresh and cheap, sometimes leaves again.</summary>
        void Buy()
        {
            var on = Stand.Where(o => o.Count > 0).ToList(); if (on.Count == 0) return; float W(Offer o) => Fresh(o.Item) * (o.Ask < 0.9f ? 1.7f : o.Ask > 1.1f ? 0.45f : 1f); float sum = on.Sum(W), x = Luck() * (sum + 0.35f); Offer pick = null; foreach (var o in on) { x -= W(o); if (x <= 0f) { pick = o; break; } } if (pick == null) return;
            int n = Math.Min(pick.Count, (ItemDb.Get(pick.Item)?.value ?? 1) < 12 ? 1 + (int)(Luck() * 3.9f) : 1), money = 0; for (int i = 0; i < n; i++) { money += Price(pick.Item, pick.Ask); Demand[pick.Item] = Math.Max(0.35f, Fresh(pick.Item) - 0.025f); } var item = pick.Item; pick.Count -= n; pick.Sold += n; if (pick.Count == 0) pick.Item = ""; Till += money; Sales += n; Sold(item, money);
        }

        // ---------------------------------------------------------------- save lines
        static string F(float v) => v.ToString("0.##", Farming.Inv); static float G(string s) => float.Parse(s, Farming.Inv);
        public IEnumerable<string> Lines()
        {
            yield return $"f|a|{Level}|{F(Xp)}|{Points}|{F(Clock)}|{Till}|{Hands}|{F(HandsPaid)}|{F(Rested)}|{F(Sung)}|{LastSeed}|{Sales}|{Harvests}"; if (Ranks.Count > 0) yield return "f|n|" + string.Join(";", Ranks.Select(k => k.Key + ":" + k.Value)); if (Known.Count > 0) yield return "f|k|" + string.Join(";", Known); foreach (var p in Paid) yield return $"f|r|{p.Key}|{F(p.Value)}";
            for (int i = 0; i < Beds.Length; i++) if (Beds[i].Ploughed) yield return $"f|b|{i}|{Beds[i].Line()}"; for (int i = 0; i < Stand.Length; i++) if (Stand[i].Count > 0) yield return $"f|s|{i}|{Stand[i].Item}|{Stand[i].Count}|{F(Stand[i].Ask)}"; foreach (var d in Demand) yield return $"f|d|{d.Key}|{F(d.Value)}"; if (Goal != null) yield return Goal.Line();
        }
        public void Load(IEnumerable<string> lines)
        {
            Reset(); foreach (var l in lines)
            {
                if (!l.StartsWith("f|")) continue; var p = l.Split('|'); switch (p[1])
                {
                    case "a": Level = Math.Max(1, Math.Min(Farming.MaxLevel, int.Parse(p[2]))); Xp = G(p[3]); Points = int.Parse(p[4]); Clock = G(p[5]); Till = int.Parse(p[6]); Hands = int.Parse(p[7]); HandsPaid = G(p[8]); Rested = G(p[9]); Sung = G(p[10]); LastSeed = p[11]; if (p.Length > 13) { Sales = int.Parse(p[12]); Harvests = int.Parse(p[13]); } break;
                    case "n": foreach (var q in p[2].Split(';')) { var k = q.Split(':'); if (k.Length == 2 && Farming.Node(k[0]) != null) Ranks[k[0]] = int.Parse(k[1]); } break; case "k": foreach (var q in p[2].Split(';')) Known.Add(q); break; case "r": Paid[p[2]] = G(p[3]); break;
                    case "b": { int i = int.Parse(p[2]); if (i < Beds.Length) Beds[i].Read(p[3]); break; } case "s": { int i = int.Parse(p[2]); if (i < Stand.Length) { Stand[i].Item = p[3]; Stand[i].Count = int.Parse(p[4]); Stand[i].Ask = G(p[5]); } break; } case "d": Demand[p[2]] = G(p[3]); break; case "g": Goal = FarmGoal.Read(p); break;
                }
            }
        }
        public void Reset() { Goal = null; Level = 1; Points = 0; Xp = Clock = Rested = HandsPaid = 0; Sung = -9999f; Till = Hands = Sales = Harvests = 0; LastSeed = "wheat"; Ranks.Clear(); Known.Clear(); Paid.Clear(); Demand.Clear(); foreach (var b in Beds) b.Clear(); foreach (var o in Stand) { o.Item = ""; o.Count = o.Sold = 0; o.Ask = 1f; } }
    }
}
