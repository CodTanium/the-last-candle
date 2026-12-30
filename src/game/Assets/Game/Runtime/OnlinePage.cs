using UnityEngine;

namespace TypeO
{
    /// <summary>The page "Play online" on the first screen: log in, choose a hero, make a new one, say goodbye to one. All work is done by Online.</summary>
    public sealed class OnlinePage : MonoBehaviour
    {
        public static OnlinePage I { get; private set; } System.Action _back; static GUIStyle _field; string _name = "", _password = "", _bye = ""; Online.HeroRow _drop; bool _making, _focus = true; int _pick;
        public static OnlinePage Show(System.Action back) { if (I != null) Destroy(I.gameObject); I = new GameObject("Online page").AddComponent<OnlinePage>(); I._back = back; I._name = Online.Name; Pad.Page(); return I; }
        void Awake() => Online.Go += Start_; void OnDestroy() { Online.Go -= Start_; if (I == this) I = null; }
        void Start_(Online.HeroRow h, Core.SaveData d)
        {
            Destroy(gameObject); int c = Mathf.Max(0, System.Array.FindIndex(Title.Callings, q => q.name == h.calling)); if (d != null) { Title.Calling = c; Title.Skip(); Session.Open(d); return; }
            HeroLook.Key = h.look; HeroLook.Name = h.name; Title.Begin(c, false);
        }
        void Leave() { var b = _back; Destroy(gameObject); Online.Leave(); Pad.Page(); b?.Invoke(); }
        void Update() { if (!_making && Pad.Back) { if (_drop != null) _drop = null; else Leave(); } }

