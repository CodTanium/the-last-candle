using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Effect objects are used again, not made and thrown away (making 40 objects a blow was the stutter in big fights).
    /// Share = how rich the next effect may be: 1 in a calm moment, down to 0.3 when many effects start at once or the game runs slower than 75 fps.
    /// </summary>
    public static class FxPool
    {
        static Transform _root; static readonly Stack<FxDrive> _drives = new Stack<FxDrive>(); static readonly Stack<FlashQuad> _flashes = new Stack<FlashQuad>(); static readonly List<Chip> _chips = new List<Chip>(); static int _chip; static Mesh _quad;
        const int MaxChips = 36; public static int Made, Reused;   // for the tests
        static float _busy, _busyAt, _frame = 0.01f; static int _tick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() { _drives.Clear(); _flashes.Clear(); _chips.Clear(); _chip = Made = Reused = 0; _busy = 0f; _root = null; }
        static Transform Root { get { if (_root == null) { var g = new GameObject("Effects (used again)"); Object.DontDestroyOnLoad(g); _root = g.transform; } return _root; } }
        public static Mesh Quad => _quad != null ? _quad : _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        /// <summary>Asks for a share and counts as one effect of this size. Fades back to calm within half a second.</summary>
        public static float Share(float cost = 1f)
        {
            float now = Time.unscaledTime; _busy = Mathf.Max(0f, _busy - (now - _busyAt) * 24f); _busyAt = now; if (Time.frameCount != _tick) { _tick = Time.frameCount; _frame = Mathf.Lerp(_frame, Mathf.Min(0.05f, Time.unscaledDeltaTime), 0.08f); }
            float s = 1f / (1f + 0.16f * _busy); if (_frame > 1f / 75f) s *= Mathf.Clamp(1f / 75f / _frame, 0.5f, 1f); _busy = Mathf.Min(16f, _busy + cost); return Mathf.Max(0.3f, s);
        }

        public static FxDrive Drive(string name, Mesh mesh, Material mat)
        {
            FxDrive d = null; while (d == null && _drives.Count > 0) d = _drives.Pop();
            if (d == null) { Made++; var g = new GameObject(name); d = g.AddComponent<FxDrive>(); d.Filter = g.AddComponent<MeshFilter>(); d.Body = g.AddComponent<MeshRenderer>(); d.Body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d.Pooled = true; d.transform.SetParent(Root, false); } else { Reused++; d.gameObject.name = name; d.gameObject.SetActive(true); }
            d.Filter.sharedMesh = mesh; if (d.Body.sharedMaterials.Length > 1) d.Body.sharedMaterials = new[] { mat }; else d.Body.sharedMaterial = mat; return d;
        }
        public static void Back(FxDrive d) { d.gameObject.SetActive(false); d.transform.SetParent(Root, false); _drives.Push(d); }

        public static FlashQuad Flash(Vector3 pos, Material mat)
        {
            FlashQuad f = null; while (f == null && _flashes.Count > 0) f = _flashes.Pop();
            if (f == null) { Made++; var g = new GameObject("flash"); g.AddComponent<MeshFilter>().sharedMesh = Quad; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; f = g.AddComponent<FlashQuad>(); f.Body = r; g.transform.SetParent(Root, false); } else { Reused++; f.gameObject.SetActive(true); }
            f.transform.position = pos; f.Body.sharedMaterial = mat; return f;
        }
        public static void Back(FlashQuad f) { f.gameObject.SetActive(false); _flashes.Push(f); }

        /// <summary>A flying piece of stone. There are never more than 36: the oldest one is thrown again.</summary>
        public static Chip Stone()
        {
            _chips.RemoveAll(c => c == null);
            if (_chips.Count < MaxChips) { foreach (var c in _chips) if (!c.gameObject.activeSelf) { Reused++; c.gameObject.SetActive(true); return c; } Made++; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "chip"; g.layer = Physical.DebrisLayer; g.transform.SetParent(Root, false); var n = g.AddComponent<Chip>(); n.Rb = g.AddComponent<Rigidbody>(); n.Rb.mass = 0.2f; n.Body = g.GetComponent<MeshRenderer>(); _chips.Add(n); return n; }
            Reused++; _chip = (_chip + 1) % _chips.Count; var o = _chips[_chip]; o.gameObject.SetActive(true); return o;
        }

        /// <summary>Loads and shows every kind of effect once, as small as a grain of dust in front of the camera, so the first real blow does not wait for it.</summary>
        public static void Warm()
        {
            var cam = Camera.main; if (cam == null) return; var at = cam.transform.position + cam.transform.forward * 4f; Strike.Warm(at); FlashLight.At(at, Color.black, 0.001f, 0.1f, 0.05f);
            foreach (var n in new[] { "tktk/ToonHit", "v16/Aura01", "basic/Simple_Turbulence_Fireworks" }) Efk.Load(n);
        }
    }
}
