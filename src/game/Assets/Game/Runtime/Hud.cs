using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Placeholder HUD (IMGUI: no assets, no fonts to break). Health + Fury globes, skill bar with cooldowns,
    /// XP bar, boss bar, toasts, controls help (F1). Art: UiArt (globes, bronze frames), drawn in code.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        static Hud _inst;
        readonly List<(string text, float until)> _toasts = new List<(string, float)>();
        bool _help = true, _helpPinned;
        Texture2D _white;
        public static EnemyBrain Boss;

        void Awake() { _inst = this; _white = Texture2D.whiteTexture; }
        /// <summary>The messages on the screen now (tests read them).</summary>
        public static IEnumerable<string> Toasts => _inst == null ? new string[0] : _inst._toasts.ConvertAll(t => t.text);
        public static void Toast(string t) { if (_inst != null) _inst._toasts.Add((t, Time.unscaledTime + 2.5f)); }

        bool _tree;
        static float SW = 1600, SH = 900;   // screen size in scaled UI units
        /// <summary>True while a menu is open: the player ignores mouse clicks (no walking under the UI).</summary>
        public static void Skills() { if (_inst != null) _inst._tree = true; } public static void Skills(int tab) { SkillsUi.Tab = tab; Skills(); }
        public static bool CloseSkills() { if (FarmUi.Hide() || Tidings.Hide()) return true; if (_inst == null || !_inst._tree) return false; _inst._tree = false; return true; }
        public static bool PanelOpen => _inst != null && (BackpackUi.Open || _inst._tree || Atlas.Open || FarmUi.Open || Tidings.Open);

        void Update()
        {
            Orb.Tick(PlayerController.Instance);
            if (Pad.Back && !PauseMenu.Open) { if (BackpackUi.Open) BackpackUi.Hide(); else if (!FarmUi.Hide() && !Tidings.Hide()) _tree = false; }
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) { _help = !_help; _helpPinned = _help; }
            if (kb.kKey.wasPressedThisFrame && !Atlas.Open && !FarmUi.Open && !Tidings.Open) _tree = !_tree;
        }

        static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
        static bool _froze;
        /// <summary>Any open window stops the world: backpack, shop, stash, skills, a talk.</summary>
        void Freeze() { bool want = PanelOpen || Npc.Talking != null || Remnant.Open != null; if (want && Time.timeScale > 0f) { Time.timeScale = 0f; _froze = true; } else if (!want && _froze) { _froze = false; if (!PauseMenu.Paused) Time.timeScale = 1f; } }
        void OnDestroy() { if (_froze) { _froze = false; Time.timeScale = 1f; } }
        void LateUpdate() { Freeze(); var pc = PlayerController.Instance; if (pc == null) return; if (BackpackUi.Open || PauseMenu.Hero) HeroPortrait.Tick(pc.transform); else if (Npc.Talking != null && Npc.Talking.Big != null) HeroPortrait.TickBig(Npc.Talking); else if (Npc.Talking != null) HeroPortrait.Tick(Npc.Talking.transform, true); var a = BackpackUi.Open || PauseMenu.Hero ? pc.transform : Npc.Talking != null ? Npc.Talking.transform : null; if (a == _alive) return; Breathe(_alive, false); Breathe(a, true); _alive = a; }
        Transform _alive; static void Breathe(Transform t, bool on) { if (t != null) foreach (var m in t.GetComponentsInChildren<Animator>()) m.updateMode = on ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal; }
        readonly List<(string text, Color c, float at)> _feed = new List<(string, Color, float)>(); static string _banner = ""; static float _bannerAt = -9f;
        /// <summary>Small line on the right: loot, quests, mastery.</summary>
        public static void Feed(string t, Color c) { if (_inst == null) return; _inst._feed.Add((t, c, Time.unscaledTime)); if (_inst._feed.Count > 9) _inst._feed.RemoveAt(0); }
        public static void Help(bool on) { if (_inst != null) { _inst._help = on; _inst._helpPinned = on; } }
        readonly List<Rect> _names = new List<Rect>();
        /// <summary>Big name of a place.</summary>
        public static void Banner(string t) { _banner = t; _bannerAt = Time.unscaledTime; }
        static GUIStyle _big, _line;

        void Extras(PlayerController pc, float W, float H, float sc)
        {
            float HB = H - UiSize.BarRise(W);
            _big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 52, font = Resources.Load<Font>("UI/Fonts/PirataOne-Regular") }; _line ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 14, fontStyle = FontStyle.Bold };
            var ek = UiSize.Push(UiSize.Part.Messages, W * 0.5f, H * 0.15f); float t = Time.unscaledTime - _bannerAt; if (t < 3.5f) { float a = Mathf.Clamp01(t * 2f) * Mathf.Clamp01(3.5f - t); _big.normal.textColor = new Color(1f, 0.86f, 0.6f); var old = GUI.contentColor; GUI.contentColor = new Color(1, 1, 1, a); UiText.Label(new Rect(0, H * 0.15f, W, 70), _banner, _big); GUI.contentColor = old; UiArt.Draw(new Rect(W * 0.5f - 170 * a, H * 0.15f + 72, 340 * a, 2), UiArt.Bar, new Color(1f, 0.75f, 0.35f, a)); }
            float HF = H - Mathf.Max(0f, UiSize.GlobeRise); UiSize.End(ek); UiSize.Push(UiSize.Part.Messages, W - 20, HF - 228f); _feed.RemoveAll(f => Time.unscaledTime - f.at > 6f); int lines = Mathf.Max(3, Mathf.FloorToInt((H * 0.5f - 250f) / 22f)); for (int i = 0; i < _feed.Count && i < lines; i++) { var f = _feed[_feed.Count - 1 - i]; float a = Mathf.Clamp01(6f - (Time.unscaledTime - f.at)); _line.normal.textColor = new Color(f.c.r, f.c.g, f.c.b, a); UiText.Label(new Rect(W - 520, HF - 250 - i * 22, 500, 22), f.text, _line); } UiSize.End(ek); float nk = UiSize.Get(UiSize.Part.Names);
            // names of things on the floor
            var cam = Camera.main; _names.Clear(); int low = 0; { int heap = 0, good = 0; foreach (var l in LootDrop.All) if ((l.transform.position - pc.transform.position).sqrMagnitude < 200f) { heap++; if (l.Item.Def.rarity >= 2) good++; } low = heap > 34 && good > 12 ? 3 : heap > 14 ? 2 : 0; } if (cam != null && (!PanelOpen || BackpackUi.Open)) foreach (var l in LootDrop.All) { if ((l.transform.position - pc.transform.position).sqrMagnitude is var far && far > (l.Item.Def.rarity == 0 ? 20f : 200f) || l.Item.Def.rarity < low && far > 5f && LootDrop.Pointed != l) continue; var p = cam.WorldToScreenPoint(l.transform.position + Vector3.up * 0.5f); if (p.z < 0) continue; var c = BackpackUi.Rar[l.Item.Def.rarity]; var st = Center(); var was = st.normal.textColor; st.normal.textColor = c; string n = l.Item.Name + (l.Item.Count > 1 ? " x" + l.Item.Count : ""); float w = st.CalcSize(new GUIContent(n)).x + 16; var r = new Rect(p.x / sc - w * nk / 2, (Screen.height - p.y) / sc - 11 * nk, w * nk, 21 * nk); for (int g = 0; g < 14 && _names.Exists(q => q.Overlaps(r)); g++) r.y -= 22 * nk; if (r.yMax > HB - 165) { st.normal.textColor = was; continue; } _names.Add(r); l.Label = new Rect(r.x * sc, r.y * sc, r.width * sc, r.height * sc); l.LabelAt = Time.frameCount; bool over = LootDrop.Pointed == l; UiSize.Push(UiSize.Part.Names, r.center.x, r.center.y); r = new Rect(r.center.x - w / 2, r.center.y - 10.5f, w, 21); UiArt.Draw(r, UiArt.Bar, over ? new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.95f) : new Color(0.03f, 0.025f, 0.02f, 0.78f)); if (over) st.normal.textColor = Color.white; UiText.Label(r, n, st); st.normal.textColor = was; UiSize.End(ek); }
            // kill chain
            UiSize.Push(UiSize.Part.Messages, 20, H * 0.36f); if (pc.Power.Chain >= 2) { _big.normal.textColor = pc.Power.Chain >= 8 ? new Color(0.85f, 0.5f, 1f) : pc.Power.Chain >= 5 ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.9f, 0.7f); UiText.Label(new Rect(20, H * 0.36f, 160, 60), "x" + pc.Power.Chain, _big); UiText.Label(new Rect(20, H * 0.36f + 52, 160, 20), "kill chain", Center()); }
            // buffs
            UiSize.End(ek); UiSize.Push(UiSize.Part.Messages, W * 0.5f - 280f, HB - 214f); float bx = W * 0.5f - 280f; if (pc.Actor.Alive) foreach (var b in pc.Power.Buffs.Values) { var r = new Rect(bx, HB - 252, 38, 38); UiArt.Draw(r, UiArt.Frame, Color.white); var ic = BackpackUi.Icon(b.icon); if (ic != null) GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, 30, 30), ic); UiArt.Draw(new Rect(r.x + 4, r.y + 4, 30, 30 * (1f - b.left / b.dur)), UiArt.Bar, new Color(0, 0, 0, 0.65f)); bx += 44; } UiSize.End(ek);
        }

        static GUIStyle _mark, _words, _who;
        /// <summary>Over heads: ! has a quest, ? wants to hear how it went, names when close, and what people mumble.</summary>
        void Heads(PlayerController pc, float W, float H, float sc)
        {
            var cam = Camera.main; if (cam == null) return; _mark ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 40, font = Resources.Load<Font>("UI/Fonts/PirataOne-Regular") }; _words ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.97f, 0.93f, 0.84f) } }; _who ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.55f) } };
            bool At(Vector3 p, out float x, out float y) { var s = cam.WorldToScreenPoint(p); x = s.x / sc; y = (Screen.height - s.y) / sc; return s.z > 0 && x > -50 && x < W + 50 && y > 0 && y < H; } var log = QuestBook.Log;
            foreach (var n in Npc.All)
            {
                float d = (n.transform.position - pc.transform.position).magnitude; if (d > 40f || Mathf.Abs(n.transform.position.y - pc.transform.position.y) > 3f && Grotto.Current != null && Grotto.Current.Under || !At(n.transform.position + Vector3.up * 2.15f, out var x, out var y)) continue; bool back = log?.TurnInAt(n.Id) != null, offer = !back && log?.OfferFrom(n.Id) != null; float bob = Mathf.Sin(Time.unscaledTime * 3f + n.transform.position.x) * 3f; var hk = UiSize.Push(UiSize.Part.Names, x, y);
                if (back || offer) { _mark.normal.textColor = new Color(0, 0, 0, 0.8f); UiText.Label(new Rect(x - 28, y - 58 + bob, 60, 50), back ? "?" : "!", _mark); _mark.normal.textColor = back ? new Color(0.55f, 1f, 0.6f) : new Color(1f, 0.82f, 0.25f); UiText.Label(new Rect(x - 30, y - 60 + bob, 60, 50), back ? "?" : "!", _mark); } if (d < 11f) UiText.Label(new Rect(x - 120, y - 16, 240, 18), n.DisplayName + (n.Merchant != "" ? "  (trade)" : ""), _who); UiSize.End(hk);
            }
            foreach (var v in Villager.All)
            {
                if (Time.time > v.WordsUntil || Grotto.Current != null && Grotto.Current.Under || (v.transform.position - pc.transform.position).sqrMagnitude > 260f || !At(v.transform.position + Vector3.up * (v.Child ? 1.6f : 2.2f), out var x, out var y)) continue; float w = Mathf.Min(230f, 30f + v.Words.Length * 7f), h = _words.CalcHeight(new GUIContent(v.Words), w - 18f) + 10f; float a = Mathf.Clamp01((v.WordsUntil - Time.time) * 3f); var hk = UiSize.Push(UiSize.Part.Names, x, y); UiArt.Draw(new Rect(x - w / 2, y - h, w, h), Texture2D.whiteTexture, new Color(0.05f, 0.04f, 0.04f, 0.72f * a)); UiArt.Draw(new Rect(x - w / 2, y - 2, w, 2), Texture2D.whiteTexture, new Color(1f, 0.75f, 0.35f, 0.8f * a)); _words.normal.textColor = new Color(0.97f, 0.93f, 0.84f, a); UiText.Label(new Rect(x - w / 2 + 9, y - h + 4, w - 18, h - 8), v.Words, _words); UiSize.End(hk);
            }
        }

        static void Thin(Rect r, float k, Color c) { UiArt.Draw(r, UiArt.Bar, new Color(0.04f, 0.03f, 0.03f, 0.9f)); UiArt.Draw(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(k), r.height - 2), UiArt.Bar, c); }

        /// <summary>Health bars over damaged enemies near the hero; elites get their name + affixes in gold (guide 8.8 / Part 10).</summary>
        /// <summary>Village: a gold marker over the current goal, or at the edge of the screen in its direction, with the distance in metres. Gone when the hero is there.</summary>
        void Marker(PlayerController pc, float W, float H, float sc)
        {
            var cam = Camera.main; if (cam == null || HardRun.On || !pc.Actor.Alive || Guide.Now.At is not Vector3 to) return; if ((to - pc.transform.position).WithY(0).magnitude < 4f) return; float far = Guide.Far;
            var s = cam.WorldToScreenPoint(to + Vector3.up * 3.1f); if (s.z < 0) { s.x = Screen.width - s.x; s.y = 0f; } float top = 70f, low = Mathf.Max(top + 80f, H - 250f - UiSize.BarRise(W)); var mid = new Vector2(W * 0.5f, (top + low) * 0.5f); var p = new Vector2(s.x / sc, (Screen.height - s.y) / sc) - mid; var room = new Vector2(Mathf.Max(60f, W * 0.5f - 60f), (low - top) * 0.5f);
            float k = Mathf.Max(Mathf.Abs(p.x) / room.x, Mathf.Abs(p.y) / room.y); bool edge = k > 1f; if (edge) p /= k; p += mid; if (!edge) p.y += Mathf.Sin(Time.unscaledTime * 3f) * 3f - 34f;
            var whole = UiSize.Push(UiSize.Part.Goal, p.x, p.y); var keep = GUI.matrix; float size = edge ? 17f : 13f; GUIUtility.RotateAroundPivot(45f, p * sc); UiArt.Draw(new Rect(p.x - size / 2 - 2, p.y - size / 2 - 2, size + 4, size + 4), Texture2D.whiteTexture, new Color(0, 0, 0, 0.7f)); UiArt.Draw(new Rect(p.x - size / 2, p.y - size / 2, size, size), Texture2D.whiteTexture, new Color(1f, 0.8f, 0.3f)); GUI.matrix = keep;
            UiText.Label(new Rect(p.x - 50, p.y + 12, 100, 20), $"{far:0} m", Center()); UiSize.End(whole);
        }

        void EnemyBars(PlayerController pc, float sc)
        {
            var cam = Camera.main; if (cam == null) return;
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
            void One(float x, float y, float w, float f, string name)
            {
                var k = UiSize.Push(UiSize.Part.Bars, x, y); Rect(x - w / 2 - 1, y - 1, w + 2, 6, new Color(0, 0, 0, 0.75f)); Rect(x - w / 2, y, w * f, 4, name != null ? new Color(1f, 0.75f, 0.2f) : new Color(0.75f, 0.1f, 0.1f)); if (name != null) { style.normal.textColor = new Color(1f, 0.8f, 0.35f); UiText.Label(new Rect(x - 120, y - 18, 240, 16), name, style); } UiSize.End(k);
            }
            if (PauseMenu.Sizing) One(SW * 0.6f, SH * 0.42f, 70f, 0.7f, "A strong monster");
            foreach (var a in Actor.All)
            {
                if (a == null || !a.Alive || a.Team != TypeO.Core.Team.Enemy || a.Health == null) continue;
                var brain = a.GetComponent<EnemyBrain>(); if (brain == null || brain.IsBoss) continue;   // the boss has the big top bar
                bool elite = brain.IsElite;
                if (!elite && a.Health.Fraction >= 0.999f) continue;
                if ((a.transform.position - pc.transform.position).sqrMagnitude > 28f * 28f) continue;
                var sp = cam.WorldToScreenPoint(a.transform.position + Vector3.up * (a.Radius * 2f + 1.9f));
                if (sp.z < 0) continue;
                float x = sp.x / sc, y = (Screen.height - sp.y) / sc, w = elite ? 70f : 46f;
                One(x, y, w, a.Health.Fraction, elite ? a.DisplayName : null);
            }
        }

        static string Who(string id) { var n = Npc.All.Find(x => x.Id == id); if (n != null) return n.DisplayName; return id switch { "ilse" => "Ilse, down in the refuge", "" => "", _ => char.ToUpper(id[0]) + id.Substring(1) + ", up in Candlepeak" }; }
        static GUIStyle _qh, _qt;
        static readonly List<Rect> _hot = new List<Rect>();
        /// <summary>The tracker is under the mouse: a click there chooses a quest, the hero does not walk.</summary>
        public static bool Covers(Vector2 mouse) { var p = new Vector2(mouse.x, Screen.height - mouse.y); foreach (var r in _hot) if (r.Contains(p)) return true; return false; }
        static bool Tap(Rect r) { Vector2 a = GUI.matrix.MultiplyPoint(new Vector3(r.x, r.y)), b = GUI.matrix.MultiplyPoint(new Vector3(r.xMax, r.yMax)); if (Event.current.type == EventType.Repaint) _hot.Add(UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y)); var e = Event.current; if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition)) return false; e.Use(); Sfx.Play("ui", Vector3.zero, 0.4f); return true; }

        /// <summary>The tracker on the right, as in World of Warcraft: the followed quest first with its next step, distance and Autorun; a click on another one follows that. Pages stay short: five quests.</summary>
        static void QuestTracker(float W, float y0)
        {
            if (Event.current.type == EventType.Repaint) _hot.Clear(); var log = QuestBook.Log; if (log == null || HardRun.On) return; _qh ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.82f, 0.45f) } }; _qt ??= new GUIStyle(GUI.skin.label) { font = Kit.Plain, alignment = TextAnchor.UpperLeft, fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.95f, 0.9f, 0.8f) } };
            float y = y0, w = 290, x = W - w - 14; var focus = Guide.Focus; var bone = new Color(0.95f, 0.9f, 0.8f); var s = Guide.Now; var list = new List<TypeO.Core.QuestDef>(); if (focus != null) list.Add(focus); foreach (var q in log.Active) if (q != focus) list.Add(q); int shown = 0;
            foreach (var q in list)
            {
                if (shown++ >= 5) { UiText.Label(new Rect(x + 12, y, w, 20), $"and {list.Count - 5} more (M)", _qt); break; } bool mine = q == focus, ready = log.Get(q.Id) == TypeO.Core.QuestState.ReadyToTurnIn, fresh = log.Get(q.Id) == TypeO.Core.QuestState.Available; var c = ready ? new Color(0.45f, 1f, 0.5f) : fresh ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 0.75f, 0.35f);
                float h = 28; string go = ready || fresh ? Guide.For(q).Text : ""; if (go != "") h += _qt.CalcHeight(new GUIContent(go), w - 24) + 2; else foreach (var o in q.Objectives) h += _qt.CalcHeight(new GUIContent(o.Text), w - 70) + 3; string way = !mine ? "" : Guide.Pin != null ? "Now to: " + s.Text : (s.Map != null && s.Map != Guide.Map ? Guide.MapName(s.Map) + ". " : "") + (s.Hint != null && !s.Hint.StartsWith("Go to ") ? s.Hint : ""); float hw = way != "" ? _qt.CalcHeight(new GUIContent(way), w - 24) + 2 : 0f; if (mine) h += hw + 28f; var box = new Rect(x, y, w, h);
                UiArt.Draw(box, Texture2D.whiteTexture, new Color(0.03f, 0.024f, 0.022f, mine ? 0.66f : 0.42f)); UiArt.Draw(new Rect(x, y, mine ? 4 : 2, h), Texture2D.whiteTexture, c); UiText.Label(new Rect(x + 12, y + 3, w - 16, 20), fresh ? "New: " + q.Title : q.Title, _qh); float yy = y + 24;
                if (go != "") { _qt.normal.textColor = c; float gh = _qt.CalcHeight(new GUIContent(go), w - 24); UiText.Label(new Rect(x + 12, yy, w - 24, gh), go, _qt); yy += gh + 2; } else foreach (var o in q.Objectives) { float oh = _qt.CalcHeight(new GUIContent(o.Text), w - 70) + 3; _qt.normal.textColor = o.Complete ? new Color(0.5f, 0.85f, 0.5f) : bone; UiText.Label(new Rect(x + 12, yy, w - 70, oh), o.Text, _qt); UiText.Label(new Rect(x + w - 50, yy, 44, 18), $"{o.Have} / {o.Need}", _qt); yy += oh; }
                if (mine)
                {
                    if (way != "") { _qt.normal.textColor = new Color(0.62f, 0.8f, 1f); UiText.Label(new Rect(x + 12, yy, w - 24, hw), way, _qt); yy += hw; } _qt.normal.textColor = bone; if (s.At != null) UiText.Label(new Rect(x + 12, yy + 3, 110, 18), $"{Guide.Far:0} m", _qt);
                    if (s.At != null) { var run = new Rect(x + w - 128, yy, 118, 22); bool over = run.Contains(Event.current.mousePosition); UiArt.Draw(run, Texture2D.whiteTexture, AutoRun.On ? new Color(0.2f, 0.42f, 0.2f, 0.9f) : new Color(0.42f, 0.27f, 0.12f, over ? 1f : 0.75f)); UiText.Label(new Rect(run.x + 12, run.y + 3, run.width, 18), AutoRun.On ? "Running..." : "Autorun (G)", _qt); if (Tap(run) && !AutoRun.On) AutoRun.Go(); }
                }
                _qt.normal.textColor = bone; if (Tap(box) && !mine) Guide.Follow(q.Id); y += h + 6;
            }
        }

        void Rect(float x, float y, float w, float h, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), _white); GUI.color = old; }

        static GUIStyle _center;
        static GUIStyle Center() { if (_center == null) { _center = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; _center.normal.textColor = new Color(0.93f, 0.86f, 0.72f); } return _center; }
        static GUIStyle _small, _right;
        static GUIStyle Small() { if (_small == null) { _small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold }; _small.normal.textColor = new Color(0.85f, 0.75f, 0.55f); } return _small; }
        static GUIStyle Right() { if (_right == null) { _right = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold, fontSize = 12 }; _right.normal.textColor = Color.white; } return _right; }

        static readonly Socket[] _spells = { new Socket(), new Socket(), new Socket() }, _skills = { new Socket(), new Socket(), new Socket(), new Socket() }; static readonly Socket _flask = new Socket(), _dodge = new Socket();
        void OnGUI()
        {
            if (Title.Open) return; var pc = PlayerController.Instance;
            UiArt.Skin();   // Cinzel + bronze frames for every IMGUI box / button (the skin is shared by all OnGUI code)
            if (UiArt.SkinChanged) { _center = null; _small = null; _right = null; UiArt.SkinChanged = false; }
            float sc = Mathf.Max(0.5f, Settings.UiScale); GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
            float W = Screen.width / sc, H = Screen.height / sc; SW = W; SH = H;
            float HB = H - UiSize.BarRise(W); bool cover = BackpackUi.Open || Atlas.Open || FarmUi.Open || Tidings.Open || Flight.On || _tree || Npc.Talking != null || PauseMenu.Open && !PauseMenu.Sizing; if (pc != null && !cover && pc.Actor.Health != null)
            {
                var hp = pc.Actor.Health;
                // bottom bar (G6b): bronze-framed plate between the globes, icon slots, potion + dodge, XP inside the plate
                float plateW = 560f, px = W * 0.5f - plateW * 0.5f, py = H - 112f;
                // health left and mana right of the bar, close to where you look (owner 2026-12-30). They follow the size of the bar and grow outwards.
                float side = plateW * 0.5f * UiSize.BarK(W) + 4f; var gk = UiSize.Push(UiSize.Part.Globes, W * 0.5f - side, H); Orb.Life.Draw(W * 0.5f - side - 88f, H - 92, 78, hp.Health, hp.Max); UiSize.End(gk); UiSize.Push(UiSize.Part.Globes, W * 0.5f + side, H); Orb.Mana.Draw(W * 0.5f + side + 88f, H - 92, 78, pc.Power.Mana, pc.Power.MaxMana); UiSize.End(gk);
                var bk = UiSize.Push(UiSize.Part.Bar, W * 0.5f, H, UiSize.BarK(W)); UiArt.Plate(new Rect(px, py, plateW, 108f));
                Thin(new Rect(px + 20, py - 8, 250, 8), pc.Fury.Value / pc.Fury.Max, new Color(1f, 0.42f, 0.08f)); Thin(new Rect(px + plateW - 270, py - 8, 250, 8), pc.Power.Stamina / pc.Power.MaxStamina, new Color(0.4f, 0.85f, 0.3f));
                var sk = UiSize.Push(UiSize.Part.Spells, W * 0.5f, py); for (int i = 0; i < 3; i++)
                {   // the three equipped spells, over the plate
                    var d = pc.Bag.Skill(i); var r = new Rect(W * 0.5f - 93 + i * 64, py - 74, 58, 58); if (i == 0 && Combos.Open is { } open) { var cc = HeroPower.Glow(open.Elem); var hr = new Rect(W * 0.5f - 130, py - 104, 260, 22); Kit.Fill(hr, new Color(0f, 0f, 0f, 0.45f)); var mid = Center(); var was = mid.normal.textColor; mid.normal.textColor = Color.Lerp(cc, Color.white, 0.4f); UiText.Label(hr, open.Name + ": now " + Combos.Way(open.Then), mid); mid.normal.textColor = was; }
                    _spells[i].Draw(r, d?.kind, d == null ? null : BackpackUi.Icon(d.icon), true, true, Pad.Name("QER"[i].ToString()), d == null ? 0f : pc.Cooldowns.Left(d.id), d == null ? 1f : d.cd, d != null && d.mana > pc.Power.Mana);
                    if (d != null && r.Contains(Event.current.mousePosition)) UiText.Label(new Rect(r.x - 90, r.y - 24, 240, 22), $"{d.name}  ({d.mana:0} mana)", Center());
                }
                UiSize.End(sk); string[] keys = { Pad.Name("LMB"), Pad.Name("RMB"), Pad.Name("1"), Pad.Name("2") };
                var bar = pc.Bar; const float slot = 66f, gap = 8f;
                float bx = W * 0.5f - (bar.Length * (slot + gap) - gap) * 0.5f, by = py + 14f;
                for (int i = 0; i < bar.Length; i++)
                {
                    var a = bar[i]; var r = new Rect(bx + i * (slot + gap), by, slot, slot);
                    float left = pc.Cooldowns.Left(a.Id);
                    _skills[i].Draw(r, a.Id, UiArt.Icon(a.Id), false, false, keys[i], left, a.Cooldown, a.Cost > pc.Fury.Value, a.Cooldown > 0f ? 0 : pc.Uses(a.Id));
                    if (r.Contains(Event.current.mousePosition)) UiText.Label(new Rect(r.x - 40, r.y - 26, r.width + 80, 22), a.Cost > 0 ? $"{a.Name}  ({a.Cost:0} Fury)" : a.Name, Center());
                }
                // potion (left) and dodge (right), smaller slots
                const float ss = 50f;
                var pr = new Rect(px + 16, by + 8, ss, ss);
                _flask.Draw(pr, "potion", UiArt.Icon("potion"), false, true, Pad.Name("F"), pc.Potions.CooldownLeft, pc.Potions.Cooldown, pc.Potions.Charges <= 0, pc.Potions.Charges, pc.Potions.Charges / (float)Mathf.Max(1, pc.Potions.Max));
                UiText.Label(new Rect(pr.xMax - 4, pr.y - 6, 24, 20), pc.Potions.Charges.ToString(), Center());
                float dl = pc.Cooldowns.Left("dodge");
                var dr = new Rect(px + plateW - 16 - ss, by + 8, ss, ss);
                _dodge.Draw(dr, "dodge", UiArt.Icon("dodge"), false, true, Pad.Name("Spc"), dl, WardenKit.DodgeCooldown, false);
                // xp + level inside the plate
                float need = Progression.XpToNext(pc.Progress.Level);
                var xr = new Rect(px + 104, py + 88, plateW - 128, 10);
                UiArt.Draw(xr, UiArt.Frame, Color.white);
                UiArt.Draw(new Rect(xr.x + 3, xr.y + 3, (xr.width - 6) * Mathf.Clamp01(pc.Progress.Xp / need), 4), UiArt.Bar, new Color(0.85f, 0.7f, 0.3f));
                UiText.Label(new Rect(px + 16, py + 83, 84, 20), $"Level {pc.Progress.Level}", Center()); UiSize.End(bk);
                if (!pc.Actor.Alive) { var dk = UiSize.Push(UiSize.Part.Messages, W * 0.5f, H * 0.4f, 1.4f); UiArt.Draw(new Rect(0, H * 0.32f, W, 150), Texture2D.whiteTexture, new Color(0.05f, 0f, 0f, 0.7f)); if (_big != null) { _big.normal.textColor = new Color(0.85f, 0.08f, 0.06f); UiText.Label(new Rect(0, H * 0.33f, W, 80), HardRun.On ? "The run ends at wave " + HardRun.Wave : "You died", _big); } UiText.Label(new Rect(0, H * 0.33f + 86, W, 40), HardRun.On ? $"Best: wave {HardRun.Best}   -   press {(Pad.Active ? "A" : "R")} for the main menu" : $"press {(Pad.Active ? "A" : "R")} to rise again", Center()); UiSize.End(dk); }
                var mk = UiSize.Push(UiSize.Part.Messages, W * 0.5f, HB - 192f); if (pc.Actor.Alive && pc.Progress.SkillPoints > 0 && !_tree) UiText.Label(new Rect(W * 0.5f - 200, HB - 212, 400, 20), $"{pc.Progress.SkillPoints} skill point(s): {(Pad.Active ? "Menu button, Skills" : "press K")}", Center());
                UiSize.End(mk); var qk = UiSize.Push(UiSize.Part.Quests, W - 10, 10); if (DungeonBuilder.Current != null) UiText.Label(new Rect(W - 330, 10, 320, 24), "Objective: " + DungeonBuilder.Current.Objective);
                else if (Village.Current != null) { if (Guide.Focus == null) UiText.Label(new Rect(W - 660, 10, 650, 24), Village.Current.Objective, Right()); }
                else if (Outland.Current != null) UiText.Label(new Rect(W - 660, 10, 650, 24), Outland.Current.Objective, Right());
                else if (Fortress.Current != null) UiText.Label(new Rect(W - 660, 10, 650, 24), Fortress.Current.Objective, Right());
                else if (DungeonRun.Current != null) { if (Boss == null || !Boss.Actor.Alive) UiText.Label(new Rect(W - 660, 10, 650, 24), DungeonRun.Current.Objective, Right()); }
                else if (CryptRoom.Current != null && (Boss == null || CryptRoom.Current.Cleared)) UiText.Label(new Rect(W - 430, 10, 420, 24), "Objective: " + CryptRoom.Current.Objective);
                UiSize.End(qk); EnemyBars(pc, sc);
                float qy = 256f + 200f * (UiSize.Get(UiSize.Part.Map) - 1f); UiSize.Push(UiSize.Part.Quests, W - 14, qy); QuestTracker(W, qy); UiSize.End(qk);
                float ay = Mathf.Min(H * 0.62f, HB - 238f - 22f * UiSize.Get(UiSize.Part.Messages)); UiSize.Push(UiSize.Part.Messages, W * 0.5f, ay);
                if (pc.Actor.Alive && !(GreatDragon.Current != null && GreatDragon.Current.Fire != null && GreatDragon.Current.Fire.On)) foreach (var n in Npc.All)
                    if (Vector3.Distance(n.transform.position, pc.transform.position) < n.Reach) { UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), $"{Pad.UseKey}: talk to {n.DisplayName}", Center()); break; }
                UiSize.End(mk); Extras(pc, W, H, sc); if (Npc.Talking == null && !PanelOpen) { Heads(pc, W, H, sc); Marker(pc, W, H, sc); }
                UiSize.Push(UiSize.Part.Messages, W * 0.5f, ay); foreach (var s in Altar.All) if (!PanelOpen && s.Near) { UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), Pad.UseKey + ": " + s.Prompt, Center()); break; } foreach (var s in Remnant.All) if (!PanelOpen && Remnant.Open == null && s.Near) { UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), Pad.UseKey + ": " + s.Prompt, Center()); break; } foreach (var s in Curio.All) if (!PanelOpen && Remnant.Open == null && Npc.Talking == null && s.Near) { UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), Pad.UseKey + ": " + s.Prompt, Center()); break; } if (!PanelOpen && Npc.Talking == null && Remnant.Open == null && !FarmWork.On && Place.Nearest is { } pl && pl.Prompt != "") UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), Pad.UseKey + ": " + pl.Prompt, Center()); foreach (var s in Station.All) if (!PanelOpen && s.Near) { UiText.Label(new Rect(W * 0.5f - 250, ay, 500, 22), Pad.UseKey + ": " + s.Prompt, Center()); break; }
                UiSize.End(mk); var st = pc.Actor.Status; UiSize.Push(UiSize.Part.Messages, W * 0.5f, HB - 192f);
                if (pc.Actor.Alive && st.ExtraDamageReduction > 0) UiText.Label(new Rect(W * 0.5f - 200, HB - 234, 400, 20), "Iron Shout", Center()); UiSize.End(mk);   // above the skill-point line

            }
            if (Boss != null && Boss.Actor.Alive && !cover)
            {
                var bb = UiSize.Push(UiSize.Part.Bars, W * 0.5f, 8f, (W - 20f) / 608f);
                UiArt.Draw(new Rect(W * 0.5f - 304, 28, 608, 22), UiArt.Frame, Color.white);
                UiArt.Draw(new Rect(W * 0.5f - 299, 33, 598 * Boss.Actor.Health.Fraction, 12), UiArt.Bar, new Color(0.65f, 0.06f, 0.05f));
                UiText.Label(new Rect(W * 0.5f - 300, 8, 600, 22), Boss.Title + (Boss.Shell ? $"   (shielded: {Boss.KinAlive})" : ""), Center()); foreach (var notch in new[] { 1f / 3f, 2f / 3f }) UiArt.Draw(new Rect(W * 0.5f - 300 + 598 * notch, 31, 2, 16), Texture2D.whiteTexture, new Color(1f, 0.85f, 0.5f, 0.8f)); for (int i = 0; i < 3; i++) UiArt.Draw(new Rect(W * 0.5f - 22 + i * 16, 50, 10, 5), Texture2D.whiteTexture, i < Boss.BossPhase ? new Color(1f, 0.6f, 0.2f) : new Color(0.3f, 0.25f, 0.2f)); UiSize.End(bb);
            }
            if (pc != null && !PauseMenu.Open && !BackpackUi.Open) { if (_tree) { if (SkillsUi.Draw(pc)) _tree = false; } else if (Npc.Talking != null) Npc.Talking.DrawDialog(); else if (Remnant.Open != null) Remnant.Draw(); }
            _toasts.RemoveAll(t => t.until < Time.unscaledTime);
            var tk = UiSize.Push(UiSize.Part.Messages, W * 0.5f, H * 0.25f); float ty = PanelOpen ? 8f : H * 0.25f; if (PauseMenu.Sizing) UiText.Label(new Rect(W * 0.5f - 200, H * 0.25f - 22, 400, 22), "Messages look like this", Center()); for (int i = 0; i < _toasts.Count; i++) UiText.Label(new Rect(W * 0.5f - 300, ty + i * 22, 600, 22), _toasts[i].text, Center());
            if (_help && Time.timeSinceLevelLoad > 15f && !_helpPinned) _help = false;   // help fades away after 15 s (F1 brings it back)
            UiSize.End(tk); UiSize.Push(UiSize.Part.Messages, 10, 10); if (_help && !cover && !PauseMenu.Sizing && (CryptRoom.Depth == 1 || _helpPinned))
                GUI.Box(new Rect(10, 10, 620, 218),
                    Pad.Active ? Pad.HelpText : "How to play (F1 hides)\nLMB: move / attack (hold = combo)\nWASD / stick: move   Space: dodge\nRMB: Sunder   1: Leap   2: Iron Shout   Q E R: spells\nShift: parry (hold = shield)   F: flask   3 / 4: potions\nI: backpack   K: skills   M: map and quests   G: autorun\nJ: news of the realm   T: passage   F6 / F9: save / load\nFlash on a monster: parry now!   Red ground: get out!");
            GUI.matrix = Matrix4x4.identity;
            if (!cover) { FloatingText.Draw(); Juice.Draw(); }
        }
    }
}
