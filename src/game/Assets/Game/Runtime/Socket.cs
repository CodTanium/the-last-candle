using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A slot for a spell, a skill, the flask or the dodge: a small living scene that belongs to it (Resources/Shaders/Socket.shader), forged like the globes (Orb.cs).
    /// Flash and sparks on use, a clock while it cools down, a burst when it is ready, grey when it cannot be paid. One Socket per place on the bar.
    /// </summary>
    public sealed class Socket
    {
        struct Look { public float Kind; public Color A, B, C; public Look(float k, Color a, Color b, Color c) { Kind = k; A = a; B = b; C = c; } }
        struct Spark { public Vector2 P, V; public float Left, Size; }
        static Color K(float r, float g, float b) => new Color(r, g, b);
        static readonly Look Empty = new Look(12, K(0.03f, 0.03f, 0.03f), K(0.7f, 0.5f, 0.3f), K(1f, 0.8f, 0.5f));
        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["fireball"] = new Look(0, K(0.16f, 0.02f, 0.01f), K(1f, 0.3f, 0.03f), K(1f, 0.85f, 0.4f)), ["nova"] = new Look(1, K(0.04f, 0.08f, 0.22f), K(0.35f, 0.65f, 1f), K(1f, 0.95f, 0.75f)), ["dash"] = new Look(2, K(0.12f, 0.005f, 0.02f), K(1f, 0.07f, 0.14f), K(1f, 0.65f, 0.6f)),
            ["spikes"] = new Look(3, K(0.03f, 0.06f, 0.04f), K(0.25f, 0.8f, 0.3f), K(0.9f, 0.95f, 0.75f)), ["pulse"] = new Look(4, K(0.05f, 0.01f, 0.12f), K(0.55f, 0.12f, 1f), K(0.95f, 0.65f, 1f)), ["shadowdash"] = new Look(5, K(0.02f, 0.01f, 0.06f), K(0.4f, 0.16f, 0.95f), K(0.75f, 0.8f, 1f)),
            ["cleave"] = new Look(6, K(0.03f, 0.05f, 0.08f), K(0.45f, 0.7f, 0.95f), K(0.95f, 0.98f, 1f)), ["sunder"] = new Look(7, K(0.07f, 0.03f, 0.02f), K(1f, 0.27f, 0.03f), K(1f, 0.8f, 0.4f)), ["leap"] = new Look(8, K(0.02f, 0.07f, 0.08f), K(0.15f, 0.85f, 0.8f), K(0.85f, 1f, 0.9f)), ["shout"] = new Look(9, K(0.09f, 0.05f, 0.01f), K(1f, 0.6f, 0.08f), K(1f, 0.93f, 0.6f)),
            ["potion"] = new Look(10, K(0.1f, 0.005f, 0.015f), K(0.95f, 0.06f, 0.1f), K(1f, 0.6f, 0.5f)), ["dodge"] = new Look(11, K(0.02f, 0.06f, 0.03f), K(0.35f, 0.95f, 0.35f), K(0.9f, 1f, 0.75f))
        };
        /// <summary>For the tests: how many flashes on use and bursts on ready.</summary>
        public static int Casts, Readies; public static readonly List<Socket> All = new List<Socket>();
        public static bool Knows(string kind) => Looks.ContainsKey(kind);

        static Shader _sh; static bool _tried; static GUIStyle _key, _num; Material _m; RenderTexture _rt; readonly List<Spark> _sparks = new List<Spark>(); string _was; float _left, _total, _cast, _ready, _hover, _cant, _fill = -1f; int _beat, _frame = -1; readonly float _seed;
        public RenderTexture Picture => _rt;
        public Socket() { All.Add(this); _seed = All.Count * 7.3f; }

        /// <summary>Draw it (OnGUI). picture: a painted spell icon, else a white sign. left/total: cooldown in seconds. beat: any number that changes on use (for things without a cooldown). fill: 0..1 how full (flask).</summary>
        public void Draw(Rect r, string kind, Texture icon, bool picture, bool round, string key, float left, float total, bool cant, int beat = 0, float fill = 1f)
        {
            if (Event.current.type != EventType.Repaint) return; var look = kind != null && Looks.TryGetValue(kind, out var l) ? l : Empty;
            if (_was != kind) { _was = kind; _left = left; _beat = beat; _cast = _ready = 0f; _total = total; _cant = cant ? 1f : 0f; _fill = fill; _sparks.Clear(); }
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); _cast *= Mathf.Exp(-6f * dt); _ready *= Mathf.Exp(-3.6f * dt); if (left > _left + 0.05f || beat != _beat) { _cast = 1f; Casts++; if (left > 0f) _total = left; for (int i = 0; i < 12; i++) { var d = Random.insideUnitCircle.normalized; _sparks.Add(new Spark { P = d * r.width * 0.42f, V = d * Random.Range(40f, 130f) + Vector2.down * 40f, Left = Random.Range(0.3f, 0.7f), Size = Random.Range(2.5f, 6f) }); } } else if (_left > 0f && left <= 0f) { _ready = 1f; Readies++; } _left = left; _beat = beat;
                _cant = Mathf.MoveTowards(_cant, cant ? 1f : 0f, dt * 5f); _fill = Mathf.Lerp(_fill, fill, 1f - Mathf.Exp(-7f * dt)); _hover = Mathf.MoveTowards(_hover, r.Contains(Event.current.mousePosition) ? 1f : 0f, dt * 6f);
                for (int i = _sparks.Count - 1; i >= 0; i--) { var s = _sparks[i]; if ((s.Left -= dt) <= 0f) { _sparks.RemoveAt(i); continue; } s.V.y += 190f * dt; s.P += s.V * dt; _sparks[i] = s; } Paint(look, icon, picture, round, left, Mathf.Max(_total, left));
            }
            if (_rt == null) { UiArt.Draw(r, UiArt.Frame, cant ? new Color(0.6f, 0.6f, 0.7f) : Color.white); if (icon != null) GUI.DrawTexture(new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14), icon); if (left > 0f) UiArt.Draw(new Rect(r.x + 7, r.y + 7, r.width - 14, (r.height - 14) * Mathf.Clamp01(left / Mathf.Max(0.1f, total))), UiArt.Bar, new Color(0, 0, 0, 0.7f)); }   // no shader: the plain slot
            else { float g = r.width * 0.175f; UiArt.Draw(new Rect(r.x - g, r.y - g, r.width + g * 2, r.height + g * 2), _rt, Color.white); } if (icon != null) UiArt.IconsDrawn++;
            foreach (var s in _sparks) { float z = s.Size * Mathf.Clamp01(s.Left * 4f); UiArt.Draw(new Rect(r.center.x + s.P.x - z / 2, r.center.y + s.P.y - z / 2, z, z), UiArt.Orb, Color.Lerp(look.B, look.C, s.Left * 1.6f)); }
            _key ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold, padding = new RectOffset(0, 0, 0, 0) }; _num ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, fontStyle = FontStyle.Bold }; if (UiArt.Font != null) _key.font = _num.font = UiArt.Font;
            if (left > 0.05f) { string t = left.ToString(left < 1f ? "0.0" : "0"); _num.normal.textColor = new Color(0, 0, 0, 0.85f); UiText.Label(new Rect(r.x + 1.5f, r.y + 2f, r.width, r.height), t, _num); _num.normal.textColor = Color.Lerp(Color.white, look.C, 0.4f); UiText.Label(r, t, _num); }
            float w = Mathf.Max(20f, 9f + key.Length * 8f); var tag = new Rect(r.center.x - w / 2, r.yMax - 9f, w, 17f); UiArt.Draw(new Rect(tag.x - 1, tag.y - 1, tag.width + 2, tag.height + 2), Texture2D.whiteTexture, Color.Lerp(new Color(0.45f, 0.3f, 0.14f), look.B, 0.35f + 0.6f * Mathf.Max(_cast, _ready))); UiArt.Draw(tag, Texture2D.whiteTexture, new Color(0.04f, 0.03f, 0.03f, 1f)); _key.normal.textColor = Color.Lerp(new Color(0.95f, 0.87f, 0.7f), new Color(0.55f, 0.55f, 0.6f), _cant); UiText.Label(tag, key, _key);
        }

        void Paint(Look k, Texture icon, bool picture, bool round, float left, float total)
        {
            if (!_tried) { _tried = true; _sh = Resources.Load<Shader>("Shaders/Socket"); } if (_sh == null || !_sh.isSupported) return; if (_m == null) _m = new Material(_sh) { hideFlags = HideFlags.DontSave };
            if (_rt == null) _rt = new RenderTexture(192, 192, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; if (!_rt.IsCreated()) _rt.Create();
            _m.SetTexture("_Icon", icon != null ? icon : Texture2D.blackTexture); _m.SetColor("_A", k.A); _m.SetColor("_B", k.B); _m.SetColor("_C", k.C); _m.SetFloat("_Kind", k.Kind); _m.SetFloat("_Round", round ? 1f : 0f); _m.SetFloat("_Picture", picture ? 1f : 0f); _m.SetFloat("_Cd", left > 0f ? Mathf.Clamp01(left / Mathf.Max(0.1f, total)) : 0f); _m.SetFloat("_Cast", _cast); _m.SetFloat("_Ready", _ready); _m.SetFloat("_Cant", _cant); _m.SetFloat("_Fill", _fill); _m.SetFloat("_Hover", _hover); _m.SetFloat("_T", Time.unscaledTime % 600f + _seed);
            var was = RenderTexture.active; Graphics.Blit(Texture2D.whiteTexture, _rt, _m); RenderTexture.active = was;
        }
    }
}
