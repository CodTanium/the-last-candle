using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// How the hero looks: ten outfits for a man or a woman, five kinds of hair, five hair colours and a name. Chosen on the page "New game" (CreateHero), kept in the save (line "look|...").
    /// An outfit is one of the game's bodies with parts of other bodies on it (all share the same bones) and cloth dyed once (Shaders/Dye.shader). The gear you wear changes numbers, sign and glow, not these clothes.
    /// </summary>
    public static class HeroLook
    {
        public sealed class Outfit { public string Name, Text, Man, Woman; public string[] Lend = new string[0], Show = new string[0], Hide = new string[0]; public bool Hood = true; public Color Cloth = Color.white, Metal = Color.white, Second = Color.white; }
        static Color C(float r, float g, float b, float k = 2.6f) => new Color(r, g, b, k);
        const string Plate = "Warden_Outfit,Warden_Gear,Warden_Cloak";
        public static readonly Outfit[] All =
        {
            new Outfit { Name = "Warden of the Candle", Text = "Green cloak with gold thread, one steel shoulder.", Man = "Warden", Woman = "villager_f", Lend = Plate.Split(',') },
            new Outfit { Name = "Crimson Oath", Text = "Red cloak, dark steel. People step aside.", Man = "Warden", Woman = "villager_f", Lend = Plate.Split(','), Cloth = C(1f, 0.13f, 0.1f, 2.4f), Metal = new Color(0.55f, 0.5f, 0.52f) },
            new Outfit { Name = "White Vow", Text = "White cloth, golden plates. Hard to keep clean.", Man = "Warden", Woman = "villager_f", Lend = Plate.Split(','), Cloth = C(1f, 0.95f, 0.84f, 7f), Metal = new Color(1f, 0.8f, 0.42f) },
            new Outfit { Name = "Nightwatch", Text = "Black and violet. For work without witnesses.", Man = "Warden", Woman = "villager_f", Lend = Plate.Split(','), Cloth = C(0.42f, 0.3f, 0.75f, 0.9f), Metal = new Color(0.32f, 0.32f, 0.4f) },
            new Outfit { Name = "Forest Ranger", Text = "Light leather, hood up, quick feet.", Man = "Warden_Classic", Woman = "archer" },
            new Outfit { Name = "Rust Outlaw", Text = "The same leather after a hard year. No hood.", Man = "Warden_Classic", Woman = "archer", Cloth = C(0.95f, 0.36f, 0.12f, 2.2f), Hide = new[] { "Hood", "Pauldron" }, Hood = false },
            new Outfit { Name = "Village Hero", Text = "Your best shirt. You did not plan to go far.", Man = "villager_m", Woman = "villager_f", Cloth = new Color(0.62f, 0.2f, 0.16f), Second = new Color(0.42f, 0.36f, 0.3f), Show = new[] { "Satchel" }, Hood = false },
            new Outfit { Name = "Northern Walker", Text = "Coat, fur and mittens. Winter may come.", Man = "villager_m", Woman = "villager_f", Cloth = new Color(0.4f, 0.42f, 0.46f), Second = new Color(0.34f, 0.44f, 0.62f), Show = new[] { "Coat", "Fur", "Mittens" }, Hood = false },
            new Outfit { Name = "Bell Smith", Text = "Leather apron, rolled sleeves, burnt eyebrows.", Man = "villager_m", Woman = "villager_f", Cloth = new Color(0.5f, 0.46f, 0.38f), Second = new Color(0.3f, 0.26f, 0.24f), Show = new[] { "Apron" }, Hood = false },
            new Outfit { Name = "Road Scholar", Text = "Blue hooded cloak, ink on the fingers.", Man = "villager_m", Woman = "villager_f", Cloth = new Color(0.55f, 0.5f, 0.42f), Second = new Color(0.12f, 0.19f, 0.4f), Show = new[] { "Cloak", "Hood" } },
        };
        public static readonly (string name, string part)[] Hairs = { ("Short", "Buzzed"), ("Parted", "SimpleParted"), ("Long", "Long"), ("Buns", "Buns"), ("Bald", "") };
        public static readonly (string name, Color c)[] Tones = { ("Black", new Color(0.035f, 0.03f, 0.03f)), ("Brown", new Color(0.16f, 0.085f, 0.045f)), ("Red", new Color(0.42f, 0.12f, 0.04f)), ("Blond", new Color(0.62f, 0.43f, 0.2f)), ("Grey", new Color(0.5f, 0.5f, 0.52f)) };
        public static readonly string[] Names = { "Warden", "Aldric", "Runa", "Isolde", "Bram", "Sefa", "Torvald", "Ysra", "Ciro", "Maren", "Oswin", "Nadia" };

        // ---- the choice
        public static int Wear, Hair, Tone; public static bool Woman; public static string Name = "Warden";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Reset() { Wear = Hair = 0; Tone = 1; Woman = false; Name = "Warden"; _dyed.Clear(); }
        public static string Key { get => $"{Wear},{(Woman ? 1 : 0)},{Hair},{Tone}"; set { var p = (value ?? "").Split(','); int I(int i, int n) => i < p.Length && int.TryParse(p[i], out var v) ? Mathf.Clamp(v, 0, n - 1) : 0; Wear = I(0, All.Length); Woman = I(1, 2) == 1; Hair = I(2, Hairs.Length); Tone = I(3, Tones.Length); } }
        /// <summary>A name may have letters, digits, spaces, - and ' and is at most 16 long (it goes into the save and to other players).</summary>
        public static string Clean(string n) { var s = new string((n ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'').Take(16).ToArray()).TrimStart(); return s; }
        public static string Line() => $"look|{Key}|{(Clean(Name).Trim() is { Length: > 0 } n ? n : "Warden")}";
        public static void Load(IEnumerable<string> lines) { var was = Key; Key = "0,0,0,1"; Name = "Warden"; foreach (var l in lines) if (l.StartsWith("look|")) { var p = l.Split('|'); if (p.Length > 1) Key = p[1]; if (p.Length > 2 && Clean(p[2]).Trim() is { Length: > 0 } n) Name = n; } var pc = PlayerController.Instance; if (pc != null) { pc.Actor.DisplayName = Name; if (Key != was) pc.Redress(); } }

        // ---- the body
        static readonly Dictionary<string, RenderTexture> _dyed = new Dictionary<string, RenderTexture>(); static RuntimeAnimatorController _moves; static Material _dye;
        /// <summary>A body in the clothes of this key ("outfit,woman,hair,tone").</summary>
        public static CharacterVisual Make(Transform body, string key)
        {
            var p = key.Split(','); int I(int i, int n) => i < p.Length && int.TryParse(p[i], out var x) ? Mathf.Clamp(x, 0, n - 1) : 0; var o = All[I(0, All.Length)]; bool woman = I(1, 2) == 1; int hair = I(2, Hairs.Length), tone = I(3, Tones.Length); string id = woman ? o.Woman : o.Man;
            var v = CharacterVisual.Attach(body, id, woman ? 0.97f : 1f, default, id == "Warden"); if (v == null) return null; var a = v.Animator; if (_moves == null) _moves = Resources.Load<GameObject>("Characters/Warden")?.GetComponentInChildren<Animator>()?.runtimeAnimatorController; if (a != null && _moves != null && a.runtimeAnimatorController != _moves) a.runtimeAnimatorController = _moves;
            var rs = v.GetComponentsInChildren<Renderer>(true); bool folk = id.StartsWith("villager"), lend = o.Lend.Length > 0 && id != "Warden";
            foreach (var r in rs) { string n = r.name; if (n.StartsWith("Folk Extra ")) r.gameObject.SetActive(!lend && o.Show.Contains(n.Substring(11))); else if (n.StartsWith("Folk Hair_")) r.gameObject.SetActive(false); else if (o.Hide.Any(h => n.Contains(h))) r.gameObject.SetActive(false); else if (lend && n is "Dye Cloth" or "Wool Cloth" or "Folk Leather" or "Folk Kit" && lend) r.gameObject.SetActive(false); }
            if (lend) foreach (var n in o.Lend) Lend(v, "Warden", n); bool hood = o.Hood; if (!hood && Hairs[hair].part != "") { var own = rs.FirstOrDefault(r => r.name == "Folk Hair_" + Hairs[hair].part); if (own == null) own = Lend(v, "villager_" + (woman ? "f" : "m"), "Folk Hair_" + Hairs[hair].part); if (own != null) own.gameObject.SetActive(true); }
            var b = new MaterialPropertyBlock(); foreach (var r in v.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name; r.renderingLayerMask |= 2u; void Tint(Color c) { r.GetPropertyBlock(b); c.a = 1f; b.SetColor("_BaseColor", c); r.SetPropertyBlock(b); b.Clear(); }
                if (n == "Folk Extra Apron" && woman) Tint(new Color(0.34f, 0.2f, 0.12f)); else if (n.Contains("Hood") && !folk && !n.Contains("Warden_")) { r.GetPropertyBlock(b); b.SetFloat("_Smoothness", 0.12f); b.SetFloat("_Metallic", 0f); r.SetPropertyBlock(b); b.Clear(); }
                if (n == "Folk Brows" || n.StartsWith("Folk Hair_")) Tint(Tones[tone].c); else if (n == "Dye Cloth") Tint(o.Cloth); else if (n == "Wool Cloth") { Tint(o.Second == Color.white ? new Color(0.5f, 0.46f, 0.4f) : Color.Lerp(o.Second, Color.gray, 0.4f)); r.enabled = !o.Show.Contains("Skirt"); } else if (n is "Folk Extra Coat" or "Folk Extra Cloak" or "Folk Extra Hood" or "Folk Extra Skirt") Tint(o.Second * 1.25f);
                else if (n == "Warden_Gear") { if (o.Metal != Color.white) Tint(o.Metal); } else if (o.Cloth != Color.white && !folk || lend) { if (o.Cloth == Color.white) continue; if (n is "Warden_Outfit" or "Warden_Cloak" || n.Contains("Ranger")) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] != null && !m[i].name.Contains("Regular") && m[i].mainTexture != null) { var q = new MaterialPropertyBlock(); r.GetPropertyBlock(q, i); q.SetTexture("_BaseMap", Dyed(m[i].mainTexture, o.Cloth)); r.SetPropertyBlock(q, i); } } }
            }
            return v;
        }
        static Texture Dyed(Texture t, Color c)
        {
            string k = t.name + c; if (_dyed.TryGetValue(k, out var d) && d != null && d.IsCreated()) return d; if (_dye == null) { var s = Resources.Load<Shader>("Shaders/Dye") ?? Shader.Find("Hidden/NewGame/Dye"); if (s == null) return t; _dye = new Material(s); }
            d = new RenderTexture(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "dyed " + t.name, useMipMap = true, autoGenerateMips = true, anisoLevel = 4, wrapMode = t.wrapMode }; _dye.SetColor("_Tint", c); _dye.SetFloat("_Mode", 0f); _dye.SetFloat("_Keep", 0f); Graphics.Blit(t, d, _dye); return _dyed[k] = d;
        }
        /// <summary>A part of another body with the same bones.</summary>
        static Renderer Lend(CharacterVisual v, string from, string part)
        {
            var pf = Resources.Load<GameObject>("Characters/" + from); var f = pf == null ? null : pf.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.name == part);
            if (f == null)
            {   // hair is a loose thing on the head bone
                var h = pf == null ? null : pf.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(s => s.name == part); var bone = h == null ? null : v.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == h.transform.parent.name); if (bone == null) return null;
                var c = Object.Instantiate(h.gameObject, bone, false); c.name = part; return c.GetComponent<Renderer>();
            }
            var mine = new Dictionary<string, Transform>(); foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (!mine.ContainsKey(t.name)) mine[t.name] = t;
            var bones = new Transform[f.bones.Length]; for (int i = 0; i < bones.Length; i++) { var q = f.bones[i]; while (q != null && !mine.ContainsKey(q.name)) q = q.parent; if (q == null) return null; bones[i] = mine[q.name]; }
            var g = new GameObject(part); g.transform.SetParent(v.Animator.transform, false); g.layer = v.gameObject.layer; var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = f.sharedMesh; r.sharedMaterials = f.sharedMaterials; r.bones = bones; r.rootBone = f.rootBone != null && mine.TryGetValue(f.rootBone.name, out var root) ? root : bones[0]; r.localBounds = f.localBounds; return r;
        }
    }
}
