using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The map (M). Left: this area, or the painted world with a waypoint for every map. Right: the quest log, by quest line, with what to do now, where it is, and the buttons Follow and Autorun.
    /// Click a stone to travel there, a person or gate to go there. Wheel = nearer, drag = move the picture.
    /// </summary>
    public sealed class Atlas : MonoBehaviour
    {
        static Atlas _i; public static bool Open { get; private set; } static bool _world; float _zoom = 1f; Vector2 _drag; Vector2 _scroll; string _pick = ""; Texture2D _paint; bool _late;
        public static void Ensure() { if (_i == null) _i = new GameObject("Atlas").AddComponent<Atlas>(); }
        public static void Show(bool world = false) { Ensure(); Open = true; _world = world || DungeonMap.Current == null; _i._zoom = 1f; _i._drag = Vector2.zero; _i._pick = Guide.FocusId; Sfx.Play("ui", Vector3.zero, 0.5f, 0.8f); }
        public static void Hide() => Open = false; void OnDestroy() { if (_i == this) { _i = null; Open = false; } }
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; bool key = kb != null && !Pad.Typing && kb.mKey.wasPressedThisFrame || Pad.Map; if (Open && (key || Pad.Back || BackpackUi.Open || Npc.Talking != null)) { Hide(); return; } if (key && !Hud.PanelOpen && !PauseMenu.Open && !Title.Open && Npc.Talking == null && Remnant.Open == null && QuestBook.Log != null && FindFirstObjectByType<Minimap>() == null) Show();
        }

        // ---------------------------------------------------------------- the quest lines
        public static readonly (string name, string[] ids)[] Lines =
        {
            ("The last candle", new[] { "way_down", "first_light", "two_seals", "the_abbot" }), ("The Ninth Lantern", new[] { "rurik_oath", "ninth_lantern" }), ("The gates", new[] { "four_doors", "beast_pens" }), ("The last of nine", new[] { "ninth_cup" }),
            ("People of Candlepeak", new[] { "old_places", "kind_word", "thin_pack", "picture_book", "hald_keg" }), ("People of the refuge", new[] { "cistern", "vault", "quiet_graves", "inside_lock", "warm_eggs", "singing_steel" })
        };
        /// <summary>The quests before and after this one, in order (only itself = no chain).</summary>
        public static List<QuestDef> Chain(QuestDef q)
        {
            var l = QuestBook.Log; var r = new List<QuestDef> { q }; if (l == null) return r; for (var a = q; a.Requires != "" && l.Defs.TryGetValue(a.Requires, out var b); a = b) r.Insert(0, b);
            // the way down is handed over to Ilse: her first quest goes on with it
            if (r[0].Id == "first_light" && l.Defs.TryGetValue("way_down", out var w)) r.Insert(0, w); for (var a = q; ;) { var n = a.Id == "way_down" && l.Defs.TryGetValue("first_light", out var f) ? f : l.Defs.Values.FirstOrDefault(d => d.Requires == a.Id && !r.Contains(d)); if (n == null) return r; r.Add(n); a = n; }
        }
        static (string word, Color c) State(QuestDef q) { var l = QuestBook.Log; return l.Get(q.Id) switch { QuestState.Done => ("done", new Color(0.5f, 0.75f, 0.5f)), QuestState.ReadyToTurnIn => ("go back", new Color(0.55f, 1f, 0.6f)), QuestState.Active => ("open", Kit.Gold), _ => l.CanStart(q.Id) ? ("new", new Color(1f, 0.82f, 0.25f)) : ("locked", new Color(0.55f, 0.5f, 0.44f)) }; }

        // ---------------------------------------------------------------- the painted world (points on Resources/UI/world.jpg, 0..1 from the top left)
        static readonly (string map, float x, float y, string line)[] Places = { ("Village", 0.5f, 0.30f, "The village at the last candle. Homes, traders, castle, train."), ("Dungeon", 0.5f, 0.66f, "The drowned halls under the mountain. Captain Ilse keeps the refuge."), ("Fortress", 0.15f, 0.42f, "The fortress of the dragon Vharoth, between rivers of fire."), ("Jungle", 0.83f, 0.45f, "A hunting ground. Other beasts come at night."), ("Submarine", 0.87f, 0.75f, "A rusted boat in the jungle river. Something breathes below.") };

        void OnGUI()
        {
            if (!Open || QuestBook.Log == null || PauseMenu.Open) return; GUI.depth = -5; var keep = Kit.Begin(0.8f, new Rect(20, 20, 1560, 860)); var w = new Rect(20, 20, 1560, 860); Kit.Window(w, _world ? "The World" : Guide.MapName(Guide.Map));
            if (Kit.Button(new Rect(w.x + 24, w.y + 20, 150, 36), _world ? "This area" : "World")) { if (_world && DungeonMap.Current == null) { } else { _world = !_world; _zoom = 1f; _drag = Vector2.zero; } } if (Kit.Button(new Rect(w.xMax - 134, w.y + 20, 110, 36), "Close (M)")) Hide();
            var left = new Rect(w.x + 24, w.y + 76, 1060, 730); if (_world) World(left); else Area(left); Log(new Rect(left.xMax + 20, left.y, w.xMax - left.xMax - 44, 730));
            Kit.Dim.alignment = TextAnchor.MiddleLeft; string stop = Ways.Stop; UiText.Label(new Rect(w.x + 28, w.yMax - 48, 1050, 26), stop == "" ? "You stand on " + (Ways.On.Big ? "a waypoint: click any blue stone to travel, also in the World" : "a checkpoint: click another stone of this area to travel") : "Travel: " + stop + ".  Blue = waypoint, gold = checkpoint, violet = gate, ! = new quest, ? = reward", Kit.Dim); Kit.Dim.alignment = TextAnchor.UpperLeft; Kit.End(keep);
        }

        static bool Click(Rect r) { if (Pad.Hit(r)) return true; var e = Event.current; if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false; e.Use(); return true; }

        void Area(Rect r)
        {
            var map = DungeonMap.Current; if (map == null) return; Kit.Fill(r, new Color(0.03f, 0.026f, 0.03f, 0.92f)); float z = map.Whole(r) * _zoom; var hero = PlayerController.Instance.transform.position; var mid = _zoom > 1.01f ? Vector3.Lerp(map.Middle, hero, Mathf.Clamp01(_zoom - 1f)) : map.Middle; mid += DungeonMap.Back(new Vector2(r.width / 2 - _drag.x, r.height / 2 - _drag.y), Vector3.zero, z, r);
            var e = Event.current; if (e.type == EventType.ScrollWheel && r.Contains(e.mousePosition)) { _zoom = Mathf.Clamp(_zoom * (e.delta.y > 0 ? 0.87f : 1.15f), 1f, 8f); if (_zoom <= 1.01f) _drag = Vector2.zero; e.Use(); } if (e.type == EventType.MouseDrag && r.Contains(e.mousePosition)) { _drag += e.delta; e.Use(); }
            map.Paint(r, mid, z, true); var mouse = Pad.Mouse - r.position; string tip = ""; Vector2 at = default; bool Over(Vector3 p, float reach) { var m = DungeonMap.Spot(p, mid, z, r); if (m.x < 0 || m.y < 0 || m.x > r.width || m.y > r.height || (m - mouse).sqrMagnitude > reach * reach) return false; at = m; return true; } Rect Box() => new Rect(r.x + at.x - 12, r.y + at.y - 12, 24, 24);
            foreach (var s in Ways.All) if ((s.Lit || map.Seen(s.At)) && Over(s.At, 13f)) { tip = (s.Big ? "Waypoint: " : "Checkpoint: ") + s.Name + (s.Lit ? "" : " (walk there to wake it)"); if (Click(Box())) { if (s.Lit && Ways.Stop == "") Ways.To(s); else Goto(s.At, s.Name); } break; }
            if (tip == "") foreach (var n in Npc.All) if (map.Seen(n.transform.position) && Over(n.transform.position, 11f)) { tip = n.DisplayName + (n.Merchant != "" ? " (trade)" : ""); if (Click(Box())) Goto(n.transform.position, n.DisplayName); break; }
            if (tip == "") foreach (var g in WorldGate.All) if (map.Seen(g.transform.position) && Over(g.transform.position, 12f)) { tip = g.Title; if (Click(Box())) Goto(g.transform.position, g.Title); break; } if (tip == "") foreach (var g in CandlePortal.All) if (map.Seen(g.transform.position) && Over(g.transform.position, 12f)) { tip = g.Title + (g.Lit ? "" : " (asleep)"); if (Click(Box())) Goto(g.transform.position, g.Title); break; }
            if (tip == "" && Guide.Now.At is Vector3 goal && Over(goal, 14f)) tip = Guide.Now.Text;
            // names of the halls the hero has been in
            Kit.Mid.fontSize = 13; foreach (var z0 in RoomZone.All) if (z0.Title != "" && z0.Entered) { var m = DungeonMap.Spot(z0.transform.position, mid, z, r); if (m.x > 60 && m.y > 10 && m.x < r.width - 60 && m.y < r.height - 20) UiText.Label(new Rect(r.x + m.x - 100, r.y + m.y + 8, 200, 18), Realm.Room(z0.Title), Kit.Mid); } Kit.Mid.fontSize = 15;
            if (tip != "") Tip(r, new Vector2(r.x + at.x, r.y + at.y), tip); Kit.Dim.alignment = TextAnchor.LowerRight; UiText.Label(new Rect(r.xMax - 330, r.yMax - 28, 320, 22), $"Explored {DungeonMap.Explored:P0}   wheel: nearer   drag: move", Kit.Dim); Kit.Dim.alignment = TextAnchor.UpperLeft;
        }
        static void Goto(Vector3 p, string name) { Guide.SetPin(p, name); Hud.Toast("Go to: " + name); Sfx.Play("key", Vector3.zero, 0.4f, 1.3f); }
        static void Tip(Rect r, Vector2 m, string t) { float w = Kit.Mid.CalcSize(new GUIContent(t)).x + 24f; var b = new Rect(Mathf.Clamp(m.x - w / 2, r.x + 4, r.xMax - w - 4), m.y - 46 < r.y ? m.y + 18 : m.y - 46, w, 28); Kit.Fill(b, new Color(0.03f, 0.02f, 0.015f, 0.94f)); Kit.Fill(new Rect(b.x, b.yMax - 2, b.width, 2), Kit.Bronze); UiText.Label(b, t, Kit.Mid); }

        void World(Rect r)
        {
            if (_paint == null) _paint = Resources.Load<Texture2D>("UI/world"); if (_paint != null) GUI.DrawTexture(r, _paint, ScaleMode.ScaleAndCrop); else Kit.Fill(r, new Color(0.06f, 0.05f, 0.05f)); UiArt.Draw(r, Kit.Edge, new Color(0, 0, 0, 0.8f)); string here = Guide.Map; var goal = Guide.Now; (string map, float x, float y, string line)? over = null;
            foreach (var p in Places)
            {
                bool known = Ways.Known(p.map) || p.map == here; var c = new Vector2(r.x + r.width * p.x, r.y + r.height * p.y); var hit = new Rect(c.x - 90, c.y - 34, 180, 92); bool on = hit.Contains(Pad.Mouse); if (on) over = p; float beat = p.map == here ? 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 3f) : 1f;
                if (on || p.map == here) UiArt.Draw(new Rect(c.x - 60, c.y - 60, 120, 120), Kit.Glow, new Color(0.35f, 0.7f, 1f, on ? 0.75f : 0.45f)); DungeonMap.Diamond(c, (on ? 40f : 34f) * beat, known ? new Color(0.35f, 0.72f, 1f) : new Color(0.4f, 0.38f, 0.4f)); DungeonMap.Diamond(c, 15f * beat, known ? Color.white : new Color(0.2f, 0.19f, 0.2f)); GUI.color = Color.white;
                var size = Kit.Head.fontSize; var al = Kit.Head.alignment; Kit.Head.alignment = TextAnchor.MiddleCenter; Kit.Head.fontSize = 27; Kit.Head.normal.textColor = known ? Kit.Gold : new Color(0.62f, 0.57f, 0.5f); UiText.Label(new Rect(c.x - 140, c.y + 22, 280, 32), Guide.MapName(p.map), Kit.Head); Kit.Head.fontSize = size; Kit.Head.alignment = al; Kit.Head.normal.textColor = Kit.Gold;
                int quests = QuestBook.Log.Active.Count(q => Guide.For(q).Map == p.map), fresh = QuestBook.Log.Defs.Values.Count(q => QuestBook.Log.CanStart(q.Id) && Guide.HomeOf(q.Giver) == p.map); string under = p.map == here ? "you are here" : known ? "" : "not found yet"; if (quests > 0) under += (under == "" ? "" : "   ") + quests + " open"; if (fresh > 0 && known) under += (under == "" ? "" : "   ") + fresh + " new"; UiText.Label(new Rect(c.x - 140, c.y + 52, 280, 20), under, Kit.Mid);
                if (goal.Map == p.map && goal.Text != null) { var g = new Vector2(c.x, c.y - 40 + Mathf.Sin(Time.unscaledTime * 4f) * 4f); DungeonMap.Diamond(g, 20f, new Color(1f, 0.85f, 0.35f)); GUI.color = Color.white; }
                if (Click(hit)) { if (p.map == here) _world = false; else if (!Ways.Known(p.map)) Hud.Toast("Walk there once, then its waypoint is yours"); else if (Ways.Stop != "" || !Ways.On.Big) { var near = Ways.All.Find(s => s.Big); if (near != null) { Guide.SetPin(near.At, "Waypoint of " + Guide.MapName(here)); Hud.Toast("First walk to the waypoint. It is marked now"); } } else Ways.To(p.map); }
            }
            if (over is { } o) { var b = new Rect(r.x + 20, r.yMax - 66, r.width - 40, 46); Kit.Fill(b, new Color(0.03f, 0.02f, 0.015f, 0.85f)); UiText.Label(b, o.line + (Ways.Known(o.map) && o.map != here ? Ways.Stop == "" && Ways.On.Big ? "   Click to travel." : "   Stand on a waypoint to travel." : ""), Kit.Mid); }
        }

        // ---------------------------------------------------------------- the quest log
        void Log(Rect r)
        {
            var l = QuestBook.Log; Kit.Fill(r, new Color(0.03f, 0.022f, 0.018f, 0.6f)); var pick = l.Defs.TryGetValue(_pick, out var q) ? q : Guide.Focus; float detail = pick != null ? 318f : 0f; var list = new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - detail - 20); float need = 0f; var lines = Lines.Select(x => (x.name, qs: x.ids.Where(l.Defs.ContainsKey).Select(i => l.Defs[i]).ToList())).ToList(); var floors = l.Defs.Values.Where(d => d.Id.StartsWith("floor_") && (l.CanStart(d.Id) || l.Get(d.Id) != QuestState.Available)).ToList(); lines.InsertRange(1, QuestBook.Sagas.Select(g => (g.Name, qs: g.Parts.Select(d => l.Defs[d.Id]).ToList()))); if (floors.Count > 0) lines.Add(("Deeper floors", floors)); foreach (var a in lines) need += 30f + a.qs.Count * 26f + 6f;
            _scroll = GUI.BeginScrollView(list, _scroll, new Rect(0, 0, list.width - 18, need), false, false); float y = 0f;
            foreach (var (name, qs) in lines)
            {
                int done = qs.Count(d => l.Get(d.Id) == QuestState.Done); var size = Kit.Head.fontSize; Kit.Head.fontSize = 21; UiText.Label(new Rect(2, y, 300, 28), name, Kit.Head); Kit.Head.fontSize = size; UiText.Label(new Rect(list.width - 90, y + 4, 66, 22), done + " / " + qs.Count, Kit.Right); y += 30f;
                foreach (var d in qs) { var (word, c) = State(d); var row = new Rect(0, y, list.width - 20, 24); bool on = row.Contains(Event.current.mousePosition), mine = d == Guide.Focus && Guide.Pin == null; if (d == pick || on) Kit.Fill(row, new Color(0.5f, 0.3f, 0.12f, d == pick ? 0.4f : 0.2f)); if (mine) Kit.Fill(new Rect(0, y, 3, 24), Kit.Gold); DungeonMap.Diamond(new Vector2(14, y + 12), 9f, c); GUI.color = Color.white; Kit.Dim.normal.textColor = d == pick ? Color.white : Kit.Bone; UiText.Label(new Rect(28, y + 3, 260, 20), l.Get(d.Id) == QuestState.Available && !l.CanStart(d.Id) ? d.Title + "  (later)" : d.Title, Kit.Dim); Kit.Dim.normal.textColor = Kit.Soft; Kit.Right.normal.textColor = c; UiText.Label(new Rect(list.width - 110, y + 1, 86, 22), word, Kit.Right); Kit.Right.normal.textColor = Kit.Bone; if (Click(row)) { _pick = d.Id; Sfx.Play("ui", Vector3.zero, 0.4f); } y += 26f; }
                y += 6f;
            }
            GUI.EndScrollView(); if (pick != null) Detail(new Rect(r.x + 10, r.yMax - detail, r.width - 20, detail - 8), pick);
        }

        static void Detail(Rect r, QuestDef q)
        {
            var l = QuestBook.Log; var st = l.Get(q.Id); var s = Guide.For(q); Kit.Fill(new Rect(r.x, r.y, r.width, 1), Kit.Bronze); UiText.Label(new Rect(r.x, r.y + 8, r.width, 32), q.Title, Kit.Head); float y = r.y + 44; var ch = Chain(q); UiText.Label(new Rect(r.x, y, r.width, 20), ch.Count > 1 ? $"Part {ch.IndexOf(q) + 1} of {ch.Count} of a chain" : "A quest of its own", Kit.Dim); y += 24;
            foreach (var o in q.Objectives.Take(5)) { bool ok = o.Complete || st == QuestState.Done; Kit.Dim.normal.textColor = ok ? new Color(0.5f, 0.85f, 0.5f) : Kit.Bone; float h = Kit.Dim.CalcHeight(new GUIContent(o.Text), r.width - 70); UiText.Label(new Rect(r.x + 6, y, r.width - 70, h), o.Text, Kit.Dim); UiText.Label(new Rect(r.xMax - 56, y - 1, 56, 20), $"{(st == QuestState.Done ? o.Need : o.Have)} / {o.Need}", Kit.Right); y += h + 3; } Kit.Dim.normal.textColor = Kit.Soft;
            if (st != QuestState.Done) { Kit.Dim.normal.textColor = Kit.Gold; string now = "Now: " + s.Text + (s.Map != null && s.Map != Guide.Map ? "\nWhere: " + Guide.MapName(s.Map) : "") + (string.IsNullOrEmpty(s.Hint) ? "" : "\n" + s.Hint); UiText.Label(new Rect(r.x, y + 5, r.width, 84), now, Kit.Dim); Kit.Dim.normal.textColor = Kit.Soft; }
            UiText.Label(new Rect(r.x, r.yMax - 72, r.width, 20), $"Reward: {q.Xp} xp, {q.Gold} ashes" + (ItemDb.Get(q.Reward) is { } prize ? ", " + prize.name : ""), Kit.Dim); if (ItemDb.Get(q.Reward) is { } won) { var pic = BackpackUi.Icon(won.icon); if (pic != null) UiArt.Draw(new Rect(r.xMax - 62, r.y + 6, 58, 58), pic, Color.white); } if (st == QuestState.Done) return; bool mine = Guide.Focus == q && Guide.Pin == null; if (Kit.Button(new Rect(r.x, r.yMax - 46, 200, 38), mine ? "You follow this" : "Follow", !mine)) { Guide.Follow(q.Id); Sfx.Play("key", Vector3.zero, 0.4f, 1.3f); } if (Kit.Button(new Rect(r.x + 212, r.yMax - 46, 200, 38), "Autorun (G)", s.At != null)) { Guide.Follow(q.Id); Hide(); AutoRun.Go(); }
        }
    }
}
