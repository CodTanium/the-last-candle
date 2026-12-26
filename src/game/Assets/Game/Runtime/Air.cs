using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Everything that floats over the village: chimney smoke, spray of the falls, petals, light motes, birds and butterflies.</summary>
    public sealed class Air : MonoBehaviour
    {
        public enum What { Smoke, Spray, Petals, Motes, Birds, Butterflies } public What Kind; public float Size = 1f;
        sealed class Wing { public Transform Body, L, R; public Vector3 At, Vel; public float Beat, Phase; } readonly List<Wing> _w = new List<Wing>(); static Mesh _tri;
        void Start()
        {
            switch (Kind)
            {
                case What.Smoke: Make(26, 6f, 0.9f, 0.7f, 2.2f, new Color(0.86f, 0.85f, 0.88f, 0.42f), Vector3.one * 0.25f, "FxPuff", 0.25f, 0f, 2.4f); break;
                case What.Spray: Make(70, 1.9f, 1.5f * Size, 0.8f * Size, 2.4f * Size, new Color(0.96f, 0.99f, 1f, 0.38f), new Vector3(5f, 0.3f, 2.5f) * Size, "FxPuff", 0.6f, 0.05f, 1.8f); break;
                case What.Petals: Make(190, 11f, 0f, 0.07f, 0.13f, new Color(1f, 0.72f, 0.82f, 0.95f), new Vector3(70f, 1f, 70f), "", 0.7f, 0.045f, 1f); break;
                case What.Motes: Make(130, 7f, 0f, 0.03f, 0.075f, new Color(1f, 0.88f, 0.5f, 0.85f), new Vector3(60f, 4f, 60f), "", 0.35f, 0f, 1f); break;
                default: Flock(); break;
            }
        }
        void Make(int n, float life, float up, float s0, float s1, Color c, Vector3 box, string mat, float noise, float fall, float grow)
        {
            var ps = gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.startSpeed = 0; m.maxParticles = n * 2; m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.gravityModifier = fall; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = n / life; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var v = ps.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(0.25f, 0.7f); v.y = new ParticleSystem.MinMaxCurve(up * 0.7f, up); v.z = new ParticleSystem.MinMaxCurve(0.05f, 0.35f); var no = ps.noise; no.enabled = true; no.strength = noise; no.frequency = 0.35f; var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            if (grow != 1f) { var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0, 1f / grow, 1, 1)); } var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var have = mat != "" ? Resources.Load<Material>("Materials/" + mat) : null; r.sharedMaterial = have != null ? have : Weather.SoftMaterial(c); ps.Play();
        }

        void Flock()
        {
            if (_tri == null) { _tri = new Mesh { vertices = new[] { new Vector3(0, 0, 0.35f), new Vector3(0, 0, -0.3f), new Vector3(1, 0, -0.15f), new Vector3(0.55f, 0, 0.3f) }, triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 } }; _tri.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; }
            bool fly = Kind == What.Butterflies; int n = fly ? 22 : 11; for (int i = 0; i < n; i++)
            {
                var c = fly ? Color.HSVToRGB(new[] { 0.09f, 0.55f, 0.13f, 0.93f }[i % 4], 0.65f, 1f) : i % 3 == 0 ? new Color(0.9f, 0.9f, 0.92f) : new Color(0.16f, 0.16f, 0.2f); var w = new Wing { Body = new GameObject(fly ? "Butterfly" : "Bird").transform, Phase = Random.value * 9f, Beat = fly ? Random.Range(13f, 19f) : Random.Range(4f, 6.5f) }; w.Body.SetParent(transform, false); float s = fly ? 0.11f : Random.Range(0.55f, 0.85f);
                Transform Half(float side) { var g = new GameObject("Wing"); g.transform.SetParent(w.Body, false); g.transform.localScale = new Vector3(side * s, s, s); g.AddComponent<MeshFilter>().sharedMesh = _tri; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/Actor"); var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c); r.SetPropertyBlock(b); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }
                w.L = Half(-1); w.R = Half(1); if (fly) { float a = Random.value * 6.28f, d = Random.Range(10f, 34f); w.At = transform.position + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); } _w.Add(w);
            }
        }
        void Update()
        {
            if (_w.Count == 0) return; float t = Time.time; bool fly = Kind == What.Butterflies;
            for (int i = 0; i < _w.Count; i++)
            {
                var w = _w[i]; Vector3 p; float k = t + w.Phase; if (fly) p = w.At + new Vector3(Mathf.Sin(k * 0.5f) * 2.2f + Mathf.Sin(k * 1.7f) * 0.5f, 0.35f * Mathf.Sin(k * 2.3f), Mathf.Cos(k * 0.41f) * 2.2f + Mathf.Cos(k * 1.3f) * 0.5f); else { float a = t * 0.16f + i * 0.13f + (i % 2) * 0.1f, rad = 24f + 3f * Mathf.Sin(i * 2.1f + t * 0.2f); p = transform.position + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(t * 0.3f + i) * 1.6f + i % 4, Mathf.Sin(a) * rad); }
                var d = p - w.Body.position; if (d.sqrMagnitude > 1e-7f && d.sqrMagnitude < 25f) w.Body.rotation = Quaternion.Slerp(w.Body.rotation, Quaternion.LookRotation(d), 6f * Time.deltaTime); w.Body.position = p; float f = fly ? Mathf.Abs(Mathf.Sin(k * w.Beat * 0.5f)) * 75f : Mathf.Sin(k * w.Beat) * (Mathf.Repeat(k, 7f) < 3.2f ? 34f : 7f); w.L.localRotation = Quaternion.Euler(0, 0, -f); w.R.localRotation = Quaternion.Euler(0, 0, f);
            }
        }
    }
}
