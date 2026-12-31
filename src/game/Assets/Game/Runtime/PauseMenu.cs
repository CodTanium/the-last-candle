using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>Esc: time stops and the menu slides in. Left what you can do, in the middle the hero, right where you are and what you were doing.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        static bool _open; public static bool Paused => _open; public static bool Open => _open || Title.Open;
        bool _settings, _friends; static bool _sizes; string _address = ""; float _sampleAt; const float SizeRow = 38f;
        float _since, _pageAt; string _over = "", _sure = ""; float _sureAt; readonly float[] _lit = new float[16]; static float _savedAt = -1f;
        /// <summary>The page with the sizes is open: the game screen stays in view behind it, with samples.</summary>
        public static bool Sizing => _open && _sizes;
        /// <summary>The page with the hero is in view: the portrait is drawn.</summary>
        public static bool Hero => _open && _i != null && !_sizes && !_i._settings && !_i._friends; static PauseMenu _i;
        /// <summary>Open the page with the sizes from code (tests).</summary>
        public static void Sizes() { var p = FindAnyObjectByType<PauseMenu>(); if (p == null) return; if (!_open) p.Toggle(); p._settings = _sizes = true; }

        void Awake() => _i = this;
        void Update()
        {
            var kb = Pad.Keys; if (Title.Open) return;
            if (Pad.Pause) { if (BackpackUi.Open) BackpackUi.Hide(); Toggle(); return; }
            if (_open && Pad.Back) { if (_sizes) { _sizes = false; Turn(); } else if (_settings || _friends) { _settings = _friends = false; Turn(); } else Toggle(); return; }
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !Title.Open) { if (BackpackUi.Open) BackpackUi.Hide(); else if (Atlas.Open) Atlas.Hide(); else if (Hud.CloseSkills()) { } else if (Npc.Talking != null) Npc.Close(); else if (_sizes) _sizes = false; else if (_settings || _friends) { _settings = _friends = false; Turn(); } else Toggle(); }
        }

        /// <summary>Open or close from code (tests).</summary>
        public static void Flip() { var p = FindAnyObjectByType<PauseMenu>(); if (p != null) p.Toggle(); }
        void Toggle()
        {
            _open = !_open; _settings = _sizes = _friends = false; _since = Time.unscaledTime; _sure = ""; _over = ""; System.Array.Clear(_lit, 0, _lit.Length); HeroPortrait.Turn = 0f; Turn(); if (_open) Sfx.Play("ui", Vector3.zero, 0.5f, 0.8f);
            Time.timeScale = _open ? 0f : 1f;
        }
        /// <summary>Another page of the menu.</summary>
        void Turn() { _pageAt = Time.unscaledTime; _sure = ""; Pad.Page(); }
        void OnDestroy() { _sizes = false; if (_i == this) _i = null; if (_open) { _open = false; Time.timeScale = 1f; } }
        static float Ease(float from, float wait, float time = 0.28f) { float t = Mathf.Clamp01((Time.unscaledTime - from - wait) / time); return 1f - (1f - t) * (1f - t) * (1f - t); }

        void OnGUI()
        {
            if (!_open) return; GUI.depth = -8; if (_sizes) { SizePage(); return; }
            var keep = Kit.Begin(0.78f); Embers();
            if (_friends) FriendPage(); else if (_settings) SettingsPage(); else FrontPage();
            Kit.End(keep);
        }

        /// <summary>Sparks of the candle rise behind the menu, and a warm light from below.</summary>
        static void Embers()
        {
            if (Event.current.type != EventType.Repaint) return; float t = Time.unscaledTime; UiArt.Draw(new Rect(-300, 560, 2200, 760), Kit.Glow, new Color(0.85f, 0.32f, 0.08f, 0.2f + 0.03f * Mathf.Sin(t * 1.7f)));
            for (int i = 0; i < 46; i++) { float a = Mathf.Repeat(i * 0.618f, 1f), sp = 0.045f + 0.05f * Mathf.Repeat(i * 0.37f, 1f), k = Mathf.Repeat(t * sp + i * 0.271f, 1f), x = a * 1700f - 50f + Mathf.Sin(t * 0.7f + i * 2.1f + k * 5f) * 34f, y = 930f - k * 980f, s = 3f + 5f * Mathf.Repeat(i * 0.73f, 1f); float f = Mathf.Sin(k * Mathf.PI) * (0.65f + 0.35f * Mathf.Sin(t * 9f + i * 4f)); UiArt.Draw(new Rect(x - s * 2f, y - s * 2f, s * 4f, s * 4f), Kit.Glow, new Color(1f, 0.42f, 0.12f, 0.35f * f)); UiArt.Draw(new Rect(x - s / 3f, y - s / 3f, s / 1.5f, s / 1.5f), Kit.Glow, new Color(1f, 0.85f, 0.5f, f)); }
        }

        static GUIStyle _big, _item, _tiny, _num;
        static void Styles() { if (_big != null) return; _big = new GUIStyle(Kit.Title) { fontSize = 66, alignment = TextAnchor.MiddleLeft }; _item = new GUIStyle(Kit.Head) { fontSize = 30 }; _tiny = new GUIStyle(Kit.Mid) { alignment = TextAnchor.MiddleLeft, fontSize = 13 }; _num = new GUIStyle(Kit.Head) { alignment = TextAnchor.MiddleRight }; }

        // ------------------------------------------------------------------ first page
        void FrontPage()
        {
            Styles(); var pc = PlayerController.Instance; float inn = Ease(_since, 0f, 0.35f); var line = GUI.color; float x = 84f - 40f * (1f - inn), y = 146f; int n = 0; string tell = "";
            UiArt.Draw(new Rect(0, 0, 640, 900), _side != null ? _side : _side = Side(), new Color(0, 0, 0, 0.75f * inn)); UiText.Label(new Rect(x, 44, 480, 70), "Paused", _big); Kit.Fill(new Rect(x, 118, 360 * inn, 2), Kit.Bronze); Kit.Fill(new Rect(x, 118, 90 * inn, 2), Kit.Gold);
            bool Row(string id, string sign, string t, string info, string right = "", bool ask = false)
            {
                float a = Ease(_since, 0.03f * n); var r = new Rect(x - 30f * (1f - a), y, 440, 46); bool hit = Pad.Hit(r, true), over = r.Contains(Pad.Mouse); if (Event.current.type == EventType.Repaint) _lit[n] = Mathf.MoveTowards(_lit[n], over ? 1f : 0f, Mathf.Min(0.05f, Time.unscaledDeltaTime) * 8f); float k = _lit[n]; n++; y += 48f; GUI.color = new Color(1, 1, 1, a);
                if (over) { tell = info; if (_over != id) { _over = id; Sfx.Play("ui", Vector3.zero, 0.15f, 1.5f); } }
                if (k > 0f) { UiArt.Draw(new Rect(r.x - 14, r.y, r.width * (0.55f + 0.45f * k), r.height), Fade, new Color(1f, 0.5f, 0.16f, 0.42f * k)); Kit.Fill(new Rect(r.x - 14, r.y + 4, 4, r.height - 8), new Color(1f, 0.72f, 0.3f, k)); }
                bool sure = ask && _sure == id && Time.unscaledTime - _sureAt < 4f; float cx = r.x + 24f, cy = r.center.y; UiArt.Draw(new Rect(cx - 21, cy - 21, 42, 42), Kit.Well, new Color(1f, 1f, 1f, a)); if (k > 0f) UiArt.Draw(new Rect(cx - 34, cy - 34, 68, 68), Kit.Glow, new Color(1f, 0.6f, 0.2f, 0.5f * k)); UiArt.Draw(new Rect(cx - 14, cy - 14, 28, 28), MenuSigns.Pic(sign), Color.Lerp(new Color(0.8f, 0.62f, 0.38f), new Color(1f, 0.93f, 0.7f), k) * new Color(1, 1, 1, a));
                _item.normal.textColor = sure ? new Color(1f, 0.45f, 0.35f) : Color.Lerp(Kit.Bone, new Color(1f, 0.86f, 0.5f), k); UiText.Label(new Rect(r.x + 60 + 8f * k, r.y, 330, r.height), sure ? "Click again to leave" : t, _item); if (right != "") UiText.Label(new Rect(r.x + 200, r.y, 224, r.height), right, Kit.Right); if (over && Pad.Active) Pad.Frame(r);
                if (!hit && over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); hit = true; } GUI.color = line; if (!hit) return false; Sfx.Play("ui", Vector3.zero, 0.5f); if (ask && !sure) { _sure = id; _sureAt = Time.unscaledTime; return false; } return true;
            }
            void Gap(string t) { GUI.color = new Color(1, 1, 1, inn); UiText.Label(new Rect(x + 2, y + 2, 300, 18), t, _tiny); Kit.Fill(new Rect(x + 74, y + 12, 350 * inn, 1), new Color(0.78f, 0.58f, 0.3f, 0.3f)); GUI.color = line; y += 23f; }
            string ago = _savedAt < 0f ? "Not saved since you started playing." : Time.unscaledTime - _savedAt < 60f ? "Saved just now." : $"Last saved {(Time.unscaledTime - _savedAt) / 60f:0} min ago.";
            if (Row("resume", "candle", "Resume", "Back into the world.", "Esc")) Toggle();
            if (Row("save", "save", "Save", ago, "F6") && Session.Save()) _savedAt = Time.unscaledTime;
            if (!Online.Playing && Row("load", "load", "Load", "Back to your last save. What you did after it is lost.", "F9")) { Toggle(); Session.Load(); return; }
            Gap("HERO");
            if (Row("bag", "bag", "Backpack", "Armour, weapons, rings and everything you carry.", "I")) { Toggle(); BackpackUi.Show(BackpackUi.Mode.Bag); return; }
            if (Row("skills", "star", "Skills", "Spend your skill points.", pc != null && pc.Progress.SkillPoints > 0 ? pc.Progress.SkillPoints + " to spend" : "K")) { Toggle(); Hud.Skills(); return; }
            if (Row("map", "map", "Map and quests", "Where you are and what is left to do.", "M")) { Toggle(); Atlas.Show(); return; }
            if (Row("unstuck", "unstuck", "Unstuck", "Caught between things? To the nearest free place. Still stuck? Again: to the nearest waypoint.")) { Toggle(); Unstuck.Go(); return; }
            Gap("GAME");
            if (Row("hard", "skull", "Difficulty", "Click to change it. New monsters follow the new difficulty.", Settings.HardNames[Settings.Hard])) { Settings.Hard = (Settings.Hard + 1) % 4; Settings.Apply(); }
            if (Row("auto", "magnet", "Auto loot", "On: things on the floor fly to you. Off: click to pick them up.", Settings.AutoLoot ? "On" : "Off")) { Settings.AutoLoot = !Settings.AutoLoot; Settings.Apply(); }
            if (!Online.Playing && Row("friends", "people", "Play together", "Host or join a game on your home network.", Together.On ? $"{Together.Others + 1} players" : "")) { _friends = true; Turn(); }
            if (Row("settings", "gear", "Settings", "Screen, sound, camera, weather and sizes.")) { _settings = true; Turn(); }
            Gap("LEAVE");
            if (Row("menu", "home", "Main menu", ago, "", true)) { Toggle(); Title.Back(); return; }
            if (Row("quit", "door", "Quit game", ago, "", true)) Application.Quit();
            if (tell != "") { UiArt.Draw(new Rect(600, 838, 900, 36), Fade, new Color(0, 0, 0, 0.6f)); UiText.Label(new Rect(618, 844, 900, 26), tell, Kit.Text); }
            UiText.Label(new Rect(84, 872, 800, 20), "Icons: Lorc, Delapouite, Felbrigg (game-icons.net, CC BY 3.0). Font: Cinzel (OFL)", Small); if (pc == null) return;
            GUI.color = new Color(1, 1, 1, Ease(_since, 0.08f, 0.4f)); HeroCard(pc); GUI.color = new Color(1, 1, 1, Ease(_since, 0.16f, 0.4f)); Side(pc); GUI.color = line;
        }

        bool _drag; float _from;
        /// <summary>The hero in an arch with a slowly turning circle of light behind; drag turns the hero.</summary>
        void HeroCard(PlayerController pc)
        {
            var r = new Rect(600, 96, 420, 720); float t = Time.unscaledTime; Kit.Window(r, null); var b = new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 150); BackpackUi.Body(b); var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(e.mousePosition)) { _drag = true; _from = e.mousePosition.x; } if (e.rawType == EventType.MouseUp) _drag = false; if (_drag && e.type is EventType.MouseDrag or EventType.Repaint && _drag) { HeroPortrait.Turn -= (e.mousePosition.x - _from) * 0.6f; _from = e.mousePosition.x; }
            UiArt.Draw(new Rect(b.x, b.yMax - 90, b.width, 90), Up, new Color(0.05f, 0.035f, 0.03f, 0.95f)); UiText.Label(new Rect(b.x, b.yMax - 42, b.width, 40), pc.Actor.DisplayName, Kit.Title); Kit.Rule(r.center.x, b.yMax + 6, 320);
            float need = Progression.XpToNext(pc.Progress.Level), f = Mathf.Clamp01(pc.Progress.Xp / Mathf.Max(1f, need)), y = b.yMax + 20; UiText.Label(new Rect(r.x + 30, y, 200, 30), "Level " + pc.Progress.Level, Kit.Head); UiText.Label(new Rect(r.x + 190, y, r.width - 220, 30), $"{pc.Progress.Xp:0} / {need:0} xp", Kit.Right);
            var bar = new Rect(r.x + 30, y + 36, r.width - 60, 12); Kit.Fill(bar, new Color(0, 0, 0, 0.6f)); UiArt.Draw(new Rect(bar.x, bar.y, bar.width * f, bar.height), UiArt.Bar, new Color(1f, 0.62f, 0.2f)); UiArt.Draw(new Rect(bar.x + bar.width * f - 14, bar.y - 8, 28, 28), Kit.Glow, new Color(1f, 0.8f, 0.4f, 0.7f + 0.3f * Mathf.Sin(t * 3f)));
            y += 60; (ItemSigns.Sign s, string v)[] row = { (ItemSigns.Sign.Heart, $"{pc.Actor.Health.Health:0}"), (ItemSigns.Sign.Shield, $"{pc.Actor.Stats[StatId.Armor]:0}"), (ItemSigns.Sign.Sword, $"x{pc.Bag.WeaponMul * (1f + pc.Actor.Stats[StatId.Damage]):0.0}"), (ItemSigns.Sign.Star, $"{pc.Actor.Stats[StatId.SpellPower] * 100:0}%") };
            for (int i = 0; i < row.Length; i++) { float cx = r.x + 30 + i * 91f; UiArt.Draw(new Rect(cx, y, 26, 26), ItemSigns.Pic(row[i].s), ItemSigns.Tint(row[i].s) * new Color(1, 1, 1, GUI.color.a)); UiText.Label(new Rect(cx + 31, y, 60, 26), row[i].v, _tinyBig ??= new GUIStyle(Kit.Right) { alignment = TextAnchor.MiddleLeft }); }
        }
        static GUIStyle _tinyBig;

        /// <summary>Right: the place and the hour, the quest that is followed, the sets that are worn.</summary>
        void Side(PlayerController pc)
        {
            var a = new Rect(1048, 96, 470, 190); Kit.Window(a, null); UiText.Label(new Rect(a.x + 28, a.y + 20, 410, 36), HardRun.On ? "Hard Run" : Guide.MapName(Guide.Map), Kit.Head); float h = Ambience.Hour; bool above = Ambience.Current != null, night = above && Ambience.IsNight;
            string when = HardRun.On ? $"Wave {HardRun.Wave}, your best is {HardRun.Best}" : !above ? CryptRoom.Current != null ? "Floor " + CryptRoom.Depth : "Far from the village" : $"{(int)h:00}:{(int)(h % 1f * 60f):00}  {(night ? "Night" : h < 11f ? "Morning" : h < 17f ? "Day" : "Evening")}"; UiText.Label(new Rect(a.x + 28, a.y + 62, 410, 26), when, Kit.Text); if (Year.Here) UiText.Label(new Rect(a.x + 28, a.y + 88, 410, 26), Year.Now.Name, Kit.Dim);
            float c = a.xMax - 74, d = a.y + 74; if (above) { float an = (h / 24f) * Mathf.PI * 2f; Circle(c, d, 42f, new Color(0.78f, 0.58f, 0.3f, 0.5f)); var s = new Vector2(c - Mathf.Sin(an) * 42f, d + Mathf.Cos(an) * 42f); UiArt.Draw(new Rect(s.x - 22, s.y - 22, 44, 44), Kit.Glow, night ? new Color(0.6f, 0.75f, 1f, 0.9f) : new Color(1f, 0.75f, 0.3f, 0.95f)); UiArt.Draw(new Rect(c - 13, d - 13, 26, 26), MenuSigns.Pic("candle"), new Color(1f, 0.8f, 0.5f, GUI.color.a)); }
            var coin = UiArt.Icon("coins"); if (coin != null) UiArt.Draw(new Rect(a.x + 28, a.y + 128, 34, 34), coin, GUI.color); UiText.Label(new Rect(a.x + 72, a.y + 126, 300, 36), $"{pc.Bag.Ashes:N0} ashes", Kit.Head);
            var q = new Rect(1048, 302, 470, 300); Kit.Window(q, null); var f = HardRun.On ? null : Guide.Focus; UiText.Label(new Rect(q.x + 28, q.y + 18, 410, 20), "YOUR QUEST", _tiny); float y = q.y + 42;
            if (f == null) UiText.Label(new Rect(q.x + 28, y, 410, 60), HardRun.On ? "Stay alive." : "Nothing to do right now. Talk to people with a gold mark.", Kit.Text);
            else { UiText.Label(new Rect(q.x + 28, y, 410, 34), f.Title, Kit.Head); y += 44; var st = QuestBook.Log.Get(f.Id); if (st != QuestState.Active) Line(Guide.For(f).Text, st == QuestState.ReadyToTurnIn ? new Color(0.5f, 1f, 0.55f) : Kit.Gold, ""); else foreach (var o in f.Objectives.Take(3)) Line(o.Text, o.Complete ? new Color(0.5f, 0.85f, 0.5f) : Kit.Bone, o.Need > 1 ? $"{o.Have} / {o.Need}" : ""); var go = Guide.Now; if (go.At != null && Kit.Button(new Rect(q.x + 28, q.yMax - 62, 414, 42), $"Run there   {Guide.Far:0} m", true, true)) { Toggle(); if (!AutoRun.On) AutoRun.Go(); return; } }
            void Line(string t, Color col, string num) { var was = Kit.Text.normal.textColor; Kit.Text.normal.textColor = col; float hh = Kit.Text.CalcHeight(new GUIContent(t), 340); Kit.Fill(new Rect(q.x + 28, y + 7, 7, 7), col); UiText.Label(new Rect(q.x + 46, y, 340, hh), t, Kit.Text); UiText.Label(new Rect(q.xMax - 110, y, 82, 22), num, Kit.Right); Kit.Text.normal.textColor = was; y += hh + 8; }
            var g = new Rect(1048, 618, 470, 198); Kit.Window(g, null); UiText.Label(new Rect(g.x + 28, g.y + 18, 410, 20), "YOUR SETS", _tiny); y = g.y + 44; int n = 0;
            foreach (var (s, k) in ItemDb.Sets.Values.Select(s => (s, k: pc.Bag.SetCount(s.id))).Where(s => s.k > 0).OrderByDescending(s => (float)s.k / s.s.pieces).Take(3)) { n++; bool full = k >= s.pieces; var col = full ? new Color(0.55f, 1f, 0.6f) : Kit.Gold; var was = Kit.Text.normal.textColor; Kit.Text.normal.textColor = col; UiText.Label(new Rect(g.x + 28, y, 240, 24), s.name, Kit.Text); Kit.Text.normal.textColor = was; for (int i = 0; i < s.pieces; i++) UiArt.Draw(new Rect(g.xMax - 28 - (s.pieces - i) * 26f, y, 24, 24), MenuSigns.Pic("gem"), i < k ? col : new Color(0.3f, 0.24f, 0.19f)); y += 24; UiText.Label(new Rect(g.x + 28, y, 414, 20), full ? "Complete" : (s.All.FirstOrDefault(o => o.n > k) is { } nx ? $"{nx.n} pieces: {nx.Say}" : ""), Small2); y += 25; }
            if (n == 0) UiText.Label(new Rect(g.x + 28, y, 414, 80), "None yet. Things of one set are stronger together: look at the set name on an item.", Kit.Dim);
        }
        static void Circle(float cx, float cy, float r, Color c) { if (Event.current.type != EventType.Repaint) return; for (int i = 0; i < 48; i++) { float a = i / 48f * Mathf.PI * 2f; UiArt.Draw(new Rect(cx + Mathf.Cos(a) * r - 1.5f, cy + Mathf.Sin(a) * r - 1.5f, 3f, 3f), Texture2D.whiteTexture, c); } }
        static Texture2D _side, _fade, _up; static Texture2D Ramp(int w, int h, System.Func<float, float, float> a) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(1, 1, 1, a((x + 0.5f) / w, (y + 0.5f) / h))); t.Apply(); return t; }
        static Texture2D Side() => Ramp(128, 1, (x, y) => Mathf.SmoothStep(1f, 0f, x)); static Texture2D Fade => _fade != null ? _fade : _fade = Ramp(128, 1, (x, y) => (1f - x) * (1f - x)); static Texture2D Up => _up != null ? _up : _up = Ramp(1, 64, (x, y) => 1f - y);

        // ------------------------------------------------------------------ settings
        void SettingsPage()
        {
            Styles(); float inn = Ease(_pageAt, 0f); bool changed = false; var line = GUI.color; GUI.color = new Color(1, 1, 1, inn); UiText.Label(new Rect(110, 60, 600, 70), "Settings", _big); Kit.Fill(new Rect(110, 136, 1380 * inn, 2), Kit.Bronze); Kit.Fill(new Rect(110, 136, 120 * inn, 2), Kit.Gold);
            float x = 0, y = 0; void Card(int i, string sign, string t, string info) { var r = new Rect(110 + i * 468, 176 + 30f * (1f - Ease(_pageAt, 0.06f * i)), 444, 520); Kit.Window(r, null); UiArt.Draw(new Rect(r.x + 28, r.y + 24, 40, 40), MenuSigns.Pic(sign), Kit.Gold * new Color(1, 1, 1, inn)); UiText.Label(new Rect(r.x + 82, r.y + 22, 320, 28), t, Kit.Head); UiText.Label(new Rect(r.x + 82, r.y + 50, 330, 20), info, _tiny); Kit.Rule(r.center.x, r.y + 88, 360); x = r.x + 30; y = r.y + 112; }
            void Tog(ref bool v, string t) { UiText.Label(new Rect(x, y + 8, 260, 26), t, Kit.Text); var r = new Rect(x + 304, y + 3, 80, 32); bool hit = Pad.Hit(r, true), over = r.Contains(Pad.Mouse); Kit.Fill(r, new Color(0.05f, 0.035f, 0.025f)); UiArt.Draw(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), UiArt.Bar, v ? new Color(0.62f, 0.36f, 0.1f) : new Color(0.17f, 0.14f, 0.12f)); if (v) UiArt.Draw(new Rect(r.x - 6, r.y - 10, r.width + 12, r.height + 20), Kit.Glow, new Color(1f, 0.6f, 0.2f, 0.4f)); UiArt.Draw(new Rect(v ? r.xMax - 33 : r.x + 1, r.y, 32, 32), MenuSigns.Pic("gem"), over ? Color.white : v ? new Color(1f, 0.87f, 0.55f) : new Color(0.55f, 0.48f, 0.4f)); UiText.Label(new Rect(r.x - 60, r.y, 50, 32), v ? "On" : "Off", Kit.Right); if (over && Pad.Active) Pad.Frame(r); if (!hit && over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); hit = true; } if (hit) { v = !v; changed = true; Sfx.Play("ui", Vector3.zero, 0.5f); } y += 54; }
            void Slide(ref float v, string t, string num, float a, float b) { UiText.Label(new Rect(x, y, 260, 26), t, Kit.Text); UiText.Label(new Rect(x + 284, y, 100, 24), num, Kit.Right); var r = new Rect(x, y + 30, 384, 16); float n = Pad.Slider(r, v, a, b), k = Mathf.InverseLerp(a, b, n); Kit.Fill(new Rect(r.x, r.y + 5, r.width, 6), new Color(0.05f, 0.035f, 0.025f)); UiArt.Draw(new Rect(r.x, r.y + 5, r.width * k, 6), UiArt.Bar, new Color(1f, 0.62f, 0.22f)); float cx = r.x + 6 + (r.width - 12) * k; UiArt.Draw(new Rect(cx - 20, r.y - 12, 40, 40), Kit.Glow, new Color(1f, 0.65f, 0.25f, 0.55f)); UiArt.Draw(new Rect(cx - 13, r.y - 5, 26, 26), MenuSigns.Pic("gem"), new Color(1f, 0.87f, 0.55f)); if (!Mathf.Approximately(n, v)) { v = n; changed = true; } y += 72; }
            Card(0, "screen", "Screen", "Picture and speed"); Tog(ref Settings.Fullscreen, "Fullscreen"); Tog(ref Settings.VSync, "VSync"); UiText.Label(new Rect(x, y + 8, 240, 26), "Picture", Kit.Text); if (Kit.Button(new Rect(x + 244, y, 140, 38), Picture.Names[Settings.Picture], true, true)) { Settings.Picture = (Settings.Picture + 1) % 3; changed = true; } y += 54; int[] caps = { 30, 60, 120, 144, 0 }; int idx = System.Array.IndexOf(caps, Settings.FpsCap); UiText.Label(new Rect(x, y + 8, 240, 26), "Frames per second", Kit.Text); if (Kit.Button(new Rect(x + 244, y, 140, 38), Settings.FpsCap == 0 ? "no limit" : Settings.FpsCap.ToString(), true, true)) { Settings.FpsCap = caps[(idx + 1) % caps.Length]; changed = true; } y += 54; UiText.Label(new Rect(x, y + 8, 240, 26), "Size of the screen parts", Kit.Text); if (Kit.Button(new Rect(x + 244, y, 140, 38), "Change...", true, true)) { _sizes = true; Pad.Page(); } y += 52; Slide(ref Settings.Sharp, "Sharpness", $"{Settings.Sharp * 100:0}%", 0f, 1f); y -= 14; Slide(ref Settings.WeatherAmount, "Weather (less is faster)", $"{Settings.WeatherAmount * 100:0}%", 0f, 1f);
            Card(1, "sound", "Sound", "Effects and music"); Slide(ref Settings.Volume, "Everything", $"{Settings.Volume * 100:0}%", 0f, 1f); Slide(ref Settings.Music, "Music", $"{Settings.Music * 100:0}%", 0f, 1f); UiText.Label(new Rect(x, y + 6, 384, 20), "NOW PLAYING", _tiny); UiText.Label(new Rect(x, y + 30, 384, 60), string.IsNullOrEmpty(MusicDirector.Track) ? "Silence" : MusicDirector.Track, Kit.Text); if (Kit.Button(new Rect(x, y + 84, 180, 40), "Next piece", true, true)) MusicDirector.Skip();
            Card(2, "sword", "Play", "Camera and fights"); Slide(ref Settings.Zoom, "Zoom out", $"{Settings.Zoom:0.0}x", CameraRig.ZoomMin, CameraRig.ZoomMax); Tog(ref Settings.ScreenShake, "Screen shake"); Tog(ref Settings.DamageNumbers, "Damage numbers"); Tog(ref Settings.AutoLoot, "Auto loot"); UiText.Label(new Rect(x, y + 8, 240, 26), "Difficulty", Kit.Text); if (Kit.Button(new Rect(x + 244, y, 140, 38), Settings.HardNames[Settings.Hard], true, true)) { Settings.Hard = (Settings.Hard + 1) % 4; changed = true; }
            if (changed) Settings.Apply(); if (Kit.Button(new Rect(650, 736, 300, 50), "Back", true, true)) { _settings = false; Turn(); } GUI.color = line;
        }
        /// <summary>Host or join on the home network (Mirror).</summary>
        void FriendPage()
        {
            Kit.Window(new Rect(500, 110, 600, 560), "Play together"); float y = 196; void Say(string t, float h) { UiText.Label(new Rect(540, y, 520, h), t, Kit.Text); y += h + 8; }
            Say("See each other walk and fight, on the same home network. Everybody keeps their own monsters, quests and treasure.", 60); Say("Your name", 24); GUI.SetNextControlName("name"); Together.MyName = GUI.TextField(new Rect(540, y, 520, 36), Together.MyName, 24, Field); y += 50;
            if (!Together.On) { if (Kit.Button(new Rect(540, y, 520, 44), "Open my game", true, true)) Together.Host(); y += 62; Say("Or join: the address the other player sees", 24); _address = GUI.TextField(new Rect(540, y, 340, 40), _address, 40, Field); if (Kit.Button(new Rect(892, y, 168, 40), "Join", _address.Trim() != "", true)) Together.Join(_address); y += 56; }
            else { if (Kit.Button(new Rect(540, y, 520, 44), Together.Hosting ? "Close my game" : "Leave", true, true)) Together.Stop(); y += 62; Say(Together.Others == 0 ? "Nobody else is here yet." : Together.Others + (Together.Others == 1 ? " other player" : " other players"), 28); }
            Say(Together.Word, 44); if (Kit.Button(new Rect(650, 600, 300, 46), "Back", true, true)) { _friends = false; Turn(); }
        }
        static GUIStyle _field; static GUIStyle Field => _field ??= new GUIStyle(GUI.skin.textField) { font = Kit.Plain, fontSize = 18, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 4, 4) };
        /// <summary>One slider for everything, one for each part, and buttons for small, normal and big. This page itself never changes size, so the slider stays under the mouse.</summary>
        void SizePage()
        {
            var keep = Kit.Begin(0.12f, null, true); var w = new Rect(30, 24, 650, 660); Kit.Window(w, "Size of the screen parts"); float y = 100f; bool changed = false;
            float Row(string t, float v, float a, float b, float shown) { UiText.Label(new Rect(w.x + 30, y + 4, 250, 24), t, Kit.Text); float n = Pad.Slider(new Rect(w.x + 285, y + 9, 230, 16), v, a, b); UiText.Label(new Rect(w.x + 520, y + 2, 56, 24), $"{shown * 100:0}%", Kit.Right); if (!Mathf.Approximately(n, v)) changed = true; y += SizeRow; return n; }
            Settings.UiScale = Row("Everything on the screen", Settings.UiScale, 0.5f * UiSize.Normal, 2f * UiSize.Normal, Settings.UiScale / UiSize.Normal); Kit.Rule(w.center.x, y + 1, 560); y += 8;
            for (int i = 0; i < UiSize.Titles.Length; i++) { var p = (UiSize.Part)i; float at = y, v = UiSize.Get(p); UiSize.Set(p, Row(UiSize.Titles[i], v, UiSize.Min, UiSize.Max, v)); if (Kit.Button(new Rect(w.x + 588, at + 3, 34, 26), "1:1", v != 1f)) { UiSize.Set(p, 1f); changed = true; } }
            y += 8; float bx = w.x + 30; bool B(string t, float bw) { var r = new Rect(bx, y, bw, 38); bx += bw + 10; return Kit.Button(r, t, true, true); }
            if (B("Small", 110)) { UiSize.Reset(UiSize.Normal * 0.75f); changed = true; } if (B("Normal", 110)) { UiSize.Reset(); changed = true; } if (B("Big", 110)) { UiSize.Reset(UiSize.Normal * 1.35f); changed = true; } if (B("Back", 230)) { _sizes = false; Pad.Page(); }
            if (changed) Settings.Apply(); Kit.End(keep); var pc = PlayerController.Instance; if (pc != null && Time.unscaledTime > _sampleAt) { _sampleAt = Time.unscaledTime + 1.3f; FloatingText.Say(pc.transform.position + Vector3.up * 2f, "125", new Color(1f, 0.85f, 0.5f), 20); }
        }
        static GUIStyle _small2; static GUIStyle Small2 => _small2 ??= new GUIStyle(Kit.Dim) { fontSize = 13, wordWrap = false, clipping = TextClipping.Clip };
        static GUIStyle _small; static GUIStyle Small => _small ??= new GUIStyle(GUI.skin.label) { font = Kit.Plain, fontSize = 11, alignment = TextAnchor.UpperLeft, wordWrap = true };
    }
}
