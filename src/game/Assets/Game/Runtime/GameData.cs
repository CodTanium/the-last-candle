using System;
using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Data-driven tuning (guide 26.5): Resources/Data/enemies.json and warden.json override the Core defaults.
    /// Edit the JSON to tune feel without code; missing files or bad JSON fall back to the defaults (logged).
    /// The JSON is generated from the defaults by tests/CoreTests ("dotnet run -- export"), so both start identical.
    /// </summary>
    public static class GameData
    {
        [Serializable] public sealed class EnemyFile { public EnemyDef[] Enemies = new EnemyDef[0]; }
        [Serializable] public sealed class AbilityFile { public AbilityDef[] Abilities = new AbilityDef[0]; }

        [Serializable] public sealed class ItemFile { public ItemDef[] items = new ItemDef[0]; public SetDef[] sets = new SetDef[0]; }
        [Serializable] public sealed class BuyRule { public string what = ""; public float rate; }
        [Serializable] public sealed class Merchant { public string name = ""; public float markup = 2f; public string[] sells = new string[0]; public BuyRule[] buys = new BuyRule[0]; }
        [Serializable] public sealed class MerchantFile { public Merchant[] merchants = new Merchant[0]; }
        public static Merchant[] Merchants = new Merchant[0];
        static Dictionary<string, AbilityDef> _abilities;
        static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _abilities = new Dictionary<string, AbilityDef>();
            var it = Resources.Load<TextAsset>("Data/items"); if (it != null) { var f = JsonUtility.FromJson<ItemFile>(it.text); ItemDb.Fill(f.items.Concat(Farming.Items()), f.sets); }
            var mm = Resources.Load<TextAsset>("Data/merchants"); if (mm != null) Merchants = JsonUtility.FromJson<MerchantFile>(mm.text).merchants;
            try
            {
                var e = Resources.Load<TextAsset>("Data/enemies");
                if (e != null) foreach (var d in JsonUtility.FromJson<EnemyFile>(e.text).Enemies) if (!string.IsNullOrEmpty(d.Id)) EnemyDef.Defaults[d.Id] = d;
                var w = Resources.Load<TextAsset>("Data/warden");
                if (w != null) foreach (var a in JsonUtility.FromJson<AbilityFile>(w.text).Abilities) if (!string.IsNullOrEmpty(a.Id)) _abilities[a.Id] = a;
                var bt = Resources.Load<TextAsset>("Data/bestiary"); if (bt != null) Bestiary.Load(bt.text);
                foreach (var (id, m) in new[] { ("thrall", "bone_thrall"), ("mire_lurker", "bone_thrall"), ("grave_knight", "grave_knight"), ("bone_hexer", "bone_hexer"), ("husk", "hollow_husk"), ("archer", "gloam_archer"), ("warden_of_ash", "ashen_abbot") }) if (EnemyDef.Defaults.TryGetValue(id, out var od)) { od.Model = m; if (od.Fallback == "") od.Fallback = id is "husk" or "archer" or "warden_of_ash" ? id : "thrall"; }
                Debug.Log($"[game] data loaded: {EnemyDef.Defaults.Count} enemies, {_abilities.Count} abilities");
            }
            catch (Exception ex) { Debug.LogWarning("[game] data load failed, using defaults: " + ex.Message); }
        }

        public static AbilityDef Ability(string id, Func<AbilityDef> fallback)
        {
            Load();
            return _abilities.TryGetValue(id, out var a) ? a : fallback();
        }
    }
}
