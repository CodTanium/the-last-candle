using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>
    /// Where every quest wants the hero to go. One quest is followed at a time (click it in the tracker, on the map or with a person);
    /// Now gives its next step: the words, the map it is on, and the point in THIS map to walk to (the goal itself, or the door to the next map).
    /// The minimap, the map (M), the marker in the world, the tracker and autorun all read from here, so they can never disagree.
    /// </summary>
    public static class Guide
    {
        public struct Step
        {
            public QuestDef Quest; public string Text, Map, Hint; /// <summary>The point in this map to walk to. Null = nobody knows (another floor, or everything is done).</summary>
            public Vector3? At; /// <summary>True: At is the goal itself. False: At is the door on the way to it.</summary>
            public bool Here; public WorldGate Gate; public CandlePortal Portal; public Curio Door; public Npc Who;
        }

        // ---------------------------------------------------------------- maps and the roads between them
        public static readonly string[] Maps = { "Village", "Dungeon", "Fortress", "Jungle", "Submarine", "Arena", "Colosseum" };
        public static string MapName(string m) => m switch { "Village" => "Candlepeak", "Dungeon" => "The Drowned Halls", "Fortress" => "Cinderhold", "Jungle" => "The Drowned Green", "Submarine" => "The Iron Wreck", "Arena" => "The Arena", "Colosseum" => "The Colosseum", _ => m };
        public static string Map { get { var s = SceneManager.GetActiveScene().name; return s.StartsWith("Dungeon") ? "Dungeon" : s; } }
        static string Up(string m) => m == "Submarine" ? "Jungle" : m == "Village" ? "" : "Village";
        /// <summary>The next map on the way from one map to another (every road goes through the village, the wreck lies in the jungle).</summary>
        public static string Next(string from, string to) { if (from == to) return to; for (var m = to; m != ""; m = Up(m)) if (Up(m) == from) return m; return Up(from); }

        // ---------------------------------------------------------------- people
        static readonly string[] Below = { "ilse", "brenn", "odile", "vey", "corin", "torin", "maelis", "dunstan" };
        static readonly Dictionary<string, string> Far0 = new Dictionary<string, string> { ["The Ember Bridge"] = "Fortress", ["The Outer Ward"] = "Fortress", ["The Hall of Scales"] = "Fortress", ["The Beast Pens"] = "Fortress", ["The Long Water"] = "Jungle" };
        public static string HomeOf(string npc) => npc == "dragon" ? "Fortress" : System.Array.IndexOf(Below, npc) >= 0 ? "Dungeon" : "Village";
        public static string NameOf(string npc) { var n = Npc.All.Find(x => x.Id == npc); if (n != null) return n.DisplayName; var p = People.Get(npc); return p != null ? p.Name : npc == "" ? "" : char.ToUpper(npc[0]) + npc.Substring(1); }

        // ---------------------------------------------------------------- which quest
        static readonly string[] Main = { "way_down", "first_light", "two_seals", "the_abbot" };
        static string _focus = ""; public static string FocusId => Focus?.Id ?? ""; /// <summary>A place the player chose on the map. It comes before the quest until the hero has been there.</summary>
        public static Vector3? Pin; public static string PinName = "", PinMap = "";
        public static void Follow(string id) { _focus = id ?? ""; Pin = null; _at = -9f; }
        public static void SetPin(Vector3 p, string name) { Pin = p; PinName = name; PinMap = Map; _at = -9f; }
        public static void Reset() { _focus = ""; Pin = null; AutoRun.Stop(""); _at = -9f; }

        /// <summary>The quest that is followed: the chosen one, else the main story, else any open one, else the next one that can be started.</summary>
        public static QuestDef Focus
        {
            get
            {
                var l = QuestBook.Log; if (l == null) return null; bool Live(string id) => l.Defs.ContainsKey(id) && l.Get(id) is QuestState.Active or QuestState.ReadyToTurnIn;
                if (_focus != "" && l.Defs.TryGetValue(_focus, out var f) && l.Get(_focus) != QuestState.Done) return f;
                foreach (var id in Main) if (Live(id)) return l.Defs[id]; var any = l.Active.FirstOrDefault(); if (any != null) return any;
                foreach (var id in Main) if (l.CanStart(id)) return l.Defs[id]; return l.Defs.Values.FirstOrDefault(d => l.CanStart(d.Id));
            }
        }

        static Step _now; static float _at = -9f; static int _frame = -1;
        /// <summary>The next step of the followed quest (looked up four times a second, not every frame).</summary>
        public static Step Now { get { if (Time.unscaledTime - _at > 0.25f || _at > Time.unscaledTime) { _at = Time.unscaledTime; _now = Find(); } return _now; } }
        public static void Refresh() => _at = -9f;

        static Step Find()
        {
            var pc = PlayerController.Instance;
            if (Pin is Vector3 p) { if (PinMap != Map || pc != null && (pc.transform.position - p).WithY(0).magnitude < 3f && Mathf.Abs(pc.transform.position.y - p.y) < 3f) { Pin = null; } else return new Step { Text = PinName, Map = Map, At = p, Here = true, Hint = "" }; }
            var q = Focus; return q == null ? default : For(q);
        }

        /// <summary>The next step of any quest, also one that is not started yet.</summary>
        public static Step For(QuestDef q)
        {
            var l = QuestBook.Log; var s = new Step { Quest = q, Hint = "" }; if (l == null) return s; var st = l.Get(q.Id);
            if (st == QuestState.Done) { s.Text = "Done"; s.Map = Map; return s; }
            if (st == QuestState.Available)
            {   // locked: help with the quest that has to come first
                if (!l.CanStart(q.Id) && l.Defs.TryGetValue(q.Requires, out var first)) { var b = For(first); b.Quest = q; b.Hint = "First finish: " + first.Title; return b; }
                return Person(s, q.Giver, "Speak with " + NameOf(q.Giver));
            }
            if (st == QuestState.ReadyToTurnIn) { var to = q.TurnIn == "" ? q.Giver : q.TurnIn; return Person(s, to, "Go back to " + NameOf(to)); }
            // the nearest open goal in this map first, then the others
            Step? best = null; float near = 1e9f; var hero = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            foreach (var o in q.Objectives) { if (o.Complete) continue; var g = Goal(new Step { Quest = q, Hint = "" }, o); float d = g.At is Vector3 a ? (a - hero).sqrMagnitude + (g.Here ? 0f : 1e6f) : 1e8f; if (d < near) { near = d; best = g; } }
            return best ?? s;
        }

        static Step Person(Step s, string id, string text) { s.Text = text; var n = Npc.All.Find(x => x.Id == id); if (n != null) { s.Map = Map; s.Who = n; s.At = n.transform.position; s.Here = true; return s; } return Away(s, HomeOf(id)); }

        static Step Goal(Step s, Objective o)
        {
            var pc = PlayerController.Instance; var me = pc != null ? pc.transform.position : Vector3.zero; s.Text = o.Need > 1 ? $"{o.Text} ({o.Have}/{o.Need})" : o.Text; var t = o.Target;
            Step At(Vector3 p) { s.Map = Map; s.At = p; s.Here = true; return s; }
            Step Near<T>(string map, IEnumerable<T> all, string none) where T : Component { if (Map != map) return Away(s, map); var x = all.OrderBy(c => (c.transform.position - me).sqrMagnitude).FirstOrDefault(); if (x != null) return At(x.transform.position); s.Map = map; s.Hint = none; return s; }
            if (o.Kind == ObjectiveKind.Talk) return Person(s, t, s.Text);
            if (t.StartsWith("gate_")) return Near("Village", WorldGate.All.Where(g => "gate_" + g.Key == t), "");
            if (t == "village_chest") return Near("Village", Object.FindObjectsByType<LootChest>(FindObjectsSortMode.None).Where(c => c.Key.StartsWith("peak_") && !LootChest.Taken.Contains(c.Key)), "Every chest here is open");
            if (t == "remnant") return Near("Fortress", Remnant.All.Where(r => !r.Quiet && !r.Read), "Every page here is read");
            if (t is "salvage" or "make" or "rank") { if (Map is not ("Village" or "Dungeon")) return Away(s, "Village"); s.Hint = "At the anvil"; return Near(Map, Station.All.Where(a => a.Kind == "anvil"), ""); }
            // halls: rooms, seals, the keeper and "anything dead"
            if (Far0.TryGetValue(t, out var there)) return Near(there, RoomZone.All.Where(r => r.Title == t), "");
            if (t == "arena") { if (Map == "Arena") { if (Arena.Current != null && Arena.Current.Resting && Arena.Current.Tolla != null) { s.Hint = "Tell Tolla you are ready"; return At(Arena.Current.Tolla.transform.position); } return Hunt(s, me); } return Near("Village", ArenaKeeper.All, ""); }
            if (t == "colosseum") { if (Map != "Colosseum") return Away(s, "Colosseum"); var co = Colosseum.Current; if (co != null && co.Resting && co.Gong != null) { s.Hint = "Strike the gong when you are ready"; return At(co.Gong.position); } return Hunt(s, me); }
            if (t == "remnant_page") { var page = Remnant.All.Where(r => !r.Quiet && !r.Read).OrderBy(r => (r.transform.position - me).sqrMagnitude).FirstOrDefault(); if (page != null) return At(page.transform.position); s.Hint = "The dead of the Ninth Lantern left most of them"; return Map == "Fortress" ? s : Away(s, "Fortress"); }
            if (t is "elite" or "combo" or "parry" or "cast" || t == "boss" && Map != "Dungeon") { if (RoomZone.All.Any(r => !r.Quiet && r.Packs.Count > 0)) return Hunt(s, me); if (Map != "Dungeon") return Away(s, "Dungeon"); s.Map = Map; s.Hint = "It is quiet here. Take the portal to a deeper floor"; return s; }
            if (t == "boss") t = "crypt_abbot";
            if (Map != "Dungeon") { if (t == "*" && RoomZone.All.Any(r => !r.Quiet && r.Packs.Count > 0)) return Hunt(s, me); return Away(s, "Dungeon"); }
            if (t == "seal" || t == "crypt_abbot" && DungeonRun.Current != null && DungeonRun.Current.Seals < DungeonRun.Current.SealsNeeded) { if (t != "seal") s.Hint = "Break both seals first, then the crypt opens"; return Near("Dungeon", RoomZone.All.Where(r => r.HasSeal && !r.SealBroken), "Both seals are broken"); }
            if (t == "crypt_abbot") { if (Hud.Boss != null && Hud.Boss.Actor.Alive) return At(Hud.Boss.transform.position); return Near("Dungeon", RoomZone.All.Where(r => r.Title == "The Drowned Crypt"), ""); }
            if (t == "*") return Hunt(s, me);
            return Near("Dungeon", RoomZone.All.Where(r => r.Title == t), "This hall is not on this floor. Go to floor " + (CryptRoom.Depth % 2 == 0 ? "1" : "2"));
        }

        static Step Hunt(Step s, Vector3 me)
        {
            s.Map = Map; s.Here = true; EnemyBrain best = null; float d = 900f; foreach (var e in RoomZone.All.SelectMany(r => r.Alive).Concat(Arena.Current != null ? Arena.Current.Alive : Colosseum.Current != null ? Colosseum.Current.Alive : new List<EnemyBrain>())) if (e != null && (e.transform.position - me).sqrMagnitude is var f && f < d) { d = f; best = e; }
            if (best != null) { s.At = best.transform.position; return s; } var room = RoomZone.All.Where(r => !r.Quiet && r.Packs.Count > 0).OrderBy(r => (r.transform.position - me).sqrMagnitude).FirstOrDefault(); if (room != null) s.At = room.transform.position; else s.Hint = "It is quiet here"; return s;
        }

        /// <summary>The goal is on another map: point at the door that leads there.</summary>
        public static Step Away(Step s, string map)
        {
            s.Map = map; s.Here = false; var next = Next(Map, map); string way = "Go to " + MapName(map); bool To(string scene) => scene != "" && (scene == next || next == "Dungeon" && scene.StartsWith("Dungeon")); var me = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            var g = WorldGate.All.Where(x => To(x.Scene)).OrderBy(x => (x.transform.position - me).sqrMagnitude).FirstOrDefault(); if (g != null) { s.Gate = g; s.At = g.transform.position; s.Hint = way; return s; }
            var c = CandlePortal.All.Where(x => To(x.Scene)).OrderBy(x => x.Lit ? 0 : 1).ThenBy(x => x.Depth).FirstOrDefault(); if (c != null) { s.Portal = c; s.At = c.transform.position; s.Hint = c.Lit ? way : "Wake " + c.Title + ": one candle coin on each stone"; return s; }
            var d = Curio.All.Where(x => x.Kind == "door" && To(x.Text)).OrderBy(x => (x.transform.position - me).sqrMagnitude).FirstOrDefault(); if (d != null) { s.Door = d; s.At = d.transform.position; s.Hint = way; } else s.Hint = way; return s;
        }

        // ---------------------------------------------------------------- the road to it
        static readonly NavMeshPath _path = new NavMeshPath(); static readonly List<Vector3> _road = new List<Vector3>(); static float _roadAt = -9f; static Vector3 _roadTo;
        /// <summary>The corners of the walk from the hero to the goal (empty when there is none). Counted once a second.</summary>
        public static List<Vector3> Road
        {
            get
            {
                var pc = PlayerController.Instance; if (pc == null || Now.At is not Vector3 to) { _road.Clear(); return _road; } if (Time.unscaledTime - _roadAt < 1f && _roadAt <= Time.unscaledTime && (to - _roadTo).sqrMagnitude < 1f) return _road; _roadAt = Time.unscaledTime; _roadTo = to; _road.Clear();
                if (Ground(to, out var end) && NavMesh.SamplePosition(pc.transform.position, out var a, 3f, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, end, NavMesh.AllAreas, _path) && _path.status != NavMeshPathStatus.PathInvalid) _road.AddRange(_path.corners); return _road;
            }
        }
        /// <summary>Metres to walk; straight when there is no road.</summary>
        public static float Far { get { var pc = PlayerController.Instance; if (pc == null || Now.At is not Vector3 to) return 0f; var r = Road; var at = pc.transform.position; if (r.Count < 2) return (to - at).WithY(0).magnitude; float d = (r[1] - at).magnitude; for (int i = 2; i < r.Count; i++) d += (r[i] - r[i - 1]).magnitude; return d + (to - r[r.Count - 1]).WithY(0).magnitude; } }
        /// <summary>The nearest floor to walk on (people stand in stalls, gates in walls).</summary>
        public static bool Ground(Vector3 p, out Vector3 at) { foreach (var r in new[] { 1f, 2.5f, 5f, 9f }) if (NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas)) { at = h.position; return true; } at = p; return false; }
    }
}
