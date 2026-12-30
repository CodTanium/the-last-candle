using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Damage numbers: they jump out of the wound, fall a little and fade. A crit is big, golden and lands with a bounce; wounds of the hero are red; healing is green.</summary>
    public static class FloatingText
    {
        struct Item { public Vector3 Pos, Vel; public string Text; public float T, Life; public Color C; public int Size; public bool Crit, Hero; public float Sum; public GUIContent Shown; }
        static readonly List<Item> Items = new List<Item>(); static GUIStyle _style; static float _lane;
        static void Add(Item it) { it.Shown = new GUIContent(it.Text); if (Items.Count >= Max) { int i = Items.FindIndex(x => !x.Crit && x.Sum > 0f); Items.RemoveAt(i < 0 ? 0 : i); } Items.Add(it); }
        const int Max = 26; public static int Joined; public static int Shown => Items.Count;   // for the tests
        static string N(float v) => v >= 10000f ? (v / 1000f).ToString("0.0") + "k" : Mathf.CeilToInt(v).ToString();
        public static void Spawn(Vector3 pos, float amount, bool crit, bool onPlayer)
        {
            if (!Settings.DamageNumbers) return;
            // blows that land together on the same body are one number that grows: easier to read, and a tenth of the work
            for (int i = Items.Count - 1; i >= 0; i--) { var o = Items[i]; if (o.Sum <= 0f || o.T > 0.28f || o.Hero != onPlayer || (o.Pos - pos).WithY(0).sqrMagnitude > 0.8f) continue; Joined++; o.Sum += amount; o.Crit |= crit; if (o.Crit) { o.C = onPlayer ? o.C : new Color(1f, 0.78f, 0.2f); o.Size = 40; o.Life = 1.25f; } o.Text = o.Crit ? N(o.Sum) + "!" : N(o.Sum); o.Shown = new GUIContent(o.Text); Items[i] = o; return; }
            _lane = -_lane + (_lane >= 0f ? -0.5f : 0.5f); if (Mathf.Abs(_lane) > 1.2f) _lane = 0f; var right = Camera.main != null ? Camera.main.transform.right : Vector3.right;
            Add(new Item { Pos = pos + Random.insideUnitSphere * 0.2f + (crit ? Vector3.up * 0.4f : Vector3.zero), Vel = right * (crit ? 0f : _lane * 1.3f + Random.Range(-0.4f, 0.4f)) + Vector3.up * (crit ? 1.1f : 3f), Text = crit ? N(amount) + "!" : N(amount), Life = crit ? 1.25f : 0.85f, C = onPlayer ? new Color(1f, 0.25f, 0.2f) : crit ? new Color(1f, 0.78f, 0.2f) : new Color(1f, 0.97f, 0.9f), Size = crit ? 40 : onPlayer ? 26 : 20, Crit = crit, Hero = onPlayer, Sum = Mathf.Max(0.01f, amount) });
        }
        public static void Heal(Vector3 pos, float amount) { if (Settings.DamageNumbers) Add(new Item { Pos = pos, Vel = Vector3.up * 1.4f, Text = "+" + N(amount), Life = 1.2f, C = new Color(0.45f, 1f, 0.5f), Size = 24 }); }
        /// <summary>A word over the battlefield: PARRY, EXECUTED, x5 CHAIN.</summary>
        public static void Say(Vector3 pos, string text, Color c, int size = 17) => Add(new Item { Pos = pos, Vel = Vector3.up * 1.2f, Text = text, Life = 1.15f, C = c, Size = size + 5 });
        public static void Draw()
        {
            var cam = Camera.main; if (cam == null) return; if (_style == null) _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow, wordWrap = false }; if (Event.current.type != EventType.Repaint) return; float ui = Mathf.Max(0.7f, Screen.height / 900f) * UiSize.Get(UiSize.Part.Numbers) * (Settings.UiScale / UiSize.Normal), dt = Hud.PanelOpen ? 0f : Mathf.Min(0.05f, Time.unscaledDeltaTime); var keep = GUI.matrix;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var it = Items[i]; it.T += dt; it.Pos += it.Vel * dt; it.Vel.y -= (it.Crit ? 1.2f : 6.5f) * dt * (it.Vel.y > -1f ? 1f : 0f); Items[i] = it; if (it.T > it.Life) { Items.RemoveAt(i); continue; } var sp = cam.WorldToScreenPoint(it.Pos); if (sp.z < 0) continue;
                float k = it.T / it.Life, pop = it.T < 0.09f ? Mathf.Lerp(it.Crit ? 2.4f : 1.6f, 0.9f, it.T / 0.09f) : it.T < 0.17f ? Mathf.Lerp(0.9f, 1f, (it.T - 0.09f) / 0.08f) : 1f; float a = Mathf.Clamp01((1f - k) * 2.6f); var at = new Vector2(sp.x, Screen.height - sp.y); GUI.matrix = Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * pop * ui); _style.fontSize = it.Size; var r = new Rect(-200, -30, 400, 60);
                _style.normal.textColor = it.Crit ? new Color(0.45f, 0.06f, 0f, a) : new Color(0f, 0f, 0f, a * 0.85f); float o = it.Crit ? 2.4f : 1.4f; for (int q = it.Crit ? 0 : 2; q < 4; q++) _style.Draw(new Rect(r.x + (q % 2 == 0 ? o : -o), r.y + (it.Crit && q >= 2 ? -o : o), r.width, r.height), it.Shown, false, false, false, false); var c = it.Crit ? Color.Lerp(Color.white, it.C, Mathf.Clamp01(it.T * 5f)) : it.C; c.a = a; _style.normal.textColor = c; _style.Draw(r, it.Shown, false, false, false, false);
            }
            GUI.matrix = keep;
        }
    }
}
