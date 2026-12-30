using UnityEngine;

namespace TypeO
{
    /// <summary>The sun and moon button in the village (top right, or key N): turns day into night and back. The sky follows in a few seconds, the villagers after half a minute.</summary>
    public sealed class DaySwitch : MonoBehaviour
    {
        static Rect _on; static Texture2D _sun, _moon, _disc; float _over; GUIStyle _s;
        public static bool Covers(Vector2 mouse) => _on.width > 0f && _on.Contains(new Vector2(mouse.x, Screen.height - mouse.y));
        void OnDisable() => _on = default;
        public static void Flip() { if (Ambience.Current == null || House.Now != null && House.Floor < 0) return; bool toNight = !Ambience.IsNight; Ambience.Turn(toNight ? 21.5f : 8.5f); Sfx.Play("ui", Camera.main.transform.position); Hud.Toast(toNight ? "Night falls. The villagers will go to bed soon" : "Morning comes, and with it the next part of the year"); }
        void Update() { var kb = UnityEngine.InputSystem.Keyboard.current; if (kb != null && kb.nKey.wasPressedThisFrame && !Hud.PanelOpen && !PauseMenu.Open && !Title.Open && Npc.Talking == null) Flip(); }
        static Texture2D Draw(System.Func<float, float, Color> f) { const int N = 96; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) t.SetPixel(x, y, f((x + 0.5f) / N * 2 - 1, (y + 0.5f) / N * 2 - 1)); t.Apply(); return t; }
        static float Soft(float d) => Mathf.Clamp01(-d * 40f);
        void OnGUI()
        {
            if (Ambience.Current == null || PlayerController.Instance == null || Title.Open || PauseMenu.Open || Hud.PanelOpen || Npc.Talking != null) { _on = default; return; }
            if (_disc == null)
            {
                _disc = Draw((x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Soft(r - 0.97f); var c = Color.Lerp(new Color(0.05f, 0.045f, 0.05f), new Color(0.13f, 0.1f, 0.08f), 0.5f + 0.5f * y); if (r > 0.86f) c = Color.Lerp(new Color(0.35f, 0.24f, 0.12f), new Color(0.85f, 0.65f, 0.35f), 0.5f + 0.5f * y); return new Color(c.r, c.g, c.b, a * 0.94f); });
                _sun = Draw((x, y) => { float r = Mathf.Sqrt(x * x + y * y), an = Mathf.Atan2(y, x), ray = 0.44f + 0.26f * Mathf.Pow(Mathf.Abs(Mathf.Cos(an * 4f)), 6f); float a = Mathf.Max(Soft(r - 0.36f), Soft(r - ray) * (r > 0.42f ? 1f : 0f)); return new Color(1f, Mathf.Lerp(0.95f, 0.62f, r), 0.25f, a); });
                _moon = Draw((x, y) => { float r = Mathf.Sqrt(x * x + y * y), b = Mathf.Sqrt((x - 0.26f) * (x - 0.26f) + (y - 0.14f) * (y - 0.14f)); float a = Soft(r - 0.52f) * Mathf.Clamp01((b - 0.44f) * 40f); foreach (var s in new[] { new Vector2(0.3f, 0.2f), new Vector2(0.52f, -0.18f), new Vector2(0.1f, 0.46f) }) { float d = Mathf.Abs(x - s.x) + Mathf.Abs(y - s.y); a = Mathf.Max(a, Soft(d - 0.075f)); } return new Color(0.78f, 0.87f, 1f, a); });
            }
            float sc = Mathf.Max(0.5f, Settings.UiScale); GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1)); float W = Screen.width / sc; var r = new Rect(W - 16f - 200f * UiSize.Get(UiSize.Part.Map) - 74f, 44f, 62f, 62f);   // beside the map
             _on = new Rect(r.x * sc, r.y * sc, r.width * sc, r.height * sc); bool over = r.Contains(Event.current.mousePosition); _over = Mathf.MoveTowards(_over, over ? 1f : 0f, Time.unscaledDeltaTime * 5f); var q = new Rect(r.x - 3 * _over, r.y - 3 * _over, r.width + 6 * _over, r.height + 6 * _over);
            GUI.color = Color.white; GUI.DrawTexture(q, _disc); float h = Ambience.Hour; GUI.DrawTexture(new Rect(q.x + 6, q.y + 6, q.width - 12, q.height - 12), Ambience.IsNight ? _moon : _sun);
            _s ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 14, normal = { textColor = new Color(0.95f, 0.88f, 0.72f) } }; UiText.Label(new Rect(r.x - 210, r.y + 12, 200, 20), $"{(int)h:00}:{(int)(h % 1f * 60f) / 10 * 10:00}", _s); if (!over && Year.Here) UiText.Label(new Rect(r.x - 260, r.y + 32, 250, 20), $"{Year.Now.Name}  {Year.Day + 1} / {Year.All.Length}", _s); if (over) UiText.Label(new Rect(r.x - 260, r.y + 32, 250, 20), Ambience.IsNight ? "Click: make it day (N)" : "Click: make it night (N)", _s);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Flip(); GUI.matrix = Matrix4x4.identity;
        }
    }
}
