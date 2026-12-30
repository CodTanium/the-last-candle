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

        public static readonly System.Collections.Generic.List<Grazer> All = new System.Collections.Generic.List<Grazer>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        /// <summary>Half the width of the body: how near anybody may come.</summary>
        public float Wide => Kind switch { "cow" => 0.6f, "camel" => 0.65f, "tapir" => 0.45f, "capybara" => 0.36f, "sheep" or "goat" => 0.34f, "pig" => 0.36f, "dog" => 0.24f, "cat" => 0.14f, _ => 0.15f };
        /// <summary>A big animal is a solid thing: the hero is stopped by it and people walk round it.</summary>
        void Solid()
        {
            if (Wide < 0.3f || GetComponentInChildren<Collider>() != null) return; float k = Mathf.Max(0.01f, transform.lossyScale.x), len = Mathf.Max(Wide * 2.2f, Legs.Length == 4 ? Mathf.Abs(transform.InverseTransformPoint(Legs[0].position).z - transform.InverseTransformPoint(Legs[2].position).z) * k + Wide * 1.2f : 0f), high = Hip * 1.5f;
            var c = gameObject.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = Wide * 0.8f / k; c.height = len / k; c.center = Vector3.up * Mathf.Max(high * 0.6f, Wide * 0.8f) / k; var o = gameObject.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.radius = Wide / k; o.height = 1.5f / k; o.center = Vector3.up * 0.75f / k; o.carving = false;
        }
        /// <summary>One step: never off the walking floor (walls, fences, houses) and never into another animal or a person.</summary>
        void Step(Vector3 by, float dt)
        {
            var push = Vector3.zero; void From(Vector3 o, float r) { var e = transform.position - o; if (Mathf.Abs(e.y) > 1.5f) return; e.y = 0; float m = e.magnitude; r += Wide; if (m < r) push += (m > 0.02f ? e / m : transform.right) * (r - m) * 5f; }
            foreach (var g in All) if (g != this) From(g.transform.position, g.Wide); foreach (var v in Villager.All) From(v.transform.position, 0.3f); foreach (var n in Npc.All) if (n != null) From(n.transform.position, 0.4f); by += Vector3.ClampMagnitude(push, 1.6f) * dt; if (by.sqrMagnitude < 1e-9f) return;
            var to = transform.position + by; if (NavMesh.Raycast(transform.position, to, out var hit, NavMesh.AllAreas)) { if (!hit.hit || (hit.position - transform.position).WithY(0).sqrMagnitude > by.sqrMagnitude + 1e-4f) to = transform.position; else to = new Vector3(hit.position.x, transform.position.y, hit.position.z) - by.normalized * 0.01f; if (_go && (to - transform.position).magnitude < by.magnitude * 0.3f && (_held += dt) > 0.6f) { _held = 0; _go = false; _speed = 0; _next = Time.time + 1f; } } else _held = 0; if (Led < 0f) to.y = Mathf.MoveTowards(to.y, Floor(to), 1.2f * dt); if (Led < 0f && !Flat(to) && Flat(transform.position)) { to = transform.position; if (_go && (_held += dt) > 0.6f) { _held = 0; _go = false; _speed = 0; _next = Time.time + 1f; } } _stuck = (to - transform.position).magnitude < by.magnitude * 0.4f; transform.position = to;
        }
        float _held; bool _stuck;   // _stuck: something stands in the way, the legs stop too

        static readonly RaycastHit[] _hits = new RaycastHit[8]; static int _mask;
        /// <summary>The height of the ground here: an animal steps on a low stone and does not stand inside it.</summary>
        float Floor(Vector3 p)
        {
            if (!NavMesh.SamplePosition(p, out var h, 0.45f, NavMesh.AllAreas)) return p.y; if (_mask == 0) _mask = LayerMask.GetMask("Default", "Ground"); int n = Physics.RaycastNonAlloc(new Vector3(p.x, h.position.y + 0.3f, p.z), Vector3.down, _hits, 0.6f, _mask, QueryTriggerInteraction.Ignore); float y = float.MinValue;
            for (int i = 0; i < n; i++) if (_hits[i].point.y > y && _hits[i].point.y < h.position.y + 0.12f && !_hits[i].transform.IsChildOf(transform)) y = _hits[i].point.y; return y > float.MinValue ? y : p.y;   // the walking floor says which height counts, the ground itself says it exactly
        }
        /// <summary>Is the floor here about as high as the animal stands?</summary>
        static bool Flat(Vector3 p) => NavMesh.SamplePosition(p, out var h, 0.45f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - p.y) < 0.24f && (h.position - p).WithY(0).sqrMagnitude < 0.04f;
        /// <summary>A place on the walking floor where nothing stands: here, or the nearest one in rings around.</summary>
        void Clear()
        {
            float r = Mathf.Clamp(Wide, 0.12f, 0.4f); int mask = LayerMask.GetMask("Default", "Ground"); bool Free(Vector3 p) => !Physics.CheckCapsule(p + Vector3.up * (0.3f + r), p + Vector3.up * Mathf.Max(0.31f + r, 1.1f - r), r, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < 60; i++) { float a = i * 2.4f, m = 0.3f * Mathf.Sqrt(i) * 1.5f; var p = transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * m; if (!NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - transform.position.y) > 0.35f || i < 50 && NavMesh.FindClosestEdge(h.position, out var edge, NavMesh.AllAreas) && edge.distance < 0.12f) continue; var q = new Vector3(h.position.x, transform.position.y, h.position.z); q.y = Floor(q); if (Free(q)) { transform.position = q; return; } }
        }

        void Start() { if (Led < 0f) Clear(); Solid(); _home = _to = transform.position; _seed = Random.Range(0f, 50f); _next = Time.time + Random.Range(0f, 5f); _skin = GetComponentInChildren<Renderer>(); if (Body == null) { enabled = false; return; } _body0 = Body.localPosition; _neck0 = Neck.localRotation; _tail0 = Tail.localRotation; _leg0 = System.Array.ConvertAll(Legs, l => l.localRotation); _shin0 = System.Array.ConvertAll(Shins, l => l.localRotation); }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; float dt = Time.deltaTime, t = Time.time + _seed; var d = (transform.position - pc.transform.position).WithY(0); float far = d.magnitude; if (far > 45f && Led < 0f) return; bool friend = false; if (Led >= 0f) { _go = Led > 0.05f; _speed = Led; _next = t + 9f; if (!_go && Time.time > _look) _want = Random.value; } else {
            friend = Kind == "dog" && far < 9f && (pc.transform.position - _home).WithY(0).magnitude < 14f; if (friend) { if (far > 2.4f && Time.time > _next) { Go(pc.transform.position + d.normalized * 1.7f, far > 5f ? 3.4f : 1.6f); _next = Time.time + 0.5f; } else if (far < 1f && !_go) Go(transform.position + d.normalized * 1.6f, 1.4f); }
            else if (far < (Bird ? 2.2f : Kind == "cow" ? 1.6f : 1.4f) && _speed < Walk * 1.8f) Go(transform.position + d.normalized * 3.5f, Bird ? 3.4f : Kind == "cow" ? 1.6f : 2.6f); else if (!_go && Time.time > _next) Go(_home + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)), Walk);
            var by = Vector3.zero; if (_go)
            {
                var s = (_to - transform.position).WithY(0); if (s.magnitude < 0.15f) { _go = false; _speed = 0; _next = Time.time + Random.Range(2f, 9f); _want = Random.value; } else { float turn = Vector3.Angle(transform.forward.WithY(0), s); transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(s), (90f + 140f * _speed) * dt); if (turn < 50f) by = transform.forward.WithY(0).normalized * Mathf.Min(_now * dt, s.magnitude); }
            }
            Step(by, dt);
            } _now = Mathf.MoveTowards(_now, _go ? Led >= 0f ? _speed : _stuck ? 0.12f : _speed : 0f, 4f * dt); _stuck = false; if (_skin != null && !_skin.isVisible) return;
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
