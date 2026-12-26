using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// One of the four portals round the great candle. Asleep: dark stone. A candle coin on both sacrificial stones wakes it: light runs through its neon line,
    /// the veil opens and the hero can walk in. What was opened stays open (kept with the opened chests in the save).
    /// </summary>
    public sealed class CandlePortal : MonoBehaviour
    {
        public string Key = "", Title = "", Line = "", Scene = ""; /// <summary>The floor of the halls behind it (0 = its own scene).</summary>
        public int Depth; public bool OpenFromStart; [ColorUsage(false, true)] public Color Glow = Color.white; public Color Tint = Color.white; public Renderer[] Neon = new Renderer[0]; public Renderer Veil; public Light Lamp; public Altar[] Stones = new Altar[0]; public int Sparks = 40;
        public static readonly List<CandlePortal> All = new List<CandlePortal>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public bool Lit { get; private set; } float _on, _wake = -1f, _told = -99f; bool _gone, _in; MaterialPropertyBlock _b; ParticleSystem _p; static readonly int Open = Shader.PropertyToID("_Open"), GlowId = Shader.PropertyToID("_Glow");

        void Start()
        {
            _b = new MaterialPropertyBlock(); int n = 0; foreach (var a in Stones) if (LootChest.Taken.Contains($"coin_{Key}_{a.Side}")) n++; Lit = OpenFromStart || n >= Stones.Length; _on = Lit ? 1f : 0f;
            var g = new GameObject("Portal sparks"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0f, 2.2f, 0.1f); _p = g.AddComponent<ParticleSystem>(); _p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = _p.main; m.loop = true; m.prewarm = Lit; m.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.6f); m.startSpeed = 0f; m.maxParticles = 260; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.11f); m.startColor = Tint; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var s = _p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(2.3f, 4f, 0.5f); var v = _p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); v.y = new ParticleSystem.MinMaxCurve(0.05f, 0.42f); v.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f); var no = _p.noise; no.enabled = true; no.strength = 0.35f; no.frequency = 0.5f;
            var c = _p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.35f, 0.5f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }); c.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(Tint); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var e = _p.emission; e.rateOverTime = Lit ? Sparks : 0; _p.Play(); Apply();
        }

        /// <summary>A coin lies on one of the stones: a line of light runs to the portal; the second coin wakes it.</summary>
        public void CoinLaid(Altar a)
        {
            Strike.Shock(a.transform.position + Vector3.up * 0.9f, 1.6f, new Color(Tint.r, Tint.g, Tint.b, 0.9f), 0.07f, 0.6f); FlashLight.At(a.transform.position + Vector3.up * 1.4f, Tint, 20f, 6f, 0.6f); int n = 0; foreach (var s in Stones) if (s.Full) n++;
            if (n < Stones.Length) { Hud.Toast("One stone is fed. The other still waits."); return; } _wake = 0f; Hud.Banner(Title); Sfx.Play("boss_phase", transform.position, 0.9f, 0.7f); CameraRig.Shake(0.35f);
        }

        void Apply()
        {
            float t = Time.time, beat = 0.88f + 0.12f * Mathf.Sin(t * 2.3f) * Mathf.Sin(t * 1.1f + 1f), k = _on; if (_wake >= 0f && _wake < 1.6f) k = Mathf.PerlinNoise(t * 14f, 3f) > 1f - _wake * 0.5f ? 1f : 0.12f * _wake;   // it flickers awake
            var c = Glow * (0.17f + k * beat * (1f + 0.35f * _near)); c.a = 1f; foreach (var r in Neon) if (r != null) { _b.Clear(); _b.SetColor(GlowId, c); r.SetPropertyBlock(_b); }
            if (Veil != null) { Veil.enabled = k > 0.01f; _b.Clear(); _b.SetFloat(Open, Mathf.Clamp01(_on)); Veil.SetPropertyBlock(_b); } if (Lamp != null) Lamp.intensity = 9f * k * beat;
        }
        float _near;
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || _gone) return; float d = (pc.transform.position - transform.position).WithY(0f).magnitude; bool near = d < 6.2f; _near = Mathf.MoveTowards(_near, near ? 1f : 0f, Time.deltaTime * 2f);
            if (_wake >= 0f && !Lit) { _wake += Time.deltaTime; if (_wake > 1.6f) { Lit = true; var at = transform.position; for (int i = 0; i < 4; i++) Strike.Shock(at + Vector3.up * (0.2f + i * 1.1f), 6f - i, new Color(Tint.r, Tint.g, Tint.b, 0.9f), 0.06f, 0.8f + i * 0.12f); Strike.Ground(at + transform.forward * 1.5f, 2.6f, Tint); FlashLight.At(at + Vector3.up * 2f + transform.forward, Tint, 60f, 16f, 1f); CameraRig.Shake(0.6f); Sfx.Play("explode", at, 0.6f, 0.7f); Sfx.Play("boss_phase", at, 0.8f, 1.5f); } }
            _on = Mathf.MoveTowards(_on, Lit ? 1f : 0f, Time.deltaTime * 0.8f); var e = _p.emission; e.rateOverTime = Sparks * _on * (1f + _near); Apply();
            if (near && !_in) { _in = true; if (Time.time - _told > 14f && _wake < 0f) { _told = Time.time; Hud.Banner(Title); Hud.Toast(Lit ? Line : "Asleep. It wants a candle coin on each stone."); Sfx.Play("boss_phase", transform.position, 0.3f, 1.8f); } } if (d > 9f) _in = false;
            if (Lit && _on > 0.9f && d < 1.25f && Time.timeSinceLevelLoad > 1f && pc.Actor.Alive) { _gone = true; if (Depth > 0) { Session.Detour = Mathf.Max(1, CryptRoom.Depth); CryptRoom.Depth = Depth; } Session.Travel(Scene); }
        }
    }
}
