using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Something the villagers really build: every blow of a builder adds the next stone, beam or board. When it is done it stands for a while, then they start the next one.</summary>
    public sealed class BuildSite : MonoBehaviour
    {
        public GameObject[] Parts = new GameObject[0]; public float Rest = 150f; static int _done = -1; float _until, _drop = 1f; Vector3 _at; bool _taking; public int Done => Mathf.Max(0, _done); public static readonly List<BuildSite> All = new List<BuildSite>();
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        void Start() { if (_done < 0) _done = Parts.Length / 3; _done = Mathf.Min(_done, Parts.Length); for (int i = 0; i < Parts.Length; i++) Parts[i].SetActive(i < _done); }
        public void Add()
        {
            if (_taking || _done >= Parts.Length) return; if (_drop < 1f) Parts[_done - 1].transform.localPosition = _at; var p = Parts[_done++]; _at = p.transform.localPosition; p.SetActive(true); _drop = 0f; if (_done < Parts.Length) return;
            _until = Time.time + Rest; var pc = PlayerController.Instance; if (pc != null && (pc.transform.position - transform.position).sqrMagnitude < 900f) Hud.Toast("The builders have finished their storehouse!");
        }
        float _next;
        void Update()
        {
            if (_drop < 1f && _done > 0) { _drop = Mathf.Min(1f, _drop + Time.deltaTime * 3f); float k = 1f - _drop; Parts[_done - 1].transform.localPosition = _at + Vector3.up * (k * k * 0.7f); }
            if (_done >= Parts.Length && !_taking && Time.time > _until) _taking = true; if (!_taking || Time.time < _next) return; _next = Time.time + 0.5f; Parts[--_done].SetActive(false); if (_done <= 0) { _done = 0; _taking = false; }   // the goods move on, the stones are used again
        }
    }
}
