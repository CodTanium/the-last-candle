using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The inventory's hero page: the whole body from head to boots (drag to turn it), everything worn around it, the main numbers with the part that comes from gear, and the sets.</summary>
    public sealed partial class BackpackUi
    {
        static readonly (StatId s, string name)[] Main = { (StatId.MaxHealth, "Health"), (StatId.Armor, "Armour"), (StatId.Damage, "Damage"), (StatId.CritChance, "Crit chance"), (StatId.AttackSpeed, "Attack speed"), (StatId.SpellPower, "Spell power"), (StatId.MaxMana, "Mana"), (StatId.MoveSpeed, "Move speed") };
        bool _turning; float _turnFrom;
        void HeroPage(PlayerController pc, Rect p)
        {
            Panel(p, "Level " + pc.Progress.Level); const float w = 76f, st = 81f; float a = p.x + 18, b = p.xMax - 18 - w, y = p.y + 74; var hero = new Rect(a + w + 12, y, b - a - w - 24, st * 6 - 5);
            Fill(new Rect(hero.x - 3, hero.y - 3, hero.width + 6, hero.height + 6), Kit.Bronze); Body(hero);
            var e = Event.current; if (e.type == EventType.MouseDown && e.button == 0 && hero.Contains(e.mousePosition) && _drag == null) { _turning = true; _turnFrom = e.mousePosition.x; } if (e.rawType == EventType.MouseUp) _turning = false; if (_turning && e.type is EventType.MouseDrag or EventType.Repaint && _turning) { HeroPortrait.Turn -= (e.mousePosition.x - _turnFrom) * 0.6f; _turnFrom = e.mousePosition.x; }
            string[] left = { "head", "chest", "hands", "legs", "weapon", "shield" }, right = { "amulet", "ring1", "ring2", "skill1", "skill2", "skill3" }; string[] ln = { "Head", "Chest", "Hands", "Legs", "Weapon", "Shield" }, rn = { "Amulet", "Ring", "Ring", "Spell Q", "Spell E", "Spell R" };
            for (int i = 0; i < 6; i++) { Slot(pc, left[i], new Rect(a, y + i * st, w, w), ln[i]); Slot(pc, right[i], new Rect(b, y + i * st, w, w), rn[i]); }
            _c.fontSize = 12; _c.normal.textColor = Dim; UiText.Label(new Rect(hero.x, hero.yMax - 22, hero.width, 18), "drag to turn", _c); _c.fontSize = 14; _c.normal.textColor = Bone;
            // the main numbers: all together, and in green what the gear adds
            y += st * 6 + 10; var stats = pc.Actor.Stats; var worn = pc.Bag.Worn.Values.Where(s => s != null && s.Def.type != "skill").ToList();
            for (int i = 0; i < Main.Length; i++)
            {
                var (s, name) = Main[i]; var r = new Rect(p.x + 20 + i % 2 * 270f, y + i / 2 * 27f, 258, 25); Fill(r, new Color(0f, 0f, 0f, 0.28f)); var sign = ItemSigns.Of(s); UiArt.Draw(new Rect(r.x + 3, r.y + 2, 21, 21), ItemSigns.Pic(sign), ItemSigns.Tint(sign)); UiText.Label(new Rect(r.x + 30, r.y, 130, 25), name, _l);
                float gear = worn.Sum(q => ItemSigns.Gives(q).Where(g => g.stat == s).Sum(g => g.value)); if (s == StatId.AttackSpeed && pc.Bag.Weapon != null) gear += (pc.Bag.Weapon.Def.spd - 1f) * 0.8f; string all = s switch { StatId.MaxHealth => $"{pc.Actor.Health.Max:0}", StatId.MaxMana => $"{pc.Power.MaxMana:0}", StatId.Armor => $"{stats[s]:0}", StatId.AttackSpeed => $"{stats[s]:0.00}", StatId.MoveSpeed => $"{stats[s]:0.0}", StatId.Damage => $"x{pc.Bag.WeaponMul * (1f + stats[s]):0.00}", _ => $"{stats[s] * 100:0}%" };
                UiText.Label(new Rect(r.x, r.y, r.width - (Mathf.Abs(gear) > 0.004f ? 62 : 8), 25), all, _r); if (Mathf.Abs(gear) > 0.004f) { _small.normal.textColor = gear > 0 ? Good : Bad; _small.alignment = TextAnchor.MiddleRight; UiText.Label(new Rect(r.x, r.y, r.width - 6, 25), (gear > 0 ? "+" : "") + (ItemSigns.Whole(s) ? $"{gear:0}" : $"{gear * 100:0}%"), _small); _small.alignment = TextAnchor.LowerRight; _small.normal.textColor = Color.white; }
            }
            y += 4 * 27f + 8; Sets(pc, new Rect(p.x + 20, y, p.width - 40, p.yMax - y - 14));
        }
        /// <summary>The whole hero, never cut: the picture keeps its shape, the rest is the same dark.</summary>
        internal static void Body(Rect hero) { Fill(hero, new Color(0.11f, 0.085f, 0.075f)); var pic = HeroPortrait.Picture; if (pic != null) { UiArt.Draw(new Rect(hero.center.x - hero.height * 0.36f, hero.y + hero.height * 0.12f, hero.height * 0.72f, hero.height * 0.8f), Kit.Glow, new Color(0.5f, 0.32f, 0.18f, 0.35f)); float w = hero.height * pic.width / pic.height, cut = Mathf.Clamp01(hero.width / w), vw = Mathf.Min(w, hero.width); GUI.DrawTextureWithTexCoords(new Rect(hero.center.x - vw / 2, hero.y, vw, hero.height), pic, new Rect((1f - cut) / 2f, 0f, cut, 1f)); } UiArt.Draw(hero, Kit.Edge, new Color(0, 0, 0, 0.6f)); }

        /// <summary>Every worn thing on one line with the two or three best things it gives.</summary>
        void WornList(PlayerController pc, Rect p)
        {
            _head.fontSize = 22; UiText.Label(new Rect(p.x, p.y, 300, 26), "What each thing gives", _head); _head.fontSize = 26; float y = p.y + 30; int i = 0;
            foreach (var slot in Backpack.Slots.Where(s => !s.StartsWith("skill")))
            {
                var s = pc.Bag.Worn[slot]; var r = new Rect(p.x + i % 2 * (p.width / 2 + 2), y + i / 2 * 52f, p.width / 2 - 4, 49); i++; Fill(r, new Color(0f, 0f, 0f, 0.28f)); var ic = s != null ? Icon(s.Def.icon) : UiArt.Icon(slot switch { "head" => "slot_helm", "chest" => "slot_chest", "hands" => "slot_gloves", "legs" => "slot_legs", "amulet" => "slot_amulet", "weapon" => "slot_weapon", "shield" => "emblem", _ => "slot_ring" });
                if (ic != null) UiArt.Draw(new Rect(r.x + 3, r.y + 3, 43, 43), ic, s != null ? Color.white : new Color(0.75f, 0.62f, 0.45f, 0.3f)); if (s == null) { _l.normal.textColor = Dim * 0.7f; UiText.Label(new Rect(r.x + 52, r.y, r.width - 56, r.height), "nothing worn", _l); _l.normal.textColor = Dim; continue; }
                int was = _l.fontSize; _l.normal.textColor = Rar[s.Def.rarity]; Fit(new Rect(r.x + 52, r.y + 3, r.width - 56, 20), s.Name, _l, 15); float x = r.x + 52; int n = 0;
                if (s.Def.type == "weapon") { UiArt.Draw(new Rect(x, r.y + 26, 17, 17), ItemSigns.Pic(ItemSigns.Sign.Sword), ItemSigns.Tint(ItemSigns.Sign.Sword)); _l.normal.textColor = Bone; UiText.Label(new Rect(x + 20, r.y + 24, 60, 20), $"x{(0.55f + 0.45f * s.Def.dmg) * s.Boost:0.0}", _l); x += 60; n++; }
                foreach (var g in ItemSigns.Gives(s).Take(4 - n)) { var sign = ItemSigns.Of(g.stat); UiArt.Draw(new Rect(x, r.y + 26, 17, 17), ItemSigns.Pic(sign), ItemSigns.Tint(sign)); _l.normal.textColor = Bone; UiText.Label(new Rect(x + 20, r.y + 24, 50, 20), ItemSigns.Whole(g.stat) ? $"{g.value:0}" : g.stat == StatId.HealthRegen ? $"{g.value:0.0}/s" : $"{g.value * 100:0}%", _l); x += 58; }
                _l.fontSize = was; _l.normal.textColor = Dim; if (r.Contains(Pad.Mouse)) { _tip = s; _tipWorn = true; }
            }
        }
        static void Fit(Rect r, string t, GUIStyle s, int size) { s.fontSize = size; while (s.fontSize > 10 && s.CalcSize(new GUIContent(t)).x > r.width) s.fontSize--; UiText.Label(r, t, s); s.fontSize = size; }

        /// <summary>The sets the hero wears something of: how many pieces, and what the next one brings.</summary>
        void Sets(PlayerController pc, Rect p)
        {
            float y = p.y; foreach (var set in ItemDb.Sets.Values.Select(s => (s, n: pc.Bag.SetCount(s.id))).Where(s => s.n > 0).OrderByDescending(s => (float)s.n / s.s.pieces).ThenByDescending(s => s.s.pieces))
            {
                if (y > p.yMax - 40) break; var (s, n) = set; bool full = n >= s.pieces; Fill(new Rect(p.x, y, p.width, 40), new Color(0f, 0f, 0f, 0.28f)); _l.normal.textColor = full ? Good : Gold; UiText.Label(new Rect(p.x + 8, y + 1, 260, 20), s.name, _l); for (int i = 0; i < s.pieces; i++) Fill(new Rect(p.xMax - 12 - (s.pieces - i) * 17f, y + 6, 13, 10), i < n ? (full ? Good : Gold) : new Color(0.25f, 0.2f, 0.16f));
                var next = s.All.FirstOrDefault(q => q.n > n); _l.normal.textColor = Dim; Fit(new Rect(p.x + 8, y + 20, p.width - 16, 18), next != null ? $"{next.n} pieces: {next.Say}" : "Complete: " + s.All.Last().Say, _l, 14); _l.fontSize = 15; y += 43;
            }
            if (y == p.y) { _l.normal.textColor = Dim * 0.8f; UiText.Label(new Rect(p.x + 4, y, p.width, 22), "No set yet. Pieces of one set are stronger together.", _l); _l.normal.textColor = Dim; }
        }
    }
}
