using System;
using System.Collections.Generic;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>
    /// Skill tree (guide 15.2): nodes with ranks, prerequisites and tier gates (points spent). Effects are stat mods
    /// and ability mods, so new nodes are data, not code.
    /// </summary>
    public sealed class SkillNode
    {
        public string Id = "", Name = "";
        public int MaxRank = 3, Tier;                // tier N needs N*3 points spent in the tree
        public string Requires = ""; public int RequiresRank = 1;
        public StatId Stat = StatId.Count; public float FlatPerRank, PctPerRank;
        public string Ability = ""; public float AbilityDamagePct, AbilityCooldownPct, AbilityCostFlat;
    }

    public sealed class SkillTree
    {
        public const int PointsPerTier = 3;
        public readonly List<SkillNode> Nodes;
        public readonly Dictionary<string, int> Ranks = new Dictionary<string, int>();
        public int Spent => Ranks.Values.Sum();
        readonly Stats _stats;

        public SkillTree(Stats stats, List<SkillNode> nodes) { _stats = stats; Nodes = nodes; }

        public int Rank(string id) => Ranks.TryGetValue(id, out var r) ? r : 0;
        SkillNode Node(string id) => Nodes.FirstOrDefault(n => n.Id == id);

        public bool CanSpend(string id, out string why)
        {
            var n = Node(id); why = "";
            if (n == null) { why = "unknown"; return false; }
            if (Rank(id) >= n.MaxRank) { why = "max rank"; return false; }
            if (Spent < n.Tier * PointsPerTier) { why = $"needs {n.Tier * PointsPerTier} points in the tree"; return false; }
            if (n.Requires != "" && Rank(n.Requires) < n.RequiresRank) { why = $"needs {n.Requires} rank {n.RequiresRank}"; return false; }
            return true;
        }

        /// <summary>Spend a point (the caller pays from Progression.SpendPoint first).</summary>
        public bool Spend(string id)
        {
            if (!CanSpend(id, out _)) return false;
            Ranks[id] = Rank(id) + 1; Reapply(); return true;
        }

        /// <summary>Full respec: returns the points to give back.</summary>
        public int Reset() { int p = Spent; Ranks.Clear(); Reapply(); return p; }

        public void Reapply()
        {
            _stats.RemoveSource("tree");
            foreach (var n in Nodes)
            {
                int r = Rank(n.Id);
                if (r > 0 && n.Stat != StatId.Count) _stats.Add(new StatMod(n.Stat, n.FlatPerRank * r, n.PctPerRank * r, "tree"));
            }
        }

        /// <summary>A copy of the ability with every invested node's ability mods applied.</summary>
        public AbilityDef Modify(AbilityDef a)
        {
            var c = a.Clone();
            foreach (var n in Nodes)
            {
                int r = Rank(n.Id);
                if (r == 0 || n.Ability != a.Id) continue;
                c.Damage *= 1f + n.AbilityDamagePct * r;
                c.Cooldown *= Math.Max(0.2f, 1f - n.AbilityCooldownPct * r);
                c.Cost = Math.Max(0f, c.Cost - n.AbilityCostFlat * r);
            }
            return c;
        }

        public static List<SkillNode> WardenTree() => new List<SkillNode>
        {
            new SkillNode { Id = "honed_edge", Name = "Honed Edge", Ability = "cleave", AbilityDamagePct = 0.15f },
            new SkillNode { Id = "iron_skin", Name = "Iron Skin", Stat = StatId.Armor, FlatPerRank = 25f },
            new SkillNode { Id = "battle_rage", Name = "Battle Rage", Stat = StatId.ResourceGen, FlatPerRank = 0.12f },
            new SkillNode { Id = "crushing_sunder", Name = "Crushing Sunder", Tier = 1, Requires = "honed_edge", Ability = "sunder", AbilityDamagePct = 0.2f, AbilityCostFlat = 3f },
            new SkillNode { Id = "vigor", Name = "Vigor", Tier = 1, Stat = StatId.MaxHealth, PctPerRank = 0.08f },
            new SkillNode { Id = "quick_leap", Name = "Quick Leap", Tier = 1, Ability = "leap", AbilityCooldownPct = 0.12f },
            new SkillNode { Id = "killer_instinct", Name = "Killer Instinct", Tier = 2, Requires = "crushing_sunder", Stat = StatId.CritChance, FlatPerRank = 0.04f },
            new SkillNode { Id = "unbroken", Name = "Unbroken", Tier = 2, MaxRank = 1, Requires = "iron_skin", RequiresRank = 2, Stat = StatId.DamageReduction, FlatPerRank = 0.1f },
        };
    }
}
