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
    public sealed class BackpackUi : MonoBehaviour
    {
        public enum Mode { Bag, Stash, Shop, Enchant }
        public static readonly Color[] Rar = { new Color(0.78f, 0.76f, 0.72f), new Color(0.4f, 0.85f, 0.4f), new Color(0.4f, 0.62f, 1f), new Color(0.8f, 0.45f, 1f), new Color(1f, 0.72f, 0.2f) }; static readonly string[] RarName = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };
        static readonly Color Gold = new Color(1f, 0.82f, 0.45f), Bone = new Color(0.93f, 0.86f, 0.72f), Dim = new Color(0.82f, 0.75f, 0.63f), Ink = new Color(0.045f, 0.036f, 0.032f, 0.97f), Good = new Color(0.45f, 1f, 0.45f), Bad = new Color(1f, 0.45f, 0.38f);
        static BackpackUi _i; static Mode _mode; static GameData.Merchant _shop; public static bool Open { get; private set; } public static Mode Now => _mode;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { Open = false; if (_i == null) { _i = new GameObject("BackpackUi").AddComponent<BackpackUi>(); DontDestroyOnLoad(_i.gameObject); } }
        public static string By = ""; public static void Show(Mode m, string merchant = null) { if (Application.isEditor) By = new System.Diagnostics.StackTrace(1, false).ToString().Replace("\n", " <- "); Boot(); _mode = m; _shop = merchant == null ? null : GameData.Merchants.FirstOrDefault(x => x.name == merchant); Open = true; Npc.Close(); Sfx.Play("ui", Vector3.zero, 0.6f); }
        public static void Hide() { Open = false; if (_i != null) { _i._drag = null; _i._ench = null; } }

        static readonly Dictionary<string, Texture2D> _icons = new Dictionary<string, Texture2D>();
        public static Texture2D Icon(string n) { if (string.IsNullOrEmpty(n)) return null; if (_icons.TryGetValue(n, out var t) && t != null) return t; return _icons[n] = Resources.Load<Texture2D>("UI/Items/" + n) ?? Resources.Load<Texture2D>("UI/Items/" + n.Replace('-', '_').Replace('/', '_')); }

        ItemStack _drag; ItemStack[] _dragFrom; int _dragAt; string _dragSlot; Vector2 _downAt; ItemStack _tip; string _tipPrice = ""; bool _tipWorn; ItemStack _ench; string _msg = ""; float _msgAt;
        void Say(string s) { _msg = s; _msgAt = Time.unscaledTime; }

        void Update()
        {
            if (PlayerController.Instance == null) return; if (Pad.Bag) { if (Open) Hide(); else Show(Mode.Bag); }
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return;
            if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) { if (Open) Hide(); else Show(Mode.Bag); }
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
            GUI.matrix = Matrix4x4.identity; Kit.Begin(0.78f, new Rect(30, 20, 1540, 860)); _tip = null; _tipPrice = ""; var L = new Rect(40, 30, 560, 840); var bag = pc.Bag;
            switch (_mode) { case Mode.Bag: Worn(pc, L); break; case Mode.Stash: Stash(pc, L); break; case Mode.Shop: Shop(pc, L); break; default: Enchanting(pc, L); break; }
            var B = new Rect(616, 30, 668, 840); Panel(B, "Backpack"); UiText.Label(new Rect(B.x + 18, B.y + 62, 300, 22), $"{bag.Used} / {Backpack.Size}", _l); UiText.Label(new Rect(B.x + 200, B.y + 62, B.width - 218, 22), Pad.Active ? (_mode == Mode.Shop ? "X: sell    B: close" : _mode == Mode.Stash ? "X: put in the stash    B: close" : _mode == Mode.Enchant ? "X: lay on the anvil    B: close" : "A: wear or use    X: mark    B: close") : _mode == Mode.Shop ? "Right click: sell" : _mode == Mode.Stash ? "Right click: put in the stash" : _mode == Mode.Enchant ? "Right click: lay on the anvil" : "Double click: wear or use    Right click: mark", _r);
            Grid(pc, bag.Bag, new Rect(B.x + 19, B.y + 128, 630, 630), 10, 63f); for (int i = 0; i < Tabs.Length; i++) { var tr = new Rect(B.x + 18 + i * 105.6f, B.y + 92, 101, 30); if (Btn(tr, Tabs[i])) _tab = i; if (i == _tab) Fill(new Rect(tr.x + 8, tr.yMax - 4, tr.width - 16, 2), Gold); } var y = B.y + 768; if (Btn(new Rect(B.x + 18, y, 90, 34), "Sort")) bag.Sort(); int marked = bag.Bag.Count(x => x != null && x.Marked);
            if (Btn(new Rect(B.x + 230, y, 158, 34), $"Salvage marked ({marked})", marked > 0)) { int n = bag.SalvageMarked(() => Random.value); Say($"{n} things became ore and ashes"); Sfx.Play("break_wood", Vector3.zero, 0.7f, 1.4f); }
            if (Btn(new Rect(B.x + 394, y, 142, 34), "Mark weak gear")) for (int i = 0; i < Backpack.Size; i++) if (bag.Bag[i] is { } g && g.Def.Gear && bag.Compare(g) < 0f && g.Def.rarity < 3) g.Marked = true; if (Btn(new Rect(B.x + 114, y, 110, 34), "Wear best")) { int n = WearBest(pc); Say(n > 0 ? $"{n} better things put on" : "You already wear the best you have"); Sfx.Play("ui", Vector3.zero, 0.8f, 0.7f); } if (Btn(new Rect(B.x + 542, y, 108, 34), Pad.Active ? "Close  (B)" : "Close  (I)")) { Hide(); GUI.matrix = keep; return; }
            if (Time.unscaledTime - _msgAt < 4f) { _c.normal.textColor = Gold; UiText.Label(new Rect(B.x, y + 38, B.width, 24), _msg, _c); _c.normal.textColor = Bone; }
            Side(pc, new Rect(1300, 30, 260, 840)); Drop(pc); if (_drag != null && Event.current.type == EventType.Repaint) { var m = Event.current.mousePosition; var ic = Icon(_drag.Def.icon); if (ic != null) GUI.DrawTexture(new Rect(m.x - 30, m.y - 30, 60, 60), ic); } else if (_tip != null) Tip(pc, _tip);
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
            if (power > 0f && !dim) UiArt.Draw(new Rect(r.x + 3, r.y + 3, 16, 16), Up, Good); if (s.Marked) { Fill(new Rect(r.x + 3, r.yMax - 6, r.width - 6, 3), Bad); UiArt.Draw(r, Kit.Glow, new Color(1f, 0.15f, 0.1f, 0.35f)); }
        }
        static Texture2D _up; static Texture2D Up { get { if (_up != null) return _up; _up = new Texture2D(32, 32, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave }; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float u = Mathf.Abs(x - 15.5f), v = 31 - y; bool head = v > 3 && v < 17 && u < (v - 3) * 0.95f, leg = v >= 17 && v < 28 && u < 5; bool rim = v > 0 && v < 20 && u < v * 0.95f + 1 || v >= 17 && v < 31 && u < 8; _up.SetPixel(x, y, head || leg ? Color.white : rim ? new Color(0, 0, 0, 0.85f) : Color.clear); } _up.Apply(); return _up; } }
        /// <summary>Tabs over the backpack: only fade the rest, nothing moves.</summary>
        int _tab; static readonly string[] Tabs = { "All", "Weapons", "Armour", "Jewels", "Spells", "Other" };
        static bool In(ItemDef d, int tab) => tab switch { 0 => true, 1 => d.type == "weapon", 2 => d.type is "head" or "chest" or "hands" or "legs" or "shield", 3 => d.type is "ring" or "amulet", 4 => d.type is "skill" or "scroll", _ => !d.Gear && d.type is not ("skill" or "scroll") };
        int WearBest(PlayerController pc) { int n = 0; var bag = pc.Bag; string cls = bag.Worn["weapon"]?.Def.@class; for (int round = 0; round < 12; round++) { int best = -1; float up = 0.5f; for (int i = 0; i < Backpack.Size; i++) if (bag.Bag[i] is { } g && g.Def.Gear && g.Def.lvl <= pc.Progress.Level && (g.Def.type != "weapon" || cls == null || g.Def.@class == cls) && bag.Compare(g) is var c && c > up) { up = c; best = i; } if (best < 0 || !bag.Equip(best)) break; n++; } return n; }
        void Grid(PlayerController pc, ItemStack[] arr, Rect area, int cols, float cell)
        {
            var e = Event.current; if (e.type == EventType.Repaint || e.type == EventType.Layout) { if (_overArr == arr) _overArr = null; }
            for (int i = 0; i < arr.Length; i++)
            {
                var r = new Rect(area.x + i % cols * cell, area.y + i / cols * cell, cell - 3, cell - 3); if (r.y > area.yMax) break; var s = arr[i]; Cell(r, s, s != null && s.Def.Gear && s.Def.lvl <= pc.Progress.Level ? pc.Bag.Compare(s) : 0f, s != null && (_mode == Mode.Enchant && !s.Def.Gear || arr == pc.Bag.Bag && !In(s.Def, _tab))); bool hit = Pad.Hit(r); if (!r.Contains(Pad.Mouse)) continue; _overArr = arr; _overAt = i; _overSlot = null; if (s == null) continue; _tip = s; _tipWorn = false; if (_mode == Mode.Shop) _tipPrice = $"Sells for {SellPrice(s)} ashes";
                if (hit) { First(pc, arr, i); continue; } if (Pad.Alt(r)) { Second(pc, arr, i); continue; }
                if (e.type != EventType.MouseDown) continue;
                if (e.button == 1) { Second(pc, arr, i); e.Use(); } else if (e.clickCount >= 2) { _drag = null; First(pc, arr, i); e.Use(); } else { _drag = s; _dragFrom = arr; _dragAt = i; _dragSlot = null; _downAt = e.mousePosition; e.Use(); }
            }
        }
        void First(PlayerController pc, ItemStack[] arr, int i)
        {
            var bag = pc.Bag; var s = arr[i]; if (s == null) return; if (arr != bag.Bag) { Move(bag.Stash, i, bag.Bag); return; }
            if (s.Def.Equippable) { if (bag.Equip(i)) Sfx.Play("ui", Vector3.zero, 0.8f, 0.7f); else Say(s.Def.lvl > pc.Progress.Level ? $"Needs level {s.Def.lvl}" : "It does not fit now"); } else if (!pc.Power.Use(i)) Say(s.Def.type is "potion" or "scroll" ? "Not needed now" : "A thing to sell, salvage or forge with");
        }
        void Second(PlayerController pc, ItemStack[] arr, int i)
        {
            var bag = pc.Bag; var s = arr[i]; switch (_mode)
            {
                case Mode.Shop: Sell(pc, i); break; case Mode.Stash: Move(arr, i, arr == bag.Bag ? bag.Stash : bag.Bag); bag.Touch(); break; case Mode.Enchant: if (s.Def.Gear) _ench = s; break;
                default: if (Backpack.CanSalvage(s.Def)) s.Marked = !s.Marked; else Say("This cannot be salvaged"); break;
            }
        }
        static bool Move(ItemStack[] from, int i, ItemStack[] to)
        {
            var s = from[i]; if (s.Plain) for (int j = 0; j < to.Length && s.Count > 0; j++) if (to[j] is { } t && t.Plain && t.Def == s.Def && t.Count < t.Def.stack) { int n = Mathf.Min(s.Count, t.Def.stack - t.Count); t.Count += n; s.Count -= n; }
            if (s.Count <= 0) { from[i] = null; return true; } int k = System.Array.IndexOf(to, null); if (k < 0) return false; to[k] = s; from[i] = null; return true;
        }
        void Drop(PlayerController pc)
        {
            var e = Event.current; if (_drag == null || e.rawType != EventType.MouseUp) return; var bag = pc.Bag; var d = _drag; _drag = null; if ((e.mousePosition - _downAt).sqrMagnitude < 36f) return; bool over = false;
            if (_overSlot != null) { if (_dragSlot == null && _dragFrom == bag.Bag) { if (!bag.Equip(_dragAt, _overSlot)) Say(d.Def.lvl > pc.Progress.Level ? $"Needs level {d.Def.lvl}" : "It does not go there"); } over = true; }
            else if (_overArr != null) { if (_dragSlot != null) { if (_overArr == bag.Bag) bag.Unequip(_dragSlot, _overAt); } else if (_overArr != _dragFrom || _overAt != _dragAt) { var t = _overArr[_overAt]; if (t != null && t.Plain && d.Plain && t.Def == d.Def && t.Count < t.Def.stack) { int n = Mathf.Min(d.Count, t.Def.stack - t.Count); t.Count += n; d.Count -= n; if (d.Count <= 0) _dragFrom[_dragAt] = null; bag.Touch(); } else bag.Swap(_dragFrom, _dragAt, _overArr, _overAt); } over = true; }
            if (!over && _dragSlot == null && _dragFrom == bag.Bag && (e.mousePosition.x < 40 || e.mousePosition.x > 1560) && !d.Def.Quest) { bag.Bag[_dragAt] = null; bag.Touch(); LootDrop.Drop(d, pc.transform.position + pc.transform.forward * 3.5f, pc.transform.position + Vector3.up); } e.Use();
        }

        // ------------------------------------------------------------------ worn gear
        void Slot(PlayerController pc, string slot, Rect r, string label)
        {
            var s = pc.Bag.Worn[slot]; Cell(r, s); if (s == null && label != "") { var ghost = UiArt.Icon(slot switch { "head" => "slot_helm", "chest" => "slot_chest", "hands" => "slot_gloves", "legs" => "slot_legs", "amulet" => "slot_amulet", "weapon" => "slot_weapon", "ring1" or "ring2" => "slot_ring", "shield" => "emblem", _ => "skills" }); if (ghost != null) UiArt.Draw(new Rect(r.center.x - 24, r.center.y - 32, 48, 48), ghost, new Color(0.75f, 0.62f, 0.45f, 0.28f)); _c.fontSize = 11; _c.normal.textColor = Dim * 0.75f; UiText.Label(new Rect(r.x, r.yMax - 22, r.width, 16), label, _c); _c.fontSize = 14; _c.normal.textColor = Bone; } if (_drag != null && Backpack.Fits(_drag.Def, slot)) { Fill(new Rect(r.x, r.y, r.width, 2), Gold); Fill(new Rect(r.x, r.yMax - 2, r.width, 2), Gold); } var e = Event.current; bool hit = Pad.Hit(r); if (!r.Contains(Pad.Mouse)) return; _overSlot = slot; _overArr = null; if (s == null) return; _tip = s; _tipWorn = true;
            if (hit || Pad.Alt(r)) { if (_mode == Mode.Enchant) _ench = s; else pc.Bag.Unequip(slot); return; }
            if (e.type != EventType.MouseDown) return; if (e.button == 1 || e.clickCount >= 2) { _drag = null; if (_mode == Mode.Enchant) _ench = s; else pc.Bag.Unequip(slot); } else { _drag = s; _dragFrom = null; _dragSlot = slot; _downAt = e.mousePosition; } e.Use();
        }
        void Worn(PlayerController pc, Rect p)
        {
            Panel(p, "Warden"); if (Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout) _overSlot = null; var pic = HeroPortrait.Picture; var hero = new Rect(p.x + 140, p.y + 74, 280, 372); Fill(new Rect(hero.x - 3, hero.y - 3, hero.width + 6, hero.height + 6), Kit.Bronze); Fill(hero, new Color(0.06f, 0.045f, 0.04f)); if (pic != null) GUI.DrawTexture(hero, pic, ScaleMode.ScaleAndCrop); UiArt.Draw(hero, Kit.Edge, new Color(0, 0, 0, 0.75f)); float a = p.x + 26, b = p.x + 446, y = p.y + 78, w = 88;
            Slot(pc, "head", new Rect(a, y, w, w), "Head"); Slot(pc, "chest", new Rect(a, y + 94, w, w), "Chest"); Slot(pc, "hands", new Rect(a, y + 188, w, w), "Hands"); Slot(pc, "legs", new Rect(a, y + 282, w, w), "Legs"); Slot(pc, "amulet", new Rect(b, y, w, w), "Amulet"); Slot(pc, "ring1", new Rect(b, y + 94, w, w), "Ring"); Slot(pc, "ring2", new Rect(b, y + 188, w, w), "Ring"); Slot(pc, "shield", new Rect(b, y + 282, w, w), "Shield");
            y += 390; Slot(pc, "weapon", new Rect(a, y, 108, 88), "Weapon"); for (int i = 0; i < 3; i++) { Slot(pc, "skill" + (i + 1), new Rect(p.x + 240 + i * 98, y, w, w), "Spell"); UiText.Label(new Rect(p.x + 240 + i * 98, y + 88, w, 20), "QER"[i].ToString(), _c); }
            var st = pc.Actor.Stats; y += 122; float x0 = p.x + 26, x1 = p.x + 296; int row = 0; void Row(string k, string v) { float x = row % 2 == 0 ? x0 : x1, yy = y + row / 2 * 26; row++; UiText.Label(new Rect(x, yy, 200, 24), k, _l); UiText.Label(new Rect(x, yy, 238, 24), v, _r); }
            Row("Level", pc.Progress.Level.ToString()); Row("Weapon power", "x" + pc.Bag.WeaponMul.ToString("0.00")); Row("Health", $"{pc.Actor.Health.Max:0}"); Row("Mana", $"{pc.Power.MaxMana:0}"); Row("Armor", $"{st[StatId.Armor]:0}"); Row("Stamina", $"{pc.Power.MaxStamina:0}"); Row("Damage", $"+{st[StatId.Damage] * 100:0}%"); Row("Spell power", $"+{st[StatId.SpellPower] * 100:0}%"); Row("Crit", $"{st[StatId.CritChance] * 100:0.0}%"); Row("Attack speed", st[StatId.AttackSpeed].ToString("0.00")); Row("Move speed", st[StatId.MoveSpeed].ToString("0.0")); Row("Mastery", pc.Power.Class == "" ? "-" : $"{pc.Power.Class} {pc.Power.MasteryRank}");
            foreach (var set in ItemDb.Sets.Values) { int n = pc.Bag.SetCount(set.id); if (n < 1) continue; row += row % 2; bool full = n >= set.pieces; _l.normal.textColor = full ? Good : Dim; UiText.Label(new Rect(x0, y + row / 2 * 26, 500, 24), $"{set.name}  {n}/{set.pieces}" + (full ? "  (bonus active)" : ""), _l); _l.normal.textColor = Dim; row += 2; if (row > 16) break; }
        }
        void Stash(PlayerController pc, Rect p) { Panel(p, "Stash"); UiText.Label(new Rect(p.x + 20, p.y + 62, 500, 22), "Safe here, also after death. Right click moves things.", _l); Grid(pc, pc.Bag.Stash, new Rect(p.x + 18, p.y + 92, 524, 540), 10, 52.4f); var bag = pc.Bag; UiText.Label(new Rect(p.x + 20, p.y + 650, 300, 24), $"Ashes in the chest: {bag.Banked:N0}", _l); int n = Mathf.Max(1, bag.Ashes / 2); if (Btn(new Rect(p.x + 20, p.y + 682, 160, 34), $"Put in {n}", bag.Ashes > 0)) { bag.Ashes -= n; bag.Banked += n; } if (Btn(new Rect(p.x + 190, p.y + 682, 160, 34), "Take all", bag.Banked > 0)) { bag.Ashes += bag.Banked; bag.Banked = 0; } }

        // ------------------------------------------------------------------ shop
        static int SellPrice(ItemStack s) { float rate = 0.22f; if (_shop != null) foreach (var b in _shop.buys) if (b.what == s.Def.type || b.what == s.Def.id) rate = Mathf.Max(rate, b.rate); return Mathf.Max(1, Mathf.RoundToInt((s.Def.value * rate + s.Mods.Count * 6 + s.EnchLvl * 20) * s.Count)); }
        void Sell(PlayerController pc, int i) { var s = pc.Bag.Bag[i]; if (s == null) return; if (s.Def.Quest || s.Def.value <= 0) { Say("Nobody buys this"); return; } int n = SellPrice(s); pc.Bag.Bag[i] = null; pc.Bag.Ashes += n; pc.Bag.Touch(); Say($"Sold {s.Name} for {n} ashes"); Sfx.Play("loot", Vector3.zero, 0.8f); }
        public static bool Buy(PlayerController pc, ItemDef d) { int cost = Mathf.CeilToInt(d.value * (_shop?.markup ?? 2f)); if (pc.Bag.Ashes < cost || pc.Bag.Add(d.id) > 0) return false; pc.Bag.Ashes -= cost; return true; }
        void Shop(PlayerController pc, Rect p)
        {
            Panel(p, _shop?.name ?? "Merchant"); if (_shop == null) return; var e = Event.current; float y = p.y + 74; foreach (var d in _shop.sells.Select(ItemDb.Get).Where(d => d != null).Take(13))
            {
                int cost = Mathf.CeilToInt(d.value * _shop.markup); bool can = pc.Bag.Ashes >= cost; var r = new Rect(p.x + 18, y, p.width - 36, 54); bool over = r.Contains(Pad.Mouse); Fill(r, over ? new Color(0.2f, 0.14f, 0.09f) : new Color(0.09f, 0.07f, 0.06f)); var s = new ItemStack(d); Cell(new Rect(r.x + 3, r.y + 3, 48, 48), s); var was = _l.normal.textColor; _l.normal.textColor = Rar[d.rarity]; UiText.Label(new Rect(r.x + 62, r.y + 5, 300, 24), d.name, _l); _l.normal.textColor = was; UiText.Label(new Rect(r.x + 62, r.y + 27, 300, 20), d.lvl > 1 ? $"{Kind(d)}, level {d.lvl}" : Kind(d), _l); _r.normal.textColor = can ? Gold : Bad; UiText.Label(new Rect(r.x, r.y, r.width - 100, r.height), cost.ToString("N0"), _r); _r.normal.textColor = Bone; if (over) { _tip = s; _tipWorn = false; _tipPrice = $"Costs {cost} ashes"; }
                if (Btn(new Rect(r.xMax - 88, r.y + 11, 80, 32), "Buy", can)) { if (Buy(pc, d)) { Say("Bought " + d.name); Sfx.Play("loot", Vector3.zero, 0.8f); } else Say("The backpack is full"); } y += 57;
            }
        }

        // ------------------------------------------------------------------ enchanting + forge
        void Enchanting(PlayerController pc, Rect p)
        {
            Panel(p, "Anvil"); if (Event.current.type == EventType.Repaint || Event.current.type == EventType.Layout) _overSlot = null; var bag = pc.Bag; UiText.Label(new Rect(p.x + 20, p.y + 62, 520, 22), "Worn gear (right click to choose):", _l); string[] sl = { "weapon", "shield", "head", "chest", "hands", "legs", "ring1", "ring2", "amulet" }; for (int i = 0; i < 9; i++) Slot(pc, sl[i], new Rect(p.x + 18 + i * 58.4f, p.y + 90, 55, 55), "");
            var box = new Rect(p.x + 18, p.y + 164, 524, 420); Fill(box, new Color(0.08f, 0.06f, 0.055f)); if (_ench == null) { UiText.Label(box, "Right click a weapon, armour or jewel", _c); }
            else
            {
                Cell(new Rect(box.x + 14, box.y + 14, 84, 84), _ench); _head.normal.textColor = Rar[_ench.Def.rarity]; UiText.Label(new Rect(box.x + 112, box.y + 20, 400, 34), _ench.Name, _head); _head.normal.textColor = Gold; UiText.Label(new Rect(box.x + 112, box.y + 56, 400, 24), _ench.EnchLvl >= 3 ? "Fully enchanted" : $"Next step: {Backpack.EnchCost(_ench)} ore and {Backpack.EnchAshes(_ench)} ashes", _l);
                for (int i = 0; i < 4; i++) { string id = Backpack.EnchIds[i]; var r = new Rect(box.x + 14, box.y + 116 + i * 74, 496, 66); Fill(r, new Color(0.12f, 0.09f, 0.075f)); var ic = Icon(ItemDb.Get(Backpack.Ores[i])?.icon); if (ic != null) GUI.DrawTexture(new Rect(r.x + 8, r.y + 8, 50, 50), ic); UiText.Label(new Rect(r.x + 70, r.y + 8, 300, 24), $"{Backpack.EnchNames[i]}   (you have {bag.Count(Backpack.Ores[i])})", _l); UiText.Label(new Rect(r.x + 70, r.y + 34, 240, 24), Backpack.EnchText(_ench.Def, id, Mathf.Min(3, (_ench.Ench == id ? _ench.EnchLvl : 0) + 1)), _wrap); if (Btn(new Rect(r.xMax - 108, r.y + 16, 98, 34), "Enchant", bag.CanEnchant(_ench, id)) && bag.Enchant(_ench, id)) { Say(_ench.Name + " hums with power"); Sfx.Play("boss_phase", Vector3.zero, 0.5f, 1.8f); } }
            }
            var f = new Rect(p.x + 18, p.y + 604, 524, 130); Fill(f, new Color(0.08f, 0.06f, 0.055f)); UiText.Label(new Rect(f.x + 14, f.y + 8, 400, 34), $"Forge arm  {bag.Forge} / 10", _head); UiText.Label(new Rect(f.x + 14, f.y + 42, 500, 24), $"Every weapon hits {bag.Forge * 10}% harder. Next: {bag.ForgeCost} ashes + 3 materials (you have {bag.Materials})", _l); if (Btn(new Rect(f.x + 14, f.y + 80, 160, 36), "Forge", bag.CanForge) && bag.DoForge()) { Say("The forge arm grows"); Sfx.Play("hit_heavy", Vector3.zero, 1f, 0.8f); }
        }

        void Side(PlayerController pc, Rect p)
        {
            Panel(p, "Purse"); var b = pc.Bag; float y = p.y + 74; void Row(Texture2D ic, string k, string v) { if (ic != null) GUI.DrawTexture(new Rect(p.x + 18, y, 30, 30), ic); UiText.Label(new Rect(p.x + 58, y, 180, 30), k, _l); UiText.Label(new Rect(p.x + 58, y, 184, 30), v, _r); y += 38; }
            Row(UiArt.Icon("coins"), "Ashes", b.Ashes.ToString("N0")); foreach (var o in Backpack.Ores) Row(Icon(ItemDb.Get(o)?.icon), ItemDb.Get(o)?.name ?? o, b.Count(o).ToString()); Row(null, "Materials", b.Materials.ToString()); Row(null, "Forge arm", "+" + b.Forge * 10 + "%"); y += 14; UiText.Label(new Rect(p.x + 18, y, 220, 30), "Deeds", _head); y += 36;
            Row(null, "Kills", pc.Kills.ToString()); Row(null, "Best chain", "x" + pc.Power.BestChain); Row(null, "Parries", pc.Power.Parries.ToString()); Row(null, "Executions", pc.Power.Executions.ToString()); y += 14; if (pc.Power.Mastery.Count > 0) { UiText.Label(new Rect(p.x + 18, y, 220, 30), "Mastery", _head); y += 36; foreach (var kv in pc.Power.Mastery.Where(k => k.Key != "")) Row(null, kv.Key, HeroPower.Rank(kv.Value) + " / 20"); }
        }

        // ------------------------------------------------------------------ item card
        static string Kind(ItemDef d) => d.type switch { "weapon" => char.ToUpper((d.@class + " ")[0]) + (d.@class.Length > 1 ? d.@class.Substring(1) : "Weapon"), "head" => "Helmet", "chest" => "Chest armour", "hands" => "Gloves", "legs" => "Leg armour", "skill" => "Spell", "ore" => "Ore", _ => char.ToUpper(d.type[0]) + d.type.Substring(1) };
        public static string Nice(StatId s) => s switch { StatId.MaxHealth => "health", StatId.CritChance => "crit chance", StatId.CritDamage => "crit damage", StatId.AttackSpeed => "attack speed", StatId.MoveSpeed => "move speed", StatId.CooldownReduction => "faster cooldowns", StatId.ResourceGen => "fury gain", StatId.ResistFire => "fire resist", StatId.ResistCold => "cold resist", StatId.ResistPoison => "poison resist", StatId.MaxMana => "mana", StatId.MaxStamina => "stamina", StatId.SpellPower => "spell power", StatId.HealthRegen => "health per second", _ => s.ToString().ToLowerInvariant() };
        static IEnumerable<(string, Color)> Lines(PlayerController pc, ItemStack s, bool worn)
        {
            var d = s.Def; yield return ($"{RarName[d.rarity]} {Kind(d).ToLowerInvariant()}" + (d.lvl > 1 ? $", level {d.lvl}" : ""), d.lvl > pc.Progress.Level ? Bad : Dim);
            if (d.type == "weapon") { yield return ($"Damage x{0.55f + 0.45f * d.dmg:0.00}    speed {d.spd:0.0}    reach {d.reach:0}", Bone); if (d.elem != "" && d.elem != "physical") yield return ("Burns with " + d.elem, HeroPower.Glow(d.elem)); } if (d.type == "skill") yield return ($"{d.mana:0} mana, every {d.cd:0.0} s", new Color(0.5f, 0.7f, 1f));
            if (d.def > 0) yield return ($"+{d.def * 1.5f:0} armor", Bone); if (d.hp > 0) yield return ($"+{d.hp:0} health", Bone); if (d.type != "skill" && d.type != "potion" && d.mana > 0) yield return ($"+{d.mana:0} mana", Bone); if (d.stam > 0) yield return ($"+{d.stam:0} stamina", Bone); if (d.Gear && d.crit > 0) yield return ($"+{d.crit * 100:0}% crit chance", Bone); if (d.spellpow > 0) yield return ($"+{d.spellpow * 100:0}% spell power", Bone); if (d.heal > 0) yield return ($"Heals {d.heal:0}", Bone); if (d.type == "potion" && d.mana > 0) yield return ($"Gives {d.mana:0} mana", Bone);
            foreach (var m in s.Mods) { bool whole = m.Stat is StatId.MaxHealth or StatId.Armor or StatId.MaxMana or StatId.MaxStamina; yield return (m.Pct != 0f ? $"+{m.Pct * 100:0}% {Nice(m.Stat)}" : whole ? $"+{m.Flat:0} {Nice(m.Stat)}" : m.Stat == StatId.HealthRegen ? $"+{m.Flat:0.0} {Nice(m.Stat)}" : $"+{m.Flat * 100:0}% {Nice(m.Stat)}", new Color(0.55f, 0.75f, 1f)); }
            if (s.EnchLvl > 0) yield return (Backpack.EnchText(d, s.Ench, s.EnchLvl), Gold); if (d.set != "" && ItemDb.Sets.TryGetValue(d.set, out var set)) yield return ($"{set.name} ({pc.Bag.SetCount(d.set)}/{set.pieces})", Good);
            if (d.Gear) { float c = pc.Bag.Compare(s); yield return (worn ? $"Worn, power {s.Power:0}" : $"Power {s.Power:0}  ({(c >= 0 ? "+" : "")}{c:0} against yours)", worn ? Gold : c > 0 ? Good : Bad); }
        }
        void Tip(PlayerController pc, ItemStack s)
        {
            if (Event.current.type != EventType.Repaint) return; const float w = 340; var m = Pad.Mouse; var slot = s.Def.Gear && !_tipWorn ? pc.Bag.SlotFor(s.Def) : null; var on = slot != null ? pc.Bag.Worn[slot] : null; bool left = m.x + 24 + w * (on != null ? 2 : 1) > 1596; float x = left ? m.x - w - 16 : m.x + 24; Card(pc, s, _tipWorn, x, m.y - 30, w, _tipPrice, null); if (on != null) Card(pc, on, true, left ? x - w - 10 : x + w + 10, m.y - 30, w, "", "You wear now");
        }
        void Card(PlayerController pc, ItemStack s, bool worn, float x, float top, float w, string price, string over)
        {
            var lines = Lines(pc, s, worn).ToList(); if (price != "") lines.Add((price, Gold)); float dh = string.IsNullOrEmpty(s.Def.desc) ? 0 : _wrap.CalcHeight(new GUIContent(s.Def.desc), w - 40) + 14, h = 84 + lines.Count * 23 + dh + 16; var r = new Rect(x, Mathf.Clamp(top, 30, 890 - h), w, h); var c0 = Rar[s.Def.rarity]; Panel(r, null); UiArt.Draw(new Rect(r.x + 9, r.y + 9, w - 18, 62), UiArt.Bar, new Color(c0.r * 0.28f, c0.g * 0.28f, c0.b * 0.28f, 1f));
            var ic = Icon(s.Def.icon); UiArt.Draw(new Rect(r.x + 14, r.y + 13, 54, 54), Kit.Well, Color.white); if (ic != null) GUI.DrawTexture(new Rect(r.x + 18, r.y + 17, 46, 46), ic, ScaleMode.ScaleToFit); _head.normal.textColor = Color.Lerp(c0, Color.white, 0.15f); int keep = _head.fontSize; while (_head.fontSize > 13 && _head.CalcSize(new GUIContent(s.Name)).x > w - 96) _head.fontSize--; UiText.Label(new Rect(r.x + 80, r.y + 13, w - 92, 54), s.Name, _head); _head.fontSize = keep; _head.normal.textColor = Gold;
            if (over != null) { Fill(new Rect(r.x, r.y - 26, w, 25), new Color(0.05f, 0.04f, 0.035f, 0.95f)); UiText.Label(new Rect(r.x, r.y - 26, w, 25), over, _c); } float y = r.y + 80; foreach (var (t, c) in lines) { _l.normal.textColor = c; UiText.Label(new Rect(r.x + 20, y, w - 36, 23), t, _l); y += 23; } _l.normal.textColor = Dim; if (dh > 0) { Fill(new Rect(r.x + 20, y + 4, w - 40, 1), Kit.Bronze * 0.6f); _wrap.normal.textColor = Dim; UiText.Label(new Rect(r.x + 20, y + 10, w - 40, dh), s.Def.desc, _wrap); _wrap.normal.textColor = Bone; }
        }
    }
}
