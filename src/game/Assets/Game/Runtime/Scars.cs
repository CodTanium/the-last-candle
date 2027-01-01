using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>
    /// What a fight does to the ground, and it stays: cracked and sunken slabs with stones pushed out of the hole (stone), a crater (sand), torn earth, split ice, dented plates (metal).
    /// Two blows on one spot make the hole deeper instead of a second one. Kept per map in the save. One picture is a box that is painted on the floor inside it (Shaders/Scar.shader); the stones are plain copies without colliders,
    /// so nobody trips over them, and they are only laid where the floor is free and flat. All scars of a map are a handful of draw calls. Never in a protected zone.
    /// </summary>
    public sealed class Scars : MonoBehaviour
    {
        public enum Ground { Stone, Sand, Earth, Ice, Metal }
        public sealed class Scar { public Vector3 At, Up; public float R, Deep, Shown; public int Kind, Seed; public Matrix4x4[] Bits; public int[] Shape; }
        const int Most = 180; static readonly Dictionary<string, List<Scar>> _all = new Dictionary<string, List<Scar>>(); static Scars _i; public static int Made, Deeper, Kept;   // for the tests
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { _all.Clear(); _i = null; Made = Deeper = Kept = 0; }
        /// <summary>The map as the save knows it: the dungeon has another floor plan for every depth.</summary>
        static string Map { get { var s = SceneManager.GetActiveScene().name; return s.StartsWith("Dungeon") ? "D" + (HardRun.On ? 0 : CryptRoom.Depth) : s; } }
        static List<Scar> Here { get { var m = Map; return _all.TryGetValue(m, out var l) ? l : _all[m] = new List<Scar>(); } } public static int Count => Here.Count; public static IReadOnlyList<Scar> List => Here;

        static Ground KindAt(RaycastHit h) { var n = h.collider.name; switch (SceneManager.GetActiveScene().name) { case "Colosseum": return Ground.Sand; case "Jungle": return n.Contains("land") ? Ground.Earth : Ground.Stone; case "Submarine": return n.Contains("land") ? Ground.Earth : Ground.Metal; default: return Realm.Now.Key == "frost" && SceneManager.GetActiveScene().name.StartsWith("Dungeon") ? Ground.Ice : Realm.Now.Key == "elder" && SceneManager.GetActiveScene().name.StartsWith("Dungeon") ? Ground.Earth : Ground.Stone; } }

        /// <summary>A heavy blow lands here. size = as Strike.Ground: 0.7 a hard cut, 2 and more a great spell.</summary>
        public static void Hit(Vector3 pos, float size)
        {
            if (Pz.On || size < 0.5f) return; if (!Physics.Raycast(pos + Vector3.up, Vector3.down, out var h, 2.5f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore) || h.normal.y < 0.8f || h.collider.attachedRigidbody != null) return;
            if (WaterPool.Wading(h.point) || !UnityEngine.AI.NavMesh.SamplePosition(h.point, out var n, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) return;   // only floor that people walk on: not the top of a crate, not water
            float r = Mathf.Clamp(0.55f + size * 0.62f, 0.7f, 2.6f), deep = Mathf.Clamp01(0.28f + size * 0.2f); var list = Here;
            foreach (var s in list) { float d = (s.At - h.point).magnitude; if (d > Mathf.Max(s.R, r) * 0.62f) continue; s.Deep = Mathf.Min(1f, s.Deep + deep * 0.3f); s.R = Mathf.Min(2.8f, Mathf.Max(s.R, r) + 0.05f); s.Shown = 0f; Lay(s); Deeper++; Ensure(); _i._dirty = true; return; }
            if (list.Count >= Most) list.RemoveAt(0); var c = new Scar { At = h.point, Up = h.normal, R = r, Deep = deep, Kind = (int)KindAt(h), Seed = Random.Range(1, 9999) }; Lay(c); list.Add(c); Made++; Ensure(); _i._dirty = true;
        }

        /// <summary>Lays the loose stones round the hole. Each one looks for its own place: free of things, on the same floor, not in the air.</summary>
        static void Lay(Scar s)
        {
            var rng = new System.Random(s.Seed); float F() => (float)rng.NextDouble(); var kind = (Ground)s.Kind; int n = kind switch { Ground.Sand => 0, Ground.Metal => 2, Ground.Earth => 6, _ => 9 }; n = Mathf.RoundToInt(n * (0.5f + s.Deep) * Mathf.Clamp(s.R, 0.7f, 2.2f) * 0.9f); var bits = new List<Matrix4x4>(); var shape = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = F() * 6.2832f, d = s.R * (0.52f + 0.62f * Mathf.Sqrt(F())), big = i < 3 ? 1f : 0.55f, size = (0.13f + 0.17f * F()) * big * (0.7f + 0.5f * s.Deep) * (kind == Ground.Earth ? 0.7f : 1f); int form = i % 4; float yaw = F() * 360f, tilt = F() * 26f - 8f, roll = F() * 360f; var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var from = s.At + side * d + Vector3.up * 0.7f;
                if (!Physics.Raycast(from, Vector3.down, out var h, 1.4f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore) || h.normal.y < 0.85f || Mathf.Abs(h.point.y - s.At.y) > 0.16f || h.collider.attachedRigidbody != null || Physics.CheckSphere(h.point + Vector3.up * (size + 0.06f), size * 0.9f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore)) continue;
                var up = Quaternion.FromToRotation(Vector3.up, h.normal); bool slab = form >= 2; var q = up * Quaternion.AngleAxis(-a * Mathf.Rad2Deg + 90f, Vector3.up) * Quaternion.Euler(slab ? -14f - 22f * s.Deep * F() : tilt, slab ? F() * 30f - 15f : yaw, slab ? 0f : roll); var sc = slab ? new Vector3(size * 1.9f, size * 0.55f, size * 1.5f) : new Vector3(size, size * (0.65f + 0.3f * F()), size * (0.8f + 0.4f * F()));
                bits.Add(Matrix4x4.TRS(h.point + h.normal * (sc.y * (slab ? 0.55f : 0.32f)), q, sc)); shape.Add(form);
            }
            s.Bits = bits.ToArray(); s.Shape = shape.ToArray();
        }

        // ------------------------------------------------------------------ drawing
        static void Ensure() { if (_i == null) _i = new GameObject("Scars of battle").AddComponent<Scars>(); }
        /// <summary>A map opens: its old scars are there again.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Watch() { SceneManager.sceneLoaded -= Opened; SceneManager.sceneLoaded += Opened; }
        static void Opened(Scene s, LoadSceneMode m) { Ensure(); _i._wait = 3; }
        int _wait = 3; bool _dirty; Material _mat, _rock; Mesh _box; Mesh[] _forms; readonly List<Matrix4x4> _m = new List<Matrix4x4>(); readonly List<Vector4> _d = new List<Vector4>(); Matrix4x4[] _ma = new Matrix4x4[0]; MaterialPropertyBlock[] _pb; readonly List<Matrix4x4>[,] _stones = new List<Matrix4x4>[5, 4]; string _map = ""; MaterialPropertyBlock[] _tone; Vector3 _seen = new Vector3(0, -999, 0);
        static readonly int DataId = Shader.PropertyToID("_Scar"), BaseId = Shader.PropertyToID("_BaseColor");
        void Awake() { _mat = Resources.Load<Material>("Materials/FxScar"); _rock = Resources.Load<Material>("Materials/ScarStone"); _box = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); _forms = new[] { Rock(3), Rock(11), Rock(29, true), Rock(47, true) }; for (int k = 0; k < 5; k++) for (int f = 0; f < 4; f++) _stones[k, f] = new List<Matrix4x4>(); }
        void OnDestroy() { if (_i == this) _i = null; if (_forms != null) foreach (var f in _forms) Destroy(f); }
        /// <summary>Colour of the loose stones: the dungeon stone of this floor, or the kind of ground.</summary>
        static Color Tone(int k) { var st = Realm.Now.Stone; bool own = SceneManager.GetActiveScene().name.StartsWith("Dungeon") && st.maxColorComponent > 0.05f; return (Ground)k switch { Ground.Sand => new Color(0.62f, 0.47f, 0.3f), Ground.Earth => new Color(0.42f, 0.3f, 0.2f), Ground.Ice => new Color(1.3f, 1.6f, 1.9f), Ground.Metal => new Color(0.4f, 0.38f, 0.36f), _ => own ? Color.Lerp(new Color(0.95f, 0.93f, 0.95f), st, 0.3f) : SceneManager.GetActiveScene().name == "Jungle" ? new Color(1.1f, 1f, 0.8f) : new Color(0.95f, 0.93f, 0.95f) }; }

        void LateUpdate()
        {
            if (_mat == null || _rock == null) return; if (_wait > 0) { if (--_wait > 0) return; foreach (var s in Here) { if (s.Bits == null) Lay(s); s.Shown = 1f; } _dirty = true; }
            var list = Here; if (list.Count == 0 || Pz.On) return; bool grow = false; foreach (var s in list) if (s.Shown < 1f) { s.Shown = Mathf.Min(1f, s.Shown + Time.deltaTime * 7f); grow = true; }
            var pc = PlayerController.Instance; var eye = pc != null ? pc.transform.position : Vector3.zero; if (_dirty || grow || (eye - _seen).sqrMagnitude > 9f || _map != Map) Build(list, eye); if (_m.Count > 0) { var rp = new RenderParams(_mat) { matProps = _pb[0], worldBounds = new Bounds(eye, Vector3.one * 90f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; Graphics.RenderMeshInstanced(rp, _box, 0, _ma, _m.Count); }
            for (int k = 0; k < 5; k++) for (int f = 0; f < 4; f++) if (_stones[k, f].Count > 0) Graphics.RenderMeshInstanced(new RenderParams(_rock) { matProps = _tone[k], worldBounds = new Bounds(eye, Vector3.one * 90f), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, renderingLayerMask = 1u }, _forms[f], 0, _stones[k, f]);
        }
        void Build(List<Scar> list, Vector3 eye)
        {
            _dirty = false; _seen = eye; _map = Map; _m.Clear(); _d.Clear(); for (int k = 0; k < 5; k++) for (int f = 0; f < 4; f++) _stones[k, f].Clear(); _tone ??= new MaterialPropertyBlock[5]; for (int k = 0; k < 5; k++) { _tone[k] ??= new MaterialPropertyBlock(); _tone[k].SetColor(BaseId, Tone(k)); }
            foreach (var s in list) { if ((s.At - eye).sqrMagnitude > 45f * 45f) continue; _m.Add(Matrix4x4.TRS(s.At, Quaternion.FromToRotation(Vector3.up, s.Up) * Quaternion.Euler(0, s.Seed * 37 % 360, 0), new Vector3(s.R * 2f, 0.34f, s.R * 2f))); _d.Add(new Vector4(s.Kind, s.Deep * Mathf.Lerp(0.35f, 1f, s.Shown), s.Seed * 0.137f, s.R)); if (s.Bits != null && s.Shown > 0.5f) for (int i = 0; i < s.Bits.Length; i++) _stones[s.Kind, s.Shape[i]].Add(s.Bits[i]); }
            _pb ??= new[] { new MaterialPropertyBlock() }; if (_ma.Length < Most) _ma = new Matrix4x4[Most]; _m.CopyTo(_ma); var arr = new Vector4[Most]; _d.CopyTo(arr); _pb[0].SetVectorArray(DataId, arr);
        }
        /// <summary>A broken stone with flat faces; flat = a piece of a slab.</summary>
        static Mesh Rock(int seed, bool flat = false)
        {
            var rng = new System.Random(seed); float F() => (float)rng.NextDouble(); int n = flat ? 6 : 7; var top = new Vector3[n]; var low = new Vector3[n]; for (int i = 0; i < n; i++) { float a = (i + F() * 0.6f) / n * 6.2832f, r = 0.62f + 0.38f * F(); low[i] = new Vector3(Mathf.Cos(a) * r, -0.5f, Mathf.Sin(a) * r); top[i] = new Vector3(Mathf.Cos(a) * r * (flat ? 0.93f : 0.66f), (flat ? 0.5f : 0.18f + 0.3f * F()), Mathf.Sin(a) * r * (flat ? 0.93f : 0.66f)); }
            var v = new List<Vector3>(); var t = new List<int>(); void Tri(Vector3 a, Vector3 b, Vector3 c) { t.Add(v.Count); v.Add(a); t.Add(v.Count); v.Add(b); t.Add(v.Count); v.Add(c); } var peak = new Vector3(F() * 0.2f - 0.1f, flat ? 0.5f : 0.62f, F() * 0.2f - 0.1f); for (int i = 0; i < n; i++) { int j = (i + 1) % n; Tri(low[i], top[i], low[j]); Tri(top[i], top[j], low[j]); Tri(top[i], peak, top[j]); }
            var u = new List<Vector2>(); for (int i = 0; i < v.Count; i += 3) { var nn = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized; var ax = Vector3.Cross(nn, Mathf.Abs(nn.y) > 0.7f ? Vector3.right : Vector3.up).normalized; var ay = Vector3.Cross(ax, nn); for (int j = 0; j < 3; j++) u.Add(new Vector2(Vector3.Dot(v[i + j], ax), Vector3.Dot(v[i + j], ay)) * 0.45f + new Vector2(seed * 0.13f, i * 0.07f)); }
            var m = new Mesh { name = "broken stone", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetTriangles(t, 0); m.SetUVs(0, u); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        // ------------------------------------------------------------------ save lines:  gs|map|kind|x|y|z|radius|deep|seed
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture; static string N(float v) => v.ToString("0.##", Inv);
        public static IEnumerable<string> Lines() { foreach (var kv in _all) { int from = Mathf.Max(0, kv.Value.Count - 60); for (int i = from; i < kv.Value.Count; i++) { var s = kv.Value[i]; yield return $"gs|{kv.Key}|{s.Kind}|{N(s.At.x)}|{N(s.At.y)}|{N(s.At.z)}|{N(s.R)}|{N(s.Deep)}|{s.Seed}|{N(s.Up.x)}|{N(s.Up.z)}"; } } }
        public static void Load(IEnumerable<string> lines)
        {
            _all.Clear(); foreach (var l in lines) { if (!l.StartsWith("gs|")) continue; var p = l.Split('|'); if (p.Length < 11) continue; float F(int i) => float.TryParse(p[i], NumberStyles.Float, Inv, out var v) && !float.IsNaN(v) ? v : 0f; if (!int.TryParse(p[2], out var k) || !int.TryParse(p[8], out var seed)) continue; if (!_all.TryGetValue(p[1], out var list)) _all[p[1]] = list = new List<Scar>(); if (list.Count >= Most) continue; float ux = F(9), uz = F(10); list.Add(new Scar { Kind = Mathf.Clamp(k, 0, 4), At = new Vector3(F(3), F(4), F(5)), R = Mathf.Clamp(F(6), 0.5f, 3f), Deep = Mathf.Clamp01(F(7)), Seed = Mathf.Abs(seed), Up = new Vector3(ux, Mathf.Sqrt(Mathf.Max(0.3f, 1f - ux * ux - uz * uz)), uz).normalized, Shown = 1f }); Kept++; }
            if (_i != null) { _i._wait = 3; _i._dirty = true; }
        }
    }
}
