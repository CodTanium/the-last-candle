using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>
    /// All controls built in code (no .inputactions asset to break). Keyboard+mouse and gamepad.
    /// LMB = strike, pick up or talk to what is under the cursor, walk when the keys are not used (hold to go on), RMB = Sunder, 1..4 = skills, Space = dodge, WASD = direct move.
    /// Tests drive the game through the Simulated* fields instead of devices.
    /// </summary>
    public sealed class GameInput
    {
        public readonly InputAction Move, Point, Primary, Secondary, Skill1, Skill2, Skill3, Skill4, Dodge, Aim, Potion;
        readonly InputActionMap _map;

        // test hooks: when set, they replace device input for one frame
        public Vector2? SimMove; public Vector3? SimMoveTarget; public bool SimPrimary, SimSecondary, SimDodge; public int SimSkill;

        public GameInput()
        {
            _map = new InputActionMap("Gameplay");
            Move = _map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddBinding("<Gamepad>/leftStick");
            Aim = _map.AddAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
            Point = _map.AddAction("Point", InputActionType.Value, "<Pointer>/position");
            Primary = _map.AddAction("Primary", InputActionType.Button, "<Mouse>/leftButton"); Primary.AddBinding("<Gamepad>/buttonWest");
            Secondary = _map.AddAction("Secondary", InputActionType.Button, "<Mouse>/rightButton"); Secondary.AddBinding("<Gamepad>/buttonNorth");
            Skill1 = _map.AddAction("Skill1", InputActionType.Button, "<Keyboard>/1");
            Skill2 = _map.AddAction("Skill2", InputActionType.Button, "<Keyboard>/2");
            Skill3 = _map.AddAction("Skill3", InputActionType.Button);
            Skill4 = _map.AddAction("Skill4", InputActionType.Button);
            Dodge = _map.AddAction("Dodge", InputActionType.Button, "<Keyboard>/space"); Dodge.AddBinding("<Gamepad>/buttonSouth");
            Potion = _map.AddAction("Potion", InputActionType.Button, "<Keyboard>/f"); Potion.AddBinding("<Gamepad>/dpad/up");
            _map.Enable();
        }

        /// <summary>No key and no mouse for the hero (he stands while you write).</summary>
        public void Hold(bool on) { if (on) _map.Disable(); else _map.Enable(); }
        public void Dispose() { _map.Disable(); _map.Dispose(); }

        public Vector2 MoveVector => SimMove ?? (Pad.Block && Pad.Menu ? Vector2.zero : Vector2.ClampMagnitude(Move.ReadValue<Vector2>(), 1f));
        public bool PrimaryHeld => SimPrimary || (!Pad.Block && Primary.IsPressed());
        public bool PrimaryDown => SimPrimary || (!Pad.Block && Primary.WasPressedThisFrame());
        public bool SecondaryDown => SimSecondary || (!Pad.Block && Secondary.WasPressedThisFrame());
        public bool DodgeDown => SimDodge || (!Pad.Block && Dodge.WasPressedThisFrame());
        public int SkillDown => SimSkill != 0 ? SimSkill : Pad.Leap ? 1 : Pad.Shout ? 2 : Skill1.WasPressedThisFrame() ? 1 : Skill2.WasPressedThisFrame() ? 2 : Skill3.WasPressedThisFrame() ? 3 : Skill4.WasPressedThisFrame() ? 4 : 0;

        public Ray Ray(Camera cam) => cam == null ? new Ray(Vector3.up * 999f, Vector3.up) : cam.ScreenPointToRay(Point.ReadValue<Vector2>());
        public void ClearSim() { SimMove = null; SimPrimary = SimSecondary = SimDodge = false; SimSkill = 0; }

        /// <summary>Cursor -> ground point (raycast on Ground layer, else the y=height plane).</summary>
        public bool CursorGround(Camera cam, float height, out Vector3 point, int mask = ~0)
        {
            point = default;
            if (cam == null || Pointer.current == null) return false;
            var ray = cam.ScreenPointToRay(Point.ReadValue<Vector2>());
            if (Physics.Raycast(ray, out var hit, 500f, mask, QueryTriggerInteraction.Ignore)) { point = hit.point; return true; }
            var plane = new Plane(Vector3.up, new Vector3(0, height, 0));
            if (plane.Raycast(ray, out float d)) { point = ray.GetPoint(d); return true; }
            return false;
        }
    }
}
