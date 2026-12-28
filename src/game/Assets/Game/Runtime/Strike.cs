using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Sword arcs, impacts, cracks, shockwaves and afterimages. Materials: Resources/Materials/Fx*.</summary>
    public static class Strike
    {
        static Material _slash, _shock, _ghost, _crack; static readonly Dictionary<int, Mesh> _arcs = new Dictionary<int, Mesh>(); public static int Made;
        static Material M(ref Material m, string n) => m != null ? m : m = Resources.Load<Material>("Materials/" + n);
        public static Material GhostMat => M(ref _ghost, "FxGhost");
        public enum Cut { Right, Left, Rising, Overhead, Spin, Thrust }

        /// <summary>Curved blade ribbon: u along the cut, v from hilt to tip, tip bent a little so it reads from above.</summary>
        static Mesh Arc(int deg)
        {
            if (_arcs.TryGetValue(deg, out var m) && m != null) return m; const int n = 40, k = 5; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++) for (int j = 0; j <= k; j++) { float u = i / (float)n, w = j / (float)k, a = Mathf.Lerp(-deg / 2f, deg / 2f, u) * Mathf.Deg2Rad, taper = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI * 0.5f), r = Mathf.Lerp(1f - 0.62f * taper, 1f, w); v.Add(new Vector3(Mathf.Sin(a) * r, 0.10f * (1f - w) * (1f - w), Mathf.Cos(a) * r)); uv.Add(new Vector2(u, w)); }
            for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) { int a = i * (k + 1) + j, b = a + k + 1; t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); }
            m = new Mesh { name = "arc" + deg }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); _arcs[deg] = m; return m;
        }

        static float _heat, _heatAt; // many arcs at once would add up to plain white: each next one is dimmer
        public static void Slash(Transform who, Vector3 fwd, float range, float arc, Cut cut, Color c, float weight, float life = 0f)
        {
            var mat = M(ref _slash, "FxSlash"); if (mat == null) return; Made++; _heat = Time.time - _heatAt > 0.45f ? 0f : _heat; _heatAt = Time.time; c *= 1f / (1f + 0.45f * _heat); _heat = Mathf.Min(4f, _heat + 1f); if (life <= 0f) life = 0.24f + 0.12f * weight; int deg = cut == Cut.Spin ? 360 : cut == Cut.Overhead ? 170 : Mathf.Clamp(Mathf.RoundToInt(arc / 10f) * 10 + 20, 60, 220);
            var tilt = cut switch { Cut.Right => Quaternion.Euler(0, 0, -14), Cut.Left => Quaternion.Euler(0, 0, 166), Cut.Rising => Quaternion.Euler(0, 0, -48), Cut.Overhead => Quaternion.Euler(0, 0, -86), Cut.Thrust => Quaternion.Euler(0, 0, -80), _ => Quaternion.identity };
            for (int i = 0; i < (weight > 0.6f ? 3 : 2); i++)
            {
                // main cut, a paler echo just behind it, and for heavy blows a third ring; none is wider than the real range
                var go = new GameObject("slash"); go.transform.SetParent(who, false); go.transform.rotation = Quaternion.LookRotation(fwd) * tilt * Quaternion.Euler(0, 0, i * 5f); go.transform.position = who.position + Vector3.up * (1.15f + i * 0.06f) + fwd * (cut == Cut.Overhead ? 0.4f : 0.1f);
                float s = range * (i == 0 ? 1f : i == 1 ? 0.86f : 0.95f) / Mathf.Max(0.01f, who.lossyScale.x); go.transform.localScale = new Vector3(cut == Cut.Thrust ? s * 0.35f : s, s, s);
                go.AddComponent<MeshFilter>().sharedMesh = Arc(deg); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<FxDrive>().Set(r, life * (1f + i * 0.25f), c * (i == 0 ? 1.7f + 0.3f * weight : i == 1 ? 0.55f : 0.35f), Random.value * 30f, i * 0.02f);
            }
        }

        public static void Shock(Vector3 pos, float radius, Color c, float power = 0.05f, float life = 0.5f, bool facing = false)
        {
            var mat = M(ref _shock, "FxShock"); if (mat == null) return; var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "shock"; go.transform.position = pos + Vector3.up * 0.08f; go.transform.rotation = facing && Camera.main != null ? Camera.main.transform.rotation : Quaternion.Euler(90, 0, 0); go.transform.localScale = Vector3.one * radius * 2.2f;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<FxDrive>().Set(r, life, c, power, 0f);
        }

        /// <summary>Heavy blow on stone: glowing cracks, flying chips, dust, a ring of bent air.</summary>
        public static void Ground(Vector3 pos, float size, Color c)
        {
            if (Physics.Raycast(pos + Vector3.up, Vector3.down, out var hit, 2.5f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore)) pos = hit.point; else return;
            var mat = M(ref _crack, "FxCrack"); if (mat != null) { var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "crack"; go.transform.SetPositionAndRotation(pos + Vector3.up * (0.02f + 0.006f * Random.value), Quaternion.Euler(90, Random.Range(0, 360), 0)); go.transform.localScale = Vector3.one * size * 2.2f; var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<FxDrive>().Set(r, 3.2f, c * 2.2f, 0f, 0f, true); }
            Shock(pos, size * 1.5f, new Color(c.r, c.g, c.b, 0.35f), 0.045f); Gore.Scorch(pos, size * 0.55f); Sfx.Play("stone", pos, Mathf.Clamp01(0.3f + size * 0.35f), 1.1f - 0.12f * size); if (Realm.Now.Key == "frost") Sfx.Play("ice", pos, 0.35f); Particles.Puff(pos, 1f + size);
            for (int i = 0; i < Mathf.RoundToInt(5 + size * 4); i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.layer = Physical.DebrisLayer; var d = Random.insideUnitCircle; g.transform.position = pos + new Vector3(d.x * size * 0.5f, 0.15f, d.y * size * 0.5f); g.transform.rotation = Random.rotation; g.transform.localScale = new Vector3(Random.Range(0.06f, 0.2f), Random.Range(0.05f, 0.12f), Random.Range(0.06f, 0.18f));
                if (hit.collider.TryGetComponent<MeshRenderer>(out var hr)) g.GetComponent<Renderer>().sharedMaterial = hr.sharedMaterial; else if (Stone != null) g.GetComponent<Renderer>().sharedMaterial = Stone; var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.2f; rb.linearVelocity = new Vector3(d.x, 0, d.y) * Random.Range(1.5f, 4f) + Vector3.up * Random.Range(2.5f, 6f); rb.angularVelocity = Random.insideUnitSphere * 15f; Object.Destroy(g, 2.5f + Random.value * 2f);
            }
        }
        static Material _stone; static Material Stone => M(ref _stone, "FxStone");

        /// <summary>Where the steel lands: star flash, sparks along the blow, short light.</summary>
        public static void Impact(Vector3 pos, Vector3 dir, Color c, float weight, bool crit)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "flash"; go.transform.position = pos; var r = go.GetComponent<Renderer>(); r.sharedMaterial = Star; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<FlashQuad>().Set(r, (0.6f + 0.7f * weight) * (crit ? 1.6f : 1f), c);
            if (weight > 0.6f || crit) { FlashLight.At(pos, c, 7f + 7f * weight, 5f, 0.14f); Shock(pos, 0.9f + weight, new Color(c.r, c.g, c.b, 0.2f), 0.035f, 0.28f, true); }
            var ps = Sparks; var e = new ParticleSystem.EmitParams(); int n = Mathf.RoundToInt(6 + 14 * weight) * (crit ? 2 : 1);
            for (int i = 0; i < n; i++) { e.position = pos; e.velocity = (dir.normalized * 1.2f + Random.insideUnitSphere + Vector3.up * 0.4f) * Random.Range(2f, 7f + 5f * weight); e.startLifetime = Random.Range(0.18f, 0.5f); e.startSize = Random.Range(0.015f, 0.035f); e.startColor = Color.Lerp(c, Color.white, Random.value * 0.5f); ps.Emit(e, 1); }
        }
        public static void Star4(Vector3 pos, float size, Color c) { var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "star"; go.transform.position = pos; var r = go.GetComponent<Renderer>(); r.sharedMaterial = Star; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<FlashQuad>().Set(r, size, c); }
        /// <summary>Small star that says: the blow comes now.</summary>
        public static void Glint(Vector3 pos, Color c) { var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "glint"; go.transform.position = pos; var r = go.GetComponent<Renderer>(); r.sharedMaterial = Star; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<FlashQuad>().Set(r, 1.1f, c); Sfx.Play("key", pos, 0.18f, 2.2f); }
        static Material _star; static Material Star { get { if (_star != null) return _star; _star = new Material(Fx.AddMat); var t = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float a = Mathf.Abs(x - 31.5f) / 32f, b = Mathf.Abs(y - 31.5f) / 32f, v = Mathf.Exp(-a * 3f) * Mathf.Exp(-b * 30f) + Mathf.Exp(-b * 3f) * Mathf.Exp(-a * 30f) + Mathf.Exp(-(a * a + b * b) * 26f); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(v) * Mathf.Clamp01((1f - Mathf.Max(a, b)) * 6f))); } t.Apply(); _star.mainTexture = t; _star.SetTexture("_BaseMap", t); return _star; } }
        static ParticleSystem _sparks;
        static ParticleSystem Sparks
        {
            get
            {
                if (_sparks != null) return _sparks; var go = new GameObject("Sparks"); _sparks = go.AddComponent<ParticleSystem>(); _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = _sparks.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1.6f; m.maxParticles = 800; var em = _sparks.emission; em.enabled = false; var sh = _sparks.shape; sh.enabled = false;
                var co = _sparks.collision; co.enabled = true; co.type = ParticleSystemCollisionType.World; co.bounce = 0.45f; co.dampen = 0.3f; co.lifetimeLoss = 0.2f; co.quality = ParticleSystemCollisionQuality.Medium; co.collidesWith = 1; var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f; r.sharedMaterial = Resources.Load<Material>("Materials/FxSpark"); return _sparks;
            }
        }

        /// <summary>A frozen copy of the hero that glows and fades (dodge, dash).</summary>
        public static void Ghost(GameObject model, Color c, float life = 0.32f)
        {
            if (GhostMat == null || model == null) return;
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); s.BakeMesh(m, true); var go = new GameObject("ghost"); go.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation); go.transform.localScale = s.transform.lossyScale; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = Same(GhostMat, m.subMeshCount); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var f = go.AddComponent<FxDrive>(); f.Set(r, life, c, 0f, 0f); f.Own = m; }
        }
        static Material[] Same(Material m, int n) { var a = new Material[Mathf.Max(1, n)]; for (int i = 0; i < a.Length; i++) a[i] = m; return a; }
    }
}
