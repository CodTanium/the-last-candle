using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Small signs for menus, drawn in code from simple shapes (no files, sharp at every size).</summary>
    public static class MenuSigns
    {
        static readonly Dictionary<string, Texture2D> _all = new Dictionary<string, Texture2D>();
        static float Disc(Vector2 p, float x, float y, float r) => new Vector2(p.x - x, p.y - y).magnitude - r;
        static float Box(Vector2 p, float x, float y, float w, float h) { float a = Mathf.Abs(p.x - x) - w, b = Mathf.Abs(p.y - y) - h; return new Vector2(Mathf.Max(a, 0), Mathf.Max(b, 0)).magnitude + Mathf.Min(Mathf.Max(a, b), 0f); }
        static float Seg(Vector2 p, float ax, float ay, float bx, float by, float r) { var a = new Vector2(ax, ay); var d = new Vector2(bx, by) - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return (p - a - d * t).magnitude - r; }
        static float Any(params float[] d) { float m = 9f; foreach (var v in d) m = Mathf.Min(m, v); return m; }
        static float Cut(float a, float b) => Mathf.Max(a, -b);
        static float Ring(Vector2 p, float x, float y, float r, float t) => Mathf.Abs(new Vector2(p.x - x, p.y - y).magnitude - r) - t;

        /// <summary>White on clear: colour it where it is drawn.</summary>
        public static Texture2D Pic(string id)
        {
            if (_all.TryGetValue(id, out var t) && t != null) return t; const int n = 64; t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var c = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f); c[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - Shape(id, p) * n * 0.42f)); }
            t.SetPixels(c); t.Apply(true, true); return _all[id] = t;
        }
        static float Shape(string id, Vector2 p)
        {
            float ax = Mathf.Abs(p.x);
            switch (id)
            {
                case "candle": { float w = 0.27f * Mathf.Sqrt(Mathf.Clamp01((0.92f - p.y) / 0.62f)) * Mathf.Clamp01((p.y - 0.12f) / 0.22f); return Any(Box(p, 0, -0.42f, 0.26f, 0.38f), Seg(p, 0, 0, 0, 0.18f, 0.035f), p.y > 0.12f && p.y < 0.92f ? ax - w : 9f, Box(p, 0, -0.84f, 0.55f, 0.06f)); }
                case "save": return Cut(Cut(Box(p, 0, 0, 0.62f, 0.62f) - 0.08f, Box(p, 0.05f, 0.5f, 0.34f, 0.24f)), Ring(p, 0, -0.28f, 0.24f, 0.06f));
                case "load": return Any(Cut(Ring(p, 0, 0, 0.6f, 0.1f), Box(p, 0.62f, 0.42f, 0.4f, 0.34f)), Any(Seg(p, 0.32f, 0.52f, 0.72f, 0.5f, 0.09f), Seg(p, 0.32f, 0.52f, 0.42f, 0.9f, 0.09f)), Seg(p, 0, 0, 0, 0.36f, 0.07f), Seg(p, 0, 0, 0.24f, -0.12f, 0.07f));
                case "bag": return Any(Cut(Disc(new Vector2(p.x, p.y * 0.95f), 0, -0.26f, 0.6f), Seg(p, -0.3f, -0.05f, 0.3f, -0.05f, 0.05f)), Seg(p, -0.3f, 0.42f, 0.3f, 0.42f, 0.09f), Seg(p, -0.3f, 0.82f, -0.16f, 0.45f, 0.08f), Seg(p, 0.3f, 0.82f, 0.16f, 0.45f, 0.08f), Seg(p, 0, 0.8f, 0, 0.45f, 0.08f));
                case "star": { float a = Mathf.Atan2(p.x, p.y), k = Mathf.PI / 5f; a = Mathf.Abs(Mathf.Repeat(a + k, 2f * k) - k); var q = p.magnitude * new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var u = new Vector2(0.88f, 0); var v = 0.38f * new Vector2(Mathf.Cos(k), Mathf.Sin(k)); var e = (v - u).normalized; return (q.x - u.x) * -e.y * -1f + (q.y - u.y) * -e.x * 1f; }
                case "map": { float fold = p.x < -0.27f ? (p.x + 0.8f) * 0.3f : p.x < 0.27f ? 0.16f - (p.x + 0.27f) * 0.3f : (p.x - 0.27f) * 0.3f; var q = new Vector2(p.x, p.y - fold + 0.08f); return Cut(Cut(Box(q, 0, 0, 0.8f, 0.58f), Box(p, -0.27f, 0, 0.03f, 1f)), Any(Box(p, 0.27f, 0, 0.03f, 1f), Seg(p, 0.42f, 0.12f, 0.66f, -0.12f, 0.05f), Seg(p, 0.42f, -0.12f, 0.66f, 0.12f, 0.05f))); }
                case "skull": return Cut(Any(Disc(p, 0, 0.18f, 0.62f), Box(p, 0, -0.5f, 0.32f, 0.26f) - 0.04f), Any(Disc(new Vector2(ax, p.y), 0.25f, 0.08f, 0.17f), Seg(p, 0, -0.16f, 0, -0.24f, 0.06f), Box(new Vector2(ax, p.y), 0.13f, -0.66f, 0.03f, 0.16f)));
                case "magnet": return Any(Mathf.Max(Ring(p, 0, 0.1f, 0.5f, 0.17f), 0.1f - p.y), Box(new Vector2(ax, p.y), 0.5f, -0.1f, 0.17f, 0.22f), Box(new Vector2(ax, p.y), 0.5f, -0.56f, 0.17f, 0.14f));
                case "people": return Any(Disc(p, -0.36f, 0.4f, 0.25f), Disc(p, 0.36f, 0.4f, 0.25f), Mathf.Max(Disc(new Vector2(ax, p.y), 0.36f, -0.52f, 0.52f), -0.66f - p.y, Mathf.Max(-ax + 0.03f, -9f)));
                case "gear": { float a = Mathf.Atan2(p.y, p.x), r = p.magnitude, k = Mathf.PI / 4f; a = Mathf.Repeat(a + k / 2f, k) - k / 2f; var q = r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)); return Cut(Any(r - 0.58f, Box(q, 0.66f, 0, 0.18f, 0.15f) - 0.02f), r - 0.24f); }
                case "unstuck": return Any(Seg(p, 0, -0.2f, 0, 0.62f, 0.12f), Seg(p, 0, 0.72f, -0.36f, 0.34f, 0.12f), Seg(p, 0, 0.72f, 0.36f, 0.34f, 0.12f), Seg(p, -0.62f, -0.25f, -0.62f, -0.68f, 0.11f), Seg(p, 0.62f, -0.25f, 0.62f, -0.68f, 0.11f), Seg(p, -0.62f, -0.68f, 0.62f, -0.68f, 0.11f));
                case "home": return Any(Box(p, 0, -0.34f, 0.5f, 0.42f) - 0.02f, Mathf.Max(ax * 0.75f + p.y - 0.78f, 0.06f - p.y)) is var h ? Cut(h, Box(p, 0, -0.5f, 0.15f, 0.28f)) : 9f;
                case "door": return Any(Cut(Box(p, -0.18f, 0, 0.52f, 0.8f), Box(p, -0.1f, 0, 0.4f, 0.66f)), Seg(p, -0.05f, 0, 0.8f, 0, 0.09f), Seg(p, 0.5f, 0.3f, 0.82f, 0, 0.09f), Seg(p, 0.5f, -0.3f, 0.82f, 0, 0.09f));
                case "screen": return Any(Cut(Box(p, 0, 0.18f, 0.74f, 0.5f) - 0.05f, Box(p, 0, 0.18f, 0.62f, 0.38f)), Box(p, 0, -0.5f, 0.1f, 0.18f), Box(p, 0, -0.7f, 0.38f, 0.07f));
                case "sound": return Any(Mathf.Max(ax - 9f, Mathf.Max(Mathf.Abs(p.y) - Mathf.Clamp(p.x + 0.62f, 0.22f, 0.56f), Mathf.Max(-0.78f - p.x, p.x + 0.06f))), Mathf.Max(Ring(p, 0, 0, 0.36f, 0.07f), 0.16f - p.x), Mathf.Max(Ring(p, 0, 0, 0.7f, 0.07f), Mathf.Abs(p.y) * 1.05f - p.x));
                case "sword": return Any(Seg(p, -0.3f, -0.3f, 0.66f, 0.66f, 0.12f), Seg(p, -0.52f, -0.08f, -0.08f, -0.52f, 0.08f), Seg(p, -0.72f, -0.72f, -0.4f, -0.4f, 0.08f));
                default: return Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.7f;
            }
        }
    }
}
