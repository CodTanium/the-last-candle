using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The page "New game": class, man or woman, ten outfits, hair, a name, the starting set, and the hero himself turning in the middle. Title opens it. What is chosen lives in HeroLook and Title.Calling.</summary>
    public sealed class CreateHero : MonoBehaviour
    {
        /// <summary>Which class card is lit.</summary>
        public static int Class; public static CreateHero I { get; private set; } bool _hard; string _shown = ""; int _class = -1; float _t; System.Action<int> _go; System.Action _back; static GUIStyle _field; Vector2 _drag; bool _turning;
        public static CreateHero Show(bool hard, System.Action<int> go, System.Action back) { if (I != null) Destroy(I.gameObject); I = new GameObject("New hero").AddComponent<CreateHero>(); I._hard = hard; I._go = go; I._back = back; Class = Title.Calling; HeroPortrait.Turn = 18f; Pad.Page(); return I; }
        void OnDestroy() { if (I == this) I = null; }

        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null) return; string k = HeroLook.Key; if (k != _shown) { _shown = k; pc.Redress(); }
            if (_class != Class) { _class = Class; var c = Title.Callings[Class]; foreach (var s in pc.Bag.Worn.Keys.ToList()) pc.Bag.Worn[s] = null; pc.Bag.Starter(c.weapon, c.spell, c.name.ToLowerInvariant()); for (int i = 0; i < pc.Bag.Bag.Length; i++) pc.Bag.Bag[i] = null; }
            HeroPortrait.Tick(pc.transform);
        }
        void Update() { _t += Time.unscaledDeltaTime; if (Pad.Back) Leave(); }
        void Leave() { var b = _back; Destroy(gameObject); Pad.Page(); b?.Invoke(); }
        /// <summary>Starts the game with what is chosen.</summary>
        public void Begin() { if (HeroLook.Clean(HeroLook.Name).Trim() == "") HeroLook.Name = "Warden"; HeroLook.Name = HeroLook.Clean(HeroLook.Name).Trim(); var g = _go; Destroy(gameObject); g?.Invoke(Class); }

        internal static bool Card(Rect r, bool on) { bool over = r.Contains(Pad.Mouse); Kit.Fill(r, on ? new Color(0.26f, 0.15f, 0.06f, 0.96f) : over ? new Color(0.14f, 0.1f, 0.07f, 0.95f) : new Color(0.05f, 0.038f, 0.034f, 0.88f)); if (on) { Kit.Fill(new Rect(r.x, r.y, 3, r.height), Kit.Gold); } if (over && Pad.Active) Pad.Frame(r); bool hit = Pad.Hit(r); if (!hit && over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); hit = true; } if (hit) Sfx.Play("ui", Vector3.zero, 0.5f); return hit; }
        internal static void Say(Rect r, string t, GUIStyle s, Color c, int size, TextAnchor at = TextAnchor.UpperLeft) { var (f, a, k) = (s.fontSize, s.alignment, s.normal.textColor); s.fontSize = size; s.alignment = at; s.normal.textColor = c; UiText.Label(r, t, s); (s.fontSize, s.alignment, s.normal.textColor) = (f, a, k); }
        internal static void Pic(Rect r, ItemDef d) { UiArt.Draw(r, Kit.Well, Color.white); if (d == null) return; var e = BackpackUi.Rar[d.rarity]; UiArt.Draw(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Kit.Glow, new Color(e.r, e.g, e.b, 0.4f)); var t = BackpackUi.Icon(d.icon); if (t != null) UiArt.Draw(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), t, Color.white); }

        void OnGUI()
        {
            GUI.depth = -30; var keep = Kit.Begin(0.86f, new Rect(30, 20, 1540, 860)); Kit.Window(new Rect(30, 20, 1540, 860), _hard ? "Hard Run: who are you?" : "New game: who are you?"); var call = Title.Callings[Class]; string set = "start_" + call.name.ToLowerInvariant();
            // class
            float x = 58, y = 104; Say(new Rect(x, y, 300, 30), "Class", Kit.Head, Kit.Gold, 26); y += 36; for (int i = 0; i < Title.Callings.Length; i++) { var c = Title.Callings[i]; var r = new Rect(x, y, 440, 74); if (Card(r, i == Class)) Class = i; Pic(new Rect(r.x + 9, r.y + 8, 58, 58), ItemDb.Get(c.weapon)); Say(new Rect(r.x + 80, r.y + 6, 350, 28), c.name, Kit.Head, i == Class ? Color.white : Kit.Bone, 24); Say(new Rect(r.x + 80, r.y + 34, 352, 40), c.info, Kit.Dim, Kit.Soft, 13); y += 80; }
            // the set
            y += 6; Say(new Rect(x, y, 440, 30), "Starting set: " + (ItemDb.Sets.TryGetValue(set, out var sd) ? sd.name : ""), Kit.Head, Kit.Gold, 24); y += 36; string[] parts = { set + "_head", set + "_chest", set + "_hands", set + "_legs", call.weapon, call.spell }; ItemDef tip = null; Rect tipAt = default; for (int i = 0; i < parts.Length; i++) { var d = ItemDb.Get(parts[i]); var r = new Rect(x + i * 74, y, 68, 68); Pic(r, d); if (r.Contains(Pad.Mouse)) { tip = d; tipAt = r; } }
            y += 78; if (sd != null) foreach (var q in sd.All) { Say(new Rect(x, y, 440, 20), $"{q.n} pieces: {q.Say}", Kit.Dim, new Color(0.6f, 0.9f, 0.55f), 15); y += 21; } Say(new Rect(x, y + 4, 440, 40), "Later you find epic, legendary and golden sets. Worn in full they wake two powers that you can see.", Kit.Dim, Kit.Soft, 13);
            // the hero
            var p = new Rect(520, 100, 520, 660); UiArt.Draw(p, Kit.Well, Color.white); if (HeroPortrait.Picture != null) { float w = p.width - 8, h = p.height - 8, a = w / h, ta = 0.75f; GUI.DrawTextureWithTexCoords(new Rect(p.x + 4, p.y + 4, w, h), HeroPortrait.Picture, a > ta ? new Rect(0, (1 - ta / a) / 2, 1, ta / a) : new Rect((1 - a / ta) / 2, 0, a / ta, 1)); } UiArt.Draw(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), Kit.Edge, new Color(0, 0, 0, 0.7f));
            var e = Event.current; if (e.type == EventType.MouseDown && p.Contains(e.mousePosition)) { _turning = true; GUI.FocusControl(null); } if (e.rawType == EventType.MouseUp) _turning = false; if (_turning && e.type == EventType.MouseDrag) HeroPortrait.Turn -= e.delta.x * 0.6f; if (Kit.Button(new Rect(p.x + 14, p.yMax - 54, 44, 40), "<")) HeroPortrait.Turn -= 30f; if (Kit.Button(new Rect(p.xMax - 58, p.yMax - 54, 44, 40), ">")) HeroPortrait.Turn += 30f; Say(new Rect(p.x, p.yMax - 44, p.width, 24), "Drag to turn", Kit.Dim, Kit.Soft, 13, TextAnchor.MiddleCenter);
            if (_field == null) _field = new GUIStyle(GUI.skin.textField) { font = Kit.Plain, fontSize = 22, alignment = TextAnchor.MiddleCenter, normal = { textColor = Kit.Bone, background = Texture2D.blackTexture }, focused = { textColor = Color.white, background = Texture2D.blackTexture }, hover = { textColor = Color.white, background = Texture2D.blackTexture } };
            Say(new Rect(p.x, 774, 90, 40), "Name", Kit.Head, Kit.Gold, 24, TextAnchor.MiddleLeft); var nr = new Rect(p.x + 84, 774, 316, 40); Kit.Fill(new Rect(nr.x - 2, nr.y - 2, nr.width + 4, nr.height + 4), Kit.Bronze); GUI.SetNextControlName("hero"); HeroLook.Name = HeroLook.Clean(GUI.TextField(nr, HeroLook.Name, 16, _field)); if (Kit.Button(new Rect(nr.xMax + 12, 774, 108, 40), "Another")) HeroLook.Name = HeroLook.Names[(System.Array.IndexOf(HeroLook.Names, HeroLook.Name) + 1) % HeroLook.Names.Length];
            // looks
            x = 1064; y = 104; Say(new Rect(x, y, 300, 30), "Man or woman", Kit.Head, Kit.Gold, 26); for (int i = 0; i < 2; i++) { var r = new Rect(x + 212 + i * 134, y - 4, 126, 38); if (Card(r, HeroLook.Woman == (i == 1))) HeroLook.Woman = i == 1; Say(r, i == 0 ? "Man" : "Woman", Kit.Text, Kit.Bone, 17, TextAnchor.MiddleCenter); }
            y += 50; Say(new Rect(x, y, 300, 30), "Outfit", Kit.Head, Kit.Gold, 26); y += 36; for (int i = 0; i < HeroLook.All.Length; i++) { var o = HeroLook.All[i]; var r = new Rect(x + i % 2 * 240, y + i / 2 * 76, 232, 70); if (Card(r, HeroLook.Wear == i)) HeroLook.Wear = i; var cl = Swatch(i, 0); var me = Swatch(i, 1); Kit.Fill(new Rect(r.x + 9, r.y + 10, 16, 50), new Color(cl.r, cl.g, cl.b, 1f)); Kit.Fill(new Rect(r.x + 25, r.y + 10, 7, 50), new Color(me.r, me.g, me.b, 1f)); Say(new Rect(r.x + 42, r.y + 6, 188, 24), o.Name, Kit.Text, HeroLook.Wear == i ? Color.white : Kit.Bone, 16); Say(new Rect(r.x + 42, r.y + 27, 186, 44), o.Text, Kit.Dim, Kit.Soft, 12); }
            y += 5 * 76 + 8; bool hood = HeroLook.All[HeroLook.Wear].Hood; Say(new Rect(x, y, 470, 30), hood ? "Hair (under the hood)" : "Hair", Kit.Head, Kit.Gold, 24); y += 34; for (int i = 0; i < HeroLook.Hairs.Length; i++) { var r = new Rect(x + i * 95, y, 90, 34); if (Card(r, HeroLook.Hair == i)) HeroLook.Hair = i; Say(r, HeroLook.Hairs[i].name, Kit.Dim, hood ? Kit.Soft * 0.8f : Kit.Bone, 14, TextAnchor.MiddleCenter); }
            y += 42; for (int i = 0; i < HeroLook.Tones.Length; i++) { var r = new Rect(x + i * 95, y, 90, 34); if (Card(r, HeroLook.Tone == i)) HeroLook.Tone = i; var c = HeroLook.Tones[i].c; Kit.Fill(new Rect(r.x + 8, r.y + 9, 16, 16), new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), 1f)); Say(new Rect(r.x + 28, r.y, 60, 34), HeroLook.Tones[i].name, Kit.Dim, Kit.Bone, 14, TextAnchor.MiddleLeft); }
            if (Kit.Button(new Rect(58, 818, 180, 44), "Back")) Leave(); if (Kit.Button(new Rect(1290, 812, 246, 50), "Begin")) Begin(); Say(new Rect(p.x, 824, p.width, 30), _hard ? "Endless waves. Nothing is carried over." : "You begin in Candlepeak, the village above the clouds.", Kit.Dim, Kit.Soft, 14, TextAnchor.MiddleCenter);
            if (tip != null) { var r = new Rect(tipAt.x, tipAt.y - 96, 330, 90); Kit.Fill(r, new Color(0.03f, 0.022f, 0.02f, 0.98f)); Kit.Fill(new Rect(r.x, r.y, r.width, 2), Kit.Bronze); Say(new Rect(r.x + 12, r.y + 8, 306, 24), tip.name, Kit.Text, BackpackUi.Rar[tip.rarity], 16); Say(new Rect(r.x + 12, r.y + 32, 306, 56), tip.desc, Kit.Dim, Kit.Soft, 13); } Kit.End(keep);
        }
        static Color Swatch(int i, int part) => (i, part) switch { (0, 0) => new Color(0.2f, 0.42f, 0.18f), (0, 1) => new Color(0.75f, 0.77f, 0.8f), (1, 0) => new Color(0.66f, 0.1f, 0.08f), (1, 1) => new Color(0.42f, 0.4f, 0.42f), (2, 0) => new Color(0.93f, 0.9f, 0.82f), (2, 1) => new Color(0.95f, 0.74f, 0.32f), (3, 0) => new Color(0.17f, 0.12f, 0.28f), (3, 1) => new Color(0.25f, 0.25f, 0.32f), (4, 0) => new Color(0.16f, 0.36f, 0.14f), (4, 1) => new Color(0.42f, 0.26f, 0.16f), (5, 0) => new Color(0.6f, 0.25f, 0.1f), (5, 1) => new Color(0.4f, 0.25f, 0.16f), (6, 0) => new Color(0.72f, 0.3f, 0.24f), (6, 1) => new Color(0.5f, 0.42f, 0.34f), (7, 0) => new Color(0.42f, 0.54f, 0.72f), (7, 1) => new Color(0.75f, 0.72f, 0.66f), (8, 0) => new Color(0.45f, 0.28f, 0.17f), (8, 1) => new Color(0.6f, 0.55f, 0.46f), (9, 0) => new Color(0.2f, 0.33f, 0.72f), _ => new Color(0.62f, 0.56f, 0.46f) };
    }
}
