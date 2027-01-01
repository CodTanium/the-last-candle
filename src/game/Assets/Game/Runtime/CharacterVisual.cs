using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Animated model on an actor (guide Part 18). Built from Resources/Characters/&lt;id&gt;.prefab (made by
    /// Tools > typeO > Build Character Rigs). Gameplay code moves the actor; this only drives the Animator:
    /// Speed (m/s), triggers Attack (+AttackIndex 0..2 combo), Heavy, Leap, Shout, Dodge, Hit, Potion, bool Dead.
    /// Root motion is off: code owns movement, animation only shows it. If no prefab exists the capsule body stays.
    /// </summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        public Animator Animator { get; private set; }
        int _combo;
        static readonly int SpeedId = Animator.StringToHash("Speed"), AttackId = Animator.StringToHash("Attack"), IndexId = Animator.StringToHash("AttackIndex"),
            HeavyId = Animator.StringToHash("Heavy"), LeapId = Animator.StringToHash("Leap"), ShoutId = Animator.StringToHash("Shout"),
            DodgeId = Animator.StringToHash("Dodge"), HitId = Animator.StringToHash("Hit"), PotionId = Animator.StringToHash("Potion"), DeadId = Animator.StringToHash("Dead");

        /// <summary>Replace the placeholder body with the prefab. Returns null (and changes nothing) if there is no prefab.</summary>
        public static CharacterVisual Attach(Transform body, string id, float scale, Color tint, bool armed = true)
        {
            var prefab = Resources.Load<GameObject>("Characters/" + id);
            if (prefab == null || body == null) return null;
            for (int i = body.childCount - 1; i >= 0; i--) Destroy(body.GetChild(i).gameObject);   // drop the capsule parts
            var go = Instantiate(prefab, body, false);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            // measured size: models come in any unit (the Quaternius skeleton is ~3x the mannequin), so scale by real height
            float target = scale * 1.8f, hgt = Height(go);
            go.transform.localScale = Vector3.one * (hgt > 0.2f && hgt < 50f ? target / hgt : scale);
            var v = go.AddComponent<CharacterVisual>();
            v._size = target; v.Animator = go.GetComponentInChildren<Animator>(); if (v.Animator != null && v.Animator.isHuman && v.Animator.GetBoneTransform(HumanBodyBones.LeftHand) is { } lh) v._handRest = lh.localRotation; HandGrip.For(v.Animator);   // reads the open hand before the first frame moves it
            if (v.Animator != null) { v.Animator.applyRootMotion = false; v.Animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms; }
            if (v.Animator != null && v.Animator.isHuman && ModelForwardDot(v.Animator, body) < 0f) { go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); Flipped++; Debug.Log("[game] model " + id + " faced backwards: turned 180"); }   // model faced backwards
            var info = go.GetComponent<ModelInfo>();
            if (info != null)
            {
                if (info.YawFix != 0f) go.transform.localRotation *= Quaternion.Euler(0f, info.YawFix, 0f);
                if (tint.a > 0f) tint = Color.Lerp(Color.white, tint, info.TintStrength);   // textured: keep the pack's colours
                if (info.TintStrength < 1f) Textured++;
                if (info.Pin != "") foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name == info.Pin) { v._pin = t; v._pinRest = go.transform.InverseTransformPoint(t.position); break; }
            }
            if (tint.a > 0f)
            {
                var mpb = new MaterialPropertyBlock();
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", tint); r.SetPropertyBlock(mpb); }
            }
            var weapon = Resources.Load<GameObject>("Characters/" + id + "_Weapon");
            if (armed && weapon != null && v.Animator != null && v.Animator.isHuman)
            {
                var hand = v.Animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hand != null) v.Trail = Grip(v.Animator, hand, Instantiate(weapon), 1.1f);
                if (info == null || !info.OwnArmour) Armour(v.Animator, id);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= 2u;   // layer 2: also lit by the character-only light (PostFx)
            FootLock.Add(v, body.parent != null ? body.parent : body, target); BodyGait.On(v); return v;
        }

        /// <summary>
        /// Put a weapon really in the fist, worked out from the hand's bones (bind pose) instead of a guessed rotation:
        /// blade axis = across the fingers towards the thumb; flat of the blade faces the fingers; handle end in the palm.
        /// The model's own longest axis is the blade; the end farther from the pivot is the tip. Scaled to 'length' metres.
        /// </summary>
        public static TrailRenderer Grip(Animator a, Transform hand, GameObject w, float length, float at = 0.12f, float thick = 0.0155f, float other = 0f)
        {
            var mid = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var thumb = a.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            var mfs = w.GetComponentsInChildren<MeshFilter>();
            if (mfs.Length == 0) { w.transform.SetParent(hand, false); return null; }
            // weapon bounds in its own root space
            var lb = new Bounds(); bool first = true;
            foreach (var mf in mfs)
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = w.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (first) { lb = new Bounds(p, Vector3.zero); first = false; } else lb.Encapsulate(p);
                }
            }
            int ax = lb.size.x >= lb.size.y && lb.size.x >= lb.size.z ? 0 : lb.size.y >= lb.size.z ? 1 : 2;
            var axis = ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
            float lo = lb.min[ax], hi = lb.max[ax];
            if (Mathf.Abs(lo) > Mathf.Abs(hi)) { axis = -axis; float t = lo; lo = -hi; hi = -t; }   // tip = the far end from the pivot
            float scale = length / Mathf.Max(0.01f, hi - lo);
            // hand frame (world, bind pose)
            var fingers = mid != null ? (mid.position - hand.position).normalized : hand.right;
            var toThumb = thumb != null ? (thumb.position - hand.position) : hand.forward;
            var blade = (toThumb - Vector3.Dot(toThumb, fingers) * fingers).normalized;
            if (blade.sqrMagnitude < 0.5f) blade = Vector3.Cross(fingers, hand.up).normalized;
            // rotate the weapon so its blade axis -> blade, and its next axis -> fingers (flat faces the palm)
            var side = ax == 0 ? Vector3.up : Vector3.right;
            var rot = Quaternion.LookRotation(blade, fingers) * Quaternion.Inverse(Quaternion.LookRotation(axis, side));
            w.transform.SetPositionAndRotation(hand.position, rot);
            w.transform.localScale = Vector3.one * scale;
            // slide so the handle (lo end + 12% of the length) sits in the palm centre
            var palm = hand.position + fingers * (mid != null ? Vector3.Distance(mid.position, hand.position) * 0.55f : 0.05f);
            var grip = w.transform.TransformPoint(axis * (lo + (hi - lo) * at));
            w.transform.position += palm - grip;
            w.transform.SetParent(hand, true);
            GripApplied = true; HandGrip.For(a)?.Hold(w.transform, blade, thick, (other > 0f ? other - at : 0f) * length);
            // swing trail: a short ribbon from the blade's middle to its tip, only drawn while a swing runs
            var tip = new GameObject("Trail").transform; tip.SetParent(w.transform, false);
            tip.localPosition = axis * (lo + (hi - lo) * 0.92f);
            var tr = tip.gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.09f; tr.alignment = LineAlignment.View; tr.minVertexDistance = 0.02f; tr.emitting = false; tr.sharedMaterial = Fx.AddMat;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(1f, 0f));
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.75f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.2f), 1f) }, new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = grad; tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tr;
        }
        public TrailRenderer Trail;

        /// <summary>World height of everything a model draws (bind pose), 0 if nothing.</summary>
        public static float Height(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return 0f;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.size.y;
        }
        public static int Flipped, Textured;

        /// <summary>
        /// Which way the model really faces, measured from its bones: the right hip is on the character's right, so
        /// forward = right x up. Returns the dot with 'root.forward' (+1 = same way, -1 = model faces backwards).
        /// </summary>
        public static float ModelForwardDot(Animator a, Transform root)
        {
            var l = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var r = a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            if (l == null || r == null || root == null) return 1f;
            var right = r.position - l.position; right.y = 0f;
            if (right.sqrMagnitude < 1e-6f) return 1f;
            var fwd = Vector3.Cross(right.normalized, Vector3.up);
            var rf = root.forward; rf.y = 0f;
            return Vector3.Dot(fwd, rf.normalized);
        }
        public static int ArmourPieces;

        /// <summary>
        /// Armour on bones (bind pose): the piece is scaled so its width matches the body part, centred on the bone plus an
        /// upward offset, and keeps the character's facing (models face +Z). Pieces: Characters/&lt;id&gt;_Helmet, _Shoulders.
        /// </summary>
        public static void Armour(Animator a, string id)
        {
            if (a == null || !a.isHuman) return;
            Mount(a, Resources.Load<GameObject>("Characters/" + id + "_Helmet"), HumanBodyBones.Head, 0.34f, 0.09f);
            Mount(a, Resources.Load<GameObject>("Characters/" + id + "_Shoulders"), a.GetBoneTransform(HumanBodyBones.UpperChest) != null ? HumanBodyBones.UpperChest : HumanBodyBones.Chest, 0.58f, 0.12f);
        }

        static void Mount(Animator a, GameObject prefab, HumanBodyBones bone, float width, float up)
        {
            var b = a.GetBoneTransform(bone); if (prefab == null || b == null) return;
            var root = a.transform;
            var piece = Instantiate(prefab);
            piece.transform.rotation = root.rotation;
            var rs = piece.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Destroy(piece); return; }
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            float w = Mathf.Max(bb.size.x, bb.size.z);
            piece.transform.localScale *= width / Mathf.Max(0.01f, w);
            bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            var target = b.position + root.up * up;
            piece.transform.position += target - bb.center;
            piece.transform.SetParent(b, true);
            var mpb = new MaterialPropertyBlock();   // worn dark steel, not the pack's pale toy colour
            foreach (var r in rs) { r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", new Color(0.38f, 0.36f, 0.35f)); r.SetPropertyBlock(mpb); }
            ArmourPieces++;
        }
        public void SetTrail(bool on) { if (Trail != null && Trail.emitting != on) Trail.emitting = on; }
        public static bool GripApplied;

        System.Collections.Generic.HashSet<int> _params;   // cached once: Animator.parameters allocates on every call
        bool Has(int id)
        {
            if (_params == null)
            {
                _params = new System.Collections.Generic.HashSet<int>();
                if (Animator != null && Animator.runtimeAnimatorController != null) foreach (var p in Animator.parameters) _params.Add(p.nameHash);
            }
            return _params.Contains(id);
        }
        void Trig(int id) { if (Has(id)) Animator.SetTrigger(id); }

        /// <summary>Feet that hold the ground: picks walk or run by this body's own stride and plays the steps exactly as fast as it moves (backwards when it backs away).</summary>
        public void Stepping(Vector3 velocity)
        {
            velocity.y = 0f; float v = velocity.magnitude; if (!Has(MoveRateId)) { Speed(v); return; }
            if (_walk == 0f) { var i = GetComponent<ModelInfo>(); float h = Height(gameObject); _walk = -1f; if (i != null && i.Walk > 0.05f && h > 0.2f) { _tall = _size > 0f ? _size : h; _walk = i.Walk * _tall; _run = Mathf.Max(i.Run * _tall, _walk * 1.2f); _walkAt = i.WalkAt; _runAt = i.RunAt; if (i.Steps.Length > 1) { _steps = new float[i.Steps.Length]; for (int k = 0; k < _steps.Length; k++) _steps[k] = Mathf.Max(i.Steps[k] * _tall, k > 0 ? _steps[k - 1] * 1.01f : 0.05f); _walk = _steps[0]; _run = _steps[_steps.Length - 1]; } } }
            if (_walk < 0f) { Speed(v); return; }
            float real = v; v /= Pace; float blend, rate; if (v < 0.12f) { blend = 0f; rate = 1f; } else if (v <= _walk) { blend = _walkAt; rate = v / _walk; } else if (v < _run) { float m = (v - _walk) / (_run - _walk); if (_steps != null) for (int k = 1; k < _steps.Length; k++) if (v <= _steps[k]) { m = (k - 1 + (v - _steps[k - 1]) / (_steps[k] - _steps[k - 1])) / (_steps.Length - 1); break; } blend = Mathf.Lerp(_walkAt, _runAt, m); rate = 1f; } else { blend = _runAt; rate = v / _run; }
            rate = Mathf.Clamp(rate * Pace, 0.45f, 5f); float shorter = 1f;
            if (Pace > 1f && real > 2.6f) { blend = _runAt; rate = BodyRules.On ? BodyRules.At(real).Cadence / 120f * RunClip : real < 6f ? Mathf.Lerp(0.8f, Quick, Mathf.InverseLerp(2.6f, 6f, real)) : Quick * Mathf.Min(1.35f, real / 6f); shorter = Mathf.Clamp(real / (6.5f * rate), 0.5f, 1f); }   // the hero runs with his own run clip (Animation/HeroRun): full steps at the pace of a runner
            if (_feet == null) _feet = GetComponent<FootLock>(); if (_feet != null) _feet.Short = Mathf.MoveTowards(_feet.Short, shorter, 4f * Time.deltaTime); if (Pace > 1f) { if (_gait == null) _gait = GetComponent<BodyGait>(); if (_gait != null && _gait.Back && v > 0.12f) rate = -rate; } else if (v > 0.12f && Vector3.Dot(velocity, transform.parent != null ? transform.parent.forward : transform.forward) < -0.3f * real) rate = -rate;
            Legs(real); Animator.SetFloat(SpeedId, blend, Pace > 1f ? 0.035f : 0.06f, Time.deltaTime); _rate = Mathf.MoveTowards(_rate, rate, 14f * Time.deltaTime); Animator.SetFloat(MoveRateId, _rate);
        }
        /// <summary>Above 1 = the hero: from a jog upwards he uses the run clip only; Quick = its pace at 6 m/s.</summary>
        public float Pace = 1f; public static float Quick = 0.96f; /// <summary>Seconds of one stride in Animation/HeroRun.</summary>
        const float RunClip = 0.6667f; FootLock _feet; BodyGait _gait;
        /// <summary>The legs keep running while the arms strike, cast or drink: a second layer that only moves the legs (AgentScripts/Kit.cs Legs).</summary>
        void Legs(float v)
        {
            if (_legs == -2) _legs = Animator.GetLayerIndex("Legs"); if (_legs < 1) return; bool on = v > 0.6f && !Whole(Animator.GetCurrentAnimatorStateInfo(0)) && !(Animator.IsInTransition(0) && Whole(Animator.GetNextAnimatorStateInfo(0)));
            LegWeight = Mathf.MoveTowards(LegWeight, on ? 1f : 0f, Time.deltaTime * 9f); Animator.SetLayerWeight(_legs, LegWeight); Together();
        }
        /// <summary>False: the old way, for the test before / after.</summary>
        public static bool InStep = true; bool _ran = true; static readonly int LocoId = Animator.StringToHash("Locomotion");
        /// <summary>After a blow the trunk and the arms start their run clip again from its beginning, but the legs never stopped. So the trunk comes in at the place of the stride where the legs are; or left arm and left leg would swing together until the next blow.</summary>
        void Together()
        {
            bool turning = Animator.IsInTransition(0), runs = (turning ? Animator.GetNextAnimatorStateInfo(0) : Animator.GetCurrentAnimatorStateInfo(0)).shortNameHash == LocoId; if (runs && !_ran && InStep)
            {
                float at = Mathf.Repeat(Animator.GetCurrentAnimatorStateInfo(_legs).normalizedTime, 1f); if (turning) { float len = Mathf.Max(0.1f, Animator.GetCurrentAnimatorStateInfo(0).length); Animator.CrossFade(LocoId, Mathf.Clamp(0.16f / len, 0.02f, 1f), 0, at); } else Animator.Play(LocoId, 0, at);
            }
            _ran = runs;
        }
        /// <summary>How far arms and legs are out of step: 0 = together, 0.5 = the wrong arm swings with the leg.</summary>
        public float OutOfStep { get { if (_legs < 1) return 0f; float d = Mathf.Repeat(Animator.GetCurrentAnimatorStateInfo(0).normalizedTime - Animator.GetCurrentAnimatorStateInfo(_legs).normalizedTime, 1f); return Mathf.Min(d, 1f - d); } }
        int _legs = -2; public float LegWeight { get; private set; }
        static readonly int[] _whole = { Animator.StringToHash("Dodge"), Animator.StringToHash("Leap"), Animator.StringToHash("Death"), Animator.StringToHash("Hit") };
        static bool Whole(AnimatorStateInfo s) => System.Array.IndexOf(_whole, s.shortNameHash) >= 0;
        /// <summary>Lean of the upper body, set by HeroFx: x = forwards, y = to the right (degrees).</summary>
        public Vector2 Lean; Transform _spine; Quaternion _spineWas;
        void Bend()
        {
            if (Lean == Vector2.zero || Animator == null || !Animator.isHuman) return; if (_spine == null) _spine = Animator.GetBoneTransform(HumanBodyBones.Spine); if (_spine == null || _spine.localRotation == _spineWas) return;   // not animated this frame: do not add twice
            var b = transform.parent != null ? transform.parent : transform; _spine.rotation = Quaternion.AngleAxis(Lean.x, b.right) * Quaternion.AngleAxis(-Lean.y, b.forward) * _spine.rotation; _spineWas = _spine.localRotation;
        }
        float[] _steps; float _walk, _run, _tall, _size, _walkAt, _runAt, _rate = 1f; static readonly int MoveRateId = Animator.StringToHash("MoveRate");
        public float Stride => _walk; public float RunStride => _run; public float StepRate => _rate;
        public void Speed(float metersPerSecond) { if (Has(SpeedId)) Animator.SetFloat(SpeedId, metersPerSecond, 0.08f, Time.deltaTime); }
        /// <summary>Light attack: cycles the 3-hit combo (A, B, C) when swings follow each other closely.</summary>
        public void Attack(float sinceLast, float windup = 0.3f) { Rate(windup); _combo = sinceLast < 0.9f ? (_combo + 1) % 3 : 0; if (Has(IndexId)) Animator.SetInteger(IndexId, _combo); Trig(AttackId); }
        public void Heavy(float windup = 0.45f) { Rate(windup); Trig(HeavyId); }
        public void Leap(float windup = 0.5f) { Rate(windup); Trig(LeapId); }
        public void Shout(float windup = 0.3f) { Rate(windup); Trig(ShoutId); }
        /// <summary>Attack states play at (impact time / windup): the clip's impact frame lands exactly on the gameplay hit frame.</summary>
        void Rate(float windup) { if (Has(RateId)) Animator.SetFloat(RateId, 1f / Mathf.Max(0.05f, windup)); }
        static readonly int RateId = Animator.StringToHash("AttackRate");
        public void Dodge(float duration = 0.3f) { FreeHand(duration); Rate(duration); Trig(DodgeId); }
        public void Hit() => Trig(HitId);
        /// <summary>Extra moves (AgentScripts/Kit.cs adds them to the Warden controller): trigger Act + number ActIndex.</summary>
        public enum Move { Chop, Block, Throw, Cast, Thrust, Bash, Rise, Combo, Knock, HitHead, ShieldDash, Broken, Jab, Cross, Jump }
        static readonly int ActId = Animator.StringToHash("Act"), ActIndexId = Animator.StringToHash("ActIndex");
        public void Swing(int i, float hitAt) { Rate(hitAt); if (Has(IndexId)) Animator.SetInteger(IndexId, i); Trig(AttackId); }
        public void Act(Move m, float hitAt) { if (!Has(ActId)) { Heavy(hitAt); return; } Rate(hitAt); if (m is Move.Throw or Move.Cast or Move.Bash or Move.Block or Move.Jab or Move.ShieldDash) FreeHand(0.8f); Animator.SetInteger(ActIndexId, (int)m); Trig(ActId); }
        float _spin, _spinTime = 1f, _spinWait; Quaternion _rest;
        /// <summary>One full turn of the body, starting just before the blow lands.</summary>
        public void Spin(float hitAt, float time) { if (_spin <= 0f) _rest = transform.localRotation; _spin = _spinTime = time; _spinWait = Mathf.Max(0f, hitAt - time * 0.4f); }
        Transform _pin; Vector3 _pinRest;
        void LateUpdate()
        {
            Bend();
            if (_pin != null) { var d = transform.InverseTransformPoint(_pin.position) - _pinRest; d.y = 0f; _pin.position -= transform.TransformVector(d); }
            if (_spin <= 0f) return; if ((_spinWait -= Time.deltaTime) > 0f) return; _spin -= Time.deltaTime; float k = 1f - Mathf.Clamp01(_spin / _spinTime); transform.localRotation = _spin <= 0f ? _rest : _rest * Quaternion.Euler(0f, -360f * Mathf.SmoothStep(0f, 1f, k), 0f); }

        /// <summary>How long the weapon in the hand is, in metres (length and item reach): the picture and the real range of the blow both use it.</summary>
        public static float WeaponLength(string kind, float reach) => (kind switch { "dagger" or "claw" => 0.62f, "spear" or "lance" or "polearm" => 2.1f, "axe" => 1.15f, "" or null => 0.1f, _ => 1.1f }) * Mathf.Clamp(reach / 76f, 0.85f, 1.25f);
        /// <summary>How a class is held: place of the right hand on the weapon (part of its length), thickness of the handle in metres, place of the left hand (0 = it is free). A shield keeps the left hand busy.</summary>
        static (float, float, float) Holding(string kind, bool shield) => kind switch { "spear" or "lance" or "polearm" => (0.3f, 0.017f, shield ? 0f : 0.52f), "axe" => shield ? (0.14f, 0.017f, 0f) : (0.27f, 0.017f, 0.11f), "hammer" => shield ? (0.24f, 0.017f, 0f) : (0.26f, 0.017f, 0.07f), "club" or "mace" => shield ? (0.14f, 0.019f, 0f) : (0.34f, 0.019f, 0.09f), "greatsword" or "katana" => shield ? (0.17f, 0.0155f, 0f) : (0.18f, 0.0155f, 0.06f), "staff" => (0.36f, 0.015f, 0f), "dagger" or "claw" => (0.16f, 0.014f, 0f), "lg_wyrm" => (0.18f, 0.0155f, shield ? 0f : 0.06f), "lg_eventide" or "lg_anchor" => shield ? (0.14f, 0.017f, 0f) : (0.27f, 0.017f, 0.11f), "lg_bell" => shield ? (0.14f, 0.019f, 0f) : (0.34f, 0.019f, 0.09f), "lg_crown" => (0.36f, 0.015f, 0f), "lg_fang" or "lg_fang_left" => (0.16f, 0.014f, 0f), "lg_reed" => (0.5f, 0.0165f, 0f), _ => (0.12f, 0.0155f, 0f) };
        public bool Shielded; GameObject _shield; Quaternion _handRest = Quaternion.identity;   // the wrist as it was built: a shield is always fitted to it, not to the pose of the moment
        /// <summary>The worn shield on the left forearm, face outwards; wood, iron or gilded by rarity.</summary>
        public void Shield(TypeO.Core.ItemDef d)
        {
            if (_shield != null) Destroy(_shield); _shield = null; Shielded = false; if (Animator != null && Animator.isHuman) ShieldArm.Put(Animator, null, 0f, false); if (d == null || Animator == null || !Animator.isHuman) return; var pf = Resources.Load<GameObject>("Characters/W_" + (d.id.StartsWith("lg_") ? d.id : "shield" + (d.rarity >= 2 ? "2" : "1"))); var arm = Animator.GetBoneTransform(HumanBodyBones.LeftLowerArm); var hand = Animator.GetBoneTransform(HumanBodyBones.LeftHand); var mid = Animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal); var idx = Animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal); var lit = Animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal); if (pf == null || arm == null || hand == null || mid == null || idx == null || lit == null) return;
            var poseNow = hand.localRotation; hand.localRotation = _handRest;
            var f = (hand.position - arm.position).normalized; var ff = (mid.position - hand.position).normalized; var t = idx.position - lit.position; t = (t - Vector3.Dot(t, ff) * ff).normalized; var back = Vector3.Cross(ff, t); back = (back - Vector3.Dot(back, f) * f).normalized;   // out of the back of the hand
            _shield = Instantiate(pf); float size = Mathf.Lerp(0.62f, 0.8f, d.rarity / 4f), len = (hand.position - arm.position).magnitude; _shield.transform.SetPositionAndRotation(arm.position + f * len * 0.64f + back * len * 0.27f, Quaternion.LookRotation(back, Vector3.Cross(back, f))); _shield.transform.localScale = Vector3.one * size; { var mid2 = Vector3.zero; float most = 0f; foreach (var mf in _shield.GetComponentsInChildren<MeshFilter>()) { var bb = mf.sharedMesh.bounds; if (bb.size.magnitude > most) { most = bb.size.magnitude; mid2 = mf.transform.TransformPoint(bb.center); } } var off = mid2 - _shield.transform.position; _shield.transform.position -= off - Vector3.Project(off, _shield.transform.forward); }   // the forearm lies behind the middle of the shield (its weight), not behind the rim
            _shield.transform.SetParent(arm, true); foreach (var r in _shield.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= 2u; Shielded = true; ShieldArm.Put(Animator, _shield, ShieldArm.WeightOf(d), d.rarity >= 2 || d.id.StartsWith("lg_")); hand.localRotation = poseNow;
        }
        /// <summary>Which model shows this weapon: a class has more than one (sword: straight, greatsword, flame, curved, katana; club: mace, hammer, sceptre).</summary>
        public static string ModelOf(TypeO.Core.ItemDef d)
        {
            if (d == null) return null; if (d.id.StartsWith("lg_")) return d.id; bool Has(params string[] w) { foreach (var x in w) if (d.id.Contains(x)) return true; return false; }
            if (d.@class == "sword") return Has("greatsword", "giants", "kingsblade", "longblade", "holy_blade") ? "greatsword" : Has("ember", "sunfire", "abyssal", "nightfall") ? "flame" : Has("sabre", "serpent", "falchion") ? "curved" : Has("rapier", "plasma", "storm") ? "katana" : "sword";
            if (d.@class == "club") return Has("hammer", "maul", "crusher", "stonefist") ? "hammer" : Has("scepter") ? "staff" : "club"; return d.@class;
        }
        /// <summary>The weapon in the hand follows the backpack: sword, axe, club, dagger or spear, glowing with its element.</summary>
        public void Wield(string kind, Color glow, int rarity, float reach, string model = null)
        {
            if (Animator == null || !Animator.isHuman) return; var hand = Animator.GetBoneTransform(HumanBodyBones.RightHand); if (hand == null) return;
            if (Trail != null) { var old = Trail.transform; while (old.parent != hand && old.parent != null) old = old.parent; Destroy(old.gameObject); Trail = null; } if (kind == null) { HandGrip.For(Animator)?.Drop(); return; }
            var pf = Resources.Load<GameObject>("Characters/W_" + (model ?? kind)); if (pf == null) pf = Resources.Load<GameObject>("Characters/Warden_Weapon"); if (pf == null) return;
            var pose = hand.rotation; float len = WeaponLength(kind, reach); var go = Instantiate(pf); var (at, thick, other) = Holding(model ?? kind, Shielded); Trail = Grip(Animator, hand, go, len * 0.88f / (1f - at), at, thick, other); if (HandGrip.For(Animator) is { } hold) hold.Stance = other > 0f && kind is not ("spear" or "lance" or "polearm") ? HandGrip.Stand.Guard : other > 0f ? HandGrip.Stand.Clip : HandGrip.Stand.Side; if (Trail != null) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.Lerp(glow, Color.white, 0.4f), 0f), new GradientColorKey(glow, 1f) }, new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) }); Trail.colorGradient = g; if (rarity >= 4) { Trail.time = 0.16f; Trail.widthMultiplier = 2.2f; } }
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { r.renderingLayerMask |= 2u; var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (ms[i] != null && ms[i].name.StartsWith("Glow")) { go.AddComponent<BladePulse>().Set(r, i, ms[i].GetColor("_EmissionColor")); continue; } var b = new MaterialPropertyBlock(); b.SetColor("_EmissionColor", glow * (rarity == 2 || rarity == 3 ? 0.06f * rarity : 0f)); r.SetPropertyBlock(b, i); } }
            if (rarity >= 3 && Trail != null) { var l = Trail.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = glow; l.range = 2.5f; l.intensity = 0.6f * rarity; }
        }
        /// <summary>Weapon and shield are put away while the hands are needed for work.</summary>
        public void Bare(bool bare) { if (Animator == null || !Animator.isHuman) return; var hand = Animator.GetBoneTransform(HumanBodyBones.RightHand); if (Trail != null && hand != null) { var w = Trail.transform; while (w.parent != hand && w.parent != null) w = w.parent; if (w.parent == hand) w.gameObject.SetActive(!bare); } if (_shield != null) _shield.SetActive(!bare); if (Animator.GetComponent<ShieldArm>() is { } sa && sa.Kg > 0f) sa.Show(!bare); FreeHand(bare ? 9999f : 0f); }
        /// <summary>A blow landed on the shield: the arm gives way.</summary>
        public void ShieldBump(Vector3 dir, float power) { if (Animator != null && Animator.GetComponent<ShieldArm>() is { } s) s.Bump(dir, power); }
        public void Potion() { FreeHand(1.2f); Trig(PotionId); }
        /// <summary>The left hand lets go of a long weapon for a moment.</summary>
        void FreeHand(float t) { if (HandGrip.For(Animator) is { } h) h.Free = t; }
        public void Dead(bool d) { if (Has(DeadId)) Animator.SetBool(DeadId, d); }
        /// <summary>Animation speed follows hit-stop automatically (Animator uses scaled time); attack speed scales swings.</summary>
        public void AttackSpeed(float s) { if (Animator != null) Animator.speed = Mathf.Clamp(s, 0.5f, 2f); }
    }
}
