using UnityEngine;

namespace TypeO
{
    /// <summary>The one light of a weapon breathes, and flares while it strikes.</summary>
    public sealed class BladePulse : MonoBehaviour
    {
        Renderer _r; int _i; Color _c; MaterialPropertyBlock _b; TrailRenderer _t; float _k; static readonly int E = Shader.PropertyToID("_EmissionColor");
        public void Set(Renderer r, int i, Color c) { _r = r; _i = i; _c = c; _b = new MaterialPropertyBlock(); }
        void Update() { if (_r == null) return; if (_t == null) _t = GetComponentInChildren<TrailRenderer>(); _k = Mathf.MoveTowards(_k, _t != null && _t.emitting ? 1f : 0f, Time.deltaTime * 7f); _b.SetColor(E, _c * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.6f) + 0.9f * _k)); _r.SetPropertyBlock(_b, _i); }
    }
}
