using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Walking and running of the trunk, on top of any clip: the pelvis turns with the leg that goes forward, the chest turns against it, the head stays calm,
    /// and the trunk leans as far as the speed and the push ask for (numbers: BodyRules). The legs keep their own angles, so a turning pelvis makes the step longer, as in a real body.
    /// Runs after BodyMotion and before FootLock and HandGrip.
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public sealed class BodyGait : MonoBehaviour
    {
        Animator _a; Transform _body, _pelvis, _tl, _tr, _fl, _fr, _sl, _sr, _neck; Transform[] _spine; Transform[] _all; Quaternion[] _before, _after; bool _done, _ok;
        Vector3 _was, _vel; float _span = 0.3f, _reach = 0.6f, _chest, _w, _trunk, _lean, _push, _seen; bool _hero; float _hips; Vector3 _way; CharacterVisual _v; static readonly int Loco = Animator.StringToHash("Locomotion");

        /// <summary>The hero also gets the lean of the table; others keep the bearing of their clip (a husk stays bent).</summary>
        public void Hero() { _hero = true; _v = GetComponent<CharacterVisual>(); }
        /// <summary>False: legs only ever run forwards, for the test before / after.</summary>
        public static bool Turns = true;
        /// <summary>The hero goes backwards while he strikes forwards: the legs run the other way round.</summary>
        public bool Back { get; private set; } /// <summary>How far the legs are turned out of the way the chest looks (degrees), for the test.</summary>
        public float Hips => _hips;
        /// <summary>Close enough to the hero to be worth the work.</summary>
        public static bool Near(Vector3 p) { var h = PlayerController.Instance; return h == null || (h.transform.position - p).sqrMagnitude < 20f * 20f; }
        public static BodyGait On(CharacterVisual v)
        {
            if (v == null) return null; var a = v.Animator; if (a == null || !a.isHuman) return null; var g = v.GetComponent<BodyGait>(); if (g != null) return g; g = v.gameObject.AddComponent<BodyGait>(); g.Set(a); return g;
        }
        void Set(Animator a)
        {
            _a = a; _body = transform.parent != null ? transform.parent : transform; Transform B(HumanBodyBones b) => a.GetBoneTransform(b); _tl = B(HumanBodyBones.LeftUpperLeg); _tr = B(HumanBodyBones.RightUpperLeg); _fl = B(HumanBodyBones.LeftFoot); _fr = B(HumanBodyBones.RightFoot); _sl = B(HumanBodyBones.LeftUpperArm); _sr = B(HumanBodyBones.RightUpperArm); _neck = B(HumanBodyBones.Neck) ?? B(HumanBodyBones.Head);
            var l = new System.Collections.Generic.List<Transform>(); foreach (var b in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest }) { var t = B(b); if (t != null) l.Add(t); } _spine = l.ToArray();
            _ok = _tl != null && _tr != null && _fl != null && _fr != null && _sl != null && _sr != null && _neck != null && _spine.Length > 0 && _tl.parent == _tr.parent && _spine[0].IsChildOf(_tl.parent); if (!_ok) return;
            _pelvis = _tl.parent;   // on some skeletons the bone Unity calls "Hips" is the root on the floor; the legs hang on the real one
            l.Insert(0, _pelvis); l.Add(_tl); l.Add(_tr); l.Add(_neck); _all = l.ToArray(); _before = new Quaternion[_all.Length]; _after = new Quaternion[_all.Length]; _was = _body.position;
            float tall = Mathf.Max(0.01f, _neck.position.y - _pelvis.position.y), sum = 0f; foreach (var t in _spine) sum += _neck.position.y - t.position.y; _reach = Mathf.Clamp(sum / _spine.Length / tall, 0.3f, 1f);   // bending the back bones by 1 degree each third leans the trunk by less than 1 degree
        }

        /// <summary>When the Animator sleeps (far away, off the screen) the bones still hold our turn from last frame: take it off, or it would be added again and again.</summary>
        void Update() { if (!_done) return; _done = false; for (int i = 0; i < _all.Length; i++) if (_all[i] != null && _all[i].localRotation == _after[i]) _all[i].localRotation = _before[i]; }

        static float Yaw(Vector3 line, Vector3 right) { line.y = 0f; return line.sqrMagnitude < 1e-8f ? 0f : Vector3.SignedAngle(right, line, Vector3.up); }
        bool Calm() { int s = (_a.IsInTransition(0) ? _a.GetNextAnimatorStateInfo(0) : _a.GetCurrentAnimatorStateInfo(0)).shortNameHash; return s == Loco; }

        void LateUpdate()
        {
            if (!_ok || !_a.enabled) return; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return; var v = (_body.position - _was) / dt; _was = _body.position; v.y = 0f; if (v.sqrMagnitude > 200f) v = _vel; var acc = (v - _vel) / Mathf.Max(dt, 0.008f); _vel = Vector3.Lerp(_vel, v, 1f - Mathf.Exp(-14f * dt));
            var fwd = _body.forward; fwd.y = 0f; fwd.Normalize(); var right = Vector3.Cross(Vector3.up, fwd); float speed = _vel.magnitude, along = speed > 0.05f ? Vector3.Dot(_vel, fwd) / speed : 0f; bool calm = Calm(), walks = BodyRules.On && speed > 0.35f && speed < 12f; float k = dt * 6f;
            _w = Mathf.MoveTowards(_w, walks && calm && (_hero || Near(_body.position)) ? Mathf.Abs(along) * Mathf.InverseLerp(0.35f, 1f, speed) : 0f, k); _push = Mathf.Lerp(_push, Mathf.Clamp(Vector3.Dot(acc, fwd) * BodyRules.LeanPush, BodyRules.LeanStop, BodyRules.LeanStart), 1f - Mathf.Exp(-9f * dt));
            // striking to one side while running to another: pelvis and thighs turn to the way that is really run, the chest stays on the enemy
            _way = Vector3.Lerp(_way, v, 1f - Mathf.Exp(-9f * dt));   // calmer than the speed: the short lunge of a blow does not turn the legs round
            float off = 0f; if (_hero && Turns && _v != null && _v.LegWeight > 0.3f && _way.sqrMagnitude > 0.5f) { off = Vector3.SignedAngle(fwd, _way, Vector3.up); Back = Mathf.Abs(off) > (Back ? 80f : 105f); if (Back) off -= Mathf.Sign(off) * 180f; } else Back = false; _hips = Mathf.MoveTowards(_hips, off, 620f * dt);
            float d = Vector3.Dot(_fl.position - _fr.position, fwd); _span = Mathf.Max(Mathf.Abs(d), Mathf.Lerp(_span, 0.2f, 0.5f * dt)); bool turned = Mathf.Abs(_hips) > 0.5f; if (_w < 0.002f) { _chest = 0f; _lean = 0f; _seen = 0f; if (!turned) return; for (int i = 0; i < _all.Length; i++) _before[i] = _all[i].localRotation; Turn(); for (int i = 0; i < _all.Length; i++) _after[i] = _all[i].localRotation; _done = true; return; }
            var g = BodyRules.At(speed); float s = Mathf.Clamp(d / _span, -1f, 1f); s = Mathf.Sin(s * Mathf.PI * 0.5f);   // +1: the left foot is far in front
            for (int i = 0; i < _all.Length; i++) _before[i] = _all[i].localRotation;
            // pelvis: the hip of the leading leg comes forward; the thighs keep their own direction
            var tl = _tl.rotation; var tr = _tr.rotation; var sp = _spine[0].rotation; var nk = _neck.rotation; float now = Yaw(_tr.position - _tl.position, right); _pelvis.rotation = Quaternion.AngleAxis((g.Pelvis * 0.5f * s - now) * _w, Vector3.up) * _pelvis.rotation; _tl.rotation = tl; _tr.rotation = tr; _spine[0].rotation = sp;
            // chest: against the pelvis, a little later (the turn runs up the spine)
            _chest = Mathf.Lerp(_chest, -g.Chest * 0.5f * s, 1f - Mathf.Exp(-g.Cadence / 60f * 9f * dt)); float shoulders = Yaw(_sr.position - _sl.position, right), turn = Mathf.Clamp(_chest - shoulders, -BodyRules.TrunkTurn, BodyRules.TrunkTurn) * _w;
            // lean: the clip has its own; only the slow mean is moved, so the small nod of every step stays
            var up = _neck.position - _pelvis.position; float leaned = Mathf.Atan2(Vector3.Dot(up, fwd), up.y) * Mathf.Rad2Deg; _trunk = _seen <= 0f ? leaned : Mathf.Lerp(_trunk, leaned, 1f - Mathf.Exp(-5f * dt)); _seen += dt; _lean = Mathf.Lerp(_lean, (_hero ? g.Lean * along - _trunk : 0f) + _push, 1f - Mathf.Exp(-9f * dt));
            float lean = Mathf.Clamp(_lean / _reach, -28f, 28f) * _w; for (int i = 0; i < _spine.Length; i++) _spine[i].rotation = Quaternion.AngleAxis(turn / _spine.Length, Vector3.up) * Quaternion.AngleAxis(lean / _spine.Length, right) * _spine[i].rotation;
            _neck.rotation = Quaternion.Slerp(_neck.rotation, nk, 0.85f * _w);
            if (turned) Turn(); for (int i = 0; i < _all.Length; i++) _after[i] = _all[i].localRotation; _done = true;
        }
        /// <summary>Half of the turn in the pelvis (the back can twist so far), half in the hip joints.</summary>
        void Turn()
        {
            var tl = _tl.rotation; var tr = _tr.rotation; var sp = _spine[0].rotation; _pelvis.rotation = Quaternion.AngleAxis(_hips * 0.5f, Vector3.up) * _pelvis.rotation; var all = Quaternion.AngleAxis(_hips, Vector3.up); _tl.rotation = all * tl; _tr.rotation = all * tr; _spine[0].rotation = sp;
        }
    }
}
