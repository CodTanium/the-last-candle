using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Hands that really hold: every finger closes joint by joint until it touches the handle, the thumb comes round the other side. Long weapons are held with both hands
    /// (two-bone solve of the left arm to a place on the shaft); an empty hand hangs half open. Runs after the Animator, so it works on top of every clip.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class HandGrip : MonoBehaviour
    {
        sealed class Side
        {
            public Transform Hand, Upper, Lower; public Transform[][] F = new Transform[5][]; public Quaternion[][] Open = new Quaternion[5][], Pose = new Quaternion[5][]; public Vector3 Fwd, Up, Palm, Axis; public float L; public bool Ok;   // frame in hand space: along the fingers, to the thumb, out of the palm
        }
        Animator _a; Side _r, _l; Transform _w; Vector3 _hold, _along; float _radius, _both; bool _two; Quaternion[][] _rest, _fist, _grab; CharacterVisual _v; public static int Closed; public float Both => _both; public bool TwoHanded => _two; public float Touch { get; private set; }
        /// <summary>Set to 0 by moves that need a free left hand (roll, drink, cast).</summary>
        public float Free; static float Dt => Application.isPlaying ? Time.deltaTime : 1f / 60f;
        /// <summary>How the weapon is carried between blows. Side: one hand, the blade forward and low, off the body and the shield. Guard: both hands before the belly, the blade up.</summary>
        public enum Stand { Clip, Side, Guard } public Stand Stance; float _calm; Transform _chest; static readonly int Loco = Animator.StringToHash("Locomotion");
        bool Calm() { if (_a.IsInTransition(0)) return _a.GetNextAnimatorStateInfo(0).shortNameHash == Loco; return _a.GetCurrentAnimatorStateInfo(0).shortNameHash == Loco; }
        void Carry(float k)
        {
            var body = transform.parent != null ? transform.parent : transform; var s = _r; var fwd = body.forward; var right = body.right; var blade = s.Hand.TransformDirection(s.Axis); if (Stance == Stand.Side)
            {   // turn the forearm like a real wrist does (a third in the arm, the rest in the hand)
                var ax = (s.Hand.position - s.Lower.position).normalized; var want = fwd * 0.85f + right * 0.3f + Vector3.down * 0.35f; float turn = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(blade, ax), Vector3.ProjectOnPlane(want, ax), ax), -85f, 85f) * k; s.Lower.rotation = Quaternion.AngleAxis(turn * 0.35f, ax) * s.Lower.rotation; s.Hand.rotation = Quaternion.AngleAxis(turn * 0.65f, ax) * s.Hand.rotation; blade = s.Hand.TransformDirection(s.Axis); s.Hand.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(blade, want), 28f * k) * s.Hand.rotation; return;
            }
            float arm = (s.Upper.position - s.Lower.position).magnitude + (s.Lower.position - s.Hand.position).magnitude; var mid = (s.Upper.position + _l.Upper.position) * 0.5f; Reach(s, mid + fwd * arm * 0.6f + Vector3.down * arm * 0.62f + right * arm * 0.02f, (Vector3.up * 0.72f + fwd * 0.6f + right * 0.24f).normalized, k);
        }

        public static HandGrip For(Animator a)
        {
            if (a == null || !a.isHuman) return null; var g = a.GetComponent<HandGrip>(); if (g != null) return g; if (a.GetBoneTransform(HumanBodyBones.RightMiddleProximal) == null || a.GetBoneTransform(HumanBodyBones.RightThumbDistal) == null) return null;
            g = a.gameObject.AddComponent<HandGrip>(); g._a = a; g._v = a.GetComponentInParent<CharacterVisual>(); g._r = g.Read(true); g._l = g.Read(false); g._rest = g.Curl(g._l, 20f, 30f, 16f); g.Set(g._r, g.Curl(g._r, 20f, 30f, 16f)); g.Set(g._l, g._rest); return g;
        }
        Side Read(bool right)
        {
            var s = new Side(); HumanBodyBones B(string n) => (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), (right ? "Right" : "Left") + n); s.Hand = _a.GetBoneTransform(B("Hand")); s.Lower = _a.GetBoneTransform(B("LowerArm")); s.Upper = _a.GetBoneTransform(B("UpperArm")); string[] n5 = { "Thumb", "Index", "Middle", "Ring", "Little" };
            for (int i = 0; i < 5; i++)
            {
                var j = new Transform[4]; string[] part = { "Proximal", "Intermediate", "Distal" }; for (int k = 0; k < 3; k++) j[k] = _a.GetBoneTransform(B(n5[i] + part[k])); if (j[0] == null || j[1] == null || j[2] == null) return s; j[3] = j[2].childCount > 0 ? j[2].GetChild(0) : null;
                s.F[i] = j; s.Open[i] = new[] { j[0].localRotation, j[1].localRotation, j[2].localRotation };
            }
            var h = s.Hand; var f = s.F[2][0].position - h.position; s.L = f.magnitude; f /= Mathf.Max(1e-5f, s.L); var t = s.F[1][0].position - s.F[4][0].position; t = (t - Vector3.Dot(t, f) * f).normalized; var p = right ? Vector3.Cross(f, t) : Vector3.Cross(t, f); s.Fwd = h.InverseTransformDirection(f); s.Up = h.InverseTransformDirection(t); s.Palm = h.InverseTransformDirection(p); s.Axis = s.Up; s.Ok = s.L > 1e-4f; return s;
        }
        static Vector3 End(Transform[] j, int k) => j[k + 1] != null ? j[k + 1].position : j[k].position + (j[k].position - j[k - 1].position) * 0.8f;
        void OpenUp(Side s) { for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) s.F[i][k].localRotation = s.Open[i][k]; }
        Quaternion[][] Save(Side s) { var q = new Quaternion[5][]; for (int i = 0; i < 5; i++) q[i] = new[] { s.F[i][0].localRotation, s.F[i][1].localRotation, s.F[i][2].localRotation }; return q; }
        void Set(Side s, Quaternion[][] q) { if (s.Ok && q != null) s.Pose = q; }

        /// <summary>A loose hand: the same bend in all fingers, a little more towards the small one.</summary>
        Quaternion[][] Curl(Side s, float a, float b, float c)
        {
            if (!s.Ok) return null; var was = Save(s); OpenUp(s); Vector3 f = s.Hand.TransformDirection(s.Fwd), p = s.Hand.TransformDirection(s.Palm), ax = Vector3.Cross(f, p); float[] d = { a, b, c };
            for (int i = 1; i < 5; i++) for (int k = 0; k < 3; k++) s.F[i][k].rotation = Quaternion.AngleAxis(d[k] * (0.7f + 0.15f * i), ax) * s.F[i][k].rotation; s.F[0][1].rotation = Quaternion.AngleAxis(12f, ax) * s.F[0][1].rotation; var q = Save(s); Put(s, was); return q;
        }
        static void Put(Side s, Quaternion[][] q) { for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) s.F[i][k].localRotation = q[i][k]; }

        /// <summary>Where the middle of a handle with this radius lies in the hand (world).</summary>
        static Vector3 Seat(Side s, float r) => s.Hand.position + s.Hand.TransformDirection(s.Fwd) * s.L * 0.84f + s.Hand.TransformDirection(s.Palm) * (r + s.L * 0.15f);

        static float LineGap(Vector3 a, Vector3 b, Vector3 p, Vector3 d) { float best = 99f; for (int i = 0; i <= 6; i++) { var q = Vector3.Lerp(a, b, i / 6f) - p; best = Mathf.Min(best, (q - Vector3.Dot(q, d) * d).magnitude); } return best; }

        /// <summary>Close all fingers of one hand round a handle: axis d through p (world), radius r.</summary>
        Quaternion[][] Fist(Side s, Vector3 p, Vector3 d, float r)
        {
            if (!s.Ok) return null; var was = Save(s); OpenUp(s); Vector3 f = s.Hand.TransformDirection(s.Fwd), n = s.Hand.TransformDirection(s.Palm), ax = Vector3.Cross(f, n), up = s.Hand.TransformDirection(s.Up); float skin = s.L * 0.085f, sum = 0f; float[] most = { 82f, 100f, 65f };
            for (int i = 1; i < 5; i++) for (int k = 0; k < 3; k++)
            {
                var j = s.F[i][k]; var from = j.rotation; float a = 0f; while (a < most[k]) { a += 2f; j.rotation = Quaternion.AngleAxis(a, ax) * from; if (LineGap(Vector3.Lerp(j.position, End(s.F[i], k), k == 0 ? 0.45f : 0.2f), End(s.F[i], k), p, d) < r + skin) { a -= 2f; break; } } j.rotation = Quaternion.AngleAxis(a, ax) * from; if (k == 2) sum += Mathf.Max(0f, LineGap(j.position, End(s.F[i], 2), p, d) - r - skin);
            }
            Touch = sum / 4f / s.L; Vector3 goal = p + up * s.L * 0.1f + n * (r + skin * 2.6f) + f * (r * 0.2f); var th = s.F[0]; var open = Save(s)[0];   // the thumb lies over the first finger, from the other side
            for (int it = 0; it < 12; it++) for (int k = 2; k >= 0; k--) { var tip = End(th, 2); var j = th[k]; j.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(tip - j.position, goal - j.position), 0.5f) * j.rotation; float max = k == 0 ? 48f : 58f; float off = Quaternion.Angle(open[k], j.localRotation); if (off > max) j.localRotation = Quaternion.Slerp(open[k], j.localRotation, max / off); }
            Closed++; var q = Save(s); Put(s, was); return q;
        }

        /// <summary>A weapon was laid in the right hand: move it to the seat of the fist, close the hand and find the place for the other one. hold: metres along the weapon for the left hand (0 = one hand).</summary>
        public void Hold(Transform w, Vector3 blade, float radius, float hold)
        {
            if (!_r.Ok) return; _w = w; _radius = radius; var grip = _r.Hand.position + _r.Hand.TransformDirection(_r.Fwd) * _r.L * 0.55f; w.position += Seat(_r, radius) - grip; var seat = Seat(_r, radius); _along = w.InverseTransformDirection(blade); _r.Axis = _r.Hand.InverseTransformDirection(blade); _hold = w.InverseTransformPoint(seat + blade * hold); _two = Mathf.Abs(hold) > 0.05f && _l.Ok; Set(_r, Fist(_r, seat, blade, radius));
            if (_two) { var h = _l.Hand; var p = Seat(_l, radius); _fist = Fist(_l, p, h.TransformDirection(_l.Up), radius); }
        }
        /// <summary>The left fist closes round the grip of a shield.</summary>
        public void Grab(bool on) { _grab = null; if (!on || !_l.Ok) return; float r = 0.014f * _l.L / 0.09f; _grab = Fist(_l, Seat(_l, r), _l.Hand.TransformDirection(_l.Up), r); }
        public void Drop() { _w = null; _two = false; Set(_r, Curl(_r, 20f, 30f, 16f)); }

        void LateUpdate()
        {
            if (_a == null || !_a.enabled) return; if (_r.Ok && _r.Pose[0] != null) Put(_r, _r.Pose); if (!_l.Ok || _rest == null) return;
            _calm = Mathf.MoveTowards(_calm, _w != null && Stance != Stand.Clip && Free <= 0f && Calm() ? 1f : 0f, Dt * (_calm > 0f && !Calm() ? 9f : 4.5f)); if (_calm > 0.01f && _w != null && _r.Ok) Carry(Mathf.SmoothStep(0f, 1f, _calm)); if (_r.Ok) Limit(_r);
            float want = 0f; Vector3 at = default, dir = default; if (_two && _w != null && Free <= 0f)
            {
                at = _w.TransformPoint(_hold); dir = _w.TransformDirection(_along); float arm = (_l.Upper.position - _l.Lower.position).magnitude + (_l.Lower.position - _l.Hand.position).magnitude, d = (at - _l.Upper.position).magnitude; var body = transform.parent != null ? transform.parent : transform; bool behind = Vector3.Dot(at - _l.Upper.position, body.forward) < -0.35f * arm; want = behind ? 0f : Mathf.InverseLerp(arm * 1.22f, arm * 1.02f, d);
            }
            Free -= Dt; _both = Mathf.MoveTowards(_both, want, Dt * 6f); float k = Mathf.SmoothStep(0f, 1f, _both); for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) _l.F[i][j].localRotation = _grab != null && Free <= 0f ? _grab[i][j] : k < 0.01f || _fist == null ? _rest[i][j] : Quaternion.Slerp(_rest[i][j], _fist[i][j], k); if (k > 0.01f && _w != null && _two) Reach(_l, at, dir, k); Limit(_l);
        }

        /// <summary>The wrist angles of a hand now (BodyRules.Wrist); for the test.</summary>
        public Vector2 Wrist(bool right) { var s = right ? _r : _l; return s.Ok ? BodyRules.Wrist((s.Hand.position - s.Lower.position).normalized, s.Hand.TransformDirection(s.Fwd), s.Hand.TransformDirection(s.Palm), s.Hand.TransformDirection(s.Up)) : Vector2.zero; }
        /// <summary>No elbow and no wrist bends further than a real one, whatever the clip or the weapon asks for.</summary>
        static void Limit(Side s)
        {
            if (!BodyRules.On) return; float bend = BodyRules.Bend(s.Upper.position, s.Lower.position, s.Hand.position); if (bend > BodyRules.ElbowMax) { var ax = Vector3.Cross(s.Lower.position - s.Upper.position, s.Hand.position - s.Lower.position); if (ax.sqrMagnitude > 1e-8f) s.Lower.rotation = Quaternion.AngleAxis(BodyRules.ElbowMax - bend, ax.normalized) * s.Lower.rotation; }
            for (int i = 0; i < 2; i++)
            {
                Vector3 f = s.Hand.TransformDirection(s.Fwd), p = s.Hand.TransformDirection(s.Palm), u = s.Hand.TransformDirection(s.Up); var w = BodyRules.Wrist((s.Hand.position - s.Lower.position).normalized, f, p, u); if (BodyRules.Past(w) < 0.2f) return;
                s.Hand.rotation = Quaternion.AngleAxis(Mathf.Clamp(w.x, -BodyRules.WristExtend, BodyRules.WristFlex) - w.x, Vector3.Cross(f, p)) * s.Hand.rotation; f = s.Hand.TransformDirection(s.Fwd); p = s.Hand.TransformDirection(s.Palm); u = s.Hand.TransformDirection(s.Up); w = BodyRules.Wrist((s.Hand.position - s.Lower.position).normalized, f, p, u);
                s.Hand.rotation = Quaternion.AngleAxis(Mathf.Clamp(w.y, -BodyRules.WristLittle, BodyRules.WristThumb) - w.y, Vector3.Cross(f, u)) * s.Hand.rotation;
            }
        }

        /// <summary>An arm goes to a place on the shaft: palm on the wood, thumb towards the blade.</summary>
        void Reach(Side s, Vector3 at, Vector3 dir, float k)
        {
            var fore = s.Hand.position - s.Lower.position; var f = (at - s.Upper.position); f = (f - Vector3.Dot(f, dir) * dir).normalized; if (f.sqrMagnitude < 0.5f) f = fore.normalized; var rot = Quaternion.LookRotation(dir, f) * Quaternion.Inverse(Quaternion.LookRotation(s.Axis, s.Fwd)); rot = Quaternion.Slerp(s.Hand.rotation, rot, k);
            var goal = at - rot * (s.Fwd * s.L * 0.84f + s.Palm * (_radius + s.L * 0.15f)); goal = Vector3.Lerp(s.Hand.position, goal, k); Vector3 a = s.Upper.position, b = s.Lower.position, c = s.Hand.position; float ab = (b - a).magnitude, bc = (c - b).magnitude; if (ab < 1e-4f || bc < 1e-4f) return; float ac = Mathf.Clamp((goal - a).magnitude, Mathf.Abs(ab - bc) + 0.002f, (ab + bc) * 0.998f);
            var ax = Vector3.Cross(b - a, c - b); if (ax.sqrMagnitude < 1e-8f) ax = Vector3.Cross(goal - a, Vector3.down); ax.Normalize(); float now = 180f - Vector3.Angle(b - a, c - b), need = Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - ac * ac) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg; s.Lower.rotation = Quaternion.AngleAxis(now - need, ax) * s.Lower.rotation; s.Upper.rotation = Quaternion.FromToRotation(s.Hand.position - a, goal - a) * s.Upper.rotation; s.Hand.rotation = rot;
        }
    }
}
