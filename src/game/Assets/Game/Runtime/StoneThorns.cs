using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Grave Thorns: stone spikes burst out of the floor one after the other along a line.</summary>
    public sealed class StoneThorns : MonoBehaviour
    {
        static Mesh _cone; HitSpec _h; Actor _by; Color _c; float _t, _s; bool _up;
        static Mesh Cone { get { if (_cone != null) return _cone; const int n = 6; var v = new Vector3[n * 3]; var t = new int[n * 3]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; v[i * 3] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.22f; v[i * 3 + 1] = Vector3.up * 1.5f + new Vector3(0.08f, 0, 0); v[i * 3 + 2] = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.22f; for (int k = 0; k < 3; k++) t[i * 3 + k] = i * 3 + k; } _cone = new Mesh { vertices = v, triangles = t }; _cone.RecalculateNormals(); _cone.RecalculateBounds(); return _cone; } }
        public static void Line(Vector3 at, Vector3 dir, int n, HitSpec h, Actor by, Color c)
        { for (int i = 0; i < n; i++) { var p = at + dir * i * 0.95f; if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var nm, 0.9f, UnityEngine.AI.NavMesh.AllAreas)) break; var g = new GameObject("thorn").AddComponent<StoneThorns>(); g.transform.position = nm.position; g._h = h; g._by = by; g._c = c; g._t = -0.045f * i; g._s = 0.8f + i * 0.09f; } }
        void Start() { for (int i = 0; i < 4; i++) { var o = new GameObject("spike"); o.transform.SetParent(transform, false); o.transform.localPosition = i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 120 + Random.value * 40, 0) * Vector3.forward * 0.35f; o.transform.localRotation = Quaternion.Euler(Random.Range(-22f, 22f), Random.value * 360, Random.Range(-22f, 22f)); o.transform.localScale = Vector3.one * (i == 0 ? _s : _s * Random.Range(0.45f, 0.75f)); o.AddComponent<MeshFilter>().sharedMesh = Cone; o.AddComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("Materials/FxStone"); } transform.localScale = new Vector3(1, 0.001f, 1); }
        void Update()
        {
            _t += Time.deltaTime; if (_t < 0f) return; if (!_up) { _up = true; Strike.Ground(transform.position, 0.45f, _c); if (_h.BaseDamage > 0f) foreach (var a in Actor.Query(transform.position, Vector3.forward, 1f, 360f, Team.Player)) a.TakeHit(_h, _by, transform.position - Vector3.up); Physical.Push(transform.position, Vector3.forward, 1f, 360f, 4f, 1.2f); }
            float k = _t < 0.09f ? _t / 0.09f : _t < 0.9f ? 1f : 1f - (_t - 0.9f) / 0.35f; if (_t > 1.25f) { Destroy(gameObject); return; } transform.localScale = new Vector3(1, Mathf.Max(0.001f, k), 1);
        }
    }
}
