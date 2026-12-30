using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The farm side of the backpack window: the tab "Farmin" (the farmin bag) and the page "Farmin stash" of every stash, with the products that can be made of what lies there.</summary>
    public sealed partial class BackpackUi
    {
        static bool _farmStash; /// <summary>Opens the stash on the farmin page, or the backpack on the farmin tab.</summary>
        public static void Farmin(bool stash) { Show(stash ? Mode.Stash : Mode.Bag); _farmStash = stash; if (_i != null) { _i._tab = FarmTab; _i._select = false; } }
        void StashTabs(Rect p) { for (int i = 0; i < 2; i++) { bool on = _farmStash == (i == 1); var r = new Rect(p.x + 18 + i * 176, p.y + 62, 170, 30); if (Btn(r, i == 0 ? "Stash" : "Farmin stash")) { _farmStash = i == 1; _tab = i == 1 ? FarmTab : 0; _select = false; } if (on) Fill(new Rect(r.x + 8, r.yMax - 4, r.width - 16, 2), Gold); } }

        /// <summary>The farmin bag in the backpack window: 60 cells and what to do with them.</summary>
        void FarmBag(PlayerController pc, Rect a)
        {
            var bag = pc.Bag; Grid(pc, bag.Farm, new Rect(a.x, a.y, a.width, 232), 13, 46.4f); float y = a.y + 242; UiText.Label(new Rect(a.x, y, a.width, 22), "Farm things come here by themselves. When it is full: the farmin stash.", _l);
            var ideas = FarmAuto.Ideas; var now = ideas.Where(i => i.Now).Take(4).ToList(); UiText.Label(new Rect(a.x, y + 26, 300, 22), now.Count > 0 ? "You can make now:" : ideas[0].P.Blocks.Count == 0 ? $"Next: {ideas[0].D.name}, {FarmUi.State(ideas[0])}" : "Buy seeds at the seed chest in the great barn.", _l);
            for (int i = 0; i < now.Count; i++) { var r = new Rect(a.x + i * 52, y + 50, 48, 48); Cell(r, new ItemStack(now[i].D, now[i].Most * now[i].R.Count)); if (!r.Contains(Pad.Mouse)) continue; _tip = new ItemStack(now[i].D); _tipWorn = false; _tipPrice = "Click: how to make it"; if (Pad.Hit(r) || Event.current.type == EventType.MouseDown && Event.current.button == 0) { if (Event.current.type == EventType.MouseDown) Event.current.Use(); FarmUi.Book(now[i].R.Out); return; } }
            if (Btn(new Rect(a.x + 230, y + 56, 180, 36), "What can I make?")) FarmUi.Book(); if (_mode == Mode.Stash) { if (Btn(new Rect(a.x + 418, y + 56, 180, 36), "All into the stash", bag.Farm.Any(s => s != null))) Say($"{bag.Pour(bag.Farm, bag.FarmStash)} things moved"); } else if (FarmAuto.Goal != null && FarmAuto.Here && Btn(new Rect(a.x + 418, y + 56, 180, 36), "Continue farmin")) FarmAuto.Continue();
        }

        /// <summary>The farmin stash: 120 cells, and below what can be made of everything the hero has.</summary>
        void FarmStash(PlayerController pc, Rect p)
        {
            Panel(p, "Farmin stash"); StashTabs(p); var bag = pc.Bag; Grid(pc, bag.FarmStash, new Rect(p.x + 18, p.y + 100, 524, 438), 12, 43.6f); float y = p.y + 542;
            if (Btn(new Rect(p.x + 18, y, 130, 30), "Take all", bag.FarmStash.Any(s => s != null))) Say($"{bag.Pour(bag.FarmStash, bag.Farm)} things moved"); if (Btn(new Rect(p.x + 154, y, 130, 30), "Put all in", bag.Farm.Any(s => s != null))) Say($"{bag.Pour(bag.Farm, bag.FarmStash)} things moved"); if (Btn(new Rect(p.x + 290, y, 80, 30), "Sort")) bag.SortFarm(bag.FarmStash); if (Btn(new Rect(p.x + 376, y, 166, 30), "All products")) { FarmUi.Book(); return; }
            var ideas = FarmAuto.Ideas; y += 38; Suggest(new Rect(p.x + 18, y, 258, 240), "You can make now", ideas.Where(i => i.Now).Take(4).ToArray(), "Nothing yet. Look on the right for what is almost there."); Suggest(new Rect(p.x + 284, y, 258, 240), "Almost", ideas.Where(i => !i.Now && i.P.Blocks.Count == 0).Take(4).ToArray(), "Nothing. A higher farmin level opens more.");
        }
        void Suggest(Rect a, string title, FarmAuto.Idea[] list, string none)
        {
            var was = _l.normal.textColor; _l.normal.textColor = Gold; UiText.Label(new Rect(a.x, a.y, a.width, 22), title, _l); _l.normal.textColor = was; if (list.Length == 0) { UiText.Label(new Rect(a.x, a.y + 26, a.width, 60), none, _wrap); return; } int size = _l.fontSize;
            for (int i = 0; i < list.Length; i++)
            {
                var d = list[i]; var r = new Rect(a.x, a.y + 24 + i * 55, a.width, 52); bool over = r.Contains(Pad.Mouse), can = d.Now || d.Trouble == ""; Fill(r, over ? new Color(0.2f, 0.14f, 0.09f) : new Color(0.09f, 0.07f, 0.06f)); Cell(new Rect(r.x + 3, r.y + 3, 46, 46), new ItemStack(d.D, d.Now ? d.Most * d.R.Count : 1), 0f); _l.fontSize = 13; _l.normal.textColor = Rar[d.D.rarity]; UiText.Label(new Rect(r.x + 55, r.y + 3, 200, 18), d.D.name, _l); _l.fontSize = 11; _l.normal.textColor = d.Now ? Good : can ? new Color(0.5f, 0.8f, 1f) : Dim; UiText.Label(new Rect(r.x + 55, r.y + 24, 124, 26), d.Now ? S1(d.D) : d.P.Lacks, Two()); _l.normal.textColor = was; _l.fontSize = size;
                if (over) { _tip = new ItemStack(d.D); _tipWorn = false; _tipPrice = d.Now ? $"You can make {d.Most * d.R.Count} now" : d.Trouble != "" ? d.Trouble : "It can grow: " + d.P.Lacks; } if (Btn(new Rect(r.xMax - 76, r.y + 22, 72, 26), d.Now ? "Make it" : can ? "Grow it" : "No seed", can)) { FarmAuto.Make(d.R.Out, 1); return; } if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); FarmUi.Book(d.R.Out); return; }
            }
        }
        static string S1(ItemDef d) { var t = Farming.Does(d); return t == "" ? "for the kitchen" : t.Split('.')[0]; } static GUIStyle _two; static GUIStyle Two() { _two ??= new GUIStyle(_l) { wordWrap = true, fontSize = 11, alignment = TextAnchor.UpperLeft }; _two.normal.textColor = _l.normal.textColor; return _two; }
    }
}
