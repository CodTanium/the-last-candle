using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The other half of the backpack window: choosing many things at once (sell, salvage, lock) and the six benches of the smith.
    /// Choosing works as in other action RPGs: a mark on each thing, filters by rarity, a lock that protects, and one button for all of it.
    /// </summary>
    public sealed partial class BackpackUi
    {
        // ------------------------------------------------------------------ choose and sell
        bool _select; int _last = -1; float _sure; string _sureWhat = "";
        /// <summary>Is this window in choosing mode? (Tests and the help text ask.)</summary>
        public static bool Selecting { get => _i != null && _i._select; set { if (_i != null) _i._select = value; } }
        static bool Markable(ItemStack s) => s != null && !s.Lock && !s.Def.Quest && (Sellable(s) || Backpack.CanSalvage(s.Def));
        /// <summary>Tick or untick one thing; with Shift everything between this and the last one.</summary>
        void Tick(ItemStack[] bag, int i, bool range)
        {
            if (!Markable(bag[i])) { Say(bag[i].Lock ? "Locked: press L to unlock" : "This cannot be sold"); return; } if (range && _last >= 0) { int a = Mathf.Min(_last, i), b = Mathf.Max(_last, i); for (int k = a; k <= b; k++) if (Markable(bag[k]) && In(bag[k].Def, _tab)) bag[k].Marked = true; } else bag[i].Marked = !bag[i].Marked; _last = i; Sfx.Play("ui", Vector3.zero, 0.5f, 1.3f);
        }
        public static int Choose(Backpack bag, System.Func<ItemStack, bool> which) { int n = 0; foreach (var s in bag.Bag) if (Markable(s)) { s.Marked = which(s); if (s.Marked) n++; } return n; }
        /// <summary>Rare and better things need a second click.</summary>
        bool Sure(Backpack bag, string what) { int fine = bag.Bag.Count(s => s != null && s.Marked && (s.Def.rarity >= 3 || s.Rank + s.Tier > 0)); if (fine == 0 || _sureWhat == what && Time.unscaledTime < _sure) { _sureWhat = ""; return true; } _sureWhat = what; _sure = Time.unscaledTime + 4f; Say($"{fine} precious things are chosen. Click again to {what}."); return false; }
        /// <summary>The row under the bag while choosing.</summary>
        bool ChooseRow(PlayerController pc, Rect B, float y)
        {
            var bag = pc.Bag; int n = 0, worth = 0, ore = 0; foreach (var s in bag.Bag) if (s != null && s.Marked) { if (Sellable(s) && !s.Lock) { n++; worth += SellPrice(s); } if (Backpack.CanSalvage(s.Def) && !s.Lock) ore++; } float x = B.x + 18; bool Low(string t, float w, bool on = true) { var r = new Rect(x, y, w, 30); x += w + 5; return Btn(r, t, on); }
            if (Low("All", 42)) Choose(bag, s => In(s.Def, _tab)); if (Low("None", 50)) Choose(bag, _ => false); if (Low("Weak", 54)) Choose(bag, s => s.Marked || In(s.Def, _tab) && s.Def.Gear && bag.Compare(s) < 0f && s.Def.rarity < 3 && s.Rank + s.Tier == 0);
            for (int q = 0; q < 5; q++) { int k = q; var r = new Rect(x, y, 26, 30); if (Btn(r, "")) { bool all = bag.Bag.Where(s => Markable(s) && In(s.Def, _tab) && s.Def.Gear && s.Def.rarity == k).All(s => s.Marked); foreach (var s in bag.Bag) if (Markable(s) && In(s.Def, _tab) && s.Def.Gear && s.Def.rarity == k) s.Marked = !all; } Fill(new Rect(r.x + 7, r.y + 9, 12, 12), Rar[q]); x += 29; }
            x += 3; bool market = _mode != Mode.Shop; if (Low(n > 0 ? $"Sell {n} for {worth:N0}" : "Sell", 150, n > 0) && Sure(bag, "sell")) { int got = SellMarked(pc); Say(market ? $"The courier carries {n} things to the market: {got:N0} ashes" : $"Sold {n} things for {got:N0} ashes"); Sfx.Play("loot", Vector3.zero, 0.9f); }
            if (Low(ore > 0 ? $"Salvage {ore}" : "Salvage", 94, ore > 0) && Sure(bag, "salvage")) SalvageAll(pc); if (Low("Done", 54)) { _select = false; Choose(bag, _ => false); } return true;
        }
        void SalvageAll(PlayerController pc)
        {
            var bag = pc.Bag; var was = Smith.Parts.ToDictionary(p => p, p => bag.Count(p)); int ash = bag.Ashes, n = bag.SalvageMarked(() => Random.value); var got = Smith.Parts.Where(p => bag.Count(p) > was[p]).Select(p => $"{bag.Count(p) - was[p]} {ItemDb.Get(p).name}"); Say($"{n} things: " + string.Join(", ", got.Take(4)) + $", {bag.Ashes - ash} ashes"); Sfx.Play("break_wood", Vector3.zero, 0.7f, 1.4f); Sfx.Play("hit_heavy", Vector3.zero, 0.5f, 1.5f);
        }
        /// <summary>Space ticks the thing under the pointer, L locks it.</summary>
        void ChooseKeys(PlayerController pc)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if (!Open || kb == null || _overArr != pc.Bag.Bag || _overAt < 0 || _overAt >= Backpack.Size || !(pc.Bag.Bag[_overAt] is { } s)) return;
            if (kb.spaceKey.wasPressedThisFrame) { _select = true; Tick(pc.Bag.Bag, _overAt, false); } if (kb.lKey.wasPressedThisFrame) { s.Lock = !s.Lock; s.Marked = false; Say(s.Lock ? s.Name + " is locked: it cannot be sold or salvaged" : s.Name + " is unlocked"); Sfx.Play("ui", Vector3.zero, 0.8f, s.Lock ? 0.6f : 1.2f); }
        }
        static Texture2D _lockPic; static Texture2D LockPic { get { if (_lockPic != null) return _lockPic; _lockPic = new Texture2D(24, 24, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave }; for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++) { float u = Mathf.Abs(x - 11.5f); bool body = y >= 2 && y < 13 && u < 8.5f; float d = new Vector2(u, y - 13f).magnitude; bool ring = y >= 12 && d < 7f && d > 4f; bool hole = y > 5 && y < 10 && u < 1.6f; _lockPic.SetPixel(x, y, hole ? new Color(0.1f, 0.08f, 0.05f, 1) : body || ring ? Color.white : Color.clear); } _lockPic.Apply(); return _lockPic; } }
        /// <summary>Small signs on a cell: tick, lock, ranks (dots) and tier.</summary>
        void Signs(Rect r, ItemStack s)
        {
            if (s.Rank > 0) for (int i = 0; i < Mathf.Min(8, s.Rank); i++) Fill(new Rect(r.x + 3 + i * 4.4f, r.yMax - 5, 3f, 3f), i >= 4 ? new Color(1f, 0.55f, 0.2f) : Gold); if (s.Lock) UiArt.Draw(new Rect(r.xMax - 17, r.yMax - 19, 14, 14), LockPic, Gold);
            if (!_select || _drag != null || !Markable(s) || r.width > 60f) return; var b = new Rect(r.x + 2, r.y + 2, 13, 13); Fill(b, new Color(0f, 0f, 0f, 0.85f)); Fill(new Rect(b.x + 1, b.y + 1, 11, 11), s.Marked ? Good : new Color(0.25f, 0.22f, 0.19f)); if (s.Marked) Fill(new Rect(b.x + 4, b.y + 4, 5, 5), new Color(0f, 0.25f, 0f));
        }

        // ------------------------------------------------------------------ the smith
        static readonly string[] Benches = { "Enchant", "Upgrade", "Temper", "Fuse", "Craft", "Recipes" }; int _bench, _kind, _grade, _other = -1, _famous; bool _core; string _news = ""; static Rng _rng; static Rng Dice => _rng ??= new Rng((uint)Random.Range(1, int.MaxValue));
        public static int Bench { get => _i._bench; set => _i._bench = value; } public static void Lay(ItemStack s) { if (_i != null) _i._ench = s; }
        void BenchTabs(Rect p) { for (int i = 0; i < Benches.Length; i++) { var r = new Rect(p.x + 18 + i * 87.6f, p.y + 62, 85, 30); if (Btn(r, Benches[i])) { _bench = i; _news = ""; } if (i == _bench) Fill(new Rect(r.x + 8, r.yMax - 4, r.width - 16, 2), Gold); } }
        void Purse(PlayerController pc, Rect p)
        {
            var bag = pc.Bag; float x = p.x + 18, y = p.yMax - 54; Fill(new Rect(x, y - 4, 524, 42), new Color(0.06f, 0.045f, 0.04f)); var all = Smith.Parts; for (int i = 0; i < all.Length; i++) { var d = ItemDb.Get(all[i]); if (d == null) continue; var r = new Rect(x + 6 + i * 74f, y, 32, 32); var ic = Icon(d.icon); if (ic != null) GUI.DrawTexture(r, ic, ScaleMode.ScaleToFit); UiText.Label(new Rect(r.xMax + 3, r.y, 40, 32), bag.Count(all[i]).ToString(), _l); if (r.Contains(Pad.Mouse)) { _tip = new ItemStack(d, Mathf.Max(1, bag.Count(all[i]))); _tipWorn = false; _tipPrice = ""; } }
        }
        /// <summary>What it costs: a picture and "have / need" for each thing, red when it is not enough.</summary>
        void Price(PlayerController pc, Smith.Cost c, float x, float y)
        {
            var was = _l.normal.textColor; _l.normal.textColor = pc.Bag.Ashes >= c.Ashes ? Gold : Bad; UiText.Label(new Rect(x, y, 110, 30), $"{c.Ashes:N0} ashes", _l); x += 106; foreach (var (id, n) in c.Things) { var d = ItemDb.Get(id); if (d == null) continue; var r = new Rect(x, y, 30, 30); var ic = Icon(d.icon); if (ic != null) GUI.DrawTexture(r, ic, ScaleMode.ScaleToFit); int have = pc.Bag.Count(id); _l.normal.textColor = have >= n ? Good : Bad; UiText.Label(new Rect(x + 33, y, 60, 30), $"{have}/{n}", _l); if (r.Contains(Pad.Mouse)) { _tip = new ItemStack(d); _tipWorn = false; _tipPrice = $"You have {have}, it takes {n}"; } x += 84; } _l.normal.textColor = was;
        }
        void Smithy(PlayerController pc, Rect p)
        {
            var bag = pc.Bag; if (_ench != null && !bag.Bag.Contains(_ench) && !bag.Worn.Values.Contains(_ench)) _ench = null; BenchTabs(p); if (_bench == 0) { Enchanting(pc, p); return; } Panel2(pc, p); Purse(pc, p);
        }
        void Head(Rect box, string sub) { Cell(new Rect(box.x + 14, box.y + 14, 84, 84), _ench); _head.normal.textColor = Rar[_ench.Def.rarity]; int keep = _head.fontSize; while (_head.fontSize > 14 && _head.CalcSize(new GUIContent(_ench.Name)).x > 396) _head.fontSize--; UiText.Label(new Rect(box.x + 112, box.y + 20, 400, 34), _ench.Name, _head); _head.fontSize = keep; _head.normal.textColor = Gold; UiText.Label(new Rect(box.x + 112, box.y + 56, 400, 24), sub, _l); }
        void Panel2(PlayerController pc, Rect p)
        {
            var bag = pc.Bag; int lvl = pc.Progress.Level; string world = Realm.Now.Key; if (_bench <= 3) { UiText.Label(new Rect(p.x + 20, p.y + 98, 520, 22), "Worn gear, or right click a thing in the bag:", _l); string[] sl = { "weapon", "shield", "head", "chest", "hands", "legs", "ring1", "ring2", "amulet" }; for (int i = 0; i < 9; i++) Slot(pc, sl[i], new Rect(p.x + 18 + i * 58.4f, p.y + 122, 55, 55), ""); }
            var box = new Rect(p.x + 18, p.y + (_bench <= 3 ? 190 : 104), 524, _bench <= 3 ? 536 : 622); Fill(box, new Color(0.08f, 0.06f, 0.055f)); if (_bench <= 3 && _ench == null) { UiText.Label(box, "Choose a weapon, armour or jewel", _c); return; } float y = box.y + 116, x = box.x + 16; void Line(string t, Color c) { var was = _l.normal.textColor; _l.normal.textColor = c; UiText.Label(new Rect(x, y, 492, 24), t, _l); _l.normal.textColor = was; y += 25; }
            if (_news != "") { _wrap.normal.textColor = Gold; UiText.Label(new Rect(x, box.yMax - 34, 492, 30), _news, _wrap); _wrap.normal.textColor = Bone; }
            switch (_bench)
            {
                case 1:
                    Head(box, $"Rank {_ench.Rank} of {Smith.MaxRank}: everything it has is {(_ench.Boost - 1f) * 100:0}% stronger"); for (int i = 0; i < Smith.MaxRank; i++) { var r = new Rect(x + i * 61.5f, y, 56, 22); bool big = i % 4 == 3; Fill(r, i < _ench.Rank ? (big ? new Color(1f, 0.55f, 0.2f) : Gold) : new Color(0.2f, 0.16f, 0.13f)); _c.normal.textColor = i < _ench.Rank ? Color.black : Dim; UiText.Label(r, big ? "leap" : (i + 1).ToString(), _c); _c.normal.textColor = Bone; } y += 40;
                    Line("Every rank: +5% on its own numbers. It never fails.", Bone); Line("Rank 4 and 8: one magic property leaps by 40%.", new Color(1f, 0.65f, 0.35f)); y += 8; foreach (var m in _ench.Mods) Line("   " + ModText(m), new Color(0.55f, 0.75f, 1f)); y += 10; if (_ench.Rank >= Smith.MaxRank) { Line("Finished. Nothing more can be done with a hammer.", Gold); break; }
                    { var c = Smith.RankCost(_ench); Price(pc, c, x, y); y += 44; if (Btn(new Rect(x, y, 200, 40), "Upgrade", c.Can(bag)) && Smith.Rank(bag, _ench, Dice, out int leap)) { Smith.Worked?.Invoke("rank"); _news = leap >= 0 ? "The metal sings! " + ModText(_ench.Mods[leap]) : $"{_ench.Def.name} is now rank {_ench.Rank}"; Sfx.Play("hit_heavy", Vector3.zero, 1f, 0.9f + _ench.Rank * 0.05f); if (leap >= 0) Sfx.Play("boss_phase", Vector3.zero, 0.5f, 1.8f); } } break;
                case 2:
                    Head(box, $"Tries left: {Smith.MaxTemper - _ench.Temper} of {Smith.MaxTemper}"); Line("Choose the kind; the fire chooses which one and how strong.", Bone); Line("A new try replaces the old tempered property.", Dim); y += 6; for (int i = 0; i < _ench.Mods.Count; i++) { bool t = _ench.Temper > 0 && i == _ench.Mods.Count - 1; Line("   " + ModText(_ench.Mods[i]) + (t ? "   (tempered)" : ""), t ? new Color(1f, 0.65f, 0.35f) : new Color(0.55f, 0.75f, 1f)); } y += 8; Price(pc, Smith.TemperCost(_ench), x, y); y += 44;
                    for (int i = 0; i < 3; i++) { var r = new Rect(x, y, 492, 46); Fill(r, new Color(0.12f, 0.09f, 0.075f)); UiText.Label(new Rect(r.x + 12, r.y, 360, 46), $"{Smith.Kinds[i]}:  {Smith.KindText[i]}", _l); if (Btn(new Rect(r.xMax - 108, r.y + 7, 98, 32), "Temper", Smith.CanTemper(bag, _ench)) && Smith.Temper(bag, _ench, i, Dice, lvl)) { _news = "Out of the fire: " + ModText(_ench.Mods[_ench.Mods.Count - 1]); Sfx.Play("hit_heavy", Vector3.zero, 0.8f, 1.3f); Sfx.Play("fire", Vector3.zero, 0.6f, 1.2f); } y += 50; } break;
                case 3:
                    Head(box, $"Tier {_ench.Tier} of {Smith.MaxTier}: each tier is +8%"); if (_ench.Tier >= Smith.MaxTier) { Line("It cannot take more.", Gold); break; } Line($"Needs a second {Kind(_ench.Def).ToLowerInvariant()}: same rarity, same tier. It is used up.", Bone); var fit = Enumerable.Range(0, Backpack.Size).Where(i => Smith.Match(_ench, bag.Bag[i])).OrderBy(i => bag.Bag[i].Power).Take(9).ToList(); if (!fit.Contains(_other)) _other = fit.Count > 0 ? fit[0] : -1; y += 4;
                    if (fit.Count == 0) { Line("There is none in your bag.", Bad); break; } for (int i = 0; i < fit.Count; i++) { var r = new Rect(x + i * 54.5f, y, 50, 50); Cell(r, bag.Bag[fit[i]]); if (fit[i] == _other) { Fill(new Rect(r.x, r.yMax - 3, r.width, 3), Good); Fill(new Rect(r.x, r.y, r.width, 3), Good); } if (r.Contains(Pad.Mouse)) { _tip = bag.Bag[fit[i]]; _tipWorn = false; } if (Pad.Hit(r) || r.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseDown) { _other = fit[i]; Event.current.Use(); } } y += 62;
                    if (Btn(new Rect(x, y, 230, 32), _core ? "[x] add an exalted core: +20%" : "[  ] add an exalted core: +20%", _core || bag.Count(Smith.Core) > 0)) _core = !_core; y += 42; Line($"Chance: {Smith.FuseChance(_ench, _core) * 100:0}%.  If it fails, the second thing becomes dust; the first is unharmed.", Gold); Line("If it works, the better of equal magic properties stays.", Dim); y += 6;
                    { var c = Smith.FuseCost(_ench, _core); Price(pc, c, x, y); y += 44; if (Btn(new Rect(x, y, 200, 40), "Fuse", c.Can(bag)) && Sure2(bag.Bag[_other]) && Smith.Fuse(bag, _ench, _other, _core, Dice, out bool ok)) { _other = -1; _core &= bag.Count(Smith.Core) > 0; _news = ok ? $"They are one: {_ench.Name}" : "The fire was too hot. Only dust is left of the second one."; Sfx.Play(ok ? "boss_phase" : "break_wood", Vector3.zero, 0.7f, ok ? 1.6f : 0.8f); } } break;
                case 4:
                    y = box.y + 14; Line("What shall it be?", Gold); for (int i = 0; i < Smith.Makes.Length; i++) { var r = new Rect(x + i % 6 * 82f, y + i / 6 * 36f, 79, 32); if (Btn(r, char.ToUpper(Smith.Makes[i][0]) + Smith.Makes[i].Substring(1))) _kind = i; if (i == _kind) Fill(new Rect(r.x + 8, r.yMax - 4, r.width - 16, 2), Gold); } y += 84; Line("How fine?", Gold); for (int i = 0; i < 5; i++) { var r = new Rect(x + i * 98.6f, y, 95, 34); if (Btn(r, lvl >= Smith.GradeLevel[i] ? Smith.Grades[i] : $"level {Smith.GradeLevel[i]}", lvl >= Smith.GradeLevel[i])) _grade = i; if (i == _grade) Fill(new Rect(r.x + 8, r.yMax - 5, r.width - 16, 3), Rar[i]); } y += 50;
                    { var c = Smith.MakeCost(Smith.Makes[_kind], _grade); Price(pc, c, x, y); y += 44; if (Btn(new Rect(x, y, 200, 40), "Craft", Smith.CanMake(bag, Smith.Makes[_kind], _grade, lvl, world))) { var made = Smith.Make(bag, Smith.Makes[_kind], _grade, Dice, lvl, world); if (made != null) { Smith.Worked?.Invoke("make"); _ench = made; _news = (made.Rank > 0 ? "A masterpiece! " : "Fresh from the anvil: ") + made.Name; Sfx.Play("hit_heavy", Vector3.zero, 1f, 1f); if (made.Rank > 0 || _grade >= 3) Sfx.Play("boss_phase", Vector3.zero, 0.5f, 1.8f); } } y += 56; }
                    if (!Smith.Known(Smith.Makes[_kind], _grade, lvl, world)) Line("The smith knows no such pattern for your level yet.", Bad); Line("One in twelve is a masterpiece and starts at rank 2.", Dim); if (_ench != null) { y += 6; Cell(new Rect(x, y, 64, 64), _ench); if (new Rect(x, y, 64, 64).Contains(Pad.Mouse)) { _tip = _ench; _tipWorn = false; } UiText.Label(new Rect(x + 78, y, 400, 64), _ench.Name, _l); y += 78; }
                    Line("Melt small into great:", Gold); for (int i = 0; i < Smith.Melt.Length; i++) { var m = Smith.Melt[i]; if (Btn(new Rect(x, y, 330, 34), $"{m.n} {ItemDb.Get(m.from)?.name} + {m.ashes} ashes  =  1 {ItemDb.Get(m.to)?.name}", bag.Count(m.from) >= m.n && bag.Ashes >= m.ashes) && Smith.DoMelt(bag, i)) { _news = "Melted: 1 " + ItemDb.Get(m.to).name; Sfx.Play("fire", Vector3.zero, 0.6f, 1.3f); } y += 38; } break;
                case 5:
                    y = box.y + 10; for (int i = 0; i < Smith.Recipes.Length; i++) { var d = ItemDb.Get(Smith.Recipes[i].item); if (d == null) continue; var r = new Rect(x - 4, y, 246, 46); r.x += i % 2 * 250; bool can = Smith.CanRecipe(bag, i, lvl); Fill(r, i == _famous ? new Color(0.22f, 0.16f, 0.1f) : new Color(0.12f, 0.09f, 0.075f)); var s = new ItemStack(d); Cell(new Rect(r.x + 3, r.y + 3, 40, 40), s); var was = _l.normal.textColor; _l.normal.textColor = Rar[d.rarity]; UiText.Label(new Rect(r.x + 50, r.y + 3, 196, 22), d.name, _l); _l.normal.textColor = can ? Good : Dim; UiText.Label(new Rect(r.x + 50, r.y + 23, 196, 20), can ? "ready to make" : lvl < d.lvl ? $"from level {d.lvl}" : "parts are missing", _l); _l.normal.textColor = was; if (r.Contains(Pad.Mouse)) { _tip = s; _tipWorn = false; } if (Pad.Hit(r) || r.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseDown) { _famous = i; Event.current.Use(); } if (i % 2 == 1) y += 50; }
                    y += 12; { var d = ItemDb.Get(Smith.Recipes[_famous].item); _head.normal.textColor = Rar[d.rarity]; UiText.Label(new Rect(x, y, 480, 34), d.name, _head); _head.normal.textColor = Gold; y += 38; UiText.Label(new Rect(x, y, 490, 40), d.desc, _wrap); y += 44; Price(pc, Smith.RecipeCost(_famous), x, y); y += 44; if (Btn(new Rect(x, y, 200, 40), "Make it", Smith.CanRecipe(bag, _famous, lvl))) { var made = Smith.Recipe(bag, _famous, Dice, lvl); if (made != null) { Smith.Worked?.Invoke("make"); _ench = made; _news = "It is done: " + made.Name; Sfx.Play("boss_phase", Vector3.zero, 0.6f, 1.6f); Sfx.Play("hit_heavy", Vector3.zero, 1f, 0.8f); } } UiText.Label(new Rect(x + 216, y, 270, 40), "Monsters leave the parts behind.", _l); } break;
            }
        }
        bool Sure2(ItemStack s) { if (s == null) return false; if (s.Rank + s.EnchLvl == 0 || _sureWhat == "fuse" && Time.unscaledTime < _sure) { _sureWhat = ""; return true; } _sureWhat = "fuse"; _sure = Time.unscaledTime + 4f; _news = $"{s.Name} was worked on. Click again to use it up."; return false; }
        static string ModText(StatMod m) { bool whole = m.Stat is StatId.MaxHealth or StatId.Armor or StatId.MaxMana or StatId.MaxStamina; return m.Pct != 0f ? $"+{m.Pct * 100:0}% {Nice(m.Stat)}" : whole ? $"+{m.Flat:0} {Nice(m.Stat)}" : m.Stat == StatId.HealthRegen ? $"+{m.Flat:0.0} {Nice(m.Stat)}" : $"+{m.Flat * 100:0.#}% {Nice(m.Stat)}"; }
    }
}
