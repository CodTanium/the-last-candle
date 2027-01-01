using System;
using System.Collections.Generic;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>
    /// The smith's work. Old gear becomes ore, dust, slivers and cores (salvage); those pay for ranks (sure, 8 steps, a leap at 4 and 8),
    /// tempering (one chosen kind of magic, 5 tries), fusing (two of a kind, may fail) and new gear from the anvil or from a recipe.
    /// Ideas: masterworking and tempering of Diablo 4, the exaltation forge of Tibia. All numbers are here.
    /// </summary>
    public static class Smith
    {
        public const string Dust = "craft_dust", Sliver = "craft_sliver", Core = "craft_core"; public const int MaxRank = 8, MaxTier = 5, MaxTemper = 5;
        public static readonly string[] Parts = { "ore_iron", "ore_silver", "ore_ember", "ore_void", Dust, Sliver, Core };
        /// <summary>A price: ashes and things.</summary>
        public sealed class Cost
        {
            public int Ashes; public readonly List<(string id, int n)> Things = new List<(string, int)>();
            public Cost(int ashes, params (string, int)[] t) { Ashes = ashes; foreach (var (id, n) in t) if (n > 0) Things.Add((id, n)); }
            public bool Can(Backpack b) => b.Ashes >= Ashes && Things.All(t => b.Count(t.id) >= t.n);
            public bool Take(Backpack b) { if (!Can(b)) return false; b.Ashes -= Ashes; foreach (var (id, n) in Things) b.Pay(id, n); return true; }
        }

        // ---- ranks: always works
        public static Cost RankCost(ItemStack s) { int r = s.Rank, q = s.Def.rarity; return new Cost(40 * (r + 1) * (1 + q), ("ore_iron", 2 + 2 * r), ("ore_silver", r >= 2 ? r : 0), (Dust, 2 + 2 * r + q), (Sliver, r >= 3 ? r - 1 : 0), (Core, r == 7 ? 1 : 0)); }
        public static bool CanRank(Backpack b, ItemStack s) => s != null && s.Def.Gear && s.Rank < MaxRank && RankCost(s).Can(b);
        /// <summary>Returns the magic property that leapt (rank 4 and 8), or -1.</summary>
        public static bool Rank(Backpack b, ItemStack s, Rng rng, out int leap)
        {
            leap = -1; if (!CanRank(b, s)) return false; RankCost(s).Take(b); s.Rank++; if (s.Rank % 4 == 0 && s.Mods.Count > 0) { leap = rng.Range(0, s.Mods.Count); var m = s.Mods[leap]; s.Mods[leap] = new StatMod(m.Stat, m.Flat * 1.4f, m.Pct * 1.4f, m.Source); } b.Touch(); return true;
        }

        // ---- tempering: choose the kind, the smith's fire chooses the rest
        public static readonly string[] Kinds = { "Fury", "Ward", "Mind" }, KindText = { "damage, crit, attack speed", "armour, health, resistances", "spell power, mana, cooldowns" };
        static readonly StatId[][] Pools = { new[] { StatId.Damage, StatId.CritChance, StatId.CritDamage, StatId.AttackSpeed }, new[] { StatId.Armor, StatId.MaxHealth, StatId.HealthRegen, StatId.ResistFire, StatId.ResistCold, StatId.ResistPoison }, new[] { StatId.SpellPower, StatId.MaxMana, StatId.CooldownReduction } };
        public static Cost TemperCost(ItemStack s) => new Cost(80 * (1 + s.Def.rarity), (Dust, 4 + s.Def.rarity), (Sliver, 1), ("ore_silver", 2));
        public static bool CanTemper(Backpack b, ItemStack s) => s != null && s.Def.Gear && s.Temper < MaxTemper && TemperCost(s).Can(b);
        /// <summary>The tempered property is always the last one; a new try replaces it.</summary>
        public static bool Temper(Backpack b, ItemStack s, int kind, Rng rng, int level)
        {
            if (!CanTemper(b, s)) return false; TemperCost(s).Take(b); if (s.Temper > 0 && s.Mods.Count > 0) s.Mods.RemoveAt(s.Mods.Count - 1); s.Temper++; var pool = Pools[kind].Where(p => s.Mods.All(m => m.Stat != p)).ToArray(); if (pool.Length == 0) pool = Pools[kind];
            var one = LootTable.RollOne(pool[rng.Range(0, pool.Length)], rng, level); s.Mods.Add(new StatMod(one.Stat, one.Flat * 1.25f, one.Pct * 1.25f, one.Source)); b.Touch(); return true;
        }

        // ---- fusing: two things of the same kind, rarity and tier
        public static bool Match(ItemStack a, ItemStack c) => a != null && c != null && a != c && a.Def.Gear && a.Def.type == c.Def.type && a.Def.rarity == c.Def.rarity && a.Tier == c.Tier && !c.Lock;
        public static float FuseChance(ItemStack s, bool core) => Math.Min(0.95f, 0.65f - 0.05f * s.Tier + (core ? 0.2f : 0f));
        public static Cost FuseCost(ItemStack s, bool core) => new Cost(150 * (s.Tier + 1) * (1 + s.Def.rarity), (Dust, 5 + 5 * s.Tier), (Core, core ? 1 : 0));
        /// <summary>The second thing is gone either way; when it fails half of its dust stays and the first thing is unharmed. at: place of the second thing in the bag.</summary>
        public static bool Fuse(Backpack b, ItemStack s, int at, bool core, Rng rng, out bool ok)
        {
            ok = false; var o = at >= 0 && at < Backpack.Size ? b.Bag[at] : null; if (s == null || s.Tier >= MaxTier || !Match(s, o)) return false; var c = FuseCost(s, core); if (!c.Take(b)) return false; ok = rng.Range(0f, 1f) < FuseChance(s, core); b.Bag[at] = null;
            if (ok) { s.Tier++; foreach (var m in o.Mods) { int i = s.Mods.FindIndex(x => x.Stat == m.Stat); if (i >= 0 && m.Flat + m.Pct > s.Mods[i].Flat + s.Mods[i].Pct) s.Mods[i] = m; } } else b.Add(Dust, 3 + 2 * o.Def.rarity); b.Touch(); return true;
        }

        // ---- melting small into great
        /// <summary>Tells the quests what was done here: "salvage", "make" or "rank".</summary>
        public static Action<string> Worked;
        public static readonly (string from, int n, string to, int ashes)[] Melt = { (Dust, 12, Sliver, 40), (Sliver, 6, Core, 250) };
        public static bool DoMelt(Backpack b, int i) { var m = Melt[i]; if (b.Ashes < m.ashes || !b.Pay(m.from, m.n)) return false; if (b.Add(m.to) > 0) { b.Add(m.from, m.n); b.Touch(); return false; } b.Ashes -= m.ashes; b.Touch(); return true; }   // no room in the bag: nothing is taken

        // ---- new gear: choose the kind and the quality
        public static readonly string[] Makes = { "sword", "axe", "club", "spear", "dagger", "shield", "head", "chest", "hands", "legs", "ring", "amulet" }, Grades = { "Common", "Uncommon", "Rare", "Epic", "Legendary" }; public static readonly int[] GradeLevel = { 1, 3, 7, 12, 18 };
        static bool Weapon(string k) => k is "sword" or "axe" or "club" or "spear" or "dagger";
        public static Cost MakeCost(string kind, int grade) { bool jewel = kind is "ring" or "amulet"; int g = grade + 1; return new Cost(60 * g * g, (jewel ? "ore_silver" : "ore_iron", 4 + 4 * g), (Weapon(kind) ? "ore_ember" : jewel ? "ore_void" : "ore_silver", 2 * grade), (Dust, 2 + 4 * grade), (Sliver, grade >= 2 ? (grade - 1) * 2 : 0), (Core, grade == 4 ? 2 : grade == 3 ? 1 : 0)); }
        static IEnumerable<ItemDef> Pool(string kind, int grade, int level, string world) => ItemDb.Items.Values.Where(d => d.rarity == grade && d.value > 0 && d.id != "rusted_sword" && (Weapon(kind) ? d.type == "weapon" && d.@class == kind : d.type == kind) && d.lvl <= level && (d.world == "" || d.world == world));
        public static bool Known(string kind, int grade, int level, string world = "") => Pool(kind, grade, level, world).Any();
        public static bool CanMake(Backpack b, string kind, int grade, int level, string world = "") => level >= GradeLevel[grade] && MakeCost(kind, grade).Can(b) && Array.IndexOf(b.Bag, null) >= 0 && Pool(kind, grade, level, world).Any();
        /// <summary>One in twelve becomes a masterpiece: it starts with two ranks.</summary>
        public static ItemStack Make(Backpack b, string kind, int grade, Rng rng, int level, string world = "")
        {
            if (!CanMake(b, kind, grade, level, world)) return null; var pool = Pool(kind, grade, level, world).ToList(); MakeCost(kind, grade).Take(b); var s = new ItemStack(pool[rng.Range(0, pool.Count)]); LootTable.Roll(s, rng, level + 1); if (rng.Chance(1f / 12f)) s.Rank = 2; b.AddStack(s); return s;
        }

        // ---- recipes: famous things from what monsters leave behind
        public static readonly (string item, int ashes, (string, int)[] parts)[] Recipes =
        {
            ("serpent_blade", 300, new[] { ("toxic_spore", 2), ("ore_iron", 8), (Dust, 6) }), ("emberbrand", 600, new[] { ("ember_stone", 6), ("ore_ember", 6), (Sliver, 1) }), ("frost_rapier", 600, new[] { ("eye_shard", 3), ("ore_silver", 8), (Sliver, 1) }), ("viper_stiletto", 650, new[] { ("toxic_spore", 4), ("wolf_fang", 3), (Sliver, 1) }),
            ("root_maul", 1100, new[] { ("living_bark", 4), ("ancient_steel", 2), (Sliver, 3) }), ("veil_halberd", 1200, new[] { ("veil_essence", 5), ("holy_relic", 1), (Sliver, 4) }), ("blood_rapier", 1200, new[] { ("shadow_silk", 3), ("wolf_fang", 5), (Sliver, 4) }), ("dragonbone_lance", 1500, new[] { ("ancient_steel", 5), ("ember_stone", 10), (Core, 1) }),
            ("ember_scythe", 2600, new[] { ("demon_core", 2), ("ember_stone", 15), (Core, 2) }), ("abyssal_blade", 2800, new[] { ("abyssal_steel", 4), ("void_essence", 3), (Core, 2) }), ("void_reaver", 2800, new[] { ("void_essence", 5), ("shadow_essence", 4), (Core, 2) }), ("abyssal_bulwark", 2800, new[] { ("abyssal_steel", 5), ("shadow_silk", 4), (Core, 2) }),
        };
        public static Cost RecipeCost(int i) => new Cost(Recipes[i].ashes, Recipes[i].parts); public static bool CanRecipe(Backpack b, int i, int level) => ItemDb.Get(Recipes[i].item) is { } d && d.lvl <= level && RecipeCost(i).Can(b) && Array.IndexOf(b.Bag, null) >= 0;
        public static ItemStack Recipe(Backpack b, int i, Rng rng, int level) { if (!CanRecipe(b, i, level)) return null; RecipeCost(i).Take(b); var s = new ItemStack(ItemDb.Get(Recipes[i].item)) { Rank = 1 }; LootTable.Roll(s, rng, level + 3); b.AddStack(s); return s; }

        /// <summary>What salvage gives on top of ore: dust by rarity, slivers from rare things, a core from legends, and half of what the smith put in.</summary>
        public static void Yield(ItemStack s, Action<string, int> give)
        {
            if (!s.Def.Gear) return; int r = s.Def.rarity; give(Dust, 1 + r * 2 + s.Rank * (s.Rank + 1) / 2 + s.Tier * 4); give(Sliver, Math.Max(0, r - 1) + (s.Rank >= 5 ? s.Rank - 3 : 0)); give(Core, (r >= 4 ? 1 : 0) + s.Tier / 3);
        }
    }
}
