using UnityEngine;

namespace TypeO
{
    /// <summary>One look for every window: worn leather, a bronze frame with corner pieces, clear body text. All menus draw on a 1600 x 900 sheet.</summary>
    public static class Kit
    {
        public static readonly Color Gold = new Color(1f, 0.82f, 0.45f), Bone = new Color(0.96f, 0.91f, 0.8f), Soft = new Color(0.8f, 0.73f, 0.61f), Bronze = new Color(0.78f, 0.58f, 0.3f);
        public static GUIStyle Title, Head, Text, Dim, Right, Mid, Knob; static Font _plain;
        /// <summary>Easy to read letters for everything longer than a title.</summary>
        public static Font Plain => _plain != null ? _plain : _plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        internal static void Styles()
        {
            if (Title != null) return; var pirata = Resources.Load<Font>("UI/Fonts/PirataOne-Regular"); GUIStyle S(Font f, int n, TextAnchor a, Color c, bool wrap = false, FontStyle b = FontStyle.Normal) => new GUIStyle(GUI.skin.label) { font = f, fontSize = n, alignment = a, fontStyle = b, wordWrap = wrap, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), normal = { textColor = c } };
            Title = S(pirata, 42, TextAnchor.MiddleCenter, Gold); Head = S(pirata, 29, TextAnchor.MiddleLeft, Gold); Text = S(Plain, 17, TextAnchor.UpperLeft, Bone, true); Dim = S(Plain, 15, TextAnchor.UpperLeft, Soft, true); Right = S(Plain, 16, TextAnchor.MiddleRight, Bone, false, FontStyle.Bold); Mid = S(Plain, 15, TextAnchor.MiddleCenter, Soft); Knob = S(UiArt.Font, 17, TextAnchor.MiddleCenter, Bone);
        }
        /// <summary>Starts the 1600 x 900 sheet, in the size the player chose for windows. window = the part that is used: it always stays on the screen. still = always normal size. Give the result back to End.</summary>
        public static Matrix4x4 Begin(float shade = 0.72f, Rect? window = null, bool still = false)
        {
            UiArt.Skin(); Styles(); var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity; if (shade > 0f) { Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.015f, 0.01f, 0.012f, shade)); UiArt.Draw(new Rect(0, 0, Screen.width, Screen.height), Edge, new Color(0, 0, 0, shade)); }
            float s = Mathf.Min(Screen.width / 1600f, Screen.height / 900f); var a = window ?? new Rect(0, 0, 1600, 900); if (window.HasValue) a = new Rect(a.x - 14, a.y - 10, a.width + 28, a.height + 24);
            if (!still) s = Mathf.Min(s * UiSize.Get(UiSize.Part.Windows), Mathf.Max(s, Mathf.Min(Screen.width / a.width, Screen.height / a.height))); float ox = (Screen.width - 1600f * s) / 2f, oy = (Screen.height - 900f * s) / 2f; if (a.width * s <= Screen.width + 1f) ox = Mathf.Clamp(ox, -a.x * s, Mathf.Max(-a.x * s, Screen.width - a.xMax * s)); if (a.height * s <= Screen.height + 1f) oy = Mathf.Clamp(oy, -a.y * s, Mathf.Max(-a.y * s, Screen.height - a.yMax * s));
            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0), Quaternion.identity, new Vector3(s, s, 1)); return keep;
        }
        public static void End(Matrix4x4 keep) => GUI.matrix = keep;
        public static void Fill(Rect r, Color c) => UiArt.Draw(r, Texture2D.whiteTexture, c);
        static void Line(Rect r, float t, Color c) { Fill(new Rect(r.x, r.y, r.width, t), c); Fill(new Rect(r.x, r.yMax - t, r.width, t), c); Fill(new Rect(r.x, r.y, t, r.height), c); Fill(new Rect(r.xMax - t, r.y, t, r.height), c); }

        public static void Window(Rect r, string title, bool corners = true)
        {
            Styles(); for (int i = 1; i <= 5; i++) Fill(new Rect(r.x - i * 3, r.y - i * 3 + 5, r.width + i * 6, r.height + i * 6), new Color(0, 0, 0, 0.11f)); GUI.DrawTextureWithTexCoords(r, Hide, new Rect(0, 0, r.width / 256f, r.height / 256f)); UiArt.Draw(r, Edge, new Color(0, 0, 0, 0.75f));
            Line(r, 3, new Color(0.13f, 0.08f, 0.045f)); Line(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), 2, Bronze); Line(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), 1, Bronze * new Color(0.6f, 0.6f, 0.6f, 0.7f));
            if (corners) for (int i = 0; i < 4; i++) { bool x = i % 2 == 1, y = i > 1; var c = new Rect(x ? r.xMax - 34 : r.x - 4, y ? r.yMax - 34 : r.y - 4, 38, 38); GUI.DrawTextureWithTexCoords(c, Corner, new Rect(x ? 1 : 0, y ? 1 : 0, x ? -1 : 1, y ? -1 : 1)); }
            if (title != null) { UiArt.Draw(new Rect(r.x + 10, r.y + 10, r.width - 20, 50), Band, new Color(0.5f, 0.27f, 0.1f, 0.55f)); UiText.Label(new Rect(r.x, r.y + 11, r.width, 46), title, Title); Rule(r.center.x, r.y + 61, Mathf.Min(r.width - 60, 420)); }
        }
        /// <summary>A gold line that thins out, with a stone in the middle.</summary>
        public static void Rule(float cx, float y, float w) { UiArt.Draw(new Rect(cx - w / 2, y, w, 2), Band, Gold); var keep = GUI.matrix; GUIUtility.RotateAroundPivot(45f, GUI.matrix.MultiplyPoint(new Vector3(cx, y + 1))); GUI.matrix = keep; Gem(cx, y + 1, 9f, Gold); }
        static void Gem(float x, float y, float s, Color c) => UiArt.Draw(new Rect(x - s, y - s, s * 2, s * 2), Stone, c);

        public static bool Button(Rect r, string t, bool on = true, bool top = false)
        {
            Styles(); bool hit = on && Pad.Hit(r, top), over = on && r.Contains(Pad.Mouse); float k = over ? 1f : 0.62f; UiArt.Draw(r, UiArt.Bar, on ? new Color(0.42f * k, 0.25f * k, 0.12f * k) : new Color(0.14f, 0.12f, 0.11f)); if (over) UiArt.Draw(r, Glow, new Color(1f, 0.65f, 0.25f, 0.4f)); Line(r, 1, new Color(0.05f, 0.03f, 0.02f)); Line(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), over ? 2 : 1, on ? (over ? Gold : Bronze) : new Color(0.32f, 0.28f, 0.23f));
            Knob.normal.textColor = !on ? new Color(0.5f, 0.46f, 0.4f) : over ? Color.white : Bone; int size = Knob.fontSize; while (Knob.fontSize > 11 && Knob.CalcSize(new GUIContent(t)).x > r.width - 12) Knob.fontSize--; UiText.Label(r, t, Knob); Knob.fontSize = size; if (over && Pad.Active) Pad.Frame(r);
            if (!hit && on && over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); hit = true; } if (hit) Sfx.Play("ui", Vector3.zero, 0.5f); return hit;
        }
        public static void Text2(Rect r, string k, string v) { UiText.Label(r, k, Dim); UiText.Label(new Rect(r.x, r.y - 2, r.width, 22), v, Right); }

        // ------------------------------------------------------------------ pictures made in code
        static Texture2D Make(int w, int h, TextureWrapMode m, System.Func<float, float, Color> f) { var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = m, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; var p = new Color[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h); t.SetPixels(p); t.Apply(false, true); return t; }
        static float Tile(float u, float v, float n, float s) { float P(float a, float b) => Mathf.PerlinNoise(a * n + s, b * n + s); return Mathf.Lerp(Mathf.Lerp(P(u, v), P(u - 1f, v), u), Mathf.Lerp(P(u, v - 1f), P(u - 1f, v - 1f), u), v); }
        static Texture2D _hide, _edge, _glow, _band, _stone, _corner, _well;
        /// <summary>Dark leather, repeats without a seam.</summary>
        public static Texture2D Hide => _hide != null ? _hide : _hide = Make(256, 256, TextureWrapMode.Repeat, (u, v) => { float a = Tile(u, v, 5f, 11f), b = Tile(u, v, 24f, 47f), c = Tile(u, v, 70f, 83f), k = 0.62f + 0.55f * a + 0.35f * (b - 0.5f) + 0.3f * (c - 0.5f); return new Color(0.125f * k, 0.09f * k, 0.072f * k, 0.985f); });
        public static Texture2D Edge => _edge != null ? _edge : _edge = Make(128, 128, TextureWrapMode.Clamp, (u, v) => { float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f; return new Color(1, 1, 1, Mathf.Clamp01(Mathf.Pow(x, 5f) * 0.6f + Mathf.Pow(y, 5f) * 0.6f)); });
        public static Texture2D Glow => _glow != null ? _glow : _glow = Make(64, 64, TextureWrapMode.Clamp, (u, v) => { float d = Mathf.Clamp01(1f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 1.7f); return new Color(1, 1, 1, d * d); });
        static Texture2D Band => _band != null ? _band : _band = Make(128, 2, TextureWrapMode.Clamp, (u, v) => new Color(1, 1, 1, Mathf.Pow(Mathf.Sin(u * Mathf.PI), 1.5f)));
        static Texture2D Stone => _stone != null ? _stone : _stone = Make(32, 32, TextureWrapMode.Clamp, (u, v) => { float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f), l = u < 0.5f ? 1f : 0.62f; if (v < 0.5f) l *= 0.8f; return new Color(l, l, l, Mathf.Clamp01((0.46f - d) * 24f)); });
        /// <summary>A sunken place for one item.</summary>
        public static Texture2D Well => _well != null ? _well : _well = Make(64, 64, TextureWrapMode.Clamp, (u, v) => { float b = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)) * 64f; if (b < 2f) { float l = v > 0.5f ? 0.03f : 0.3f; return new Color(l * 1.1f, l * 0.85f, l * 0.62f, 1f); } float k = 0.075f + 0.055f * Mathf.Clamp01(b / 14f); return new Color(k * 1.15f, k * 0.92f, k * 0.8f, 1f); });
        static Texture2D Corner => _corner != null ? _corner : _corner = Make(64, 64, TextureWrapMode.Clamp, (u, v) => { float x = u * 64f, y = (1f - v) * 64f; float d1 = Mathf.Abs(x - 13f) + Mathf.Abs(y - 13f), arm = Mathf.Min(x > 8f && x < 58f ? Mathf.Abs(y - 9f) - (1f - (x - 8f) / 50f) * 5f : 9f, y > 8f && y < 58f ? Mathf.Abs(x - 9f) - (1f - (y - 8f) / 50f) * 5f : 9f); float g = Mathf.Abs(new Vector2(x - 27f, y - 27f).magnitude - 8f) - 1.6f; if (x + y > 60f) g = 9f; float a = Mathf.Clamp01(Mathf.Max(11.5f - d1, Mathf.Max(0.8f - arm, 0.8f - g))); if (a <= 0f) return Color.clear; bool gem = d1 < 6.5f; float lit = 0.75f + 0.35f * Mathf.Clamp01((40f - x - y) / 40f); return gem ? new Color(0.75f, 0.12f, 0.07f, a) * (x + y < 26f ? 1.25f : 0.85f) : new Color(0.95f * lit, 0.72f * lit, 0.38f * lit, a); });
    }
}
