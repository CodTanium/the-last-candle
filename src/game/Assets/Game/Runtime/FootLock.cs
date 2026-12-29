using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A foot that touches the ground stays where it is until the clip lifts it: two-bone leg solve on top of any animation.
    /// Works on every skeleton with foot, calf and thigh. People also stand on what is really under each foot: on steps and slopes the foot goes up or down and tilts with the ground, and the pelvis sinks as far as the lower foot needs.
    /// The leg that swings is not solved from the foot: the hip turns it, the knee folds, the foot follows.
    /// </summary>
    public sealed class FootLock : MonoBehaviour
    {
        sealed class Leg { public Transform Foot, Knee, Hip; public float Low = float.MaxValue, W; public bool Down; public Vector3 At, Off, Up = Vector3.up; public float Rise, Tilt, Peak; public bool Lost; }
        Leg[] _legs; float _tall, _len; Transform _root; Vector3 _was; public static int Holds;
        /// <summary>A foot has just come down: where, and which one (0 left, 1 right). For dust, prints and sound.</summary>
        public System.Action<Vector3, int> Planted;
        /// <summary>Below 1: the feet swing less far to the front and back (shorter steps with the same pose).</summary>
        public float Short = 1f;

        public static void Add(CharacterVisual v, Transform root, float tall)
        {
            var feet = Feet(v); if (feet == null) return; var f = v.gameObject.AddComponent<FootLock>(); f._root = root; f._tall = tall; f._human = v.Animator != null && v.Animator.isHuman; f._legs = new Leg[feet.Length]; for (int i = 0; i < feet.Length; i++) f._legs[i] = new Leg { Foot = feet[i], Knee = feet[i].parent, Hip = feet[i].parent.parent };
        }
        static Transform[] Feet(CharacterVisual v)
        {
            var a = v.Animator; if (a == null) return null; if (a.isHuman) { var l = a.GetBoneTransform(HumanBodyBones.LeftFoot); var r = a.GetBoneTransform(HumanBodyBones.RightFoot); return l != null && r != null ? new[] { l, r } : null; }
            Transform lf = null, rf = null; foreach (var s in v.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var b in s.bones) { if (b == null || b.parent == null || b.parent.parent == null) continue; var n = b.name.ToLowerInvariant(); if (!n.EndsWith("foot") && n != "foot.l" && n != "foot.r") continue; if (n.EndsWith(".l") || n.Contains("left") || n.Contains(" l ")) lf = b; else if (n.EndsWith(".r") || n.Contains("right") || n.Contains(" r ")) rf = b; }
            return lf != null && rf != null && lf != rf ? new[] { lf, rf } : null;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _legs == null || _root == null) return; var pos = _root.position; var v = (pos - _was) / dt; _was = pos; v.y = 0f; float speed = v.magnitude; bool walks = speed > 0.25f && speed < 12f;
            bool ground = Ground(walks, dt);
            for (int n = 0; n < _legs.Length; n++)
            {
                var g = _legs[n]; if (g.Foot == null) continue; var p = g.Foot.position; if (_human && walks && BodyRules.On) Swing(g, n, pos, v / speed, speed, dt); else if (_human && walks) Narrow(g, n, pos, v / speed, speed); p = g.Foot.position; if (Short < 0.99f && walks && !(_human && BodyRules.On)) { var way = v / speed; p -= way * (Vector3.Dot(p - pos, way) * (1f - Short)); Reach(g, p); p = g.Foot.position; } float h = p.y - pos.y - _sink - _base; if (walks) g.Low = Mathf.Min(g.Low + 0.03f * _tall * dt, h); float lift = h - g.Low; bool near = walks && g.Low < 1e6f && lift < (g.Down ? 0.05f : 0.03f) * _tall; if (lift > 0.05f * _tall || !walks) g.Lost = false; if (g.Lost && BodyRules.On) near = false;
                if (near && !g.Down) { g.Down = true; g.At = p + g.Off * Mathf.SmoothStep(0f, 1f, g.W); Holds++; Planted?.Invoke(p, n); } else if (!near) g.Down = false; if (g.Down) { var o = g.At - p; o.y = 0f; float max = 0.2f * _tall; if (o.magnitude > max) { g.Down = false; g.Lost = true; o = o.normalized * max; } g.Off = o; g.W = 1f; } else { g.W = Mathf.MoveTowards(g.W, 0f, dt * 7f); }
                if (g.W > 0.001f) Reach(g, p + g.Off * Mathf.SmoothStep(0f, 1f, g.W));
                if (!ground) continue; if (Mathf.Abs(g.Rise) > 0.002f || _sink < -0.002f) Reach(g, g.Foot.position + Vector3.up * (g.Rise - _sink)); g.Tilt = Mathf.MoveTowards(g.Tilt, g.Down || !walks ? 1f : 0f, dt * 9f); if (g.Up.y < 0.9995f && g.Tilt > 0.01f) g.Foot.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, g.Up), g.Tilt) * g.Foot.rotation;
            }
        }

        /// <summary>Standing still also asks the ground (the hero). Others only while they walk: they sit and lie on things.</summary>
        public bool Stand; float _sink, _base; static int _mask; static readonly RaycastHit[] _hits = new RaycastHit[6]; Animator _anim; static readonly int Loco = Animator.StringToHash("Locomotion"); public float Sink => _sink; public float Rise(int n) => _legs[n].Rise; /// <summary>This foot stands now.</summary>
        public bool Down(int n) => _legs[n].Down;
        /// <summary>How high the ground under each foot is, compared with the ground under the body. The pelvis goes down for the lower foot and never up.</summary>
        bool Ground(bool walks, float dt)
        {
            if (!_human) return false; if (_anim == null) _anim = GetComponent<CharacterVisual>().Animator; if (_mask == 0) _mask = LayerMask.GetMask("Default", "Ground"); int state = (_anim.IsInTransition(0) ? _anim.GetNextAnimatorStateInfo(0) : _anim.GetCurrentAnimatorStateInfo(0)).shortNameHash;
            bool on = BodyRules.On && (Stand || walks && BodyGait.Near(_root.position)) && state == Loco; float y = _root.position.y; if (on) { int c0 = Physics.RaycastNonAlloc(new Vector3(_root.position.x, y + 0.3f * _tall, _root.position.z), Vector3.down, _hits, 0.45f * _tall, _mask, QueryTriggerInteraction.Ignore); float b0 = -99f; for (int i = 0; i < c0; i++) if (_hits[i].rigidbody == null && !(_hits[i].collider is CharacterController) && _hits[i].normal.y > 0.7f) b0 = Mathf.Max(b0, _hits[i].point.y); if (b0 > -90f && Mathf.Abs(b0 - y) < 0.08f * _tall) _base = Mathf.Lerp(_base, b0 - y, 1f - Mathf.Exp(-6f * dt)); } else _base = Mathf.Lerp(_base, 0f, 1f - Mathf.Exp(-6f * dt)); y += _base; float low = 0f, k = 1f - Mathf.Exp(-16f * dt); bool any = Mathf.Abs(_sink) > 0.001f;
            foreach (var g in _legs)
            {
                float want = 0f; var up = Vector3.up; if (on && g.Foot != null)
                {
                    var p = g.Foot.position; int c = Physics.RaycastNonAlloc(new Vector3(p.x, y + 0.3f * _tall, p.z), Vector3.down, _hits, 0.55f * _tall, _mask, QueryTriggerInteraction.Ignore); float best = -99f; for (int i = 0; i < c; i++) { var h = _hits[i]; if (h.rigidbody != null || h.collider is CharacterController || h.normal.y < 0.7f || h.point.y <= best) continue; best = h.point.y; up = h.normal; } if (best > -90f) want = best - y;
                    if (Mathf.Abs(want) < 0.012f * _tall) want = 0f; if (want > 0.2f * _tall) { want = 0f; up = Vector3.up; } want = Mathf.Max(want, -0.16f * _tall); if (walks && want < 0f) want *= 1f - Mathf.InverseLerp(0.05f * _tall, 0.2f * _tall, p.y - y);   // only the foot that comes down reaches for the lower step; the one in the air does not pull the hips
                    if (up.y < 0.9f) up = Vector3.RotateTowards(Vector3.up, up, BodyRules.FootTilt * Mathf.Deg2Rad, 0f);
                }
                g.Rise = Mathf.Lerp(g.Rise, want, k); if (Mathf.Abs(g.Rise) < 0.0005f) g.Rise = 0f; g.Up = Vector3.Slerp(g.Up, up, k); low = Mathf.Min(low, g.Rise); any |= g.Rise != 0f || g.Up.y < 0.9995f;
            }
            _sink = Mathf.Lerp(_sink, low, 1f - Mathf.Exp(-12f * dt)); if (_sink > -0.0005f) _sink = 0f; float all = _sink + _base; if (Mathf.Abs(all) > 0.0005f) _legs[0].Hip.parent.position += Vector3.up * all; return any || _base != 0f;
        }

        /// <summary>The leg in the air, from the hip down: shorter or longer steps and the place beside the line come from turning the thigh; the knee folds as far as the speed asks (BodyRules) and the foot follows.</summary>
        void Swing(Leg g, int n, Vector3 pos, Vector3 way, float speed, float dt)
        {
            var f = _root.forward; var right = Vector3.Cross(Vector3.up, f); var a = g.Hip.position; float leg = (a - g.Knee.position).magnitude + (g.Knee.position - g.Foot.position).magnitude; var d = g.Foot.position - a; float down = Mathf.Max(0.3f * leg, -d.y);
            if (Short < 0.99f) g.Hip.rotation = Quaternion.AngleAxis(Mathf.Atan2(Vector3.Dot(d, way), down) * Mathf.Rad2Deg * (1f - Short), Vector3.Cross(Vector3.up, way)) * g.Hip.rotation;
            float along = Vector3.Dot(f, way); if (along > 0.6f)
            {
                float flex = BodyRules.Bend(a, g.Knee.position, g.Foot.position); g.Peak = Mathf.Max(flex, g.Peak - 25f * dt);   // the most this clip folds the knee, learnt while it runs
                if (!g.Down && g.Peak > 20f) { float part = Mathf.Clamp01(flex / g.Peak), more = Mathf.Clamp(BodyRules.At(speed).Knee - g.Peak, -30f, 30f) * part * part; more = Mathf.Min(more, BodyRules.KneeMax - flex); var ax = Vector3.Cross(g.Knee.position - a, g.Foot.position - g.Knee.position); if (ax.sqrMagnitude > 1e-6f) g.Knee.rotation = Quaternion.AngleAxis(more, ax.normalized) * g.Knee.rotation; }
                // people put their feet close to one line, closer the faster they go
                d = g.Foot.position - a; float side = Vector3.Dot(g.Foot.position - pos, right), want = (n == 0 ? -1f : 1f) * leg * Mathf.Lerp(0.075f, 0.05f, Mathf.InverseLerp(1.5f, 5f, speed)); if (Mathf.Abs(side) < 0.45f * leg) { float k = Mathf.InverseLerp(0.25f, 1.2f, speed) * Narrowing * Mathf.Lerp(0.95f, 0.7f, Mathf.Clamp01((g.Foot.position.y - pos.y) / (0.45f * leg))); var keep = g.Foot.rotation; g.Hip.rotation = Quaternion.AngleAxis(Mathf.Atan2((want - side) * k, Mathf.Max(0.3f * leg, -d.y)) * Mathf.Rad2Deg, f) * g.Hip.rotation; g.Foot.rotation = keep; }
            }
        }

        bool _human; /// <summary>How far the feet stand apart: 1 = as in the clip. For the test (before / after).</summary>
        public static float Narrowing = 1f;
        /// <summary>People put their feet close to one line, and closer the faster they go (step width about 13% of the leg when walking, nearly on the line when running). The clips stand wider, so the legs seemed to point outwards.</summary>
        void Narrow(Leg g, int n, Vector3 pos, Vector3 way, float speed)
        {
            var f = _root.forward; if (Vector3.Dot(f, way) < 0.6f) return; var right = Vector3.Cross(Vector3.up, f); float leg = (g.Hip.position - g.Knee.position).magnitude + (g.Knee.position - g.Foot.position).magnitude; var p = g.Foot.position; float side = Vector3.Dot(p - pos, right), want = (n == 0 ? -1f : 1f) * leg * Mathf.Lerp(0.075f, 0.05f, Mathf.InverseLerp(1.5f, 5f, speed)); if (Mathf.Abs(side) > 0.45f * leg) return;   // a shuffle or a stance of its own: leave it
            float up = Mathf.Clamp01((p.y - pos.y) / (0.45f * leg)); float k = Mathf.InverseLerp(0.25f, 1.2f, speed) * Narrowing * Mathf.Lerp(0.95f, 0.7f, up); Reach(g, p + right * ((want - side) * k));
        }

        /// <summary>Bend knee and turn the hip so the foot reaches the goal; the foot keeps its own angle.</summary>
        static void Reach(Leg g, Vector3 to)
        {
            var keep = g.Foot.rotation; Vector3 a = g.Hip.position, b = g.Knee.position, c = g.Foot.position; float ab = (b - a).magnitude, bc = (c - b).magnitude; if (ab < 1e-4f || bc < 1e-4f) return; float least = Mathf.Abs(ab - bc) + 0.001f; if (BodyRules.On) least = Mathf.Max(least, Mathf.Min((c - a).magnitude, Mathf.Sqrt(ab * ab + bc * bc - 2f * ab * bc * Mathf.Cos((180f - BodyRules.KneeMax) * Mathf.Deg2Rad)))); float ac = Mathf.Clamp((to - a).magnitude, least, (ab + bc) * 0.9995f);
            var axis = Vector3.Cross(c - a, b - a); if (axis.sqrMagnitude < 1e-8f) axis = g.Hip.right; axis.Normalize(); float now = Vector3.Angle(a - b, c - b), want = Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - ac * ac) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg; g.Knee.rotation = Quaternion.AngleAxis(now - want, axis) * g.Knee.rotation;
            float err = (g.Foot.position - a).magnitude; if (Mathf.Abs(err - ac) > 0.02f * ab) { g.Knee.rotation = Quaternion.AngleAxis(2f * (want - now), axis) * g.Knee.rotation; if (Mathf.Abs((g.Foot.position - a).magnitude - ac) > Mathf.Abs(err - ac)) g.Knee.rotation = Quaternion.AngleAxis(2f * (now - want), axis) * g.Knee.rotation; }
            g.Hip.rotation = Quaternion.FromToRotation(g.Foot.position - a, to - a) * g.Hip.rotation; g.Foot.rotation = keep;
        }
    }
}
