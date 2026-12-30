using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>Esc: pause (time stops), resume, save, load, settings, quit. IMGUI placeholder until the UI art pass.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        static bool _open; public static bool Paused => _open; public static bool Open => _open || Title.Open;
        bool _settings, _friends; static bool _sizes; string _address = ""; float _sampleAt; const float SizeRow = 38f;
        /// <summary>The page with the sizes is open: the game screen stays in view behind it, with samples.</summary>
        public static bool Sizing => _open && _sizes;
        /// <summary>Open the page with the sizes from code (tests).</summary>
        public static void Sizes() { var p = FindAnyObjectByType<PauseMenu>(); if (p == null) return; if (!_open) p.Toggle(); p._settings = _sizes = true; }

        void Update()
        {
            var kb = Keyboard.current; if (Title.Open) return;
            if (Pad.Pause) { if (BackpackUi.Open) BackpackUi.Hide(); Toggle(); return; }
            if (_open && Pad.Back) { if (_sizes) { _sizes = false; Pad.Page(); } else if (_settings || _friends) { _settings = _friends = false; Pad.Page(); } else Toggle(); return; }
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !Title.Open) { if (BackpackUi.Open) BackpackUi.Hide(); else if (Atlas.Open) Atlas.Hide(); else if (Hud.CloseSkills()) { } else if (Npc.Talking != null) Npc.Close(); else if (_sizes) _sizes = false; else if (_settings || _friends) _settings = _friends = false; else Toggle(); }
        }

        /// <summary>Open or close from code (tests).</summary>
        public static void Flip() { var p = FindAnyObjectByType<PauseMenu>(); if (p != null) p.Toggle(); }
        void Toggle()
        {
            _open = !_open; _settings = _sizes = _friends = false;
            Time.timeScale = _open ? 0f : 1f;
        }

        void OnDestroy() { _sizes = false; if (_open) { _open = false; Time.timeScale = 1f; } }

        void OnGUI()
        {
            if (!_open) return;
            GUI.depth = -8; if (_sizes) { SizePage(); return; } if (_friends) { FriendPage(); return; } var keep = Kit.Begin(0.6f, _settings ? new Rect(500, 110, 600, 680) : new Rect(570, 90, 460, 690)); if (_settings) Kit.Window(new Rect(500, 110, 600, 680), "Settings"); else Kit.Window(new Rect(570, 90, 460, 690), "Paused");
            float yy = _settings ? 200 : 178; bool Btn(string t) { var r = Kit.Button(new Rect(_settings ? 650 : 620, yy, _settings ? 300 : 360, _settings ? 48 : 46), t, true, true); yy += _settings ? 58 : 53; return r; }
            if (!_settings)
            {
                if (Btn("Resume")) Toggle();
                if (Btn("Save (F6)")) Session.Save();
                if (Btn("Load (F9)")) Session.Load();
                if (Btn("Difficulty: " + Settings.HardNames[Settings.Hard])) { Settings.Hard = (Settings.Hard + 1) % 4; Settings.Apply(); Hud.Toast("New monsters follow the new difficulty"); }
                if (Btn("Auto loot: " + (Settings.AutoLoot ? "On" : "Off"))) { Settings.AutoLoot = !Settings.AutoLoot; Settings.Apply(); Hud.Toast(Settings.AutoLoot ? "Things on the floor fly to you" : "Click a thing on the floor to pick it up"); }
                if (Btn("Skills")) { Toggle(); Hud.Skills(); }
                if (Btn("Settings")) { _settings = true; Pad.Page(); }
                if (Btn(Together.On ? $"Play together ({Together.Others + 1})" : "Play together")) { _friends = true; Pad.Page(); }
                if (Btn("Main menu")) { Toggle(); Title.Back(); }
                if (Btn("Quit game")) Application.Quit();
                UiText.Label(new Rect(580, 712, 440, 40), "Icons: Lorc, Delapouite, Felbrigg (game-icons.net, CC BY 3.0). Font: Cinzel (OFL)", Small); Kit.End(keep); return;
            }
            bool changed = false; const float x = 550, vx = 800, vw = 240; bool Tog(ref bool v, string t) { UiText.Label(new Rect(x, yy + 7, 240, 26), t, Kit.Text); bool hit = Kit.Button(new Rect(vx, yy, vw, 34), v ? "On" : "Off", true, true); yy += 44; if (hit) v = !v; return hit; }
            void Slide(ref float v, string t, float a, float b) { UiText.Label(new Rect(x, yy + 7, 240, 26), t, Kit.Text); float n = Pad.Slider(new Rect(vx, yy + 12, vw, 16), v, a, b); if (!Mathf.Approximately(n, v)) { v = n; changed = true; } yy += 44; }
            changed |= Tog(ref Settings.Fullscreen, "Fullscreen"); changed |= Tog(ref Settings.VSync, "VSync"); changed |= Tog(ref Settings.ScreenShake, "Screen shake"); changed |= Tog(ref Settings.DamageNumbers, "Damage numbers");
            int[] caps = { 30, 60, 120, 144, 0 }; int idx = System.Array.IndexOf(caps, Settings.FpsCap); UiText.Label(new Rect(x, yy + 7, 240, 26), "Frames per second", Kit.Text); if (Kit.Button(new Rect(vx, yy, vw, 34), Settings.FpsCap == 0 ? "no limit" : Settings.FpsCap.ToString(), true, true)) { Settings.FpsCap = caps[(idx + 1) % caps.Length]; changed = true; } yy += 44;
            Slide(ref Settings.Volume, $"Volume  {Settings.Volume * 100:0}%", 0f, 1f); UiText.Label(new Rect(x, yy + 7, 240, 26), "Size of the screen parts", Kit.Text); if (Kit.Button(new Rect(vx, yy, vw, 34), "Change...", true, true)) { _sizes = true; Pad.Page(); } yy += 44; Slide(ref Settings.Zoom, $"Zoom out  {Settings.Zoom:0.0}x", CameraRig.ZoomMin, CameraRig.ZoomMax); Slide(ref Settings.WeatherAmount, $"Weather  {Settings.WeatherAmount * 100:0}%", 0f, 1f); yy += 14; if (changed) Settings.Apply();
            if (Btn("Back")) { _settings = false; Pad.Page(); }
            Kit.End(keep);
        }
        /// <summary>Host or join on the home network (Mirror).</summary>
        void FriendPage()
        {
            var keep = Kit.Begin(0.6f, new Rect(500, 110, 600, 560)); Kit.Window(new Rect(500, 110, 600, 560), "Play together"); float y = 196; void Say(string t, float h) { UiText.Label(new Rect(540, y, 520, h), t, Kit.Text); y += h + 8; }
            Say("See each other walk and fight, on the same home network. Everybody keeps their own monsters, quests and treasure.", 60); Say("Your name", 24); GUI.SetNextControlName("name"); Together.MyName = GUI.TextField(new Rect(540, y, 520, 36), Together.MyName, 24, Field); y += 50;
            if (!Together.On) { if (Kit.Button(new Rect(540, y, 520, 44), "Open my game", true, true)) Together.Host(); y += 62; Say("Or join: the address the other player sees", 24); _address = GUI.TextField(new Rect(540, y, 340, 40), _address, 40, Field); if (Kit.Button(new Rect(892, y, 168, 40), "Join", _address.Trim() != "", true)) Together.Join(_address); y += 56; }
            else { if (Kit.Button(new Rect(540, y, 520, 44), Together.Hosting ? "Close my game" : "Leave", true, true)) Together.Stop(); y += 62; Say(Together.Others == 0 ? "Nobody else is here yet." : Together.Others + (Together.Others == 1 ? " other player" : " other players"), 28); }
            Say(Together.Word, 44); if (Kit.Button(new Rect(650, 600, 300, 46), "Back", true, true)) { _friends = false; Pad.Page(); } Kit.End(keep);
        }
        static GUIStyle _field; static GUIStyle Field => _field ??= new GUIStyle(GUI.skin.textField) { font = Kit.Plain, fontSize = 18, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 4, 4) };
        /// <summary>One slider for everything, one for each part, and buttons for small, normal and big. This page itself never changes size, so the slider stays under the mouse.</summary>
        void SizePage()
        {
            var keep = Kit.Begin(0.12f, null, true); var w = new Rect(30, 24, 650, 660); Kit.Window(w, "Size of the screen parts"); float y = 100f; bool changed = false;
            float Row(string t, float v, float a, float b, float shown) { UiText.Label(new Rect(w.x + 30, y + 4, 250, 24), t, Kit.Text); float n = Pad.Slider(new Rect(w.x + 285, y + 9, 230, 16), v, a, b); UiText.Label(new Rect(w.x + 520, y + 2, 56, 24), $"{shown * 100:0}%", Kit.Right); if (!Mathf.Approximately(n, v)) changed = true; y += SizeRow; return n; }
            Settings.UiScale = Row("Everything on the screen", Settings.UiScale, 0.5f * UiSize.Normal, 2f * UiSize.Normal, Settings.UiScale / UiSize.Normal); Kit.Rule(w.center.x, y + 1, 560); y += 8;
            for (int i = 0; i < UiSize.Titles.Length; i++) { var p = (UiSize.Part)i; float at = y, v = UiSize.Get(p); UiSize.Set(p, Row(UiSize.Titles[i], v, UiSize.Min, UiSize.Max, v)); if (Kit.Button(new Rect(w.x + 588, at + 3, 34, 26), "1:1", v != 1f)) { UiSize.Set(p, 1f); changed = true; } }
            y += 8; float bx = w.x + 30; bool B(string t, float bw) { var r = new Rect(bx, y, bw, 38); bx += bw + 10; return Kit.Button(r, t, true, true); }
            if (B("Small", 110)) { UiSize.Reset(UiSize.Normal * 0.75f); changed = true; } if (B("Normal", 110)) { UiSize.Reset(); changed = true; } if (B("Big", 110)) { UiSize.Reset(UiSize.Normal * 1.35f); changed = true; } if (B("Back", 230)) { _sizes = false; Pad.Page(); }
            if (changed) Settings.Apply(); Kit.End(keep); var pc = PlayerController.Instance; if (pc != null && Time.unscaledTime > _sampleAt) { _sampleAt = Time.unscaledTime + 1.3f; FloatingText.Say(pc.transform.position + Vector3.up * 2f, "125", new Color(1f, 0.85f, 0.5f), 20); }
        }
        static GUIStyle _small; static GUIStyle Small => _small ??= new GUIStyle(GUI.skin.label) { font = Kit.Plain, fontSize = 11, alignment = TextAnchor.UpperCenter, wordWrap = true };
    }
}
