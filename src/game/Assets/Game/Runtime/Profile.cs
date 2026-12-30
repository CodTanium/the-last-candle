using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The window that opens when you talk to somebody. Left: the portrait card with trade, quest state and five facts to click. Right: name, short profile,
    /// what they say (golden words open a card, Lore.cs), questions as buttons, and the quest card with its line, progress, reward, Go here and Autorun.
    /// </summary>
    public static class Profile
    {
        static Npc _who; static string _quest = "", _text = ""; static float _at; static int _ask; public static int Ask { get => _ask; set => _ask = value; }

        /// <summary>The quest this person is about now: a reward, a new one, an open one, or a later one.</summary>
        public static QuestDef QuestOf(string id)
        {
            var l = QuestBook.Log; if (l == null) return null; return l.TurnInAt(id) ?? l.OfferFrom(id) ?? l.Active.FirstOrDefault(d => d.Giver == id || d.TurnIn == id) ?? l.Defs.Values.FirstOrDefault(d => d.Giver == id && l.Get(d.Id) == QuestState.Available);
        }

        // ---------------------------------------------------------------- the three answers, always from the quest itself
        public static string Chained(QuestDef q)
        {
            var c = Atlas.Chain(q); if (c.Count < 2) return "No. This is a quest of its own. When it is done, it is done."; int i = c.IndexOf(q); string s = $"Yes. This is part {i + 1} of {c.Count}.";
            if (i > 0) s += $" Before it: {c[i - 1].Title}."; return s + (i < c.Count - 1 ? $" After it: {c[i + 1].Title}, from {Guide.NameOf(c[i + 1].Giver)}." : " It is the last part.");
        }
        public static string Bring(QuestDef q)
        {
            if (q.Objectives.Any(o => o.Target == "salvage")) return "Yes. Bring five things you do not need, and ore and ashes for the anvil. Monsters drop all of it.";
            string s = "No. You do not have to bring me anything."; var map = q.Objectives.Any(o => o.Target is "remnant" or "The Beast Pens") ? "Fortress" : ""; var pc = PlayerController.Instance;
            if (map != "" && !Ways.Known(map)) { var g = CandlePortal.All.FirstOrDefault(p => p.Scene == map); if (g == null || !g.Lit) return $"Yes, for the road: two candle coins, one for each stone, to wake {(g != null ? g.Title : "the Gate of Embers")}. Bosses carry them, Odile sells them. You have {(pc != null ? pc.Bag.Count(Altar.CoinId) : 0)}."; }
            if (q.Objectives.Any(o => o.Kind is ObjectiveKind.Kill or ObjectiveKind.ClearCamp)) s += " But there is a fight in it: fill your flasks first."; else if (q.Objectives.Any(o => o.Kind == ObjectiveKind.Reach && o.Target.StartsWith("The ") || o.Target == "Ossuary Hall")) s += " But the halls are not empty: fill your flasks first."; return s;
        }
        public static string Todo(QuestDef q)
        {
            var l = QuestBook.Log; if (l.CanStart(q.Id)) return "First say yes. Then: " + string.Join(", then ", q.Objectives.Select(o => Low(o.Text))) + "."; var s = Guide.For(q); string t = s.Text + "."; if (s.Map != null && s.Map != Guide.Map) t += " That is in " + Guide.MapName(s.Map) + "."; if (!string.IsNullOrEmpty(s.Hint) && !s.Hint.StartsWith("Go to ")) t += " " + s.Hint + "."; return t;
        }
        static string Low(string t) => t.Length > 1 ? char.ToLower(t[0]) + t.Substring(1) : t;

        // ---------------------------------------------------------------- what is asked and said
        /// <summary>The five small facts on the card and what the person answers when you ask about one.</summary>
        static readonly (string name, System.Func<People, string> get, string ask)[] Facts = { ("Age", p => p.Age, "You ask about their age."), ("Home", p => p.Home, "You ask where they live."), ("Family", p => p.Family, "You ask about family."), ("Loves", p => p.Loves, "You ask what makes them happy."), ("Fears", p => p.Fears, "You ask what they are afraid of.") };
        const int Fact = 10, Story = 20, News = 21; static readonly HashSet<string> _asked = new HashSet<string>(); static Lore.Entry _card; static float _open, _cardAt; static int _news;
        static string Dot(string t) => t.Length > 0 && ".?!".IndexOf(t[t.Length - 1]) >= 0 ? t : t + ".";
        /// <summary>One thing that happens in the realm now, another one each time you ask.</summary>
        static string Rumour() { var l = Tidings.Rows().Where(r => r.Key is not ("farm" or "stand" or "sky")).ToList(); var r = l[_news % l.Count]; return $"Have you heard? {Dot(r.State)} They say: {Dot(r.More)}"; }
        static string Words(Npc n, People who, QuestDef q, bool ready, bool offer)
        {
            if (Chat.On) return Chat.Text; if (_ask >= Fact && _ask < Fact + Facts.Length && who != null) { var f = Facts[_ask - Fact]; return $"{f.ask} {Dot(f.get(who))}"; } if (_ask == News) return Rumour(); if (_ask == Story && who != null) return n.Idle;
            if (q != null && _ask is > 0 and < 4) return _ask == 1 ? Chained(q) : _ask == 2 ? Bring(q) : ready ? "Nothing more. Take the reward." : Todo(q); return ready ? q.Outro : offer ? q.Intro : n.Idle;
        }

        // ---------------------------------------------------------------- text with words to click
        struct Bit { public string T; public Rect R; public Lore.Entry E; public int From; } sealed class Flow { public readonly List<Bit> Bits = new List<Bit>(); public string Of = ""; public float W, H; } static readonly Flow _talk = new Flow(), _tale = new Flow(); static GUIStyle _say;
        static void Lay(Flow f, string text, float w, string self, int size)
        {
            _say ??= new GUIStyle(Kit.Text) { wordWrap = false }; _say.fontSize = size; if (f.Of == text && Mathf.Abs(f.W - w) < 1f) return; f.Of = text; f.W = w; f.Bits.Clear(); float x = 0, y = 0, gap = _say.CalcSize(new GUIContent("a b")).x - _say.CalcSize(new GUIContent("ab")).x, lh = size * 1.4f; int at = 0; var used = new HashSet<string>();
            foreach (var line in text.Split('\n')) { var ws = line.Split(' '); for (int i = 0; i < ws.Length;) { var e = Lore.Find(ws, i, self, out int n); if (e != null && !used.Add(e.Title)) e = null; if (e == null) n = 1; for (int k = 0; k < n; k++) { var t = ws[i + k]; float tw = _say.CalcSize(new GUIContent(t)).x; if (x > 0 && x + tw > w) { x = 0; y += lh; } f.Bits.Add(new Bit { T = t, R = new Rect(x, y, tw + 1, lh), E = e, From = at }); x += tw + gap; at += t.Length + 1; } i += n; } x = 0; y += lh; } f.H = y;
        }
        static void Say(Flow f, Rect r, int shown, Color plain, int size)
        {
            _say.fontSize = size; Lore.Entry over = null; foreach (var b in f.Bits) if (b.E != null && new Rect(r.x + b.R.x, r.y + b.R.y, b.R.width, b.R.height).Contains(Pad.Mouse)) over = b.E;
            foreach (var b in f.Bits)
            {
                if (b.From >= shown) break; var q = new Rect(r.x + b.R.x, r.y + b.R.y, b.R.width + 8, b.R.height); bool link = b.E != null, hot = link && b.E == over; _say.normal.textColor = hot ? Color.white : link ? Kit.Gold : plain; UiText.Label(q, b.From + b.T.Length <= shown ? b.T : b.T.Substring(0, shown - b.From), _say); if (!link) continue; Kit.Fill(new Rect(q.x, q.y + size + 4, b.R.width, hot ? 2 : 1), hot ? Color.white : new Color(1f, 0.82f, 0.45f, 0.55f));
                bool hit = Pad.Hit(new Rect(q.x, q.y, b.R.width, q.height)); if (hot && Pad.Active) Pad.Frame(new Rect(q.x, q.y, b.R.width, q.height)); if (hot && Event.current.type == EventType.MouseDown && Event.current.button == 0) { hit = true; Event.current.Use(); } if (hit) { _card = _card == b.E ? null : b.E; _cardAt = Time.unscaledTime; Sfx.Play("ui", Vector3.zero, 0.5f, 1.2f); }
            }
            _say.normal.textColor = Kit.Bone;
        }

        // ---------------------------------------------------------------- small parts
        static void L(Rect r, string t, GUIStyle st, Color c, int size) { var k = st.normal.textColor; int f = st.fontSize; st.normal.textColor = c; st.fontSize = size; UiText.Label(r, t, st); st.normal.textColor = k; st.fontSize = f; }
        /// <summary>A round question button; ticked when it was asked before.</summary>
        static bool Topic(ref float x, float y, string icon, string t, bool on, bool asked, Color c)
        {
            int f = Kit.Dim.fontSize; Kit.Dim.fontSize = 15; float w = Kit.Dim.CalcSize(new GUIContent(t)).x + 58; Kit.Dim.fontSize = f; var r = new Rect(x, y, w, 36); x += w + 10; bool over = r.Contains(Pad.Mouse); if (on) UiArt.Draw(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), Kit.Glow, new Color(c.r, c.g, c.b, 0.4f)); Kit.Fill(new Rect(r.x, r.y, r.width, r.height), on ? new Color(c.r * 0.5f, c.g * 0.4f, c.b * 0.3f, 0.95f) : over ? new Color(0.2f, 0.13f, 0.07f, 0.95f) : new Color(0.07f, 0.05f, 0.042f, 0.92f)); Kit.Fill(new Rect(r.x, r.y, 3, r.height), c); Kit.Fill(new Rect(r.x, r.yMax - 1, r.width, 1), new Color(c.r, c.g, c.b, over || on ? 0.9f : 0.35f));
            Icon(new Rect(r.x + 10, r.y + 6, 24, 24), icon, c); L(new Rect(r.x + 42, r.y + 9, w - 46, 22), t, Kit.Dim, on || over ? Color.white : asked ? Kit.Soft : Kit.Bone, 15); if (asked && !on) UiArt.Draw(new Rect(r.xMax - 12, r.y + 4, 7, 7), Kit.Glow, Color.white); bool hit = Pad.Hit(r); if (over && Pad.Active) Pad.Frame(r); if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { hit = true; Event.current.Use(); } if (hit) Sfx.Play("ui", Vector3.zero, 0.5f, 1.1f); return hit;
        }
        static void Icon(Rect r, string icon, Color c) { var p = Tidings.Pic(icon); if (p != null) UiArt.Draw(r, p, icon.StartsWith("farm_") ? Color.white : c); }
        static void Choose(Npc n, int ask) { if (ask == News) _news++; _ask = ask; _asked.Add(n.Id + ask); _card = null; }

        public static void Draw(Npc n)
        {
            var log = QuestBook.Log; var pc = PlayerController.Instance; var q = QuestOf(n.Id); bool ready = q != null && log.Get(q.Id) == QuestState.ReadyToTurnIn && log.TurnInAt(n.Id) == q, offer = q != null && log.OfferFrom(n.Id) == q && !ready, chat = Chat.On; float now = Time.unscaledTime;
            if (_who != n || now - _seen > 0.5f) { _open = now; _asked.Clear(); _card = null; _news = n.Id.Length; } _seen = now; if (_who != n || _quest != (q?.Id ?? "")) { _who = n; _quest = q?.Id ?? ""; _ask = 0; _card = null; }
            float k0 = Mathf.Clamp01((now - _open) / 0.28f), ease = 1f - (1f - k0) * (1f - k0) * (1f - k0); if (_open == now) _high = 700f; var w = new Rect(90, 450 - _high / 2 + 34f * (1f - ease), 1420, _high); var keep = Kit.Begin(0.42f * ease, new Rect(90, 56, 1420, 788)); var gc = GUI.color; GUI.color = new Color(1, 1, 1, ease); Kit.Window(w, null); var who = People.Get(n.Id); string trade = who != null ? who.Trade : n.Merchant != "" ? "Trader" : n.Role == "guard" ? "Guard" : "Lives here"; var (badge, tint) = Lore.Badge(trade);
            string text = Words(n, who, q, ready, offer); if (_text != text) { _text = text; _at = now; }

            // ---- the card on the left: face, name, trade, facts to click
            var face = new Rect(w.x + 28, w.y + 28, 330, 408); float beat = 0.5f + 0.5f * Mathf.Sin(now * 2.2f); UiArt.Draw(new Rect(face.x - 46, face.y - 46, face.width + 92, face.height + 92), Kit.Glow, new Color(tint.r, tint.g, tint.b, 0.22f + 0.12f * beat)); Kit.Fill(new Rect(face.x - 4, face.y - 4, face.width + 8, face.height + 8), Kit.Bronze); Kit.Fill(new Rect(face.x - 1, face.y - 1, face.width + 2, face.height + 2), new Color(tint.r * 0.6f, tint.g * 0.6f, tint.b * 0.6f)); Kit.Fill(face, new Color(0.05f, 0.04f, 0.035f)); var pic = HeroPortrait.Picture; if (pic != null) GUI.DrawTexture(face, pic, ScaleMode.ScaleAndCrop); UiArt.Draw(face, Kit.Edge, new Color(0, 0, 0, 0.6f));
            for (int i = 0; i < 4; i++) { var g = new Vector2(i % 2 == 0 ? face.x - 2 : face.xMax + 2, i < 2 ? face.y - 2 : face.yMax + 2); DungeonMap.Diamond(g, 13f, Kit.Gold); } GUI.color = new Color(1, 1, 1, ease);
            var plate = new Rect(face.x, face.yMax - 62, face.width, 62); Kit.Fill(plate, new Color(0.02f, 0.015f, 0.012f, 0.82f)); Kit.Fill(new Rect(plate.x, plate.y, plate.width, 2), tint); Icon(new Rect(plate.x + 12, plate.y + 11, 40, 40), badge, tint); int tf = Kit.Text.fontSize; Kit.Text.fontSize = 18; float hh = Kit.Text.CalcHeight(new GUIContent(trade), plate.width - 74); if (hh > 48f) Kit.Text.fontSize = 15; hh = Kit.Text.CalcHeight(new GUIContent(trade), plate.width - 74); UiText.Label(new Rect(plate.x + 64, plate.center.y - hh / 2, plate.width - 74, hh), trade, Kit.Text); Kit.Text.fontSize = tf;
            // the state of their quest, on the picture
            if (q != null) { var (t, c) = ready ? ("Reward waits", new Color(0.55f, 0.95f, 0.45f)) : offer ? ("New quest", Kit.Gold) : log.Get(q.Id) == QuestState.Available ? ("Later", Kit.Soft) : ("Quest is running", new Color(0.55f, 0.8f, 1f)); var r = new Rect(face.x + 10, face.y + 10, 150, 28); Kit.Fill(r, new Color(0.03f, 0.02f, 0.018f, 0.86f)); Kit.Fill(new Rect(r.x, r.y, 3, r.height), c); if (ready || offer) UiArt.Draw(new Rect(r.x - 14, r.y - 14, r.width + 28, r.height + 28), Kit.Glow, new Color(c.r, c.g, c.b, 0.12f + 0.2f * beat)); L(new Rect(r.x + 12, r.y + 5, 134, 20), t, Kit.Dim, c, 15); }
            float fy = face.yMax + 14; if (who != null) for (int i = 0; i < Facts.Length; i++)
            {
                var f = Facts[i]; string v = f.get(who); int size = 14; Kit.Dim.fontSize = size; float vh = Mathf.Min(38f, Kit.Dim.CalcHeight(new GUIContent(v), face.width - 92)); Kit.Dim.fontSize = 15; var r = new Rect(face.x, fy, face.width, vh + 12); fy += r.height + 4; bool on = _ask == Fact + i && !chat, over = !chat && r.Contains(Pad.Mouse); Kit.Fill(r, on ? new Color(0.24f, 0.15f, 0.06f, 0.95f) : over ? new Color(0.15f, 0.1f, 0.06f, 0.95f) : new Color(0.05f, 0.037f, 0.03f, 0.85f)); Kit.Fill(new Rect(r.x, r.y, 3, r.height), on || over ? Kit.Gold : Kit.Bronze); L(new Rect(r.x + 12, r.y + 6, 66, 20), f.name, Kit.Dim, Kit.Bronze, size); L(new Rect(r.x + 78, r.y + 6, face.width - 92, vh), v, Kit.Dim, on || over ? Color.white : Kit.Bone, size);
                if (chat) continue; bool hit = Pad.Hit(r); if (over && Pad.Active) Pad.Frame(r); if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { hit = true; Event.current.Use(); } if (hit) { Choose(n, Fact + i); Sfx.Play("ui", Vector3.zero, 0.5f, 1.1f); }
            }

            // ---- the right side: name, who it is, what is said
            float x = face.xMax + 36, ww = w.xMax - x - 34, y = w.y + 20; L(new Rect(x, y, ww, 54), n.DisplayName, Kit.Head, Kit.Gold, 46); y += 56; Kit.Fill(new Rect(x, y, ww * ease, 2), tint); y += 10;
            string story = who != null ? who.Story : "A face you have seen before. They have not told you much yet."; Lay(_tale, story, ww, n.Id, 16); Say(_tale, new Rect(x, y, ww, _tale.H), story.Length, Kit.Soft, 16); y += _tale.H + 12;
            Lay(_talk, text, ww - 44, n.Id, 22); float th = Mathf.Max(62f, _talk.H); var box = new Rect(x, y, ww, th + 26); Kit.Fill(box, new Color(0.03f, 0.022f, 0.018f, 0.72f)); Kit.Fill(new Rect(x, y, 4, box.height), tint); { var m = GUI.matrix; DungeonMap.Diamond(new Vector2(x, y + 24), 16f, tint); GUI.matrix = m; GUI.color = new Color(1, 1, 1, ease); }
            int shown = (int)((now - _at) * 95f); bool talking = shown < text.Length; Say(_talk, new Rect(x + 24, y + 13, ww - 44, th), shown, Kit.Bone, 22); if (talking) for (int i = 0; i < 3; i++) UiArt.Draw(new Rect(box.xMax - 50 + i * 13, box.yMax - 18 - 4f * Mathf.Max(0f, Mathf.Sin(now * 9f - i)), 9, 9), Kit.Glow, new Color(tint.r, tint.g, tint.b, 1f)); if (talking && box.Contains(Pad.Mouse) && Event.current.type == EventType.MouseDown) { _at = -99f; Event.current.Use(); } y = box.yMax + 12;

            void Fit(float right) { if (Event.current.type == EventType.Repaint) _high = Mathf.Lerp(_high, Mathf.Clamp(Mathf.Max(fy, right + 70f) - w.y + 14f, 600f, 800f), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)); }
            float bx = x, by = w.yMax - 62; bool B(string t, float bw, bool on = true) { var r = new Rect(bx, by, bw, 42); bx += bw + 10; return Kit.Button(r, t, on); }
            if (chat)
            {
                if (_card != null) y = Card(x, y, ww); var c = Chat.Choices; if (Chat.Waiting) { if (B(Pad.Active ? "Go on" : "Go on (E)", 170)) Chat.Next(); } else for (int i = 0; i < c.Count; i++) if (Kit.Button(new Rect(x, y + i * 48, ww, 40), c[i].Line.TextWithoutCharacterName.Text)) { Chat.Pick(i); break; }
                Fit(y + (Chat.Waiting ? 0 : c.Count * 48)); if (Kit.Button(new Rect(w.xMax - 174, by, 140, 42), "Leave")) Npc.Close(); GUI.color = gc; Kit.End(keep); return;
            }

            // ---- questions as buttons, never the same row for everybody
            float tx = x; bool T(int ask, string icon, string t, Color c) { bool hit = Topic(ref tx, y, icon, t, _ask == ask, _asked.Contains(n.Id + ask), c); if (hit) Choose(n, _ask == ask && ask != News ? 0 : ask); return hit; }
            if (q != null) { T(3, "eye", ready ? "Is it done?" : offer ? "What must I do?" : "What do I do now?", Kit.Gold); T(1, "coin", "Is it a chain?", new Color(0.55f, 0.8f, 1f)); T(2, "farm_med_yarrow", "Must I bring something?", new Color(0.6f, 0.9f, 0.45f)); } if (_ask != 0 || q == null) T(q != null ? 0 : Story, badge, q != null ? "Say it again" : "How are you?", tint); T(News, "sun", "What is new?", new Color(0.85f, 0.65f, 1f)); y += 48;
            if (_card != null) y = Card(x, y, ww);
            if (q != null) y = Quest(q, ready, offer, x, y, ww); else if (_card == null) { var r = new Rect(x, y, ww, 84); Kit.Fill(r, new Color(0.04f, 0.03f, 0.026f, 0.6f)); L(new Rect(r.x + 18, r.y + 10, ww - 36, 24), "No quest here today", Kit.Head, Kit.Soft, 22); var f = Guide.Focus; L(new Rect(r.x + 18, r.y + 42, ww - 300, 34), "Click a golden word, or a line under the picture." + (f != null ? $" Your quest now: {f.Title}." : ""), Kit.Dim, Kit.Soft, 15); if (f != null && Guide.Now.At != null && Kit.Button(new Rect(r.xMax - 190, r.y + 24, 174, 38), "Autorun to it")) { Npc.Close(); AutoRun.Go(); } y = r.yMax; }
            Fit(y);

            // ---- what can be done
            if (ready && B("Take the reward", 190)) { string id = q.Id; QuestBook.TurnIn(id); Guide.Refresh(); var next = Atlas.Chain(q).SkipWhile(d => d != q).Skip(1).FirstOrDefault(); if (next != null) Guide.Follow(next.Id); }
            else if (offer && B("I will do it", 170)) { QuestBook.Accept(q.Id); Guide.Follow(q.Id); Juice.Quest(false); Hud.Toast("New quest: " + q.Title); Choose(n, 3); }
            if (Chat.Knows(n.Id) && B("Talk", 100)) { _card = null; Chat.Begin(n.Id); }
            if (n.Merchant != "" && B("Trade", 110)) { Npc.Close(); BackpackUi.Show(BackpackUi.Mode.Shop, n.Merchant); } if (n.Service == "smith" && B("Enchant", 120)) { Npc.Close(); BackpackUi.Show(BackpackUi.Mode.Enchant); } if (n.Id == "bertil" && B("The board", 130)) { Npc.Close(); FarmUi.Show("board"); } if (n.Id is "bertil" or "selene" && B("Buy seeds", 130)) { Npc.Close(); FarmUi.Show("seeds"); } if (n.Id == "lysander") { if (B("Auction house", 170)) { Npc.Close(); MarketUi.Show(); } if (MarketBook.M.Waiting > 0 && B($"The counter ({MarketBook.M.Waiting})", 170)) { Npc.Close(); MarketUi.Show(3); } } if (n.Id == Carriage.Who && B("See the goods", 160)) { Npc.Close(); FarmUi.Show("carriage"); } if (n.Id == "hald" && B("Rent a floor", 150)) { Npc.Close(); FarmUi.Show("lets"); } if (n.Id == "corvo" && B("To the arena", 160)) { Npc.Close(); Session.Travel("Arena"); } if (n.Id == "tolla" && Arena.Current != null) { if (B(Arena.Current.Wave == 0 ? "Call the first wave" : $"Call wave {Arena.Current.Wave + 1}", 190)) { Npc.Close(); Arena.Current.Next(); } if (B("Auctions", 120)) { Npc.Close(); MarketUi.Show(); } if (B("Go home", 120)) { Npc.Close(); Arena.Leave(); } } if (n.Id == "varro" && Colosseum.Current != null && Colosseum.Current.Resting) { var co = Colosseum.Current; if (B(co.Wave == 0 || co.Wave >= Colosseum.Last ? "Begin the games" : $"Begin show {co.Wave + 1}", 170)) { Npc.Close(); co.Next(); } foreach (var st in Colosseum.Starts) if (st > 1 && st != co.Wave + 1 && B("From " + st, 90)) { Npc.Close(); co.Next(st); break; } } if (n.Id == "aurelie" && B("Fly", 100)) { Npc.Close(); FlightStop.Get("bridge")?.Use(); }
            if (n.Merchant == "" && n.Look != "none" && !ready && B("Sell", 90)) { Npc.Close(); BackpackUi.Buyer(n.DisplayName); }
            if (n.Role == "healer" && pc != null && B("Heal and refill", 170)) { pc.Potions.Refill(pc.Potions.Max); pc.Actor.Health.Heal(9999f); Hud.Toast("Healed, flasks refilled"); }
            if (Kit.Button(new Rect(w.xMax - 174, by, 140, 42), Pad.Active ? "Leave (B)" : "Leave (E)")) Npc.Close(); GUI.color = gc; Kit.End(keep);
        }
        static float _seen, _high = 700f; /// <summary>Opens the card of a word (tests).</summary>
        public static void Open(string word) { _card = Lore.Find(new[] { word }, 0, "", out _); _cardAt = Time.unscaledTime; }

        /// <summary>The small card of a word that was clicked.</summary>
        static float Card(float x, float y, float ww)
        {
            var e = _card; float k = Mathf.Clamp01((Time.unscaledTime - _cardAt) / 0.2f); var r = new Rect(x, y, ww, 92); var (_, c) = Lore.Badge(e.Kind); if (e.Npc == "") c = Kit.Gold; Kit.Fill(r, new Color(0.13f, 0.085f, 0.045f, 0.95f * k)); Kit.Fill(new Rect(r.x, r.y, r.width * k, 2), c); var ic = new Rect(r.x + 14, r.y + 15, 62, 62); UiArt.Draw(ic, Kit.Well, Color.white); Icon(new Rect(ic.x + 7, ic.y + 7, 48, 48), e.Icon, c); L(new Rect(r.x + 92, r.y + 8, 460, 28), e.Title, Kit.Head, Kit.Gold, 24); int hs = Kit.Head.fontSize; Kit.Head.fontSize = 24; float tw = Kit.Head.CalcSize(new GUIContent(e.Title)).x; Kit.Head.fontSize = hs; L(new Rect(r.x + 106 + tw, r.y + 14, 360, 20), e.Kind, Kit.Dim, c, 14); L(new Rect(r.x + 92, r.y + 38, ww - 270, 48), e.Text, Kit.Dim, Kit.Bone, 15);
            var at = e.At?.Invoke(); if (at is Vector3 p) { if (Kit.Button(new Rect(r.xMax - 164, r.y + 12, 150, 32), "Mark on the map")) { Guide.SetPin(p, e.Title); Hud.Toast("Marked: " + e.Title); _card = null; } if (Kit.Button(new Rect(r.xMax - 164, r.y + 50, 150, 32), "Autorun there")) { Guide.SetPin(p, e.Title); Npc.Close(); AutoRun.Go(); } } else if (e.Npc != "" || e.Kind == "place") L(new Rect(r.xMax - 164, r.y + 32, 150, 40), "not in this part of the realm", Kit.Mid, Kit.Soft, 13); return r.yMax + 10;
        }

        /// <summary>The legendary piece a part of a long quest line pays with: picture, name, what it does, and how many of the set you have.</summary>
        public static float Prize(QuestDef q, float x, float y, float ww)
        {
            var d = ItemDb.Get(q.Reward); if (d == null) return y; var c = BackpackUi.Rar[d.rarity]; Kit.Fill(new Rect(x, y, ww, 50), new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f, 0.8f)); Kit.Fill(new Rect(x, y, 3, 50), c); var ic = BackpackUi.Icon(d.icon); if (ic != null) UiArt.Draw(new Rect(x + 10, y + 3, 44, 44), ic, Color.white); L(new Rect(x + 64, y + 4, ww - 70, 22), d.name, Kit.Text, c, 17);
            ItemDb.Sets.TryGetValue(d.set, out var set); var parts = Atlas.Chain(q); int have = parts.Count(p => p.Reward != "" && QuestBook.Log.Get(p.Id) == QuestState.Done); string t = Powers.Text(d.power) ?? (set != null ? $"The whole set: {set.All.Last().Say}" : d.desc); if (set != null) L(new Rect(x, y + 4, ww - 10, 22), $"{set.name}  {have} / {set.pieces}", Kit.Right, Kit.Gold, 14); L(new Rect(x + 64, y + 26, ww - 70, 20), t, Kit.Dim, Kit.Soft, 13); return y + 54;
        }
        /// <summary>The quest card: title, line of parts, what to do with progress, reward, and the way there.</summary>
        static float Quest(QuestDef q, bool ready, bool offer, float x, float y, float ww)
        {
            var log = QuestBook.Log; var c = Atlas.Chain(q); var live = log.Defs[q.Id]; bool later = log.Get(q.Id) == QuestState.Available && !offer; float h = 52 + (c.Count > 1 ? 54 : 0) + live.Objectives.Count * 27 + 50 + (q.Reward != "" ? 58 : 0); var box = new Rect(x, y, ww, h); Kit.Fill(box, new Color(0.045f, 0.033f, 0.027f, 0.82f)); Kit.Fill(new Rect(box.x, box.y, box.width, 2), ready ? new Color(0.55f, 0.95f, 0.45f) : Kit.Gold); L(new Rect(x + 18, y + 10, ww - 300, 32), q.Title, Kit.Head, Kit.Gold, 28);
            var g = new Rect(box.xMax - 268, y + 10, 252, 30); Icon(new Rect(g.x, g.y, 28, 28), "coin", Kit.Gold); L(new Rect(g.x + 36, g.y + 4, 100, 22), $"{q.Gold} ashes", Kit.Dim, Kit.Bone, 16); Icon(new Rect(g.x + 134, g.y, 28, 28), "sun", new Color(0.6f, 0.8f, 1f)); L(new Rect(g.x + 170, g.y + 4, 90, 22), $"{q.Xp} xp", Kit.Dim, Kit.Bone, 16); y += 50;
            if (c.Count > 1)   // the quest line: a stone for each part, joined by a line
            {
                float step = Mathf.Min(230f, (ww - 30) / c.Count); for (int i = 0; i < c.Count; i++)
                {
                    var m = new Vector2(x + 16 + step * (i + 0.5f), y + 12); var st = log.Get(c[i].Id); bool me = c[i] == q; var col = st == QuestState.Done ? new Color(0.5f, 0.85f, 0.5f) : me ? Kit.Gold : new Color(0.5f, 0.45f, 0.4f); if (i > 0) Kit.Fill(new Rect(m.x - step + 14, m.y - 1, step - 28, 2), log.Get(c[i - 1].Id) == QuestState.Done ? new Color(0.5f, 0.85f, 0.5f, 0.8f) : new Color(0.5f, 0.42f, 0.3f, 0.7f)); if (me) UiArt.Draw(new Rect(m.x - 30, m.y - 30, 60, 60), Kit.Glow, new Color(1f, 0.8f, 0.4f, 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f)));
                    var gc = GUI.color; DungeonMap.Diamond(m, me ? 22f : 16f, col); GUI.color = gc; L(new Rect(m.x - step / 2, m.y + 14, step, 20), c[i].Title, Kit.Mid, me ? Color.white : Kit.Soft, 14);
                }
                y += 54;
            }
            foreach (var o in live.Objectives) { bool done = o.Complete || ready; var r = new Rect(x + 20, y + 3, 16, 16); Kit.Fill(r, done ? new Color(0.45f, 0.8f, 0.4f) : new Color(0.25f, 0.2f, 0.15f)); Kit.Fill(new Rect(r.x + 3, r.y + 3, 10, 10), done ? new Color(0.75f, 1f, 0.6f) : new Color(0.07f, 0.05f, 0.04f)); L(new Rect(x + 48, y, ww - 260, 22), o.Text, Kit.Text, done ? Kit.Soft : Kit.Bone, 17); if (o.Need > 1) { var b = new Rect(box.xMax - 200, y + 5, 180, 12); Kit.Fill(b, new Color(0.02f, 0.015f, 0.012f)); Kit.Fill(new Rect(b.x + 1, b.y + 1, (b.width - 2) * Mathf.Clamp01(o.Have / (float)o.Need), 10), Kit.Gold); L(new Rect(b.x, b.y - 5, b.width, 20), $"{Mathf.Min(o.Have, o.Need)} / {o.Need}", Kit.Mid, Color.white, 12); } y += 27; }
            if (q.Reward != "") y = Prize(q, x + 18, y + 4, ww - 36);
            var s = Guide.For(q); bool can = s.At != null && !later; L(new Rect(x + 18, y + 12, ww - 370, 24), later ? $"First: {(q.Requires != "" ? log.Defs[q.Requires].Title : "something else")}" : ready ? "Done. The reward is below." : offer ? "Say yes and it goes into your log." : s.Text + (s.Hint != null && s.Hint != "" ? $" ({s.Hint})" : ""), Kit.Dim, Kit.Soft, 15);
            if (!ready && !offer && !later) { if (Kit.Button(new Rect(box.xMax - 338, y + 6, 150, 36), "Go here", can)) { Guide.Follow(q.Id); Npc.Close(); Hud.Toast("Marked: " + s.Text); Sfx.Play("key", Vector3.zero, 0.5f, 1.3f); } if (Kit.Button(new Rect(box.xMax - 178, y + 6, 162, 36), "Autorun there", can)) { Guide.Follow(q.Id); Npc.Close(); AutoRun.Go(); } }
            return box.yMax + 10;
        }
    }
}
