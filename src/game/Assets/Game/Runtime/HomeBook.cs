using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The rented floors of the hero: rent, what stands where, colours, and the things in store. The rent is paid by the day; who cannot pay for three days finds the door shut, but nothing is lost. A well filled home makes the hero rested.</summary>
    public sealed class HomeBook : MonoBehaviour
    {
        public sealed class Item { public string Id = ""; public float X, Y, Z, Yaw; }
        public sealed class Lease { public string Key = "", Floor = "", Wall = ""; public int Light, Owed; public readonly List<Item> Things = new List<Item>(); /// <summary>Three days not paid.</summary>
            public bool Shut => Owed >= 3; /// <summary>How much of a home it is, 0..100: many different things count more than ten times the same.</summary>
            public int Comfort => Mathf.Min(100, Things.Select(t => t.Id).Distinct().Count() * 5 + Things.Count + (Floor != "" ? 4 : 0) + (Wall != "" ? 4 : 0)); }
        public static readonly List<Lease> Leases = new List<Lease>(); public static readonly Dictionary<string, int> Store = new Dictionary<string, int>(); static int _day = -1; static float _rested; static string _in = "";
        public static readonly (string name, Color c, float power)[] Lights = { ("Candle light", new Color(1f, 0.70f, 0.38f), 18f), ("Daylight", new Color(1f, 0.95f, 0.86f), 24f), ("Moonlight", new Color(0.5f, 0.68f, 1f), 18f), ("Ember", new Color(1f, 0.38f, 0.16f), 18f), ("Glow worm", new Color(0.45f, 1f, 0.62f), 16f), ("Rose", new Color(1f, 0.5f, 0.72f), 16f), ("Almost dark", new Color(1f, 0.68f, 0.36f), 7f) };
        public static Lease Of(string key) => Leases.Find(l => l.Key == key); static Backpack Bag => PlayerController.Instance != null ? PlayerController.Instance.Bag : null; static void All() { foreach (var f in RentFloor.All) f.Refresh(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() { Leases.Clear(); Store.Clear(); _day = -1; _rested = 0; _in = ""; }

        public static bool Rent(RentFloor f) { var b = Bag; if (b == null || f == null || Of(f.Key) != null || b.Ashes < f.Rent) return false; b.Ashes -= f.Rent; b.Touch(); Leases.Add(new Lease { Key = f.Key }); f.Refresh(); Sfx.Play("key", f.transform.position, 0.9f); QuestBook.Event(ObjectiveKind.Reach, "home"); return true; }
        /// <summary>Gives the floor back; every thing goes into the store.</summary>
        public static void Leave(RentFloor f) { var l = Of(f.Key); if (l == null) return; foreach (var t in l.Things) Put(t.Id, 1); Leases.Remove(l); f.Refresh(); }
        public static int Debt(Lease l, RentFloor f) => l.Owed * f.Rent; public static bool PayDebt(RentFloor f) { var l = Of(f.Key); var b = Bag; if (l == null || b == null || b.Ashes < Debt(l, f)) return false; b.Ashes -= Debt(l, f); l.Owed = 0; b.Touch(); f.Refresh(); return true; }
        public static int Have(string id) => Store.TryGetValue(id, out var n) ? n : 0; public static void Put(string id, int n) { n += Have(id); if (n <= 0) Store.Remove(id); else Store[id] = n; }
        /// <summary>One piece out of the store, or a new one for ashes.</summary>
        public static bool Get(string id) { if (Have(id) > 0) { Put(id, -1); return true; } var d = DecorSet.Get(id); var b = Bag; if (d == null || b == null || b.Ashes < d.Price) return false; b.Ashes -= d.Price; b.Touch(); return true; }
        public static bool Sell(string id) { var d = DecorSet.Get(id); if (d == null || Have(id) <= 0) return false; Put(id, -1); Bag.Ashes += Mathf.Max(1, d.Price / 2); Bag.Touch(); return true; }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || Title.Open || !Year.Here) return; if (_day < 0) _day = Year.Turned; if (_day != Year.Turned) { _day = Year.Turned; NewDay(); }
            var f = RentFloor.Now; string now = f != null && f.Lease != null && !f.Lease.Shut ? f.Key : ""; if (now != _in) { _in = now; if (now != "") Hud.Toast($"Your home. Comfort {f.Lease.Comfort}"); } if (now != "" && Time.time > _rested && pc.Power != null) { int c = f.Lease.Comfort; if (c >= 10) { _rested = Time.time + 60f; pc.Power.Boost("def", 4f + c * 0.16f, 900f, "Rested", "rm_shieldSmall"); pc.Power.Boost("regen", 0.5f + c * 0.035f, 900f, "Slept well", "rm_heart"); pc.Actor.Health.Heal(9999f); } }
        }
        public static void NewDay()
        {
            foreach (var l in Leases) { var f = RentFloor.All.Find(x => x.Key == l.Key); if (f == null || Bag == null) continue; if (Bag.Ashes >= f.Rent) { Bag.Ashes -= f.Rent; Tidings.News($"Rent paid: {f.Title}, {f.Rent} ashes"); } else { l.Owed++; Hud.Toast(l.Shut ? $"{f.Title} is shut until the rent is paid. Your things are safe." : $"No ashes for the rent of {f.Title}. Day {l.Owed} of 3."); if (l.Shut) f.Refresh(); } } Bag?.Touch();
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture); static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0f;
        public static IEnumerable<string> Lines() { foreach (var l in Leases) { yield return $"hm|r|{l.Key}|{l.Floor}|{l.Wall}|{l.Light}|{l.Owed}"; foreach (var t in l.Things) yield return $"hm|o|{l.Key}|{t.Id}|{N(t.X)}|{N(t.Y)}|{N(t.Z)}|{N(t.Yaw)}"; } foreach (var s in Store) yield return $"hm|s|{s.Key}|{s.Value}"; }
        public static void Load(IEnumerable<string> lines)
        {
            Leases.Clear(); Store.Clear(); _day = -1; foreach (var line in lines) { if (!line.StartsWith("hm|")) continue; var p = line.Split('|'); if (p[1] == "r" && p.Length >= 7) Leases.Add(new Lease { Key = p[2], Floor = p[3], Wall = p[4], Light = (int)F(p[5]), Owed = (int)F(p[6]) }); else if (p[1] == "o" && p.Length >= 8) Of(p[2])?.Things.Add(new Item { Id = p[3], X = F(p[4]), Y = F(p[5]), Z = F(p[6]), Yaw = F(p[7]) }); else if (p[1] == "s" && p.Length >= 4) Store[p[2]] = (int)F(p[3]); } All();
        }
    }
}
