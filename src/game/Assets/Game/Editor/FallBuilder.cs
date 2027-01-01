using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering;
namespace TypeO.EditorTools
{
    /// <summary>Waterfalls: a line of points (place, height, half width) becomes three sheets of water that bend over the ledges, with foam at the foot and spray where it hits. The look is Shaders/Fall.shader and Churn.shader; why it is made like this: docs/WATERFALLS.md.</summary>
    public static partial class CryptBuilder
    {
        // ------------------------------------------------ the great fall of the village: a cliff in two steps behind the pool, turned towards the camera
        static readonly Vector2 FallDir = new Vector2(Mathf.Cos(103f * Mathf.Deg2Rad), Mathf.Sin(103f * Mathf.Deg2Rad));
        static float Steps(float s) { float h = -0.4f; h += Smooth(5.3f, 6.9f, s) * 9.2f; h += Smooth(6.9f, 9.2f, s) * 0.7f; h += Smooth(9.2f, 10.7f, s) * 9.6f; h += Smooth(10.7f, 13.4f, s) * 0.8f; return h + Smooth(13.4f, 15.6f, s) * 4.6f; }
        /// <summary>The rock of the fall, built into the mountain: smooth where the water runs, rough beside it.</summary>
        static float FallRock(float x, float z, float h)
        {
            var q = V2(x, z) - Brook[0]; float s = Vector2.Dot(q, FallDir), side = Vector2.Dot(q, new Vector2(FallDir.y, -FallDir.x)), away = Mathf.Abs(side); if (s < 3f || s > 40f || away > 15f) return h; float rough = Smooth(2.4f, 5f, away); float bend = (Nz(x, z, 0.3f, 3f) - 0.5f) * 3.4f + (Nz(x, z, 0.11f, 8f) - 0.5f) * 3f;
            float rock = Steps(s + bend * rough - rough * 0.5f) + rough * ((Ridge(x, z, 0.16f) - 0.4f) * 2.6f * Smooth(6f, 9f, s) + 0.9f * Smooth(6.5f, 8f, s)); float k = (1f - Smooth(6.5f, 13.5f, away + (Nz(x, z, 0.2f, 5f) - 0.5f) * 4f)) * (1f - Smooth(17f, 34f, s)) * Smooth(4.9f, 5.8f, s + bend * rough * 0.4f); return Mathf.Max(h, Mathf.Lerp(h, rock, k));
        }
        static void GreatFall(Material f)
        {
            var o = Brook[0]; Ribbon("Great fall", f, new[] { (17.6f, 25.0f, 1.7f), (15.4f, 24.8f, 1.9f), (13.5f, 21.4f, 2.1f), (12.6f, 20.4f, 2.3f), (10.7f, 20.0f, 2.5f), (9.5f, 17.6f, 2.5f), (8.7f, 11.6f, 2.7f), (8.1f, 10.1f, 2.9f), (6.9f, 9.6f, 3.1f), (5.7f, 7.4f, 3.0f), (4.9f, 3.0f, 3.2f), (4.5f, -0.36f, 3.4f) }.Select(p => (o + FallDir * p.Item1, p.Item2, p.Item3)).ToArray(), FallDir);
            var rock = Scenery("Rock", Photo("Rocks011", "Color"), Photo("Rocks011", "NormalGL"), new Color(1.15f, 1.1f, 1.02f)); var across = V2(FallDir.y, -FallDir.x); foreach (var (s, a, size) in new[] { (7.6f, -3.4f, 1.3f), (7.4f, 3.6f, 1.5f), (8.3f, 0.6f, 0.6f), (11.6f, -2.9f, 1.2f), (11.8f, 2.9f, 1.4f), (4.6f, -4.3f, 1.4f), (4.4f, 4.5f, 1.6f), (4.1f, -2.7f, 0.7f), (3.9f, 2.1f, 0.55f), (14.6f, -2.6f, 1.3f), (14.8f, 2.7f, 1.2f) }) { var p = o + FallDir * s + across * a; Plant("Rock_Medium_" + _rng.Next(1, 4), p.x, p.y, size, rock, rock, 0, true, 0.3f); }
            foreach (var a in new[] { -7.5f, 0f, 7.5f }) { var p = o + FallDir * 9.5f + across * a; var b = new GameObject("Fall rock"); b.transform.SetParent(_lv.transform); b.transform.SetPositionAndRotation(new Vector3(p.x, 4f, p.y), Quaternion.LookRotation(new Vector3(FallDir.x, 0, FallDir.y))); b.AddComponent<BoxCollider>().size = new Vector3(7.6f, 10f, 7f); }
        }

