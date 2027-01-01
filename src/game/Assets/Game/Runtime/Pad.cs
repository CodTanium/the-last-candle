using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TypeO
{
    /// <summary>
    /// Xbox controller: who is in charge (pad or mouse), aiming without a cursor, and one focus frame that walks over every button of every menu.
    /// Menus call Hot/Hit/Button/Toggle/Slider with their rectangles; nothing else in them knows about the controller.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class Pad : MonoBehaviour
    {
        struct Item { public Rect R; public bool Slider; }
        static readonly List<Item> _new = new List<Item>(), _items = new List<Item>(); static Vector2 _at; static bool _has, _click, _alt, _wasMenu, _hold; static int _step; static float _again, _rumble; static Pad _i;
        public static bool Active { get; private set; }
        /// <summary>B was pressed inside a menu this frame: the menu on top closes.</summary>
        public static bool Back { get; private set; }
        public static bool Menu => PauseMenu.Open || Hud.PanelOpen || Npc.Talking != null;
        /// <summary>Game buttons are off: a menu is open, or the button that closed it is still down.</summary>
        public static bool Block => Active && (Menu || _wasMenu || _hold);
        /// <summary>The player writes in a text field: letters are no shortcuts now.</summary>
        public static bool Typing;
        /// <summary>The keyboard of the game. Null while the player writes in the chat, so no letter is a shortcut. Every script asks here and not Keyboard.current.</summary>
        public static Keyboard Keys => Talk.On ? null : Keyboard.current;
        static Gamepad G => Gamepad.current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (_i != null) return; Active = Back = _has = _wasMenu = _hold = false; _items.Clear(); _new.Clear(); _i = new GameObject("Pad").AddComponent<Pad>(); DontDestroyOnLoad(_i.gameObject); }

        // ------------------------------------------------------------------ game buttons
        static bool Down(System.Func<Gamepad, ButtonControl> b) => G != null && Active && !Block && b(G).wasPressedThisFrame;
        public static bool Near { get { var pc = PlayerController.Instance; return pc != null && (Npc.All.Any(n => (n.transform.position - pc.transform.position).sqrMagnitude < 9f) || Station.All.Any(s => s.Near) || Altar.All.Any(s => s.Near) || LootDrop.Nearest(pc) != null); } }
        public static bool Use => Down(g => g.buttonEast);
        public static bool Leap => Use && !Near;
        public static bool Shout => Down(g => g.dpad.down);
        public static bool Parry => Down(g => g.leftShoulder);
        public static bool Guard => G != null && Active && !Block && G.leftShoulder.isPressed;
        public static int Spell => Down(g => g.leftTrigger) ? 1 : Down(g => g.rightTrigger) ? 2 : Down(g => g.rightShoulder) ? 3 : 0;
        public static bool Red => Down(g => g.dpad.left);
        public static bool Blue => Down(g => g.dpad.right);
        public static bool Passage => Down(g => g.leftStickButton);
        public static bool Map => Down(g => g.rightStickButton);
        public static bool Rise => G != null && G.buttonSouth.wasPressedThisFrame && !PauseMenu.Open;
        /// <summary>These two also work while their own window is open.</summary>
        public static bool Bag => G != null && G.selectButton.wasPressedThisFrame && !PauseMenu.Open;
        public static bool Pause => G != null && G.startButton.wasPressedThisFrame;

        /// <summary>Where a blow or spell goes: right stick, else the best monster in front (near ones count more), else straight ahead.</summary>
        public static Vector3 Aim(PlayerController pc, Vector3 face, Vector3 move)
        {
            var p = pc.transform.position; var cam = Camera.main; var rs = G != null ? G.rightStick.ReadValue() : Vector2.zero; Vector3 want = move.sqrMagnitude > 0.04f ? move.normalized : face; bool stick = false;
            if (rs.magnitude > 0.35f && cam != null) { want = (Quaternion.Euler(0, cam.transform.eulerAngles.y, 0) * new Vector3(rs.x, 0, rs.y)).normalized; stick = true; }
            Actor best = null; float score = float.MaxValue;
            foreach (var a in Actor.All)
            {
                if (a == null || !a.Alive || a.Team != TypeO.Core.Team.Enemy) continue; var d = (a.transform.position - p).WithY(0); float m = d.magnitude - a.Radius; if (m > 11f) continue; float ang = Vector3.Angle(want, d); if (ang > (stick ? 28f : m < 3f ? 180f : 75f)) continue;
                float s = m + ang * (stick ? 0.12f : 0.035f); if (s < score) { score = s; best = a; }
            }
            return best != null ? best.transform.position : p + want * 6f;
        }

        // ------------------------------------------------------------------ menus
        static int _wait; /// <summary>A new page in the same menu: the frame goes to its first row.</summary>
        public static void Page() { _has = _click = false; _wait = 2; }
        static Rect ToScreen(Rect r) { Vector2 a = GUI.matrix.MultiplyPoint(r.min), b = GUI.matrix.MultiplyPoint(r.max); return Rect.MinMaxRect(a.x, a.y, b.x, b.y); }
        /// <summary>The pointer in GUI units: the focus frame when the pad is in charge, else the mouse.</summary>
        public static Vector2? Fake;   // tests put the pointer here (screen pixels, y down)
        public static Vector2 Mouse => Fake.HasValue ? (Vector2)GUI.matrix.inverse.MultiplyPoint(Fake.Value) : Active ? _has && Menu ? (Vector2)GUI.matrix.inverse.MultiplyPoint(_at) : new Vector2(-9999, -9999) : Event.current.mousePosition;
        /// <summary>Makes the rectangle reachable and tells if the frame is on it.</summary>
        public static bool Hot(Rect r, bool top = false, bool slider = false)
        {
            if (!Active || !Menu || (!top && PauseMenu.Open)) return false; var s = ToScreen(r); if (Event.current.type == EventType.Repaint) _new.Add(new Item { R = s, Slider = slider }); return _has && s.Contains(_at);
        }
        /// <summary>Hot, and A was pressed on it (once).</summary>
        public static bool Hit(Rect r, bool top = false) { bool on = Hot(r, top); if (!on || !_click || Event.current.type != EventType.Repaint) return false; _click = false; return true; }
        /// <summary>X was pressed on it (call after Hot/Hit).</summary>
        public static bool Alt(Rect r) { if (!_alt || !Active || !_has || Event.current.type != EventType.Repaint || !ToScreen(r).Contains(_at)) return false; _alt = false; return true; }
        public static void Frame(Rect r) { if (Event.current.type != EventType.Repaint) return; var c = new Color(1f, 0.78f, 0.3f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)); void F(float x, float y, float w, float h) => UiArt.Draw(new Rect(x, y, w, h), Texture2D.whiteTexture, c); F(r.x - 2, r.y - 2, r.width + 4, 2); F(r.x - 2, r.yMax, r.width + 4, 2); F(r.x - 2, r.y, 2, r.height); F(r.xMax, r.y, 2, r.height); }
        public static bool Button(Rect r, string t, bool top = false) { bool b = GUI.Button(r, t); if (!GUI.enabled) return b; bool hit = Hit(r, top); if (Hot2(r)) Frame(r); if (hit) Sfx.Play("ui", Vector3.zero, 0.5f); return b || hit; }
        static bool Hot2(Rect r) => Active && Menu && _has && ToScreen(r).Contains(_at);
        public static bool Toggle(Rect r, bool v, string t) { bool n = GUI.Toggle(r, v, t); if (Hit(r, true)) n = !n; if (Hot2(r)) Frame(r); return n; }
        public static float Slider(Rect r, float v, float a, float b) { float n = GUI.HorizontalSlider(r, v, a, b); if (Hot(r, true, true)) { Frame(r); if (_step != 0 && Event.current.type == EventType.Repaint) { n = Mathf.Clamp(n + _step * (b - a) * 0.05f, a, b); _step = 0; } } return n; }

        void Update()
        {
            _click = _alt = Back = false; _step = 0; _items.Clear(); _items.AddRange(_new); _new.Clear(); var g = G; Shake(g);
            if (g == null) { if (Active) { Active = false; Cursor.visible = true; } return; }
            bool pad = g.leftStick.ReadValue().magnitude > 0.35f || g.rightStick.ReadValue().magnitude > 0.35f || g.allControls.Any(c => c is ButtonControl b && !(c.parent is StickControl) && b.isPressed); var ms = UnityEngine.InputSystem.Mouse.current; var kb = Keyboard.current;
            if (pad) Active = true; else if ((ms != null && (ms.delta.ReadValue().sqrMagnitude > 9f || ms.leftButton.isPressed || ms.rightButton.isPressed)) || (kb != null && kb.anyKey.isPressed)) Active = false; Cursor.visible = !Active;
            bool menu = Menu; if (menu != _wasMenu) { _has = false; _hold = !menu; _wasMenu = menu; } if (_hold && !(g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed)) _hold = false;
            if (!Active || !menu) return;
            Back = g.buttonEast.wasPressedThisFrame; if (_wait > 0) { _wait--; return; } if (_items.Count == 0) return;
            if (!_has) { _at = _items[0].R.center; _has = true; } else if (!_items.Any(i => i.R.Contains(_at))) _at = _items.OrderBy(i => (i.R.center - _at).sqrMagnitude).First().R.center;
            _click = g.buttonSouth.wasPressedThisFrame; _alt = g.buttonWest.wasPressedThisFrame;
            var v = g.dpad.ReadValue(); if (v.magnitude < 0.5f) v = g.leftStick.ReadValue(); if (v.magnitude < 0.5f) { _again = 0f; return; }
            if (_again > Time.unscaledTime) return; _again = Time.unscaledTime + (_again == 0f ? 0.32f : 0.1f); var dir = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0) : new Vector2(0, -Mathf.Sign(v.y));   // GUI: y grows downwards
            if (dir.x != 0 && _items.Any(i => i.Slider && i.R.Contains(_at))) { _step = (int)dir.x; return; }
            float best = float.MaxValue; var to = _at; foreach (var i in _items) { if (i.R.Contains(_at)) continue; var d = i.R.center - _at; float along = Vector2.Dot(d, dir); if (along < 2f) continue; float side = Mathf.Abs(dir.x != 0 ? Gap(_at.y, i.R.yMin, i.R.yMax) : Gap(_at.x, i.R.xMin, i.R.xMax)), s = along + side * 3f; if (s < best) { best = s; to = i.R.center; } }
            if (best < float.MaxValue) { _at = to; Sfx.Play("ui", Vector3.zero, 0.2f, 1.5f); }
        }
        static float Gap(float v, float a, float b) => v < a ? a - v : v > b ? v - b : 0f;

        // ------------------------------------------------------------------ rumble
        public static void Rumble(float k) { if (Active && Settings.ScreenShake) _rumble = Mathf.Clamp01(Mathf.Max(_rumble, k)); }
        static bool _on; static void Shake(Gamepad g) { if (g == null) { _on = false; return; } if (_rumble > 0.03f && !PauseMenu.Open) { g.SetMotorSpeeds(_rumble * 0.8f, _rumble * 0.5f); _rumble = Mathf.Max(0f, _rumble - Time.unscaledDeltaTime * 2.6f); _on = true; } else if (_on) { g.ResetHaptics(); _on = false; _rumble = 0f; } }
        void OnApplicationFocus(bool f) { if (!f) G?.ResetHaptics(); } void OnApplicationQuit() => G?.ResetHaptics(); void OnDestroy() => G?.ResetHaptics();

        // ------------------------------------------------------------------ names of the buttons
        public static string Name(string key) => !Active ? key : key switch { "LMB" => "X", "RMB" => "Y", "1" => "B", "2" => "Dn", "F" => "Up", "Spc" => "A", "Q" => "LT", "E" => "RT", "R" => "RB", _ => key };
        public static string UseKey => Active ? "B" : "E";
        public const string HelpText = "The Drowned Crypt (F1 hides)\nLeft stick: move   Right stick: aim   A: dodge\nX: attack (hold = combo)   Y: Sunder   B: Leap / talk\nLT  RT  RB: spells   LB: parry (hold = shield)\nD-pad: up flask, left red, right blue, down Iron Shout\nView: backpack   Menu: pause, skills, save   Press sticks: passage / map\nFlash on a monster: parry now!   Red ground: get out!";
    }
}
