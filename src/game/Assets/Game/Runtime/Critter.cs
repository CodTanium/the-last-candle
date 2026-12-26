using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Rats: sit, sniff, and run for the dark when anyone comes close.</summary>
    public sealed class Critter : MonoBehaviour
    {
        NavMeshPath _p; Vector3 _to; bool _go; float _next, _speed; Vector3 _home; void Start() { _home = _to = transform.position; _next = Time.time + Random.Range(0.5f, 4f); }
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var d = (transform.position - pc.transform.position).WithY(0f); float m = d.sqrMagnitude; if (m > 700f) return;
            if (m < 12f && (!_go || _speed < 4f)) Run(transform.position + Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * d.normalized * 5f, 5.5f); else if (!_go && Time.time > _next) Run(_home + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)), 1.4f);
            if (!_go) return; var s = (_to - transform.position).WithY(0f); if (s.magnitude < 0.1f) { _go = false; _next = Time.time + Random.Range(1f, 5f); return; }
            transform.position += s.normalized * Mathf.Min(_speed * Time.deltaTime, s.magnitude); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(s), 14f * Time.deltaTime); transform.GetChild(0).localEulerAngles = new Vector3(transform.GetChild(0).localEulerAngles.x, transform.GetChild(0).localEulerAngles.y, Mathf.Sin(Time.time * _speed * 9f) * 5f);
        }
        void Run(Vector3 to, float v) { if (!NavMesh.SamplePosition(to, out var h, 2f, NavMesh.AllAreas) || NavMesh.Raycast(transform.position, h.position, out var hit, NavMesh.AllAreas) && (hit.position - transform.position).sqrMagnitude < 1f) return; _to = NavMesh.Raycast(transform.position, h.position, out hit, NavMesh.AllAreas) ? hit.position : h.position; _speed = v; _go = true; }
    }
}
