using UnityEngine;

namespace TypeO
{
    /// <summary>A small field that follows the year (Year.Now.Crop): bare soil, seedlings after the sowing, full height at harvest. Water helps; at harvest every plant that is cut stays gone until the next sowing.</summary>
    public sealed class Field : MonoBehaviour
    {
        public Transform[] Plants = new Transform[0]; public int PerRow = 6; float[] _grown; Vector3[] _size; int _year = -1; float _more; /// <summary>How high the plants stand now, 0..1 (middle of all).</summary>
        public float Height { get { if (_grown == null) return 0f; float s = 0f; foreach (var g in _grown) s += g; return s / _grown.Length; } }
        void Start() { _grown = new float[Plants.Length]; _size = new Vector3[Plants.Length]; for (int i = 0; i < Plants.Length; i++) { _size[i] = Plants[i].localScale; _grown[i] = Goal(i); } _year = Year.Turned; Draw(); }
        float Goal(int i) => Year.Now.Crop <= 0f ? 0f : Mathf.Clamp01(Year.Now.Crop * (0.88f + Mathf.Repeat(i * 0.37f, 1f) * 0.2f));
        void Update()
        {
            if ((_more += Time.deltaTime) < 0.25f) return; if (_year != Year.Turned) { _year = Year.Turned; if (Year.Now.Crop < 0.2f) for (int i = 0; i < _grown.Length; i++) _grown[i] = 0f; }   // cleared in the night after the harvest
            bool cut = Year.Now.Crop >= 1f; for (int i = 0; i < _grown.Length; i++) if (!(cut && _grown[i] <= 0f)) _grown[i] = Mathf.MoveTowards(_grown[i], Goal(i), _more / 40f); _more = 0f; Draw();
        }
        void Draw() { for (int i = 0; i < Plants.Length; i++) { bool on = _grown[i] > 0.01f; if (Plants[i].gameObject.activeSelf != on) Plants[i].gameObject.SetActive(on); if (on) Plants[i].localScale = _size[i] * Mathf.Lerp(0.12f, 1f, _grown[i]); } }
        /// <summary>what: 1 = water, 0 = hands (harvest what is ripe, else weed).</summary>
        public void Work(int row, int what) { if (_grown == null) return; int a = row * PerRow, best = -1; for (int i = a; i < Mathf.Min(a + PerRow, Plants.Length); i++) { if (what == 1) _grown[i] = Mathf.Min(1f, _grown[i] + (_grown[i] > 0f ? 0.02f : 0f)); else if (Year.Now.Crop >= 1f && _grown[i] >= 0.85f && (best < 0 || _grown[i] > _grown[best])) best = i; } if (best >= 0) _grown[best] = 0f; }
    }
}
