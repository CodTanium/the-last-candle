using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>The face of the dragon that rules Cinderhold: it breathes, blinks, looks at the hero, moves its jaw while it talks, and the floor shakes when it first wakes.</summary>
    public sealed class GreatDragon : MonoBehaviour
    {
        public static GreatDragon Current { get; private set; } void OnEnable() => Current = this; void OnDisable() { if (Current == this) Current = null; }
        /// <summary>The fire it breathes when somebody hits it.</summary>
        public DragonFire Fire { get; private set; } BoxCollider _face; const float Chin = 2.6f, Rise = 11f;   // the snout stands out this far before its body box
        /// <summary>A blow or a spell of the hero: does it touch the face? Then the dragon answers with fire.</summary>
        public bool Struck(Vector3 from, Vector3 dir, float range, float arc)
        {
            var pc = PlayerController.Instance; if (Fire == null || Fire.On || _face == null || pc == null || !pc.Actor.Alive) return false; var p = _face.transform.InverseTransformPoint(from + Vector3.up); var half = _face.size / 2; var lo = _face.center - half; var hi = _face.center + half + Vector3.forward * Chin; var near = new Vector3(Mathf.Clamp(p.x, lo.x, hi.x), Mathf.Clamp(p.y, lo.y, hi.y), Mathf.Clamp(p.z, lo.z, hi.z)); var d = (_face.transform.TransformPoint(near) - from).WithY(0f);
            if (d.magnitude > range || arc < 359f && d.sqrMagnitude > 0.01f && Vector3.Angle(dir.WithY(0f), d) > arc / 2 + 12f) return false; if (Pz.On) { Pz.Say(); return false; } if (Npc.Talking == Voice) Npc.Close(); Fire.Light(); return true;
        }
        /// <summary>The hero stands at the face and the mouse points at it.</summary>
        public bool Aimed(Ray ray, Vector3 hero)
        {
            if (_face == null) return false; var t = _face.transform; var box = new Bounds(_face.center + Vector3.forward * Chin / 2, _face.size + new Vector3(1f, 2f, Chin)); if (Mathf.Sqrt(box.SqrDistance(t.InverseTransformPoint(hero + Vector3.up))) * t.lossyScale.x > 2.4f) return false;
            return box.IntersectRay(new Ray(t.InverseTransformPoint(ray.origin), t.InverseTransformDirection(ray.direction)));
        }
        /// <summary>The glow of his own chest on chin, paws and floor.</summary>
        public Light Under; public Npc Voice; public Light Throat, EyeLight; Transform _lungs, _neck, _head, _jaw, _tongue; readonly List<Transform> _eyes = new List<Transform>(), _up = new List<Transform>(), _low = new List<Transform>(), _nose = new List<Transform>(); readonly Dictionary<Transform, Quaternion> _rest = new Dictionary<Transform, Quaternion>(); float _awake, _yaw, _pitch, _open, _blink = 2f, _puff, _roar = -1f; ParticleSystem _smoke, _embers; bool _met; int _said; float _talkTill;
        void Start()
        {
            foreach (var t in GetComponentsInChildren<Transform>()) { _rest[t] = t.localRotation; string n = t.name.ToLower(); if (t.GetComponent<Renderer>() != null) continue; if (n == "lungs") _lungs = t; else if (n == "neck") _neck = t; else if (n == "head") _head = t; else if (n == "jaw") _jaw = t; else if (n.StartsWith("tongue") && _tongue == null) _tongue = t; else if (n.StartsWith("lid") && n.Contains("low")) _low.Add(t); else if (n.StartsWith("lid")) _up.Add(t); else if (n.StartsWith("eye")) _eyes.Add(t); else if (n.StartsWith("nos")) _nose.Add(t); }
            _face = GetComponentInChildren<BoxCollider>(); Fire = gameObject.AddComponent<DragonFire>(); _smoke = Breath("Breath", 30, new Color(0.32f, 0.27f, 0.25f, 0.28f), 1.1f, 3.4f); _embers = Breath("Embers", 14, new Color(1f, 0.45f, 0.12f, 1f), 0.05f, 3f);
        }
        ParticleSystem Breath(string name, float rate, Color c, float size, float life)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); m.startColor = c; m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); var e = p.emission; e.enabled = false;
            var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.4f, 1, size > 0.5f ? 2.2f : 0.3f)); var o = p.colorOverLifetime; o.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0, 1) }); o.color = gr; var n = p.noise; n.enabled = true; n.strength = 0.4f; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = size > 0.5f ? Resources.Load<Material>("Materials/FxPuff") : Weather.SoftMaterial(c); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play(); return p;
        }
        /// <summary>The lids turn round their own bone (local Y), whichever way the import left it.</summary>
        Vector3 Hinge(Transform l) => l.up * (Vector3.Dot(l.up, transform.right) >= 0f ? 1f : -1f);
        void Turn(Transform t, Quaternion world) { if (t != null) t.rotation = world * t.rotation; }
        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null || _head == null) return; float t = Time.time, dt = Time.deltaTime; foreach (var kv in _rest) if (kv.Key != null) kv.Key.localRotation = kv.Value; var to = pc.transform.position - transform.position; float d = to.WithY(0).magnitude; bool near = d < 14.5f, talk = Npc.Talking != null && Npc.Talking == Voice; _awake = Mathf.MoveTowards(_awake, near ? 1f : 0f, dt * 0.5f);
            if (near && !_met) { _met = true; _roar = 0f; CameraRig.Shake(0.7f); Sfx.Play("boss_phase", transform.position, 1f, 0.42f); Hud.Banner("Vharoth, Lord of Cinderhold"); }
            if (_roar >= 0f) { _roar += dt; if (_roar < 1.6f) CameraRig.Shake(0.12f); else _roar = -1f; }
            float breath = Mathf.Sin(t * 0.85f), side = Vector3.Dot(to, transform.right), front = Mathf.Max(3f, Vector3.Dot(to, transform.forward)); _yaw = Mathf.Lerp(_yaw, near ? Mathf.Clamp(Mathf.Atan2(side, front) * Mathf.Rad2Deg * 0.35f, -9f, 9f) : 0f, dt * 1.2f); _pitch = Mathf.Lerp(_pitch, talk ? 1.5f * Mathf.Sin(t * 1.3f) : 0f, dt * 2f);
            if (_lungs != null) _lungs.localScale = new Vector3(1f + breath * 0.006f, 1f + breath * 0.014f, 1f + breath * 0.004f);
            Turn(_neck, Quaternion.AngleAxis(_yaw * 0.4f, Vector3.up) * Quaternion.AngleAxis(breath * 0.7f, transform.right)); Turn(_head, Quaternion.AngleAxis(_yaw * 0.6f, Vector3.up) * Quaternion.AngleAxis(-breath * 0.5f + _pitch - _open * 0.8f + Mathf.Lerp(5f, -Rise, Mathf.SmoothStep(0f, 1f, _awake)), transform.right));
            if (Chat.Lines != _said) { _said = Chat.Lines; if (talk) { _talkTill = t + 2.4f; Sfx.Play("boss_phase", transform.position, 0.28f, 0.5f + Random.value * 0.08f); } } bool mouth = talk && (t < _talkTill); float want = Fire.On ? Fire.Open : _roar >= 0f ? 17f * Mathf.Sin(Mathf.Clamp01(_roar / 1.6f) * Mathf.PI) : mouth ? 3f + 6f * Mathf.Abs(Mathf.Sin(t * 5.2f) * Mathf.Sin(t * 3.1f + 1f)) : 0.6f + 0.6f * breath; _open = Mathf.Lerp(_open, want, dt * 9f); Turn(_jaw, Quaternion.AngleAxis(_open, transform.right)); if (_tongue != null) Turn(_tongue, Quaternion.AngleAxis(-_open * 0.35f + Mathf.Sin(t * 1.7f), transform.right));
            if (Fire.On) { var m = _tongue != null ? _tongue.position : _jaw != null ? _jaw.position : _head.position; Fire.Step(m + transform.forward * 1.8f, dt); }
            _blink -= dt; if (_blink < -0.22f) _blink = Random.Range(2.5f, 6f); float lid = Mathf.Max(_blink < 0f ? Mathf.Sin(-_blink / 0.22f * Mathf.PI) : 0f, 1f - _awake); foreach (var l in _up) Turn(l, Quaternion.AngleAxis(lid * 40f, Hinge(l))); foreach (var l in _low) Turn(l, Quaternion.AngleAxis(-lid * 17f, Hinge(l)));
            if (_awake > 0.2f) foreach (var e in _eyes) { var dir = pc.transform.position + Vector3.up * 1.5f - e.position; float y = Mathf.Clamp(Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(dir, Vector3.up), Vector3.up), -22f, 22f), x = Mathf.Clamp(Mathf.Atan2(-dir.y, dir.WithY(0).magnitude) * Mathf.Rad2Deg, -14f, 20f); Turn(e, Quaternion.AngleAxis(y * 0.6f, Vector3.up) * Quaternion.AngleAxis(x * 0.5f, transform.right)); }
            _puff -= dt; if (breath < -0.2f && breath > -0.98f && _puff < 0f && d < 45f) { _puff = 0.09f; foreach (var n in _nose) { var at = n.position; var v = transform.forward * 2.6f + transform.right * (Vector3.Dot(at - transform.position, transform.right) > 0 ? 0.9f : -0.9f) + Vector3.up * 0.3f; _smoke.Emit(new ParticleSystem.EmitParams { position = at + transform.forward * 0.2f, velocity = v }, 1); if (Random.value < 0.5f) _embers.Emit(new ParticleSystem.EmitParams { position = at, velocity = v * 1.2f + Random.insideUnitSphere * 0.5f }, 1); } }
            if (Under != null) Under.intensity = Mathf.Lerp(60f, 190f, _awake) * (1f + 0.12f * Mathf.Sin(t * 5.3f) * Mathf.Sin(t * 2.9f)) * (1f + 0.25f * Mathf.Max(0f, breath)) + _open * 4f; if (Throat != null) Throat.intensity = 6f + _open * (Fire.On ? 6f : 2.2f) + 2f * Mathf.Sin(t * 7f) * Mathf.Sin(t * 4.3f); if (EyeLight != null) EyeLight.intensity = 3f * _awake;
        }
    }
}
