using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Sheep and hens: nibble, wander a little, hop away from big feet.</summary>
    public sealed class Grazer : MonoBehaviour
    {
        public bool Hen; Vector3 _home, _to; float _next, _speed; bool _go; Transform _b; void Start() { _home = _to = transform.position; _b = transform.GetChild(0); _next = Time.time + Random.Range(0f, 5f); }
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; float dt = Time.deltaTime, t = Time.time + _home.x; var d = (transform.position - pc.transform.position).WithY(0); if (d.magnitude < (Hen ? 2.2f : 1.5f) && _speed < 2f) Go(transform.position + d.normalized * 3.5f, Hen ? 4f : 2.4f); else if (!_go && Time.time > _next) Go(_home + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)), Hen ? 0.9f : 0.6f);
            if (_go) { var s = (_to - transform.position).WithY(0); if (s.magnitude < 0.12f) { _go = false; _speed = 0; _next = Time.time + Random.Range(1.5f, 7f); } else { transform.position += s.normalized * Mathf.Min(_speed * dt, s.magnitude); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(s), 7f * dt); } }
            float hop = _go ? Mathf.Abs(Mathf.Sin(t * (Hen ? 14f : 8f))) * (Hen ? 0.05f : 0.06f) : 0f; float peck = _go ? 0f : Hen ? Mathf.Max(0, Mathf.Sin(t * 1.3f)) * (18f + 14f * Mathf.Sin(t * 11f)) : Mathf.Max(0, Mathf.Sin(t * 0.7f)) * 9f; _b.localPosition = Vector3.up * hop; _b.localRotation = Quaternion.Slerp(_b.localRotation, Quaternion.Euler(peck, 0, _go ? Mathf.Sin(t * 8f) * 4f : 0), 10f * dt);
        }
        void Go(Vector3 p, float v) { if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) return; if (NavMesh.Raycast(transform.position, h.position, out var hit, NavMesh.AllAreas)) h.position = hit.position; _to = h.position.WithY(0); _go = true; _speed = v; }
    }
}
