using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The health and mana globes: living liquid in a glass ball (Resources/Shaders/Orb.shader). It leans when the hero starts, stops or is hit,
    /// lost life stays as a pale ghost for a moment, drops fly out on a blow, low life beats like a heart, full mana burns outside the rim.
    /// </summary>
    public sealed class Orb
    {
        public static readonly Orb Life = new Orb(false), Mana = new Orb(true);
        /// <summary>For the tests: how often a globe answered to a loss or a gain.</summary>
        public static int Hurts, Gains;

        struct Drop { public Vector2 P, V; public float Left, Size; }
        readonly bool _mana; readonly List<Drop> _drops = new List<Drop>(); Material _m; RenderTexture _rt; static Shader _sh; static bool _tried; static PlayerController _who; static Vector3 _vel;
        float _real = -1f, _fill, _ghost, _hold, _tilt, _tiltV, _wave, _flash, _beat, _shake, _full; Color _flashC = Color.white;
        Orb(bool mana) { _mana = mana; }
        static readonly int Fill = Shader.PropertyToID("_Fill"), Ghost = Shader.PropertyToID("_Ghost"), Tilt = Shader.PropertyToID("_Tilt"), Wave = Shader.PropertyToID("_Wave"), Low = Shader.PropertyToID("_Low"), Beat = Shader.PropertyToID("_Beat"), Flash = Shader.PropertyToID("_Flash"), FlashC = Shader.PropertyToID("_FlashC"), Aura = Shader.PropertyToID("_Aura"), T = Shader.PropertyToID("_T");

        /// <summary>Once per frame, from Hud.Update.</summary>
        public static void Tick(PlayerController pc)
        {
            if (pc == null || pc.Actor.Health == null) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (_who != pc) { _who = pc; _vel = Vector3.zero; Life._real = Mana._real = -1f; }
            var cam = Camera.main; float push = 0f; if (cam != null && Time.timeScale > 0f) push = Mathf.Clamp(Vector3.Dot(pc.PlanarVelocity - _vel, cam.transform.right), -8f, 8f); _vel = pc.PlanarVelocity;
            Life.Step(pc.Actor.Health.Fraction, push, dt); Mana.Step(pc.Power.Mana / Mathf.Max(1f, pc.Power.MaxMana), push, dt);
        }

        void Step(float now, float push, float dt)
        {
            now = Mathf.Clamp01(now); if (_real < 0f) { _real = _fill = _ghost = now; _drops.Clear(); _flash = _wave = _tilt = _tiltV = _shake = 0f; }
            float d = now - _real; _real = now;
            if (d < -0.012f)
            {
                float k = Mathf.Clamp01(-d * 4f); Hurts++; _hold = 0.45f; _wave = Mathf.Min(0.12f, _wave + 0.03f + 0.09f * k); _tiltV += (Random.value < 0.5f ? -1f : 1f) * (1f + 3f * k); _flash = Mathf.Max(_flash, _mana ? 0.25f + 0.4f * k : 0.45f + 0.55f * k); _flashC = _mana ? new Color(0.45f, 0.75f, 1f) : new Color(1f, 0.5f, 0.35f); if (!_mana) _shake = Mathf.Max(_shake, 2f + 7f * k);
                for (int i = 0, n = 3 + (int)(11 * k); i < n && _drops.Count < 40; i++) _drops.Add(new Drop { P = new Vector2(Random.Range(-0.45f, 0.45f), Mathf.Lerp(0.9f, -0.9f, now)), V = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(-3.6f, -1.6f)), Left = Random.Range(0.5f, 0.95f), Size = Random.Range(3f, 8f) });
            }
            else if (d > 0.03f) { Gains++; _wave = Mathf.Min(0.1f, _wave + 0.04f); _flash = Mathf.Max(_flash, 0.6f); _flashC = _mana ? new Color(0.5f, 0.9f, 1f) : new Color(0.4f, 1f, 0.45f); }
            _fill = Mathf.Lerp(_fill, now, 1f - Mathf.Exp(-(now < _fill ? 16f : 6f) * dt)); if (Mathf.Abs(_fill - now) < 0.002f) _fill = now; if (now <= 0f && _fill < 0.01f) _fill = 0f;
            if (_ghost < _fill) _ghost = _fill; else if ((_hold -= dt) <= 0f) _ghost = Mathf.MoveTowards(_ghost, _fill, dt * 0.55f);
            _tiltV += push * -0.35f; _tiltV += (-_tilt * 60f - _tiltV * 3.2f) * dt; _tilt = Mathf.Clamp(_tilt + _tiltV * dt, -0.42f, 0.42f); _wave = Mathf.Max(_wave * Mathf.Exp(-1.9f * dt), Mathf.Abs(_tilt) * 0.12f); _flash *= Mathf.Exp(-4.5f * dt); _shake *= Mathf.Exp(-9f * dt);
            float low = LowLife; _beat = low > 0f ? Mathf.Repeat(_beat + dt * (1.1f + 0.7f * low), 1f) : 0f; _full = Mathf.MoveTowards(_full, _mana && now > 0.985f ? 0.55f : 0f, dt * 1.5f);
            for (int i = _drops.Count - 1; i >= 0; i--) { var p = _drops[i]; p.Left -= dt; if (p.Left <= 0f) { _drops.RemoveAt(i); continue; } p.V.y += 9f * dt; p.P += p.V * dt; _drops[i] = p; }
        }
        float LowLife => _mana || _real <= 0f ? 0f : Mathf.Clamp01((0.35f - _real) / 0.25f);

        public RenderTexture Picture => _rt;
        bool Paint()
        {
            if (!_tried) { _tried = true; _sh = Resources.Load<Shader>("Shaders/Orb"); } if (_sh == null || !_sh.isSupported) return false;
            if (_m == null) { _m = new Material(_sh) { hideFlags = HideFlags.DontSave }; _m.SetFloat("_Mana", _mana ? 1f : 0f); _m.SetColor("_Deep", _mana ? new Color(0.02f, 0.05f, 0.3f) : new Color(0.17f, 0.004f, 0.012f)); _m.SetColor("_Lit", _mana ? new Color(0.09f, 0.36f, 1f) : new Color(0.86f, 0.05f, 0.03f)); _m.SetColor("_Hot", _mana ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.58f, 0.3f)); }
            if (_rt == null) _rt = new RenderTexture(384, 384, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; if (!_rt.IsCreated()) _rt.Create();
            _m.SetFloat(Fill, _fill); _m.SetFloat(Ghost, _ghost); _m.SetFloat(Tilt, _tilt); _m.SetFloat(Wave, _wave); _m.SetFloat(Low, LowLife); _m.SetFloat(Beat, _beat); _m.SetFloat(Flash, _flash); _m.SetColor(FlashC, _flashC); _m.SetFloat(Aura, _full); _m.SetFloat(T, Time.unscaledTime % 600f + (_mana ? 40f : 0f));
            var was = RenderTexture.active; Graphics.Blit(Texture2D.whiteTexture, _rt, _m); RenderTexture.active = was; return true;
        }

        static GUIStyle _num, _max;
        /// <summary>Draw it with its numbers (OnGUI).</summary>
        public void Draw(float cx, float cy, float r, float value, float max)
        {
            if (Event.current.type != EventType.Repaint) return; if (_shake > 0.2f) { cx += Mathf.Sin(Time.unscaledTime * 71f) * _shake; cy += Mathf.Cos(Time.unscaledTime * 57f) * _shake * 0.6f; }
            if (Paint()) { float q = r * 1.5f; UiArt.Draw(new Rect(cx - q, cy - q, q * 2, q * 2), _rt, Color.white); UiArt.Globes++; }
            else { var c = _mana ? new Color(0.08f, 0.2f, 0.75f) : new Color(0.62f, 0.04f, 0.04f); UiArt.Globe(cx, cy, r, _fill, c); UiArt.Surface(cx, cy, r, _fill, c); }   // no shader: the plain globe
            foreach (var p in _drops) { float s = p.Size * Mathf.Clamp01(p.Left * 3f); UiArt.Draw(new Rect(cx + p.P.x * r - s / 2, cy + p.P.y * r - s / 2, s, s * 1.25f), UiArt.Orb, _mana ? new Color(0.45f, 0.75f, 1f, 0.9f) : new Color(0.85f, 0.06f, 0.04f, 0.95f)); }
            _num ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 25 }; _max ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 }; if (UiArt.Font != null) _num.font = _max.font = UiArt.Font;
            string a = (_mana ? Mathf.FloorToInt(value) : Mathf.CeilToInt(value)).ToString(); float low = LowLife; _num.fontSize = 25 + Mathf.RoundToInt(5f * low * Mathf.Exp(-_beat * 5f)); var rect = new Rect(cx - r, cy - 22, r * 2, 34); _num.normal.textColor = new Color(0, 0, 0, 0.75f); UiText.Label(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), a, _num); _num.normal.textColor = Color.Lerp(new Color(1f, 0.95f, 0.86f), new Color(1f, 0.45f, 0.35f), low); UiText.Label(rect, a, _num);
            _max.normal.textColor = new Color(1f, 0.92f, 0.8f, 0.72f); UiText.Label(new Rect(cx - r, cy + 10, r * 2, 18), Mathf.CeilToInt(max).ToString(), _max);
        }
    }
}
