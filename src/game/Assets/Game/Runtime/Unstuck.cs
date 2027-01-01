using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// Esc > Unstuck. First press: the nearest free floor from which one can really walk on. Again within 30 seconds: the nearest waypoint, checkpoint or the start of the map (not in a fight).
    /// "Can walk on" is measured from places where the hero walked in the last minute, so a gap behind a crate does not count and nobody leaves a locked room.
    /// </summary>
    public sealed class Unstuck : MonoBehaviour
    {
        const float Wait = 5f, Again = 30f, Far = 14f; const int Keep = 12;
        static readonly List<Vector3> _walked = new List<Vector3>(); static float _last = -99f; static readonly Collider[] _hits = new Collider[16]; static NavMeshPath _path; float _next;

        void Start() { _walked.Clear(); _last = -99f; }
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 1f; var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return;
            if (!NavMesh.SamplePosition(pc.transform.position, out var h, 0.5f, NavMesh.AllAreas) || _walked.Count > 0 && (_walked[_walked.Count - 1] - h.position).sqrMagnitude < 9f) return;
            _walked.Add(h.position); if (_walked.Count > Keep) _walked.RemoveAt(0);
        }

        static bool Leads(Vector3 a, Vector3 b) => NavMesh.CalculatePath(a, b, NavMesh.AllAreas, _path ??= new NavMeshPath()) && _path.status == NavMeshPathStatus.PathComplete;
        /// <summary>A place with room around it: from here one can walk at least five metres away.</summary>
        static bool Roomy(Vector3 p)
        {
            for (int i = 0; i < 8; i++) if (NavMesh.SamplePosition(p + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 6f, out var h, 1f, NavMesh.AllAreas) && (h.position - p).WithY(0f).sqrMagnitude > 25f && Leads(p, h.position)) return true;
            return false;
        }
        /// <summary>The hero fits here: nothing solid where the body will be.</summary>
        static bool Fits(Vector3 p, Transform hero)
        {
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.6f, p + Vector3.up * 1.5f, 0.42f, _hits, ~0, QueryTriggerInteraction.Ignore); if (n == _hits.Length) return false;
            for (int i = 0; i < n; i++) if (!_hits[i].transform.IsChildOf(hero)) return false; return DeathPit.At(p, 0.8f) == null;
        }
        /// <summary>The nearest good place, at least one step away.</summary>
        public static bool Near(PlayerController pc, out Vector3 to)
        {
            var p = pc.transform.position; to = p; if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var under, 80f, LayerMask.GetMask("Default", "Ground"), QueryTriggerInteraction.Ignore) && p.y - under.point.y > 1.5f) p = under.point;   // hanging in the air: search on the ground below
            var from = new List<Vector3>(); for (int i = _walked.Count - 1; i >= 0; i--) if (Roomy(_walked[i])) from.Add(_walked[i]); if (from.Count == 0) from.AddRange(Safe());
            foreach (var a in from.Take(3))
            {
                var spots = new List<Vector3>();
                for (float r = 1.5f; r <= Far; r += 1f) for (int i = 0, n = Mathf.CeilToInt(r * 4f); i < n; i++) if (NavMesh.SamplePosition(p + Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward * r, out var h, 1.5f, NavMesh.AllAreas) && (h.position - pc.transform.position).sqrMagnitude > 1f) spots.Add(h.position);
                int tries = 0; foreach (var s in spots.OrderBy(s => (s - p).sqrMagnitude)) { if (!Fits(s, pc.transform)) continue; if (Leads(s, a)) { to = s; return true; } if (++tries > 150) break; }
            }
            return false;
        }
        static IEnumerable<Vector3> Safe()
        {
            var pc = PlayerController.Instance; var l = Ways.All.Where(s => s.Lit).Select(s => s.At).ToList(); var start = FindFirstObjectByType<PlayerStart>(); if (start != null && Guide.Ground(start.transform.position, out var g)) l.Add(g); return l.OrderBy(a => (a - pc.transform.position).sqrMagnitude);
        }

        /// <summary>Use it. False = not now; the reason stands on the screen.</summary>
        public static bool Go()
        {
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive || Flight.On) { Hud.Toast("Not now"); return false; } float ago = Time.time - _last; if (ago < Wait) { Hud.Toast($"Wait {Mathf.CeilToInt(Wait - ago)} seconds"); return false; }
            Vector3 to; string word = "Back on your feet. Still stuck? Use it again";
            if (ago < Again || !Near(pc, out to))
            {
                var why = Ways.Danger; if (why != "") { Hud.Toast(why); return false; } var l = Safe().ToList(); if (l.Count == 0) { Hud.Toast("There is no safe place here"); return false; } to = l[0]; word = "Back at a safe place";
            }
            AutoRun.Stop(""); FarmAuto.Stop(""); pc.Runner.Interrupt(); pc.Teleport(to); CameraRig.Snap(); Particles.Puff(to, 1.2f); Sfx.Play("key", to, 0.4f, 1.2f); Hud.Toast(word); Guide.Refresh(); _last = Time.time; return true;
        }
    }
}
