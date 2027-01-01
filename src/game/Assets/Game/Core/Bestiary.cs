using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>The monsters of Resources/Data/bestiary.txt (one line each; Blender makes their bodies from the same lines, tools/blender/table.py) and which of them live in which halls.</summary>
    public static class Bestiary
    {
        public sealed class Boss { public string Name = "", Model = "", Realm = "crypt", Element = "physical"; }
        public static readonly string[] Realms = { "crypt", "frost", "elder", "rift", "brass" };
        /// <summary>Monsters per realm (made ones and the older kinds that fit there).</summary>
        public static readonly Dictionary<string, List<string>> Homes = new Dictionary<string, List<string>>();
        public static readonly List<Boss> Bosses = new List<Boss>();
        /// <summary>A new number for every new game: other monsters wait in the same rooms.</summary>
        public static int Seed = 1;
        static readonly (string realm, string ids)[] Older =
        {
            ("crypt", "husk thrall archer ghoul flayed_one tome_horror cyclops grave_knight bone_hexer bone_crawler bog_troll mire_lurker"), ("frost", "frost_revenant bone_crawler brute werewolf bone_hexer"),
            ("elder", "goblin hobgoblin puglin wolf treant werewolf minotaur mire_lurker ghoul"), ("rift", "tome_horror flayed_one ember_wraith watcher bone_hexer"), ("brass", "imp ash_cinder ember_wraith cyclops minotaur grave_knight")
        };

        public static void Load(string text)
        {
            Homes.Clear(); Bosses.Clear(); foreach (var r in Realms) Homes[r] = new List<string>();
            foreach (var (m, name) in new[] { ("ashen_abbot", "The Ashen Abbot"), ("rime_abbess", "The Rime Abbess"), ("antlered_elder", "The Antlered Elder"), ("hollow_signal", "The Hollow Signal"), ("furnace_saint", "The Furnace Saint") }) Bosses.Add(new Boss { Name = name, Model = m, Realm = Realms[Bosses.Count] });
            foreach (var (realm, ids) in Older) foreach (var id in ids.Split(' ')) if (EnemyDef.Defaults.ContainsKey(id)) Homes[realm].Add(id);
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim(); if (line == "" || line[0] == '#') continue; var p = line.Split('|'); if (p.Length < 12) continue; string id = p[0], realm = p[3];
                if (p[2] == "X") { Bosses.Add(new Boss { Name = p[1], Model = id, Realm = realm, Element = p[11] }); continue; }
                if (!Homes.TryGetValue(realm, out var home)) continue; if (!home.Contains(id)) home.Add(id);
                if (EnemyDef.Defaults.TryGetValue(id, out var known)) known.Model = id; else EnemyDef.Defaults[id] = Make(id, p[1], p[2][0], p[4], p[10], p[11]);
            }
        }

        /// <summary>Numbers from the role, moved a little by the body and the name, so no two are quite the same.</summary>
        static EnemyDef Make(string id, string name, char role, string build, string weapon, string element)
        {
            int h = 17; foreach (var c in id) h = (h * 31 + c) & 0x7fffffff; float Vary(int k) => 0.88f + ((h >> k) & 15) / 15f * 0.24f;
            var d = role switch
            {
                'S' => new EnemyDef { Role = EnemyRole.Swarm, Health = 20f, Armor = 6f, Poise = 6f, MoveSpeed = 4.4f, Damage = 5f, Windup = 0.42f, Mass = 0.65f, Xp = 5f, Height = 1.2f, Fallback = "goblin" },
                'R' => new EnemyDef { Role = EnemyRole.Ranged, Health = 31f, Armor = 8f, Poise = 16f, MoveSpeed = 3.3f, AttackRange = 11f, KeepDistance = 7f, Damage = 9f, Windup = 0.85f, AttackCooldown = 2f, Xp = 12f, Height = 1.85f, Fallback = "archer" },
                'B' => new EnemyDef { Role = EnemyRole.Brute, Health = 175f, Armor = 45f, Poise = 105f, Mass = 5f, MoveSpeed = 2.5f, AttackRange = 2.8f, Damage = 23f, Windup = 1.05f, Force = 10f, Xp = 40f, Height = 2.8f, Fallback = "ghoul" },
                _ => new EnemyDef { Role = EnemyRole.Melee, Health = 44f, Armor = 14f, Poise = 22f, MoveSpeed = 3.5f, Damage = 10f, Xp = 11f, Height = 1.9f, Fallback = "husk" },
            };
            d.Id = id; d.Name = name; d.Weapon = weapon; d.Health = (float)Math.Round(d.Health * Vary(0)); d.Damage = (float)Math.Round(d.Damage * Vary(4), 1); d.MoveSpeed = (float)Math.Round(d.MoveSpeed * Vary(8), 2); d.Height *= 0.94f + ((h >> 12) & 7) / 7f * 0.12f;
            if (build == "tall") d.Height *= 1.12f; if (build == "hulk") { d.Height *= 1.1f; d.Health = (float)Math.Round(d.Health * 1.15f); } if (build == "thin") { d.MoveSpeed *= 1.1f; d.Health = (float)Math.Round(d.Health * 0.88f); }
            if (weapon is "spear" or "scythe" && role != 'R') d.AttackRange += 0.5f; if (weapon is "dagger") d.AttackCooldown *= 0.85f; if (weapon == "hammer") d.Force *= 1.3f;
            switch (element) { case "fire": d.HitType = DamageType.Fire; d.HitBurnDps = 3f; break; case "cold": d.HitType = DamageType.Cold; d.HitChill = 0.35f; break; case "poison": d.HitType = DamageType.Poison; d.HitPoisonDps = 3f; break; }
            return d;
        }

        /// <summary>Another monster of the same kind (swarm, melee, ...) that lives in this realm. The same salt gives the same one during a game.</summary>
        public static string Pick(string realm, string id, int salt)
        {
            if (!EnemyDef.Defaults.TryGetValue(id, out var d) || !Homes.TryGetValue(realm, out var home)) return id; var like = home.Where(x => EnemyDef.Defaults[x].Role == d.Role).ToList(); if (like.Count == 0) return id;
            uint n = (uint)(Seed * 73856093 ^ salt * 19349663); n ^= n >> 13; n *= 0x5bd1e995; n ^= n >> 15; return like[(int)(n % (uint)like.Count)];
        }
        /// <summary>One boss for each depth: five realms, four bosses each, then again.</summary>
        public static Boss BossAt(int depth)
        {
            if (Bosses.Count == 0) return new Boss { Name = "The Ashen Abbot", Model = "ashen_abbot" }; int r = (depth - 1) % Realms.Length; var here = Bosses.Where(b => b.Realm == Realms[r]).ToList(); return here[(depth - 1) / Realms.Length % here.Count];
        }
    }
}
