using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>
    /// The arm that carries a shield. Bones: the upper arm hangs by the ribs, the elbow is bent about a right angle, the forearm lies across the body behind the shield, the wrist is straight, the fist is closed round a grip and two straps hold the forearm.
    /// Weight: the shield is a mass on a spring (the muscles). It hangs lower the heavier it is, comes later than the body at every step, start, turn and stop, takes the push of a blocked blow, and the arm swings less than the free one.
    /// The trunk leans a little to the other side to carry it. Numbers and where they come from: docs/MOVEMENT.md, part 5. Runs after the body and before HandGrip.
    /// </summary>
    [DefaultExecutionOrder(55)]
    public sealed class ShieldArm : MonoBehaviour
    {
        const float Muscle = 2600f, Damp = 0.85f, ArmKg = 3.5f;   // N/m, part of critical damping, weight of an arm (5% of 70 kg)
        Animator _a; Transform _body, _up, _lo, _ha, _so, _tl, _tr; Vector3 _hinge = Vector3.zero, _face, _fwd, _palm, _thumb; float _len, _k, _guard, _span = 0.3f, _run; public float Kg { get; private set; } public float Weight => _k; HeroPower _pow; BodyMotion _motion; GameObject[] _kit = new GameObject[0];
        Vector3 _m, _v, _anchor; bool _live, _big; static readonly int Loco = Animator.StringToHash("Locomotion"); static Mesh _ring;
        /// <summary>False: only the clip, for a picture before / after.</summary>
        public static bool On = true;
        /// <summary>For the test: bend of the elbow, turn of the forearm away from "thumb up", how far the mass hangs behind (metres).</summary>
        public float Elbow { get; private set; } public float Turn { get; private set; } public Vector3 Lag { get; private set; }

        /// <summary>What a shield weighs. Round wood 3.4 to 5.5 kg, the Greek aspis 7 kg, a Roman tower shield 8 to 10 kg (sources in docs/MOVEMENT.md); buckler and kite: our choice.</summary>
        public static float WeightOf(TypeO.Core.ItemDef d) => d.id switch { "wooden_buckler" => 1.6f, "pilgrim_kite" => 3.6f, "guard_roundshield" => 4.9f, "vigil_aegis" => 7f, "templar_tower" => 9f, "abyssal_bulwark" => 9.5f, "lg_hatch" => 10f, _ => d.rarity >= 2 ? 7f : 4.5f };

        public static void Put(Animator a, GameObject shield, float kg, bool big)
        {
            var s = a.GetComponent<ShieldArm>(); if (shield == null) { if (s != null) { s.Strip(); s.Kg = 0f; s.enabled = false; if (s._motion != null) s._motion.Load = 0f; HandGrip.For(a)?.Grab(false); } return; }
            if (s == null) s = a.gameObject.AddComponent<ShieldArm>(); s.enabled = true; s.Kg = kg; s._big = big; s.Set(a, shield);
        }
        void Strip() { foreach (var k in _kit) if (k != null) { if (Application.isPlaying) Destroy(k); else DestroyImmediate(k); } _kit = new GameObject[0]; }
        void Set(Animator a, GameObject shield)
        {
            Strip(); _a = a; Transform B(HumanBodyBones b) => a.GetBoneTransform(b); _up = B(HumanBodyBones.LeftUpperArm); _lo = B(HumanBodyBones.LeftLowerArm); _ha = B(HumanBodyBones.LeftHand); _so = B(HumanBodyBones.RightUpperArm); _tl = B(HumanBodyBones.LeftFoot); _tr = B(HumanBodyBones.RightFoot);
            var v = a.GetComponentInParent<CharacterVisual>(); _body = v != null && v.transform.parent != null ? v.transform.parent : a.transform; _pow = a.GetComponentInParent<HeroPower>(); _motion = a.GetComponentInParent<BodyMotion>(); _len = (_ha.position - _lo.position).magnitude; _face = _lo.InverseTransformDirection(shield.transform.forward);
            var mid = B(HumanBodyBones.LeftMiddleProximal); var f = (mid.position - _ha.position).normalized; var t = B(HumanBodyBones.LeftIndexProximal).position - B(HumanBodyBones.LeftLittleProximal).position; t = (t - Vector3.Dot(t, f) * f).normalized; var p = Vector3.Cross(t, f); float hl = (mid.position - _ha.position).magnitude; _fwd = _ha.InverseTransformDirection(f); _thumb = _ha.InverseTransformDirection(t); _palm = _ha.InverseTransformDirection(p);
            HandGrip.For(a)?.Grab(true); _live = false;
            // the grip in the fist, with two feet to the shield, and two straps round the forearm: near the elbow and near the wrist
            var kit = new System.Collections.Generic.List<GameObject>(); var wood = new Color(0.34f, 0.2f, 0.11f); var hide = new Color(0.3f, 0.16f, 0.08f); float r = 0.014f * hl / 0.09f; var seat = _ha.position + f * hl * 0.84f + p * (r + hl * 0.15f); float half = hl * 0.72f;
            kit.Add(Bar(seat - t * half, seat + t * half, r, wood, _ha)); foreach (int q in new[] { -1, 1 }) kit.Add(Bar(seat + t * half * q, seat + t * half * q - p * hl * 1.05f, r * 0.8f, hide, _ha));
            var fore = (_ha.position - _lo.position).normalized; var side = Vector3.ProjectOnPlane(shield.transform.forward, fore).normalized; foreach (float at in new[] { 0.24f, 0.78f }) { var g = new GameObject("Shield strap"); g.AddComponent<MeshFilter>().sharedMesh = Ring(); Dress(g.AddComponent<MeshRenderer>(), hide); float w = _len * (at < 0.5f ? 0.25f : 0.2f); g.transform.SetPositionAndRotation(_lo.position + fore * _len * at + side * _len * 0.05f, Quaternion.LookRotation(fore, side)); g.transform.localScale = new Vector3(w, w * 1.15f, _len * 0.1f); g.transform.SetParent(_lo, true); kit.Add(g); }
            _kit = kit.ToArray();
        }
        static void Dress(Renderer r, Color c) { r.sharedMaterial = Resources.Load<Material>("Materials/ScarStone"); r.renderingLayerMask |= 2u; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c); r.SetPropertyBlock(b); }
        static GameObject Bar(Vector3 a, Vector3 b, float r, Color c, Transform to) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = "Shield grip"; var col = g.GetComponent<Collider>(); if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); Dress(g.GetComponent<Renderer>(), c); g.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a)); g.transform.localScale = new Vector3(r * 2f, (b - a).magnitude * 0.5f, r * 2f); g.transform.SetParent(to, true); return g; }
        static Mesh Ring()
        {
            if (_ring != null) return _ring; const int n = 18; var v = new Vector3[n * 4]; var t = new System.Collections.Generic.List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); v[i * 4] = d + Vector3.back * 0.5f; v[i * 4 + 1] = d + Vector3.forward * 0.5f; v[i * 4 + 2] = d * 0.88f + Vector3.forward * 0.5f; v[i * 4 + 3] = d * 0.88f + Vector3.back * 0.5f; int j = (i + 1) % n; for (int k = 0; k < 4; k++) { int a0 = i * 4 + k, a1 = i * 4 + (k + 1) % 4, b0 = j * 4 + k, b1 = j * 4 + (k + 1) % 4; t.AddRange(new[] { a0, b0, a1, a1, b0, b1 }); } }
            _ring = new Mesh { name = "strap", hideFlags = HideFlags.DontSave, vertices = v, triangles = t.ToArray(), uv = new Vector2[v.Length] }; _ring.RecalculateNormals(); _ring.RecalculateBounds(); return _ring;
        }
        void OnDestroy() => Strip();
        public void Show(bool on) { foreach (var k in _kit) if (k != null) k.SetActive(on); }

        /// <summary>A blow on the shield: the mass gets the push and the arm gives way. dir = the way the blow goes, power 1 = a normal one.</summary>
        public void Bump(Vector3 dir, float power) { dir.y = 0f; _v += (dir.normalized + Vector3.down * 0.25f) * Mathf.Clamp(power, 0.3f, 2.5f) * 24f / (Kg + 6f); }

        bool Calm() { int s = (_a.IsInTransition(0) ? _a.GetNextAnimatorStateInfo(0) : _a.GetCurrentAnimatorStateInfo(0)).shortNameHash; return s == Loco; }
        void LateUpdate() => Step(Application.isPlaying ? Time.deltaTime : 1f / 60f);
        public void Step(float dt)
        {
            if (!On || Kg <= 0f || _up == null || !_a.enabled) return; dt = Mathf.Min(dt, 0.05f); if (dt <= 0f) return; bool guard = _pow != null && (_pow.Guarding || _pow.Parrying), hold = guard || Calm(); if (_kit.Length > 0 && !_kit[0].activeSelf) hold = false;
            _k = Mathf.MoveTowards(_k, hold ? 1f : 0f, dt * (hold ? guard ? 12f : 4.5f : 11f)); _guard = Mathf.MoveTowards(_guard, guard ? 1f : 0f, dt * 9f); if (_motion != null) _motion.Load = Kg * 0.33f * _k; if (_k < 0.001f) { _live = false; return; }
            // the frame of the chest: the shield turns with the shoulders
            var across = _so.position - _up.position; across.y = 0f; var right = Vector3.Slerp(_body.right, across.normalized, 0.6f - 0.55f * _guard); right.y = 0f; right.Normalize(); var z = Vector3.Cross(right, Vector3.up); if (Vector3.Dot(z, _body.forward) < 0f) z = -z;
            // where the arm wants to be: resting, running, guarding
            float d = Vector3.Dot(_tl.position - _tr.position, z); _span = Mathf.Max(Mathf.Abs(d), Mathf.Lerp(_span, 0.2f, 0.5f * dt)); var av = _live ? (_up.position - _last) / dt : Vector3.zero; _last = _up.position; av.y = 0f; if (av.sqrMagnitude > 400f) av = Vector3.zero; _run = Mathf.Lerp(_run, Mathf.InverseLerp(0.5f, 5f, av.magnitude), 1f - Mathf.Exp(-6f * dt));
            float s = Mathf.Sin(Mathf.Clamp(d / Mathf.Max(0.05f, _span), -1f, 1f) * Mathf.PI * 0.5f) * Mathf.Clamp01(_run * 2f), swing = 26f * ArmKg / (ArmKg + 2f * Kg) * s * (1f - _guard);   // the free arm swings about 32 degrees; a mass on the forearm takes most of it (a light buckler keeps half)
            float wide = _big ? 20f : 15f, droop = Kg * 1.1f * (1f - _guard); float pitch = Mathf.Lerp(Mathf.Lerp(8f, 3f, _run), 46f, _guard) - swing, abd = Mathf.Lerp(wide, 24f, _guard), inward = Mathf.Lerp(Mathf.Lerp(34f, 42f, _run), 76f, _guard), rise = Mathf.Lerp(Mathf.Lerp(-6f, 8f, _run), 26f, _guard) - swing * 0.35f - droop;
            Dirs(right, z, pitch, abd, inward, rise, out var u, out var f, out var n); float ul = (_lo.position - _up.position).magnitude; var want = _up.position + u * ul + f * _len * 0.7f;
            // the shield is a mass that is pulled along by the muscles
            if (!_live || (want - _anchor).sqrMagnitude > 1f) { _m = want; _v = Vector3.zero; _anchor = want; _live = true; }
            var hv = (want - _anchor) / dt; float mass = Kg + ArmKg * 0.35f, c = 2f * Damp * Mathf.Sqrt(Muscle * mass); const int N = 4; float h = dt / N; for (int i = 1; i <= N; i++) { var an = Vector3.Lerp(_anchor, want, i / (float)N); var acc = (Muscle * (an - _m) + c * (hv - _v)) / mass ; _v += acc * h; _m += _v * h; }
            _anchor = want; var lag = Vector3.ClampMagnitude(_m - want, 0.15f); _m = want + lag; Lag = lag; float deg = Mathf.Rad2Deg / (_len * 0.9f); rise += Vector3.Dot(lag, Vector3.up) * deg * 0.6f; pitch += Vector3.Dot(lag, z) * Mathf.Rad2Deg / (ul + _len) * 0.35f; inward += Vector3.Dot(lag, right) * deg * 0.55f; abd -= Vector3.Dot(lag, right) * Mathf.Rad2Deg / (ul + _len) * 0.6f;
            Dirs(right, z, Mathf.Clamp(pitch, -28f, 62f), Mathf.Clamp(abd, 8f, 40f), Mathf.Clamp(inward, 12f, 82f), Mathf.Clamp(rise, -42f, 48f), out u, out f, out n); Pose(u, f, n, Mathf.SmoothStep(0f, 1f, _k));
        }
        Vector3 _last;
        /// <summary>Angles to directions. pitch: upper arm forwards from hanging, abd: off the ribs, inward: forearm from straight ahead towards the other side, rise: forearm up.</summary>
        static void Dirs(Vector3 right, Vector3 z, float pitch, float abd, float inward, float rise, out Vector3 u, out Vector3 f, out Vector3 n)
        {
            float a = pitch * Mathf.Deg2Rad, b = abd * Mathf.Deg2Rad, i = inward * Mathf.Deg2Rad, e = rise * Mathf.Deg2Rad; u = (Vector3.down * Mathf.Cos(a) * Mathf.Cos(b) + z * Mathf.Sin(a) - right * Mathf.Sin(b)).normalized; f = (z * Mathf.Cos(i) + right * Mathf.Sin(i)) * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e); n = (z * Mathf.Sin(i) - right * Mathf.Cos(i) + Vector3.up * 0.06f).normalized;
        }
        void Pose(Vector3 u, Vector3 f, Vector3 n, float k)
        {
            Quaternion q0 = _up.localRotation, q1 = _lo.localRotation, q2 = _ha.localRotation; Vector3 a = (_lo.position - _up.position).normalized, b = (_ha.position - _lo.position).normalized, h = Vector3.Cross(a, b); if (h.sqrMagnitude > 0.05f) _hinge = _up.InverseTransformDirection(h.normalized); else if (_hinge == Vector3.zero) return;
            var axis = Vector3.Cross(u, f).normalized; _up.rotation = Quaternion.FromToRotation(a, u) * _up.rotation; _up.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(_up.TransformDirection(_hinge), u), axis, u), u) * _up.rotation;   // the elbow is a hinge: its axis stands across both bones
            _lo.rotation = Quaternion.FromToRotation((_ha.position - _lo.position).normalized, f) * _lo.rotation; Turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(_lo.TransformDirection(_face), f), Vector3.ProjectOnPlane(n, f), f); _lo.rotation = Quaternion.AngleAxis(Mathf.Clamp(Turn, -80f, 80f), f) * _lo.rotation;
            var back = Vector3.ProjectOnPlane(_lo.TransformDirection(_face), f).normalized; _ha.rotation = Quaternion.LookRotation(f, back) * Quaternion.Inverse(Quaternion.LookRotation(_fwd, -_palm)); Elbow = Vector3.Angle(u, f);
            if (k < 0.999f) { var r0 = _up.localRotation; var r1 = _lo.localRotation; var r2 = _ha.localRotation; _up.localRotation = Quaternion.Slerp(q0, r0, k); _lo.localRotation = Quaternion.Slerp(q1, r1, k); _ha.localRotation = Quaternion.Slerp(q2, r2, k); }
        }
    }
}
