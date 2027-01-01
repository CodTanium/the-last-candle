using UnityEngine;

namespace TypeO
{
    /// <summary>Thins a line of lightning out and switches it off; the line waits for the next bolt.</summary>
    public sealed class BoltFade : MonoBehaviour
    {
        LineRenderer _l; float _t; public void Begin() { if (_l == null) _l = GetComponent<LineRenderer>(); _t = 0.18f; _l.enabled = true; _l.widthMultiplier = 0.16f; }
        void Update() { if (_l == null || !_l.enabled) return; _t -= Time.deltaTime; _l.widthMultiplier = 0.16f * Mathf.Clamp01(_t / 0.18f); if (_t <= 0f) _l.enabled = false; }
    }
}
