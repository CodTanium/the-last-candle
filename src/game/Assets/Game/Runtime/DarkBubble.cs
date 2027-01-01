using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>A bubble of dark energy: stones turn round it, small lightning jumps to the floor, and who walks into it is somewhere else. One floats in the cave under the square, one in the colosseum (the way back).</summary>
    public sealed class DarkBubble : MonoBehaviour
    {
        public string To = "Colosseum", Name = "The Dark Under the Candle", Line = ""; public Transform Ball; public Transform[] Stones = new Transform[0]; public Light Glow; public float Reach = 1.5f; public static readonly List<DarkBubble> All = new List<DarkBubble>(); public static int Entered; public System.Func<bool> Open = () => true;
        LineRenderer[] _arc; Vector3[] _at; Vector3 _size, _ball; Material _skin; float _go = -1f, _next; bool _armed, _near; static readonly int Pull = Shader.PropertyToID("_Pull");
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        void Start()
        {
            _size = Ball.localScale; _ball = Ball.localPosition; _skin = Ball.GetComponent<Renderer>().material; _at = new Vector3[Stones.Length]; for (int i = 0; i < Stones.Length; i++) _at[i] = Stones[i].localPosition; _arc = new LineRenderer[4];
            for (int i = 0; i < _arc.Length; i++) { var l = _arc[i] = new GameObject("arc").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Fx.AddMat; l.startWidth = 0.05f; l.endWidth = 0.015f; l.positionCount = 7; l.startColor = new Color(0.8f, 0.55f, 1f); l.endColor = new Color(0.45f, 0.2f, 1f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var c = gameObject.AddComponent<Curio>(); c.Kind = "door"; c.Key = "bubble"; c.Title = "step into the dark"; c.Text = To; c.Reach = Reach + 1.6f; c.Do = Enter; c.Ask = () => _go < 0f && Open() ? "step into the dark" : "";
        }
        /// <summary>In you go.</summary>
        public void Enter() { if (_go >= 0f || !Open()) return; _go = 0f; Entered++; Sfx.Play("boss_phase", transform.position, 0.8f, 0.55f); Sfx.Play("gong", transform.position, 0.5f, 0.5f); Juice.Punch(1f); }
        void Update()
        {
            float t = Time.time, dt = Time.deltaTime; var pc = PlayerController.Instance; bool open = Open(); float k = _go < 0f ? 0f : Mathf.Clamp01(_go / 0.75f); Ball.localPosition = _ball + Vector3.up * (0.10f * Mathf.Sin(t * 0.9f)); Ball.localScale = _size * ((open ? 1f : 0.35f) * (1f + 0.02f * Mathf.Sin(t * 2.3f)) * (1f + 2.6f * k * k)); Ball.Rotate(0, 9f * dt, 0); _skin.SetFloat(Pull, k); if (Glow != null) Glow.intensity = (open ? 13f : 4f) * (0.85f + 0.15f * Mathf.Sin(t * 5f) * Mathf.Sin(t * 13f)) * (1f + 3f * k);
            for (int i = 0; i < Stones.Length; i++) { float a = t * (14f + i % 3 * 6f) * (1f + 9f * k); var p = Quaternion.Euler(0, a, 0) * _at[i] * (1f - 0.6f * k); p.y = _at[i].y + 0.16f * Mathf.Sin(t * 1.1f + i * 1.7f); Stones[i].localPosition = p; Stones[i].Rotate(11f * dt, 17f * dt, 5f * dt); }
            if (t > _next) { _next = t + Random.Range(0.05f, 0.16f); foreach (var l in _arc) { l.enabled = open && Random.value < 0.55f + k; if (!l.enabled) continue; var d = Random.insideUnitCircle.normalized; var from = Ball.position + new Vector3(d.x * 0.8f, Random.Range(-0.6f, 0.3f), d.y * 0.8f) * (Ball.lossyScale.x * 0.5f); var to = transform.position + new Vector3(d.x, 0, d.y) * Random.Range(1.4f, 2.7f) + Vector3.up * 0.06f; for (int j = 0; j < 7; j++) l.SetPosition(j, Vector3.Lerp(from, to, j / 6f) + (j is 0 or 6 ? Vector3.zero : Random.insideUnitSphere * 0.24f)); } }
            if (pc == null) return; float far = (pc.transform.position - transform.position).magnitude; if (far > Reach + 2.2f) _armed = true; if (_armed && _go < 0f && open && far < Reach && pc.Actor.Alive) Enter(); bool near = far < 6f; if (near && !_near && Line != "") { Hud.Banner(Name); Hud.Toast(Line); } _near = near;
            if (_go >= 0f && _go < 50f) { _go += dt; if (_go > 0.8f) { _go = 99f; if (To == "Village") Grotto.Back = true; Session.Travel(To); } }
        }
    }
}
