using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The clothes of one person, put on by period of the year, trade, family and weather (docs/CITIZENS.md has the table). Folk.Wear adds it. People change while they sleep, when the period changes;
    /// hood and cloak go on when it rains and off again under a roof. The loose clothes are parts of the villager models (tools/remodel/models/_folk.py), shown or hidden here.
    /// </summary>
    public sealed class Wardrobe : MonoBehaviour
    {
        public string Trade = "", Hair = ""; public bool Woman, Child, Bed; public int Hash; public Color Family, Wool; public readonly HashSet<string> On = new HashSet<string>();
        /// <summary>Tests: everybody is dressed for this weather. -1 = the real one.</summary>
        public static int Weather = -1; readonly List<Renderer> _extra = new List<Renderer>(), _hair = new List<Renderer>(); readonly Dictionary<string, Renderer> _lent = new Dictionary<string, Renderer>(); bool _own; int _turn = -1; bool _wet, _in, _bed; float _next; static MaterialPropertyBlock _b;

        public void Begin()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Folk Extra ")) _extra.Add(r); else if (r.name.StartsWith("Folk Hair_") && r.name != "Folk Hair_Beard") _hair.Add(r);
            _own = _extra.Count > 0; _next = Time.time + Random.value; Look(); Dress();
        }
        static bool Raining => Weather >= 0 ? Weather == 1 : Year.Here && Ambience.Current != null && Ambience.Current.Raindrops > 0.3f;
        void Look() { _turn = Year.Turned; _wet = Raining; _bed = Bed; _in = false; var p = transform.position; foreach (var h in House.All) if (h.Holds(p, -0.1f)) { _in = true; break; } }
        void Update() { if (Time.time < _next) return; _next = Time.time + 0.7f; int t = _turn; bool w = _wet, i = _in, b = _bed; Look(); if (t != _turn || w != _wet || i != _in || b != _bed) Dress(); }

        /// <summary>What to put on. The rule of the ten periods, then the trade, then the weather, then the roof.</summary>
        public static HashSet<string> Pick(int period, string trade, bool woman, int hash, bool rain, bool inside, bool bed)
        {
            var s = new HashSet<string>(); if (bed) return s; bool odd = hash % 2 == 1; void A(params string[] n) { foreach (var x in n) s.Add(x); }
            switch (period)
            {
                case 0: if (woman) A("Shawl", "Skirt"); else A("Scarf", odd ? "Coat" : "Cloak"); break;
                case 1: A("Hood"); if (woman) A("Skirt"); else if (odd) A("Satchel"); break;
                case 2: if (woman) { A("Skirt"); if (odd) A("Headscarf"); } else A(hash % 3 == 0 ? "Satchel" : "Hat"); break;
                case 3: if (woman) { A("Skirt"); if (odd) A("Hat"); } else if (odd) A("Hat"); break;
                case 4: A("Hat"); if (woman) A("Skirt"); break;
                case 5: A("Apron", woman && odd ? "Headscarf" : "Hat"); break;
                case 6: if (woman) A("Skirt", "Shawl"); else if (odd) A("Scarf"); break;
                case 7: A("Cloak"); if (woman) A("Skirt", "Headscarf"); else A("Hat"); break;
                case 8: A("Coat", "Mittens"); if (woman) A("Headscarf"); else A("Scarf"); break;
                default: A("Coat", "Mittens", "Hood"); if (odd || woman) A("Fur"); break;
            }
            if (period != 6)
            {   // who works with fire, dye, hides or food wears an apron; at the forge there is no coat to burn
                if (trade == "smith") { s.ExceptWith(new[] { "Coat", "Mittens", "Fur", "Cloak", "Skirt", "Hat", "Satchel" }); A("Apron"); }
                else if (trade is "kitchen" or "dyer" or "tanner" or "cellar" && !s.Contains("Coat")) { s.Remove("Skirt"); s.Remove("Satchel"); A("Apron"); }
            }
            if (trade == "guard") { s.Remove("Apron"); s.Remove("Hat"); } if (trade == "traveller" && !s.Contains("Coat") && period != 4) A("Cloak");
            if (rain && !inside) { A("Hood"); if (!s.Contains("Coat")) A("Cloak"); } if (inside) s.ExceptWith(new[] { "Hood", "Mittens", "Cloak", "Fur", "Hat" });
            if (s.Contains("Hood")) s.ExceptWith(new[] { "Hat", "Headscarf", "Scarf", "Shawl" }); if (s.Contains("Cloak")) s.Remove("Satchel"); return s;
        }

        public void Dress()
        {
            int p = Year.Here ? Year.Day : 7; On.Clear(); On.UnionWith(Pick(p, Trade, Woman, Hash, _wet, _in && p != 9 || _in && _bed, _bed)); _b ??= new MaterialPropertyBlock(); float glad = p == 6 ? 1.35f : 1f;
            if (!_own) { foreach (var n in new[] { "Cloak", "Fur" }) { bool want = On.Contains(n); if (want && !_lent.ContainsKey(n)) _lent[n] = Lend(n); if (_lent.TryGetValue(n, out var r) && r != null) { r.gameObject.SetActive(want); Paint(r, n, glad); } } return; }
            foreach (var r in _extra) { string n = r.name.Substring(11); bool on = On.Contains(n); if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); if (on) Paint(r, n, glad); }
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.StartsWith("Wool ")) r.enabled = !On.Contains("Skirt");   // the skirt covers the trousers: a bent knee would come through it
            string hair = On.Contains("Hood") || Woman && (On.Contains("Hat") || On.Contains("Headscarf")) ? "" : On.Contains("Hat") ? "Folk Hair_Buzzed" : Hair; foreach (var r in _hair) r.gameObject.SetActive(r.name == hair);
        }
        void Paint(Renderer r, string n, float glad)
        {
            if (n is not ("Cloak" or "Hood" or "Coat" or "Skirt")) return; var c = n == "Coat" ? Color.Lerp(Family, Wool, 0.45f) * 1.25f : n == "Skirt" ? Color.Lerp(Family, Wool, 0.35f) * 1.45f : Family * 1.2f; _b.Clear(); _b.SetColor("_BaseColor", new Color(c.r * glad, c.g * glad, c.b * glad, 1f)); r.SetPropertyBlock(_b);
        }

        /// <summary>Hunters and guards have another body with the same bones: they borrow the cloak and the fur of the villager model.</summary>
        Renderer Lend(string n)
        {
            var pf = Resources.Load<GameObject>("Characters/villager_" + (Woman ? "f" : "m")); if (pf == null) return null; SkinnedMeshRenderer from = null; foreach (var s in pf.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.name == "Folk Extra " + n) from = s; if (from == null) return null;
            var mine = new Dictionary<string, Transform>(); foreach (var t in GetComponentsInChildren<Transform>(true)) if (!mine.ContainsKey(t.name)) mine[t.name] = t; var bones = new Transform[from.bones.Length]; for (int i = 0; i < bones.Length; i++) if (from.bones[i] == null || !mine.TryGetValue(from.bones[i].name, out bones[i])) return null;
            var g = new GameObject("Folk Lent " + n); g.transform.SetParent(transform, false); g.layer = gameObject.layer; var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = from.sharedMesh; r.sharedMaterials = from.sharedMaterials; r.bones = bones; r.rootBone = from.rootBone != null && mine.TryGetValue(from.rootBone.name, out var root) ? root : bones[0]; r.localBounds = from.localBounds; r.updateWhenOffscreen = false; return r;
        }
    }
}
