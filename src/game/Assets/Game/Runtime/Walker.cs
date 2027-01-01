using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Someone who walks along a line of points and then stands, looks about, or is gone. No thinking, no path search: passengers and caravan folk.</summary>
    public sealed class Walker : MonoBehaviour
    {
        public string Look = "villager_m"; public float Pace = 1.4f; Transform _body; CharacterVisual _v; ActPlayer _act; Vector3[] _way; int _i; bool _hide; float _wait; public bool Moving => _way != null; public string Rest = "";
        void Awake0() { if (_body != null) return; _body = new GameObject("Body").transform; _body.SetParent(transform, false); _v = Folk.Wear(_body, Look); _act = _body.gameObject.AddComponent<ActPlayer>(); }
        public void Go(Vector3[] way, bool hideAtEnd, float wait = 0f, bool jump = false) { gameObject.SetActive(true); Awake0(); if (jump) { transform.position = way[0]; if (way.Length > 1) Face(way[1] - way[0], 1f); } _way = way; _i = jump ? 1 : 0; _hide = hideAtEnd; _wait = wait; _act.Stop(); }
        public void Stand(Vector3 at, float yaw, string clip = "") { gameObject.SetActive(true); Awake0(); _way = null; transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rest = clip; }
        void Face(Vector3 d, float k) { d.y = 0; if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), k); }
        void Update()
        {
            if (_body == null) return; if (_way == null) { _v?.Stepping(Vector3.zero); if (Rest != "" && _act.Now == "") _act.Play(Rest); return; } if (_wait > 0f) { _wait -= Time.deltaTime; _v?.Stepping(Vector3.zero); return; }
            var d = _way[_i] - transform.position; float step = Pace * Time.deltaTime; if (d.magnitude <= step) { transform.position = _way[_i]; if (++_i >= _way.Length) { _way = null; if (_hide) gameObject.SetActive(false); return; } } else transform.position += d.normalized * step; Face(d, 1f - Mathf.Exp(-9f * Time.deltaTime)); _v?.Stepping(d.normalized * Pace);
        }
    }
}
