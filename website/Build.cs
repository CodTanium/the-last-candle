// Makes the wiki of The Last Candle. Run in this folder:  dotnet run Build.cs
// In: data/*.json + img/ (written by the game itself: src/game/AgentScripts/ng.sh wiki). Out: every .html page + search.js.
// It checks every link and picture at the end and stops with code 1 when one is missing.
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var W = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
if (!File.Exists($"{W}/data/game.json")) { Console.WriteLine("Run this inside the website folder."); return 1; }
JsonNode Load(string f) => JsonNode.Parse(File.ReadAllText($"{W}/data/{f}.json").TrimStart('\uFEFF'))!;
IEnumerable<JsonNode> Arr(JsonNode? n) => n is JsonArray a ? a.Select(x => x!) : [];
string S(JsonNode? n) => n?.ToString() ?? "";
double N(JsonNode? n) => n == null ? 0 : n.GetValueKind() == System.Text.Json.JsonValueKind.Number ? double.Parse(n.ToJsonString()) : 0;
bool B(JsonNode? n) => S(n) == "true";
string E(string s) => WebUtility.HtmlEncode(s);
string Slug(string s) => Regex.Replace(s.ToLowerInvariant().Replace("'", ""), "[^a-z0-9]+", "-").Trim('-');
string Num(double v) => v.ToString("0.##");
string Pct(double v) => Num(v * 100) + " %";
bool Has(string p) => File.Exists($"{W}/img/{p}");
string Cap(string s) => s == "" ? s : char.ToUpper(s[0]) + s[1..];

var game = Load("game"); var itemFile = Load("items"); var items = Arr(itemFile["items"]).ToList(); var sets = Arr(itemFile["sets"]).ToList();
var beasts = Load("bestiary"); var foes = Arr(beasts["foes"]).Where(e => N(e["Role"]) != 4).ToList(); var bosses = Arr(beasts["bosses"]).ToList(); var merchants = Arr(Load("merchants")["merchants"]).ToList(); var skills = Arr(Load("warden")["Abilities"]).ToList();
var folk = Arr(Load("people-village")).ToList(); var below = Arr(Load("people-halls")).ToList(); var people = folk.Concat(below).ToList();
var props = Arr(Load("props-forge")).Concat(Arr(Load("props-village"))).Concat(Arr(Load("props-halls"))).DistinctBy(p => S(p["file"])).ToList();
var realms = Arr(game["realms"]).ToList(); var quests = Arr(game["quests"]).ToList(); var tree = Arr(game["tree"]).ToList(); var houses = Arr(game["houses"]).Select(S).ToList();
var rooms = new List<JsonNode>[2]; for (int i = 0; i < 2; i++) rooms[i] = File.Exists($"{W}/data/rooms{i + 1}.json") ? Arr(Load($"rooms{i + 1}")).ToList() : [];
var version = S(game["version"]);
string[] rarity = ["Common", "Uncommon", "Rare", "Epic", "Legendary", "Gold"]; var rcol = Arr(game["rarity"]).Select(S).ToArray();
string[] roles = ["Melee", "Ranged", "Brute", "Swarm", "Boss"];
var search = new List<(string name, string kind, string link, string img)>(); var pages = new List<string>(); var missing = new List<string>();
void Find(string name, string kind, string link, string img) => search.Add((name, kind, link, "img/" + img));

// ---------------------------------------------------------------- news.json: CHANGELOG.md for the page "What is new" of the website (homepage/client/src/pages/News.jsx)
if (File.Exists($"{W}/../CHANGELOG.md"))
{
    var news = new JsonArray(); JsonObject? now = null;
    foreach (var l in File.ReadAllLines($"{W}/../CHANGELOG.md").Select(l => l.TrimEnd()))
    {
        if (Regex.Match(l, @"^## (\S+) \(([^)]*)\):? ?(.*)$") is { Success: true } m) news.Add(now = new JsonObject { ["version"] = m.Groups[1].Value, ["date"] = m.Groups[2].Value, ["title"] = m.Groups[3].Value, ["text"] = new JsonArray(), ["points"] = new JsonArray() });
        else if (l.StartsWith("## ")) now = null;
        else if (now != null && l != "" && !l.StartsWith('#')) (l.StartsWith("- ") ? now["points"] : now["text"])!.AsArray().Add((JsonNode)(l.StartsWith("- ") ? l[2..] : l));
    }
    using (var f = File.Create($"{W}/data/news.json")) using (var pen = new System.Text.Json.Utf8JsonWriter(f, new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, Indented = true, NewLine = "\n" })) news.WriteTo(pen); Console.WriteLine($"news.json: {news.Count} versions");
}

// ---------------------------------------------------------------- frame of every page
(string link, string name)[] nav = [("world/index.html", "World"), ("people/index.html", "People"), ("monsters/index.html", "Monsters"), ("items/index.html", "Items"), ("skills.html", "Skills"), ("quests/index.html", "Quests"), ("drops.html", "Drops"), ("heroes.html", "Your hero"), ("more.html", "Things to do"), ("gallery.html", "Gallery"), ("play.html", "How to play")];
void Page(string file, string title, string info, string body, string? hero = null, params (string link, string name)[] crumbs)
{
    var root = string.Concat(Enumerable.Repeat("../", file.Count(c => c == '/')));
    var menu = string.Concat(nav.Select(n => $"<a href=\"~{n.link}\"{(n.link == file || (n.link.Contains('/') && file.StartsWith(n.link.Split('/')[0] + "/")) ? " aria-current=\"page\"" : "")}>{n.name}</a>"));
    var trail = crumbs.Length == 0 && hero != null ? "" : $"<p class=\"crumbs\"><a href=\"~index.html\">The Last Candle</a>{string.Concat(crumbs.Select(c => $" / <a href=\"~{c.link}\">{E(c.name)}</a>"))}{(crumbs.Length > 0 ? " / " + E(title) : "")}</p>";
    var html = $$"""
        <!DOCTYPE html>
        <html lang="en" data-root="{{root}}">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>{{E(title)}}{{(file == "index.html" ? "" : " | The Last Candle wiki")}}</title>
        <meta name="description" content="{{E(info)}}">
        <link rel="icon" href="~img/icons/emblem.png">
        <link rel="stylesheet" href="~style.css">
        </head>
        <body>
        <header class="top"><div class="wrap"><a class="brand" href="~index.html">The Last Candle</a><nav aria-label="Wiki">{{menu}}</nav><div class="find"><input type="search" placeholder="Search the wiki" aria-label="Search the wiki" autocomplete="off"><div class="hits" hidden></div></div></div></header>
        {{hero}}
        <main class="wrap">
        {{trail}}
        {{body}}
        </main>
        <footer><div class="wrap">The Last Candle, demo {{E(version)}}. Every picture and number here comes straight from the game. <a href="~credits.html">Credits and licences</a></div></footer>
        <script src="~search.js"></script><script src="~wiki.js"></script>
        </body>
        </html>
        """;
    html = Regex.Replace(html, "(href|src)=\"~", $"$1=\"{root}"); var path = $"{W}/{file}"; Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, html, new UTF8Encoding(false)); pages.Add(file);
}
string Img(string p, string alt = "", string cls = "") { if (!Has(p)) missing.Add(p); return $"<img src=\"~img/{p}\" alt=\"{E(alt)}\" loading=\"lazy\"{(cls != "" ? $" class=\"{cls}\"" : "")}>"; }
string Card(string link, string img, string name, string small = "", string k = "", string col = "") => $"<a class=\"card\" href=\"~{link}\"{(k != "" ? $" data-k=\"{k}\"" : "")}{(col != "" ? $" style=\"--c:{col}\"" : "")}>{Img(img)}<div class=\"t\"><b>{E(name)}</b>{(small != "" ? $"<small>{small}</small>" : "")}</div></a>";
string Grid(IEnumerable<string> cards, string w = "210px", string r = "1", string cls = "") => !cards.Any() ? "" : $"<div class=\"grid {cls}\" style=\"{(cls == "items" ? "" : $"--w:{w};--r:{r}")}\">{string.Concat(cards)}</div>";
string Chip(string link, string img, string text) => $"<a class=\"chip\" href=\"~{link}\">{Img(img)}{E(text)}</a>";
string Dl(params (string k, string v)[] rows) => "<dl>" + string.Concat(rows.Where(r => r.v != "").Select(r => $"<div><dt>{r.k}</dt><dd>{r.v}</dd></div>")) + "</dl>";
string Fig(string img, string text) => $"<figure><a href=\"~img/{img}\">{Img(img, text)}</a><figcaption>{E(text)}</figcaption></figure>";
string H2(string t, string body) => body == "" ? "" : $"<h2 id=\"{Slug(t)}\">{E(t)}</h2>{body}";
string A(string link, string text) => $"<a href=\"~{link}\">{E(text)}</a>";
string PrevNext(string dir, List<(string id, string name)> all, string id) { int i = all.FindIndex(x => x.id == id); var p = i > 0 ? $"<a href=\"~{dir}/{all[i - 1].id}.html\">Previous: {E(all[i - 1].name)}</a>" : "<span></span>"; var n = i < all.Count - 1 ? $"<a href=\"~{dir}/{all[i + 1].id}.html\">Next: {E(all[i + 1].name)}</a>" : "<span></span>"; return $"<div class=\"prevnext\">{p}{n}</div>"; }