        sealed class FallMesh { public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector4> T = new(), K = new(); public readonly List<Vector2> U = new(); public readonly List<int> I = new(); public readonly List<(Vector3 at, float w, float power)> Hits = new(); }
        static Vector3 Bow(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        /// <summary>out_ = the way the water looks (away from the rock). The time since the lip comes from gravity against the drag of the air and the rock, about 13 m/s at most.</summary>
        static void AddFall(FallMesh m, Vector3[] at, float[] wide, Vector3 out_)
        {
            var line = new List<(Vector3 p, float w)>(); int n = at.Length; float top = at[0].y, all = Mathf.Max(0.1f, top - at[n - 1].y); for (int i = 0; i + 1 < n; i++) { float len = (at[i + 1] - at[i]).magnitude; int c = Mathf.Clamp(Mathf.CeilToInt(len / Mathf.Clamp(all / 40f, 0.12f, 0.9f)), 3, 48); for (int k = i == 0 ? 0 : 1; k <= c; k++) { float t = k / (float)c; line.Add((Vector3.Lerp(Vector3.Lerp(at[i], at[i + 1], t), Bow(at[Mathf.Max(0, i - 1)], at[i], at[i + 1], at[Mathf.Min(n - 1, i + 2)], t), 0.75f), Mathf.Lerp(wide[i], wide[i + 1], t))); } }
            var side = Vector3.Cross(Vector3.up, out_).normalized; int rows = line.Count; var tau = new float[rows]; var hit = new float[rows]; float v = 1.5f, steep = 0f, h = 0f; for (int i = 1; i < rows; i++)
            {
                var d = line[i].p - line[i - 1].p; float ds = Mathf.Max(1e-4f, d.magnitude), sin = Mathf.Clamp01(-d.y / ds); v = Mathf.Sqrt(Mathf.Max(1.2f, v * v + 2f * ds * (9.81f * sin - 0.055f * v * v))); tau[i] = tau[i - 1] + ds / v; float fold = Mathf.Max(0f, steep - sin); h = Mathf.Max(h * Mathf.Exp(-ds / (0.5f + line[i].w * 0.5f)), Mathf.Clamp01(fold * v * 0.55f)); hit[i] = h; if (fold * v > 1.4f && line[i].w > 0.8f && i < rows - 3 && (m.Hits.Count == 0 || (m.Hits[^1].at - line[i].p).magnitude > 2f)) m.Hits.Add((line[i].p, line[i].w, 0.35f)); steep = Mathf.Lerp(steep, sin, 0.5f);
            }
            float foot = Mathf.Min(1.6f, all * 0.18f); for (int i = 0; i < rows; i++) hit[i] = Mathf.Max(hit[i], Mathf.SmoothStep(0f, 1f, 1f - (line[i].p.y - line[rows - 1].p.y) / foot)); m.Hits.Add((line[rows - 1].p, line[rows - 1].w, 1f));
            for (int s = 0; s < 3; s++)
            {
                int cols = wide[0] < 0.4f ? 4 : 14, start = m.V.Count; float cut = s == 0 ? 1f : s == 1 ? 0.84f : 1.12f; for (int i = 0; i < rows; i++)
                {
                    var d = (line[Mathf.Min(rows - 1, i + 1)].p - line[Mathf.Max(0, i - 1)].p).normalized; var up = Vector3.Cross(side, d); if (Vector3.Dot(up, out_) + up.y * 0.5f < 0) up = -up; float w = line[i].w * cut, way = Mathf.Clamp01((top - line[i].p.y) / all), off = s * Mathf.Min(0.28f, w * 0.16f) * Mathf.SmoothStep(0f, 1f, way * 4f);
                    for (int c = 0; c <= cols; c++) { float u = c / (float)cols * 2f - 1f; m.V.Add(line[i].p + side * (u * w) + up * (off + (1f - u * u) * Mathf.Min(0.35f, w * 0.18f))); m.N.Add((up + side * (u * 0.35f)).normalized); m.T.Add(new Vector4(side.x, side.y, side.z, Mathf.Clamp01(w * 0.5f))); m.U.Add(new Vector2(u, tau[i])); m.K.Add(new Vector4(u * w + s * 3.7f, s, way, hit[i])); }
                }
                for (int i = 0; i + 1 < rows; i++) for (int c = 0; c < cols; c++) { int a = start + i * (cols + 1) + c, b = a + cols + 1; m.I.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            }
        }
        static GameObject SaveFall(FallMesh m, string name, Material mat)
        {
            var o = new Mesh { name = name, indexFormat = m.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; o.SetVertices(m.V); o.SetNormals(m.N); o.SetTangents(m.T); o.SetUVs(0, m.U); o.SetUVs(1, m.K); o.SetTriangles(m.I, 0); o.RecalculateBounds(); o = Overwrite(o, $"{VArt}/{name}.asset"); var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.AddComponent<MeshFilter>().sharedMesh = o; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; return g;
        }
        static void Ribbon(string name, Material mat, (Vector2 p, float y, float w)[] pts, Vector2 back)
        {
            var at = new Vector3[pts.Length]; var wide = new float[pts.Length]; for (int i = 0; i < pts.Length; i++) { at[i] = new Vector3(pts[i].p.x, pts[i].y, pts[i].p.y); wide[i] = pts[i].w; } var m = new FallMesh(); AddFall(m, at, wide, new Vector3(-back.x, 0, -back.y).normalized); SaveFall(m, name, mat);
            foreach (var (p, w, power) in m.Hits) { if (w < 0.8f || p.y < -20f) continue; if (power < 1f) Mist(p + Vector3.up * 0.2f, w * 0.22f); else Churn($"{name} foam", p + new Vector3(-back.x, 0, -back.y).normalized * (w * 0.25f), w * 1.5f + 0.8f); }
        }
        static void Churn(string name, Vector3 at, float size)
        {
            var mat = new Material(Shader.Find("NewGame/Churn")) { name = name }; mat.SetFloat("_Size", size); mat = Overwrite(mat, $"{VArt}/{name}.mat"); var v = new List<Vector3> { Vector3.zero }; var u = new List<Vector2> { Vector2.zero }; var t = new List<int>(); const int N = 28, R = 8; for (int r = 1; r <= R; r++) for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, k = r / (float)R; v.Add(new Vector3(Mathf.Cos(a) * k * size, 0.05f, Mathf.Sin(a) * k * size)); u.Add(new Vector2(a * size, k)); int q = 1 + (r - 1) * N + i, e = 1 + (r - 1) * N + (i + 1) % N; if (r == 1) t.AddRange(new[] { 0, e, q }); else t.AddRange(new[] { q - N, e - N, q, e - N, e, q }); }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(Vector3.zero, new Vector3(size * 2, 1f, size * 2)); m = Overwrite(m, $"{VArt}/{name}.asset"); var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = m; var rr = g.AddComponent<MeshRenderer>(); rr.sharedMaterial = mat; rr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
