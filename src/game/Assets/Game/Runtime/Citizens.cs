using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The families of Candlepeak: who lives where, with whom, and what they work in each period of the year. The builder (Editor/LifeBuilder.cs) gives everyone a bed, a chair and a place to work;
    /// Villager.cs lives it. Quest people (People.cs) have their work clothes and family colour here too.
    /// </summary>
    public sealed class Citizen
    {
        public string Id, Name, Look, House, Family, Trade, Mate = ""; public int Age; public bool Child => Age < 14; public string[] Kids = new string[0], Parents = new string[0];
        public string Title => Child ? $"{Name}, {Age}" : $"{Name}, {Citizens.Words(Trade)}";
        /// <summary>The colour that the clothes of this family share.</summary>
        public Color Colour => Citizens.Colour(Family);
    }
    public static class Citizens
    {
        static readonly Dictionary<string, Color> Families = new Dictionary<string, Color> { ["Kettle"] = C(.62f, .30f, .18f), ["Weaver"] = C(.42f, .34f, .66f), ["Hunter"] = C(.36f, .44f, .24f), ["Healer"] = C(.36f, .56f, .44f), ["Miner"] = C(.46f, .44f, .42f), ["Farm"] = C(.72f, .54f, .22f), ["Smith"] = C(.50f, .24f, .18f), ["Guard"] = C(.32f, .38f, .52f), ["Refuge"] = C(.44f, .40f, .36f) }; static Color C(float r, float g, float b) => new Color(r, g, b);
        public static Color Colour(string family) => family != null && Families.TryGetValue(family, out var c) ? c : C(.5f, .42f, .32f);
        static Citizen P(string name, string look, int age, string house, string family, string trade) => new Citizen { Id = name.ToLower(), Name = name, Look = look, Age = age, House = house, Family = family, Trade = trade };
        /// <summary>House by house: man, woman, children. Order = beds.</summary>
        public static readonly Citizen[] All = Marry(
            P("Odo", "villager_m|507050|1.04|2", 41, "The Warm Kettle", "Kettle", "cellar"), P("Liss", "villager_f|C08040|0.97|2", 36, "The Warm Kettle", "Kettle", "kitchen"), P("Posy", "villager_f|D09060|0.6|0", 5, "The Warm Kettle", "Kettle", "child"),
            P("Jory", "villager_m|6A6AA0|0.96|0", 33, "Weaver's house", "Weaver", "dyer"), P("Wenna", "villager_f|50908A|1.02|2", 31, "Weaver's house", "Weaver", "weaver"), P("Elin", "villager_f|9080C0|0.68|0", 7, "Weaver's house", "Weaver", "child"),
            P("Fenn", "villager_m|7090A0|1.0|2", 38, "Hunter's house", "Hunter", "hunter"), P("Skye", "villager_f|A07850|0.98|0", 35, "Hunter's house", "Hunter", "tanner"), P("Runa", "villager_f|709050|0.72|2", 9, "Hunter's house", "Hunter", "child"),
            P("Garrick", "villager_m|806050|1.0|2", 44, "Healer's house", "Healer", "lamps"), P("Isa", "villager_f|E0C070|0.95|0", 39, "Healer's house", "Healer", "herbs"), P("Mio", "villager_m|70B090|0.64|0", 6, "Healer's house", "Healer", "child"),
            P("Hob", "villager_m|8A4040|1.02|2", 47, "Miner's house", "Miner", "mason"), P("Gerda", "villager_f|907868|1.05|0", 43, "Miner's house", "Miner", "mason"), P("Stig", "villager_m|808890|0.74|2", 10, "Miner's house", "Miner", "child"),
            P("Bram", "villager_m|A0522D|1.0|0", 40, "The farmhouse", "Farm", "farmer"), P("Marit", "villager_f|B06080|1.0|0", 37, "The farmhouse", "Farm", "farmwife"), P("Tam", "villager_m|C0A060|0.7|0", 8, "The farmhouse", "Farm", "child"), P("Nell", "villager_f|D080A0|0.66|2", 6, "The farmhouse", "Farm", "child"),
            P("Ulf", "villager_m|405060|1.05|0", 45, "The smithy", "Smith", "smith"), P("Sigrun", "villager_f|A05038|1.03|2", 42, "The smithy", "Smith", "smith"), P("Kettil", "villager_m|906048|0.76|0", 11, "The smithy", "Smith", "child"), P("Ebba", "villager_f|C07058|0.68|2", 7, "The smithy", "Smith", "child"));
        static Citizen[] Marry(params Citizen[] all)
        {
            foreach (var h in all.GroupBy(c => c.House)) { var big = h.Where(c => !c.Child).ToArray(); var kids = h.Where(c => c.Child).ToArray(); big[0].Mate = big[1].Name; big[1].Mate = big[0].Name; foreach (var b in big) b.Kids = kids.Select(k => k.Name).ToArray(); foreach (var k in kids) k.Parents = big.Select(b => b.Name).ToArray(); } return all;
        }
        static Dictionary<string, Citizen> _by; public static Citizen Get(string id) { _by ??= All.Concat(Quest).ToDictionary(c => c.Id); return id != null && _by.TryGetValue(id, out var c) ? c : null; }

        // ---------------------------------------------------------------- quest people: they stay at their post, so that the guide always finds them; look "" = the one the scene gives them
        static Citizen Q(string id, string family, string trade, int age, string look = "") => new Citizen { Id = id, Name = id, Family = family, Trade = trade, Age = age, Look = look };
        public static readonly Citizen[] Quest =
        {
            Q("maren", "Weaver", "elder", 71), Q("ysolde", "Guard", "traveller", 38), Q("tove", "Hunter", "hunter", 33), Q("pim", "Kettle", "child", 8), Q("anwen", "Healer", "herbs", 44), Q("hald", "Kettle", "kitchen", 52), Q("rurik", "Guard", "guard", 68, "villager_m|7A7F8C|1.04|2"), Q("sela", "Miner", "traveller", 29),
            Q("dagna", "Smith", "smith", 50), Q("nim", "Healer", "herbs", 35), Q("tamsin", "Weaver", "weaver", 43), Q("sahra", "Farm", "traveller", 31), Q("rook", "Guard", "traveller", 40), Q("quill", "Weaver", "elder", 66), Q("asta", "Guard", "traveller", 34), Q("lorcan", "Guard", "hunter", 45), Q("vigdis", "Guard", "guard", 37), Q("perrin", "Kettle", "traveller", 27), Q("greta", "Farm", "farmwife", 54), Q("aldous", "Guard", "elder", 60),
            Q("berta", "Kettle", "kitchen", 49), Q("corvin", "Guard", "traveller", 36), Q("lotte", "Kettle", "child", 7), Q("jorun", "Kettle", "kitchen", 46), Q("edda", "Weaver", "weaver", 58), Q("silas", "Weaver", "dyer", 40), Q("emrys", "Weaver", "weaver", 17), Q("wilda", "Weaver", "weaver", 22), Q("ragna", "Hunter", "hunter", 48), Q("ivo", "Hunter", "hunter", 15), Q("brina", "Hunter", "tanner", 39), Q("alrik", "Hunter", "hunter", 55), Q("ottilie", "Healer", "herbs", 57), Q("bastian", "Healer", "elder", 63), Q("mirela", "Healer", "herbs", 45), Q("joss", "Healer", "traveller", 30), Q("gunnar", "Miner", "mason", 44), Q("hedda", "Miner", "lamps", 41), Q("katla", "Miner", "mason", 38), Q("finn", "Miner", "child", 8),
            Q("osric", "Guard", "guard", 61), Q("yrsa", "Guard", "guard", 20), Q("milo", "Kettle", "kitchen", 47), Q("tilda", "Farm", "farmwife", 45), Q("harek", "Smith", "smith", 53), Q("siv", "Guard", "guard", 28), Q("elsbet", "Kettle", "kitchen", 42), Q("oskar", "Kettle", "kitchen", 39),
            // the refuge in the halls: before, they all wore the same white shirt
            Q("ilse", "Guard", "guard", 47, "villager_f|7A88A8|1.03|2"), Q("odile", "Farm", "kitchen", 41, "villager_f|D0A850|0.98|0"), Q("brenn", "Smith", "smith", 55, "villager_m|7A4A38|1.06|0"), Q("maelis", "Refuge", "elder", 62, "villager_f|C8C0B0|0.96|2"), Q("torin", "Guard", "guard", 36, "villager_m|7A3A3A|1.0|2"), Q("dunstan", "Miner", "mason", 58, "villager_m|8A6A40|0.98|0"), Q("vey", "Weaver", "traveller", 48, "villager_f|5A3A80|1.02|2"), Q("corin", "Smith", "smith", 39, "villager_m|9A5A3A|1.05|0")
        };

        // ---------------------------------------------------------------- work
        /// <summary>What each trade does in the ten periods (Year.cs). "home" = indoors, "feast" = on the square. The words are the jobs of WorkSpot.</summary>
        static readonly Dictionary<string, string[]> Work = new Dictionary<string, string[]>
        {   //             thaw    sowing  blossom e.summer h.summer harvest feast   leaf    frost   winter
            ["farmer"]   = new[] { "mend", "farm", "farm", "hay", "water", "farm", "feast", "chop", "feed", "chop" }, ["farmwife"] = new[] { "feed", "farm", "water", "hay", "farm", "farm", "feast", "feed", "feed", "home" },
            ["smith"]    = new[] { "forge", "forge", "forge", "forge", "forge", "forge", "feast", "forge", "forge", "forge" }, ["cellar"] = new[] { "carry", "carry", "carry", "hay", "carry", "carry", "feast", "carry", "chop", "carry" },
            ["kitchen"]  = new[] { "kettle", "kettle", "water", "kettle", "water", "kettle", "feast", "kettle", "kettle", "home" }, ["dyer"] = new[] { "dye", "carry", "dye", "hay", "dye", "farm", "feast", "dye", "chop", "home" }, ["weaver"] = new[] { "wash", "wash", "wash", "dye", "wash", "farm", "feast", "wash", "home", "home" },
            ["hunter"]   = new[] { "hides", "mend", "hides", "hides", "hides", "farm", "feast", "hides", "hides", "chop" }, ["tanner"] = new[] { "hides", "hides", "wash", "hides", "hides", "farm", "feast", "hides", "hides", "home" }, ["herbs"] = new[] { "home", "herbs", "herbs", "herbs", "herbs", "herbs", "feast", "herbs", "feed", "home" },
            ["lamps"]    = new[] { "lamps", "lamps", "lamps", "hay", "lamps", "farm", "feast", "lamps", "lamps", "lamps" }, ["mason"] = new[] { "mend", "build", "build", "build", "stone", "build", "feast", "build", "stone", "stone" }
        };
        public static string Job(string trade, int period) => Work.TryGetValue(trade ?? "", out var w) ? w[period] : "";
        public static IEnumerable<string> Trades => Work.Keys;
        public static string Words(string trade) => trade switch { "farmer" => "farmer", "farmwife" => "farmer", "smith" => "smith", "cellar" => "cellar hand", "kitchen" => "cook", "dyer" => "dyer", "weaver" => "weaver", "hunter" => "hunter", "tanner" => "tanner", "herbs" => "herb gatherer", "lamps" => "lamplighter", "mason" => "stonemason", _ => trade ?? "" };
    }
}
