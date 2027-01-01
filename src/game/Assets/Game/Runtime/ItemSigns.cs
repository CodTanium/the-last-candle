using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Small signs that say what a thing is good for: heart = health, shield = armour, sword = damage, eye = crit, star = spells, drop = mana, boot = moving, arrow = quick blows, flame = its element. Drawn in code, the same in every window.</summary>
    public static class ItemSigns
    {
        public enum Sign { Heart, Shield, Sword, Eye, Star, Drop, Boot, Arrow, Flame, Crown }
        static readonly Dictionary<Sign, Texture2D> _all = new Dictionary<Sign, Texture2D>();
        public static Color Tint(Sign s) => s switch { Sign.Heart => new Color(1f, 0.35f, 0.33f), Sign.Shield => new Color(0.75f, 0.82f, 0.95f), Sign.Sword => new Color(1f, 0.72f, 0.35f), Sign.Eye => new Color(1f, 0.92f, 0.4f), Sign.Star => new Color(0.82f, 0.55f, 1f), Sign.Drop => new Color(0.4f, 0.68f, 1f), Sign.Boot => new Color(0.55f, 1f, 0.6f), Sign.Arrow => new Color(0.55f, 1f, 0.95f), _ => Color.white };
        public static Texture2D Pic(Sign s)
        {
            if (_all.TryGetValue(s, out var t) && t != null) return t; const int n = 40; t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Dist(s, (x + 0.5f) / n * 2.4f - 1.2f, (y + 0.5f) / n * 2.4f - 1.2f), body = Mathf.Clamp01(0.5f - d * 9f), rim = Mathf.Clamp01(0.5f - (d - 0.17f) * 9f); t.SetPixel(x, y, new Color(body, body, body, rim)); }
            t.Apply(); return _all[s] = t;
        }
        // distance to the shape: below 0 = inside; x and y from -1 to 1, y up
        static float Dist(Sign s, float x, float y)
        {
            float ax = Mathf.Abs(x); float C(float cx, float cy, float r) => new Vector2(x - cx, y - cy).magnitude - r; float B(float cx, float cy, float w, float h) => Mathf.Max(Mathf.Abs(x - cx) - w, Mathf.Abs(y - cy) - h);
            switch (s)
            {
                case Sign.Heart: { float lobe = new Vector2(ax - 0.42f, y - 0.32f).magnitude - 0.46f, tip = Mathf.Max((ax * 0.74f - y * 0.67f) - 0.58f, y - 0.36f); return Mathf.Min(lobe, Mathf.Max(tip, -0.9f - y)); }
                case Sign.Shield: return Mathf.Max(Mathf.Max(ax - 0.72f, y - 0.8f), new Vector2(ax + 0.55f, Mathf.Min(0f, y - 0.15f)).magnitude - 1.27f);
                case Sign.Sword: { float a = (x + y) * 0.7071f, b = (y - x) * 0.7071f; float blade = Mathf.Max(Mathf.Abs(b) - 0.15f, Mathf.Max(a - 1.05f + Mathf.Abs(b), -0.35f - a)), guard = Mathf.Max(Mathf.Abs(b) - 0.48f, Mathf.Abs(a + 0.42f) - 0.11f), grip = Mathf.Max(Mathf.Abs(b) - 0.1f, Mathf.Abs(a + 0.8f) - 0.32f); return Mathf.Min(blade, Mathf.Min(guard, grip)); }
                case Sign.Eye: { float lid = Mathf.Max(new Vector2(x, y + 0.62f).magnitude - 1.12f, new Vector2(x, y - 0.62f).magnitude - 1.12f); return Mathf.Max(lid, -Mathf.Max(-(C(0, 0, 0.16f)), C(0, 0, 0.33f)) * 1f); }
                case Sign.Star: { float an = Mathf.Atan2(x, y), r = new Vector2(x, y).magnitude, k = Mathf.Abs(Mathf.Repeat(an / (2f * Mathf.PI / 5f) + 0.5f, 1f) - 0.5f) * 2f; return (r - Mathf.Lerp(0.98f, 0.42f, k)) * 0.75f; }
                case Sign.Drop: return Mathf.Min(C(0f, -0.28f, 0.6f), Mathf.Max(ax * 0.86f + y * 0.42f - 0.42f, -0.2f - y));
                case Sign.Boot: return Mathf.Min(B(-0.25f, 0.2f, 0.32f, 0.72f), Mathf.Min(B(0.1f, -0.62f, 0.66f, 0.22f), C(0.55f, -0.55f, 0.29f)));
                case Sign.Arrow: { float q = Mathf.Repeat(x + 0.9f, 0.85f) - 0.42f; return Mathf.Max(Mathf.Abs(q - 0.32f + Mathf.Abs(y) * 0.85f) - 0.17f, Mathf.Max(Mathf.Abs(y) - 0.72f, ax - 1f)); }
                case Sign.Crown: return Mathf.Max(ax - 0.85f, Mathf.Max(-0.62f - y, y - (0.15f + 0.6f * Mathf.Abs(Mathf.Repeat(x * 1.18f + 0.5f, 1f) - 0.5f) * 2f * -1f + 0.6f)));
                default: return Mathf.Min(C(0f, -0.32f, 0.55f), Mathf.Max(new Vector2(x + 0.5f, y - 0.1f).magnitude - 0.95f, new Vector2(x - 0.62f, y - 0.1f).magnitude - 0.95f));
            }
        }
        public static Sign Of(StatId s) => s switch { StatId.MaxHealth or StatId.HealthRegen => Sign.Heart, StatId.Damage or StatId.CritDamage => Sign.Sword, StatId.CritChance => Sign.Eye, StatId.SpellPower or StatId.CooldownReduction => Sign.Star, StatId.MaxMana => Sign.Drop, StatId.MoveSpeed or StatId.MaxStamina => Sign.Boot, StatId.AttackSpeed or StatId.ResourceGen => Sign.Arrow, _ => Sign.Shield };

        /// <summary>What this one thing gives when it is worn, the strongest first. The weight makes different kinds comparable.</summary>
        public static List<(StatId stat, float value, float weight)> Gives(ItemStack s)
        {
            var sum = new Dictionary<StatId, float>(); void A(StatId k, float v) { if (v != 0f) sum[k] = (sum.TryGetValue(k, out var o) ? o : 0f) + v; } var d = s.Def; float q = s.Boost;
            A(StatId.MaxHealth, d.hp * q); A(StatId.Armor, d.def * 1.5f * q); A(StatId.MaxStamina, d.stam * q); if (d.Gear) { A(StatId.MaxMana, d.mana * q); A(StatId.CritChance, d.crit * q); } A(StatId.SpellPower, d.spellpow * q); foreach (var m in s.Mods) A(m.Stat, m.Flat + m.Pct);
            return sum.Select(k => (k.Key, k.Value, k.Key switch { StatId.MaxHealth => k.Value * 0.6f, StatId.Armor => k.Value * 0.9f, StatId.MaxMana => k.Value * 0.45f, StatId.MaxStamina => k.Value * 0.25f, StatId.HealthRegen => k.Value * 6f, _ => k.Value * 110f })).OrderByDescending(k => k.Item3).ToList();
        }
        public static bool Whole(StatId s) => s is StatId.MaxHealth or StatId.Armor or StatId.MaxMana or StatId.MaxStamina;
        public static string Say(StatId s, float v) => Whole(s) ? $"+{v:0} {BackpackUi.Nice(s)}" : s == StatId.HealthRegen ? $"+{v:0.0} {BackpackUi.Nice(s)}" : $"+{v * 100:0}% {BackpackUi.Nice(s)}";

        /// <summary>The signs of one thing: at most this many.</summary>
        public static IEnumerable<(Sign, Color)> For(ItemStack s, int most)
        {
            var d = s.Def; if (d.type == "scroll") { var k = d.boost switch { "dmg" or "fire" => Sign.Sword, "def" => Sign.Shield, "crit" => Sign.Eye, "speed" => Sign.Arrow, "regen" => Sign.Heart, _ => Sign.Star }; if (d.boost is not ("home" or "portal")) yield return (k, Tint(k)); yield break; }
            if (d.type == "skill") { if (d.elem != "") yield return (Sign.Flame, HeroPower.Glow(d.elem)); yield break; } if (!d.Gear) yield break; int n = 0;
            if (d.type == "weapon") { n++; if (d.elem != "" && d.elem != "physical") yield return (Sign.Flame, HeroPower.Glow(d.elem)); else yield return (Sign.Sword, Tint(Sign.Sword)); }
            var seen = new HashSet<Sign>(); foreach (var g in Gives(s)) { var k = Of(g.stat); if (n >= most) yield break; if (!seen.Add(k)) continue; n++; yield return (k, Tint(k)); }
        }
    }
}
