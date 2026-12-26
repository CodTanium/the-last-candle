using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>
    /// A house to walk into: basement, ground floor, 2nd and 3rd floor in one place, joined by real stairs (built by Editor/HouseBuilder.cs).
    /// While the hero is inside, everything above their floor and the walls on the camera's side step out of the picture; in the basement the whole
    /// outside world does. From outside, the top of a house that stands between the camera and the hero steps aside too.
    /// </summary>
    public sealed class House : MonoBehaviour
    {
        [System.Serializable] public sealed class Level { public GameObject In, Folk; public Renderer[] Walls; public Vector3[] Out; public Renderer[] Floor; public Collider[] Solid; public Vector3[] SolidOut; }
        public string Title = ""; public Vector2 Size = new Vector2(8, 12); public float Foot = 0.3f; public const float Storey = 3f; public Level[] Levels = new Level[0]; public Renderer[] Roof = new Renderer[0], Leaves = new Renderer[0]; public GameObject Smoke;
        public static readonly List<House> All = new List<House>(); public static House Now { get; private set; } public static int Floor { get; private set; }
        /// <summary>-1 basement, 0 ground floor, 1 and 2 above; -9 nobody inside, -8 somebody close to the door, -7 the top is out of the picture.</summary>
        public int State { get; private set; } = -99;
        static readonly List<Renderer> _world = new List<Renderer>(); static bool _under;
        void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); if (Now == this) { Now = null; World(true); } }
        void Start() => Apply(-9);

        /// <summary>Is this place inside the walls? (any floor)</summary>
        public bool Holds(Vector3 p, float grow = 0f) { var l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < Size.x / 2 + grow && Mathf.Abs(l.z) < Size.y / 2 + grow && l.y < Foot + 3 * Storey; }
        public int FloorOf(Vector3 p) => Mathf.Clamp(Mathf.FloorToInt((transform.InverseTransformPoint(p).y - Foot + 1.2f) / Storey), -1, 2);
        /// <summary>A spot on a floor, in house measures (x to the right of the door side, z towards the door).</summary>
        public Vector3 Spot(int floor, float x, float z) => transform.TransformPoint(new Vector3(x, Foot + floor * Storey, z));

        void LateUpdate()
        {
            var pc = PlayerController.Instance; var cam = Camera.main; if (pc == null || cam == null) return; var p = pc.transform.position; int s;
            if (Holds(p, Now == this ? 0.1f : -0.1f)) { s = FloorOf(p); if (Now != this || Floor != s) { if (Now != this && Title != "" && s == 0) Hud.Toast(Title); Now = this; Floor = s; World(s >= 0); } }
            else { if (Now == this) { Now = null; World(true); } float d = (p - transform.position).WithY(0).magnitude; s = d > 34f ? -9 : Between(cam.transform.position, p) ? -7 : d < 15f ? -8 : -9; }
            if (s != State && !(_under && Now != this)) Apply(s);
        }

        bool Between(Vector3 cam, Vector3 hero)
        {   // the line from the camera to the hero (and a little to both sides) against the box of the house
            var side = Vector3.Cross(Vector3.up, (hero - cam).WithY(0)).normalized * 3f; for (int i = -1; i <= 1; i++) { var a = transform.InverseTransformPoint(cam + side * i); var b = transform.InverseTransformPoint(hero + Vector3.up); var box = new Bounds(new Vector3(0, 6.5f, 0), new Vector3(Size.x + 2.5f, 13f, Size.y + 2.5f)); if (box.Contains(a)) return true; if (box.IntersectRay(new Ray(a, (b - a).normalized), out float d) && d < (b - a).magnitude - 0.5f) return true; } return false;
        }

        static void Show(Renderer r, bool on, bool shade) { if (r == null) return; r.forceRenderingOff = !on && !shade; r.shadowCastingMode = on || !shade ? ShadowCastingMode.TwoSided : ShadowCastingMode.ShadowsOnly; }
        void Apply(int s)
        {
            State = s; bool inside = s >= -1; var to = -CameraRig.Forward; int top = inside ? s : s == -7 ? 0 : 2; bool under = s == -1;
            for (int i = 0; i < Levels.Length; i++)
            {
                int k = i - 1; var l = Levels[i]; bool see = k <= top && !(under && k > s); l.In.SetActive(inside ? k == s || k == s - 1 : (s == -8 || s == -7) && k == 0); l.Folk.SetActive(inside && k == s);
                for (int j = 0; j < l.Walls.Length; j++) { bool front = inside && k == s && Vector3.Dot(transform.TransformDirection(l.Out[j]), to) > 0.12f; Show(l.Walls[j], see && !front && (k >= 0 || s > -9), !under && k >= 0); }
                foreach (var r in l.Floor) Show(r, see && (k >= 0 || s > -9), !under && k >= 0);
                // what cannot be seen must not catch the click either
                for (int j = 0; j < l.Solid.Length; j++) { bool front = l.SolidOut[j] != Vector3.zero && Vector3.Dot(transform.TransformDirection(l.SolidOut[j]), to) > 0.12f; l.Solid[j].gameObject.layer = l.SolidOut[j].y > 0.5f || inside && (k > s || front && k == s) ? 2 : 0; }
            }
            foreach (var r in Roof) Show(r, !inside && s != -7, !under); foreach (var r in Leaves) Show(r, !inside, !under); if (Smoke != null) Smoke.SetActive(!inside && s != -7);
        }

        /// <summary>Under the ground there is no village: hide all that is not in this basement, put out the sun, show black behind it.</summary>
        static void World(bool on)
        {
            if (on != _under) return; _under = !on; var cam = Camera.main; var sun = Village.Current != null ? Village.Current.Sun : null; if (sun != null) sun.enabled = on; global::TypeO.Meadow.Off = !on; if (cam != null) { cam.clearFlags = on ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.008f, 0.007f, 0.008f); }
            if (on) { foreach (var r in _world) if (r != null) r.forceRenderingOff = false; _world.Clear(); return; }
            var pc = PlayerController.Instance.transform; foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (!r.forceRenderingOff && !r.transform.IsChildOf(pc) && r.GetComponentInParent<House>() != Now) { r.forceRenderingOff = true; _world.Add(r); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { All.Clear(); _world.Clear(); _under = false; Now = null; global::TypeO.Meadow.Off = false; }
    }
}
