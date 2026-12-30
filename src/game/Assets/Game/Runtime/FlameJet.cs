using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Fire vent: glows, then breathes a burst of flame along its +Z.</summary>
    public sealed class FlameJet : MonoBehaviour
    {
        public float Length = 5f, Period = 4f, Burst = 1.4f, Phase, Damage = 12f; /// <summary>Only when somebody pulls the lever.</summary>
        public bool Manual; public void Blow() { _t = Period - Burst - 0.7f; } ParticleSystem _ps; Light _l; float _t; readonly Dictionary<Actor, float> _cd = new Dictionary<Actor, float>();
        void Start()
        {
            _t = Phase * Period; var go = new GameObject("jet"); go.transform.SetParent(transform, false); _ps = go.AddComponent<ParticleSystem>(); _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = _ps.main; m.startLifetime = 0.45f; m.startSpeed = Length / 0.45f; m.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f); m.startColor = new Color(0.55f, 0.2f, 0.05f, 0.35f); m.maxParticles = 300; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = _ps.emission; e.rateOverTime = 150f; e.enabled = false; var s = _ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 7f; s.radius = 0.15f;
            var c = _ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 0.5f), new GradientColorKey(new Color(0.3f, 0.08f, 0.04f), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            var z = _ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.35f, 1f, 1.3f)); var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(new Color(1f, 0.32f, 0.07f, 0.4f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _ps.Play();
            _l = new GameObject("jet light").AddComponent<Light>(); _l.transform.SetParent(transform, false); _l.transform.localPosition = new Vector3(0f, 0.6f, 1.2f); _l.type = LightType.Point; _l.color = new Color(1f, 0.45f, 0.15f); _l.range = 8f; _l.intensity = 0f; _l.shadows = LightShadows.None;
        }
        void Update()
        {
            if (!Manual || _t > 0f) _t += Time.deltaTime; if (_t > Period) _t = Manual ? 0f : _t - Period; bool on = _t > Period - Burst; bool warn = !on && _t > Period - Burst - 0.7f; var e = _ps.emission; if (on && !e.enabled && PlayerController.Instance != null && (PlayerController.Instance.transform.position - transform.position).sqrMagnitude < 170f) Sfx.Play("explode", transform.position, 0.22f, 1.7f); e.enabled = on;
            _l.intensity = Mathf.MoveTowards(_l.intensity, on ? 28f : warn ? 6f : 0.8f, 90f * Time.deltaTime);
            if (!on || _t < Period - Burst + 0.15f) return; _probe.SetPositionAndRotation(transform.position + transform.forward * Length * 0.5f, transform.rotation); TrapHit.Box(_probe, new Vector3(0.4f, 0.6f, Length * 0.5f), Damage, 2f, DamageType.Fire, 5f, _cd, transform.position);
        }
        Transform _probe; void Awake() { _probe = new GameObject("probe").transform; _probe.SetParent(transform, false); }
    }
}
