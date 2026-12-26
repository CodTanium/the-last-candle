using UnityEngine;

namespace TypeO
{
    /// <summary>A small field: plants grow with time and faster with water; a full-grown row is harvested and starts again.</summary>
    public sealed class Field : MonoBehaviour
    {
        public Transform[] Plants = new Transform[0]; public int PerRow = 6; float[] _grown; Vector3[] _size;
        void Start() { _grown = new float[Plants.Length]; _size = new Vector3[Plants.Length]; for (int i = 0; i < Plants.Length; i++) { _size[i] = Plants[i].localScale; _grown[i] = Mathf.Repeat(0.25f + i / PerRow * 0.27f, 1f) + Random.value * 0.08f; } }
        void Update() { for (int i = 0; i < Plants.Length; i++) { _grown[i] = Mathf.Min(1.05f, _grown[i] + Time.deltaTime / 260f); Plants[i].localScale = _size[i] * Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(_grown[i])); } }
        /// <summary>what: 1 = water, 0 = hands (harvest what is ripe, else weed).</summary>
        public void Work(int row, int what) { if (_grown == null) return; int a = row * PerRow, best = -1; for (int i = a; i < Mathf.Min(a + PerRow, Plants.Length); i++) { if (what == 1) _grown[i] += 0.05f; else if (_grown[i] >= 0.98f && (best < 0 || _grown[i] > _grown[best])) best = i; } if (best >= 0) _grown[best] = 0f; }
    }
}