// ---------------------------------------------------------------- names shared by many pages
string RealmKey(JsonNode r) => S(r["key"]); string BossImg(int b) => $"monsters/boss-{S(bosses[b]["model"])}.jpg"; int RealmOf(int b) => realms.FindIndex(z => RealmKey(z) == S(bosses[b]["realm"]));
var byItem = items.ToDictionary(i => S(i["id"])); var byFoe = foes.ToDictionary(f => S(f["Id"])); var byFolk = people.ToDictionary(p => S(p["id"]));
string ItemCard(JsonNode i, string extra = "") => $"<a class=\"card item\" href=\"~items/{S(i["id"])}.html\" data-k=\"{Kind(i)} r{S(i["rarity"])}\" style=\"--c:{rcol[(int)N(i["rarity"])]}\">{Img($"items/{S(i["id"])}.png")}<div class=\"t\"><b>{E(S(i["name"]))}</b><small>{(extra != "" ? extra : $"{rarity[(int)N(i["rarity"])]} {TypeName(i).ToLower()}")}</small></div></a>";
string TypeName(JsonNode i) => S(i["type"]) switch { "head" => "Head armour", "chest" => "Chest armour", "hands" => "Gloves", "legs" => "Leg armour", "skill" => "Spell", "trophy" => "Trophy", "quest" => "Quest item", "weapon" => Cap(S(i["class"]) == "" ? "Weapon" : S(i["class"])), var t => Cap(t) };
string Kind(JsonNode i) => S(i["type"]) switch { "weapon" => "weapons", "shield" => "shields", "head" or "chest" or "hands" or "legs" => "armour", "ring" or "amulet" => "jewels", "skill" => "spells", "potion" or "scroll" => "supplies", "material" or "ore" or "trophy" => "materials", _ => "questitems" };
(string key, string name, string info)[] kinds = [("weapons", "Weapons", "Each kind of weapon moves differently. See the page of a weapon for its special attack."), ("shields", "Shields", "Hold Shift to stand behind a shield. A tap just before the blow is a parry."), ("armour", "Armour", "Head, chest, gloves and legs. Four pieces of one set give a bonus."), ("jewels", "Rings and amulets", "Small things that change how you fight."), ("spells", "Spells", "Put a spell on Q, E or R. It costs mana."), ("supplies", "Potions, food and scrolls", "Potions heal. Scrolls make you stronger for a while."), ("materials", "Materials, ores and trophies", "Sell them, or give ore to a smith."), ("questitems", "Quest items", "Things with a story of their own.")];
var world = new Dictionary<string, string> { [""] = "", ["frost"] = "The Frozen Halls", ["elder"] = "The Rooted Halls", ["rift"] = "The Rift Halls", ["brass"] = "The Brass Halls" };
string FolkCard(JsonNode p, string extra = "") => Card($"people/{S(p["id"])}.html", $"people/{S(p["id"])}-face.jpg", S(p["name"]), extra != "" ? extra : E(Work(p)));
string Work(JsonNode p) => S(p["merchant"]) != "" ? "Merchant" : S(p["role"]) switch { "smith" => "Smith", "healer" => "Healer", "guard" => "Guard", "elder" => "Village elder", _ => "Villager" };
string FoeCard(JsonNode f, string extra = "") => Card($"monsters/{S(f["Id"])}.html", $"monsters/{S(f["Id"])}.jpg", S(f["Name"]), extra != "" ? extra : roles[(int)N(f["Role"])], "f" + S(f["Role"]));
(string file, string name, string info)[] spots = [("market", "The market", "Stalls, coloured lanterns and most of the merchants."), ("west-road", "The west road", "The old road in. Pilgrims came this way."), ("bridge", "The bridge", "Over the stream, to the dungeon door."), ("crypt-door", "The crypt door", "The way down to the halls. It is always a little open."), ("station", "The station", "The night line stops here. Eventide stands ten minutes, whistles and drives on."), ("bazaar", "The caravan court", "Camels, tents and five traders. They come up the mountain road, stay eight minutes and leave."), ("castle-gate", "Highcandle Castle", "The gate. The castle runs south from the town in three steps."), ("castle-court", "The royal court", "The keep, and the great stair down to the garden."), ("castle-garden", "The garden of the guardians", "Round, quiet, and right over the valley."), ("south-homes", "The south homes", "Quiet houses with gardens, all open to visitors."), ("pool", "The pool", "Still water, reeds and fireflies.")];
(string file, string name, string target)[] gates = [("gate-ember", "The Ember Throat", "gate_ember"), ("gate-frost", "The White Silence", "gate_frost"), ("gate-grove", "The Drowned Garden", "gate_grove"), ("gate-storm", "The Broken Sky", "gate_storm")];
var affix = new Dictionary<string, (string info, string col)> { ["Swift"] = ("Moves 50 % faster and strikes 30 % faster.", "#33E6FF"), ["Brutal"] = ("Its blows hurt 60 % more.", "#FF331A"), ["Warded"] = ("Takes 35 % less damage and is hard to knock off balance.", "#E6E64D"), ["MoltenTrail"] = ("Leaves burning ground behind it.", "#FF7300"), ["Summoner"] = ("Calls more monsters while it sees you.", "#9933FF"), ["Vampiric"] = ("Heals itself when it hits you.", "#CC1A40"), ["Shielded"] = ("Stands behind a ward that must be broken first.", "#59A6FF"), ["Volatile"] = ("Explodes a moment after it dies. Step back.", "#FFBF1A"), ["Splitter"] = ("Two small ones climb out when it falls.", "#66FF59") };
string AffixName(string a) => a == "MoltenTrail" ? "Molten Trail" : a;

// where monsters are: every realm has its own list; a room asks for a kind (swarm, brute, ...) and each new game picks who comes
List<JsonNode> Layout(int realm) => rooms[realm % 2].Count > 0 ? rooms[realm % 2] : rooms[0];
string RealmRoom(int realm, string title) { int i = rooms[0].FindIndex(x => S(x["title"]) == title); var base0 = Arr(realms[0]["rooms"]).Select(S).ToList(); int k = base0.IndexOf(title); var names = Arr(realms[realm]["rooms"]).Select(S).ToList(); return k >= 0 && k < names.Count ? names[k] : title; }
var found = new Dictionary<string, List<int>>(); for (int r = 0; r < realms.Count; r++) foreach (var id in Arr(beasts["homes"]![RealmKey(realms[r])]).Select(S)) { if (!byFoe.ContainsKey(id)) continue; if (!found.TryGetValue(id, out var l)) found[id] = l = []; l.Add(r); }

