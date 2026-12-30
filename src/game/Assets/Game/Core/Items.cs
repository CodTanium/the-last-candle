using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>One item as data (Resources/Data/items.json, from MasimousII). Field names are the JSON names.</summary>
    [Serializable]
    public sealed class ItemDef
    {
        public string id = "", name = "", type = "", icon = "", desc = "", elem = "", kind = "", boost = "", @class = "", set = "", world = "", power = "";
        public int rarity, stack = 1, value, lvl; /// <summary>An heirloom of a long quest line: its own numbers grow with the hero.</summary>
        public bool grow; public int from = 1;
        public float dmg, spd = 1f, reach = 76f, poise = 1f, crit, def, hp, stam, mana, heal, stamina, spellpow, cd, amount, dur; public float[] tint;
        public bool Gear => type is "weapon" or "shield" or "head" or "chest" or "hands" or "legs" or "ring" or "amulet";
        public bool Equippable => Gear || type == "skill";
        public bool Quest => type == "quest"; /// <summary>A thing of the farm: it lives in the farmin bag and the farmin stash.</summary>
        public bool Farm => type is "seed" or "crop" || Farming.Made.ContainsKey(id);
    }
    /// <summary>One step of a set: from n worn pieces on it gives this.</summary>
    [Serializable] public sealed class SetStep
    {
        public int n; public float hp, def, crit, spellpow, dmg, speed, move, mana; public string power = "", power2 = "";
        public string Say { get { var l = new List<string>(); void P(float v, string t) { if (v != 0f) l.Add($"+{v * 100:0}% {t}"); } void F(float v, string t) { if (v != 0f) l.Add($"+{v:0} {t}"); } F(hp, "health"); F(def * 1.5f, "armour"); F(mana, "mana"); P(dmg, "damage"); P(crit, "crit"); P(spellpow, "spell power"); P(speed, "attack speed"); P(move, "move speed"); if (Powers.Text(power) is { } t) l.Add(t); if (Powers.Text(power2) is { } t2) l.Add(t2); return string.Join(", ", l); } }
    }
    [Serializable] public sealed class SetDef
    {
        public string id = "", name = ""; public int pieces = 4; public float hp, def, crit, spellpow, dmg; public List<SetStep> steps = new List<SetStep>(); List<SetStep> _all;
        /// <summary>Every step in order; the bonus of a full set is the last one.</summary>
        public List<SetStep> All { get { if (_all != null) return _all; _all = new List<SetStep>(steps ?? new List<SetStep>()); if (hp + def + crit + spellpow + dmg != 0f) _all.Add(new SetStep { n = pieces, hp = hp, def = def, crit = crit, spellpow = spellpow, dmg = dmg }); return _all = _all.OrderBy(q => q.n).ToList(); } }
    }

    /// <summary>All items and sets. The Unity layer fills it from JSON.</summary>
    public static class ItemDb
    {
        public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>(); public static readonly Dictionary<string, SetDef> Sets = new Dictionary<string, SetDef>();
        public static ItemDef Get(string id) => id != null && Items.TryGetValue(id, out var d) ? d : null;
        public static void Fill(IEnumerable<ItemDef> items, IEnumerable<SetDef> sets) { Items.Clear(); Sets.Clear(); foreach (var d in items) { if (d.stack < 1) d.stack = 1; if (d.spd <= 0f) d.spd = 1f; if (d.reach <= 0f) d.reach = 76f; if (d.poise <= 0f) d.poise = 1f; Items[d.id] = d; } foreach (var s in sets) Sets[s.id] = s; }
    }

    public sealed class ItemStack
    {
        public ItemDef Def; public int Count = 1, EnchLvl; public string Ench = ""; public bool Marked, Lock; public int Rank, Tier, Temper; public readonly List<StatMod> Mods = new List<StatMod>();
        public ItemStack(ItemDef d, int n = 1) { Def = d; Count = n; }
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public bool Plain => EnchLvl == 0 && Mods.Count == 0 && Rank == 0 && Tier == 0 && !Lock;
        /// <summary>Smith work makes the thing itself stronger: 5% a rank, 8% a tier.</summary>
        public float Boost => (1f + 0.05f * Rank + 0.08f * Tier) * Grown;
        /// <summary>Level of the hero, for heirlooms. The backpack keeps it right.</summary>
        public static int Level = 1;
        public float Grown => Def.grow ? 1f + (Def.type == "weapon" ? 0.022f : 0.05f) * Math.Max(0, Level - Def.from) : 1f;
        public string Key => $"{Def.id}:{Count}:{Ench}:{EnchLvl}:{string.Join(";", Mods.Select(m => $"{(int)m.Stat},{m.Flat.ToString("R", Inv)},{m.Pct.ToString("R", Inv)}"))}" + (Rank + Tier + Temper > 0 || Lock ? $":{Rank}:{Tier}:{Temper}:{(Lock ? 1 : 0)}" : "");
        public static ItemStack Parse(string s)
        {
            var p = s.Split(':'); if (p.Length < 5 || !(ItemDb.Get(p[0]) is { } d)) return null; var st = new ItemStack(d, int.Parse(p[1], Inv)) { Ench = p[2], EnchLvl = int.Parse(p[3], Inv) };
            foreach (var m in p[4].Split(';')) { var q = m.Split(','); if (q.Length == 3) st.Mods.Add(new StatMod((StatId)int.Parse(q[0], Inv), float.Parse(q[1], Inv), float.Parse(q[2], Inv), "gear")); } if (p.Length >= 9) { st.Rank = int.Parse(p[5], Inv); st.Tier = int.Parse(p[6], Inv); st.Temper = int.Parse(p[7], Inv); st.Lock = p[8] == "1"; } return st;
        }
        static string Pre(StatId s) => s switch { StatId.Damage => "Cruel", StatId.CritChance => "Keen", StatId.CritDamage => "Deadly", StatId.AttackSpeed => "Quick", StatId.MaxHealth => "Hale", StatId.Armor => "Warded", StatId.MoveSpeed => "Fleet", StatId.SpellPower => "Arcane", StatId.MaxMana => "Sage's", StatId.HealthRegen => "Mending", StatId.CooldownReduction => "Restless", _ => "Tempered" };
        static string Post(StatId s) => s switch { StatId.Damage => "of Slaughter", StatId.CritChance => "of the Hawk", StatId.CritDamage => "of Ruin", StatId.AttackSpeed => "of Haste", StatId.MaxHealth => "of the Ox", StatId.Armor => "of the Wall", StatId.MoveSpeed => "of the Wind", StatId.SpellPower => "of the Choir", StatId.MaxMana => "of Dreams", StatId.HealthRegen => "of Mercy", StatId.ResistFire => "of the Salamander", StatId.ResistCold => "of the Hearth", StatId.ResistPoison => "of the Antidote", _ => "of the Pilgrim" };
        public string Name => (Mods.Count > 0 ? Pre(Mods[0].Stat) + " " : "") + Def.name + (Mods.Count > 1 ? " " + Post(Mods[1].Stat) : "") + (EnchLvl > 0 ? $" +{EnchLvl}" : "") + (Tier > 0 ? " " + new[] { "", "I", "II", "III", "IV", "V" }[Math.Min(5, Tier)] : "");
        /// <summary>One number for "is this better?".</summary>
        public float Power
        {
            get
            {
                var d = Def; float p = (d.dmg * 30f * d.spd + d.crit * 120f + d.def * 1.6f + d.hp * 0.6f + d.mana * 0.4f + d.stam * 0.3f + d.spellpow * 90f) * Boost + d.rarity * 4f + EnchLvl * 9f;
                foreach (var m in Mods) p += m.Stat is StatId.MaxHealth or StatId.Armor or StatId.MaxMana or StatId.MaxStamina ? m.Flat * 0.5f : m.Stat == StatId.HealthRegen ? m.Flat * 5f : (m.Flat + m.Pct) * 100f; return p;
            }
        }
    }

    /// <summary>
    /// The backpack (MasimousII): 100 slots with stacks, a stash, 12 worn places, ashes. Worn gear, sets, enchants and the
    /// rolled magic properties (typeO) become stat mods under the source "gear".
    /// </summary>
    public sealed class Backpack
    {
        public const int Size = 100; public static readonly string[] Slots = { "weapon", "shield", "head", "chest", "hands", "legs", "ring1", "ring2", "amulet", "skill1", "skill2", "skill3" };
        public static readonly string[] Ores = { "ore_iron", "ore_silver", "ore_ember", "ore_void" }, EnchIds = { "iron", "silver", "ember", "void" }, EnchNames = { "Tempered", "Blessed", "Burning", "Veiled" };
        public const int FarmSize = 60, FarmStashSize = 120; public readonly ItemStack[] Bag = new ItemStack[Size], Stash = new ItemStack[Size], Farm = new ItemStack[FarmSize], FarmStash = new ItemStack[FarmStashSize]; public IEnumerable<ItemStack> FarmThings => Farm.Concat(FarmStash).Where(s => s != null); public readonly Dictionary<string, ItemStack> Worn = Slots.ToDictionary(s => s, _ => (ItemStack)null);
        public int Ashes, Banked, Forge; public Func<int> HeroLevel = () => 1; public Action<string> Say = _ => { }; public event Action Changed; readonly Stats _stats;
        /// <summary>The unique powers that work now: from worn things and from sets.</summary>
        public readonly HashSet<string> Powers = new HashSet<string>(); public bool Has(string power) => Powers.Contains(power);
        public Backpack(Stats stats) { _stats = stats; }
        public void Touch() { Apply(); Changed?.Invoke(); }
        public ItemStack Weapon => Worn["weapon"]; public ItemDef Skill(int i) => Worn["skill" + (i + 1)]?.Def;
        public int Used => Bag.Count(s => s != null);

        void Apply()
        {
            ItemStack.Level = HeroLevel();
            _stats.RemoveSource("gear"); void A(StatId s, float flat, float pct = 0f) { if (flat != 0f || pct != 0f) _stats.Add(new StatMod(s, flat, pct, "gear")); }
            foreach (var kv in Worn)
            {
                var s = kv.Value; if (s == null || s.Def.type == "skill") continue; var d = s.Def; int l = s.EnchLvl;
                float q = s.Boost; A(StatId.MaxHealth, d.hp * q); A(StatId.Armor, d.def * 1.5f * q); A(StatId.MaxStamina, d.stam * q); A(StatId.MaxMana, d.mana * q); A(StatId.CritChance, d.crit * q); A(StatId.SpellPower, d.spellpow * q); foreach (var m in s.Mods) A(m.Stat, m.Flat, m.Pct);
                if (d.type == "weapon") { A(StatId.AttackSpeed, (d.spd - 1f) * 0.8f); if (s.Ench == "silver") A(StatId.CritChance, 0.04f * l); else if (s.Ench == "void") A(StatId.SpellPower, 0.08f * l); }
                else switch (s.Ench) { case "iron": A(StatId.Armor, 7.5f * l); break; case "silver": A(StatId.CritChance, 0.03f * l); break; case "ember": A(StatId.MaxHealth, 12 * l); break; case "void": A(StatId.MaxMana, 12 * l); A(StatId.SpellPower, 0.05f * l); break; }
            }
            Powers.Clear(); foreach (var s in Worn.Values) if (s != null && s.Def.power != "") Powers.Add(s.Def.power);
            foreach (var s in ItemDb.Sets.Values) { int n = SetCount(s.id); if (n < 2) continue; foreach (var q in s.All) if (q.n <= n) { A(StatId.MaxHealth, q.hp); A(StatId.Armor, q.def * 1.5f); A(StatId.CritChance, q.crit); A(StatId.SpellPower, q.spellpow); A(StatId.Damage, q.dmg); A(StatId.AttackSpeed, 0f, q.speed); A(StatId.MoveSpeed, 0f, q.move); A(StatId.MaxMana, q.mana); if (q.power != "") Powers.Add(q.power); if (q.power2 != "") Powers.Add(q.power2); } }
        }
        public int SetCount(string set) => string.IsNullOrEmpty(set) ? 0 : Worn.Values.Where(s => s != null && s.Def.set == set).Select(s => s.Def.id).Distinct().Count();   // two equal rings count once
        /// <summary>Damage of the worn weapon as a multiplier (rusted sword = 1), with forge and enchant.</summary>
        public float WeaponMul { get { var w = Weapon; if (w == null) return 0.7f; return (0.55f + 0.45f * w.Def.dmg) * w.Boost * (1f + 0.1f * Forge) * (1f + (w.Ench == "iron" ? 0.06f : w.Ench == "ember" ? 0.12f : 0f) * w.EnchLvl); } }

        public int Add(string id, int n = 1)
        {
            var d = ItemDb.Get(id); if (d == null) return n;
            n = d.Farm ? Put(FarmStash, d, Put(Farm, d, n)) : Put(Bag, d, n); Touch(); return n;
        }
        /// <summary>Lays n of a plain thing into this box: first on what lies there, then on free cells. Gives back what did not fit.</summary>
        public static int Put(ItemStack[] box, ItemDef d, int n)
        {
            for (int i = 0; i < box.Length && n > 0; i++) if (box[i] is { } s && s.Def == d && s.Plain && s.Count < d.stack) { int k = Math.Min(n, d.stack - s.Count); s.Count += k; n -= k; }
            for (int i = 0; i < box.Length && n > 0; i++) if (box[i] == null) { int k = Math.Min(n, d.stack); box[i] = new ItemStack(d, k); n -= k; }
            return n;
        }
        /// <summary>Everything that fits goes from one box to the other.</summary>
        public int Pour(ItemStack[] from, ItemStack[] to) { int moved = 0; for (int i = 0; i < from.Length; i++) if (from[i] is { } s) { int was = s.Count; if (s.Plain) { s.Count = Put(to, s.Def, s.Count); if (s.Count <= 0) from[i] = null; } else { int k = Array.IndexOf(to, null); if (k < 0) continue; to[k] = s; from[i] = null; moved += was; continue; } moved += was - s.Count; } Touch(); return moved; }
        /// <summary>Farm things from an older save lie in the backpack or the stash: they move to their own places, nothing is lost.</summary>
        int Tidy() { int n = 0; foreach (var (from, a, b) in new[] { (Bag, Farm, FarmStash), (Stash, FarmStash, Farm) }) for (int i = 0; i < from.Length; i++) if (from[i] is { } s && s.Def.Farm) { s.Lock = s.Marked = false; int was = s.Count; s.Count = Put(b, s.Def, Put(a, s.Def, s.Count)); if (s.Count <= 0) from[i] = null; n += was - s.Count; } return n; }
        public bool AddStack(ItemStack s) { if (s.Plain && s.Def.stack > 1) { int left = Add(s.Def.id, s.Count); s.Count = left; return left == 0; } int i = Array.IndexOf(Bag, null); if (i < 0) return false; Bag[i] = s; Touch(); return true; }
        /// <summary>How many the hero has. Farm things count in the farmin bag and the farmin stash together.</summary>
        public int Count(string id) { int n = 0; foreach (var s in Bag) if (s != null && s.Def.id == id) n += s.Count; if (ItemDb.Get(id) is { Farm: true }) { foreach (var s in Farm) if (s != null && s.Def.id == id) n += s.Count; foreach (var s in FarmStash) if (s != null && s.Def.id == id) n += s.Count; } return n; }
        public bool Pay(string id, int n) { if (Count(id) < n) return false; foreach (var box in new[] { Bag, Farm, FarmStash }) for (int i = 0; i < box.Length && n > 0; i++) if (box[i] is { } s && s.Def.id == id) { int k = Math.Min(n, s.Count); Take(box, i, k); n -= k; } return true; }
        public ItemDef Take(int i, int n = 1) => Take(Bag, i, n); public ItemDef Take(ItemStack[] box, int i, int n = 1) { var s = box[i]; if (s == null) return null; s.Count -= n; if (s.Count <= 0) box[i] = null; Touch(); return s.Def; }

        public static bool Fits(ItemDef d, string slot) => slot.StartsWith("ring") ? d.type == "ring" : slot.StartsWith("skill") ? d.type == "skill" : d.type == slot;
        public string SlotFor(ItemDef d) => d.type == "ring" ? (Worn["ring1"] == null ? "ring1" : Worn["ring2"] == null ? "ring2" : Worn["ring1"].Power <= Worn["ring2"].Power ? "ring1" : "ring2") : d.type == "skill" ? (Worn["skill1"] == null ? "skill1" : Worn["skill2"] == null ? "skill2" : "skill3") : d.Gear ? d.type : null;
        public bool Equip(int i, string slot = null)
        {
            var s = Bag[i]; if (s == null || !s.Def.Equippable) return false; if (s.Def.lvl > HeroLevel()) { Say($"Needs level {s.Def.lvl}"); return false; }
            slot ??= SlotFor(s.Def); if (slot == null || !Fits(s.Def, slot)) return false; if (s.Def.type == "skill" && Worn.Any(e => e.Value?.Def == s.Def && e.Key != slot)) { Say("Already on the bar"); return false; }
            var old = Worn[slot]; if (s.Count == 1) { Worn[slot] = s; Bag[i] = old; } else { int free = old != null ? Array.IndexOf(Bag, null) : 0; if (free < 0) return false; Worn[slot] = new ItemStack(s.Def); s.Count--; if (old != null) Bag[free] = old; }
            s.Marked = false; Touch(); return true;
        }
        public bool Unequip(string slot, int to = -1) { var s = Worn[slot]; if (s == null) return false; int i = to >= 0 && Bag[to] == null ? to : Array.IndexOf(Bag, null); if (i < 0) return false; Bag[i] = s; Worn[slot] = null; Touch(); return true; }
        /// <summary>Power compared with what is worn there (positive = better).</summary>
        public float Compare(ItemStack s) { var slot = SlotFor(s.Def); if (slot == null || s.Def.type == "skill") return 0f; return s.Power - (Worn[slot]?.Power ?? 0f); }

        // ---- enchant: one ore kind per item, 3 levels
        public static string EnchText(ItemDef d, string e, int l) => d.type == "weapon" ? e switch { "iron" => $"+{6 * l}% damage", "silver" => $"+{4 * l}% crit", "ember" => $"+{12 * l}% damage, burns", _ => $"+{8 * l}% spell power" } : e switch { "iron" => $"+{7.5f * l:0} armor", "silver" => $"+{3 * l}% crit", "ember" => $"+{12 * l} health", _ => $"+{12 * l} mana, +{5 * l}% spell power" };
        public static int EnchCost(ItemStack s) => 3 * (s.EnchLvl + 1); public static int EnchAshes(ItemStack s) => 60 * (s.EnchLvl + 1) * (1 + s.Def.rarity);
        public bool CanEnchant(ItemStack s, string e) => s != null && s.Def.Gear && (s.Ench == "" || s.Ench == e) && s.EnchLvl < 3 && Count("ore_" + e) >= EnchCost(s) && Ashes >= EnchAshes(s);
        public bool Enchant(ItemStack s, string e) { if (!CanEnchant(s, e)) return false; int ore = EnchCost(s); Ashes -= EnchAshes(s); Pay("ore_" + e, ore); s.Ench = e; s.EnchLvl++; Touch(); return true; }

        // ---- forge: weapon arm +10% per level, 3 materials + ashes
        public int ForgeCost => 150 + Forge * 150; public int Materials => Bag.Where(s => s?.Def.type == "material").Sum(s => s.Count); public bool CanForge => Forge < 10 && Ashes >= ForgeCost && Materials >= 3;
        public bool DoForge() { if (!CanForge) return false; Ashes -= ForgeCost; int n = 3; for (int i = 0; i < Size && n > 0; i++) while (n > 0 && Bag[i]?.Def.type == "material") { Take(i); n--; } Forge++; Touch(); return true; }

        // ---- salvage: steel gives iron, armour silver, jewels and magic void, fire ember
        public static bool CanSalvage(ItemDef d) => !d.Quest && !d.grow && d.type is not ("ore" or "seed" or "crop") && d.id != "rusted_sword";
        public static Dictionary<string, int> Yield(ItemStack s, float luck)
        {
            var d = s.Def; var y = new Dictionary<string, int>(); void G(string o, int n) { if (n > 0) y[o] = (y.TryGetValue(o, out var v) ? v : 0) + n; } int r = d.rarity, c = s.Count;
            switch (d.type)
            {
                case "weapon": G("ore_iron", (2 + r) * c); if (d.elem is "fire" or "bleed") G("ore_ember", (1 + r / 2) * c); else if (d.elem is "holy" or "frost" or "ice") G("ore_silver", (1 + r / 2) * c); else if (d.elem is "dark" or "shadow" or "energy") G("ore_void", (1 + r / 2) * c); break;
                case "shield": case "head": case "chest": case "hands": case "legs": G("ore_iron", (1 + r) * c); if (r >= 1) G("ore_silver", (r + (luck > 0.5f ? 1 : 0)) * c); break;
                case "ring": case "amulet": G("ore_silver", (1 + r) * c); if (r >= 2) G("ore_void", (r - 1) * c); break;
                case "skill": case "scroll": G("ore_void", (1 + r / 2) * c); break; case "potion": G("ore_ember", c / 3); break; default: G(r >= 2 ? "ore_void" : luck > 0.5f ? "ore_ember" : "ore_iron", Math.Max(1, c / 2)); break;
            }
            if (r >= 3 && luck > 0.4f) G("ore_ember", 1); if (r >= 4) G("ore_void", 2); if (s.Mods.Count > 1) G("ore_silver", s.Mods.Count / 2); if (s.EnchLvl > 0) G("ore_" + s.Ench, s.EnchLvl * 2); Smith.Yield(s, G); return y;
        }
        public Dictionary<string, int> Salvage(int i, float luck) { var s = Bag[i]; if (s == null || s.Lock || !CanSalvage(s.Def)) return null; var y = Yield(s, luck); Bag[i] = null; Smith.Worked?.Invoke("salvage"); int ash = Math.Max(1, s.Def.value / 5) * s.Count; foreach (var kv in y) { int left = Add(kv.Key, kv.Value); ash += left * Math.Max(1, ItemDb.Get(kv.Key)?.value / 2 ?? 1); } Ashes += ash;   /* what does not fit is paid in ashes */ y["ashes"] = ash; Touch(); return y; }
        public int SalvageMarked(Func<float> luck) { int n = 0; for (int i = 0; i < Size; i++) if (Bag[i] is { Marked: true } && Salvage(i, luck()) != null) n++; return n; }
        static readonly string[] Order = { "weapon", "shield", "head", "chest", "hands", "legs", "ring", "amulet", "skill", "scroll", "potion", "seed", "crop", "ore", "material", "trophy", "quest" };
        public void Sort() { var all = Bag.Where(s => s != null).OrderBy(s => Array.IndexOf(Order, s.Def.type)).ThenByDescending(s => s.Def.rarity).ThenBy(s => s.Def.name).ToList(); Array.Clear(Bag, 0, Size); for (int i = 0; i < all.Count; i++) Bag[i] = all[i]; Changed?.Invoke(); }
        /// <summary>The farmin bag or stash in order: seeds, harvest, flour and oil, food. Halves of a pile come together.</summary>
        public void SortFarm(ItemStack[] box) { var all = box.Where(s => s != null).GroupBy(s => s.Def).OrderBy(g => g.Key.type == "seed" ? 0 : g.Key.id.StartsWith("crop_") ? 1 : g.Key.type == "crop" ? 2 : 3).ThenBy(g => g.Key.rarity).ThenBy(g => g.Key.name).Select(g => (g.Key, g.Sum(s => s.Count))).ToList(); Array.Clear(box, 0, box.Length); foreach (var (d, n) in all) Put(box, d, n); Changed?.Invoke(); }
        public void Swap(ItemStack[] a, int i, ItemStack[] b, int j) { (a[i], b[j]) = (b[j], a[i]); Touch(); }

        /// <summary>The three scrolls of home town every hero gets once.</summary>
        public bool HomeGift;
        public void Starter(string weapon = "rusted_sword", string spell = "skill_fireball", string calling = "")
        {
            void W(string slot, string id) { if (ItemDb.Get(id) is { } d) Worn[slot] = new ItemStack(d); } W("weapon", weapon); W("head", "pilgrim_hood"); W("chest", "pilgrim_robe"); W("legs", "pilgrim_sandals"); foreach (var part in new[] { "head", "chest", "hands", "legs" }) W(part, "start_" + calling + "_" + part); W("shield", "wooden_buckler"); W("skill1", spell);
            Add("potion_red", 2); Add("potion_blue", 1); Add("scroll_might"); Touch();
        }

        // ---- save lines
        public IEnumerable<string> Lines() { yield return $"m|{Ashes}|{Banked}|{Forge}|{(HomeGift ? 1 : 0)}"; for (int i = 0; i < Size; i++) { if (Bag[i] != null) yield return $"b|{i}|{Bag[i].Key}"; if (Stash[i] != null) yield return $"s|{i}|{Stash[i].Key}"; } for (int i = 0; i < FarmSize; i++) if (Farm[i] != null) yield return $"fb|{i}|{Farm[i].Key}"; for (int i = 0; i < FarmStashSize; i++) if (FarmStash[i] != null) yield return $"fs|{i}|{FarmStash[i].Key}"; foreach (var kv in Worn) if (kv.Value != null) yield return $"w|{kv.Key}|{kv.Value.Key}"; }
        public void Load(IEnumerable<string> lines)
        {
            Array.Clear(Bag, 0, Size); Array.Clear(Stash, 0, Size); Array.Clear(Farm, 0, FarmSize); Array.Clear(FarmStash, 0, FarmStashSize); foreach (var k in Slots) Worn[k] = null;
            foreach (var l in lines) { var p = l.Split('|'); if (p[0] == "m") { Ashes = int.Parse(p[1]); Banked = int.Parse(p[2]); Forge = int.Parse(p[3]); HomeGift = p.Length > 4 && p[4] == "1"; } else if (p[0] == "w") { if (Worn.ContainsKey(p[1])) Worn[p[1]] = ItemStack.Parse(p[2]); } else if (p[0] == "b" || p[0] == "s") { int i = int.Parse(p[1]); if (i >= 0 && i < Size) (p[0] == "b" ? Bag : Stash)[i] = ItemStack.Parse(p[2]); } else if (p[0] == "fb" || p[0] == "fs") { var box = p[0] == "fb" ? Farm : FarmStash; int i = int.Parse(p[1]); if (i >= 0 && i < box.Length) box[i] = ItemStack.Parse(p[2]); } }
            if (Tidy() > 0) Say("Your farm things moved into the farmin bag (I, Farmin)");
            Touch();
        }
    }

    /// <summary>What drops: named items by level and rarity, with rolled magic properties on gear.</summary>
    public static class LootTable
    {
        static readonly float[] W = { 50f, 30f, 14f, 5f, 1f };
        static readonly StatId[] Rolls = { StatId.Damage, StatId.Armor, StatId.MaxHealth, StatId.CritChance, StatId.CritDamage, StatId.AttackSpeed, StatId.MoveSpeed, StatId.CooldownReduction, StatId.ResistFire, StatId.ResistCold, StatId.ResistPoison, StatId.MaxMana, StatId.SpellPower, StatId.HealthRegen };
        public static ItemStack Gear(Rng rng, int level, float find, string world = "")
        {
            int r = 0; float sum = 0f; var w = new float[5]; for (int i = 0; i < 5; i++) { w[i] = W[i] * (i >= 2 ? 1f + find : 1f) / (i < 2 ? 1f + find * 0.5f : 1f); sum += w[i]; } float x = rng.Range(0f, sum); while (r < 4 && x >= w[r]) x -= w[r++];
            var pool = ItemDb.Items.Values.Where(d => d.Equippable && d.value > 0 && !d.grow && d.id != "rusted_sword" && d.rarity == r && d.lvl <= level + 3 && (d.world == "" || d.world == world)).ToList(); if (pool.Count == 0) pool = ItemDb.Items.Values.Where(d => d.Gear && d.rarity <= 1 && d.lvl <= level + 3 && d.world == "").ToList(); if (pool.Count == 0) return null;
            var themed = world == "" ? null : pool.Where(d => d.world == world).ToList(); var s = new ItemStack(themed != null && themed.Count > 0 && rng.Chance(0.4f) ? themed[rng.Range(0, themed.Count)] : pool[rng.Range(0, pool.Count)]); if (s.Def.Gear) Roll(s, rng, level); return s;
        }
        public static void Roll(ItemStack s, Rng rng, int level)
        {
            int n = s.Def.rarity == 0 ? (rng.Chance(0.35f) ? 1 : 0) : s.Def.rarity == 1 ? rng.Range(1, 3) : s.Def.rarity; var used = new HashSet<StatId>();
            while (used.Count < n)
            {
                var t = Rolls[rng.Range(0, Rolls.Length)]; if (used.Add(t)) s.Mods.Add(RollOne(t, rng, level));
            }
        }
        /// <summary>One magic property of this kind, as strong as the level allows.</summary>
        public static StatMod RollOne(StatId t, Rng rng, int level)
        {
            float k = 1f + level * 0.08f; bool pct = t == StatId.MoveSpeed;
                float v = t switch { StatId.MaxHealth => rng.Range(8f, 20f) * k, StatId.Armor => rng.Range(5f, 13f) * k, StatId.MaxMana => rng.Range(6f, 16f) * k, StatId.HealthRegen => rng.Range(0.5f, 1.6f) * k, StatId.MoveSpeed => rng.Range(0.02f, 0.07f), StatId.CritChance => rng.Range(0.01f, 0.05f), StatId.CritDamage => rng.Range(0.05f, 0.2f), _ => rng.Range(0.03f, 0.11f) };
            return new StatMod(t, pct ? 0f : v, pct ? v : 0f, "gear");
        }
        public static ItemStack Common(Rng rng, int level)
        {
            string[] mats = { "bone_shard", "ember_stone", "holy_relic", "ore_iron", "ore_iron", "ore_silver", "ore_ember", "ore_void", "grave_candle", "imp_skull", "wight_dust", "hound_fang" }; string[] use = { "potion_red", "potion_red", "potion_blue", "potion_green", level > 4 ? "potion_great" : "potion_red", "food_bread", "scroll_might", "scroll_ward", "scroll_keen", "scroll_haste", "scroll_renewal", "scroll_flame", "scroll_portal" };
            var d = ItemDb.Get(rng.Chance(0.55f) ? mats[rng.Range(0, mats.Length)] : use[rng.Range(0, use.Length)]); return d == null ? null : new ItemStack(d, d.type == "ore" ? rng.Range(1, 4) : 1);
        }
    }
}
