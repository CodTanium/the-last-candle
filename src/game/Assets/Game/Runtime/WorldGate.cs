using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>A gate to another world. Scene empty = that world is not built yet: the gate wakes when you come near, tells its name and stays shut.</summary>
    public sealed class WorldGate : MonoBehaviour
    {
        public string Key = "", Title = "", Line = "", Scene = ""; public Color Tint = Color.white; public static readonly List<WorldGate> All = new List<WorldGate>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        Light _l; Transform _s; Vector3 _size; float _wake, _told = -99f; bool _in, _gone; ParticleSystem _p; public bool Awake => _wake > 0.5f; public bool Near { get; private set; }
        void Start()
        {
            _l = GetComponentInChildren<Light>(); _s = transform.Find("Surface"); if (_s != null) _size = _s.localScale; var g = new GameObject("Motes"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0, 2f, 0.2f); _p = g.AddComponent<ParticleSystem>(); _p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); bool down = Key == "frost" || Key == "grove"; var m = _p.main; m.loop = true; m.prewarm = true; m.startLifetime = 2.6f; m.startSpeed = 0; m.maxParticles = 200; m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.13f); m.startColor = Tint; m.gravityModifier = 0; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = _p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(3.6f, 3.4f, 0.8f); var v = _p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); v.y = down ? new ParticleSystem.MinMaxCurve(-1f, -0.4f) : new ParticleSystem.MinMaxCurve(0.5f, 1.6f); v.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); var n = _p.noise; n.enabled = true; n.strength = Key == "storm" ? 1.6f : 0.5f; n.frequency = 0.6f; var e = _p.emission; e.rateOverTime = 26; var c = _p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0, 1) }); c.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(Tint); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _p.Play();
        }
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || _gone) return; float d = (pc.transform.position - transform.position).WithY(0).magnitude; Near = d < 4.6f; _wake = Mathf.MoveTowards(_wake, Near ? 1 : 0, Time.deltaTime * 1.6f); float t = Time.time;
            if (_s != null) _s.localScale = _size * (1f + 0.05f * _wake + 0.015f * Mathf.Sin(t * 2.1f)); if (_l != null) _l.intensity = 6f + 9f * _wake + (Key == "storm" && Mathf.PerlinNoise(t * 9f, 0) > 0.72f ? 16f : 0) + Mathf.Sin(t * 3f); var e = _p.emission; e.rateOverTime = 26 + 70 * _wake;
            if (Near && !_in) { _in = true; QuestBook.Event(TypeO.Core.ObjectiveKind.Reach, "gate_" + Key); if (Time.time - _told > 12f) { _told = Time.time; Hud.Banner(Title); Hud.Toast(Line); if (Scene == "") Hud.Toast("This world still sleeps."); Sfx.Play("boss_phase", transform.position, 0.35f, 1.7f); Strike.Shock(transform.position + Vector3.up * 0.2f, 4.5f, new Color(Tint.r, Tint.g, Tint.b, 0.8f), 0.05f, 0.9f); } } if (d > 6.5f) _in = false;
            if (Scene != "" && d < 1.6f && Time.timeSinceLevelLoad > 1f) { _gone = true; Session.Travel(Scene); }
        }
    }
}
