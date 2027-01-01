using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>One auction. Money is counted for the whole pile, never for one piece.</summary>
    public sealed class Lot
    {
        public int Id, Start, Bid, Buyout, Bids, Deposit; public string Seller = "", Bidder = ""; public ItemStack Item; public float Ends, Limit; public bool Mine => Seller == Market.You; public bool Leading => Bidder == Market.You; public bool Watched;
        /// <summary>The least that counts as the next bid: the start price, or five of a hundred more than the last bid.</summary>
        public int Next => Bid <= 0 ? Start : Bid + Math.Max(1, (int)Math.Ceiling(Bid * 0.05f));
    }
    /// <summary>What waits at the counter: a thing, money, or both.</summary>
    public sealed class Parcel { public string Text = ""; public ItemStack Item; public int Ashes; }
    /// <summary>Something that happened in the realm and moves the price of one kind of goods for a while.</summary>
    public sealed class Tale { public string Text = "", Kind = ""; public float Factor = 1f; }

    /// <summary>
    /// The auction house of Candlepeak and the prices of the realm. Twenty named people sell and bid; each has a limit in their head for every lot and never goes over it.
    /// The price of a thing moves by what really happens: bought = dearer, too much of it on the board or left unsold = cheaper, and it slowly goes back to what the season asks for.
    /// No Unity in here, so it can be tested alone. docs/AUCTION.md explains it with the sources.
    /// </summary>
    public sealed class Market
    {
        public const string You = "You"; public const float Cut = 0.05f, Low = 0.72f, High = 1.7f, Late = 20f; public const int Full = 72, MaxMine = 12; public static readonly (string name, int seconds, float deposit)[] Terms = { ("Short", 240, 0.02f), ("Medium", 720, 0.04f), ("Long", 1800, 0.08f) };
        public static readonly string[] People = { "Old Berrit", "Kasimir", "Ingvild", "Mother Ode", "Tarek", "The Grey Widow", "Lorenz", "Pell", "Sunniva", "Broken Hask", "Yusra", "Dom Vesper", "Fenna", "Little Oskar", "Marguerite", "Captain Roe", "Sister Ilse", "Bodil", "Quiet Emre", "Nameless Bidder" };
        /// <summary>What each of them collects: for that kind they pay a little more.</summary>
        static readonly string[] Loves = { "ore", "weapon", "crop", "potion", "jewel", "armour", "skill", "material", "crop", "weapon", "jewel", "skill", "potion", "trophy", "armour", "weapon", "scroll", "ore", "material", "jewel" };
        public static readonly string[] Kinds = { "weapon", "armour", "jewel", "skill", "potion", "scroll", "material", "ore", "crop", "trophy" };
        public static string KindOf(ItemDef d) => d.type switch { "weapon" => "weapon", "ring" or "amulet" => "jewel", "head" or "chest" or "hands" or "legs" or "shield" => "armour", "seed" or "crop" => "crop", _ => d.type };
        static readonly Tale[] Tales =
        {
            new Tale { Text = "The night line brought forty crates of iron and silver. Ore is cheap.", Kind = "ore", Factor = 0.78f }, new Tale { Text = "A tunnel fell in below the Pit. Nobody brings ore.", Kind = "ore", Factor = 1.4f },
            new Tale { Text = "The guard buys blades for thirty recruits.", Kind = "weapon", Factor = 1.3f }, new Tale { Text = "An old armoury was emptied. Blades everywhere.", Kind = "weapon", Factor = 0.8f },
            new Tale { Text = "Fever in the lower houses. Everybody wants flasks.", Kind = "potion", Factor = 1.45f }, new Tale { Text = "Three weddings this week. Rings and chains are wanted.", Kind = "jewel", Factor = 1.35f },
            new Tale { Text = "The caravan left a cart of cheap coats behind.", Kind = "armour", Factor = 0.8f }, new Tale { Text = "The dragon flew low over the north wall. Armour sells.", Kind = "armour", Factor = 1.3f },
            new Tale { Text = "Mice in the granary. Food is dear.", Kind = "crop", Factor = 1.45f }, new Tale { Text = "A scholar from the coast buys every spell book.", Kind = "skill", Factor = 1.35f },
            new Tale { Text = "The bone carvers have work for a month.", Kind = "material", Factor = 1.3f }, new Tale { Text = "Hunters came home with full carts.", Kind = "material", Factor = 0.8f },
            new Tale { Text = "A lord wants his whole wall full of trophies.", Kind = "trophy", Factor = 1.45f }, new Tale { Text = "The monks sell last year's scrolls.", Kind = "scroll", Factor = 0.8f }
        };

        public readonly List<Lot> Lots = new List<Lot>(); public readonly List<Parcel> Mail = new List<Parcel>(); readonly Dictionary<string, float> _price = new Dictionary<string, float>(); public readonly Dictionary<string, List<float>> Past = new Dictionary<string, List<float>>(); public readonly List<string> News = new List<string>();
        public float Clock; public Tale Now { get; private set; } int _id = 1; float _tale, _mark, _step; Rng _rng = new Rng(77123); public int Season, Sold, Won; public float Earned;
        public Func<int> Level = () => 1; public Func<int, bool> Pay = _ => false; public Action<string> Say = _ => { };
        public Market() { foreach (var k in Kinds) Past[k] = new List<float>(); }
        public void Reset(uint seed = 77123) { Lots.Clear(); Mail.Clear(); _price.Clear(); News.Clear(); foreach (var k in Kinds) Past[k].Clear(); Clock = 0; Now = null; _id = 1; _tale = 90f; _mark = 0f; _step = 0f; _rng = new Rng(seed); Sold = Won = 0; Earned = 0; }

        // ------------------------------------------------------------------ prices
        /// <summary>What the time of the year asks for: warm things and food in winter, blades in summer, seeds and crops are cheap after the harvest.</summary>
        public static float Year(string kind, int part) => kind switch { "armour" => part is 8 or 9 or 0 ? 1.15f : part is 3 or 4 ? 0.9f : 1f, "crop" => part is 5 or 6 ? 0.8f : part is 9 or 0 ? 1.3f : 1f, "potion" => part is 7 or 8 or 9 ? 1.15f : 1f, "jewel" => part is 2 or 6 ? 1.2f : 1f, "weapon" => part is 3 or 4 ? 1.12f : 1f, "scroll" => part is 9 ? 1.12f : 1f, _ => 1f };
        public float Want(string kind) => Year(kind, Season) * (Now != null && Now.Kind == kind ? Now.Factor : 1f);
        /// <summary>How the thing stands against its old price: 1 = as always.</summary>
        public float Index(ItemDef d) => Clamp(Want(KindOf(d)) * (_price.TryGetValue(d.id, out var v) ? v : 1f));
        public float Index(string kind) { float sum = 0; int n = 0; foreach (var kv in _price) if (ItemDb.Get(kv.Key) is { } d && KindOf(d) == kind) { sum += kv.Value; n++; } return Clamp(Want(kind) * (n == 0 ? 1f : (sum + 6f) / (n + 6f))); }
        static float Clamp(float v) => Math.Max(Low, Math.Min(High, v));
        void Move(ItemDef d, float k) { float v = (_price.TryGetValue(d.id, out var was) ? was : 1f) * k; _price[d.id] = Math.Max(0.5f, Math.Min(2f, v)); }
        static float Plain(ItemStack s) => s.Def.value + (s.Def.Gear ? s.Mods.Count * 14 * (1 + s.Def.rarity) + s.EnchLvl * 45 + s.Rank * 30 + s.Tier * 110 : 0);
        /// <summary>The fair price of the pile today.</summary>
        public int Fair(ItemStack s) => Math.Max(1, (int)Math.Round(Plain(s) * s.Count * Index(s.Def)));
        public static bool Tradable(ItemStack s) => s != null && !s.Lock && !s.Def.Quest && !s.Def.grow && s.Def.value > 0;

        // ------------------------------------------------------------------ the hero
        public IEnumerable<Lot> Mine => Lots.Where(l => l.Mine); public int Waiting => Mail.Count;
        public static int DepositFor(ItemStack s, int n, int term) => Math.Max(1, (int)(s.Def.value * n * Terms[term].deposit));
        /// <summary>Puts a pile on the board. The pile must be out of the backpack already.</summary>
        public Lot Post(ItemStack s, int start, int buyout, int term)
        {
            if (!Tradable(s) || start < 1 || Mine.Count() >= MaxMine || buyout > 0 && buyout < start) return null; int dep = DepositFor(s, s.Count, term); if (!Pay(dep)) { Say("Not enough ashes for the deposit."); return null; }
            var l = Put(s, You, start, buyout, Terms[term].seconds); l.Deposit = dep; Move(s.Def, 1f - Math.Min(0.12f, 0.015f + 0.004f * s.Count)); return l;
        }
        Lot Put(ItemStack s, string who, int start, int buyout, float left) { s.Marked = false; var l = new Lot { Id = _id++, Item = s, Seller = who, Start = Math.Max(1, start), Buyout = buyout, Ends = Clock + left }; int fair = Fair(s); l.Limit = fair * _rng.Range(0.78f, 1.16f); Lots.Add(l); return l; }
        /// <summary>The money goes to the counter at once; whoever is outbid gets it back.</summary>
        public bool Offer(Lot l, int ashes)
        {
            if (l == null || !Lots.Contains(l) || l.Mine) return false; if (l.Buyout > 0 && ashes >= l.Buyout) return Buy(l); if (ashes < l.Next) return false; int pay = l.Leading ? ashes - l.Bid : ashes; if (!Pay(pay)) { Say("Not enough ashes."); return false; }
            l.Bid = ashes; l.Bidder = You; l.Bids++; l.Watched = true; Last(l); return true;
        }
        public bool Buy(Lot l) { if (l == null || !Lots.Contains(l) || l.Mine || l.Buyout <= 0) return false; int pay = l.Buyout - (l.Leading ? l.Bid : 0); if (!Pay(pay)) { Say("Not enough ashes."); return false; } l.Bid = l.Buyout; l.Bidder = You; Close(l, true); return true; }
        /// <summary>Takes an own lot from the board. With a bid on it this costs the cut; the deposit is lost.</summary>
        public bool Cancel(Lot l) { if (l == null || !l.Mine || !Lots.Contains(l)) return false; if (l.Bid > 0 && !Pay(Math.Max(1, (int)(l.Bid * Cut)))) return false; Lots.Remove(l); Mail.Add(new Parcel { Text = "Taken back from the board", Item = l.Item }); return true; }
        /// <summary>Gives the money of an outbid hero back, with the news.</summary>
        void Outbid(Lot l, string by) { if (!l.Leading) return; Mail.Add(new Parcel { Text = $"{by} bid more for {l.Item.Name}", Ashes = l.Bid }); Say($"{by} outbid you: {l.Item.Name}"); }
        void Last(Lot l) { if (l.Ends - Clock < Late) l.Ends = Clock + Late; }

        // ------------------------------------------------------------------ time
        /// <summary>Goes on in steps of one second; a long time away in steps of five.</summary>
        public void Tick(float dt) { _step += Math.Min(dt, 7200f); float s = _step > 60f ? 5f : 1f; while (_step >= s) { _step -= s; Second(s); } }
        void Second(float dt)
        {
            Clock += dt; if (Lots.Count == 0) for (int i = 0; i < 56; i++) Stock(_rng.Range(0.1f, 1f)); if (Lots.Count(l => !l.Mine) < Full && _rng.Chance(0.2f * dt)) Stock(1f);
            if (Clock >= _tale) { _tale = Clock + _rng.Range(360f, 620f); Now = Tales[_rng.Range(0, Tales.Length)]; Tell(Now.Text); } if (Clock >= _mark) { _mark = Clock + 45f; foreach (var k in Kinds) { var p = Past[k]; p.Add(Index(k)); if (p.Count > 32) p.RemoveAt(0); } }
            foreach (var k in _price.Keys.ToList()) { float v = _price[k]; v += (1f - v) * dt / 900f; if (Math.Abs(v - 1f) < 0.005f) _price.Remove(k); else _price[k] = v; }
            for (int i = Lots.Count - 1; i >= 0; i--) { var l = Lots[i]; if (Clock >= l.Ends) { Close(l, l.Bid > 0); continue; } People2(l, dt); }
        }
        void Tell(string s) { News.Insert(0, s); if (News.Count > 5) News.RemoveAt(5); }

        /// <summary>The others look at this lot: somebody takes a good buyout, or bids up to the limit in their head. Most bids come late, as in every auction house.</summary>
        void People2(Lot l, float dt)
        {
            int fair = Fair(l.Item); float left = l.Ends - Clock; if (l.Buyout > 0) { float cheap = l.Buyout / (float)fair, p = 0.0022f * (float)Math.Exp(5.5f * (1f - cheap)); if (cheap < 1.35f && _rng.Chance(Math.Min(0.25f, p * dt))) { string who = Someone(l); Outbid(l, who); l.Bid = l.Buyout; l.Bidder = who; Close(l, true); return; } }
            float want = 0.004f + (left < 90f ? 0.02f : 0f) + (left < 25f ? 0.07f : 0f) + (l.Leading ? 0.012f : 0f); if (!_rng.Chance(Math.Min(0.5f, want * dt))) return; string b = Someone(l); float limit = l.Limit * (Loves[Array.IndexOf(People, b)] == KindOf(l.Item.Def) ? 1.12f : 1f); int next = l.Next; if (next > limit || l.Buyout > 0 && next >= l.Buyout) return;
            int more = Math.Min((int)limit, next + (int)(next * _rng.Range(0f, 0.12f))); Outbid(l, b); if (l.Mine && l.Bid <= 0) Say($"{b} bids {more} ashes for your {l.Item.Name}"); l.Bid = Math.Max(next, l.Buyout > 0 ? Math.Min(more, l.Buyout - 1) : more); l.Bidder = b; l.Bids++; Last(l);
        }
        string Someone(Lot l) { for (int i = 0; i < 8; i++) { var p = People[_rng.Range(0, People.Length)]; if (p != l.Seller && p != l.Bidder) return p; } return l.Seller == People[0] || l.Bidder == People[0] ? l.Seller == People[1] || l.Bidder == People[1] ? People[2] : People[1] : People[0]; }

        void Close(Lot l, bool sold)
        {
            Lots.Remove(l); if (!sold) { Move(l.Item.Def, 0.965f); if (l.Mine) { Mail.Add(new Parcel { Text = "Nobody bought it", Item = l.Item }); Say($"Not sold: {l.Item.Name}"); } return; } Move(l.Item.Def, l.Bid > Fair(l.Item) ? 1.05f : 1.025f);
            if (l.Mine) { int cut = Math.Max(1, (int)(l.Bid * Cut)), got = l.Bid - cut + l.Deposit; Sold++; Earned += got; Mail.Add(new Parcel { Text = $"{l.Bidder} bought {l.Item.Name}" + (l.Item.Count > 1 ? $" x{l.Item.Count}" : ""), Ashes = got }); Say($"Sold for {l.Bid} ashes: {l.Item.Name}"); }
            else if (l.Leading) { Won++; Mail.Add(new Parcel { Text = $"Bought from {l.Seller} for {l.Bid} ashes", Item = l.Item }); Say($"Yours: {l.Item.Name}"); }
        }

        static readonly string[] Common = { "ore_iron", "ore_silver", "ore_ember", "ore_void", "bone_shard", "ember_stone", "holy_relic", "imp_skull", "wight_dust", "hound_fang", "potion_red", "potion_blue", "potion_green", "potion_great" };
        /// <summary>One of the people brings something. "young" = how much of its time is still left.</summary>
        void Stock(float young)
        {
            var it = Bring(); if (it == null || !Tradable(it)) return; int fair = Fair(it); float mood = _rng.Range(0.82f, 1.32f); if (_rng.Chance(0.07f)) mood = _rng.Range(0.62f, 0.78f);   // now and then somebody needs money today
            int buy = _rng.Chance(0.82f) ? Math.Max(Floor(it), (int)(fair * mood)) : 0, start = Math.Max(1, Math.Max((int)(Floor(it) * 0.9f), (int)(fair * _rng.Range(0.5f, 0.8f)))); if (buy > 0 && start >= buy) start = Math.Max(1, buy * 4 / 5); Put(it, People[_rng.Range(0, People.Length)], start, buy, Terms[_rng.Range(0, 3)].seconds * young * _rng.Range(0.7f, 1f));
        }
        /// <summary>Never under what the best trader of the town pays, otherwise money would grow on trees.</summary>
        static int Floor(ItemStack s) => Math.Max(1, (int)Math.Ceiling(s.Def.value * s.Count * 0.72f + (s.Mods.Count * 6 + s.EnchLvl * 20 + s.Rank * 12 + s.Tier * 40)));
        ItemStack Bring()
        {
            int lv = Math.Max(1, Level()); float x = _rng.Next01(); if (x < 0.55f) { var g = LootTable.Gear(_rng, lv, 1.6f); if (g != null && g.Def.rarity >= 3 && _rng.Chance(0.25f)) g.Tier = _rng.Range(1, 3); return g; }
            if (x < 0.8f) { var d = ItemDb.Get(Common[_rng.Range(0, Common.Length)]); return d == null ? null : new ItemStack(d, d.stack > 1 ? _rng.Range(2, Math.Min(12, d.stack) + 1) : 1); }
            string[] t = x < 0.88f ? new[] { "crop", "seed" } : x < 0.94f ? new[] { "trophy", "scroll" } : new[] { "material", "skill" }; var pool = ItemDb.Items.Values.Where(d => t.Contains(d.type) && d.value > 0 && d.world != "train" && !d.Quest).ToList(); if (pool.Count == 0) return null; var q = pool[_rng.Range(0, pool.Count)]; return new ItemStack(q, q.stack > 1 && q.type != "skill" ? _rng.Range(1, Math.Min(10, q.stack) + 1) : 1);
        }

        // ------------------------------------------------------------------ save
        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture); static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f; static int I(string s) => int.TryParse(s, out var v) ? v : 0;
        /// <summary>"when" = seconds of the wall clock, so that the house goes on while the game is closed.</summary>
        public IEnumerable<string> Lines(long when)
        {
            yield return $"ah|0|{N(Clock)}|{_id}|{when}|{N(_tale)}|{Array.IndexOf(Tales, Now)}|{Sold}|{Won}|{N(Earned)}"; foreach (var l in Lots) yield return $"ah|l|{l.Id}|{l.Seller}|{l.Bidder}|{l.Start}|{l.Bid}|{l.Buyout}|{l.Bids}|{l.Deposit}|{N(l.Ends)}|{N(l.Limit)}|{(l.Watched ? 1 : 0)}|{l.Item.Key}";
            foreach (var m in Mail) yield return $"ah|m|{m.Ashes}|{m.Text.Replace('|', ' ')}|{m.Item?.Key ?? ""}"; if (_price.Count > 0) yield return "ah|p|" + string.Join("|", _price.Select(k => k.Key + "=" + N(k.Value))); foreach (var kv in Past) if (kv.Value.Count > 0) yield return $"ah|h|{kv.Key}|" + string.Join("|", kv.Value.Select(N));
        }
        public void Load(IEnumerable<string> lines, long when)
        {
            Reset((uint)(when & 0x7fffffff) | 1u); long was = when;
            foreach (var line in lines)
            {
                if (!line.StartsWith("ah|")) continue; var p = line.Split('|');
                if (p[1] == "0" && p.Length >= 10) { Clock = F(p[2]); _id = I(p[3]); long.TryParse(p[4], out was); _tale = F(p[5]); int t = I(p[6]); Now = t >= 0 && t < Tales.Length ? Tales[t] : null; if (Now != null) Tell(Now.Text); Sold = I(p[7]); Won = I(p[8]); Earned = F(p[9]); _mark = Clock; }
                else if (p[1] == "l" && p.Length >= 14) { var s = ItemStack.Parse(p[13]); if (s != null) Lots.Add(new Lot { Id = I(p[2]), Seller = p[3], Bidder = p[4], Start = I(p[5]), Bid = I(p[6]), Buyout = I(p[7]), Bids = I(p[8]), Deposit = I(p[9]), Ends = F(p[10]), Limit = F(p[11]), Watched = p[12] == "1", Item = s }); }
                else if (p[1] == "m" && p.Length >= 5) { var s = p[4] == "" ? null : ItemStack.Parse(p[4]); if (s != null || I(p[2]) > 0) Mail.Add(new Parcel { Ashes = I(p[2]), Text = p[3], Item = s }); }
                else if (p[1] == "p") for (int i = 2; i < p.Length; i++) { var k = p[i].Split('='); if (k.Length == 2 && ItemDb.Get(k[0]) != null) _price[k[0]] = F(k[1]); }
                else if (p[1] == "h" && Past.TryGetValue(p[2], out var h)) for (int i = 3; i < p.Length; i++) h.Add(F(p[i]));
            }
            if (Lots.Count > 0 && when > was) Tick(Math.Min(7200, when - was));
        }
    }
}
