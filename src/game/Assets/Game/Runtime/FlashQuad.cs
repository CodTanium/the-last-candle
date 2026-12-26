using UnityEngine;

namespace TypeO
{
    /// <summary>Four-pointed flash that faces the camera, for 0.13 s.</summary>
    public sealed class FlashQuad : MonoBehaviour
    {
        Renderer _r; float _s, _t; Color _c; MaterialPropertyBlock _b; Quaternion _roll;
        public void Set(Renderer r, float size, Color c) { _r = r; _s = size; _c = c; _b = new MaterialPropertyBlock(); _roll = Quaternion.Euler(0, 0, Random.Range(0f, 90f)); LateUpdate(); }
        void LateUpdate() { _t += Time.unscaledDeltaTime; float k = _t / 0.13f; if (k >= 1f) { Destroy(gameObject); return; } if (Camera.main != null) transform.rotation = Camera.main.transform.rotation * _roll; transform.localScale = Vector3.one * _s * (0.5f + k) * 1.6f; _b.SetColor("_BaseColor", _c * 2.5f * (1f - k)); _r.SetPropertyBlock(_b); }
    }
}
