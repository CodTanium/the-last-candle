using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The backpack window of MasimousII: worn gear around the living hero, 100 cells, drag and drop, marks, salvage and forge.
    /// The left side changes with the mode: worn gear, stash, shop or enchanting.
    /// </summary>
    public sealed partial class BackpackUi : MonoBehaviour
    {
        public enum Mode { Bag, Stash, Shop, Enchant }
        public static readonly Color[] Rar = { new Color(0.78f, 0.76f, 0.72f), new Color(0.4f, 0.85f, 0.4f), new Color(0.4f, 0.62f, 1f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.72f, 0.2f), new Color(1f, 0.95f, 0.5f) }; static readonly string[] RarName = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Gold" };
        static readonly Color Gold = new Color(1f, 0.82f, 0.45f), Bone = new Color(0.93f, 0.86f, 0.72f), Dim = new Color(0.82f, 0.75f, 0.63f), Ink = new Color(0.045f, 0.036f, 0.032f, 0.97f), Good = new Color(0.45f, 1f, 0.45f), Bad = new Color(1f, 0.45f, 0.38f);
        static BackpackUi _i; static Mode _mode; static GameData.Merchant _shop; public static bool Open { get; private set; } public static Mode Now => _mode;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { Open = false; if (_i == null) { _i = new GameObject("BackpackUi").AddComponent<BackpackUi>(); DontDestroyOnLoad(_i.gameObject); } }
        /// <summary>Somebody who is no trader: sells nothing, buys for about half of what a trader pays.</summary>
        public static void Buyer(string who) { Show(Mode.Shop); _buyer = who; }
        static string _buyer = ""; public static string By = ""; public static void Show(Mode m, string merchant = null) { if (Application.isEditor) By = new System.Diagnostics.StackTrace(1, false).ToString().Replace("\n", " <- "); Boot(); _mode = m; _buyer = ""; _shopTab = 0; _shop = merchant == null ? null : GameData.Merchants.FirstOrDefault(x => x.name == merchant); Open = true; Npc.Close(); Sfx.Play("ui", Vector3.zero, 0.6f); }
        public static void Hide() { Open = false; if (_i != null) { _i._drag = null; _i._ench = null; _i._select = false; _i._news = ""; } }

        static readonly Dictionary<string, Texture2D> _icons = new Dictionary<string, Texture2D>();
        public static Texture2D Icon(string n) { if (string.IsNullOrEmpty(n)) return null; if (_icons.TryGetValue(n, out var t) && t != null) return t; return _icons[n] = Resources.Load<Texture2D>("UI/Items/" + n) ?? Resources.Load<Texture2D>("UI/Items/" + n.Replace('-', '_').Replace('/', '_')); }

        ItemStack _drag; ItemStack[] _dragFrom; int _dragAt; string _dragSlot; Vector2 _downAt; ItemStack _tip; string _tipPrice = ""; bool _tipWorn; ItemStack _ench; string _msg = ""; float _msgAt;
        void Say(string s) { _msg = s; _msgAt = Time.unscaledTime; }

        void Update()
        {
            if (PlayerController.Instance == null) return; if (Pad.Bag) { if (Open) Hide(); else Show(Mode.Bag); }
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return;
            ChooseKeys(PlayerController.Instance); if (!Pad.Typing && (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)) { if (Open) Hide(); else Show(Mode.Bag); }
        }

        static GUIStyle _title, _head, _c, _l, _r, _small, _wrap;
        static void Styles()
        {
            if (_title != null) return; var pirata = Resources.Load<Font>("UI/Fonts/PirataOne-Regular"); GUIStyle S(int size, TextAnchor a, Color c, bool bold = false, Font f = null) => new GUIStyle(GUI.skin.label) { alignment = a, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, font = f != null ? f : GUI.skin.label.font, padding = new RectOffset(0, 0, 0, 0), normal = { textColor = c }, clipping = TextClipping.Overflow };
            var easy = Kit.Plain; _title = S(38, TextAnchor.MiddleCenter, Gold, false, pirata); _head = S(26, TextAnchor.MiddleLeft, Gold, false, pirata); _c = S(14, TextAnchor.MiddleCenter, Bone); _l = S(15, TextAnchor.MiddleLeft, Dim, false, easy); _r = S(15, TextAnchor.MiddleRight, Bone, true, easy); _small = S(14, TextAnchor.LowerRight, Color.white, true, easy); _wrap = S(14, TextAnchor.UpperLeft, Bone, false, easy); _wrap.wordWrap = true;
        }
        static void Fill(Rect r, Color c) => UiArt.Draw(r, Texture2D.whiteTexture, c);
        static void Panel(Rect r, string title) { Kit.Window(r, title, title != null); }
        static bool Btn(Rect r, string t, bool on = true) => Kit.Button(r, t, on);

        void OnGUI()
        {
            var pc = PlayerController.Instance; if (!Open || pc == null || PauseMenu.Open) return; GUI.depth = -5; UiArt.Skin(); Styles(); float s = Mathf.Min(Screen.width / 1600f, Screen.height / 900f); var keep = GUI.matrix; GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1600f * s) / 2f, (Screen.height - 900f * s) / 2f, 0), Quaternion.identity, new Vector3(s, s, 1));
            GUI.matrix = Matrix4x4.identity; Kit.Begin(_mode == Mode.Bag ? 0f : 0.3f, new Rect(30, 20, 1540, 860)); _tip = null; _tipPrice = ""; var L = new Rect(30, 30, 560, 840); var bag = pc.Bag; if (Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout) { _overSlot = null; _overArr = null; }
            // the right side: worn things on top, the backpack below; the left side only when there is a trader, a stash or an anvil
            var B = new Rect(930, 30, 640, 840); var D = new Rect(646, 30, 274, 840); _areas.Clear(); _areas.Add(Px(B));
            if (_mode != Mode.Bag) { _areas.Add(Px(L)); if (_mode == Mode.Stash) Stash(pc, L); else if (_mode == Mode.Shop) Shop(pc, L); else { Panel(L, "Anvil"); Smithy(pc, L); } } if (_mode == Mode.Bag) { var H = new Rect(352, 30, 568, 840); _areas.Add(Px(H)); HeroPage(pc, H); D = new Rect(68, 30, 274, 840); } if (_details) { _areas.Add(Px(D)); Side(pc, D); }
            Panel(B, "Inventory"); if (_mode == Mode.Bag) WornList(pc, new Rect(B.x + 19, B.y + 70, 602, 292)); else Doll(pc, B); float ty = B.y + 372; for (int i = 0; i < Tabs.Length; i++) { var tr = new Rect(B.x + 18 + i * 75.8f, ty, 73.5f, 28); if (Btn(tr, Tabs[i])) { _tab = i; _part = 0; if (_mode == Mode.Stash) _farmStash = i == FarmTab; } if (i == _tab) Fill(new Rect(tr.x + 8, tr.yMax - 4, tr.width - 16, 2), Gold); }
            _r.normal.textColor = Gold; _r.alignment = TextAnchor.MiddleLeft; UiText.Label(new Rect(B.x + 20, B.y + 403, 260, 22), $"{bag.Ashes:N0} ashes     " + (_tab == FarmTab ? $"{bag.Farm.Count(q => q != null)} / {Backpack.FarmSize}" : _tab > 0 ? $"{bag.Bag.Count(q => q != null && In(q.Def, _tab))} {Named[_tab]}" : $"{bag.Used} / {Backpack.Size}"), _r); _r.normal.textColor = Bone; _r.alignment = TextAnchor.MiddleRight; _l.alignment = TextAnchor.MiddleRight;
            if (_tab == GearTab && !_select) PartRow(B); else UiText.Label(new Rect(B.x + 200, B.y + 403, B.width - 220, 22), _select ? (Pad.Active ? "A: choose    B: close" : "Click: choose    Shift: a row    L: lock") : Pad.Active ? (_mode == Mode.Shop ? "X: sell    B: close" : _mode == Mode.Stash ? "X: put in the stash    B: close" : _mode == Mode.Enchant ? "X: lay on the anvil    B: close" : "A: wear or use    X: mark    B: close") : _mode == Mode.Shop ? "Sell: right click, or drag it to the left" : _mode == Mode.Stash ? "Right click: put in the stash" : _tab == FarmTab ? "Double click: eat or drink" : _mode == Mode.Enchant ? "Right click: lay on the anvil" : _tab is 2 or 3 ? "Double click: use    Space: choose    L: lock" : _tab is 5 or 6 ? "Space: choose    L: lock" : "Double click: wear    Space: choose    L: lock", _l); _l.alignment = TextAnchor.MiddleLeft;
            if (_tab == FarmTab) FarmBag(pc, new Rect(B.x + 19, B.y + 428, 604, 372)); else Grid(pc, bag.Bag, new Rect(B.x + 19, B.y + 428, 604, 372), 13, 46.4f); var y = B.y + 802; if (_tab != FarmTab && (_select || bag.Bag.Any(x => x != null && x.Marked))) ChooseRow(pc, B, y); else
            {
                float bx = B.x + 18; bool Low(string t, float w, bool on = true) { var r = new Rect(bx, y, w, 30); bx += w + 6; return Btn(r, t, on); }
                if (Low("Select & sell", 150, _tab != FarmTab)) { _select = true; _last = -1; } if (Low("Sort", 80)) { if (_tab == FarmTab) bag.SortFarm(bag.Farm); else bag.Sort(); } if (Low("Wear best", 120)) { int n = WearBest(pc); Say(n > 0 ? $"{n} better things put on" : "You already wear the best you have"); Sfx.Play("ui", Vector3.zero, 0.8f, 0.7f); }
                if (Low(_details ? "Hide details" : "Details", 118)) _details = !_details; if (Low(Pad.Active ? "Close (B)" : "Close (I)", 110)) { Hide(); GUI.matrix = keep; return; }
            }
            if (Time.unscaledTime - _msgAt < 4f) { Fill(new Rect(B.x + 120, B.y + 338, B.width - 240, 26), new Color(0f, 0f, 0f, 0.8f)); _c.normal.textColor = Gold; UiText.Label(new Rect(B.x, B.y + 339, B.width, 24), _msg, _c); _c.normal.textColor = Bone; }
            Drop(pc); if (_drag != null && Event.current.type == EventType.Repaint)
            {
                var m = Event.current.mousePosition; var ic = Icon(_drag.Def.icon); if (ic != null) GUI.DrawTexture(new Rect(m.x - 30, m.y - 30, 60, 60), ic); if ((m - _downAt).sqrMagnitude > 36f && _mode == Mode.Shop && L.Contains(m)) { bool sell = _dragSlot == null && Sellable(_drag); _c.normal.textColor = sell ? Gold : Bad; UiText.Label(new Rect(m.x - 120, m.y + 32, 240, 22), _dragSlot != null ? "Take it off first" : sell ? $"Sell for {SellPrice(_drag)} ashes" : "Nobody buys this", _c); _c.normal.textColor = Bone; }
                else if ((m - _downAt).sqrMagnitude > 36f && !Covered(m)) { _c.normal.textColor = _drag.Def.Quest ? Bad : Gold; UiText.Label(new Rect(m.x - 120, m.y + 32, 240, 22), _drag.Def.Quest ? "You must keep this" : _drag.Lock ? "It is locked" : "Drop on the ground", _c); _c.normal.textColor = Bone; }
            }
            else if (_tip != null) Tip(pc, _tip);
            if (Event.current.isMouse) Event.current.Use(); GUI.matrix = keep;
        }

        // ------------------------------------------------------------------ cells, drag and drop
        ItemStack[] _overArr; int _overAt; string _overSlot;
        void Cell(Rect r, ItemStack s, float power = 0f, bool dim = false)
        {
            bool over = r.Contains(Pad.Mouse); UiArt.Draw(r, Kit.Well, over ? new Color(1.35f, 1.25f, 1.1f) : Color.white); if (over && Pad.Active) Pad.Frame(r); if (s == null) return; int rar = s.Def.rarity; var edge = Rar[rar]; float a = dim ? 0.25f : 1f, beat = rar >= 4 ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.6f + r.x * 0.05f) : 1f; UiArt.Draw(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Kit.Glow, new Color(edge.r, edge.g, edge.b, (0.2f + 0.13f * rar) * a * beat)); var ec = new Color(edge.r, edge.g, edge.b, (over ? 1f : rar == 0 ? 0.3f : 0.8f) * a); float t = rar >= 3 || over ? 2 : 1;
            Fill(new Rect(r.x, r.y, r.width, t), ec); Fill(new Rect(r.x, r.yMax - t, r.width, t), ec); Fill(new Rect(r.x, r.y, t, r.height), ec); Fill(new Rect(r.xMax - t, r.y, t, r.height), ec);
            var ic = Icon(s.Def.icon); float k = Mathf.Min(r.width, r.height) - (over ? 2 : 7); if (ic != null) { var old = GUI.color; GUI.color = new Color(1, 1, 1, _drag == s || dim ? 0.25f : 1f); GUI.DrawTexture(new Rect(r.center.x - k / 2, r.center.y - k / 2, k, k), ic, ScaleMode.ScaleToFit); GUI.color = old; }
            if (s.Count > 1) UiText.Label(new Rect(r.x, r.y, r.width - 5, r.height - 3), s.Count.ToString(), _small); if (s.EnchLvl > 0) { _small.normal.textColor = Gold; UiText.Label(new Rect(r.x, r.y + 3, r.width - 5, 14), "+" + s.EnchLvl, _small); _small.normal.textColor = Color.white; }
            if (!dim && !s.Marked) { float z = Mathf.Clamp(r.width * 0.30f, 14f, 22f), sx = r.x + 2; foreach (var (sign, tint) in ItemSigns.For(s, r.width > 60f ? 3 : 2)) { UiArt.Draw(new Rect(sx, r.yMax - z - (s.Rank > 0 ? 6 : 1), z, z), ItemSigns.Pic(sign), tint); sx += z * 0.86f; } if (s.Def.set != "") UiArt.Draw(new Rect(r.xMax - z - 1, r.y + (s.EnchLvl > 0 ? 15 : 1), z, z), ItemSigns.Pic(ItemSigns.Sign.Crown), pc_SetFull(s.Def.set) ? Good : Gold); if (s.Def.Equippable && s.Def.lvl > (PlayerController.Instance?.Progress.Level ?? 99)) Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(0.5f, 0f, 0f, 0.3f)); }
            if (!dim) Signs(r, s); if (power > 0f && !dim && !_select) UiArt.Draw(new Rect(r.x + 3, r.y + 3, 16, 16), Up, Good); if (s.Marked) { Fill(new Rect(r.x + 3, r.yMax - 6, r.width - 6, 3), Bad); UiArt.Draw(r, Kit.Glow, new Color(1f, 0.15f, 0.1f, 0.35f)); }
        }
        static bool pc_SetFull(string id) => ItemDb.Sets.TryGetValue(id, out var d) && PlayerController.Instance != null && PlayerController.Instance.Bag.SetCount(id) >= d.pieces;
        static Texture2D _up; static Texture2D Up { get { if (_up != null) return _up; _up = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave }; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float u = Mathf.Abs(x - 15.5f), v = 31 - y; bool head = v > 3 && v < 17 && u < (v - 3) * 0.95f, leg = v >= 17 && v < 28 && u < 5; bool rim = v > 0 && v < 20 && u < v * 0.95f + 1 || v >= 17 && v < 31 && u < 8; _up.SetPixel(x, y, head || leg ? Color.white : rim ? new Color(0, 0, 0, 0.85f) : Color.clear); } _up.Apply(); return _up; } }
        /// <summary>Tabs over the backpack and the stash: a tab shows only its own things, close together like a page of their own. The 100 cells behind it stay as they are.</summary>
        int _tab, _part; static readonly string[] Tabs = { "All", "Gear", "Potions", "Scrolls", "Spells", "Parts", "Misc", "Farmin" }, Named = { "", "gear", "potions", "scrolls", "spells", "parts", "other things", "" }, Parts = { "All gear", "Weapons", "Armour", "Jewels" }; const int GearTab = 1, FarmTab = 7;
        /// <summary>The open tab (tests and other windows).</summary>
        public static int Tab { get => _i != null ? _i._tab : 0; set { if (_i != null) { _i._tab = value; _i._part = 0; } } }
        public static int TabOf(ItemDef d) => d.Farm ? FarmTab : d.Gear ? GearTab : d.type switch { "potion" => 2, "scroll" => 3, "skill" => 4, "material" or "ore" => 5, _ => 6 };
        bool In(ItemDef d, int tab) => tab == 0 || TabOf(d) == tab && (tab != GearTab || _part == 0 || (d.type switch { "weapon" => 1, "ring" or "amulet" => 3, _ => 2 }) == _part);
        void PartRow(Rect B) { for (int i = 0; i < Parts.Length; i++) { var r = new Rect(B.x + 278 + i * 86.4f, B.y + 403, 84, 22); if (Btn(r, Parts[i])) _part = i; if (i == _part) Fill(new Rect(r.x + 8, r.yMax - 3, r.width - 16, 2), Gold); } }
        /// <summary>Which cell of the box stands at each place of the page: first the things of the tab, then the free cells.</summary>
        readonly List<int> _page = new List<int>();
        List<int> Page(ItemStack[] arr) { _page.Clear(); if (_tab is 0 or FarmTab) { for (int i = 0; i < arr.Length; i++) _page.Add(i); return _page; } for (int i = 0; i < arr.Length; i++) if (arr[i] != null && In(arr[i].Def, _tab)) _page.Add(i); for (int i = 0; i < arr.Length; i++) if (arr[i] == null) _page.Add(i); return _page; }
        int WearBest(PlayerController pc) { int n = 0; var bag = pc.Bag; string cls = bag.Worn["weapon"]?.Def.@class; for (int round = 0; round < 12; round++) { int best = -1; float up = 0.5f; for (int i = 0; i < Backpack.Size; i++) if (bag.Bag[i] is { } g && g.Def.Gear && g.Def.lvl <= pc.Progress.Level && (g.Def.type != "weapon" || cls == null || g.Def.@class == cls) && bag.Compare(g) is var c && c > up) { up = c; best = i; } if (best < 0 || !bag.Equip(best)) break; n++; } return n; }
        void Grid(PlayerController pc, ItemStack[] arr, Rect area, int cols, float cell)
        {
            var e = Event.current; if (e.type == EventType.Repaint || e.type == EventType.Layout) { if (_overArr == arr) _overArr = null; }
            var page = arr == pc.Bag.Bag || arr == pc.Bag.Stash ? Page(arr).ToArray() : null; for (int at = 0; at < (page?.Length ?? arr.Length); at++)
            {
                int i = page?[at] ?? at; var r = new Rect(area.x + at % cols * cell, area.y + at / cols * cell, cell - 3, cell - 3); if (r.y > area.yMax) break; var s = arr[i]; Cell(r, s, s != null && s.Def.Gear && s.Def.lvl <= pc.Progress.Level ? pc.Bag.Compare(s) : 0f, s != null && _mode == Mode.Enchant && !s.Def.Gear); bool hit = Pad.Hit(r); if (!r.Contains(Pad.Mouse)) continue; _overArr = arr; _overAt = i; _overSlot = null; if (s == null) continue; _tip = s; _tipWorn = false; if (_mode == Mode.Shop) _tipPrice = Sellable(s) ? $"Sells for {SellPrice(s)} ashes" : "Nobody buys this";
                if (_select && arr == pc.Bag.Bag && (hit || e.type == EventType.MouseDown && e.button == 0)) { Tick(arr, i, e.shift); if (!hit) e.Use(); continue; } if (hit) { First(pc, arr, i); continue; } if (Pad.Alt(r)) { Second(pc, arr, i); continue; }
                if (e.type != EventType.MouseDown) continue;
                if (e.button == 2) { if (arr == pc.Bag.Bag && !s.Lock && (_mode == Mode.Shop ? Sellable(s) : Backpack.CanSalvage(s.Def))) s.Marked = !s.Marked; e.Use(); } else if (e.button == 1) { Second(pc, arr, i); e.Use(); } else if (e.clickCount >= 2) { _drag = null; First(pc, arr, i); e.Use(); } else { _drag = s; _dragFrom = arr; _dragAt = i; _dragSlot = null; _downAt = e.mousePosition; e.Use(); }
            }
        }
        void First(PlayerController pc, ItemStack[] arr, int i)
        {
            var bag = pc.Bag; var s = arr[i]; if (s == null) return; if (arr == bag.Farm) { if (!pc.Power.Use(arr, i)) Say(s.Def.type == "potion" ? "Not needed now" : s.Def.type == "seed" ? "Sow it: click on a bed of the farmland" : "Cook or sell it: \"What can I make?\" helps"); return; } if (arr != bag.Bag) { if (!Move(arr, i, Pair(bag, arr))) Say("No room left"); bag.Touch(); return; }
            if (s.Def.Equippable) { if (bag.Equip(i)) Sfx.Play("ui", Vector3.zero, 0.8f, 0.7f); else Say(s.Def.lvl > pc.Progress.Level ? $"Needs level {s.Def.lvl}" : "It does not fit now"); } else if (!pc.Power.Use(i)) Say(s.Def.type is "potion" or "scroll" ? "Not needed now" : "A thing to sell, salvage or forge with");
        }
        void Second(PlayerController pc, ItemStack[] arr, int i)
        {
            var bag = pc.Bag; var s = arr[i]; switch (_mode)
            {
                case Mode.Shop: Sell(pc, arr, i); break; case Mode.Stash: if (!Move(arr, i, Pair(bag, arr))) Say("No room left"); bag.Touch(); break; case Mode.Enchant: if (s.Def.Gear) _ench = s; break;
                default: if (arr == bag.Farm) First(pc, arr, i); else if (Markable(s)) s.Marked = !s.Marked; else Say("This cannot be salvaged"); break;
            }
        }
        /// <summary>The box on the other side: backpack and stash, farmin bag and farmin stash.</summary>
        static ItemStack[] Pair(Backpack b, ItemStack[] a) => a == b.Bag ? b.Stash : a == b.Stash ? b.Bag : a == b.Farm ? b.FarmStash : b.Farm; static bool ForFarm(Backpack b, ItemStack[] a) => a == b.Farm || a == b.FarmStash;
        static bool Move(ItemStack[] from, int i, ItemStack[] to)
        {
            var s = from[i]; if (s.Plain) for (int j = 0; j < to.Length && s.Count > 0; j++) if (to[j] is { } t && t.Plain && t.Def == s.Def && t.Count < t.Def.stack) { int n = Mathf.Min(s.Count, t.Def.stack - t.Count); t.Count += n; s.Count -= n; }
            if (s.Count <= 0) { from[i] = null; return true; } int k = System.Array.IndexOf(to, null); if (k < 0) return false; to[k] = s; from[i] = null; return true;
        }
        /// <summary>Lays a thing from the backpack, the stash or the body on the ground, where the mouse points (at most 3.5 m away).</summary>
        public static bool Throw(PlayerController pc, ItemStack d, string slot, ItemStack[] from, int at)
        {
            if (d == null || d.Def.Quest || d.Lock) return false; var bag = pc.Bag; if (slot != null) { if (bag.Worn[slot] != d) return false; bag.Worn[slot] = null; } else { if (from == null || from[at] != d) return false; from[at] = null; } bag.Touch(); d.Marked = false;
            var p = pc.transform.position; var to = (pc.Cursor() - p).WithY(0f); if (to.sqrMagnitude < 0.6f) to = pc.transform.forward * 1.6f; LootDrop.Drop(d, p + Vector3.ClampMagnitude(to, 3.5f), p + Vector3.up, true); return true;
        }
        void Drop(PlayerController pc)
        {
            var e = Event.current; if (_drag == null || e.rawType != EventType.MouseUp) return; var bag = pc.Bag; var d = _drag; _drag = null; if ((e.mousePosition - _downAt).sqrMagnitude < 36f) return; bool over = false; if (_tab != 0 && _overArr != null && _overArr != _dragFrom && !In(d.Def, _tab)) { _tab = TabOf(d.Def); _part = 0; }   // the page follows the thing
            if (_mode == Mode.Shop && new Rect(30, 30, 560, 840).Contains(e.mousePosition)) { if (_dragSlot != null) Say("Take it off first"); else if ((_dragFrom == bag.Bag || _dragFrom == bag.Farm) && _dragFrom[_dragAt] == d) Sell(pc, _dragFrom, _dragAt); e.Use(); return; }
            if (_overSlot != null) { if (_dragSlot == null && _dragFrom == bag.Bag) { if (!bag.Equip(_dragAt, _overSlot)) Say(d.Def.lvl > pc.Progress.Level ? $"Needs level {d.Def.lvl}" : "It does not go there"); } over = true; }
            else if (_overArr != null) { if (_dragSlot != null) { if (_overArr == bag.Bag) bag.Unequip(_dragSlot, _overAt); } else if (ForFarm(bag, _overArr) != d.Def.Farm) Say(d.Def.Farm ? "Farm things go into the farmin bag" : "Only farm things go in there"); else if (_overArr != _dragFrom || _overAt != _dragAt) { var t = _overArr[_overAt]; if (t != null && t.Plain && d.Plain && t.Def == d.Def && t.Count < t.Def.stack) { int n = Mathf.Min(d.Count, t.Def.stack - t.Count); t.Count += n; d.Count -= n; if (d.Count <= 0) _dragFrom[_dragAt] = null; bag.Touch(); } else bag.Swap(_dragFrom, _dragAt, _overArr, _overAt); } over = true; }
            if (!over && !Covered(e.mousePosition)) { if (d.Def.Quest) Say("You must keep this"); else if (Throw(pc, d, _dragSlot, _dragFrom, _dragAt)) Sfx.Play("ui", Vector3.zero, 0.9f, 0.6f); } e.Use();
        }

        // ------------------------------------------------------------------ worn gear
        void Slot(PlayerController pc, string slot, Rect r, string label)
        {
            var s = pc.Bag.Worn[slot]; Cell(r, s); if (s == null && label != "") { var ghost = UiArt.Icon(slot switch { "head" => "slot_helm", "chest" => "slot_chest", "hands" => "slot_gloves", "legs" => "slot_legs", "amulet" => "slot_amulet", "weapon" => "slot_weapon", "ring1" or "ring2" => "slot_ring", "shield" => "emblem", _ => "skills" }); if (ghost != null) UiArt.Draw(new Rect(r.center.x - 24, r.center.y - 32, 48, 48), ghost, new Color(0.75f, 0.62f, 0.45f, 0.28f)); _c.fontSize = 11; _c.normal.textColor = Dim * 0.75f; UiText.Label(new Rect(r.x, r.yMax - 22, r.width, 16), label, _c); _c.fontSize = 14; _c.normal.textColor = Bone; } if (_drag != null && Backpack.Fits(_drag.Def, slot)) { Fill(new Rect(r.x, r.y, r.width, 2), Gold); Fill(new Rect(r.x, r.yMax - 2, r.width, 2), Gold); } var e = Event.current; bool hit = Pad.Hit(r); if (!r.Contains(Pad.Mouse)) return; _overSlot = slot; _overArr = null; if (s == null) return; _tip = s; _tipWorn = true;
            if (hit || Pad.Alt(r)) { if (_mode == Mode.Enchant) _ench = s; else pc.Bag.Unequip(slot); return; }
            if (e.type != EventType.MouseDown) return; if (e.button == 1 || e.clickCount >= 2) { _drag = null; if (_mode == Mode.Enchant) _ench = s; else pc.Bag.Unequip(slot); } else { _drag = s; _dragFrom = null; _dragSlot = slot; _downAt = e.mousePosition; } e.Use();
        }
        /// <summary>The hero and everything worn, over the backpack.</summary>
        void Doll(PlayerController pc, Rect p)
        {
            var hero = new Rect(p.x + 100, p.y + 66, 440, 216); Fill(new Rect(hero.x - 3, hero.y - 3, hero.width + 6, hero.height + 6), Kit.Bronze); Body(hero); float a = p.x + 20, b = p.x + 552, y = p.y + 64, w = 70, st = 74.5f;
            Slot(pc, "head", new Rect(a, y, w, w), "Head"); Slot(pc, "chest", new Rect(a, y + st, w, w), "Chest"); Slot(pc, "hands", new Rect(a, y + st * 2, w, w), "Hands"); Slot(pc, "legs", new Rect(a, y + st * 3, w, w), "Legs"); Slot(pc, "amulet", new Rect(b, y, w, w), "Amulet"); Slot(pc, "ring1", new Rect(b, y + st, w, w), "Ring"); Slot(pc, "ring2", new Rect(b, y + st * 2, w, w), "Ring"); Slot(pc, "shield", new Rect(b, y + st * 3, w, w), "Shield");
            float x = p.x + 150; y += st * 3; Slot(pc, "weapon", new Rect(x, y, 96, w), "Weapon"); for (int i = 0; i < 3; i++) { var r = new Rect(x + 112 + i * 78, y, w, w); Slot(pc, "skill" + (i + 1), r, "Spell"); UiText.Label(new Rect(r.x + 4, r.y + 1, 20, 20), "QER"[i].ToString(), _c); }
        }
        bool _details; static readonly List<Rect> _areas = new List<Rect>();
        static Rect Px(Rect r) { Vector2 a = GUI.matrix.MultiplyPoint(r.min), b = GUI.matrix.MultiplyPoint(r.max); return Rect.MinMaxRect(a.x, a.y, b.x, b.y); }
        static bool Covered(Vector2 gui) { Vector2 p = GUI.matrix.MultiplyPoint(gui); foreach (var r in _areas) if (r.Contains(p)) return true; return false; }
        /// <summary>Is this point of the screen (pixels, y up) on an open window? Clicks there are not for the world.</summary>
        public static bool Covers(Vector2 at) { if (!Open) return false; var p = new Vector2(at.x, Screen.height - at.y); foreach (var r in _areas) if (r.Contains(p)) return true; return false; }
        void Stash(PlayerController pc, Rect p) { if (_farmStash) { FarmStash(pc, p); return; } Panel(p, "Stash"); StashTabs(p); UiText.Label(new Rect(p.x + 20, p.y + 98, 500, 22), "Safe here, also after death. Right click moves things.", _l); Grid(pc, pc.Bag.Stash, new Rect(p.x + 18, p.y + 124, 524, 526), 10, 52.4f); var bag = pc.Bag; UiText.Label(new Rect(p.x + 20, p.y + 662, 300, 24), $"Ashes in the chest: {bag.Banked:N0}", _l); int n = Mathf.Max(1, bag.Ashes / 2); if (Btn(new Rect(p.x + 20, p.y + 682, 160, 34), $"Put in {n}", bag.Ashes > 0)) { bag.Ashes -= n; bag.Banked += n; } if (Btn(new Rect(p.x + 190, p.y + 682, 160, 34), "Take all", bag.Banked > 0)) { bag.Ashes += bag.Banked; bag.Banked = 0; } }

        // ------------------------------------------------------------------ shop
        static int SellPrice(ItemStack s) { float rate = 0.22f; if (_shop != null) foreach (var b in _shop.buys) if (b.what == s.Def.type || b.what == s.Def.id) rate = Mathf.Max(rate, b.rate); return Mathf.Max(1, Mathf.RoundToInt((s.Def.value * rate + s.Mods.Count * 6 + s.EnchLvl * 20 + s.Rank * 12 + s.Tier * 40) * s.Count * (_shop == null ? 0.5f : 1f))); }
        static bool Sellable(ItemStack s) => s != null && !s.Lock && !s.Def.Quest && !s.Def.grow && s.Def.value > 0;
        /// <summary>The last things sold, newest first: the hero can have them back for the same price.</summary>
        public static readonly List<(ItemStack s, int paid)> Sold = new List<(ItemStack, int)>(); static Backpack _soldFrom; const int SoldMax = 8; static int _shopTab;
        public static bool BuyBack(PlayerController pc, int i) { if (i < 0 || i >= Sold.Count) return false; var (s, paid) = Sold[i]; var box = s.Def.Farm ? pc.Bag.Farm : pc.Bag.Bag; int k = System.Array.IndexOf(box, null); if (k < 0 && s.Def.Farm) { box = pc.Bag.FarmStash; k = System.Array.IndexOf(box, null); } if (pc.Bag.Ashes < paid || k < 0) return false; box[k] = s; pc.Bag.Ashes -= paid; Sold.RemoveAt(i); pc.Bag.Touch(); return true; }
        public static int SellMarked(PlayerController pc) { int sum = 0; for (int i = 0; i < pc.Bag.Bag.Length; i++) if (pc.Bag.Bag[i] is { Marked: true } s && Sellable(s)) sum += SellAt(pc, pc.Bag.Bag, i); return sum; }
        static int SellAt(PlayerController pc, ItemStack[] box, int i) { var s = box[i]; if (!Sellable(s)) return 0; if (_soldFrom != pc.Bag) { Sold.Clear(); _soldFrom = pc.Bag; } int n = SellPrice(s); s.Marked = false; box[i] = null; pc.Bag.Ashes += n; Sold.Insert(0, (s, n)); if (Sold.Count > SoldMax) Sold.RemoveAt(SoldMax); pc.Bag.Touch(); return n; }
        void Sell(PlayerController pc, ItemStack[] box, int i) { var s = box[i]; if (s == null) return; if (!Sellable(s)) { Say("Nobody buys this"); return; } int n = SellAt(pc, box, i); Say($"Sold {s.Name} for {n} ashes"); Sfx.Play("loot", Vector3.zero, 0.8f); }
        public static bool Buy(PlayerController pc, ItemDef d) { int cost = Mathf.CeilToInt(d.value * (_shop?.markup ?? 2f)); if (pc.Bag.Ashes < cost || pc.Bag.Add(d.id) > 0) return false; pc.Bag.Ashes -= cost; return true; }
        void Shop(PlayerController pc, Rect p)
        {
            Panel(p, _shop?.name ?? (_buyer != "" ? _buyer : "Merchant")); if (_soldFrom != pc.Bag) { Sold.Clear(); _soldFrom = pc.Bag; } if (_shop == null) _shopTab = 1; float y = p.y + 106;
            if (_shop != null && Btn(new Rect(p.x + 18, p.y + 66, 150, 32), "Buy")) _shopTab = 0; if (Btn(new Rect(p.x + (_shop != null ? 174 : 18), p.y + 66, 190, 32), $"Buy back ({Sold.Count})")) _shopTab = 1; Fill(new Rect(p.x + (_shopTab == 1 && _shop != null ? 182 : 26), p.y + 94, _shopTab == 1 ? 174 : 134, 2), Gold);
            int mark = 0, worth = 0; foreach (var b in pc.Bag.Bag) if (b != null && b.Marked && Sellable(b)) { mark++; worth += SellPrice(b); } if (Btn(new Rect(p.x + 18, p.yMax - 50, 300, 34), mark > 0 ? $"Sell marked ({mark}) for {worth:N0}" : "Sell marked (0)", mark > 0)) { int got = SellMarked(pc); Say($"Sold {mark} things for {got} ashes"); Sfx.Play("loot", Vector3.zero, 0.9f); } UiText.Label(new Rect(p.x + 330, p.yMax - 45, 214, 24), "Space: choose", _l);
            if (_shopTab == 1)
            {
                if (Sold.Count == 0) UiText.Label(new Rect(p.x + 24, y + 8, 510, 90), _shop == null ? $"{_buyer} has nothing to sell, but buys your things for about half of what a trader pays. Drag them here." : "Drag things from your backpack to this side to sell them. The last 8 lie here, and you can have them back for the same price.", _wrap);
                for (int i = 0; i < Sold.Count; i++) { var (s, paid) = Sold[i]; var r = new Rect(p.x + 18, y, p.width - 36, 54); bool can = pc.Bag.Ashes >= paid; Fill(r, new Color(0.09f, 0.07f, 0.06f)); Cell(new Rect(r.x + 3, r.y + 3, 48, 48), s); var was = _l.normal.textColor; _l.normal.textColor = Rar[s.Def.rarity]; UiText.Label(new Rect(r.x + 62, r.y + 15, 300, 24), s.Name, _l); _l.normal.textColor = was; _r.normal.textColor = can ? Gold : Bad; UiText.Label(new Rect(r.x, r.y, r.width - 120, r.height), paid.ToString("N0"), _r); _r.normal.textColor = Bone; if (r.Contains(Pad.Mouse)) { _tip = s; _tipWorn = false; _tipPrice = $"Back for {paid} ashes"; } if (Btn(new Rect(r.xMax - 108, r.y + 11, 100, 32), "Buy back", can)) { if (BuyBack(pc, i)) { Say("Back in your bag: " + s.Name); Sfx.Play("loot", Vector3.zero, 0.8f); } else Say("The backpack is full"); break; } y += 57; }
                return;
            }
            var wares = _shop.sells.Select(ItemDb.Get).Where(d => d != null).Take(14).ToArray(); float high = Mathf.Min(57f, (p.yMax - 56f - y) / Mathf.Max(1, wares.Length)), box = high - 9f; foreach (var d in wares)
            {
                int cost = Mathf.CeilToInt(d.value * _shop.markup); bool can = pc.Bag.Ashes >= cost; var r = new Rect(p.x + 18, y, p.width - 36, high - 3f); bool over = r.Contains(Pad.Mouse); Fill(r, over ? new Color(0.2f, 0.14f, 0.09f) : new Color(0.09f, 0.07f, 0.06f)); var s = new ItemStack(d); Cell(new Rect(r.x + 3, r.y + 3, box, box), s); var was = _l.normal.textColor; _l.normal.textColor = Rar[d.rarity]; UiText.Label(new Rect(r.x + 62, r.y + 2, 300, 24), d.name, _l); _l.normal.textColor = was; UiText.Label(new Rect(r.x + 62, r.y + high - 31f, 300, 20), d.lvl > 1 ? $"{Kind(d)}, level {d.lvl}" : Kind(d), _l); _r.normal.textColor = can ? Gold : Bad; UiText.Label(new Rect(r.x, r.y, r.width - 100, r.height), cost.ToString("N0"), _r); _r.normal.textColor = Bone; if (over) { _tip = s; _tipWorn = false; _tipPrice = $"Costs {cost} ashes"; }
                if (Btn(new Rect(r.xMax - 88, r.y + (r.height - 32f) / 2, 80, 32), "Buy", can)) { if (Buy(pc, d)) { Say("Bought " + d.name); Sfx.Play("loot", Vector3.zero, 0.8f); } else Say("The backpack is full"); } y += high;
            }
        }

        // ------------------------------------------------------------------ enchanting + forge
        void Enchanting(PlayerController pc, Rect p)
        {
            var bag = pc.Bag; UiText.Label(new Rect(p.x + 20, p.y + 98, 520, 22), "Worn gear (right click to choose):", _l); string[] sl = { "weapon", "shield", "head", "chest", "hands", "legs", "ring1", "ring2", "amulet" }; for (int i = 0; i < 9; i++) Slot(pc, sl[i], new Rect(p.x + 18 + i * 58.4f, p.y + 122, 55, 55), "");
            var box = new Rect(p.x + 18, p.y + 190, 524, 420); Fill(box, new Color(0.08f, 0.06f, 0.055f)); if (_ench == null) { UiText.Label(box, "Right click a weapon, armour or jewel", _c); }
            else
            {
                Cell(new Rect(box.x + 14, box.y + 14, 84, 84), _ench); _head.normal.textColor = Rar[_ench.Def.rarity]; UiText.Label(new Rect(box.x + 112, box.y + 20, 400, 34), _ench.Name, _head); _head.normal.textColor = Gold; UiText.Label(new Rect(box.x + 112, box.y + 56, 400, 24), _ench.EnchLvl >= 3 ? "Fully enchanted" : $"Next step: {Backpack.EnchCost(_ench)} ore and {Backpack.EnchAshes(_ench)} ashes", _l);
                for (int i = 0; i < 4; i++) { string id = Backpack.EnchIds[i]; var r = new Rect(box.x + 14, box.y + 116 + i * 74, 496, 66); Fill(r, new Color(0.12f, 0.09f, 0.075f)); var ic = Icon(ItemDb.Get(Backpack.Ores[i])?.icon); if (ic != null) GUI.DrawTexture(new Rect(r.x + 8, r.y + 8, 50, 50), ic); UiText.Label(new Rect(r.x + 70, r.y + 8, 300, 24), $"{Backpack.EnchNames[i]}   (you have {bag.Count(Backpack.Ores[i])})", _l); UiText.Label(new Rect(r.x + 70, r.y + 34, 240, 24), Backpack.EnchText(_ench.Def, id, Mathf.Min(3, (_ench.Ench == id ? _ench.EnchLvl : 0) + 1)), _wrap); if (Btn(new Rect(r.xMax - 108, r.y + 16, 98, 34), "Enchant", bag.CanEnchant(_ench, id)) && bag.Enchant(_ench, id)) { Say(_ench.Name + " hums with power"); Sfx.Play("boss_phase", Vector3.zero, 0.5f, 1.8f); } }
            }
            var f = new Rect(p.x + 18, p.y + 620, 524, 130); Fill(f, new Color(0.08f, 0.06f, 0.055f)); UiText.Label(new Rect(f.x + 14, f.y + 8, 400, 34), $"Forge arm  {bag.Forge} / 10", _head); UiText.Label(new Rect(f.x + 14, f.y + 42, 500, 24), $"Every weapon hits {bag.Forge * 10}% harder. Next: {bag.ForgeCost} ashes + 3 materials (you have {bag.Materials})", _l); if (Btn(new Rect(f.x + 14, f.y + 80, 160, 36), "Forge", bag.CanForge) && bag.DoForge()) { Say("The forge arm grows"); Sfx.Play("hit_heavy", Vector3.zero, 1f, 0.8f); }
        }

        void Side(PlayerController pc, Rect p)
        {
            Panel(p, "Details"); var b = pc.Bag; float y = p.y + 70; void Row(Texture2D ic, string k, string v) { if (ic != null) GUI.DrawTexture(new Rect(p.x + 18, y, 30, 30), ic); UiText.Label(new Rect(p.x + (ic != null ? 58 : 20), y, 200, 30), k, _l); UiText.Label(new Rect(p.x + 58, y, 196, 30), v, _r); y += ic != null ? 32 : 23; }
            Row(UiArt.Icon("coins"), "Ashes", b.Ashes.ToString("N0")); foreach (var o in Backpack.Ores) Row(Icon(ItemDb.Get(o)?.icon), ItemDb.Get(o)?.name ?? o, b.Count(o).ToString()); Row(null, "Materials", b.Materials.ToString()); Row(null, "Forge arm", "+" + b.Forge * 10 + "%"); y += 14; UiText.Label(new Rect(p.x + 18, y, 220, 30), "Deeds", _head); y += 36;
            Row(null, "Kills", pc.Kills.ToString()); Row(null, "Best chain", "x" + pc.Power.BestChain); Row(null, "Parries", pc.Power.Parries.ToString()); Row(null, "Executions", pc.Power.Executions.ToString()); y += 10; UiText.Label(new Rect(p.x + 18, y, 220, 30), "Warden", _head); y += 34; var st = pc.Actor.Stats;
            Row(null, "Level", pc.Progress.Level.ToString()); Row(null, "Weapon power", "x" + b.WeaponMul.ToString("0.00")); Row(null, "Health", $"{pc.Actor.Health.Max:0}"); Row(null, "Mana", $"{pc.Power.MaxMana:0}"); Row(null, "Stamina", $"{pc.Power.MaxStamina:0}"); Row(null, "Armor", $"{st[StatId.Armor]:0}"); Row(null, "Damage", $"+{st[StatId.Damage] * 100:0}%"); Row(null, "Spell power", $"+{st[StatId.SpellPower] * 100:0}%"); Row(null, "Crit", $"{st[StatId.CritChance] * 100:0.0}%"); Row(null, "Attack speed", st[StatId.AttackSpeed].ToString("0.00")); Row(null, "Move speed", st[StatId.MoveSpeed].ToString("0.0"));
            foreach (var set in ItemDb.Sets.Values) { int n = b.SetCount(set.id); if (n < 1 || y > p.yMax - 70) continue; bool full = n >= set.pieces; _l.normal.textColor = full ? Good : Dim; Row(null, set.name, $"{n}/{set.pieces}"); _l.normal.textColor = Dim; }
            foreach (var kv in pc.Power.Mastery.Where(k => k.Key != "")) if (y < p.yMax - 44) Row(null, kv.Key, HeroPower.Rank(kv.Value) + " / 20");
        }

        // ------------------------------------------------------------------ item card
        static string Kind(ItemDef d) => d.type switch { "weapon" => char.ToUpper((d.@class + " ")[0]) + (d.@class.Length > 1 ? d.@class.Substring(1) : "Weapon"), "head" => "Helmet", "chest" => "Chest armour", "hands" => "Gloves", "legs" => "Leg armour", "skill" => "Spell", "ore" => "Ore", _ => char.ToUpper(d.type[0]) + d.type.Substring(1) };
        public static string Nice(StatId s) => s switch { StatId.MaxHealth => "health", StatId.CritChance => "crit chance", StatId.CritDamage => "crit damage", StatId.AttackSpeed => "attack speed", StatId.MoveSpeed => "move speed", StatId.CooldownReduction => "faster cooldowns", StatId.ResourceGen => "fury gain", StatId.ResistFire => "fire resist", StatId.ResistCold => "cold resist", StatId.ResistPoison => "poison resist", StatId.MaxMana => "mana", StatId.MaxStamina => "stamina", StatId.SpellPower => "spell power", StatId.HealthRegen => "health per second", _ => s.ToString().ToLowerInvariant() };
        public static IEnumerable<(string, Color)> Words(PlayerController pc, ItemStack s) => Lines(pc, s, false); static IEnumerable<(string, Color)> Lines(PlayerController pc, ItemStack s, bool worn)
        {
            var d = s.Def; yield return ($"{RarName[d.rarity]} {Kind(d).ToLowerInvariant()}" + (d.lvl > 1 ? $", level {d.lvl}" : ""), d.lvl > pc.Progress.Level ? Bad : Dim);
            if (d.type == "weapon") { yield return ($"Damage x{0.55f + 0.45f * d.dmg:0.00}    speed {d.spd:0.0}    reach {d.reach:0}", Bone); if (d.elem != "" && d.elem != "physical") yield return ("Burns with " + d.elem, HeroPower.Glow(d.elem)); } if (d.type == "skill") yield return ($"{d.mana:0} mana, every {d.cd:0.0} s", new Color(0.5f, 0.7f, 1f));
            if (d.def > 0) yield return ($"+{d.def * 1.5f:0} armor", Bone); if (d.hp > 0) yield return ($"+{d.hp:0} health", Bone); if (d.type != "skill" && d.type != "potion" && d.mana > 0) yield return ($"+{d.mana:0} mana", Bone); if (d.stam > 0) yield return ($"+{d.stam:0} stamina", Bone); if (d.Gear && d.crit > 0) yield return ($"+{d.crit * 100:0}% crit chance", Bone); if (d.spellpow > 0) yield return ($"+{d.spellpow * 100:0}% spell power", Bone); if (d.heal > 0) yield return ($"Heals {d.heal:0}", Bone); if (d.type == "potion" && d.mana > 0) yield return ($"Gives {d.mana:0} mana", Bone);
            foreach (var m in s.Mods) { bool whole = m.Stat is StatId.MaxHealth or StatId.Armor or StatId.MaxMana or StatId.MaxStamina; yield return (m.Pct != 0f ? $"+{m.Pct * 100:0}% {Nice(m.Stat)}" : whole ? $"+{m.Flat:0} {Nice(m.Stat)}" : m.Stat == StatId.HealthRegen ? $"+{m.Flat:0.0} {Nice(m.Stat)}" : $"+{m.Flat * 100:0}% {Nice(m.Stat)}", new Color(0.55f, 0.75f, 1f)); }
            if (s.Rank + s.Tier > 0) yield return ($"Rank {s.Rank}, tier {s.Tier}: +{(s.Boost - 1f) * 100:0}% on its own numbers", Gold); if (s.EnchLvl > 0) yield return (Backpack.EnchText(d, s.Ench, s.EnchLvl), Gold); if (d.power != "" && Powers.Text(d.power) is { } pw) yield return ("* " + pw, new Color(1f, 0.6f, 0.25f)); if (d.set != "" && ItemDb.Sets.TryGetValue(d.set, out var set)) { int have = pc.Bag.SetCount(d.set); yield return ($"{set.name} ({have}/{set.pieces})", Gold); foreach (var q in set.All) yield return ($"   ({q.n}) {q.Say}", have >= q.n ? Good : Dim * 0.8f); }
            if (d.Gear) { float c = pc.Bag.Compare(s); yield return (worn ? $"Worn, power {s.Power:0}" : $"Power {s.Power:0}  ({(c >= 0 ? "+" : "")}{c:0} against yours)", worn ? Gold : c > 0 ? Good : Bad); }
        }
        void Tip(PlayerController pc, ItemStack s)
        {
            if (Event.current.type != EventType.Repaint) return; const float w = 340; var m = Pad.Mouse; var slot = s.Def.Gear && !_tipWorn ? pc.Bag.SlotFor(s.Def) : null; var on = slot != null ? pc.Bag.Worn[slot] : null; bool left = m.x + 24 + w * (on != null ? 2 : 1) > 1596; float x = left ? m.x - w - 16 : m.x + 24; Card(pc, s, _tipWorn, x, m.y - 30, w, _tipPrice, null); if (on != null) Card(pc, on, true, left ? x - w - 10 : x + w + 10, m.y - 30, w, "", "You wear now");
        }
        static GUIStyle _line; static float Tall(string t, float w) { _line ??= new GUIStyle(_l) { wordWrap = true, alignment = TextAnchor.UpperLeft }; return Mathf.Max(23f, _line.CalcHeight(new GUIContent(t), w - 36) + 5f); }
        void Card(PlayerController pc, ItemStack s, bool worn, float x, float top, float w, string price, string over)
        {
            var lines = Lines(pc, s, worn).ToList(); if (price != "") lines.Add((price, Gold)); float dh = string.IsNullOrEmpty(s.Def.desc) ? 0 : _wrap.CalcHeight(new GUIContent(s.Def.desc), w - 40) + 14, h = 84 + lines.Sum(q => Tall(q.Item1, w)) + dh + 16; var r = new Rect(x, Mathf.Clamp(top, 30, 890 - h), w, h); var c0 = Rar[s.Def.rarity]; Panel(r, null); UiArt.Draw(new Rect(r.x + 9, r.y + 9, w - 18, 62), UiArt.Bar, new Color(c0.r * 0.28f, c0.g * 0.28f, c0.b * 0.28f, 1f));
            var ic = Icon(s.Def.icon); UiArt.Draw(new Rect(r.x + 14, r.y + 13, 54, 54), Kit.Well, Color.white); if (ic != null) GUI.DrawTexture(new Rect(r.x + 18, r.y + 17, 46, 46), ic, ScaleMode.ScaleToFit); _head.normal.textColor = Color.Lerp(c0, Color.white, 0.15f); int keep = _head.fontSize; while (_head.fontSize > 13 && _head.CalcSize(new GUIContent(s.Name)).x > w - 96) _head.fontSize--; UiText.Label(new Rect(r.x + 80, r.y + 13, w - 92, 54), s.Name, _head); _head.fontSize = keep; _head.normal.textColor = Gold;
            if (over != null) { Fill(new Rect(r.x, r.y - 26, w, 25), new Color(0.05f, 0.04f, 0.035f, 0.95f)); UiText.Label(new Rect(r.x, r.y - 26, w, 25), over, _c); } float y = r.y + 80; foreach (var (t, c) in lines) { _line.normal.textColor = c; float lh = Tall(t, w); UiText.Label(new Rect(r.x + 20, y, w - 36, lh), t, _line); y += lh; } _l.normal.textColor = Dim; if (dh > 0) { Fill(new Rect(r.x + 20, y + 4, w - 40, 1), Kit.Bronze * 0.6f); _wrap.normal.textColor = Dim; UiText.Label(new Rect(r.x + 20, y + 10, w - 40, dh), s.Def.desc, _wrap); _wrap.normal.textColor = Bone; }
        }
    }
}