// ---------------------------------------------------------------- items
string[] matDrops = ["bone_shard", "ember_stone", "holy_relic", "ore_iron", "ore_silver", "ore_ember", "ore_void", "grave_candle", "imp_skull", "wight_dust", "hound_fang"], useDrops = ["potion_red", "potion_blue", "potion_green", "potion_great", "food_bread", "scroll_might", "scroll_ward", "scroll_keen", "scroll_haste", "scroll_renewal", "scroll_flame", "scroll_portal"];
string[] gear = ["weapon", "shield", "head", "chest", "hands", "legs", "ring", "amulet", "skill"];
bool GearDrop(JsonNode i) => gear.Contains(S(i["type"])) && N(i["value"]) > 0 && S(i["id"]) != "rusted_sword"; bool CommonDrop(JsonNode i) => matDrops.Contains(S(i["id"])) || useDrops.Contains(S(i["id"]));
var callings = Arr(game["callings"]).ToList(); string[] callInfo = ["Sword and fire. Balanced. The fifth cut throws a wave of light.", "Axe and thorn step. Slow and wide. The last cut keeps spinning.", "Dagger and shadow dash. Very fast, short reach. Ends with five thrown knives.", "Hammer and holy light. Heavy. Breaks the ground and stuns.", "Spear and grave thorns. Long reach, narrow. Pierces a whole line."];
string[] callHero = ["sword", "axe", "dagger", "club", "spear"];
string Special(string cls) => cls switch { "dagger" or "claw" => "28 % faster, and the fifth strike throws five knives", "axe" => "The third strike cleaves, the fifth keeps spinning", "club" or "hammer" or "mace" => "Slower and heavier. The third and fifth blows shake the ground", "spear" or "lance" or "polearm" => "Longer, narrower thrusts. The third and fifth pierce a whole line", _ => "The fifth strike throws a wave of light" };
var setBonus = Arr(game["setsay"]).Where(q => Arr(q["steps"]).Any()).ToDictionary(q => S(q["id"]), q => string.Join("; ", Arr(q["steps"]).Select(t => $"{S(t["n"])} pieces give {E(S(t["say"]))}")));
foreach (var i in items)
{
    string id = S(i["id"]), name = S(i["name"]), t = S(i["type"]); int r = (int)N(i["rarity"]); var sellers = merchants.Where(m => Arr(m["sells"]).Any(x => S(x) == id)).ToList(); var buyers = merchants.Where(m => N(i["value"]) > 0 && Arr(m["buys"]).Any(b => S(b["what"]) == t || S(b["what"]) == id)).ToList();
    var set = sets.FirstOrDefault(s => S(s["id"]) == S(i["set"]) && S(i["set"]) != ""); var start = callings.Where(c => S(c["weapon"]) == id || S(c["spell"]) == id).Select(c => S(c["name"])).ToList();
    var ways = new List<string>();
    foreach (var c in start) ways.Add($"You begin with it as {(c == "Lancer" || true ? "a" : "")} {A("play.html#callings", c)}.");
    foreach (var m in sellers) { var who = people.FirstOrDefault(p => S(p["merchant"]) == S(m["name"])); ways.Add($"Buy it from {(who != null ? A($"people/{S(who["id"])}.html", S(m["name"])) : E(S(m["name"])))} for about {Num(Math.Ceiling(N(i["value"]) * N(m["markup"])))} gold."); }
    string own = S(i["set"]); if (S(i["world"]) == "train") ways.Add("Sable sells it beside the train, for a lot of money. Some of her goods come only in their own season.");
    else if (id.StartsWith("saga_")) ways.Add($"The reward of one part of a long quest line. {A($"items/set-{own}.html", "See the whole set")}.");
    else if (own.StartsWith("start_")) ways.Add($"You can {A("heroes.html", "begin a new game")} with it.");
    else if (own is "emberset" or "stormset" or "moonset" or "ravenset" or "sunset" or "angelset") ways.Add($"In the chests after every fifth wave of the {A("more.html", "Colosseum and the arena")}.");
    else if (GearDrop(i)) ways.Add($"{A("drops.html", "Drops")} from any monster or chest{(N(i["lvl"]) > 4 ? $" once you are level {Num(N(i["lvl"]) - 3)}" : "")}{(S(i["world"]) != "" ? $", but only in {A($"world/{S(i["world"])}.html", world[S(i["world"])])}" : "")}.");
    if (CommonDrop(i)) ways.Add($"{A("drops.html", "Drops")} from monsters as a common item.");
    if (ways.Count == 0) ways.Add("It is in the game's books, but this demo has no way to get it yet.");
    var stats = Dl(("Kind", TypeName(i)), ("Rarity", $"<span style=\"color:{rcol[r]}\">{rarity[r]}</span>"), ("Item level", N(i["lvl"]) > 0 ? Num(N(i["lvl"])) : ""), ("Damage", N(i["dmg"]) > 0 ? "x" + Num(N(i["dmg"])) : ""), ("Element", Cap(S(i["elem"]))), ("Attack speed", N(i["spd"]) > 0 ? "x" + Num(N(i["spd"])) : ""), ("Reach", N(i["reach"]) > 0 ? Num(N(i["reach"])) : ""), ("Stagger", N(i["poise"]) > 0 ? "x" + Num(N(i["poise"])) : ""), ("Critical chance", N(i["crit"]) > 0 ? "+" + Pct(N(i["crit"])) : ""), ("Defence", N(i["def"]) > 0 ? "+" + Num(N(i["def"])) : ""), ("Health", N(i["hp"]) > 0 ? "+" + Num(N(i["hp"])) : ""), ("Stamina", N(i["stam"]) > 0 ? "+" + Num(N(i["stam"])) : ""), (t == "skill" ? "Mana cost" : "Mana", N(i["mana"]) > 0 ? (t == "skill" ? "" : "+") + Num(N(i["mana"])) : ""), ("Spell power", N(i["spellpow"]) > 0 ? "+" + Pct(N(i["spellpow"])) : ""), ("Heals", N(i["heal"]) > 0 ? Num(N(i["heal"])) : ""), ("Cooldown", N(i["cd"]) > 0 ? Num(N(i["cd"])) + " s" : ""), ("Lasts", N(i["dur"]) > 0 ? Num(N(i["dur"])) + " s" : ""), ("Stack", N(i["stack"]) > 1 ? Num(N(i["stack"])) : ""), ("Value", N(i["value"]) > 0 ? Num(N(i["value"])) + " gold" : ""));
    var like = items.Where(x => S(x["type"]) == t && S(x["id"]) != id && (t != "weapon" || S(x["class"]) == S(i["class"]))).OrderBy(x => Math.Abs(N(x["value"]) - N(i["value"]))).Take(6).ToList(); var hero = S(i["class"]) switch { "sword" or "axe" or "dagger" or "spear" => S(i["class"]), "club" or "hammer" or "mace" => "club", _ => "" };
    Page($"items/{id}.html", name, $"{name}: {S(i["desc"])}", $"""
        <h1>{E(name)}</h1><div class="sheet"><div><p class="quote">{E(S(i["desc"]))}</p>
        <h2>How to get it</h2><ul>{string.Concat(ways.Distinct().Select(x => $"<li>{x}</li>"))}</ul>
        {(t == "weapon" && S(i["class"]) != "" ? H2("How it fights", $"<p>{Special(S(i["class"]))}.</p>{(hero != "" ? $"<figure style=\"max-width:260px\">{Img($"hero/{hero}.jpg", "The hero with this kind of weapon")}<figcaption>The hero with this kind of weapon</figcaption></figure>" : "")}") : "")}
        {(set != null ? H2("Part of a set", $"<p>{A($"items/set-{S(set["id"])}.html", S(set["name"]))}: {(setBonus.TryGetValue(S(set["id"]), out var give) ? give : SetBonus(set))}.</p>{Grid(items.Where(x => S(x["set"]) == S(set["id"])).Select(x => ItemCard(x)), cls: "items")}") : "")}
        {(buyers.Count > 0 ? H2("Who buys it", string.Concat(buyers.Select(m => people.FirstOrDefault(p => S(p["merchant"]) == S(m["name"])) is { } w ? Chip($"people/{S(w["id"])}.html", $"people/{S(w["id"])}-face.jpg", S(m["name"])) : ""))) : "")}
        {H2("Things like it", Grid(like.Select(x => ItemCard(x)), cls: "items"))}</div>
        <div class="box" style="--c:{rcol[r]}">{Img($"items/{id}.png", name, "big")}{stats}</div></div>
        """, null, ("items/index.html", "Items"));
    Find(name, $"{rarity[r]} {TypeName(i).ToLower()}", $"items/{id}.html", $"items/{id}.png");
}
string SetBonus(JsonNode s) => string.Join(", ", new[] { N(s["def"]) > 0 ? $"+{Num(N(s["def"]))} defence" : "", N(s["hp"]) > 0 ? $"+{Num(N(s["hp"]))} health" : "", N(s["dmg"]) > 0 ? $"+{Pct(N(s["dmg"]))} damage" : "", N(s["crit"]) > 0 ? $"+{Pct(N(s["crit"]))} critical chance" : "", N(s["spellpow"]) > 0 ? $"+{Pct(N(s["spellpow"]))} spell power" : "" }.Where(x => x != ""));
var setSay = Arr(game["setsay"]).ToDictionary(q => S(q["id"]), q => Arr(q["steps"]).ToList());
foreach (var s in sets)
{
    var parts = items.Where(x => S(x["set"]) == S(s["id"])).ToList(); var steps = setSay.TryGetValue(S(s["id"]), out var l) ? l : []; if (parts.Count == 0) continue; int r = parts.Max(x => (int)N(x["rarity"]));
    Page($"items/set-{S(s["id"])}.html", S(s["name"]), $"The set {S(s["name"])}.", $"<h1>{E(S(s["name"]))}</h1><p class=\"lead\"><span style=\"color:{rcol[r]}\">{rarity[r]}</span> set, {parts.Count} pieces.</p><h2>What it gives</h2><ul>{string.Concat(steps.Select(q => $"<li><b>{S(q["n"])} pieces:</b> {E(S(q["say"]))}</li>"))}</ul><h2>The pieces</h2>{Grid(parts.Select(x => ItemCard(x)), cls: "items")}", null, ("items/index.html", "Items"), ("items/sets.html", "Sets"));
    Find(S(s["name"]), "Set", $"items/set-{S(s["id"])}.html", $"items/{S((parts.FirstOrDefault(x => S(x["type"]) == "chest") ?? parts[0])["id"])}.png");
}
Page("items/sets.html", "Sets", "All sets and what they give.", $"<h1>Sets</h1><p class=\"lead\">Pieces that belong together. The more you wear, the more they give. A full epic, legendary or golden set wakes two powers that you can see on the hero.</p>{string.Concat(sets.Where(s => items.Any(x => S(x["set"]) == S(s["id"]))).GroupBy(s => items.Where(x => S(x["set"]) == S(s["id"])).Max(x => (int)N(x["rarity"]))).OrderByDescending(g => g.Key).Select(g => H2(rarity[g.Key] + " sets", Grid(g.Select(s => { var parts = items.Where(x => S(x["set"]) == S(s["id"])).ToList(); var last = setSay.TryGetValue(S(s["id"]), out var l) && l.Count > 0 ? S(l[^1]["say"]) : ""; return Card($"items/set-{S(s["id"])}.html", $"items/{S((parts.FirstOrDefault(x => S(x["type"]) == "chest") ?? parts[0])["id"])}.png", S(s["name"]), E(last), "", rcol[g.Key]); }), "230px"))))}", null, ("items/index.html", "Items"));
string Sets(string not = "") => string.Concat(sets.Where(s => S(s["id"]) != not).Select(s => Chip($"items/set-{S(s["id"])}.html", $"items/{S((items.FirstOrDefault(x => S(x["set"]) == S(s["id"]) && S(x["type"]) == "chest") ?? items.First(x => S(x["set"]) == S(s["id"])))["id"])}.png", S(s["name"]))));
Page("items/index.html", "Items", "Every weapon, armour, spell, potion and material.", $"""
    <h1>Items</h1><p class="lead">All {items.Count} of them. The colour shows how rare a thing is.</p>
    <div class="filters" role="group" aria-label="Show"><button data-f="*" aria-pressed="true">All</button>{string.Concat(kinds.Select(k => $"<button data-f=\"{k.key}\" aria-pressed=\"false\">{k.name}</button>"))}{string.Concat(rarity.Select((x, n) => $"<button data-f=\"r{n}\" aria-pressed=\"false\" style=\"border-color:{rcol[n]}\">{x}</button>"))}</div>
    <section>{H2("Sets", $"<p>{A("items/sets.html", "All sets and what they give")}</p>" + Sets())}</section>
    {string.Concat(kinds.Select(k => { var l = items.Where(i => Kind(i) == k.key).OrderBy(i => S(i["type"])).ThenBy(i => S(i["class"])).ThenBy(i => N(i["rarity"])).ThenBy(i => N(i["value"])).ToList(); return $"<section data-k=\"{k.key} {string.Join(' ', l.Select(i => "r" + S(i["rarity"])).Distinct())}\">{H2(k.name, $"<p>{k.info}</p>" + Grid(l.Select(x => ItemCard(x)), cls: "items"))}</section>"; }))}
    """);

// ---------------------------------------------------------------- monsters
string Element(double t) => (int)t switch { 0 => "Physical", 1 => "Fire", 2 => "Cold", 3 => "Lightning", 4 => "Poison", 5 => "Shadow", 6 => "Holy", _ => "" };
var foeOrder = foes.OrderBy(f => N(f["Role"]) switch { 3 => 0, 0 => 1, 1 => 2, _ => 3 }).ThenBy(f => N(f["Health"])).Select(f => (S(f["Id"]), S(f["Name"]))).ToList();
string RoleTip(int r) => r switch { 0 => "It walks up to you and strikes. Watch for the raised arm, dodge, then answer.", 1 => "It keeps its distance and shoots. Dodge sideways and close in quickly.", 2 => "Slow, heavy and hard to stop. Never stand in front when it swings.", _ => "Weak alone, dangerous in a group. Wide strikes clear them out." };
foreach (var f in foes)
{
    string id = S(f["Id"]), name = S(f["Name"]); int role = (int)N(f["Role"]); found.TryGetValue(id, out var where); var kin = foes.Where(x => S(x["ModelId"]) == S(f["ModelId"]) && S(x["Id"]) != id).ToList();
    var places = where == null ? $"<p>You meet it in {A("play.html#modes", "endless waves")}.</p>" : $"<p>In {string.Join(", ", where.Select(w => A($"world/{RealmKey(realms[w])}.html", S(realms[w]["name"]))))}. Every new game picks other monsters for each room, so you never know which door it stands behind. {A("play.html#modes", "Endless waves")} call monsters from all halls.</p>";
    Page($"monsters/{id}.html", name, $"{name}, a {roles[role].ToLower()} monster.", $"""
        <h1>{E(name)}</h1><div class="sheet"><div><p class="lead">{RoleTip(role)}</p>
        <h2>Where it waits</h2>{places}
        <h2>What it drops</h2><p>16 times in 100 it leaves gear, and 24 times in 100 a common item. An elite one always leaves gear. {A("drops.html", "See all drop chances")}</p>{Grid(matDrops.Take(6).Select(x => ItemCard(byItem[x])), cls: "items")}
        {H2("The same body, another danger", Grid(kin.Select(x => FoeCard(x)), "170px", "7/8"))}
        {H2("Also " + roles[role].ToLower(), Grid(foes.Where(x => (int)N(x["Role"]) == role && S(x["Id"]) != id && !kin.Contains(x)).OrderBy(x => where != null && found.TryGetValue(S(x["Id"]), out var o) && o.Intersect(where).Any() ? 0 : 1).ThenBy(x => (S(x["Id"]) + id).Sum(c => c * 31) % 97).Take(5).Select(x => FoeCard(x)), "170px", "7/8"))}</div>
        <div class="box">{Img($"monsters/{id}.jpg", name)}{Dl(("Kind", roles[role]), ("Health", Num(N(f["Health"]))), ("Armour", Num(N(f["Armor"]))), ("Damage", Num(N(f["Damage"]))), ("Hits with", Element(N(f["HitType"]))), ("Speed", Num(N(f["MoveSpeed"])) + " m/s"), ("Reach", Num(N(f["AttackRange"])) + " m"), ("Sees you from", Num(N(f["SightRange"])) + " m"), ("Time to dodge", Num(N(f["Windup"])) + " s"), ("Balance", Num(N(f["Poise"]))), ("Experience", Num(N(f["Xp"]))))}</div></div>
        {PrevNext("monsters", foeOrder, id)}
        """, null, ("monsters/index.html", "Monsters"));
    Find(name, roles[role] + " monster", $"monsters/{id}.html", $"monsters/{id}.jpg");
}
var bossDef = Arr(Load("enemies")["Enemies"]).First(e => N(e["Role"]) == 4); string BossLink(int b) => $"monsters/boss-{S(bosses[b]["model"])}.html";
string BossCard(int b) => Card(BossLink(b), BossImg(b), S(bosses[b]["name"]), "Boss of " + E(S(realms[RealmOf(b)]["name"])), "f4"); var bossOrder = Enumerable.Range(0, bosses.Count).Select(b => ("boss-" + S(bosses[b]["model"]), S(bosses[b]["name"]))).ToList();
for (int b = 0; b < bosses.Count; b++)
{
    int bb = b, r = RealmOf(b); var z = realms[r]; string key = RealmKey(z), name = S(bosses[b]["name"]), element = b < realms.Count ? S(z["bossElement"]) : S(bosses[b]["element"]); var end = Arr(z["rooms"]).Select(S).Last(); var pic = RoomPic(r, "The Drowned Crypt"); int nth = Enumerable.Range(0, b).Count(x => RealmOf(x) == r);
    Page(BossLink(b), name, $"{name}, boss of {S(z["name"])}.", $"""
        <h1>{E(name)}</h1><div class="sheet"><div><p class="lead">A boss of {A($"world/{key}.html", S(z["name"]))}. It waits in {E(end)} behind two seals, on depth {r + 1 + nth * realms.Count}.</p>
        <h2>How to reach it</h2><p>Break the two seals first: one in {E(RealmRoom(r, "The Burnt Library"))}, one in {E(RealmRoom(r, "The Drowned Forge"))}. Then three waves come before the boss does. In {A("play.html#modes", "endless waves")} any boss can come at any tenth wave.</p>
        <h2>The fight</h2><p>Red shapes on the ground show where the next blow lands. Step out, then strike while it recovers. It fights with {E(element.ToLower())}, so {A("items/index.html", "armour")} against it helps.</p>
        <h2>What it drops</h2><p>Four pieces of gear with much better odds for rare ones, and four common items. {A("drops.html", "See all drop chances")}</p>{(pic != "" ? Fig(pic, end) : "")}
        {H2("The other bosses of these halls", Grid(Enumerable.Range(0, bosses.Count).Where(x => x != bb && RealmOf(x) == r).Select(BossCard), "170px", "7/8"))}</div>
        <div class="box">{Img(BossImg(b), name)}{Dl(("Kind", "Boss"), ("Health", Num(N(bossDef["Health"])) + " on the first depth"), ("Armour", Num(N(bossDef["Armor"]))), ("Damage", Num(N(bossDef["Damage"]))), ("Element", Cap(element)), ("Experience", Num(N(bossDef["Xp"]))))}</div></div>
        {PrevNext("monsters", bossOrder, "boss-" + S(bosses[b]["model"]))}
        """, null, ("monsters/index.html", "Monsters"));
    Find(name, "Boss", BossLink(b), BossImg(b));
}
Page("monsters/index.html", "Monsters", "Every monster and boss.", $"""
    <h1>Monsters</h1><p class="lead">{foes.Count} kinds of monster and {bosses.Count} bosses.</p>
    <div class="filters" role="group" aria-label="Show"><button data-f="*" aria-pressed="true">All</button><button data-f="f4" aria-pressed="false">Bosses</button>{string.Concat(new[] { 3, 0, 1, 2 }.Select(r => $"<button data-f=\"f{r}\" aria-pressed=\"false\">{roles[r]}</button>"))}</div>
    <section data-k="f4">{H2("Bosses", Grid(Enumerable.Range(0, bosses.Count).OrderBy(RealmOf).Select(BossCard), "210px", "7/8"))}</section>
    {string.Concat(new[] { 3, 0, 1, 2 }.Select(r => $"<section data-k=\"f{r}\">{H2(r switch { 3 => "Swarm: they come in numbers", 0 => "Melee: they come close", 1 => "Ranged: they keep away", _ => "Brutes: slow and heavy" }, Grid(foeOrder.Select(o => byFoe[o.Item1]).Where(f => (int)N(f["Role"]) == r).Select(f => FoeCard(f)), "210px", "7/8"))}</section>"))}
    {H2("Elite powers", $"<p>An elite glows in the colour of its power and always drops gear.</p><div class=\"grid\" style=\"--w:260px\">{string.Concat(Arr(game["affixes"]).Select(S).Select(a => $"<div class=\"card\" style=\"--c:{affix[a].col};border-left:4px solid {affix[a].col}\"><div class=\"t\"><b>{AffixName(a)}</b><small>{affix[a].info}</small></div></div>"))}</div>")}
    """);

// ---------------------------------------------------------------- people
var folkOrder = people.OrderBy(p => S(p["name"])).Select(p => (S(p["id"]), S(p["name"]))).ToList();
string FloorName(double f) => (int)f switch { -1 => "the basement", 0 => "the ground floor", 1 => "the first floor", _ => "the second floor" };
foreach (var p in people)
{
    string id = S(p["id"]), name = S(p["name"]), house = S(p["house"]); bool deep = below.Contains(p); var shop = merchants.FirstOrDefault(m => S(m["name"]) == S(p["merchant"])); var gives = quests.Where(q => S(q["giver"]) == id).ToList(); var named = quests.Where(q => S(q["giver"]) != id && (S(q["turnin"]) == id || Arr(q["objectives"]).Any(o => S(o["target"]) == id))).ToList();
    var at = deep ? $"{A("world/crypt.html", "The Drowned Halls")}, in the first room" : house != "" ? $"{A($"world/{Slug(house)}.html", house)}, {FloorName(N(p["floor"]))}" : A("world/candlepeak.html#map", "Candlepeak"); var room = house != "" ? $"places/{Slug(house)}-floor{S(p["floor"])}.jpg" : "";
    Page($"people/{id}.html", name, $"{name} of Candlepeak.", $"""
        <h1>{E(name)}</h1><div class="sheet"><div>{(S(p["idle"]) != "" ? $"<p class=\"quote\">“{E(S(p["idle"]))}”</p>" : "")}
        {H2("Quests", string.Concat(gives.Select(q => $"<p>{A($"quests/{S(q["id"])}.html", S(q["title"]))}: {E(S(q["intro"]))}</p>")) + string.Concat(named.Select(q => $"<p>Has a part in {A($"quests/{S(q["id"])}.html", S(q["title"]))}.</p>")))}
        {(shop != null ? H2("Sells", Grid(Arr(shop["sells"]).Select(S).Where(byItem.ContainsKey).Select(x => ItemCard(byItem[x], $"{Num(Math.Ceiling(N(byItem[x]["value"]) * N(shop["markup"])))} gold")), cls: "items")) + H2("Buys", "<ul>" + string.Concat(Arr(shop["buys"]).Select(b => $"<li>{(byItem.TryGetValue(S(b["what"]), out var bi) ? A($"items/{S(b["what"])}.html", S(bi["name"])) : E(Cap(S(b["what"]))))}: {Pct(N(b["rate"]))} of its value</li>")) + "</ul>") : "")}
        {(room != "" && Has(room) ? H2("At home", Fig(room, $"{house}, {FloorName(N(p["floor"]))}")) : "")}
        {H2(deep ? "Others below" : house != "" ? "Others in the house" : "Neighbours", Grid((deep ? below : folk.Where(x => S(x["house"]) == house)).Where(x => S(x["id"]) != id).Take(8).Select(x => FolkCard(x)), "150px"))}</div>
        <div class="box">{Img($"people/{id}.jpg", name)}{Dl(("Work", Work(p)), ("Home", at), ("Helps with", S(p["service"]) == "smith" ? "Making gear stronger" : Cap(S(p["service"]))))}</div></div>
        {PrevNext("people", folkOrder, id)}
        """, null, ("people/index.html", "People"));
    Find(name, Work(p), $"people/{id}.html", $"people/{id}-face.jpg");
}
Page("people/index.html", "People", "Everyone you can talk to.", $"""
    <h1>People</h1><p class="lead">{people.Count} people live around the last candle. Press <kbd>E</kbd> next to anyone to talk.</p>
    {H2("Merchants and smiths", Grid(people.Where(p => S(p["merchant"]) != "" || S(p["service"]) != "").Select(p => FolkCard(p)), "170px"))}
    {H2("Out in the village", Grid(folk.Where(p => S(p["house"]) == "" && S(p["merchant"]) == "").Select(p => FolkCard(p)), "170px"))}
    {string.Concat(houses.Select(h => H2(h, Grid(folk.Where(p => S(p["house"]) == h).OrderBy(p => N(p["floor"])).Select(p => FolkCard(p, Cap(FloorName(N(p["floor"]))))), "170px"))))}
    {H2("Down in the halls", Grid(below.Select(p => FolkCard(p)), "170px"))}
    """);

// ---------------------------------------------------------------- world
string RoomPic(int realm, string title) { foreach (var c in new[] { $"places/{RealmKey(realms[realm])}-{Slug(title)}.jpg", $"places/{RealmKey(realms[realm])}-{Slug(RealmRoom(realm, title))}.jpg" }) if (Has(c)) return c; return ""; }
string RealmPic(int r) { foreach (var t in new[] { "The Flooded Cistern", "Ossuary Hall", "The Last Candle" }) if (RoomPic(r, t) is { Length: > 0 } p) return p; return Has($"places/gate-ember.jpg") ? "places/crypt-the-flooded-cistern.jpg" : ""; }
string Air(string a) => a switch { "Snow" => "Falling snow", "Ash" => "Ash in the air", "Spores" => "Drifting spores", "Sparks" => "Sparks in the air", "Dust" => "Dust in the air", "Embers" => "Embers in the air", "None" or "" => "Still, cold air", _ => Cap(a) };
for (int r = 0; r < realms.Count; r++)
{
    var z = realms[r]; string key = RealmKey(z), name = S(z["name"]); int rr = r; var layout = Layout(r);
    var mobs = found.Where(f => f.Value.Contains(rr)).Select(f => byFoe[f.Key]).OrderBy(f => N(f["Health"])).ToList(); var own = items.Where(i => S(i["world"]) == key && key != "crypt").ToList(); var trader = S(z["merchant"]) == "" ? null : people.FirstOrDefault(p => S(p["merchant"]) == S(z["merchant"])); var mer = merchants.FirstOrDefault(m => S(m["name"]) == S(z["merchant"]));
    string roomHtml = string.Concat(layout.Select(x => { string t = S(x["title"]), nm = RealmRoom(rr, t), pic = RoomPic(rr, t); var packs = Arr(x["packs"]).Select(p => (role: byFoe.TryGetValue(S(p["id"]), out var pf) ? (int)N(pf["Role"]) : -1, n: N(p["n"]), elite: B(p["elite"]))).Where(p => p.role >= 0).ToList(); return $"<div>{(pic != "" ? Fig(pic, "") : "")}<h3 id=\"{Slug(nm)}\">{E(nm)}</h3><p>{(B(x["seal"]) ? "Holds a seal. " : "")}{(t == "The Drowned Crypt" ? $"The boss room. {A(BossLink(rr), S(z["boss"]))} comes after three waves. " : packs.Count == 0 ? "A safe room. Nothing hunts you here." : "Waiting for you: " + string.Join(", ", packs.GroupBy(p => (p.role, p.elite)).Select(g => $"{Num(g.Sum(q => q.n))} {(g.Key.elite ? "elite " : "")}{roles[g.Key.role].ToLower()}")) + ".")}</p></div>"; }));
    Page($"world/{key}.html", name, $"{name}: rooms, monsters and treasure.", $"""
        <h1>{E(name)}</h1><p class="lead">{(r == 0 ? "The first halls under the village. The door is over the bridge, to the north." : $"Depth {r + 1} of the dungeon. Beat {A(BossLink(r - 1), S(realms[r - 1]["boss"]))} and go down.")} {E(Air(S(z["air"])))}, and flames that burn <span style="color:{S(z["flame"])}">in their own colour</span>.</p>
        <div class="wide">{Img(RealmPic(r), name)}</div>
        <h2>Map</h2>{HallMap(layout, r)}
        <h2>Rooms</h2><div class="shots">{roomHtml}</div>
        {H2("Bosses", Grid(Enumerable.Range(0, bosses.Count).Where(b => RealmOf(b) == rr).Select(BossCard), "170px", "7/8"))}
        {H2("Monsters", Grid(mobs.Select(m => FoeCard(m)), "170px", "7/8"))}
        {H2("Only found here", Grid(own.Select(i => ItemCard(i)), cls: "items"))}
        {(trader != null ? H2("Merchant", FolkCardOne(trader)) : mer != null ? H2("Merchant", $"<p>{E(S(z["merchant"]))} sets up shop in the first room.</p>{Grid(Arr(mer["sells"]).Select(S).Where(byItem.ContainsKey).Select(x => ItemCard(byItem[x], $"{Num(Math.Ceiling(N(byItem[x]["value"]) * N(mer["markup"])))} gold")), cls: "items")}") : "")}
        {H2("Other halls", Grid(Enumerable.Range(0, realms.Count).Where(x => x != rr).Select(RealmCard), "240px", "16/9"))}
        """, null, ("world/index.html", "World"));
    Find(name, "Dungeon", $"world/{key}.html", RealmPic(r));
    foreach (var x in layout) if (RoomPic(r, S(x["title"])) is { Length: > 0 } rp) Find(RealmRoom(r, S(x["title"])), "Room in " + name, $"world/{key}.html#{Slug(RealmRoom(r, S(x["title"])))}", rp);
}
string FolkCardOne(JsonNode p) => Grid([FolkCard(p)], "170px").Replace("--w:170px", "--w:170px;max-width:200px");
string RealmCard(int r) => Card($"world/{RealmKey(realms[r])}.html", RealmPic(r), S(realms[r]["name"]), $"Depth {r + 1}. Boss: {E(S(realms[r]["boss"]))}");
string HallMap(List<JsonNode> l, int r)
{
    double x0 = l.Min(z => N(z["x"]) - N(z["w"]) / 2) - 4, x1 = l.Max(z => N(z["x"]) + N(z["w"]) / 2) + 4, z0 = l.Min(z => N(z["z"]) - N(z["h"]) / 2) - 4, z1 = l.Max(z => N(z["z"]) + N(z["h"]) / 2) + 4; double k = 11; var s = new StringBuilder($"<svg class=\"map\" viewBox=\"0 0 {Num((x1 - x0) * k)} {Num((z1 - z0) * k)}\" role=\"img\" aria-label=\"Map of {E(S(realms[r]["name"]))}\">");
    foreach (var z in l) { string nm = RealmRoom(r, S(z["title"])); bool boss = S(z["title"]) == "The Drowned Crypt", seal = B(z["seal"]); double w = N(z["w"]) * k, h = N(z["h"]) * k, x = (N(z["x"]) - x0) * k - w / 2, y = (z1 - N(z["z"])) * k - h / 2; s.Append($"<a href=\"#{Slug(nm)}\"><rect x=\"{Num(x)}\" y=\"{Num(y)}\" width=\"{Num(w)}\" height=\"{Num(h)}\" rx=\"6\" fill=\"{(boss ? "#d5402f" : seal ? "#c7944d" : S(realms[r]["flame"]))}\" fill-opacity=\".22\" stroke=\"{(boss ? "#d5402f" : seal ? "#ffd173" : "#8a6a42")}\" stroke-width=\"2\"/><text x=\"{Num(x + w / 2)}\" y=\"{Num(y + h / 2)}\" text-anchor=\"middle\">{E(nm)}</text><text x=\"{Num(x + w / 2)}\" y=\"{Num(y + h / 2 + 19)}\" text-anchor=\"middle\" style=\"fill:#ccba9c;font-weight:400\">{(boss ? "boss" : seal ? "seal" : Arr(z["packs"]).Any() ? "" : "safe")}</text></a>"); }
    return s + "</svg>";
}
foreach (var h in houses)
{
    var s = Slug(h); var home = folk.Where(p => S(p["house"]) == h).ToList();
    Page($"world/{s}.html", h, $"{h} in Candlepeak, floor by floor.", $"""
        <h1>{E(h)}</h1><p class="lead">A house in {A("world/candlepeak.html", "Candlepeak")} with a basement and three floors. The door is open: walk in, and take the stairs up or down.</p>
        <div class="wide">{Img($"places/{s}-outside.jpg", h)}</div>
        <h2>Floor by floor</h2><div class="shots">{string.Concat(new[] { -1, 0, 1, 2 }.Where(f => Has($"places/{s}-floor{f}.jpg")).Select(f => Fig($"places/{s}-floor{f}.jpg", Cap(FloorName(f)))))}</div>
        {H2("Who lives here", Grid(home.OrderBy(p => N(p["floor"])).Select(p => FolkCard(p, Cap(FloorName(N(p["floor"]))))), "170px"))}
        {H2("Other houses", Grid(houses.Where(x => x != h).Select(HouseCard), "220px", "16/9"))}
        """, null, ("world/index.html", "World"), ("world/candlepeak.html", "Candlepeak"));
    Find(h, "House in Candlepeak", $"world/{s}.html", $"places/{s}-outside.jpg");
}
string HouseCard(string h) => Card($"world/{Slug(h)}.html", $"places/{Slug(h)}-outside.jpg", h, "Basement and three floors");
string VillageMap()
{
    double k = 13, x0 = folk.Min(p => N(p["x"])) - 7, x1 = Math.Max(38, folk.Max(p => N(p["x"])) + 7), z0 = folk.Min(p => N(p["z"])) - 8, z1 = Math.Max(36, folk.Max(p => N(p["z"])) + 5); string X(double v) => Num((v - x0) * k); string Y(double v) => Num((z1 - v) * k); var s = new StringBuilder($"<svg class=\"map\" viewBox=\"0 0 {Num((x1 - x0) * k)} {Num((z1 - z0) * k)}\" role=\"img\" aria-label=\"Map of Candlepeak with everyone who lives there\"><circle cx=\"{X(0)}\" cy=\"{Y(0)}\" r=\"150\" fill=\"#ffa940\" fill-opacity=\".08\"/><circle cx=\"{X(0)}\" cy=\"{Y(0)}\" r=\"9\" fill=\"#ffd173\"/><text x=\"{X(0)}\" y=\"{Num((z1) * k + 28)}\" text-anchor=\"middle\">The great candle</text>");
    foreach (var h in houses) { var l = folk.Where(p => S(p["house"]) == h).ToList(); if (l.Count == 0) continue; double x = l.Average(p => N(p["x"])), z = l.Average(p => N(p["z"])); s.Append($"<a href=\"~world/{Slug(h)}.html\"><rect x=\"{Num((x - x0) * k - 48)}\" y=\"{Num((z1 - z) * k - 40)}\" width=\"96\" height=\"80\" rx=\"7\" fill=\"#c7944d\" fill-opacity=\".25\" stroke=\"#c7944d\" stroke-width=\"2\"/><text x=\"{X(x)}\" y=\"{Num((z1 - z) * k + 58)}\" text-anchor=\"middle\">{E(h)}</text></a>"); }
    (string n, double x, double z, string id)[] marks = [("Market", 10, -7.5, "market"), ("West road", -23, -6, "west-road"), ("Bridge", -9, 19, "bridge"), ("Crypt door", -10, 31, "crypt-door"), ("Pool", -20, 16, "pool"), ("Ember Throat", 24, 17, "gate-ember"), ("White Silence", 29.5, 7.5, "gate-frost"), ("Drowned Garden", 30, -3.5, "gate-grove"), ("Broken Sky", 26.5, -15, "gate-storm")];
    foreach (var m in marks) s.Append($"<a href=\"#{m.id}\"><circle cx=\"{X(m.x)}\" cy=\"{Y(m.z)}\" r=\"6\" fill=\"#58a8ff\"/><text x=\"{X(m.x)}\" y=\"{Num((z1 - m.z) * k - 12)}\" text-anchor=\"middle\">{m.n}</text></a>");
    foreach (var p in folk.Where(p => S(p["house"]) == "")) s.Append($"<a href=\"~people/{S(p["id"])}.html\"><title>{E(S(p["name"]))}</title><circle cx=\"{X(N(p["x"]))}\" cy=\"{Y(N(p["z"]))}\" r=\"7\" fill=\"#66d966\" fill-opacity=\".85\"/></a>");
    return s + "</svg><p>Orange boxes are houses, blue dots are places, green dots are people. Click any of them.</p>";
}
(string f, string n)[] skies = [("sunset", "Sunset"), ("night", "Clear night"), ("rain", "Rain"), ("storm", "Thunderstorm"), ("mist", "Morning mist"), ("snow", "Snow")];
Page("world/candlepeak.html", "Candlepeak", "The village where the game begins.", $"""
    <h1>Candlepeak</h1><p class="lead">The village around the last great candle, and the place where you begin. Nothing hunts you here.</p>
    <div class="wide">{Img("places/candlepeak-day.jpg", "Candlepeak by day")}</div>
    <h2 id="map">Map</h2>{VillageMap()}
    {H2("Houses", $"<p>All {houses.Count} are open. Each has a basement and three floors.</p>" + Grid(houses.Select(HouseCard), "240px", "16/9"))}
    <h2>Places</h2><div class="shots">{string.Concat(spots.Select(p => $"<div id=\"{p.file}\">{Fig($"places/{p.file}.jpg", "")}<h3>{p.name}</h3><p>{p.info}</p></div>"))}</div>
    <h2>The four sleeping doors</h2><p>Four coloured gates stand around the village. They are closed in this demo. {A("people/ysolde.html", "Ysolde of the Four Doors")} knows more, and asks you to {A("quests/four_doors.html", "stand before each of them")}.</p><div class="shots">{string.Concat(gates.Select(g => $"<div id=\"{g.file}\">{Fig($"places/{g.file}.jpg", g.name)}</div>"))}</div>
    <h2>Day, night and weather</h2><div class="shots">{string.Concat(skies.Select(s => Fig($"weather/{s.f}.jpg", s.n)))}</div>
    {H2("People", $"<p>{folk.Count} people live here. {A("people/index.html", "Meet all of them")}</p>" + Grid(folk.Where(p => S(p["house"]) == "").Select(p => FolkCard(p)), "150px"))}
    """, null, ("world/index.html", "World"));
Find("Candlepeak", "Village", "world/candlepeak.html", "places/candlepeak-day.jpg"); foreach (var p in spots) Find(p.name, "Place in Candlepeak", $"world/candlepeak.html#{p.file}", $"places/{p.file}.jpg"); foreach (var g in gates) Find(g.name, "Sleeping door", $"world/candlepeak.html#{g.file}", $"places/{g.file}.jpg");
(string file, string k, string name, string line, string from)[] wilds = [("cinderhold", "fort", "Cinderhold", "A fortress over a river of lava. A company came here forty years ago to kill the dragon. They are still here.", "The Gate of Embers"), ("jungle", "jungle", "The Drowned Green", "A hot, wet hunting ground. The clock decides who hunts whom: other beasts wake at night, and flowers begin to glow.", "The Gate of Tides"), ("wreck", "wreck", "The Iron Wreck", "A rusted submarine in the river of the jungle. Eight rooms, three flooded holds, and something below the keel.", "The Drowned Green")];
wilds = wilds.Where(w => File.Exists($"{W}/data/rooms-{w.k}.json")).ToArray();
foreach (var w in wilds)
{
    var wr = Arr(Load("rooms-" + w.k)).Where(z => S(z["title"]) != "").ToList(); var who = wr.SelectMany(z => Arr(z["packs"]).Select(p => S(p["id"]))).Distinct().ToList();
    Page($"world/{w.file}.html", w.name, w.line, $"""
        <h1>{E(w.name)}</h1><p class="lead">{E(w.line)}</p><p>The way in: {E(w.from)}.</p>
        <h2>Places</h2><div class="shots">{string.Concat(wr.Select(z => $"<div id=\"{Slug(S(z["title"]))}\">{Fig($"places/{w.k}-{Slug(S(z["title"]))}.jpg", S(z["title"]))}</div>"))}</div>
        {H2("Who hunts here", Grid(foes.Where(e => who.Contains(S(e["Id"]))).Select(e => Card($"monsters/{S(e["Id"])}.html", $"monsters/{S(e["Id"])}.jpg", S(e["Name"]), "")), "150px"))}
        """, null, ("world/index.html", "World"));
    Find(w.name, "Hunting ground", $"world/{w.file}.html", $"places/{w.k}-{Slug(S(wr[0]["title"]))}.jpg");
}
string WildCard((string file, string k, string name, string line, string from) w) => Card($"world/{w.file}.html", $"places/{w.k}-{Slug(S(Arr(Load("rooms-" + w.k)).First(z => S(z["title"]) != "")["title"]))}.jpg", w.name, w.line);
Page("world/index.html", "World", "The village, its houses and the halls below.", $"""
    <h1>World</h1><p class="lead">One village in the light, and five halls in the dark under it.</p>
    <h2>The village</h2><div class="grid" style="--w:min(560px,100%);--r:16/9">{Card("world/candlepeak.html", "places/candlepeak-day.jpg", "Candlepeak", "Where you begin: houses, market, people and four sleeping doors")}{Card("world/candlepeak.html#market", "places/market.jpg", "The market", "Merchants and lanterns")}</div>
    {H2("The halls below", "<p>Each boss you beat opens the way to the next depth. After the fifth they begin again, harder.</p>" + Grid(Enumerable.Range(0, realms.Count).Select(RealmCard), "300px", "16/9"))}
    {H2("Hunting grounds", Grid(wilds.Select(WildCard), "300px", "16/9"))}
    {H2("Houses", Grid(houses.Select(HouseCard), "240px", "16/9"))}
    {H2("Places in the village", Grid(spots.Select(p => Card($"world/candlepeak.html#{p.file}", $"places/{p.file}.jpg", p.name, p.info)).Concat(gates.Select(g => Card($"world/candlepeak.html#{g.file}", $"places/{g.file}.jpg", g.name, "Sleeping door"))), "240px", "16/9"))}
    """);

// ---------------------------------------------------------------- quests
string Target(JsonNode o) { string k = S(o["kind"]), t = S(o["target"]); if (byFolk.TryGetValue(t, out var p)) return A($"people/{t}.html", S(p["name"])); if (gates.FirstOrDefault(g => g.target == t) is { file: not null } g) return A($"world/candlepeak.html#{g.file}", g.name); if (t == "crypt_abbot") return A("monsters/boss-ashen_abbot.html", S(realms[0]["boss"])); if (Arr(realms[0]["rooms"]).Any(r => S(r) == t)) return A($"world/crypt.html#{Slug(t)}", t); if (t == "*") return A("monsters/index.html", "any monster"); return ""; }
string QuestPic(JsonNode q) { foreach (var o in Arr(q["objectives"])) { string t = S(o["target"]); if (gates.FirstOrDefault(g => g.target == t) is { file: not null } g) return $"places/{g.file}.jpg"; if (t == "crypt_abbot") return RoomPic(0, "The Drowned Crypt"); if (RoomPic(0, t) is { Length: > 0 } r) return r; if (t == "seal") return RoomPic(0, "The Burnt Library"); if (t == "village_chest") return "places/lookout.jpg"; if (S(o["kind"]) == "Kill") return "places/crypt-ossuary-hall.jpg"; if (S(o["kind"]) == "Talk") return $"people/{t}.jpg" is var pp && byFolk.TryGetValue(t, out var w) && below.Contains(w) ? RoomPic(0, "The Last Candle") : "places/market.jpg"; } return "places/candlepeak-day.jpg"; }
string QuestCard(JsonNode q) => Card($"quests/{S(q["id"])}.html", QuestPic(q), S(q["title"]), $"From {E(byFolk.TryGetValue(S(q["giver"]), out var g) ? S(g["name"]) : "the halls")}. {Num(N(q["gold"]))} gold");
foreach (var q in quests)
{
    string id = S(q["id"]), t = S(q["title"]); byFolk.TryGetValue(S(q["giver"]), out var giver); byFolk.TryGetValue(S(q["turnin"]), out var back); var need = quests.FirstOrDefault(x => S(x["id"]) == S(q["requires"])); var next = quests.Where(x => S(x["requires"]) == id).ToList();
    Page($"quests/{id}.html", t, S(q["intro"]), $"""
        <h1>{E(t)}</h1><div class="sheet"><div><p class="quote">“{E(S(q["intro"]))}”</p>
        <h2>What to do</h2><ol>{string.Concat(Arr(q["objectives"]).Select(o => $"<li>{E(S(o["text"]))}{(N(o["need"]) > 1 ? $" ({Num(N(o["need"]))})" : "")}{(Target(o) is { Length: > 0 } l ? $": {l}" : "")}</li>"))}{(back != null ? $"<li>Go back to {A($"people/{S(back["id"])}.html", S(back["name"]))}</li>" : "")}</ol>
        <figure>{Img(QuestPic(q), t)}</figure>
        {(S(q["outro"]) != "" ? H2("When it is done", $"<p class=\"quote\">“{E(S(q["outro"]))}”</p>") : "")}
        {(need != null ? $"<p>First finish {A($"quests/{S(need["id"])}.html", S(need["title"]))}.</p>" : "")}{(next.Count > 0 ? $"<p>Leads to {string.Join(", ", next.Select(n => A($"quests/{S(n["id"])}.html", S(n["title"]))))}.</p>" : "")}</div>
        <div class="box">{(giver != null ? $"<a href=\"~people/{S(giver["id"])}.html\">{Img($"people/{S(giver["id"])}-face.jpg", S(giver["name"]))}</a>" : Img("icons/quest.png", "", "big"))}{Dl(("Given by", giver != null ? A($"people/{S(giver["id"])}.html", S(giver["name"])) : ""), ("Gold", Num(N(q["gold"]))), ("Experience", Num(N(q["xp"]))))}</div></div>
        {PrevNext("quests", quests.Select(x => (S(x["id"]), S(x["title"]))).ToList(), id)}
        """, null, ("quests/index.html", "Quests"));
    Find(t, "Quest", $"quests/{id}.html", giver != null ? $"people/{S(giver["id"])}-face.jpg" : "icons/quest.png");
}
Page("quests/index.html", "Quests", "Every quest in the demo.", $"<h1>Quests</h1><p class=\"lead\">{quests.Count} quests. Look for the mark over someone's head, and talk to them.</p>{Grid(quests.Select(QuestCard), "270px", "16/9")}");

// ---------------------------------------------------------------- skills, drops, play, gallery, credits, home
string TreeIcon(JsonNode t) => S(t["ability"]) != "" ? S(t["ability"]) : S(t["stat"]) switch { "Armor" => "slot_chest", "MaxHealth" => "potion", "ResourceGen" => "emblem", "CritChance" => "slot_weapon", "DamageReduction" => "slot_helm", _ => "skills" };
string TreeText(JsonNode t) { string what = S(t["ability"]) != "" ? S(skills.FirstOrDefault(s => S(s["Id"]) == S(t["ability"]))?["Name"]) : ""; var l = new List<string>(); if (N(t["dmg"]) != 0) l.Add($"{what} hits {Pct(N(t["dmg"]))} harder"); if (N(t["cost"]) != 0) l.Add($"costs {Num(N(t["cost"]))} less Fury"); if (N(t["cd"]) != 0) l.Add($"{what} is ready {Pct(N(t["cd"]))} sooner"); double v = N(t["flat"]), p = N(t["pct"]); switch (S(t["stat"])) { case "Armor": l.Add($"+{Num(v)} armour"); break; case "MaxHealth": l.Add($"+{Pct(p)} health"); break; case "ResourceGen": l.Add($"+{Pct(v)} Fury gained"); break; case "CritChance": l.Add($"+{Pct(v)} critical chance"); break; case "DamageReduction": l.Add($"{Pct(v)} less damage taken"); break; } return Cap(string.Join(", ", l)); }
string AbilityText(string id) => id switch { "cleave" => "Your main strike. Hold the button for a chain of five. It builds Fury.", "sunder" => "A heavy blow that spends Fury, breaks balance and makes the target take more damage.", "leap" => "Jump to a spot and crash down. Stuns everything around you.", "shout" => "A shout that pushes monsters back and shields you for a moment.", _ => "" };
string Key(string id) => id switch { "cleave" => "Left click", "sunder" => "Right click", "leap" => "1", "shout" => "2", _ => "" };
var spells = items.Where(i => S(i["type"]) == "skill").ToList();
Page("skills.html", "Skills and spells", "Attacks, spells and the skill tree.", $"""
    <h1>Skills and spells</h1><p class="lead">Four attacks you always have, six spells you find, and eight skills you learn. Open them in the game with <kbd>K</kbd>.</p>
    {H2("Attacks", Grid(skills.Select(s => $"<div class=\"card item\" style=\"--c:#ffd173\" id=\"{S(s["Id"])}\">{Img($"icons/{S(s["Id"])}.png")}<div class=\"t\"><b>{E(S(s["Name"]))}</b><small><kbd>{Key(S(s["Id"]))}</kbd> {AbilityText(S(s["Id"]))}</small><small>{(N(s["Damage"]) > 0 ? $"Damage {Num(N(s["Damage"]))}. " : "")}{(N(s["Cost"]) > 0 ? $"Costs {Num(N(s["Cost"]))} Fury. " : "")}{(N(s["Generate"]) > 0 ? $"Gives {Num(N(s["Generate"]))} Fury. " : "")}{(N(s["Cooldown"]) > 0 ? $"Ready again after {Num(N(s["Cooldown"]))} s." : "")}</small></div></div>"), "300px").Replace("--w:300px", "--w:min(400px,100%)"))}
    {H2("Spells", Grid(spells.Select(s => ItemCard(s, E(Cap(S(s["desc"]).Split(": ", 2).Last())))), "300px").Replace("--w:300px", "--w:min(400px,100%)"))}
    {H2("Skill tree", "<p>You get a point each level. Skills further down need the one above them.</p>" + string.Concat(tree.GroupBy(t => N(t["tier"])).Select(g => $"<h3 style=\"margin:22px 0 10px\">Row {Num(g.Key + 1)}</h3>" + $"<div class=\"grid\" style=\"--w:min(300px,100%)\">{string.Concat(g.Select(t => $"<div class=\"card item\" style=\"--c:#c7944d\" id=\"{S(t["id"])}\">{Img($"icons/{TreeIcon(t)}.png")}<div class=\"t\"><b>{E(S(t["name"]))}</b><small>{E(TreeText(t))} for each rank. {(N(t["max"]) == 1 ? "One rank." : $"{Num(N(t["max"]))} ranks.")}{(tree.FirstOrDefault(x => S(x["id"]) == S(t["requires"])) is { } q ? $" Needs {E(S(q["name"]))}{(N(t["requiresRank"]) > 1 ? $" at rank {Num(N(t["requiresRank"]))}" : "")}." : "")}</small></div></div>"))}</div>")))}
    """);
foreach (var s in skills) Find(S(s["Name"]), "Attack", $"skills.html#{S(s["Id"])}", $"icons/{S(s["Id"])}.png"); foreach (var t in tree) Find(S(t["name"]), "Skill", $"skills.html#{S(t["id"])}", $"icons/{TreeIcon(t)}.png");

double[] wt = [50, 30, 14, 5, 1]; string Odds(double find) { var w = wt.Select((v, i) => i >= 2 ? v * (1 + find) : v / (1 + find * 0.5)).ToArray(); var sum = w.Sum(); return string.Concat(w.Select(v => $"<td>{(v / sum * 100 < 10 ? (v / sum * 100).ToString("0.0") : (v / sum * 100).ToString("0"))} %</td>")); }
Page("drops.html", "Drops", "What monsters leave behind, and how often.", $"""
    <h1>Drops</h1><p class="lead">Everything that can fall from a monster, with the real odds from the game.</p>
    <h2>How much falls</h2><div class="scroll"><table><tr><th>Who</th><th></th><th>Gear</th><th>Common items</th></tr>
    <tr><td>{Img("monsters/husk.jpg")}</td><td>A normal monster</td><td>16 in 100</td><td>24 in 100</td></tr><tr><td>{Img("monsters/grave_knight.jpg")}</td><td>An elite monster</td><td>1 or 2 pieces, always</td><td>1, always</td></tr><tr><td>{Img("monsters/boss-ashen_abbot.jpg")}</td><td>A boss</td><td>4 pieces</td><td>4</td></tr></table></div>
    <h2>How rare the gear is</h2><div class="scroll"><table><tr><th>From</th>{string.Concat(rarity.Select((r, i) => $"<th style=\"color:{rcol[i]}\">{r}</th>"))}</tr><tr><td>Normal monster, depth 1</td>{Odds(0)}</tr><tr><td>Normal monster, depth 5</td>{Odds(0.6)}</tr><tr><td>Elite monster</td>{Odds(2)}</tr><tr><td>Boss</td>{Odds(6)}</tr></table></div>
    <p>Gear can be up to three levels above you. In the deeper halls, 4 pieces in 10 come from that hall's own treasure.</p>
    {H2("Common items", "<p>A little more than half are materials or ore, the rest are supplies.</p>" + Grid(matDrops.Concat(useDrops).Select(x => ItemCard(byItem[x])), cls: "items"))}
    {string.Concat(realms.Where(r => items.Any(i => S(i["world"]) == RealmKey(r) && GearDrop(i))).Select(r => H2("Gear only in " + S(r["name"]), Grid(items.Where(i => S(i["world"]) == RealmKey(r) && GearDrop(i)).Select(x => ItemCard(x)), cls: "items"))))}
    {H2("Legendary gear", Grid(items.Where(i => GearDrop(i) && N(i["rarity"]) >= 4).Select(x => ItemCard(x)), cls: "items"))}
    {H2("Epic gear", Grid(items.Where(i => GearDrop(i) && N(i["rarity"]) == 3).Select(x => ItemCard(x)), cls: "items"))}
    <p>Common, uncommon and rare gear is on the {A("items/index.html", "items page")}.</p>
    """);

(string what, string kb, string pad)[] keys = [("Move", "W A S D or click", "Left stick"), ("Attack", "Left click, hold for a chain", "X, hold"), ("Heavy blow", "Right click", "Y"), ("Leap", "1", "B"), ("Iron Shout", "2", "D-pad down"), ("Spells", "Q, E, R", "LT, RT, RB"), ("Dodge", "Space", "A"), ("Parry, hold for shield", "Shift", "LB"), ("Flask", "F", "D-pad up"), ("Red and blue potion", "3 and 4", "D-pad left and right"), ("Talk or use", "E", "B"), ("Backpack", "I", "View"), ("Skills", "K", "Menu, Skills"), ("Map", "M", "Press right stick"), ("Scroll of Passage", "T", "Press left stick"), ("Pause and save", "Esc", "Menu"), ("Quick save and load", "F6 and F9", ""), ("Zoom", "Mouse wheel", "Pause, Settings")];
string CallCard(int i) { var c = callings[i]; string w = S(c["weapon"]), s = S(c["spell"]); return $"<div class=\"card\">{Img($"hero/{callHero[i]}.jpg", S(c["name"]))}<div class=\"t\"><b>{E(S(c["name"]))}</b><small>{callInfo[i]}</small><small>{A($"items/{w}.html", S(byItem[w]["name"]))} and {A($"items/{s}.html", S(byItem[s]["name"]))}</small></div></div>"; }
Page("play.html", "How to play", "Start, controls and first steps.", $"""
    <h1>How to play</h1><p class="lead">You need Windows 10 or 11 and a graphics card made for games. Unzip the whole folder and start <kbd>TheLastCandle.exe</kbd>.</p>
    {H2("Callings", "<p>Choose who you are when you begin. You can use every weapon and spell later.</p>" + Grid(Enumerable.Range(0, callings.Count).Select(CallCard), "200px", "3/4"))}
    <h2>First steps</h2><ol><li>Talk to {A("people/maren.html", "Elder Maren")} by the great candle.</li><li>Look around {A("world/candlepeak.html", "Candlepeak")}. The {A("world/index.html#houses", "houses")} are open, from the basement up.</li><li>Buy a few potions from {A("people/nim.html", "Nim the Alchemist")}.</li><li>Cross the bridge to the north and go down to {A("world/crypt.html", "The Drowned Halls")}.</li><li>Break two seals, then face {A("monsters/boss-ashen_abbot.html", S(realms[0]["boss"]))}.</li></ol>
    <h2>Controls</h2><div class="scroll"><table><tr><th>Do this</th><th>Keyboard and mouse</th><th>Xbox controller</th></tr>{string.Concat(keys.Select(k => $"<tr><td>{k.what}</td><td><kbd>{k.kb}</kbd></td><td>{(k.pad != "" ? $"<kbd>{k.pad}</kbd>" : "")}</td></tr>"))}</table></div>
    <h2 id="modes">Two ways to play</h2><p>The story takes you from the village down through the halls. A hard run skips the village and sends wave after wave, with a boss every fifth wave.</p>
    <h2>Good to know</h2><ul><li>Red shapes on the ground come only from bosses and show where the next blow lands. Normal monsters show it with their body: they lift the arm first.</li><li>The inventory (I) has tabs: gear, potions, scrolls, spells, parts, misc and farmin. The stash follows the same tab.</li><li>Is the picture slow or not sharp enough? Esc, Settings, Screen: three picture levels, a sharpness slider and one for motion blur.</li><li>A parry just before the blow throws the enemy off balance.</li><li>The size of every part of the screen can be changed in Settings.</li><li>The game saves when you pause. The four coloured doors in the village are closed in this demo.</li></ul>
    """);
Find("How to play", "Controls and first steps", "play.html", "icons/emblem.png"); foreach (var (c, i) in callings.Select((c, i) => (c, i))) Find(S(c["name"]), "Calling", "play.html#callings", $"hero/{callHero[i]}.jpg");

(string pack, string name, string by, string link)[] packs = [("forge", "Made for this game", "us, in Blender: tools/blender/objects.py", "https://www.blender.org"), ("quaternius-fantasy-props", "Props and furniture", "Quaternius, CC0", "https://quaternius.com"), ("quaternius-medieval-village-megakit", "Houses", "Quaternius, CC0", "https://quaternius.com"), ("quaternius-stylized-nature", "Trees, plants and rocks", "Quaternius, CC0", "https://quaternius.com"), ("quaternius-universal-base-characters", "Hair and heads", "Quaternius, CC0", "https://quaternius.com")];
string PropGrid(IEnumerable<JsonNode> l) => Grid(l.OrderBy(p => S(p["name"])).Select(p => $"<a class=\"card\" id=\"{S(p["file"])}\" href=\"~img/assets/{S(p["file"])}.jpg\">{Img($"assets/{S(p["file"])}.jpg", S(p["name"]))}<div class=\"t\"><small>{E(S(p["name"]))}</small></div></a>"), "150px");
var rest = props.Where(p => !packs.Any(k => S(p["pack"]) == k.pack)).ToList(); var allPics = Directory.GetFiles($"{W}/img/places", "*.jpg").Select(f => Path.GetFileNameWithoutExtension(f)!).ToList();
Page("gallery.html", "Gallery", "Every asset and place in one page.", $"""
    <h1>Gallery</h1><p class="lead">Everything the world is built from: {props.Count} props, {people.Count} people, {foes.Count + bosses.Count} monsters, {items.Count} items and {allPics.Count + skies.Length} places.</p>
    <p>{A("#places", "Places")}, {A("#hero", "hero")}, {string.Join(", ", packs.Select(k => A("#" + Slug(k.name), k.name.ToLower())))}, {A("#dungeon-pieces", "dungeon pieces")}, {A("#screen-icons", "icons")}</p>
    {H2("Places", Grid(allPics.Order().Select(f => $"<a class=\"card\" href=\"~img/places/{f}.jpg\">{Img($"places/{f}.jpg")}<div class=\"t\"><small>{E(Cap(Regex.Replace(f, "-floor(-?\\d)", m => m.Groups[1].Value switch { "-1" => ", basement", "0" => ", ground floor", "1" => ", first floor", _ => ", second floor" }).Replace('-', ' ')))}</small></div></a>").Concat(skies.Select(s => $"<a class=\"card\" href=\"~img/weather/{s.f}.jpg\">{Img($"weather/{s.f}.jpg")}<div class=\"t\"><small>{s.n}</small></div></a>")), "210px", "16/9"))}
    {H2("Hero", Grid(callHero.Select((h, i) => $"<a class=\"card\" href=\"~play.html#callings\">{Img($"hero/{h}.jpg")}<div class=\"t\"><b>{E(S(callings[i]["name"]))}</b></div></a>"), "170px", "3/4"))}
    {string.Concat(packs.Select(k => H2(k.name, $"<p>By <a href=\"{k.link}\">{k.by}</a>.</p>" + PropGrid(props.Where(p => S(p["pack"]) == k.pack)))))}
    {H2("Dungeon pieces", PropGrid(rest))}
    {H2("Screen icons", Grid(Directory.GetFiles($"{W}/img/icons", "*.png").Select(f => Path.GetFileNameWithoutExtension(f)!).Order().Select(f => $"<div class=\"card\" style=\"--r:1\">{Img($"icons/{f}.png")}<div class=\"t\"><small>{E(Cap(f.Replace("slot_", "").Replace('_', ' ')))}</small></div></div>"), "110px"))}
    <p>See also {A("items/index.html", "all items")}, {A("monsters/index.html", "all monsters")} and {A("people/index.html", "all people")}.</p>
    """.Replace("href=\"~#", "href=\"#"));
foreach (var p in props) Find(S(p["name"]), "Asset", $"gallery.html#{S(p["file"])}", $"assets/{S(p["file"])}.jpg");

string Md(string s) => Regex.Replace(Regex.Replace(E(s), @"\[([^\]]+)\]\((https?://[^)]+)\)", "<a href=\"$2\">$1</a>"), "`([^`]+)`|\\*\\*([^*]+)\\*\\*", "$1$2"); var cred = File.ReadAllLines($"{W}/../release/CREDITS.md"); var table = new StringBuilder(); bool open = false;
foreach (var l in cred.Skip(3)) { if (l.StartsWith('|')) { if (Regex.IsMatch(l, "^\\|[-| ]+\\|$")) continue; var cells = l.Trim('|').Split('|'); if (!open) table.Append("<div class=\"scroll\"><table>"); table.Append("<tr>" + string.Concat(cells.Select(c => open ? $"<td>{Md(c.Trim())}</td>" : $"<th>{Md(c.Trim())}</th>")) + "</tr>"); open = true; } else { if (open) table.Append("</table></div><br>"); open = false; if (l.Trim() != "") table.Append($"<p>{Md(l)}</p>"); } }
if (open) table.Append("</table></div>");
string Shot(string p, string text) => Has(p) ? $"<div class=\"shots\">{Fig(p, text)}</div>" : "";
Page("heroes.html", "Your hero", "Classes, outfits and how to begin.", $"""
    <h1>Your hero</h1><p class="lead">A new game begins with a class, a body, an outfit, hair and a name. The clothes you choose stay; armour that you find changes your numbers and your sign.</p>
    {H2("Five classes", Grid(callings.Select((c, i) => $"<div class=\"card\">{Img($"hero/{callHero[i]}.jpg", S(c["name"]))}<div class=\"t\"><b>{E(S(c["name"]))}</b><small>{E(callInfo[i])}</small><small>{A($"items/set-start_{S(c["name"]).ToLowerInvariant()}.html", "Starting set")}</small></div></div>"), "200px", "3/4"))}
    {H2("Ten outfits", Grid(Arr(game["outfits"]).SelectMany((o, i) => new[] { 0, 1 }.Select(w => $"<div class=\"card\">{Img($"looks/{i}-{w}.png", S(o["name"]))}<div class=\"t\"><b>{E(S(o["name"]))}</b><small>{E(S(o["text"]))}</small></div></div>")), "180px", "3/4"))}
    """);
Page("more.html", "Things to do", "Colosseum, arena, auction house, a home of your own, playing online.", $"""
    <h1>Things to do</h1><p class="lead">When the halls can wait for an hour.</p>
    {H2("Play online", "<p>Make an account on the website, choose \"Play online\" in the first menu and log in. Your heroes live on the server, you meet other players in the same places, and the website shows what your hero wears. Monsters, quests and treasure stay your own.</p>")}
    {H2("The Colosseum", "<p>In the middle of the square a stair goes down into a cave. A dark bubble hangs there. Walk in, and you stand in an arena in the desert at night, with the whole of Rome on the seats: senators in white, soldiers, families, the poor at the top, and Caesar with his guards. Strike the gong for each of the 20 waves. The well heals you and fills your flask. After every fifth wave there is a chest with a part of an epic, legendary or golden set.</p>" + Shot("places/colosseum.jpg", "The arena before the first wave") + Shot("places/colosseum-low.jpg", "On the sand"))}
    {H2("The arena behind the train", "<p>Talk to Ovid at the station. He sends you to a platform as big as a house floor, with another weather, another world and other monsters every time. After each wave Tolla comes to buy, sell and mend.</p>")}
    {H2("The auction house", "<p>Lysander on the square sells for others and for you: starting bid, buyout, time, deposit and five in the hundred for the house. Prices follow what people really pay: sell too much of one thing and it gets cheap.</p>" + Shot("places/auction.jpg", "Lysander the auctioneer"))}
    {H2("A home of your own", "<p>Hald the innkeeper has the keys. Rent an empty floor, choose floor, walls and light, and put more than fifty kinds of things where you like. The rent is paid by the month.</p>")}
    {H2("The river and the royal submarine", "<p>In The Drowned Green the river is long now. On it floats a boat of one person: The Mayur, gold, peacocks and lotus flowers. Its owner is Maharaja Vyaghraj. He has something to tell, but not yet.</p>" + Shot("places/royal-sub.jpg", "The Mayur"))}
    {H2("What a fight leaves behind", "<p>A heavy blow breaks the ground, and it stays broken. From level 50 a circle of light wakes under your great blows: five steps, by how great the blow is. In the town nothing breaks: it is a protected zone and nobody can fight there.</p>")}
    """);
Page("credits.html", "Credits", "Who made what, and under which licence.", $"<h1>Credits</h1><p class=\"lead\">Item icons by Ravenmore and spell icons by J. W. Bjerk (eleazzaar), CC-BY 3.0. Screen icons by Lorc, Delapouite and Felbrigg from game-icons.net, CC-BY 3.0.</p>{table}");

string Door(string link, string img, string name, string small) => Card(link, img, name, small);
Page("index.html", "The Last Candle: the wiki", "The Last Candle: places, people, monsters, items and drops, all with pictures.", $"""
    <h2>Look around</h2><div class="grid" style="--w:260px;--r:16/9">
    {Door("world/index.html", "places/market.jpg", "World", "Candlepeak, its houses, and five halls below")}{Door("people/index.html", "places/the-warm-kettle-floor0.jpg", "People", $"{people.Count} villagers, merchants and wanderers")}{Door("monsters/index.html", "places/crypt-the-drowned-crypt.jpg", "Monsters", $"{foes.Count} monsters and {bosses.Count} bosses")}{Door("quests/index.html", "places/gate-frost.jpg", "Quests", $"{quests.Count} quests, step by step")}</div>
    {H2("Bosses", Grid(Enumerable.Range(0, 10).Select(BossCard), "190px", "7/8"))}
    {H2("Monsters", Grid(foes.Where(f => found.ContainsKey(S(f["Id"]))).OrderBy(f => S(f["Id"]).Sum(c => c * 31) % 89).Take(20).Select(f => FoeCard(f)), "150px", "7/8") + $"<p><br>{A("monsters/index.html", "See every monster")}</p>")}
    {H2("Legendary treasure", Grid(items.Where(i => N(i["rarity"]) == 4 && GearDrop(i)).Take(9).Select(x => ItemCard(x)), cls: "items") + $"<p><br>{A("items/index.html", $"See all {items.Count} items")}, or read {A("drops.html", "how drops work")}.</p>")}
    {H2("The people of Candlepeak", Grid(folk.Take(12).Select(p => FolkCard(p)), "155px") + $"<p><br>{A("people/index.html", "Meet everyone")}</p>")}
    {H2("Choose who you are", Grid(Enumerable.Range(0, callings.Count).Select(CallCard), "200px", "3/4"))}
    {H2("Every hour looks different", $"<div class=\"shots\">{string.Concat(skies.Take(4).Select(s => Fig($"weather/{s.f}.jpg", s.n)))}</div>")}
    """, $"<div class=\"hero\">{Img("weather/night.jpg", "Candlepeak at night").Replace(" loading=\"lazy\"", "")}<div class=\"wrap\"><h1>The Last Candle</h1><p>One village still has light. Under it, five halls do not.</p></div></div>");

// ---------------------------------------------------------------- search index, fonts, check
string Js(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
File.WriteAllText($"{W}/search.js", "window.WIKI=[\n" + string.Join(",\n", search.Select(x => $"[{Js(x.name)},{Js(x.kind)},{Js(x.link)},{Js(x.img)}]")) + "\n];\n", new UTF8Encoding(false));
Directory.CreateDirectory($"{W}/fonts"); foreach (var f in new[] { "PirataOne-Regular.ttf", "Cinzel.ttf" }) if (!File.Exists($"{W}/fonts/{f}")) File.Copy($"{W}/../src/game/Assets/Game/Resources/UI/Fonts/{f}", $"{W}/fonts/{f}");
var bad = new List<string>(); int links = 0; var ids = pages.ToDictionary(p => p, p => Regex.Matches(File.ReadAllText($"{W}/{p}"), " id=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToHashSet()); var used = new HashSet<string>();
foreach (var p in pages) foreach (Match m in Regex.Matches(File.ReadAllText($"{W}/{p}"), "(?:href|src)=\"([^\"]+)\"")) { var l = WebUtility.HtmlDecode(m.Groups[1].Value); if (l.StartsWith("http")) continue; links++; var parts = l.Split('#'); var full = parts[0] == "" ? p : Path.GetRelativePath(W, Path.GetFullPath(Path.Combine(W, Path.GetDirectoryName(p)!, parts[0]))).Replace('\\', '/'); if (!File.Exists($"{W}/{full}")) bad.Add($"{p} -> {l}"); else if (parts.Length > 1 && ids.TryGetValue(full, out var set) && !set.Contains(parts[1])) bad.Add($"{p} -> {l} (no such part)"); if (full.StartsWith("img/")) used.Add(full); }
foreach (var x in search) { var parts = x.link.Split('#'); if (!File.Exists($"{W}/{parts[0]}") || !File.Exists($"{W}/{x.img}") || (parts.Length > 1 && !ids[parts[0]].Contains(parts[1]))) bad.Add($"search -> {x.link}"); }
var idle = Directory.GetFiles($"{W}/img", "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(W, f).Replace('\\', '/')).Where(f => !used.Contains(f)).ToList();
Console.WriteLine($"{pages.Count} pages, {links} links, {used.Count} pictures used, {search.Count} search words, {bad.Count} broken, {idle.Count} pictures not shown"); foreach (var b in bad.Distinct().Take(25)) Console.WriteLine("BROKEN " + b); foreach (var i in idle.Take(10)) Console.WriteLine("not shown " + i);
return bad.Count > 0 ? 1 : 0;
