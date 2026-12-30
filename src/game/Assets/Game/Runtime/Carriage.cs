using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The trader who steps off the night line and stands in front of it as long as it stands: things nobody else has, for a lot of ashes, other ones with every train; one thing that belongs to this part of the year;
    /// and this trader pays more than anybody for legendary things and for the one thing on the list of the day. What was bought once does not come again. Saved with the chests ("car_...").
    /// </summary>
    public static class Carriage
    {
        public sealed class Offer { public ItemStack Item; public int Price; public string Key = "", Why = ""; public bool Season, Got; }
        public const string Who = "zelie"; const string V = "car_v_"; public static readonly List<Offer> Stock = new List<Offer>(); public static ItemDef Wish; public static int WishN, WishPay; static int _made = -1, _day = -1, _lv; static string _msg = ""; static float _at = -9f;
        static readonly string[] Seasons = { "season_thaw", "season_sowing", "season_blossom", "season_hay", "season_thunder", "season_harvest", "season_feast", "season_leaf", "season_frost", "season_night" };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { _made = -1; FarmUi.Extra["carriage"] = (new Rect(130, 60, 1340, 780), "The last carriage", Draw); }
        /// <summary>How many trains have come. Every train is another shop.</summary>
        public static int Visit { get { var k = LootChest.Taken.FirstOrDefault(t => t.StartsWith(V)); return k != null && int.TryParse(k.Substring(V.Length), out var n) ? n : 0; } }
        public static void Arrive() { int n = Visit + 1; LootChest.Taken.RemoveWhere(t => t.StartsWith(V)); LootChest.Taken.Add(V + n); Fill(); }
        static bool Has(string k) => LootChest.Taken.Contains("car_got_" + k);

        public static void Fill()
        {
            int lv = PlayerController.Instance != null ? PlayerController.Instance.Progress.Level : 1; if (_made == Visit && _day == Year.Day && _lv == lv) return; _made = Visit; _day = Year.Day; _lv = lv; Stock.Clear(); var rng = new Rng((uint)(Visit * 7919 + 4241));
            void Put(ItemStack s, int price, string key, string why, bool season = false) => Stock.Add(new Offer { Item = s, Price = price, Key = key, Why = why, Season = season, Got = Has(key) });
            var se = ItemDb.Get(Seasons[Year.Day]); if (se != null) Put(new ItemStack(se), 2800, se.id, $"Only in the part of the year called {Year.Now.Name}", true);
            var one = ItemDb.Items.Values.Where(d => d.id.StartsWith("train_") && !Has(d.id)).OrderBy(d => d.id).ToList(); for (int i = 0; i < 3 && one.Count > 0; i++) { var d = one[rng.Range(0, one.Count)]; one.Remove(d); Put(new ItemStack(d), d.value * 2, d.id, "There is only one"); }
            // two fine blades from the second wagon, already worked by a smith
            var blades = ItemDb.Items.Values.Where(d => d.type == "weapon" && d.rarity >= 3 && !d.grow && d.value > 300 && d.world == "" && d.lvl <= lv + 2).OrderBy(d => d.id).ToList(); for (int i = 0; i < 2 && blades.Count > 0; i++) { var d = blades[rng.Range(0, blades.Count)]; blades.Remove(d); var s = new ItemStack(d) { Tier = 2, Rank = 3 }; LootTable.Roll(s, rng, lv + 3); Put(s, (int)(MarketBook.M.Fair(s) * 2.4f / 50) * 50 + 200, $"b{Visit}_{i}", "Worked by a smith on the coast, tier II"); }
            var want = ItemDb.Items.Values.Where(d => d.type is "ore" or "material" or "trophy" or "crop" && d.value >= 8 && d.value <= 200 && d.world == "" && !d.Quest).OrderBy(d => d.id).ToList(); Wish = want.Count > 0 ? want[rng.Range(0, want.Count)] : null; if (Wish != null) { WishN = Mathf.Clamp(300 / Wish.value, 1, 12); WishPay = Mathf.CeilToInt(Wish.value * WishN * 3f); }
        }
        public static bool Buy(Offer o) { var b = PlayerController.Instance.Bag; if (o == null || o.Got || b.Ashes < o.Price) return false; b.Ashes -= o.Price; if (!MarketBook.Give(o.Item)) { b.Ashes += o.Price; return false; } o.Got = true; LootChest.Taken.Add("car_got_" + o.Key); b.Touch(); return true; }
        public static bool Buys(ItemStack s) => Market.Tradable(s) && s.Def.Gear && s.Def.rarity >= 3; /// <summary>Two thirds of what the thing is worth today: far more than any shop, less than an auction can bring.</summary>
        public static int Pays(ItemStack s) => Mathf.Max(1, Mathf.RoundToInt(MarketBook.M.Fair(s) * 0.62f));
        public static bool WishDone => Has("w" + Visit); public static bool GiveWish() { var b = PlayerController.Instance.Bag; if (Wish == null || WishDone || !b.Pay(Wish.id, WishN)) return false; b.Ashes += WishPay; LootChest.Taken.Add($"car_got_w{Visit}"); b.Touch(); return true; }
        static void Note(string s) { _msg = s; _at = Time.unscaledTime; } static void L(float x, float y, float w, string t, GUIStyle st, Color? c = null, int size = 0) => FarmUi.Write(x, y, w, t, st, c, size);

        static bool Draw(Rect w, PlayerController pc)
        {
            Fill(); var line = Train.Line; L(w.x + 30, w.y + 76, 900, line != null && line.Here ? $"The train leaves in {MarketUi.Left(line.LeavesIn)}. The next one brings other things." : "The train is gone. Come back with the next one.", Kit.Text, Kit.Gold); int i = 0; Offer over = null;
            foreach (var o in Stock)
            {
                var r = new Rect(w.x + 28 + i % 3 * 296, w.y + 112 + i / 3 * 222, 286, 212); i++; bool hot = r.Contains(Pad.Mouse); if (hot) over = o; Kit.Fill(r, hot ? new Color(0.13f, 0.09f, 0.06f, 0.95f) : new Color(0.04f, 0.03f, 0.026f, 0.88f)); var c = o.Season ? new Color(0.55f, 0.9f, 1f) : BackpackUi.Rar[o.Item.Def.rarity]; Kit.Fill(new Rect(r.x, r.y, r.width, 2), c); var ic = new Rect(r.x + 12, r.y + 14, 92, 92); if (!o.Got) UiArt.Draw(new Rect(ic.x - 26, ic.y - 26, 144, 144), Kit.Glow, c * new Color(1, 1, 1, 0.22f + 0.08f * Mathf.Sin(Time.unscaledTime * 2f + i))); UiArt.Draw(ic, Kit.Well, Color.white); var t = BackpackUi.Icon(o.Item.Def.icon); if (t != null) UiArt.Draw(new Rect(ic.x + 6, ic.y + 6, 80, 80), t, new Color(1, 1, 1, o.Got ? 0.3f : 1f));
                L(r.x + 114, r.y + 14, 164, o.Item.Name, Kit.Text, c, 16); L(r.x + 12, r.y + 112, 262, o.Why, Kit.Dim, null, 13); if (o.Item.Def.power != "" && Powers.Text(o.Item.Def.power) is { } pw) L(r.x + 12, r.y + 130, 262, pw, Kit.Dim, new Color(1f, 0.6f, 0.25f), 12); if (o.Got) L(r.x, r.yMax - 34, r.width, "Yours", Kit.Mid, Kit.Soft); else if (Kit.Button(new Rect(r.x + 12, r.yMax - 42, 262, 34), $"{o.Price:N0} ashes", pc.Bag.Ashes >= o.Price)) { if (Buy(o)) { Note($"{o.Item.Name} is yours. \"Take care of it. It will take care of you.\""); Sfx.Play("loot", Vector3.zero, 1f); } else Note("Your backpack and your stash are full."); }
            }
            // right side: what the trader pays for, or the card of the thing under the mouse
            var a = new Rect(w.x + 924, w.y + 112, w.width - 952, 434); Kit.Fill(a, new Color(0.04f, 0.03f, 0.026f, 0.88f)); if (over != null) { L(a.x + 18, a.y + 12, a.width - 36, over.Item.Name, Kit.Text, BackpackUi.Rar[over.Item.Def.rarity], 18); float y = a.y + 46; foreach (var (t, c) in BackpackUi.Words(pc, over.Item)) { float h = Kit.Dim.CalcHeight(new GUIContent(t), a.width - 36); if (y + h > a.yMax - 70) break; L(a.x + 18, y, a.width - 36, t, Kit.Dim, c, 15); y += h + 5; } L(a.x + 18, a.yMax - 62, a.width - 36, "\"" + over.Item.Def.desc + "\"", Kit.Dim, new Color(0.7f, 0.62f, 0.5f), 13); }
            else
            {
                L(a.x + 18, a.y + 12, a.width - 36, "I buy epic and legendary things", Kit.Text, Kit.Gold); int n = 0; for (int k = 0; k < pc.Bag.Bag.Length && n < 8; k++) { var s = pc.Bag.Bag[k]; if (!Buys(s)) continue; var r = new Rect(a.x + 12, a.y + 44 + n++ * 47, a.width - 24, 43); Kit.Fill(r, new Color(0.09f, 0.065f, 0.045f, 0.9f)); var t = BackpackUi.Icon(s.Def.icon); if (t != null) UiArt.Draw(new Rect(r.x + 4, r.y + 3, 37, 37), t, Color.white); L(r.x + 48, r.y + 4, r.width - 160, s.Name, Kit.Dim, BackpackUi.Rar[s.Def.rarity], 13); int pay = Pays(s); if (Kit.Button(new Rect(r.xMax - 106, r.y + 6, 100, 31), $"Sell: {pay:N0}")) { pc.Bag.Bag[k] = null; pc.Bag.Ashes += pay; pc.Bag.Touch(); Note($"Sold {s.Name} for {pay:N0} ashes"); Sfx.Play("coin_water", Vector3.zero, 0.8f); } } if (n == 0) L(a.x + 18, a.y + 60, a.width - 36, "You carry none. Common things do not interest me. The board on the square takes those.", Kit.Dim);
            }
            var q = new Rect(w.x + 28, w.y + 562, w.width - 56, 132); Kit.Fill(q, new Color(0.04f, 0.03f, 0.026f, 0.88f)); if (Wish != null) { var t = BackpackUi.Icon(Wish.icon); UiArt.Draw(new Rect(q.x + 16, q.y + 18, 94, 94), Kit.Well, Color.white); if (t != null) UiArt.Draw(new Rect(q.x + 22, q.y + 24, 82, 82), t, Color.white); L(q.x + 128, q.y + 16, 700, "On my list with this train", Kit.Dim); L(q.x + 128, q.y + 38, 700, $"{WishN} x {Wish.name}", Kit.Head, BackpackUi.Rar[Wish.rarity], 28); int have = pc.Bag.Count(Wish.id); L(q.x + 128, q.y + 82, 700, WishDone ? "Thank you. That was the whole list." : $"You have {have}. I pay {WishPay:N0} ashes, three times what it is worth.", Kit.Text, have >= WishN || WishDone ? new Color(0.62f, 0.95f, 0.45f) : Kit.Bone, 16); if (!WishDone && Kit.Button(new Rect(q.xMax - 260, q.y + 44, 236, 44), $"Hand over, +{WishPay:N0}", have >= WishN) && GiveWish()) { Note("\"At last. You do not want to know what for.\""); Sfx.Play("coin_water", Vector3.zero, 0.9f); } }
            if (Time.unscaledTime - _at < 5f) L(w.x + 30, w.yMax - 56, w.width - 280, _msg, Kit.Text, Kit.Gold); return false;
        }
    }
}
