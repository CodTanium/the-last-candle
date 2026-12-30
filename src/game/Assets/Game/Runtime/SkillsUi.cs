using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The Warden's skill tree as cards in three rows. One click = one point.</summary>
    public static class SkillsUi
    {
        static readonly string[] Rows = { "First steps", "Tempered", "Warden of the candle" };
        static string Icon(SkillNode n) => n.Ability switch { "cleave" => "cleave", "sunder" => "sunder", "leap" => "leap", _ => n.Stat switch { StatId.Armor => "slot_chest", StatId.MaxHealth => "potion", StatId.ResourceGen => "shout", StatId.CritChance => "slot_weapon", _ => "emblem" } };
        static string P(float v) => (v * 100f).ToString("0") + "%";
        static string Does(SkillNode n)
        {
            string s = ""; void Add(string t) => s += (s == "" ? "" : ", ") + t; if (n.AbilityDamagePct != 0f) Add($"{Name(n.Ability)} hits {P(n.AbilityDamagePct)} harder"); if (n.AbilityCostFlat != 0f) Add($"costs {n.AbilityCostFlat:0} less Fury"); if (n.AbilityCooldownPct != 0f) Add($"{Name(n.Ability)} is ready {P(n.AbilityCooldownPct)} sooner");
            if (n.Stat != StatId.Count) Add(n.PctPerRank != 0f ? $"+{P(n.PctPerRank)} {BackpackUi.Nice(n.Stat)}" : n.Stat == StatId.Armor ? $"+{n.FlatPerRank:0} armor" : n.Stat == StatId.DamageReduction ? $"{P(n.FlatPerRank)} less damage taken" : $"+{P(n.FlatPerRank)} {BackpackUi.Nice(n.Stat)}"); return s + (n.MaxRank > 1 ? " per rank" : "");
        }
        static string Name(string a) => a switch { "cleave" => "Cleave", "sunder" => "Sunder", "leap" => "Leap", _ => a };
        /// <summary>0 = the Warden, 1 = farmin, 2 = combos.</summary>
        public static int Tab;
        static void Tabs(Rect w) { for (int i = 0; i < 3; i++) { var r = new Rect(w.x + 24 + i * 152, w.y + 18, 144, 36); int pts = i == 2 ? 0 : i == 0 ? PlayerController.Instance.Progress.SkillPoints : FarmBook.S.Points; if (Kit.Button(r, (i == 0 ? "Warden" : i == 1 ? "Farmin" : "Combos") + (pts > 0 ? $"  ({pts})" : ""))) Tab = i; if (i == Tab) Kit.Fill(new Rect(r.x + 10, r.yMax + 2, r.width - 20, 3), Kit.Gold); } }
        /// <summary>The eight combos: first this, then that. A found one is lit.</summary>
        static void DrawCombos(Rect w)
        {
            Kit.Mid.normal.textColor = Kit.Soft; UiText.Label(new Rect(w.x, w.y + 72, w.width, 24), "Do the first thing, then the second within three seconds. The combo wakes by itself and costs nothing.", Kit.Mid);
            for (int i = 0; i < Combos.All.Length; i++)
            {
                var c = Combos.All[i]; bool known = Combos.Known(c.Id); var col = HeroPower.Glow(c.Elem); var r = new Rect(w.x + 40 + i % 2 * 566, w.y + 108 + i / 2 * 144, 554, 134); Kit.Fill(r, new Color(0.035f, 0.026f, 0.022f, 0.75f)); if (known) UiArt.Draw(r, Kit.Glow, new Color(col.r, col.g, col.b, 0.16f)); Kit.Fill(new Rect(r.x, r.y, 3, r.height), known ? col : new Color(0.32f, 0.27f, 0.21f));
                var ic = new Rect(r.x + 16, r.y + 16, 76, 76); UiArt.Draw(ic, Kit.Well, Color.white); var pic = BackpackUi.Icon(c.Icon); if (pic != null) UiArt.Draw(new Rect(ic.x + 7, ic.y + 7, 62, 62), pic, known ? Color.white : new Color(0.6f, 0.58f, 0.55f, 0.75f)); int f = Kit.Head.fontSize; Kit.Head.fontSize = 25; UiText.Label(new Rect(r.x + 108, r.y + 10, 330, 30), c.Name, Kit.Head); Kit.Head.fontSize = f; Kit.Right.normal.textColor = known ? new Color(0.55f, 0.85f, 0.5f) : Kit.Soft; UiText.Label(new Rect(r.xMax - 130, r.y + 12, 116, 22), known ? "found" : "not found yet", Kit.Right); Kit.Right.normal.textColor = Kit.Bone; UiText.Label(new Rect(r.x + 108, r.y + 46, 430, 76), c.Text, Kit.Dim);
            }
        }
        /// <summary>Returns true when the window should close.</summary>
        public static bool Draw(PlayerController pc)
        {
            var keep = Kit.Begin(0.72f, new Rect(200, 60, 1200, 780)); var t = pc.Tree; var w = new Rect(200, 60, 1200, 780); Kit.Window(w, Tab == 2 ? "Combos" : Tab == 1 ? "Farmin skills" : "Warden skills"); Tabs(w); if (Tab != 0) { if (Tab == 1) FarmSkills.Draw(w); else DrawCombos(w); bool bye = Kit.Button(new Rect(w.xMax - 240, w.yMax - 62, 200, 40), Pad.Active ? "Close  (B)" : "Close  (K)"); Kit.End(keep); return bye; } int free = pc.Progress.SkillPoints; Kit.Mid.normal.textColor = free > 0 ? Kit.Gold : Kit.Soft; UiText.Label(new Rect(w.x, w.y + 74, w.width, 24), $"Points to spend: {free}     spent: {t.Spent}", Kit.Mid); Kit.Mid.normal.textColor = Kit.Soft; bool close = false;
            for (int tier = 0; tier < 3; tier++)
            {
                var row = t.Nodes.FindAll(n => n.Tier == tier); float y = w.y + 112 + tier * 190; bool open = t.Spent >= tier * SkillTree.PointsPerTier; Kit.Head.normal.textColor = open ? Kit.Gold : new Color(0.55f, 0.48f, 0.38f); UiText.Label(new Rect(w.x + 40, y, 600, 32), Rows[tier] + (open ? "" : $"   (spend {tier * SkillTree.PointsPerTier - t.Spent} more points)"), Kit.Head); Kit.Head.normal.textColor = Kit.Gold;
                for (int i = 0; i < row.Count; i++)
                {
                    var n = row[i]; var r = new Rect(w.x + 40 + i * 376, y + 38, 364, 134); int rank = t.Rank(n.Id); bool full = rank >= n.MaxRank, can = t.CanSpend(n.Id, out _) && free > 0, over = r.Contains(Pad.Mouse); bool hit = Pad.Hit(r); Kit.Fill(r, new Color(0.035f, 0.026f, 0.022f, 0.75f)); UiArt.Draw(r, Kit.Glow, full ? new Color(1f, 0.6f, 0.2f, 0.26f) : can ? new Color(1f, 0.75f, 0.35f, over ? 0.3f : 0.14f) : Color.clear);
                    var c = full ? Kit.Gold : can ? Kit.Bronze : new Color(0.32f, 0.27f, 0.21f); Kit.Fill(new Rect(r.x, r.y, r.width, 2), c); Kit.Fill(new Rect(r.x, r.yMax - 2, r.width, 2), c); Kit.Fill(new Rect(r.x, r.y, 2, r.height), c); Kit.Fill(new Rect(r.xMax - 2, r.y, 2, r.height), c);
                    var ic = new Rect(r.x + 14, r.y + 16, 66, 66); UiArt.Draw(ic, Kit.Well, Color.white); var pic = UiArt.Icon(Icon(n)); if (pic != null) UiArt.Draw(new Rect(ic.x + 9, ic.y + 9, 48, 48), pic, rank > 0 ? Kit.Gold : can ? Kit.Bone : new Color(0.5f, 0.45f, 0.38f)); Kit.Head.fontSize = 25; UiText.Label(new Rect(r.x + 94, r.y + 12, 260, 28), n.Name, Kit.Head); Kit.Head.fontSize = 29; UiText.Label(new Rect(r.x + 94, r.y + 44, 258, 60), Does(n), Kit.Dim);
                    for (int k = 0; k < n.MaxRank; k++) { var d = new Rect(r.x + 14 + k * 23, r.y + 98, 17, 17); UiArt.Draw(d, Kit.Well, Color.white); if (k < rank) UiArt.Draw(new Rect(d.x + 3, d.y + 3, 11, 11), UiArt.Bar, Kit.Gold); } string need = n.Requires != "" && t.Rank(n.Requires) < n.RequiresRank ? "needs " + t.Nodes.Find(q => q.Id == n.Requires)?.Name + (n.RequiresRank > 1 ? " " + n.RequiresRank : "") : full ? "mastered" : can ? "click to learn" : ""; UiText.Label(new Rect(r.x + 94, r.y + 96, 258, 22), Pad.Active && can ? "A: learn" : need, Kit.Right);
                    if (over && Pad.Active) Pad.Frame(r); if (over && !hit && Event.current.type == EventType.MouseDown && Event.current.button == 0) { hit = true; Event.current.Use(); } if (hit && can && pc.Progress.SpendPoint()) { t.Spend(n.Id); Sfx.Play("key", Vector3.zero, 0.7f, 1.2f); } else if (hit) Sfx.Play("ui", Vector3.zero, 0.3f, 0.6f);
                }
            }
            if (Kit.Button(new Rect(w.x + 40, w.yMax - 62, 240, 40), "Take all points back", t.Spent > 0)) pc.Progress.RefundPoints(t.Reset()); if (Kit.Button(new Rect(w.xMax - 240, w.yMax - 62, 200, 40), Pad.Active ? "Close  (B)" : "Close  (K)")) close = true; Kit.End(keep); return close;
        }
    }
}
