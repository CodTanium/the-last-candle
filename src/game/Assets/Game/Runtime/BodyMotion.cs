using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Motion on top of the clips, new in every frame: the upper body gives way to a blow in the direction it came from and swings back (a damped spring),
    /// the head follows whoever matters, the body leans into turns and starts, and the chest breathes. No clip is interrupted, so a hit shows even during an attack.
    /// Runs before HandGrip, so both hands still find the weapon afterwards.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class BodyMotion : MonoBehaviour
    {
        /// <summary>Whom the head follows; null = look ahead.</summary>
        public Transform Watch; public float Heavy = 1f; public static int Kicks; /// <summary>Degrees the trunk leans to the right to carry a shield on the left (ShieldArm).</summary>
        public float Load;
        /// <summary>The strongest bend of the last kick in degrees (for the test).</summary>
        public float Peak { get; private set; }
        Animator _a; Transform _body; Transform[] _spine = new Transform[0]; Quaternion[] _was; Transform _head; Vector3 _bend, _speed, _lastPos, _vel, _lean; Vector2 _look; float _phase, _sick; bool _ok;

        public static BodyMotion On(CharacterVisual v, float heavy = 1f)
        {
            if (v == null) return null; var a = v.Animator != null ? v.Animator : v.GetComponentInChildren<Animator>(); if (a == null || !a.isHuman) return null;
            var m = v.GetComponent<BodyMotion>(); if (m == null) m = v.gameObject.AddComponent<BodyMotion>(); m.Set(a, heavy); return m;
        }
        void Set(Animator a, float heavy)
        {
            _a = a; Heavy = Mathf.Max(0.3f, heavy); _body = transform.parent != null ? transform.parent : transform; var l = new System.Collections.Generic.List<Transform>();
            foreach (var b in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head }) { var t = a.GetBoneTransform(b); if (t != null) l.Add(t); }
            _spine = l.ToArray(); _was = new Quaternion[_spine.Length]; _head = a.GetBoneTransform(HumanBodyBones.Head); _phase = Random.value * 10f; _lastPos = _body.position; _ok = _head != null;
        }

        /// <summary>A blow that pushes in the direction dir (world). power 1 = a normal hit, 2 = a heavy one.</summary>
        public void Kick(Vector3 dir, float power)
        {
            if (!_ok) return; dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = -_body.forward; var l = _body.InverseTransformDirection(dir.normalized); power = Mathf.Clamp(power, 0.25f, 2.6f) / Heavy; Kicks++; Peak = 0f;
            _speed += new Vector3(l.z, (l.x >= 0f ? 1f : -1f) * Random.Range(0.35f, 0.8f), l.x) * 250f * power;   // x: bend forwards/back, y: twist, z: to the side (degrees per second)
        }

        void LateUpdate()
        {
            if (!_ok) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            // the spring: about two swings a second, gone after half a second
            const float stiff = 190f, damp = 15f; for (int i = 0; i < 2; i++) { _speed += (-stiff * _bend - damp * _speed) * dt * 0.5f; _bend += _speed * dt * 0.5f; } _bend = Vector3.ClampMagnitude(_bend, 34f); Peak = Mathf.Max(Peak, _bend.magnitude);
            // lean from the change of speed
            var v = (_body.position - _lastPos) / dt; _lastPos = _body.position; v.y = 0f; if (v.sqrMagnitude > 400f) v = _vel; var acc = (v - _vel) / Mathf.Max(dt, 0.008f); _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-10f * dt)); var la = Vector3.ClampMagnitude(_body.InverseTransformDirection(acc) * 0.5f, 9f); _lean = Vector3.Lerp(_lean, la, 1f - Mathf.Exp(-6f * dt));
            // the head
            var want = Vector2.zero; if (Watch != null) { var d = _body.InverseTransformPoint(Watch.position + Vector3.up * 1.4f) - _body.InverseTransformPoint(_head.position); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, flat = new Vector2(d.x, d.z).magnitude; if (Mathf.Abs(yaw) < 105f && flat < 14f && flat > 0.4f) want = new Vector2(Mathf.Clamp(yaw, -58f, 58f), Mathf.Clamp(-Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, -22f, 26f)); } _look = Vector2.Lerp(_look, want, 1f - Mathf.Exp(-7f * dt));
            float breath = Mathf.Sin(Time.time * (1.9f + 0.05f * _phase) + _phase) * Mathf.Lerp(1.5f, 0.4f, Mathf.Clamp01(_vel.magnitude / 3f));
            Vector3 r = _body.right, f = _body.forward; int n = _spine.Length;
            for (int i = 0; i < n; i++)
            {
                var t = _spine[i]; if (t == null) return; if (t.localRotation == _was[i]) continue;   // the Animator slept this frame: do not add twice
                bool head = t == _head, neck = i == n - 2 && n > 2; float k = head ? 0.24f : neck ? 0.2f : 0.36f; var b = _bend * k; float leanK = head || neck ? 0.1f : 0.3f;
                var q = Quaternion.AngleAxis(b.y, Vector3.up) * Quaternion.AngleAxis(b.x + _lean.z * leanK + (head ? -breath * 0.6f : neck ? 0f : breath * 0.5f), r) * Quaternion.AngleAxis(-b.z - _lean.x * leanK - (head || neck ? -Load * 0.4f : Load * 0.45f), f);
                if (head || neck) { float h = head ? 0.62f : 0.38f; q = Quaternion.AngleAxis(_look.x * h, Vector3.up) * Quaternion.AngleAxis(_look.y * h, _body.right) * q; }
                t.rotation = q * t.rotation; _was[i] = t.localRotation;
            }
        }
    }
}
