using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>
    /// Autorun (G): the hero walks the followed quest by himself, through the gates to other maps too. Any key, any mouse button and any button of a pad stops it, and so do a blow and monsters close by.
    /// It lives on the GameDirector; On is kept when the map changes.
    /// </summary>
    public sealed class AutoRun : MonoBehaviour
    {
        public static bool On { get; private set; } public static string Why { get; private set; } = ""; static bool _pin; static float _since; float _next, _stuck; Vector3 _was; float _health; static float _arrived = -9f;
        /// <summary>Only for tests: pretend that something was pressed.</summary>
        public static bool SimKey;

        public static void Go()
        {
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; if (HardRun.On) { Hud.Toast("There is nowhere to run in a Hard Run"); return; } FarmAuto.Stop(""); Guide.Refresh();
            if (Guide.Now.At == null) { Hud.Toast(Guide.Now.Hint is { Length: > 0 } h ? h : "No quest to follow"); return; } On = true; _pin = Guide.Pin != null; _since = Time.unscaledTime; Why = ""; Hud.Toast("Autorun. Any key stops it");
        }
        public static void Stop(string why) { if (!On) return; On = false; Why = why; PlayerController.Instance?.Halt(); if (why != "") Hud.Toast(why); }

        /// <summary>Anything at all pressed in this frame (not the mouse moving).</summary>
        public static bool Pressed()
        {
            if (SimKey) { SimKey = false; return true; } var k = Keyboard.current; if (k != null && k.anyKey.wasPressedThisFrame) return true;
            var m = Mouse.current; if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame || m.forwardButton.wasPressedThisFrame || m.backButton.wasPressedThisFrame)) return true;
            var g = Gamepad.current; if (g == null) return false; if (g.leftStick.ReadValue().sqrMagnitude > 0.2f) return true; foreach (var c in g.allControls) if (c is UnityEngine.InputSystem.Controls.ButtonControl b && !b.synthetic && b.wasPressedThisFrame) return true; return false;
        }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; bool window = Hud.PanelOpen || PauseMenu.Open || Npc.Talking != null || Title.Open || Remnant.Open != null; var kb = Keyboard.current;
            if (!On) { if (!window && kb != null && kb.gKey.wasPressedThisFrame) Go(); _health = pc.Actor.Health.Health; return; }
            if (Time.unscaledTime - _since > 0.15f && Pressed()) { Stop("Autorun stopped"); return; } if (window) return; if (_pin && Guide.Pin == null) { Stop("You are there"); return; }   // the mark is reached: do not run on to the quest
            if (!pc.Actor.Alive) { Stop(""); return; } if (pc.Actor.Health.Health < _health - 0.5f) { Stop("You are hit! Autorun stopped"); return; } _health = pc.Actor.Health.Health;
            var at = pc.transform.position; foreach (var r in RoomZone.All) foreach (var e in r.Alive) if (e != null && (e.transform.position - at).sqrMagnitude < 81f && Mathf.Abs(e.transform.position.y - at.y) < 3f) { Stop("Monsters! Autorun stopped (G goes on)"); return; }
            if (Time.time < _next || Time.timeSinceLevelLoad < 1.2f) return; _next = Time.time + 0.3f; var s = Guide.Now; if (s.At is not Vector3 to) { Stop(s.Hint is { Length: > 0 } ? s.Hint : "You are there"); return; }
            float d = (to - at).WithY(0).magnitude; bool level = Mathf.Abs(to.y - at.y) < 2.6f;
            if (s.Who != null && level && d < s.Who.Reach * 0.8f) { Arrive(pc, to, $"{Pad.UseKey}: talk to {s.Who.DisplayName}"); return; }
            if (s.Portal != null && !s.Portal.Lit && level && d < 5f) { Arrive(pc, to, s.Hint); return; }
            if (s.Door != null && level && d < s.Door.Reach * 0.9f) { s.Door.Use(); return; }
            bool gate = s.Gate != null || s.Portal != null; if (!gate && level && d < 1.9f && s.Door == null) { Arrive(pc, to, s.Quest != null ? "You are there" : ""); return; }
            if (gate && level && d < 5f) { pc.WalkStraight(to); } else if (Guide.Ground(to, out var end)) pc.SetMoveTarget(end); else pc.WalkStraight(to);
            // the same spot for three seconds: something is in the way
            if ((at - _was).sqrMagnitude < 0.2f) { _stuck += 0.3f; if (_stuck > 3f) { _stuck = 0f; Stop("Something is in the way"); } } else { _stuck = 0f; _was = at; }
        }
        static void Arrive(PlayerController pc, Vector3 to, string say) { Stop(""); var f = (to - pc.transform.position).WithY(0); if (f.sqrMagnitude > 0.05f) pc.FaceTo(f.normalized); if (say != "") Hud.Toast(say); }
    }
}
