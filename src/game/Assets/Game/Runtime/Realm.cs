using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The five worlds of MasimousII as floors of the dungeon: crypt, frost, elder wood, rift and brass, then again and harder.
    /// A realm changes light, stone, water, fire, weather, growth on the walls, monsters, their element, loot and the boss.
    /// </summary>
    public sealed class Realm
    {
        public string Key = "", Name = "", Boss = "", Merchant = "", Place = ""; public Color Sky, Fog, Flame, Stone, Grade = Color.white, Mob, Deep, Water, Hot, Crust; public float Blend = 0.7f, Tint = 0.5f; public Drift Air; public DamageType Element; public string BossElement = "fire"; public Dictionary<string, string> Swap = new Dictionary<string, string>();
        public enum Drift { None, Snow, Spores, Rift, Embers }
        static readonly Realm[] All =
        {
            new Realm { Key = "", Name = "The Drowned Halls", Boss = "The Ashen Abbot", Blend = 0f, Tint = 0f, Flame = new Color(1f, 0.55f, 0.15f) },
            new Realm { Key = "frost", Name = "The Frozen Halls", Boss = "The Rime Abbess", Merchant = "Torvik the Carver", Place = "Torvik", Sky = new Color(0.34f, 0.46f, 0.62f), Fog = new Color(0.05f, 0.075f, 0.11f), Flame = new Color(0.35f, 0.75f, 1f), Stone = new Color(0.72f, 0.86f, 1f), Grade = new Color(0.9f, 0.97f, 1.06f), Mob = new Color(0.55f, 0.78f, 1f), Deep = new Color(0.12f, 0.3f, 0.42f, 0.9f), Water = new Color(0.22f, 0.45f, 0.58f), Hot = new Color(0.5f, 2.6f, 5f), Crust = new Color(0.04f, 0.09f, 0.14f), Air = Drift.Snow, Element = DamageType.Cold, BossElement = "ice",
                Swap = { ["husk"] = "frost_revenant", ["imp"] = "bone_crawler", ["ash_cinder"] = "archer", ["ember_wraith"] = "archer", ["bog_troll"] = "brute" } },
            new Realm { Key = "elder", Name = "The Rooted Halls", Boss = "The Antlered Elder", Merchant = "Kesh the Tracker", Place = "Kesh", Sky = new Color(0.42f, 0.6f, 0.34f), Fog = new Color(0.028f, 0.05f, 0.025f), Flame = new Color(0.65f, 1f, 0.25f), Stone = new Color(0.62f, 0.8f, 0.45f), Grade = new Color(0.98f, 1.04f, 0.9f), Mob = new Color(0.6f, 0.85f, 0.4f), Deep = new Color(0.05f, 0.12f, 0.03f, 0.85f), Water = new Color(0.25f, 0.42f, 0.12f), Hot = new Color(1.6f, 4f, 0.4f), Crust = new Color(0.03f, 0.06f, 0.015f), Air = Drift.Spores, Element = DamageType.Poison, BossElement = "earth",
                Swap = { ["thrall"] = "mire_lurker", ["husk"] = "ghoul", ["archer"] = "watcher", ["ash_cinder"] = "watcher", ["ember_wraith"] = "watcher", ["cyclops"] = "bog_troll" } },
            new Realm { Key = "rift", Name = "The Rift Halls", Boss = "The Hollow Signal", Merchant = "Unit Q-7", Place = "Q-7", Sky = new Color(0.52f, 0.34f, 0.8f), Fog = new Color(0.045f, 0.015f, 0.085f), Flame = new Color(1f, 0.25f, 0.95f), Stone = new Color(0.62f, 0.5f, 0.95f), Grade = new Color(1.02f, 0.94f, 1.08f), Mob = new Color(0.75f, 0.45f, 1f), Deep = new Color(0.06f, 0.01f, 0.14f, 0.9f), Water = new Color(0.16f, 0.45f, 0.6f), Hot = new Color(4.5f, 0.6f, 5f), Crust = new Color(0.03f, 0.01f, 0.07f), Air = Drift.Rift, Element = DamageType.Lightning, BossElement = "energy",
                Swap = { ["husk"] = "tome_horror", ["bone_crawler"] = "imp", ["archer"] = "ember_wraith", ["bog_troll"] = "flayed_one" } },
            new Realm { Key = "brass", Name = "The Brass Halls", Boss = "The Furnace Saint", Merchant = "Tinker Bram", Place = "Bram", Sky = new Color(0.62f, 0.44f, 0.26f), Fog = new Color(0.07f, 0.04f, 0.018f), Flame = new Color(1f, 0.72f, 0.25f), Stone = new Color(1f, 0.74f, 0.42f), Grade = new Color(1.06f, 0.98f, 0.86f), Mob = new Color(0.95f, 0.65f, 0.3f), Deep = new Color(0.1f, 0.05f, 0.01f, 0.92f), Water = new Color(0.34f, 0.2f, 0.07f), Hot = new Color(7f, 2.6f, 0.4f), Crust = new Color(0.07f, 0.035f, 0.015f), Air = Drift.Embers, Element = DamageType.Fire, BossElement = "fire",
                Swap = { ["husk"] = "flayed_one", ["watcher"] = "ash_cinder", ["archer"] = "ash_cinder", ["mire_lurker"] = "imp" } }
        };
        static readonly string[] _rooms = { "The Last Candle", "Ossuary Hall", "The Flooded Cistern", "The Burnt Library", "The Drowned Forge", "The King's Vault", "The Drowned Crypt", "The Catacombs", "The Great Nave", "The Sunken Gaol", "The Brood Pit" };
        static readonly string[][] _names = { null, new[] { "The Last Candle", "Hall of Frozen Kin", "The Ice Cistern", "The Rime Archive", "The Cold Forge", "The Mammoth Vault", "The White Crypt", "The Snow Graves", "The Hall of Hoarfrost", "The Ice Gaol", "The Wolf Den" }, new[] { "The Last Candle", "The Bone Garden", "The Green Well", "The Rooted Archive", "The Amber Forge", "The Antler Vault", "The Heartwood", "The Root Graves", "The Green Cathedral", "The Thorn Cages", "The Spore Nest" }, new[] { "The Last Candle", "Hall of Echoes", "The Mirror Basin", "The Unwritten Archive", "The Plasma Forge", "The Silent Vault", "The Signal Core", "The Unborn Graves", "The Hall Without Sky", "The Static Cells", "The Star Hatchery" }, new[] { "The Last Candle", "Hall of Pistons", "The Oil Cistern", "The Punchcard Archive", "The Great Furnace", "The Mint", "The Clockwork Chapel", "The Scrap Graves", "The Engine Cathedral", "The Gear Cells", "The Mite Works" } };
        /// <summary>The name a room has on this floor.</summary>
        public static string Room(string t) { int i = System.Array.IndexOf(_rooms, t); return i < 0 || _names[Index] == null ? t : _names[Index][i]; }
        /// <summary>Two floor plans: odd floors use Dungeon, even floors Dungeon2.</summary>
        public static string Scene => !HardRun.On && CryptRoom.Depth % 2 == 0 ? "Dungeon2" : "Dungeon";
        static float Floor => HardRun.On ? HardRun.Wave / 5f : CryptRoom.Depth - 1;
        public static int Index => HardRun.On ? 3 : (CryptRoom.Depth - 1) % All.Length; public static Realm Now => All[Index]; public static string Title => CryptRoom.Depth == 1 ? Now.Name : $"{Now.Name}, depth {CryptRoom.Depth}"; /// <summary>Who stands here instead: the realm's own swap first, then another of the same kind that lives in these halls (same salt = same monster).</summary>
        public static string Who(string id, int salt = -1) { if (Now.Swap.TryGetValue(id, out var s)) id = s; return salt < 0 || HardRun.On ? id : Bestiary.Pick(Bestiary.Realms[Index], id, salt + CryptRoom.Depth * 1009); }
        /// <summary>Difficulty: enemies grow with the floor and a little with the hero.</summary>
        public static float Health => Settings.Hard switch { 0 => 1f, 2 => 2.2f, 3 => 3f, _ => 1.7f } * (1f + 0.65f * Floor) * (1f + 0.05f * ((PlayerController.Instance?.Progress.Level ?? 1) - 1));
        public static float Damage => Settings.Hard switch { 0 => 1f, 2 => 3f, 3 => 4f, _ => 2.2f } * (1f + 0.4f * Floor) * (1f + 0.025f * ((PlayerController.Instance?.Progress.Level ?? 1) - 1));
    }
}
