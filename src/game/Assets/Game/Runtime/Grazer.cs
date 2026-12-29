using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The animals of the village: they graze or peck, walk a little, look round, and make room for big feet. The dog comes to say hello.
    /// The legs follow the ground that is really covered, so the feet do not slide. The bones come from the editor (AnimalBuilder).
    /// </summary>
    public sealed class Grazer : MonoBehaviour
    {
        public string Kind = "sheep"; public float Hip = 0.4f; public Transform Body, Neck, Tail; public Transform[] Legs = new Transform[0], Shins = new Transform[0];
        /// <summary>Set by whoever leads it (the caravan): metres a second. Below zero = it goes its own way.</summary>
        public float Led = -1f; Vector3 _home, _to, _body0; float _next, _speed, _now, _phase, _down, _want, _look, _lookTo, _wag; bool _go; Quaternion[] _leg0, _shin0; Quaternion _neck0, _tail0; Renderer _skin; float _seed;
        bool Bird => Legs.Length == 2; bool Pet => Kind is "dog" or "cat"; float Walk => Kind switch { "cow" => 0.8f, "camel" => 1.2f, "tapir" => 1f, "capybara" => 0.8f, "sheep" or "goat" => 0.9f, "pig" => 0.8f, "dog" => 1.3f, "cat" => 0.9f, _ => 0.6f };

        void Start() { _home = _to = transform.position; _seed = Random.Range(0f, 50f); _next = Time.time + Random.Range(0f, 5f); _skin = GetComponentInChildren<Renderer>(); if (Body == null) { enabled = false; return; } _body0 = Body.localPosition; _neck0 = Neck.localRotation; _tail0 = Tail.localRotation; _leg0 = System.Array.ConvertAll(Legs, l => l.localRotation); _shin0 = System.Array.ConvertAll(Shins, l => l.localRotation); }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; float dt = Time.deltaTime, t = Time.time + _seed; var d = (transform.position - pc.transform.position).WithY(0); float far = d.magnitude; if (far > 45f && Led < 0f) return; bool friend = false; if (Led >= 0f) { _go = Led > 0.05f; _speed = Led; _next = t + 9f; if (!_go && Time.time > _look) _want = Random.value; } else {
            friend = Kind == "dog" && far < 9f && (pc.transform.position - _home).WithY(0).magnitude < 14f; if (friend) { if (far > 2.4f && Time.time > _next) { Go(pc.transform.position + d.normalized * 1.7f, far > 5f ? 3.4f : 1.6f); _next = Time.time + 0.5f; } else if (far < 1f && !_go) Go(transform.position + d.normalized * 1.6f, 1.4f); }
            else if (far < (Bird ? 2.2f : Kind == "cow" ? 1.6f : 1.4f) && _speed < Walk * 1.8f) Go(transform.position + d.normalized * 3.5f, Bird ? 3.4f : Kind == "cow" ? 1.6f : 2.6f); else if (!_go && Time.time > _next) Go(_home + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)), Walk);
            if (_go)
            {
                var s = (_to - transform.position).WithY(0); if (s.magnitude < 0.15f) { _go = false; _speed = 0; _next = Time.time + Random.Range(2f, 9f); _want = Random.value; } else { float turn = Vector3.Angle(transform.forward.WithY(0), s); transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(s), (90f + 140f * _speed) * dt); if (turn < 50f) transform.position += transform.forward.WithY(0).normalized * Mathf.Min(_now * dt, s.magnitude); }
            }
            } _now = Mathf.MoveTowards(_now, _go ? _speed : 0f, 4f * dt); if (_skin != null && !_skin.isVisible) return;
            // legs: a standing foot goes back exactly as fast as the body goes on; diagonal legs go together
            float move = Mathf.Clamp01(_now / (Walk * 0.6f)), run = Mathf.InverseLerp(Walk, Walk * 2.6f, _now), swing = Mathf.Lerp(24f, 36f, run) * move; _phase += _now * dt / (Hip * Mathf.Max(8f, swing) * Mathf.Deg2Rad * 0.92f);
            for (int i = 0; i < Legs.Length; i++) { float p = _phase + (Kind == "camel" ? (i % 2 == 0 ? 0f : Mathf.PI) + (i >= 2 ? 0.5f : 0f) : (i == 0 || i == 3 ? 0f : Mathf.PI) + (i >= 2 ? -0.45f * (1f - run) : 0f));   /* a camel moves both legs of one side together */ Legs[i].localRotation = _leg0[i] * Quaternion.Euler(-Mathf.Sin(p) * swing, 0, 0); float lift = Mathf.Max(0f, Mathf.Cos(p)); Shins[i].localRotation = _shin0[i] * Quaternion.Euler(lift * (Bird ? 55f : 42f) * move, 0, 0); }
            Body.localPosition = _body0 + Vector3.up * (Mathf.Abs(Mathf.Sin(_phase)) * 0.035f * Hip * (1f + 2f * run) * move / Mathf.Max(0.01f, transform.localScale.y) + Mathf.Sin(t * 1.7f) * 0.004f * Hip); Body.localRotation = Quaternion.Euler(Mathf.Sin(_phase * 2f) * 1.4f * move, 0, Mathf.Sin(_phase) * 1.8f * move);
            // head: grass, seeds, or a look round
            if (Time.time > _look) { _look = Time.time + Random.Range(1.5f, 5f); _lookTo = Random.Range(-35f, 35f); } float eat = _go || Pet ? 0f : _want < 0.7f ? 1f : 0f; _down = Mathf.MoveTowards(_down, eat, dt * (Bird ? 3f : 0.8f)); float pitch;
            if (Bird) { float beat = Mathf.Repeat(t * 1.6f, 4f); pitch = _down * (beat < 2f ? 78f * Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) : 8f) + Mathf.Sin(_phase * 2f) * 11f * move; } else pitch = _down * (Kind == "pig" ? 26f : Kind == "cow" ? 62f : Kind == "camel" ? 24f : 66f) + _down * Mathf.Sin(t * 5.5f) * 2.5f + Mathf.Sin(_phase * 2f) * 3f * move;
            float side = _lookTo; if ((friend || Kind == "cat" && far < 7f) && !_go) side = Mathf.Clamp(Vector3.SignedAngle(transform.forward.WithY(0), -d, Vector3.up), -55f, 55f); _wag = Mathf.Lerp(_wag, side * (1f - _down) * (1f - 0.6f * move), 1f - Mathf.Exp(-4f * dt)); Neck.localRotation = _neck0 * Quaternion.Euler(pitch, _wag, 0);
            float wag = Kind == "dog" ? Mathf.Sin(t * (friend ? 17f : 6f)) * (friend ? 38f : 14f) : Kind == "cow" ? Mathf.Sin(t * 1.4f) * Mathf.Max(0f, Mathf.Sin(t * 0.37f)) * 30f : Kind == "cat" ? Mathf.Sin(t * 1.1f) * 16f : Mathf.Sin(t * 9f) * Mathf.Max(0f, Mathf.Sin(t * 0.8f)) * 16f; Tail.localRotation = _tail0 * (Kind == "cow" ? Quaternion.Euler(0, 0, wag) : Quaternion.Euler(0, wag, 0));
        }

        /// <summary>A new place to live (the way to the water in the evening): it walks there and grazes there.</summary>
        public void Live(Vector3 at) { _home = at; Go(at, Walk * 1.3f); }
        void Go(Vector3 p, float v) { if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas)) return; if (NavMesh.Raycast(transform.position, h.position, out var hit, NavMesh.AllAreas)) h.position = hit.position; _to = h.position.WithY(0); _go = true; _speed = v; }
    }
}
