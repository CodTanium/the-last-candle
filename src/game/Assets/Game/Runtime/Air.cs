using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Everything that floats over the village: chimney smoke, spray of the falls, petals, light motes, birds and butterflies.</summary>
    public sealed class Air : MonoBehaviour
    {
        public enum What { Smoke, Spray, Petals, Motes, Birds, Butterflies, None } public What Kind; public float Size = 1f;
        sealed class Wing { public Transform Body, L, R; public Vector3 At, Vel; public float Beat, Phase; } readonly List<Wing> _w = new List<Wing>(); static Mesh _tri;
        void Start()
        {
            switch (Kind)
            {
                case What.Smoke: Make(26, 6f, 0.9f, 0.7f, 2.2f, new Color(0.86f, 0.85f, 0.88f, 0.42f), Vector3.one * 0.25f, "FxPuff", 0.25f, 0f, 2.4f); break;
                case What.Spray:   // three kinds of spray: a white burst at the foot, a veil that rises and drifts off, and drops that fly in arcs
                    Make(Size < 0.5f ? 16 : 64, 1.9f, 1.4f * Size, 0.9f * Size, 2.1f * Size, new Color(0.96f, 0.99f, 1f, 0.5f), new Vector3(4.2f, 0.3f, 2f) * Size, "FxSpray", 0.6f, 0.06f, 2f); if (Size < 0.5f) break;
                    More("Veil").Make(12, 6.5f, 0.9f * Size, 2.6f * Size, 4.6f * Size, new Color(0.9f, 0.96f, 1f, 0.17f), new Vector3(5f, 1.5f, 3f) * Size, "FxSpray", 0.5f, 0f, 2.2f); More("Drops").Drops(); break;
                case What.None: break;
                case What.Petals: Make(190, 11f, 0f, 0.07f, 0.13f, new Color(1f, 0.72f, 0.82f, 0.95f), new Vector3(70f, 1f, 70f), "", 0.7f, 0.045f, 1f); break;
                case What.Motes: Make(130, 7f, 0f, 0.03f, 0.075f, new Color(1f, 0.88f, 0.5f, 0.85f), new Vector3(60f, 4f, 60f), "", 0.35f, 0f, 1f); break;
                default: Flock(); break;
            }
        }
        Air More(string name) { var g = new GameObject(name); g.transform.SetParent(transform, false); var a = g.AddComponent<Air>(); a.Kind = What.None; a.Size = Size; return a; }
        /// <summary>Single drops thrown up and out where the water hits; long in the direction they fly.</summary>
        void Drops()
        {
            var ps = gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var c = new Color(0.92f, 0.97f, 1f, 0.7f); var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f); m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.6f * Mathf.Sqrt(Size)); m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f); m.startColor = c; m.gravityModifier = 1f; m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = 70f * Mathf.Min(1.6f, Size); var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 38f; s.radius = 1.7f * Size; s.rotation = new Vector3(-90f, 0f, 0f); var r = GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.2f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = Weather.SoftMaterial(c); ps.Play();
        }
        void Make(int n, float life, float up, float s0, float s1, Color c, Vector3 box, string mat, float noise, float fall, float grow)
        {
            var ps = gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.startSpeed = 0; m.maxParticles = n * 2; m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.gravityModifier = fall; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.rateOverTime = n / life; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box; var v = ps.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(0.25f, 0.7f); v.y = new ParticleSystem.MinMaxCurve(up * 0.7f, up); v.z = new ParticleSystem.MinMaxCurve(0.05f, 0.35f); var no = ps.noise; no.enabled = true; no.strength = noise; no.frequency = 0.35f; var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            if (grow != 1f) { var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(grow, AnimationCurve.Linear(0, 1f / grow, 1, 1)); } var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0, 1) }); col.color = g;
            var r = GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var have = mat != "" ? Resources.Load<Material>("Materials/" + mat) : null; r.sharedMaterial = have != null ? have : Weather.SoftMaterial(c); ps.Play();
        }

        static Mesh _wing, _trunk;
        /// <summary>A bird: a wing with a rounded front and fourteen feathers that open like fingers at the tip, and a body with head, beak and tail.</summary>
        static void Feathers()
        {
            var v = new List<Vector3>(); var f = new List<int>(); void Tri(Vector3 a, Vector3 b, Vector3 c) { foreach (var side in new[] { 0, 1 }) { int n = v.Count; v.Add(a); v.Add(side == 0 ? b : c); v.Add(side == 0 ? c : b); f.Add(n); f.Add(n + 1); f.Add(n + 2); } }
            Mesh Done(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(f, 0); m.RecalculateNormals(); m.RecalculateBounds(); v.Clear(); f.Clear(); return m; }
            Vector3 Lead(float x) => new Vector3(x, 0.05f * Mathf.Sin(x * Mathf.PI), 0.16f + 0.17f * Mathf.Sin(Mathf.Min(1f, x * 1.5f) * Mathf.PI * 0.6f) - 0.34f * x * x * x); const int N = 14;
            for (int i = 0; i < N; i++) { float x0 = i / (float)N, x1 = (i + 1f) / N, len = Mathf.Lerp(0.42f, 0.5f, Mathf.Sin(x0 * Mathf.PI)) * (1f - 0.35f * x0), out0 = x0 * x0 * 0.32f, gap = Mathf.Lerp(0.95f, 0.45f, x0 * x0); Vector3 a = Lead(x0), b = Lead(x1), tip = Vector3.Lerp(a, b, 0.5f) + new Vector3(out0, -0.02f, -len), c = a + new Vector3(out0 * gap, -0.01f, -len * gap), d = b + new Vector3(out0 * gap, -0.01f, -len * gap); Tri(a, b, d); Tri(a, d, c); Tri(c, d, tip); }
            _wing = Done("Bird wing"); var ring = new (float z, float r, float y)[] { (0.62f, 0f, 0.02f), (0.5f, 0.022f, 0.03f), (0.46f, 0.06f, 0.05f), (0.36f, 0.075f, 0.05f), (0.24f, 0.085f, 0f), (0.05f, 0.12f, -0.02f), (-0.18f, 0.09f, -0.01f), (-0.36f, 0.03f, 0f) };
            Vector3 P(int k, int s) { float an = s * Mathf.PI / 4f; return new Vector3(Mathf.Cos(an) * ring[k].r, ring[k].y + Mathf.Sin(an) * ring[k].r, ring[k].z); } for (int k = 0; k + 1 < ring.Length; k++) for (int s = 0; s < 8; s++) { Tri(P(k, s), P(k, s + 1), P(k + 1, s + 1)); Tri(P(k, s), P(k + 1, s + 1), P(k + 1, s)); }
            for (int i = -3; i <= 3; i++) { float an = i * 0.13f; var d = new Vector3(Mathf.Sin(an), 0, -Mathf.Cos(an)); var c = Vector3.Cross(Vector3.up, d) * 0.035f; var o = new Vector3(0, 0, -0.28f); var e = o + d * 0.42f; Tri(o - c * 0.4f, o + c * 0.4f, e + c); Tri(o - c * 0.4f, e + c, e - c); } _trunk = Done("Bird body");
        }

        void Flock()
        {
            if (_tri == null) { _tri = new Mesh { vertices = new[] { new Vector3(0, 0, 0.35f), new Vector3(0, 0, -0.3f), new Vector3(1, 0, -0.15f), new Vector3(0.55f, 0, 0.3f) }, triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 } }; _tri.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; }
            if (_wing == null) Feathers();
            bool fly = Kind == What.Butterflies; int n = fly ? 22 : 11; for (int i = 0; i < n; i++)
            {
                var c = fly ? Color.HSVToRGB(new[] { 0.09f, 0.55f, 0.13f, 0.93f }[i % 4], 0.65f, 1f) : i % 3 == 0 ? new Color(0.9f, 0.9f, 0.92f) : new Color(0.16f, 0.16f, 0.2f); var w = new Wing { Body = new GameObject(fly ? "Butterfly" : "Bird").transform, Phase = Random.value * 9f, Beat = fly ? Random.Range(13f, 19f) : Random.Range(4f, 6.5f) }; w.Body.SetParent(transform, false); float s = fly ? 0.11f : Random.Range(0.42f, 0.62f);
                Transform Half(float side) { var g = new GameObject("Wing"); g.transform.SetParent(w.Body, false); g.transform.localScale = new Vector3(side * s, s, s); g.AddComponent<MeshFilter>().sharedMesh = fly ? _tri : _wing; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/Actor"); var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c); r.SetPropertyBlock(b); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform; }
                w.L = Half(-1); w.R = Half(1); if (!fly) { var o = Half(1); o.name = "Trunk"; o.GetComponent<MeshFilter>().sharedMesh = _trunk; } if (fly) { float a = Random.value * 6.28f, d = Random.Range(10f, 34f); w.At = transform.position + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); } _w.Add(w);
            }
        }
        void Update()
        {
            if (_w.Count == 0) return; float t = Time.time; var eye = Camera.main != null ? Camera.main.transform.position : Vector3.one * 1e4f; bool fly = Kind == What.Butterflies;
            for (int i = 0; i < _w.Count; i++)
            {
                var w = _w[i]; Vector3 p; float k = t + w.Phase; if (fly) p = w.At + new Vector3(Mathf.Sin(k * 0.5f) * 2.2f + Mathf.Sin(k * 1.7f) * 0.5f, 0.35f * Mathf.Sin(k * 2.3f), Mathf.Cos(k * 0.41f) * 2.2f + Mathf.Cos(k * 1.3f) * 0.5f); else { float a = t * 0.16f + i * 0.13f + (i % 2) * 0.1f, rad = 24f + 3f * Mathf.Sin(i * 2.1f + t * 0.2f); p = transform.position + new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(t * 0.3f + i) * 1.6f + i % 4, Mathf.Sin(a) * rad); }
                var d = p - w.Body.position; if (d.sqrMagnitude > 1e-7f && d.sqrMagnitude < 25f) w.Body.rotation = Quaternion.Slerp(w.Body.rotation, Quaternion.LookRotation(d), 6f * Time.deltaTime); w.Body.position = p; if (!fly) { bool far = (p - eye).sqrMagnitude > 324f; if (w.Body.gameObject.activeSelf != far) w.Body.gameObject.SetActive(far); if (!far) continue; } float f = fly ? Mathf.Abs(Mathf.Sin(k * w.Beat * 0.5f)) * 75f : Mathf.Sin(k * w.Beat) * (Mathf.Repeat(k, 7f) < 3.2f ? 34f : 7f); w.L.localRotation = Quaternion.Euler(0, 0, -f); w.R.localRotation = Quaternion.Euler(0, 0, f);
            }
        }
    }
}
