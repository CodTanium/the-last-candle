using UnityEngine;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>First screen, over the living village: continue, new game, hard run, difficulty, quit.</summary>
    public sealed class Title : MonoBehaviour
    {
        public static bool Open { get; private set; } static bool _done; float _t; static Texture2D _shade; static GUIStyle _name, _btn, _sub;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Open = _done = false; _name = null; Calling = 0; HeroLook.Reset(); }
        /// <summary>Called by the GameDirector on every scene start; only the first one shows it (tests skip it).</summary>
        public static void Ensure()
        {
#if UNITY_EDITOR
            if (System.IO.File.Exists("Temp/notitle")) _done = true;
#endif
            if (_done) return; Open = true; new GameObject("Title").AddComponent<Title>();
        }
        public static void Back() { if (Online.Playing) { Session.Save(); Online.Rest(); } _done = false; HardRun.On = false; Session.Carry = null; TypeO.Core.Bestiary.Seed = Random.Range(1, 1 << 20); CryptRoom.Depth = 1; SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded("Village") ? "Village" : SceneManager.GetActiveScene().name); }
        public static void Skip() { Open = false; _done = true; var t = Object.FindAnyObjectByType<Title>(); if (t != null) Destroy(t.gameObject); }
        /// <summary>Who you are when you begin: the first weapon and the first spell.</summary>
        public static readonly (string name, string weapon, string spell, string info)[] Callings =
        {
            ("Pilgrim", "rusted_sword", "skill_fireball", "Sword and fire. Balanced. The fifth cut throws a wave of light."),
            ("Reaver", "woodsman_hatchet", "skill_dash", "Axe and thorn step. Slow and wide. The last cut keeps spinning."),
            ("Shade", "thief_shiv", "skill_shadow", "Dagger and shadow dash. Very fast, short reach. Ends with five thrown knives."),
            ("Mason", "iron_cudgel", "skill_nova", "Hammer and holy light. Heavy. Breaks the ground and stuns."),
            ("Lancer", "hunting_spear", "skill_spikes", "Spear and grave thorns. Long reach, narrow. Pierces a whole line."),
        };
        public static int Calling; bool _pick;
        /// <summary>A fresh hero begins.</summary>
        public static void Begin(int i, bool hard) { Calling = i; HardRun.On = hard; Session.Carry = null; TypeO.Core.Bestiary.Seed = Random.Range(1, 1 << 20); CryptRoom.Depth = 1; LootChest.Taken.Clear(); FarmBook.S.Reset(); Guide.Reset(); QuestBook.Pending = null; Skip(); SceneManager.LoadScene(!hard && Application.CanStreamedLevelBeLoaded("Village") ? "Village" : "Dungeon"); }
        void Close() { Open = false; _done = true; Destroy(gameObject); }
        void OnDestroy() => Open = false;

        void End(float fade) { GUI.color = Color.white; UiText.Label(new Rect(96, 830, 1200, 24), "Icons: Ravenmore, J. W. Bjerk (CC-BY 3.0), Lorc, Delapouite, Felbrigg (game-icons.net, CC-BY 3.0). Music: Kevin MacLeod (incompetech.com, CC BY 4.0), Musopen, OpenGameArt", _sub); GUI.matrix = Matrix4x4.identity; }

        void Pick(bool hard) { _pick = true; CreateHero.Show(hard, i => Begin(i, hard), () => _pick = false); }
        void OnGUI()
        {
            if (_pick) return; GUI.depth = -20; UiArt.Skin(); _t += Time.unscaledDeltaTime * 0.5f; float s = Screen.height / 900f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); float W = Screen.width / s;
            if (_name == null) { var f = Resources.Load<Font>("UI/Fonts/UnifrakturMaguntia-Book"); var p = Resources.Load<Font>("UI/Fonts/PirataOne-Regular"); GUIStyle S(Font x, int n, Color c) => new GUIStyle(GUI.skin.label) { font = x, fontSize = n, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, normal = { textColor = c } }; _name = S(f, 104, new Color(1f, 0.84f, 0.5f)); _btn = S(p, 40, new Color(0.92f, 0.85f, 0.72f)); _sub = S(GUI.skin.label.font, 16, new Color(0.7f, 0.62f, 0.5f)); }
            if (_shade == null) { _shade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 256; i++) _shade.SetPixel(i, 0, new Color(0.01f, 0.008f, 0.012f, 0.94f * Mathf.SmoothStep(1f, 0f, i / 255f))); _shade.Apply(); } GUI.color = Color.white; GUI.DrawTexture(new Rect(0, 0, W * 0.85f, 900), _shade); float fade = Mathf.Clamp01(_t); GUI.color = new Color(1, 1, 1, fade);
            UiText.Label(new Rect(90, 110, 900, 120), "The Last Candle", _name); UiText.Label(new Rect(96, 226, 700, 30), "Open source demo " + Application.version, _sub); UiArt.Draw(new Rect(96, 264, 420, 2), UiArt.Bar, new Color(1f, 0.75f, 0.35f, 0.8f * fade)); float y = 290;
            bool Item(string t, string info, bool on = true) { var r = new Rect(96, y, 460, 56); y += 66; bool hit = on && Pad.Hit(r, true); bool over = on && r.Contains(Pad.Mouse); _btn.normal.textColor = !on ? new Color(0.4f, 0.36f, 0.3f) : over ? new Color(1f, 0.8f, 0.4f) : new Color(0.92f, 0.85f, 0.72f); UiText.Label(new Rect(r.x + (over ? 14 : 0), r.y, r.width, r.height), t, _btn); if (over) { UiArt.Draw(new Rect(r.x - 14, r.y + 8, 4, 40), UiArt.Bar, new Color(1f, 0.6f, 0.2f)); UiText.Label(new Rect(96, 760, 900, 30), info, _sub); if (hit || Event.current.type == EventType.MouseDown) { if (!hit) Event.current.Use(); Sfx.Play("ui", Vector3.zero); return true; } } return false; }
            bool save = System.IO.File.Exists(Session.SavePath); if (Item("Continue", "Go on from your last save.", save)) { Close(); Session.Load(); }
            if (Item("New game", "Begin in Candlepeak, the village above the clouds.")) Pick(false);
            if (Item("Play online", "Your heroes live on the server. Meet others in the same places.")) { _pick = true; OnlinePage.Show(() => _pick = false); }
            if (Item("Hard Run", HardRun.Best > 0 ? $"Endless waves, a fresh hero. Your best: wave {HardRun.Best}." : "Endless waves, a fresh hero. How long can you stand?")) Pick(true);
            if (Item("Difficulty: " + Settings.HardNames[Settings.Hard], Settings.Hard switch { 0 => "Pilgrim: for the story and the sights.", 1 => "Warden: the way it is meant to be.", 2 => "Martyr: every blow counts.", _ => "Nightmare: parry or perish." })) { Settings.Hard = (Settings.Hard + 1) % 4; Settings.Apply(); }
            if (Item("Quit", "Blow out the candle.")) Application.Quit(); End(fade);
        }
    }
}
