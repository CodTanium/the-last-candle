using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A foot that touches the ground stays where it is until the clip lifts it: two-bone leg solve on top of any animation.
    /// Works on every skeleton with foot, calf and thigh; it only moves the foot sideways, never up or down.
    /// </summary>
    public sealed class FootLock : MonoBehaviour
    {
        sealed class Leg { public Transform Foot, Knee, Hip; public float Low = float.MaxValue, W; public bool Down; public Vector3 At, Off; }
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
            for (int n = 0; n < _legs.Length; n++)
            {
                var g = _legs[n]; if (g.Foot == null) continue; var p = g.Foot.position; if (_human && walks) Narrow(g, n, pos, v / speed, speed); p = g.Foot.position; if (Short < 0.99f && walks) { var way = v / speed; p -= way * (Vector3.Dot(p - pos, way) * (1f - Short)); Reach(g, p); p = g.Foot.position; } float h = p.y - pos.y; if (walks) g.Low = Mathf.Min(g.Low + 0.03f * _tall * dt, h); float lift = h - g.Low; bool near = walks && g.Low < 1e6f && lift < (g.Down ? 0.05f : 0.03f) * _tall;
                if (near && !g.Down) { g.Down = true; g.At = p + g.Off * Mathf.SmoothStep(0f, 1f, g.W); Holds++; Planted?.Invoke(p, n); } else if (!near) g.Down = false; if (g.Down) { var o = g.At - p; o.y = 0f; float max = 0.2f * _tall; if (o.magnitude > max) { g.Down = false; o = o.normalized * max; } g.Off = o; g.W = 1f; } else { g.W = Mathf.MoveTowards(g.W, 0f, dt * 7f); }
                if (g.W > 0.001f) Reach(g, p + g.Off * Mathf.SmoothStep(0f, 1f, g.W));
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
            var keep = g.Foot.rotation; Vector3 a = g.Hip.position, b = g.Knee.position, c = g.Foot.position; float ab = (b - a).magnitude, bc = (c - b).magnitude; if (ab < 1e-4f || bc < 1e-4f) return; float ac = Mathf.Clamp((to - a).magnitude, Mathf.Abs(ab - bc) + 0.001f, (ab + bc) * 0.9995f);
            var axis = Vector3.Cross(c - a, b - a); if (axis.sqrMagnitude < 1e-8f) axis = g.Hip.right; axis.Normalize(); float now = Vector3.Angle(a - b, c - b), want = Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - ac * ac) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg; g.Knee.rotation = Quaternion.AngleAxis(now - want, axis) * g.Knee.rotation;
            float err = (g.Foot.position - a).magnitude; if (Mathf.Abs(err - ac) > 0.02f * ab) { g.Knee.rotation = Quaternion.AngleAxis(2f * (want - now), axis) * g.Knee.rotation; if (Mathf.Abs((g.Foot.position - a).magnitude - ac) > Mathf.Abs(err - ac)) g.Knee.rotation = Quaternion.AngleAxis(2f * (now - want), axis) * g.Knee.rotation; }
            g.Hip.rotation = Quaternion.FromToRotation(g.Foot.position - a, to - a) * g.Hip.rotation; g.Foot.rotation = keep;
        }
    }
}
