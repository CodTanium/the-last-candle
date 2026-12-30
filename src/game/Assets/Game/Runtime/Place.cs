using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Something on the map to click or to use with E: beds and workplaces of the farm, landing places of the airship. The hero walks there first. Box = its size, standing on the ground.</summary>
    public abstract class Place : MonoBehaviour
    {
        public Vector3 Box = new Vector3(2f, 1f, 2f); public float Reach = 1.5f; public static readonly List<Place> All = new List<Place>(); protected virtual void OnEnable() => All.Add(this); protected virtual void OnDisable() => All.Remove(this);
        public abstract string Prompt { get; } /// <summary>E: the next thing at once.</summary>
        public abstract void Use(); /// <summary>A click: may open a window first.</summary>
        public virtual void Clicked() => Use(); public virtual bool Active => true;
        /// <summary>Metres from the edge of the box to the hero, on the ground.</summary>
        public float Gap(Vector3 p) { var l = transform.InverseTransformPoint(p); return Mathf.Abs(l.y) > 2.5f ? 99f : new Vector2(Mathf.Max(0f, Mathf.Abs(l.x) - Box.x / 2f), Mathf.Max(0f, Mathf.Abs(l.z) - Box.z / 2f)).magnitude; }
        public bool Near { get { var pc = PlayerController.Instance; return pc != null && Active && Gap(pc.transform.position) < Reach; } } public bool Deep(Vector3 p) => Gap(p) < Reach * 0.55f;
        /// <summary>Where the hero stands to use it: at the edge, on their own side.</summary>
        public virtual Vector3 Stand(Vector3 from) { var l = transform.InverseTransformPoint(from); float x = Mathf.Clamp(l.x, -Box.x / 2f, Box.x / 2f), z = Mathf.Clamp(l.z, -Box.z / 2f, Box.z / 2f); var e = new Vector3(x, 0, z); var d = new Vector3(l.x, 0, l.z) - e; if (d.sqrMagnitude < 0.01f) return from; return transform.TransformPoint(e + d.normalized * 0.55f); }
        static int _frame = -1; static Place _near;
        public static Place Nearest { get { if (_frame == Time.frameCount) return _near; _frame = Time.frameCount; _near = null; var pc = PlayerController.Instance; if (pc == null) return null; float best = 99f; var p = pc.transform.position; foreach (var a in All) { if (!a.Active) continue; float g = a.Gap(p); if (g >= a.Reach) continue; var c = (a.transform.position - p).WithY(0).magnitude; if (g * 4f + c < best) { best = g * 4f + c; _near = a; } } if (_near != null) foreach (var n in Npc.All) if ((n.transform.position - p).WithY(0).magnitude < Mathf.Min(1.5f, _near.Gap(p) + 0.6f)) { _near = null; break; } return _near; } }
        public static Place Under(Ray ray, Vector3 hero)
        {
            Place best = null; float at = 1e9f; foreach (var a in All) { if (!a.Active || (a.transform.position - hero).sqrMagnitude > 900f) continue; var r = new Ray(a.transform.InverseTransformPoint(ray.origin), a.transform.InverseTransformDirection(ray.direction)); if (new Bounds(Vector3.up * a.Box.y / 2f, a.Box).IntersectRay(r, out float d) && d < at) { at = d; best = a; } } return best;
        }
        protected virtual void Update() { if (!Near || Hud.PanelOpen || PauseMenu.Open || Title.Open || Npc.Talking != null || Remnant.Open != null || FarmWork.On || Flight.On || Nearest != this) return; var kb = UnityEngine.InputSystem.Keyboard.current; if ((kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use) Use(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { All.Clear(); _near = null; _frame = -1; }
    }
}
