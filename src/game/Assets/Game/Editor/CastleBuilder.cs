using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Highcandle, the castle of the old guard. It stands where the bakery and the house of the old guard stood and runs south, down the back of the mountain, in three steps:
    /// the outer ward (height 0), the royal court (-6) under the front of the keep, and the garden of the guardians (-12) on a round bastion over the valley.
    /// The camera always looks north, so every court has its great front on its north side and only a low railing in the south. Pieces: tools/blender/castle.py.
    /// The plan is drawn as (u, s): u = to the right on the screen, s = metres to the south of the candle.
    /// </summary>
    public static partial class CryptBuilder
    {
        const float CastleU = 15f, SpurA = -162f, SpurB = -18f; static bool _castling = true;
        static Vector3 CW(float u, float s, float y) => W3(CastleU + u, -s, y);
        static (float u, float s) CP(float x, float z) => ((x - z) * 0.70710678f - CastleU, -(x + z) * 0.70710678f);
        /// <summary>Height of the floor at this distance to the south.</summary>
        static float CLevel(float s) => s < 84f ? 0f : s < 96f ? -(s - 84f) * 0.5f : s < 126f ? -6f : s < 138f ? -6f - (s - 126f) * 0.5f : -12f;
        static float CHalf(float s) => s < 58f ? 13f : s < 84f ? 25f : s < 128f ? 28f : s < 146f ? 24f : Mathf.Sqrt(Mathf.Max(0f, 24f * 24f - (s - 146f) * (s - 146f)));
        static bool InCastle(float x, float z, float grow) { if (InStation(x, z, grow)) return true; var (u, s) = CP(x, z); return s > 34f - grow && s < 170f + grow && Mathf.Abs(u) < CHalf(s) + grow && (s < 146f || u * u + (s - 146f) * (s - 146f) < (24f + grow) * (24f + grow)); }
        /// <summary>The rock the castle stands on: flat under the floors, then broken cliffs.</summary>
        static float Spur(float x, float z, float h)
        {
            var (u, s) = CP(x, z); if (s < 40f || s > 260f || Mathf.Abs(u) > 90f) return h; float side = Mathf.Max(0f, Mathf.Abs(u) - CHalf(Mathf.Min(s, 145f))), south = Mathf.Max(0f, s - 146f), d = s > 146f ? Mathf.Max(0f, Mathf.Sqrt(u * u + south * south) - 24f) : side; float low = Mathf.Min(CLevel(s + 9f), 0f) - 0.8f;
            float rock = (Ridge(x, z, 0.06f) - 0.45f) * Mathf.Min(d, 14f) * 1.2f; float spur = d <= 0f ? low : low - Smooth(0f, 5f, d) * 7f - Smooth(3f, 30f, d) * 34f - Mathf.Max(0f, d - 26f) * 1.1f + rock; return Mathf.Max(h, spur);
        }

        /// <summary>One piece of the castle; yaw 180 = its front looks at the camera.</summary>
        static GameObject Ca(string id, float u, float s, float yaw = 180f, float y = float.NaN, float size = 1f, bool shade = true) => Fo(id, CastleU + u, -s, yaw, float.IsNaN(y) ? CLevel(s) : y, size, shade);
        static BoxCollider CBox(string n, float u, float s, float y, float w, float h, float d, float yaw = 0, float pitch = 0) => FBox("Castle " + n, CastleU + u, -s, y, w, h, d, yaw, pitch);
        static Light CLight(string n, float u, float s, float y, Color c, float power, float range, bool shadow = false, float fire = 0f) => FLight(n, CastleU + u, -s, y, c, power, range, shadow, fire);
        /// <summary>Everything placed inside becomes one building that steps aside when it hides the hero.</summary>
        static Veil Veiled(string name, float foot, float u, float s, float y, System.Action make)
        {
            var before = new HashSet<Transform>(_lv.transform.Cast<Transform>()); make(); var root = new GameObject("Castle " + name); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(CW(u, s, y), Turn45); foreach (var t in _lv.transform.Cast<Transform>().Where(t => !before.Contains(t) && t != root.transform).ToList()) t.SetParent(root.transform, true);
            var v = root.AddComponent<Veil>(); v.Foot = foot; v.Parts = root.GetComponentsInChildren<Renderer>(); var b = new Bounds(); bool first = true; foreach (var r in v.Parts) { var m = r.GetComponent<MeshFilter>().sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = root.transform.InverseTransformPoint(r.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1)))); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); } } b.min = new Vector3(b.min.x, foot, b.min.z); v.Box = b; return v;
        }
        static void CLamp(float u, float s, bool lit = true) { float y = CLevel(s); Ca("cs_lamp", u, s, 180, y); CBox("lamp", u, s, y + 1.5f, 0.6f, 3f, 0.6f); if (lit) CLight("Fairy light", u, s, y + 3.9f, new Color(0.5f, 0.78f, 1f), 7f, 10f); }
        static void CTree(float u, float s, float h) { var at = CW(u, s, CLevel(s)); var g = Plant("Pine_" + _rng.Next(1, 6), at.x, at.z, h, Leaf("Pine needles", "Leaf_Pine_C.png", new Color(0.36f, 0.46f, 0.3f)), Bark("NormalTree", new Color(0.8f, 0.72f, 0.62f)), 0.3f); if (g != null) g.transform.position = at; }
        static Npc CWho(string id, string name, string look, float u, float s, float yaw, string idle, string role = "folk") { var p = CW(u, s, CLevel(s)); var n = Who(id, name, look, p.x, p.z, yaw + 45f, idle, role: role); n.transform.position = p; return n; }
        static void CPageAt(string key, string title, Vector3 at, string text) { var g = new GameObject("Page " + key); g.transform.SetParent(_lv.transform); g.transform.position = at; var r = g.AddComponent<Remnant>(); r.Key = key; r.Title = title; r.Text = text; r.Quiet = true; }
        static void CPage(string key, string title, float u, float s, float up, string text) { var g = new GameObject("Page " + key); g.transform.SetParent(_lv.transform); g.transform.position = CW(u, s, CLevel(s) + up); var r = g.AddComponent<Remnant>(); r.Key = "castle_" + key; r.Title = title; r.Text = text; r.Quiet = true; }

        static void Castle()
        {
            _castling = true; const float Court = -6f, Garden = -12f; var warm = new Color(1f, 0.68f, 0.36f); var blue = new Color(0.45f, 0.7f, 1f);
            // ------------------------------------------------ floors: what feet touch, then the slabs
            CBox("ward floor", 0, 46, -0.5f, 27, 1, 25); CBox("ward floor", 0, 71, -0.5f, 51, 1, 26); CBox("court floor", 0, 105, Court - 0.5f, 57, 1, 42); CBox("garden floor", 0, 140, Garden - 0.5f, 49, 1, 28); for (int i = 0; i < 6; i++) CBox("bastion", 0, 146, Garden - 0.5f, 47.6f, 1, 12.6f, i * 30f);
            var deck = new Mesher(); void Deck(float u0, float u1, float s0, float s1, float y) => deck.Block(new Vector3((u0 + u1) / 2, y - 0.62f, -(s0 + s1) / 2), new Vector3(u1 - u0, 1f, s1 - s0), 0.05f); Deck(-13.5f, 13.5f, 34, 58, 0); Deck(-25.5f, 25.5f, 57, 84.4f, 0); Deck(-28.5f, 28.5f, 84, 126.4f, Court); Deck(-24.5f, 24.5f, 126, 146, Garden); deck.Prism(new Vector3(0, Garden - 1.12f, -146), 24.4f, 24.4f, 1f, 48); var dr = deck.Save(_lv, "Castle ground", Kind("Slab")); dr.transform.SetPositionAndRotation(W3(CastleU, 0), Turn45);
            for (float s = 38; s < 170; s += 8) for (float u = -24; u <= 24; u += 8) { if (Mathf.Abs(u) + 3f > CHalf(s) || s > 146 && u * u + (s - 146) * (s - 146) > 420) continue; if (s > 82 && s < 100 && Mathf.Abs(u) > 8) continue; float at = s < 82 ? s : s < 130 ? s + 6f : s + 8f; if (at > 126 && at < 142 && Mathf.Abs(u) < 7) continue; if (at > 142 && Mathf.Sqrt((Mathf.Abs(u) + 4) * (Mathf.Abs(u) + 4) + Mathf.Max(0, at + 4 - 146) * Mathf.Max(0, at + 4 - 146)) > 25.4f) continue; var g = Ca("cs_floor", u, at, _rng.Next(4) * 90, CLevel(at) + 0.02f, 1, false); if (g != null) g.name = "Castle slabs"; }

            // ------------------------------------------------ the gate and its lane
            Veiled("gate", 1.5f, 0, 46, 0, () => { Ca("cs_gate", 0, 46, 180, 0); foreach (var q in new[] { -1, 1 }) { Ca("cs_tower", q * 9.4f, 46.6f, 180, 0, 0.8f); Ca("cs_banner", q * 4.4f, 49.75f, 180, 3.6f, 0.8f); } }); foreach (var q in new[] { -1, 1 }) { CBox("gate side", q * 8.4f, 46, 3, 10.2f, 7, 5.6f); CBox("lane side", q * 13.2f, 53, 2, 1, 5, 12); CLight("Gate fire", q * 4.6f, 50.4f, 3.2f, warm, 9f, 9f, q > 0); }
            foreach (var q in new[] { -1, 1 }) { Ca("cs_lamp", q * 5.4f, 38); CBox("lamp", q * 5.4f, 38, 1.5f, 0.6f, 3f, 0.6f); Ca("cs_roses", q * 9f, 40.4f, 180, 0); CBox("roses", q * 9f, 40.4f, 0.4f, 4.2f, 1f, 2.2f); }
            CLight("Fairy light", -5.4f, 38, 3.9f, blue, 6f, 9f); CLight("Fairy light", 5.4f, 38, 3.9f, blue, 6f, 9f);
            foreach (var q in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { var g = Ca("cs_rail", q * 12.7f, 51.6f + i * 4f, 90, 0); }

            // ------------------------------------------------ outer ward: covered walk, chapel, a well-worn fountain
            Veiled("walk", 1.5f, -19, 57, 0, () => { for (int i = 0; i < 3; i++) Ca("cs_arcade", -22f + i * 4f, 59.2f, 180, 0); Ca("cs_tower", -26.6f, 60.5f, 180, -1f, 0.92f); }); CBox("walk back", -18, 57.4f, 2.5f, 13, 6, 1); CBox("tower", -26.6f, 60.5f, 3, 7.4f, 8, 7.4f); CLight("Walk lamp", -18, 58.2f, 3.4f, warm, 10f, 10f);
            Veiled("chapel", 1.5f, 19, 56, 0, () => Ca("cs_chapel", 19f, 60.2f, 180, 0)); CBox("chapel", 19, 55, 4, 14.4f, 9, 11.6f); CLight("Chapel door", 19, 62.6f, 2f, new Color(1f, 0.72f, 0.4f), 16f, 12f, true); CLight("Rose light", 19, 63f, 9f, new Color(0.7f, 0.6f, 1f), 9f, 11f); foreach (var q in new[] { -1, 1 }) Ca("cs_banner", 19 + q * 2.9f, 59.9f, 180, 4.6f, 0.62f);
            Ca("cs_star", 0, 68, 180, 0.03f, 1.25f, false); Fountain(0, 68, 0);
            foreach (var q in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) Ca("cs_wall", q * 25.6f, 64.5f + i * 8f, -q * 90, -0.6f); CBox("ward side", q * 25, 72, 3, 1.4f, 7, 26); for (int i = 0; i < 2; i++) { Ca("cs_roses", q * 11.5f, 66.5f + i * 5.5f, 90, 0); CBox("roses", q * 11.5f, 66.5f + i * 5.5f, 0.4f, 2.2f, 1f, 4.2f); } CLamp(q * 9f, 76.5f); CLamp(q * 21f, 66.5f, false); CTree(q * 22.4f, 72.5f, 7.5f); CTree(q * 22.6f, 79.5f, 6.4f); }
            for (int i = -2; i <= 2; i++) Ca("cs_rail", i * 4.2f, 83.3f, 180, 0, 1.05f); CBox("balcony", 0, 83.4f, 1, 22.6f, 2.4f, 0.8f); Thing("village_telescope", CW(5, 81.6f, 0).x, CW(5, 81.6f, 0).z, 0.1f);

            // ------------------------------------------------ two stairs down on both sides of the keep
            foreach (var q in new[] { -1, 1 }) { Ca("cs_stair", q * 19.6f, 84, 180, 0); CBox("stair", q * 19.6f, 90, -3.14f, 12.2f, 0.3f, Mathf.Sqrt(180f) + 0.4f, 0, -Mathf.Atan2(6f, 12f) * Mathf.Rad2Deg); foreach (var e in new[] { -1, 1 }) CBox("stair side", q * 19.6f + e * 6.7f, 90.4f, -1.4f, 1.2f, 8, 14.6f); for (int i = 0; i < 2; i++) Ca("cs_wall", q * 28.4f, 88f + i * 8f, -q * 90, -6.6f); }
            Veiled("keep", 1.5f, 0, 92, Court, () =>
            {
                Ca("cs_keep", 0, 101, 180, Court); Ca("cs_nave", 0, 100, 180, Court); Ca("cs_tower", 0, 87.6f, 180, Court + 6f, 1.18f); foreach (var q in new[] { -1, 1 }) { Ca("cs_spire", q * 10.2f, 88.4f, 180, Court); Ca("cs_banner", q * 7.2f, 102.4f, 180, Court + 2.6f, 1.15f); }
                CLight("Rose window", 0, 104.5f, Court + 15f, new Color(0.62f, 0.66f, 1f), 26f, 18f); CLight("Portal gold", 0, 104f, Court + 3.4f, warm, 22f, 13f, true); foreach (var q in new[] { -1, 1 }) CLight("Lantern of the spire", q * 10.2f, 88.4f, Court + 23f, new Color(1f, 0.74f, 0.4f), 22f, 13f);
            });
            for (int i = -1; i <= 1; i++) for (int j = 0; j < 2; j++) Ca("cs_floor", i * 8, 88.4f + j * 8, 0, Court + 0.02f, 1, false); CBox("keep", 0, 93, Court + 3, 25.4f, 8, 18.4f); CBox("keep steps", 0, 103.2f, Court + 0.08f, 10f, 0.3f, 2.6f);
            CPage("door", "The Sealed Door", 0, 104.4f, 0.6f, "The two leaves of the gate are shut, and somebody poured a hundred candles over the lock.\n\nIn the wax there is the mark of a hand, pressed from the INSIDE.\n\nThe guard says the king went in to count the flames, and that the count is not finished yet.");

            // ------------------------------------------------ the royal court
            Ca("cs_star", 0, 114, 180, Court + 0.03f, 1.7f, false); foreach (var q in new[] { -1, 1 }) { Fountain(q * 17.5f, 112.5f, Court); CTree(q * 25.6f, 104f, 8.5f); CTree(q * 25.8f, 121f, 8f); for (int i = 0; i < 3; i++) Ca("cs_wall", q * 28.4f, 104.4f + i * 8f, -q * 90, -6.6f); CBox("court side", q * 28f, 105, Court + 3, 1.6f, 8, 44); Ca("cs_tower", q * 30.6f, 126.5f, 180, Court - 1.5f, 0.86f); CBox("tower", q * 30f, 126, Court + 3, 7f, 8, 7f); foreach (var s in new[] { 107f, 121.6f }) CLamp(q * 9.6f, s); for (int i = 0; i < 2; i++) { Ca("cs_roses", q * (12.4f + i * 9.6f), 121.4f, 180, Court); CBox("roses", q * (12.4f + i * 9.6f), 121.4f, Court + 0.4f, 4.2f, 1f, 2.2f); } }
            foreach (var q in new[] { -1, 1 }) { for (int i = 0; i < 5; i++) if (8.9f + i * 4.1f < 27f) Ca("cs_rail", q * (9.9f + i * 4.1f), 125.6f, 180, Court); CBox("court edge", q * 17.6f, 125.7f, Court + 1, 19.8f, 2.4f, 0.8f); }

            // ------------------------------------------------ the great stair, the two guardians, water from the lions
            Ca("cs_stair", 0, 126, 180, Court); CBox("stair", 0, 132, Court - 3.14f, 12.2f, 0.3f, Mathf.Sqrt(180f) + 0.4f, 0, -Mathf.Atan2(6f, 12f) * Mathf.Rad2Deg); foreach (var e in new[] { -1, 1 }) CBox("stair side", e * 6.7f, 132.4f, Court - 1.4f, 1.2f, 8, 14.6f);
            foreach (var q in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) { Ca("cs_low", q * (11.6f + i * 8f), 126.4f, 180, Court); if (i < 2) { float u = q * (11.6f + i * 8f); LionFall(u, 128f, Court - 2.9f, Garden + 1f); } } CBox("terrace", q * 17.6f, 127.2f, Court - 3f, 21f, 7f, 3.4f); Veiled("guardian", 2.4f, q * 14.6f, 134, Garden, () => Ca("cs_guardian", q * 14.6f, 134.5f, 180 - q * 8f, Garden, 1.12f)); CBox("guardian", q * 14.6f, 134.5f, Garden + 3f, 6.2f, 6.5f, 5.8f); CLight("Crown of candles", q * 14.6f, 135.6f, Garden + 15.4f, warm, 16f, 10f); CLight("Guardian glow", q * 14.6f, 139.4f, Garden + 2.4f, blue, 10f, 11f);
                for (int i = 0; i < 2; i++) { var g = Ca("cs_rail", q * 24f, 132f + i * 4f + 6f, 90, Garden); } CBox("garden side", q * 24.2f, 136, Garden + 1.5f, 0.8f, 4f, 22f); CTree(q * 21.8f, 131.8f, 7f);
            }
            // ------------------------------------------------ the garden on the bastion
            Ca("cs_star", 0, 148, 180, Garden + 0.03f, 1.45f, false); for (int i = 0; i < 17; i++) { float a = Mathf.Lerp(0f, 180f, (i + 0.5f) / 17f) * Mathf.Deg2Rad, u = Mathf.Cos(a) * 23.4f, s = 146f + Mathf.Sin(a) * 23.4f; float yaw = 90f - a * Mathf.Rad2Deg; Ca("cs_rail", u, s, 180f - yaw, Garden, 1.06f); CBox("bastion edge", u, s, Garden + 1.5f, 4.6f, 4f, 0.8f, -yaw + 0f); }
            for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(4f, 176f, i / 8f) * Mathf.Deg2Rad, r = 23.6f; Ca("cs_deep", Mathf.Cos(a) * r, 146f + Mathf.Sin(a) * r, 180f - (90f - a * Mathf.Rad2Deg), Garden - 0.1f, 1.02f); }
            foreach (var q in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { float a = (28f + i * 26f) * Mathf.Deg2Rad, u = q * Mathf.Cos(a) * 16f, s = 146f + Mathf.Sin(a) * 16f, yaw = q * (90f - (28f + i * 26f)); Ca("cs_roses", u, s, 180f - yaw, Garden); CBox("roses", u, s, Garden + 0.4f, 4.2f, 1f, 2.2f, -yaw); } CLamp(q * 9f, 141f); CLamp(q * 17.5f, 146f); CLamp(q * 6.5f, 164f); }
            for (int i = 0; i < 9; i++) { float a = i * 40f * Mathf.Deg2Rad; Ca("vines", Mathf.Cos(a) * 0f + (i - 4) * 5.2f, 126.9f, 180, Court - 4.4f, R(0.9f, 1.4f)); }

            // ------------------------------------------------ the cliffs under it, with pines that hold on
            string Cl(int i) => new[] { "cliff_a", "cliff_c", "cliff_b" }[Mathf.Abs(i) % 3]; for (int i = 0; i < 15; i++) { float a = Mathf.Lerp(-22f, 202f, i / 14f) * Mathf.Deg2Rad, r = 29f + R(-1.5f, 2f); Ca(Cl(i), Mathf.Cos(a) * r, 146f + Mathf.Sin(a) * r, 180f - (90f - a * Mathf.Rad2Deg) + R(-10, 10), Garden - 19.5f - (i > 3 && i < 11 ? 6f : 0f) + R(-1.5f, 1f), R(1.2f, 1.5f), false); }
            foreach (var q in new[] { -1, 1 }) for (int i = 0; i < 8; i++) Ca(Cl(i + (q > 0 ? 1 : 0)), q * (31.5f + R(0f, 2f) - (i > 6 ? 3f : 0f)), 62f + i * 10f, -q * 90 + 180 + R(-12, 12), CLevel(62f + i * 10f) - 16.5f + R(-1.5f, 1f), R(1.15f, 1.45f), false);
            for (int i = 0; i < 46; i++) { float a = R(-30f, 210f) * Mathf.Deg2Rad, r = R(32f, 52f), u = Mathf.Cos(a) * r, s = i % 2 == 0 ? 146f + Mathf.Sin(a) * r : R(64f, 140f); if (i % 2 == 1) u = (R(0, 1) < 0.5f ? -1 : 1) * R(36f, 50f); var p = CW(u, s, 0); var g = Plant("Pine_" + _rng.Next(1, 6), p.x, p.z, R(7f, 13f), Leaf("Pine needles", "Leaf_Pine_C.png", new Color(0.36f, 0.46f, 0.3f)), Bark("NormalTree", new Color(0.8f, 0.72f, 0.62f)), 0, false, 0.8f); }

            // ------------------------------------------------ who lives here now: the old guard and the bakers
            CWho("osric", "Osric of the Old Guard", "Warden|8A8FA0|1.05|2", -3.6f, 41.6f, 0, "Shield up, knees soft. You would be surprised how many forget the knees.", "guard"); CWho("yrsa", "Yrsa the Recruit", "Warden|A06A50|0.97|0", 3.6f, 41.6f, 0, "Osric says I may go down there when I can beat him. So, soon.", "guard"); CWho("harek", "Harek the Armourer", "Warden|6A5A4A|1.08|2", -20f, 63.4f, 170, "Every dent in these has a name. Some of the names are dead.", "guard"); CWho("siv", "Siv the Watcher", "archer|4A7A9A|1.0|0", 2.6f, 81.4f, 180, "I count the lights in the valley. One fewer than last week.", "guard");
            CWho("milo", "Milo the Baker", "villager_m|E0C090|1.06|0", -15.4f, 62.6f, 150, "They tore my oven down and gave me a castle. I still get up before dawn."); CWho("tilda", "Tilda the Miller", "villager_f|C0A070|1.0|2", -16.8f, 72.6f, 60, "Forty sacks, up ninety steps. The rats laughed at me."); CWho("elsbet", "Elsbet the Pastry Cook", "villager_f|E8A0A0|1.02|0", 13.6f, 77.4f, 250, "Milo bakes for the stomach. I bake for the heart."); CWho("oskar", "Oskar the Night Baker", "villager_m|8090A0|1.0|2", 10.6f, 151f, 300, "I work while you sleep. From here I hear the statues breathe.");
            foreach (var (id, u, s, h) in new[] { ("Barrel", -22.6f, 62.4f, 1f), ("Barrel", -21.6f, 62f, 1f), ("WeaponStand", -23.4f, 65f, 1.5f), ("Dummy", -20f, 77.6f, 1.8f), ("Dummy", -17.6f, 78.4f, 1.8f), ("FarmCrate_Apple", -13.6f, 62f, 0.5f), ("Bag", -14.6f, 61.4f, 0.6f), ("Bench", -6.6f, 74.6f, 0.75f), ("Bench", 6.6f, 74.6f, 0.75f), ("Bench", -12f, 143f, 0.75f), ("Bench", 12f, 143f, 0.75f), ("BookStand", 13.4f, 62.4f, 1.2f), ("CandleStick_Stand", 24f, 62.6f, 1.4f) }) { var p = CW(u, s, CLevel(s)); var g = Prp(id, p.x, p.z, R(0, 360), h); if (g != null) g.transform.position += Vector3.up * p.y; }
            CPage("ward", "Names on the Fountain", 0, 73.6f, 0.5f, "Round the rim of the lowest bowl somebody cut nine names. Eight have a small flame beside them.\n\nThe ninth has a flame too, but it was scratched out and cut again, many times, by many hands."); CPage("garden", "What the Guardians Hold", 0, 141.6f, 0.4f, "Two of the old guard asked not to be buried. They asked to stand.\n\nEach night at the ninth bell the candles on their crowns burn a finger lower, and in the morning they are whole again.");
            foreach (var (u, s, yaw, rich) in new[] { (22.6f, 116f, -60f, true), (-20.5f, 142.6f, 60f, true) }) { Chest(CW(u, s, CLevel(s)), yaw + 45f, rich); _lv.transform.GetChild(_lv.transform.childCount - 1).GetComponent<LootChest>().Key = $"castle_{u:0}_{s:0}"; }
            foreach (var (k, u, s, y) in new[] { (Air.What.Petals, 0f, 114f, -1f), (Air.What.Motes, 0f, 148f, -9.5f), (Air.What.Butterflies, 0f, 148f, -11f), (Air.What.Birds, 0f, 96f, 26f) }) { var g = new GameObject(k.ToString()); g.transform.SetParent(_lv.transform); g.transform.position = CW(u, s, y); g.AddComponent<Air>().Kind = k; }
            _castling = false;
        }

        static void Fountain(float u, float s, float y)
        {
            Ca("cs_fountain", u, s, 180, y); var c = new GameObject("Fountain"); c.transform.SetParent(_lv.transform); c.transform.position = CW(u, s, y); var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 4.7f; cc.height = 14f; var w = AssetDatabase.LoadAssetAtPath<Material>($"{VArt}/Brook.mat"); var m = new Mesher();
            foreach (var (r, h) in new[] { (4f, 0.86f), (2.05f, 2.94f), (1.02f, 4.38f) }) for (int i = 0; i < 28; i++) { Vector3 C(int k) => new Vector3(Mathf.Cos(k * Mathf.PI / 14) * r, h, Mathf.Sin(k * Mathf.PI / 14) * r); m.Tri(new Vector3(0, h, 0), C(i), C(i + 1), Vector3.up); } var q = m.Save(_lv, $"Fountain water {u:0} {s:0}", w, false); q.transform.position = CW(u, s, y);
            // eight thin curtains from bowl to bowl
            var f = AssetDatabase.LoadAssetAtPath<Material>($"{VArt}/Fall.mat"); var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); foreach (var (r0, h0, r1, h1, n, wide) in new[] { (2.2f, 2.98f, 2.75f, 0.9f, 8, 0.24f), (1.12f, 4.42f, 1.5f, 3f, 6, 0.16f) }) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n + 0.2f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var e = new Vector3(-d.z, 0, d.x) * wide; for (int k = 0; k <= 5; k++) { float p = k / 5f; var o = d * Mathf.Lerp(r0, r1, Mathf.Sqrt(p)) + Vector3.up * Mathf.Lerp(h0, h1, p * p); v.Add(o - e); v.Add(o + e); uv.Add(new Vector2(0.3f, p * 0.35f)); uv.Add(new Vector2(0.6f, p * 0.35f)); if (k > 0) { int b = v.Count - 4; t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2, b, b + 2, b + 1, b + 1, b + 2, b + 3 }); } } }
            var me = new Mesh { name = "Fountain falls" }; me.SetVertices(v); me.SetUVs(0, uv); me.SetTriangles(t, 0); me.RecalculateNormals(); me.RecalculateBounds(); me = Overwrite(me, $"{VArt}/Fountain falls.asset"); var fg = new GameObject("Fountain falls"); fg.transform.SetParent(_lv.transform); fg.transform.position = CW(u, s, y); fg.AddComponent<MeshFilter>().sharedMesh = me; var fr = fg.AddComponent<MeshRenderer>(); fr.sharedMaterial = f; fr.shadowCastingMode = ShadowCastingMode.Off;
            Mist(CW(u, s, y + 1.2f), 0.7f); CLight("Fountain light", u, s + 1.5f, y + 2.1f, new Color(0.35f, 0.85f, 1f), 7f, 8f); CLight("Fountain flame", u, s, y + 6.2f, new Color(1f, 0.7f, 0.35f), 9f, 9f);
        }
        static void LionFall(float u, float s, float top, float low) { var f = AssetDatabase.LoadAssetAtPath<Material>($"{VArt}/Fall.mat"); var a = CW(u, s - 0.55f, 0); var b = CW(u, s, 0); var back = (V2(a.x, a.z) - V2(b.x, b.z)).normalized; Ribbon($"Lion water {u:0}", f, new[] { (V2(a.x, a.z), top, 0.16f), (V2(b.x, b.z) - back * -0.1f, top - 0.2f, 0.17f), (V2(b.x, b.z) - back * 0.25f, Mathf.Lerp(top, low, 0.5f), 0.2f), (V2(b.x, b.z) - back * 0.35f, low, 0.26f) }, back); Mist(new Vector3(b.x, low, b.z), 0.35f); }
    }
}