        void New()
        {
            _making = true; HeroLook.Name = Online.Heroes.Count == 0 && HeroLook.Clean(Online.Account).Length >= 3 ? HeroLook.Clean(Online.Account) : HeroLook.Names[Random.Range(0, HeroLook.Names.Length)];
            CreateHero.Show(false, i => { _making = false; Online.Create(HeroLook.Name, Title.Callings[i].name, HeroLook.Key); }, () => _making = false);
        }
        string Box(Rect r, string id, string text, int max, bool secret = false)
        {
            if (_field == null) _field = new GUIStyle(GUI.skin.textField) { font = Kit.Plain, fontSize = 20, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(12, 12, 0, 0), normal = { textColor = Kit.Bone, background = Texture2D.blackTexture }, focused = { textColor = Color.white, background = Texture2D.blackTexture }, hover = { textColor = Color.white, background = Texture2D.blackTexture } };
            Kit.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), GUI.GetNameOfFocusedControl() == id ? Kit.Gold : Kit.Bronze); Kit.Fill(r, new Color(0.03f, 0.022f, 0.02f, 1f)); GUI.SetNextControlName(id); return secret ? GUI.PasswordField(r, text, '\u2022', max, _field) : GUI.TextField(r, text, max, _field);
        }
        static void Say(Rect r, string t, GUIStyle s, Color c, int size, TextAnchor at = TextAnchor.UpperLeft) => CreateHero.Say(r, t, s, c, size, at);

        void OnGUI()
        {
            if (_making) return; GUI.depth = -25; bool list = Online.In_; var w = list ? new Rect(300, 90, 1000, 720) : new Rect(480, 170, 640, 560); var keep = Kit.Begin(0.86f, w); Kit.Window(w, "Play online"); if (list) List(w); else LogIn(w);
            if (Online.Word != "") Say(new Rect(w.x + 60, w.yMax - 118, w.width - 120, 44), Online.Word, Kit.Text, Online.Bad ? new Color(1f, 0.55f, 0.45f) : Kit.Bone, 16, TextAnchor.MiddleCenter); Kit.End(keep);
        }
        void LogIn(Rect w)
        {
            var e = Event.current; bool enter = e.type == EventType.KeyDown && e.keyCode is KeyCode.Return or KeyCode.KeypadEnter; float x = w.x + 70, y = w.y + 84, n = w.width - 140; bool free = !Online.Busy;
            Say(new Rect(x, y, n, 24), "Server", Kit.Dim, Kit.Soft, 15); Online.Server = Box(new Rect(x, y + 24, n, 40), "server", Online.Server, 120); y += 82;
            Say(new Rect(x, y, n, 24), "Name or email", Kit.Dim, Kit.Soft, 15); _name = Box(new Rect(x, y + 24, n, 40), "login", _name, 120); y += 82;
            Say(new Rect(x, y, n, 24), "Password", Kit.Dim, Kit.Soft, 15); _password = Box(new Rect(x, y + 24, n, 40), "password", _password, 128, true); y += 86;
            if (_focus && e.type == EventType.Repaint) { _focus = false; GUI.FocusControl(_name == "" ? "login" : "password"); }
            if (Kit.Button(new Rect(x, y, n, 48), Online.Busy ? "One moment ..." : "Log in", free) || enter && free) { if (enter) e.Use(); Online.Enter(_name, _password); _password = ""; GUI.FocusControl(null); _focus = true; }
            if (Kit.Button(new Rect(x, w.yMax - 66, 180, 42), "Back")) Leave(); if (Kit.Button(new Rect(w.xMax - 70 - 280, w.yMax - 66, 280, 42), "Create account (website)")) { if (Online.Safe(Online.Server, out var u, out _)) Application.OpenURL(new System.Uri(u, "/register").AbsoluteUri); }
        }
        void List(Rect w)
        {
            float x = w.x + 50, y = w.y + 84; var l = Online.Heroes; bool free = !Online.Busy; _pick = Mathf.Clamp(_pick, 0, Mathf.Max(0, l.Count - 1));
            for (int i = 0; i < l.Count && i < 8; i++)
            {
                var h = l[i]; var r = new Rect(x + i % 2 * 456, y + i / 2 * 108, 444, 98); if (CreateHero.Card(r, i == _pick)) { _pick = i; _drop = null; } int c = System.Array.FindIndex(Title.Callings, q => q.name == h.calling); if (c >= 0) CreateHero.Pic(new Rect(r.x + 12, r.y + 14, 70, 70), Core.ItemDb.Get(Title.Callings[c].weapon));
                Say(new Rect(r.x + 98, r.y + 10, 340, 32), h.name, Kit.Head, i == _pick ? Color.white : Kit.Bone, 26); Say(new Rect(r.x + 98, r.y + 44, 340, 22), $"{h.calling}, level {h.level}", Kit.Text, Kit.Bone, 16); Say(new Rect(r.x + 98, r.y + 66, 340, 22), h.played == 0 ? "New" : $"{h.map}, {h.played / 3600} h {h.played / 60 % 60} min", Kit.Dim, Kit.Soft, 14);
            }
            if (l.Count == 0) Say(new Rect(x, y + 60, w.width - 100, 60), "Nobody here yet.", Kit.Head, Kit.Soft, 28, TextAnchor.MiddleCenter); y = w.yMax - 180;
            if (_drop != null)
            {
                Say(new Rect(x, y - 34, 900, 28), $"Say goodbye to {_drop.name} for ever? Write the name:", Kit.Text, new Color(1f, 0.6f, 0.5f), 17); _bye = Box(new Rect(x, y, 400, 42), "bye", _bye, 16); if (Kit.Button(new Rect(x + 420, y, 220, 42), "Delete for ever", free && _bye == _drop.name)) { Online.Drop(_drop, _bye); _drop = null; } if (Kit.Button(new Rect(x + 660, y, 240, 42), "No, keep the hero")) _drop = null;
            }
            y = w.yMax - 66; if (Kit.Button(new Rect(x, y, 160, 42), "Log out")) { Online.Leave(); _focus = true; } if (Kit.Button(new Rect(x + 176, y, 160, 42), "Goodbye ...", free && l.Count > 0)) { _drop = l[_pick]; _bye = ""; } if (Kit.Button(new Rect(x + 352, y, 220, 42), "New hero", free && l.Count < 8)) New(); if (Kit.Button(new Rect(x + 588, y - 6, 312, 54), l.Count > 0 ? "Play " + l[_pick].name : "Play", free && l.Count > 0)) Online.Play(l[_pick]);
        }
    }
}
