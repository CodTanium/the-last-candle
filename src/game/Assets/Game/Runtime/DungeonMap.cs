using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Dungeon map: drawn from the floor plan, uncovered as the hero walks. Small in the corner, M = large.</summary>
    public sealed class DungeonMap : MonoBehaviour
    {
        public List<Rect> Floors = new List<Rect>(), Holes = new List<Rect>(), Water = new List<Rect>(); const float Px = 2f; const int Pad = 4;
        Rect _all; Texture2D _tex; Color32[] _px; byte[] _kind; bool[] _seen; int _w, _h; bool _big; float _next; public static float Explored { get; private set; }
        void Start()
        {
            _all = Floors[0]; foreach (var f in Floors) _all = Rect.MinMaxRect(Mathf.Min(_all.xMin, f.xMin), Mathf.Min(_all.yMin, f.yMin), Mathf.Max(_all.xMax, f.xMax), Mathf.Max(_all.yMax, f.yMax)); _all = Rect.MinMaxRect(_all.xMin - Pad, _all.yMin - Pad, _all.xMax + Pad, _all.yMax + Pad);
            _w = Mathf.CeilToInt(_all.width * Px); _h = Mathf.CeilToInt(_all.height * Px); _kind = new byte[_w * _h]; _seen = new bool[_w * _h]; _px = new Color32[_w * _h]; _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            void Fill(List<Rect> rs, byte k) { foreach (var r in rs) for (int y = Y(r.yMin); y < Y(r.yMax); y++) for (int x = X(r.xMin); x < X(r.xMax); x++) if (k == 1 || _kind[y * _w + x] != 0) _kind[y * _w + x] = k; }
            Fill(Floors, 1); Fill(Water, 2); Fill(Holes, 3);
        }
        int X(float x) => Mathf.Clamp((int)((x - _all.xMin) * Px), 0, _w); int Y(float z) => Mathf.Clamp((int)((z - _all.yMin) * Px), 0, _h);
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if ((kb != null && kb.mKey.wasPressedThisFrame) || TypeO.Pad.Map) _big = !_big; var pc = PlayerController.Instance; if (pc == null || Time.time < _next) return; _next = Time.time + 0.2f;
            int cx = X(pc.transform.position.x), cy = Y(pc.transform.position.z), r = (int)(12f * Px), seen = 0, all = 0;
            for (int y = Mathf.Max(0, cy - r); y < Mathf.Min(_h, cy + r); y++) for (int x = Mathf.Max(0, cx - r); x < Mathf.Min(_w, cx + r); x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r) _seen[y * _w + x] = true;
            for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x; byte k = _kind[i]; if (k != 0) { all++; if (_seen[i]) seen++; } if (!_seen[i] || k == 0) { _px[i] = default; continue; }
                bool edge = x == 0 || y == 0 || x == _w - 1 || y == _h - 1 || _kind[i - 1] == 0 || _kind[i + 1] == 0 || _kind[i - _w] == 0 || _kind[i + _w] == 0;
                _px[i] = edge ? new Color32(214, 186, 130, 235) : k == 1 ? new Color32(70, 62, 52, 150) : k == 2 ? new Color32(38, 92, 104, 170) : new Color32(120, 34, 16, 170);
            }
            Explored = all > 0 ? seen / (float)all : 0f; _tex.SetPixels32(_px); _tex.Apply(false);
        }
        Texture2D _view; Color32[] _vp; float _viewAt; Vector3 _viewMid; bool _viewBig;
        void View(Vector3 mid, float z, float w, float h)
        {
            int W = 200, H = Mathf.RoundToInt(200 * h / w); if (_view == null || _view.height != H) { _view = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; _vp = new Color32[W * H]; _viewAt = -1f; }
            if (Time.unscaledTime < _viewAt && _viewBig == _big) return; _viewAt = Time.unscaledTime + 0.05f; _viewBig = _big; float k = w / W / z;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float a = (x - W * 0.5f) * k * 0.7071f, b = (y - H * 0.5f) * k * 0.7071f; int sx = (int)((mid.x + a + b - _all.xMin) * Px), sy = (int)((mid.z - a + b - _all.yMin) * Px);
                _vp[y * W + x] = sx < 0 || sy < 0 || sx >= _w || sy >= _h ? default : _px[sy * _w + sx];
            }
            _view.SetPixels32(_vp); _view.Apply(false);
        }
        void OnGUI()
        {
            var pc = PlayerController.Instance; if (pc == null || _tex == null || PauseMenu.Open && !PauseMenu.Sizing || Hud.PanelOpen || Npc.Talking != null) return; float sc = Mathf.Max(0.5f, Settings.UiScale); GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f)); float W = Screen.width / sc, H = Screen.height / sc;
            var view = _big ? new Rect(W * 0.5f - 290f, H * 0.5f - 250f, 580f, 500f) : new Rect(W - 216f, 44f, 200f, 200f); float zoom = _big ? 5.4f : 5f; var hero = pc.transform.position; var mid = _big ? new Vector3(_all.center.x, 0f, _all.center.y) : hero;
            if (_big) UiSize.Push(UiSize.Part.Map, W * 0.5f, H * 0.5f, Mathf.Min(W / 600f, H / 520f)); else UiSize.Push(UiSize.Part.Map, W - 16f, 44f);
            var old = GUI.color; GUI.color = new Color(0f, 0f, 0f, _big ? 0.62f : 0.42f); GUI.DrawTexture(view, Texture2D.whiteTexture); GUI.color = Color.white; GUI.BeginGroup(view);
            // same angle as the camera: up on the map = up on the screen (the picture is turned in View, not by the GUI)
            var c = new Vector2(view.width / 2, view.height / 2); float z = _big ? view.height / ((_all.width + _all.height) * 0.72f) : zoom;
            Vector2 M(Vector3 p) { float dx = (p.x - mid.x) * z, dz = (p.z - mid.z) * z; return c + new Vector2((dx - dz) * 0.7071f, -(dx + dz) * 0.7071f); }
            View(mid, z, view.width, view.height); GUI.DrawTexture(new Rect(0, 0, view.width, view.height), _view);
            void Dot(Vector3 p, Color col, float s) { int sx = Mathf.Clamp(X(p.x), 0, _w - 1), sy = Mathf.Clamp(Y(p.z), 0, _h - 1); if (!_seen[sy * _w + sx]) return; var m = M(p); GUI.color = col; GUI.DrawTexture(new Rect(m.x - s / 2, m.y - s / 2, s, s), Texture2D.whiteTexture); }
            foreach (var r in RoomZone.All) { if (r.Guardian != null) Dot(r.Guardian.transform.position, new Color(1f, 0.25f, 0.1f), 9f); foreach (var e in r.Alive) if (e != null && (e.transform.position - hero).sqrMagnitude < 260f) Dot(e.transform.position, new Color(0.9f, 0.2f, 0.15f, 0.9f), 4f); }
            if (DungeonRun.Current != null && DungeonRun.Current.Gate != null) Dot(DungeonRun.Current.Gate.transform.position, DungeonRun.Current.Gate.Open ? new Color(0.3f, 0.95f, 1f) : new Color(0.75f, 0.2f, 1f), 9f);
            GUI.color = Color.white; var h = M(hero); GUI.DrawTexture(new Rect(h.x - 4, h.y - 4, 8, 8), Texture2D.whiteTexture); GUI.color = new Color(0.2f, 0.9f, 0.35f); GUI.DrawTexture(new Rect(h.x - 3, h.y - 3, 6, 6), Texture2D.whiteTexture);
            GUI.color = old; GUI.EndGroup(); if (_big) UiText.Label(new Rect(view.x + 10, view.yMax - 28, view.width - 20, 22), $"Explored {Explored:P0}    M: close    orange = guardian   purple = sealed gate"); GUI.matrix = Matrix4x4.identity;
        }
    }
}
