using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The map of this area, always small in the corner; the big one is a page of the Atlas (M). Halls are drawn from their floor plan, every other map from the ground one can walk on (the NavMesh),
    /// so a new place has a map without any work. It is uncovered as the hero walks; the village is known from the start. Where floors lie above each other, the one the hero stands on is shown.
    /// </summary>
    public sealed class DungeonMap : MonoBehaviour
    {
        public List<Rect> Floors = new List<Rect>(), Holes = new List<Rect>(), Water = new List<Rect>(); const int Pad = 4, Deep = 4; public static DungeonMap Current { get; private set; }
        float _px = 2f; Rect _all; Texture2D _tex; Color32[] _col; byte[] _kind; bool[] _seen; float[] _high; float[] _level; int _w, _h, _ground, _found; float _next, _at = -999f; bool _dirty; public static float Explored { get; private set; } public Rect All => _all;
        static readonly Dictionary<string, bool[]> _memory = new Dictionary<string, bool[]>();   // what was seen, as long as the game runs
        void Awake() => Current = this; void OnDestroy() { if (Current == this) Current = null; if (_tex != null) Destroy(_tex); if (_view.Tex != null) Destroy(_view.Tex); if (_large.Tex != null) Destroy(_large.Tex); }

        void Start()
        {
            bool nav = Floors.Count == 0; NavMeshTriangulation tri = default; if (nav) { tri = NavMesh.CalculateTriangulation(); if (tri.vertices.Length == 0) { enabled = false; return; } var a = tri.vertices[0]; _all = Rect.MinMaxRect(a.x, a.z, a.x, a.z); foreach (var v in tri.vertices) _all = Rect.MinMaxRect(Mathf.Min(_all.xMin, v.x), Mathf.Min(_all.yMin, v.z), Mathf.Max(_all.xMax, v.x), Mathf.Max(_all.yMax, v.z)); }
            else { _all = Floors[0]; foreach (var f in Floors) _all = Rect.MinMaxRect(Mathf.Min(_all.xMin, f.xMin), Mathf.Min(_all.yMin, f.yMin), Mathf.Max(_all.xMax, f.xMax), Mathf.Max(_all.yMax, f.yMax)); }
            _all = Rect.MinMaxRect(_all.xMin - Pad, _all.yMin - Pad, _all.xMax + Pad, _all.yMax + Pad); _px = Mathf.Min(2f, 640f / Mathf.Max(_all.width, _all.height));
            _w = Mathf.CeilToInt(_all.width * _px); _h = Mathf.CeilToInt(_all.height * _px); _kind = new byte[_w * _h]; _col = new Color32[_w * _h]; _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            if (nav) Layers(tri); else { void Fill(List<Rect> rs, byte k) { foreach (var r in rs) for (int y = Y(r.yMin); y < Y(r.yMax); y++) for (int x = X(r.xMin); x < X(r.xMax); x++) if (k == 1 || _kind[y * _w + x] != 0) _kind[y * _w + x] = k; } Fill(Floors, 1); Fill(Water, 2); Fill(Holes, 3); }
            var key = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + CryptRoom.Depth; if (!_memory.TryGetValue(key, out _seen) || _seen.Length != _w * _h) _memory[key] = _seen = new bool[_w * _h]; if (Village.Current != null) for (int i = 0; i < _seen.Length; i++) _seen[i] = true;
            for (int i = 0; i < _kind.Length; i++) if (_kind[i] != 0) { _ground++; if (_seen[i]) _found++; } float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f; for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++) if (_kind[y * _w + x] != 0) { float wx = _all.xMin + x / _px, wz = _all.yMin + y / _px, a = (wx - wz) * Q, b = (wx + wz) * Q; a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); b0 = Mathf.Min(b0, b); b1 = Mathf.Max(b1, b); } _turned = Rect.MinMaxRect(a0, b0, a1, b1);
            Pick(0f); Colour(0, 0, _w, _h); Done();
        }
        /// <summary>Another floor or a new run: forget what was seen.</summary>
        public static void Forget() => _memory.Clear();

        /// <summary>Every triangle of the walkable ground into the picture; up to four floors above each other.</summary>
        void Layers(NavMeshTriangulation t)
        {
            _high = new float[_w * _h * Deep]; for (int i = 0; i < _high.Length; i++) _high[i] = float.NaN; _level = new float[_w * _h];
            for (int i = 0; i + 2 < t.indices.Length; i += 3)
            {
                Vector3 a = t.vertices[t.indices[i]], b = t.vertices[t.indices[i + 1]], c = t.vertices[t.indices[i + 2]]; float ax = (a.x - _all.xMin) * _px, ay = (a.z - _all.yMin) * _px, bx = (b.x - _all.xMin) * _px, by = (b.z - _all.yMin) * _px, cx = (c.x - _all.xMin) * _px, cy = (c.z - _all.yMin) * _px; float det = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (Mathf.Abs(det) < 1e-4f) continue;
                int x0 = Mathf.Max(0, (int)Mathf.Min(ax, Mathf.Min(bx, cx))), x1 = Mathf.Min(_w - 1, (int)Mathf.Max(ax, Mathf.Max(bx, cx)) + 1), y0 = Mathf.Max(0, (int)Mathf.Min(ay, Mathf.Min(by, cy))), y1 = Mathf.Min(_h - 1, (int)Mathf.Max(ay, Mathf.Max(by, cy)) + 1);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay, u = (px * (cy - ay) - (cx - ax) * py) / det, v = ((bx - ax) * py - px * (by - ay)) / det; if (u < -0.02f || v < -0.02f || u + v > 1.02f) continue; float high = a.y + (b.y - a.y) * u + (c.y - a.y) * v; int o = (y * _w + x) * Deep;
                    for (int k = 0; k < Deep; k++) { if (float.IsNaN(_high[o + k])) { _high[o + k] = high; break; } if (Mathf.Abs(_high[o + k] - high) < 1.8f) break; } _kind[y * _w + x] = 1;
                }
            }
        }
        /// <summary>Of every spot, the floor nearest to the hero's feet.</summary>
        void Pick(float y) { _at = y; if (_high == null) return; for (int i = 0; i < _level.Length; i++) { if (_kind[i] == 0) continue; float best = _high[i * Deep]; for (int k = 1; k < Deep; k++) { float h = _high[i * Deep + k]; if (float.IsNaN(h)) break; if (Mathf.Abs(h - y) < Mathf.Abs(best - y)) best = h; } _level[i] = best; } }

        int X(float x) => Mathf.Clamp((int)((x - _all.xMin) * _px), 0, _w); int Y(float z) => Mathf.Clamp((int)((z - _all.yMin) * _px), 0, _h);
        void Colour(int x0, int y0, int x1, int y1)
        {
            x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(_w, x1); y1 = Mathf.Min(_h, y1);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            {
                int i = y * _w + x; byte k = _kind[i]; if (!_seen[i] || k == 0) { _col[i] = default; continue; } bool edge = x == 0 || y == 0 || x == _w - 1 || y == _h - 1 || _kind[i - 1] == 0 || _kind[i + 1] == 0 || _kind[i - _w] == 0 || _kind[i + _w] == 0; bool step = !edge && _level != null && (Mathf.Abs(_level[i] - _level[i - 1]) > 1.2f || Mathf.Abs(_level[i] - _level[i - _w]) > 1.2f);
                if (edge) { _col[i] = new Color32(214, 186, 130, 235); continue; } if (step) { _col[i] = new Color32(168, 142, 98, 200); continue; } if (k == 2) { _col[i] = new Color32(38, 92, 104, 170); continue; } if (k == 3) { _col[i] = new Color32(120, 34, 16, 170); continue; }
                float off = _level != null ? Mathf.Clamp((_level[i] - _at) / 14f, -1f, 1f) : 0f; _col[i] = new Color32((byte)(70 + 34 * off), (byte)(62 + 30 * off), (byte)(52 + 30 * off), 165);   // higher ground is lighter
            }
        }
        void Done() { Explored = _ground > 0 ? _found / (float)_ground : 0f; _tex.SetPixels32(_col); _tex.Apply(false); _dirty = true; }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || Time.time < _next) return; _next = Time.time + 0.2f; var p = pc.transform.position; bool all = false; if (_high != null && Mathf.Abs(p.y - _at) > 1.4f) { Pick(p.y); all = true; }
            int cx = X(p.x), cy = Y(p.z), r = (int)(13f * _px), fresh = 0; for (int y = Mathf.Max(0, cy - r); y < Mathf.Min(_h, cy + r); y++) for (int x = Mathf.Max(0, cx - r); x < Mathf.Min(_w, cx + r); x++) { int i = y * _w + x; if (_seen[i] || (x - cx) * (x - cx) + (y - cy) * (y - cy) >= r * r) continue; _seen[i] = true; fresh++; if (_kind[i] != 0) _found++; }
            if (all) Colour(0, 0, _w, _h); else if (fresh > 0) Colour(cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1); if (all || fresh > 0) Done();
        }
        public bool Seen(Vector3 p) => _seen != null && _seen[Mathf.Clamp(Y(p.z), 0, _h - 1) * _w + Mathf.Clamp(X(p.x), 0, _w - 1)];

        // ---------------------------------------------------------------- drawing
        sealed class Turned { public Texture2D Tex; public Color32[] P; public float At = -1f, Zoom; public Vector3 Mid; }
        readonly Turned _view = new Turned(), _large = new Turned(); const float Q = 0.70710678f;
        /// <summary>The same angle as the camera: up on the map = up on the screen. The picture is turned here, because the GUI cannot clip a turned one.</summary>
        void Turn(Turned v, Vector3 mid, float z, float w, float h, int W)
        {
            int H = Mathf.RoundToInt(W * h / w); if (v.Tex == null || v.Tex.height != H || v.Tex.width != W) { if (v.Tex != null) Destroy(v.Tex); v.Tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; v.P = new Color32[W * H]; v.At = -1f; }
            bool moved = v.Zoom != z || (v.Mid - mid).sqrMagnitude > 0.02f; if (!moved && !(_dirty && v == _view) && v.At > 0f && Time.unscaledTime < v.At + 0.4f || Time.unscaledTime < v.At + 0.04f && v.At > 0f && v.Zoom == z && v == _view) return; if (v == _view) _dirty = false; v.At = Time.unscaledTime; v.Zoom = z; v.Mid = mid; float k = w / W / z * Q;
            for (int y = 0; y < H; y++) { float b = (y - H * 0.5f) * k; float a0 = -W * 0.5f * k; for (int x = 0; x < W; x++) { float a = a0 + x * k; int sx = (int)((mid.x + a + b - _all.xMin) * _px), sy = (int)((mid.z - a + b - _all.yMin) * _px); v.P[y * W + x] = sx < 0 || sy < 0 || sx >= _w || sy >= _h ? default : _col[sy * _w + sx]; } }
            v.Tex.SetPixels32(v.P); v.Tex.Apply(false);
        }
        /// <summary>World to a point of the picture.</summary>
        public static Vector2 Spot(Vector3 p, Vector3 mid, float z, Rect r) { float dx = (p.x - mid.x) * z, dz = (p.z - mid.z) * z; return new Vector2(r.width / 2 + (dx - dz) * Q, r.height / 2 - (dx + dz) * Q); }
        public static Vector3 Back(Vector2 m, Vector3 mid, float z, Rect r) { float a = (m.x - r.width / 2) / z, b = -(m.y - r.height / 2) / z; return new Vector3(mid.x + (a + b) * Q, mid.y, mid.z + (b - a) * Q); }
        /// <summary>The zoom that shows the whole map in this rectangle, and its middle.</summary>
        public float Whole(Rect r) => Mathf.Min(r.width / Mathf.Max(1f, _turned.width), r.height / Mathf.Max(1f, _turned.height)) * 0.94f; public Vector3 Middle => new Vector3((_turned.center.x + _turned.center.y) * Q, 0f, (_turned.center.y - _turned.center.x) * Q); Rect _turned;

        static void Dot(Vector2 m, Color c, float s) { GUI.color = new Color(0f, 0f, 0f, 0.75f * c.a); GUI.DrawTexture(new Rect(m.x - s / 2 - 1, m.y - s / 2 - 1, s + 2, s + 2), Texture2D.whiteTexture); GUI.color = c; GUI.DrawTexture(new Rect(m.x - s / 2, m.y - s / 2, s, s), Texture2D.whiteTexture); }
        static GUIStyle _sign;
        static void Sign(Vector2 m, string t, Color c, int size) { _sign ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, font = Resources.Load<Font>("UI/Fonts/PirataOne-Regular"), clipping = TextClipping.Overflow }; _sign.fontSize = size; GUI.color = Color.white; _sign.normal.textColor = c; UiText.Label(new Rect(m.x - 20, m.y - 20, 40, 40), t, _sign); }

        /// <summary>The whole picture in r: ground, road to the goal, gates, stones, people, monsters, the hero. Works for the corner and for the big page.</summary>
        public void Paint(Rect r, Vector3 mid, float z, bool big)
        {
            if (_tex == null) return; var pc = PlayerController.Instance; if (pc == null) return; var hero = pc.transform.position; var old = GUI.color; GUI.BeginGroup(r); var box = new Rect(0, 0, r.width, r.height); var v = big ? _large : _view; Turn(v, mid, z, r.width, r.height, big ? 560 : 200); GUI.color = Color.white; GUI.DrawTexture(box, v.Tex); Vector2 M(Vector3 p) => Spot(p, mid, z, r); bool In(Vector2 m) => m.x > 0 && m.y > 0 && m.x < r.width && m.y < r.height;
            // the road: a line of small gold points
            var road = Guide.Road; if (road.Count > 1) { float gap = big ? 9f : 7f, left = 0f; for (int i = 1; i < road.Count; i++) { var a = M(i == 1 ? hero : road[i - 1]); var b = M(road[i]); float len = (b - a).magnitude; for (float s = left; s < len; s += gap) { var m = Vector2.Lerp(a, b, s / len); if (In(m)) { GUI.color = new Color(1f, 0.85f, 0.4f, 0.85f); GUI.DrawTexture(new Rect(m.x - 1.2f, m.y - 1.2f, 2.4f, 2.4f), Texture2D.whiteTexture); } } left = Mathf.Max(0f, (Mathf.Ceil((len - left) / gap) * gap + left) - len); } }
            foreach (var g in WorldGate.All) if (Seen(g.transform.position)) Dot(M(g.transform.position), g.Scene == "" ? new Color(0.5f, 0.45f, 0.6f) : new Color(0.75f, 0.4f, 1f), big ? 9f : 7f); foreach (var g in CandlePortal.All) if (Seen(g.transform.position)) Dot(M(g.transform.position), g.Lit ? new Color(0.75f, 0.4f, 1f) : new Color(0.45f, 0.35f, 0.55f), big ? 9f : 7f); foreach (var d in Curio.All) if (d.Kind == "door" && Seen(d.transform.position)) Dot(M(d.transform.position), new Color(0.75f, 0.4f, 1f), big ? 9f : 7f);
            if (DungeonRun.Current != null && DungeonRun.Current.Gate != null && Seen(DungeonRun.Current.Gate.transform.position)) Dot(M(DungeonRun.Current.Gate.transform.position), DungeonRun.Current.Gate.Open ? new Color(0.3f, 0.95f, 1f) : new Color(0.75f, 0.2f, 1f), 9f);
            foreach (var s in Ways.All) if (s.Lit || Seen(s.At)) { float q = s.Big ? big ? 13f : 10f : big ? 8f : 6f; Diamond(M(s.At), q, s.Big ? new Color(0.3f, 0.7f, 1f, s.Lit ? 1f : 0.45f) : new Color(1f, 0.78f, 0.35f, s.Lit ? 1f : 0.4f)); }
            foreach (var rz in RoomZone.All) { if (rz.Guardian != null && Seen(rz.Guardian.transform.position)) Dot(M(rz.Guardian.transform.position), new Color(1f, 0.25f, 0.1f), 9f); foreach (var e in rz.Alive) if (e != null && (e.transform.position - hero).sqrMagnitude < 260f) Dot(M(e.transform.position), new Color(0.9f, 0.2f, 0.15f, 0.9f), big ? 4f : 3.5f); }
            var log = QuestBook.Log; foreach (var n in Npc.All) { if (!Seen(n.transform.position)) continue; var m = M(n.transform.position); if (!In(m)) continue; if (log?.TurnInAt(n.Id) != null) Sign(m, "?", new Color(0.55f, 1f, 0.6f), big ? 26 : 22); else if (log?.OfferFrom(n.Id) != null) Sign(m, "!", new Color(1f, 0.82f, 0.25f), big ? 26 : 22); else if (n.Merchant != "" || big) Dot(m, n.Merchant != "" ? new Color(0.95f, 0.75f, 0.35f) : new Color(0.75f, 0.72f, 0.62f), big ? 5f : 4f); }
            // the goal: in the picture, or an arrow on its edge
            if (Guide.Now.At is Vector3 to) { var m = M(to); var c = new Vector2(r.width / 2, r.height / 2); var d = m - c; float k = Mathf.Max(Mathf.Abs(d.x) / (r.width / 2 - 10), Mathf.Abs(d.y) / (r.height / 2 - 10)); if (k > 1f) m = c + d / k; float beat = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 5f); Diamond(m, (big ? 15f : 12f) * beat, new Color(1f, 0.9f, 0.5f)); Diamond(m, (big ? 7f : 5f) * beat, new Color(0.35f, 0.2f, 0.05f)); }
            var h = M(hero); Arrow(h, pc.transform.forward, big ? 9f : 7f); GUI.color = old; GUI.EndGroup();
        }
        static Texture2D _gem; static readonly Texture2D[] _arrow = new Texture2D[24];
        static Texture2D Picture(int n, System.Func<float, float, Color> f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)); t.Apply(); return t; }
        public static void Diamond(Vector2 m, float s, Color c) { if (_gem == null) _gem = Picture(32, (x, y) => { float d = Mathf.Abs(x) + Mathf.Abs(y); return d > 1f ? Color.clear : d > 0.72f ? new Color(0.05f, 0.03f, 0.02f, 1f) : Color.white; }); GUI.color = c; GUI.DrawTexture(new Rect(m.x - s * 0.7f, m.y - s * 0.7f, s * 1.4f, s * 1.4f), _gem); }
        /// <summary>The hero: an arrow that shows where he looks. Drawn ready turned, in 24 directions.</summary>
        static void Arrow(Vector2 m, Vector3 f, float s)
        {
            float turn = Mathf.Repeat(Mathf.Atan2((f.x - f.z) * Q, (f.x + f.z) * Q) / (Mathf.PI * 2f), 1f); int i = Mathf.RoundToInt(turn * 24f) % 24; if (_arrow[i] == null) { float a = i * Mathf.PI / 12f, c = Mathf.Cos(a), n = Mathf.Sin(a); _arrow[i] = Picture(40, (x, y) => { float u = Mathf.Abs(x * c - y * n), v = (x * n + y * c + 0.9f) / 1.8f; if (v < 0f || v > 1f) return Color.clear; float edge = (1f - v) * 0.72f, notch = 0.3f * (1f - u / 0.72f); return u > edge || v < notch ? Color.clear : u > edge - 0.17f || v < notch + 0.12f ? new Color(0.02f, 0.1f, 0.03f, 1f) : Color.white; }); }
            GUI.color = new Color(0.35f, 1f, 0.45f); GUI.DrawTexture(new Rect(m.x - s, m.y - s, s * 2, s * 2), _arrow[i]);
        }

        void OnGUI()
        {
            var pc = PlayerController.Instance; if (pc == null || _tex == null || Title.Open || PauseMenu.Open && !PauseMenu.Sizing || BackpackUi.Open || Atlas.Open || Npc.Talking != null) return; float sc = Mathf.Max(0.5f, Settings.UiScale); GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f)); float W = Screen.width / sc;
            var view = new Rect(W - 216f, 44f, 200f, 200f); UiSize.Push(UiSize.Part.Map, W - 16f, 44f); var old = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.42f); GUI.DrawTexture(view, Texture2D.whiteTexture); GUI.color = old; Paint(view, pc.transform.position, 5f, false);
            GUI.color = new Color(0.78f, 0.58f, 0.3f, 0.8f); foreach (var e in new[] { new Rect(view.x, view.y, view.width, 1), new Rect(view.x, view.yMax - 1, view.width, 1), new Rect(view.x, view.y, 1, view.height), new Rect(view.xMax - 1, view.y, 1, view.height) }) GUI.DrawTexture(e, Texture2D.whiteTexture); GUI.color = old; GUI.matrix = Matrix4x4.identity;
        }
    }
}
