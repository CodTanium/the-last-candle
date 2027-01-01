using UnityEngine;

namespace TypeO
{
    /// <summary>Four-pointed flash that faces the camera, for 0.13 s. Comes from FxPool and goes back there.</summary>
    public sealed class FlashQuad : MonoBehaviour
    {
        static readonly int Base = Shader.PropertyToID("_BaseColor"); public Renderer Body; float _s, _t; Color _c; MaterialPropertyBlock _b; Quaternion _roll;
        public void Set(float size, Color c) { _s = size; _c = c; _t = 0f; _b ??= new MaterialPropertyBlock(); _roll = Quaternion.Euler(0, 0, Random.Range(0f, 90f)); LateUpdate(); }
        void LateUpdate() { _t += Time.unscaledDeltaTime; float k = _t / 0.13f; if (k >= 1f) { FxPool.Back(this); return; } var cam = Camera.main; if (cam != null) transform.rotation = cam.transform.rotation * _roll; transform.localScale = Vector3.one * _s * (0.5f + k) * 1.6f; _b.SetColor(Base, _c * 2.5f * (1f - k)); Body.SetPropertyBlock(_b); }
    }
}
