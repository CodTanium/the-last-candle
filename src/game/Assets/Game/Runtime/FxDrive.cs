using UnityEngine;

namespace TypeO
{
    /// <summary>Runs one effect material from 0 to 1 and gives it back to FxPool (or removes it).</summary>
    public sealed class FxDrive : MonoBehaviour
    {
        static readonly int T = Shader.PropertyToID("_T"), C = Shader.PropertyToID("_Color"), B = Shader.PropertyToID("_BaseColor"), S = Shader.PropertyToID("_Seed"), P = Shader.PropertyToID("_Power");
        Renderer _r; float _life, _t; Color _c; bool _cool; MaterialPropertyBlock _b; public Mesh Own; public bool Pooled; public MeshFilter Filter; public MeshRenderer Body;
        public void Set(Renderer r, float life, Color c, float seedOrPower, float delay, bool cool = false) { _r = r; _life = life; _c = c; _t = -delay; _cool = cool; if (_b == null) _b = new MaterialPropertyBlock(); else _b.Clear(); _b.SetFloat(S, seedOrPower); _b.SetFloat(P, seedOrPower); Apply(); }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { if (Pooled) FxPool.Back(this); else Destroy(gameObject); return; } Apply(); }
        void Apply() { float k = Mathf.Clamp01(_t / _life), f = _cool ? Mathf.Pow(1f - k, 3f) : 1f - k; _b.SetFloat(T, k); _b.SetColor(C, _r.sharedMaterial.HasFloat(T) ? _c : _c * f); _b.SetColor(B, new Color(_c.r * f, _c.g * f, _c.b * f, Mathf.Clamp01(f * 1.5f))); _r.SetPropertyBlock(_b); }
        void OnDestroy() { if (Own != null) Destroy(Own); }
    }
}
