using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>The 9th Messenger, a small happy reaper: hops a little on its slippers, nods to whoever comes near, holds out its letter, speaks with its jaw, and a thin mist with sparks runs from its hem.</summary>
    public sealed class Messenger : MonoBehaviour
    {
        public Npc Voice; public Light EyeLight; Transform _hood, _jaw, _left, _right, _lanterns; readonly List<Transform> _shreds = new List<Transform>(); readonly Dictionary<Transform, (Quaternion r, Vector3 p)> _rest = new Dictionary<Transform, (Quaternion, Vector3)>(); Renderer _eyes; MaterialPropertyBlock _b; ParticleSystem _mist; float _yaw, _bow, _open, _near, _till; int _said; bool _met; static readonly int Glow = Shader.PropertyToID("_Glow");
        void Start()
        {
            _b = new MaterialPropertyBlock(); foreach (var t in GetComponentsInChildren<Transform>()) { if (t == transform) continue; _rest[t] = (t.localRotation, t.localPosition); string n = t.name; if (n == "Hood") _hood = t; else if (n == "Jaw") _jaw = t; else if (n == "ArmL") _left = t; else if (n == "ArmR") _right = t; else if (n == "Lanterns") _lanterns = t; else if (n == "Eyes") _eyes = t.GetComponent<Renderer>(); else if (n.StartsWith("Shred")) _shreds.Add(t); }
            var g = new GameObject("Cold mist"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 0.08f; _mist = g.AddComponent<ParticleSystem>(); _mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = _mist.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f); m.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f); m.startColor = new Color(0.42f, 0.55f, 0.66f, 0.16f); m.maxParticles = 40; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.simulationSpace = ParticleSystemSimulationSpace.World; var e = _mist.emission; e.rateOverTime = 8f;
            var s = _mist.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.5f; s.rotation = new Vector3(-90, 0, 0); var c = _mist.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(0, 1) }); c.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/FxPuff"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _mist.Play();
        }
        /// <summary>The Messenger comes and goes: away from ten to one, unless it has something for the hero or somebody stands near.</summary>
        public const float Goes = 10f, Comes = 13f; static Messenger _it; bool _gone; public static bool Here => _it == null ? !Out : !_it._gone; static bool Out => Ambience.Hour >= Goes && Ambience.Hour < Comes; public static bool Waits { get { var l = TypeO.QuestBook.Log; return l != null && (l.TurnInAt("messenger") != null || l.OfferFrom("messenger") != null || System.Linq.Enumerable.Any(l.Active, d => d.Objectives.Exists(o => !o.Complete && o.Target == "messenger"))); } }
        void OnEnable() => _it = this; void OnDisable() { if (_it == this) _it = null; }
        void Come(PlayerController pc)
        {
            bool close = (pc.transform.position - transform.position).sqrMagnitude < 90f; bool want = Out && !Waits && !Ambience.Frozen; if (want == _gone || close && !_gone && Time.timeSinceLevelLoad > 2f) return; _gone = want; foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r is not ParticleSystemRenderer) r.enabled = !want; if (Voice != null) Voice.gameObject.SetActive(!want); foreach (var c in GetComponents<Collider>()) c.enabled = !want; foreach (var l in GetComponentsInChildren<Light>(true)) l.enabled = !want; if (_mist != null) { _mist.Emit(30); var e = _mist.emission; e.enabled = !want; }
            if (Time.timeSinceLevelLoad < 2f) return; Sfx.Play("boss_phase", transform.position, 0.35f, 0.6f); Tidings.News(want ? "The 9th Messenger is gone. The square is quiet" : "The 9th Messenger stands on the square again");
        }
        static void Turn(Transform t, Quaternion q) { if (t != null) t.rotation = q * t.rotation; }
        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null || _hood == null) return; Come(pc); if (_gone) return; float t = Time.time, dt = Time.deltaTime; foreach (var kv in _rest) if (kv.Key != null) { kv.Key.localRotation = kv.Value.r; kv.Key.localPosition = kv.Value.p; }
            var to = pc.transform.position - transform.position; float d = to.WithY(0).magnitude; bool talk = Npc.Talking != null && Npc.Talking == Voice; _near = Mathf.MoveTowards(_near, d < 6f ? 1f : 0f, dt * 0.7f); if (d < 3.5f && !_met) { _met = true; Sfx.Play("key", transform.position, 0.5f, 1.5f); } if (d > 9f) _met = false;
            float side = Vector3.Dot(to, transform.right), front = Vector3.Dot(to, transform.forward); _yaw = Mathf.Lerp(_yaw, _near * Mathf.Clamp(Mathf.Atan2(side, front) * Mathf.Rad2Deg, -38f, 38f), dt * 1.4f); _bow = Mathf.Lerp(_bow, _near * (talk ? 7f : 4f), dt * 1.5f); var up = Vector3.up; var rt = transform.right;
            float hop = talk && t < _till ? Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.05f : Mathf.Abs(Mathf.Sin(t * 1.3f)) * 0.018f; transform.GetChild(0).localPosition = new Vector3(0, hop, 0);
            Turn(_hood, Quaternion.AngleAxis(_yaw * 0.8f, up) * Quaternion.AngleAxis(_bow + 1.6f * Mathf.Sin(t * 0.9f), rt) * Quaternion.AngleAxis(3.5f * Mathf.Sin(t * 0.7f) + (talk ? 4f * Mathf.Sin(t * 2.2f) : 0f), transform.forward)); Turn(_left, Quaternion.AngleAxis(-4f - 5f * _near + 2.5f * Mathf.Sin(t * 0.8f), rt) * Quaternion.AngleAxis(2f * Mathf.Sin(t * 0.6f + 1f), transform.forward)); Turn(_right, Quaternion.AngleAxis(1.1f * Mathf.Sin(t * 0.5f + 2f), rt)); Turn(_lanterns, Quaternion.AngleAxis(2f * Mathf.Sin(t * 0.9f), rt) * Quaternion.AngleAxis(1.6f * Mathf.Sin(t * 0.7f + 2f), transform.forward));
            for (int i = 0; i < _shreds.Count; i++) { var o = (_shreds[i].position - transform.position).WithY(0).normalized; var ax = Vector3.Cross(up, o); Turn(_shreds[i], Quaternion.AngleAxis(-7f - 9f * Mathf.Sin(t * 1.1f + i * 1.9f), ax) * Quaternion.AngleAxis(6f * Mathf.Sin(t * 0.8f + i * 2.7f), o)); }
            if (Chat.Lines != _said) { _said = Chat.Lines; if (talk) { _till = t + 2.2f; Sfx.Play("lute", transform.position, 0.22f, 1.5f + Random.value * 0.3f); } } float want = talk && t < _till ? 2f + 7f * Mathf.Abs(Mathf.Sin(t * 6.3f) * Mathf.Sin(t * 2.7f)) : 1f; _open = Mathf.Lerp(_open, want, dt * 10f); Turn(_jaw, Quaternion.AngleAxis(_open, _hood.TransformDirection(_hood.InverseTransformDirection(rt))));
            float eye = 1.1f + 0.5f * _near + 0.15f * Mathf.Sin(t * 2.1f); if (_eyes != null) { _b.SetColor(Glow, new Color(eye, eye, eye, 0.45f)); _eyes.SetPropertyBlock(_b); } if (EyeLight != null) EyeLight.intensity = 0.8f + 0.4f * _near;
        }
    }
}
