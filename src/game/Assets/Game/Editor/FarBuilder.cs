using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The far, far background behind the station: what the camera sees over the roof of the platform when it looks north.
    /// From near to far: the rock with the dead royal city and its castle, the long bridge of the night line, a cliff with a monastery and two waterfalls, the burning mountain of Cinderhold with its smoke, and three chains of mountains with mist between them.
    /// All in plan coordinates (x right on the screen, z away from the camera). No colliders, no shadows, about ten draws. Shaders/Far.shader paints it, FarAir.shader makes the mist.
    /// </summary>
    public static partial class CryptBuilder
    {
        sealed class FarMesh
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { int n = V.Count; V.Add(a); V.Add(b); V.Add(c); V.Add(d); for (int i = 0; i < 4; i++) C.Add(k); U.Add(new Vector2(0, 0)); U.Add(new Vector2(0, 1)); U.Add(new Vector2(1, 1)); U.Add(new Vector2(1, 0)); T.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
            public void Box(Vector3 at, Vector3 size, float yaw, Color k) { var q = Quaternion.Euler(0, yaw, 0); float x = size.x / 2, z = size.z / 2; Vector3 P(float a, float y, float b) => at + q * new Vector3(a * x, y, b * z); float h = size.y; Quad(P(-1, 0, -1), P(-1, h, -1), P(1, h, -1), P(1, 0, -1), k); Quad(P(1, 0, -1), P(1, h, -1), P(1, h, 1), P(1, 0, 1), k); Quad(P(1, 0, 1), P(1, h, 1), P(-1, h, 1), P(-1, 0, 1), k); Quad(P(-1, 0, 1), P(-1, h, 1), P(-1, h, -1), P(-1, 0, -1), k); Quad(P(-1, h, -1), P(-1, h, 1), P(1, h, 1), P(1, h, -1), k); }
            /// <summary>A roof with a ridge along z.</summary>
            public void Gable(Vector3 at, Vector3 size, float yaw, Color k, Color wall) { var q = Quaternion.Euler(0, yaw, 0); float x = size.x / 2, z = size.z / 2, h = size.y; Vector3 P(float a, float y, float b) => at + q * new Vector3(a, y, b); Quad(P(-x, 0, -z), P(-x, 0, z), P(0, h, z), P(0, h, -z), k); Quad(P(0, h, -z), P(0, h, z), P(x, 0, z), P(x, 0, -z), k); foreach (var s in new[] { -1, 1 }) Quad(P(-x, 0, s * z), P(0, h, s * z), P(0, h, s * z), P(x, 0, s * z), wall); }
            public void Round(Vector3 at, float r0, float r1, float h, Color k, int n = 14) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 P(float g, float r, float y) => at + new Vector3(Mathf.Cos(g) * r, y, Mathf.Sin(g) * r); Quad(P(b, r0, 0), P(b, r1, h), P(a, r1, h), P(a, r0, 0), k); } }
            /// <summary>A tower: foot, shaft, ring of battlements, and a pointed roof or a broken top.</summary>
            public void Tower(Vector3 at, float r, float h, float roof, Color wall, Color tile, System.Random rnd)
            {
                Round(at, r * 1.25f, r, h * 0.18f, wall); Round(at + Vector3.up * h * 0.18f, r, r * 0.95f, h * 0.7f, wall); Round(at + Vector3.up * h * 0.86f, r * 0.95f, r * 1.22f, h * 0.05f, wall); Round(at + Vector3.up * h * 0.91f, r * 1.22f, r * 1.22f, h * 0.05f, wall);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; if (roof <= 0 && rnd.NextDouble() < 0.3) continue; Box(at + new Vector3(Mathf.Cos(a) * r * 1.12f, h * 0.96f, Mathf.Sin(a) * r * 1.12f), new Vector3(r * 0.42f, h * 0.045f + 0.5f, r * 0.42f), -a * Mathf.Rad2Deg, wall); }
                if (roof > 0) { Round(at + Vector3.up * h * 0.93f, r * 1.05f, r * 0.4f, roof * 0.5f, tile); Round(at + Vector3.up * (h * 0.93f + roof * 0.5f), r * 0.4f, 0.02f, roof * 0.5f, tile); }
            }
            /// <summary>A bridge on arches from a to b.</summary>
            public void Bridge(Vector3 a, Vector3 b, float span, float wide, float deep, Color k, Color lamp)
            {
                var d = b - a; float len = d.magnitude; d /= len; var side = Vector3.Cross(Vector3.up, d).normalized * wide / 2; int n = Mathf.Max(1, Mathf.RoundToInt(len / span)); float s = len / n, pier = s * 0.17f, rad = (s - pier) / 2;
                foreach (var o in new[] { -side, side }) for (int i = 0; i < n; i++)
                {
                    var c = a + d * (s * (i + 0.5f)) + o; const int seg = 10; for (int j = 0; j < seg; j++) { float g = Mathf.PI * j / seg, h = Mathf.PI * (j + 1) / seg; Vector3 P(float w) => c + d * (-Mathf.Cos(w) * rad) + Vector3.up * (Mathf.Sin(w) * rad - rad - 2.4f); Vector3 Q(float w) => c + d * (-Mathf.Cos(w) * rad); Quad(P(g), Q(g), Q(h), P(h), k); }
                    for (int e = -1; e <= 1; e += 2) { var x = c + d * (e * (rad + pier / 4)); Quad(x - d * pier / 4 + Vector3.down * deep, x - d * pier / 4, x + d * pier / 4, x + d * pier / 4 + Vector3.down * deep, k); }
                }
                for (int i = 0; i <= n; i++) { var c = a + d * (s * i); Quad(c - side - d * pier / 2 + Vector3.down * deep, c - side - d * pier / 2, c + side - d * pier / 2, c + side - d * pier / 2 + Vector3.down * deep, k); Quad(c - side + d * pier / 2 + Vector3.down * deep, c - side + d * pier / 2, c + side + d * pier / 2, c + side + d * pier / 2 + Vector3.down * deep, k); if (lamp.a > 0) { Box(c - side + Vector3.up * 1.4f, new Vector3(0.25f, 3f, 0.25f), 0, k); Box(c - side + Vector3.up * 4.2f, new Vector3(0.9f, 1.1f, 0.9f), 0, lamp); } }
                Quad(a - side, b - side, b + side, a + side, k); foreach (var o in new[] { -side, side }) Quad(a + o, a + o + Vector3.up * 1.4f, b + o + Vector3.up * 1.4f, b + o, k);
            }
        }

        static float Fbm(float x, float z, int oct) { float s = 0, a = 0.5f, f = 1; for (int i = 0; i < oct; i++) { s += a * (1f - Mathf.Abs(Mathf.PerlinNoise(x * f + 31.7f * i + 100, z * f + 17.3f * i + 100) * 2f - 1f)); a *= 0.5f; f *= 2.03f; } return s; }

        static GameObject FarPiece(string name, FarMesh m, Material mat, bool smooth, Transform to)
        {
            var mesh = new Mesh { name = "Far " + name, indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(m.V); mesh.SetColors(m.C); if (m.U.Count == m.V.Count) mesh.SetUVs(0, m.U); mesh.SetTriangles(m.T, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); var g = new GameObject("Far " + name); g.transform.SetParent(to, false);
            var f = g.AddComponent<MeshFilter>(); Overwrite(mesh, $"{VArt}/Far {name}.asset", x => f.sharedMesh = x); if (f.sharedMesh == null) f.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{VArt}/Far {name}.asset"); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }

        /// <summary>Land as a height field over a rectangle.</summary>
        static FarMesh Field(float x0, float x1, float z0, float z1, int nx, int nz, System.Func<float, float, float> h, System.Func<float, float, float, Color> col)
        {
            var m = new FarMesh(); for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz), y = h(x, z); m.V.Add(new Vector3(x, y, z)); m.C.Add(col(x, y, z)); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + nx + 1; m.T.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); } return m;
        }

        static void FarAway()
        {
            var old = _lv.transform.Find("Far away"); if (old != null) Object.DestroyImmediate(old.gameObject); var root = new GameObject("Far away").transform; root.SetParent(_lv.transform, false); root.localRotation = Quaternion.Euler(0, 45, 0); var rnd = new System.Random(77); float Rn(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            Material Mat(string n, float air, float floor, float thick, float snow) { var m = new Material(Shader.Find("NewGame/Far")) { name = n }; m.SetFloat("_Air", air); m.SetFloat("_Floor", floor); m.SetFloat("_Thick", thick); m.SetFloat("_Snow", snow); return Overwrite(m, $"{VArt}/{n}.mat"); }
            var near = Mat("FarNear", 0.00125f, -76f, 15f, 50f); var mid = Mat("FarMid", 0.00125f, -66f, 18f, 14f); var last = Mat("FarLast", 0.00118f, -46f, 22f, 12f);
            Color rock = new Color(0.30f, 0.29f, 0.31f, 0f), wall = new Color(0.40f, 0.385f, 0.38f, 0.25f), tile = new Color(0.10f, 0.13f, 0.20f, 0.05f), water = new Color(1, 1, 1, 0.5f), fire = new Color(0.16f, 0.10f, 0.09f, 0.75f), lamp = new Color(1f, 0.58f, 0.24f, 1f);

            // ---------------------------------------------- the rock with the dead city
            Vector2 city = new Vector2(8, 285), cliff = new Vector2(172, 345);
            float City(float x, float z) { float d = new Vector2((x - city.x) / 1.35f, z - city.y).magnitude, n = Fbm(x * 0.022f, z * 0.022f, 5); float top = d < 17 ? -20f : d < 27 ? Mathf.Lerp(-20f, -33f, Mathf.SmoothStep(0, 1, (d - 17) / 6f)) : d < 42 ? Mathf.Lerp(-33f, -47f, Mathf.SmoothStep(0, 1, (d - 31) / 7f)) : -47f - (d - 42) * 1.25f; return top + (n - 0.55f) * Mathf.Clamp(d - 14, 1f, 26f) * 1.0f; }
            FarPiece("city rock", Field(city.x - 95, city.x + 95, city.y - 70, city.y + 60, 130, 90, City, (x, y, z) => rock), near, true, root);
            var c1 = new FarMesh(); Vector3 At(float x, float z, float up = 0) => new Vector3(x, City(x, z) + up, z);
            for (int i = 0; i < 1500 && c1.V.Count < 26000; i++)
            {   // houses on the two lower steps, turned to the rock, some without a roof
                float a = Rn(0, Mathf.PI * 2), d = Rn(0, 1) < 0.45f ? Rn(23.5f, 28.5f) : Rn(36, 47); float x = city.x + Mathf.Cos(a) * d * 1.35f, z = city.y + Mathf.Sin(a) * d; if (z > city.y + 14) continue; float w = Rn(3f, 5f), l = Rn(3.6f, 7f), h = Rn(3.4f, 7.5f), yaw = -a * Mathf.Rad2Deg + 90 + Rn(-14, 14); var p = At(x, z, -2.5f); var k = wall * Rn(0.75f, 1.1f); k.a = 0.25f; c1.Box(p, new Vector3(l, h + 2.5f, w), yaw, k); if (rnd.NextDouble() < 0.82) c1.Gable(p + Vector3.up * (h + 2.5f), new Vector3(w + 0.7f, Rn(2.4f, 4.4f), l + 0.7f), yaw + 90, tile, k); if (rnd.NextDouble() < 0.1) c1.Tower(p, 1.5f, h + Rn(6, 11), Rn(5, 8), k, tile, rnd);
            }
            foreach (var (d, r, h, n) in new[] { (19.5f, 1.9f, 11f, 11), (32f, 2f, 10f, 15) }) for (int i = 0; i < n; i++)
            {   // two rings of walls with towers
                float a = Mathf.PI * (0.93f + 1.14f * i / (n - 1f)), b = Mathf.PI * (0.93f + 1.14f * (i + 1) / (n - 1f)); Vector3 P(float g) => new Vector3(city.x + Mathf.Cos(g) * d * 1.35f, 0, city.y + Mathf.Sin(g) * d); var p = P(a); float y = City(p.x, p.z); c1.Tower(new Vector3(p.x, y - 6, p.z), r, h + 6 + Rn(0, 3), rnd.NextDouble() < 0.6 ? Rn(4, 7) : 0, wall, tile, rnd); if (i == n - 1) continue; var q = P(b); float y2 = City(q.x, q.z); var mm = (p + q) / 2; float ln = (q - p).magnitude; mm.y = Mathf.Min(y, y2) - 6; c1.Box(mm, new Vector3(ln, h * 0.62f + 6, 1.5f), -Mathf.Atan2(q.z - p.z, q.x - p.x) * Mathf.Rad2Deg, wall);
            }
            {   // the castle: a keep like a crown, a chapel, five great towers, bridges between them
                var o = new Vector3(city.x, 0, city.y); float g = -21.5f; foreach (var (x, z, r, h, roof) in new[] { (0f, 3f, 4.6f, 33f, 15f), (-10.5f, -3f, 3.2f, 23f, 11f), (10.5f, -2f, 3.2f, 26f, 12f), (-16.5f, 4f, 2.5f, 17f, 9f), (17.5f, 5f, 2.6f, 15f, 0f), (-4.8f, -8.5f, 1.8f, 15f, 8f), (4.8f, -8.5f, 1.8f, 15f, 8f), (3.4f, 6.5f, 1.5f, 41f, 8f) }) c1.Tower(o + new Vector3(x, g, z), r, h, roof, wall, tile, rnd);
                c1.Box(o + new Vector3(0, g, -1), new Vector3(20, 14, 10), 0, wall); c1.Gable(o + new Vector3(0, g + 14, -1), new Vector3(10.8f, 7f, 21), 90, tile, wall); c1.Box(o + new Vector3(0, g, -7.5f), new Vector3(8, 10, 6), 0, wall); c1.Gable(o + new Vector3(0, g + 10, -7.5f), new Vector3(8.6f, 6f, 6.6f), 0, tile, wall); c1.Box(o + new Vector3(-13.5f, g, 0.5f), new Vector3(7, 9, 5), -40, wall); c1.Box(o + new Vector3(14f, g, 1.5f), new Vector3(8, 8, 5), 45, wall);
                for (int i = -4; i <= 4; i++) { c1.Box(o + new Vector3(i * 2.3f, g, -6.3f), new Vector3(0.7f, 11, 1.6f), 0, wall); c1.Round(o + new Vector3(i * 2.3f, g + 11, -6.3f), 0.5f, 0.02f, 3.4f, tile, 6); }
            }
            FarPiece("city", c1, near, false, root);

            // ---------------------------------------------- the cliff with the monastery and the falls
            float Cliff(float x, float z) { float n = Fbm(x * 0.014f + 7, z * 0.014f, 5), e = z - cliff.y - 16f * Mathf.Sin(x * 0.045f + 1f) - (n - 0.5f) * 30f, side = Mathf.InverseLerp(84f, 40f, Mathf.Abs(x - cliff.x + 24f)); float top = -12f + (n - 0.5f) * 30f + Mathf.Clamp(e, 0, 70) * 0.22f; return Mathf.Lerp(-78f, top, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-26f, 6f, e)) * Mathf.SmoothStep(0, 1, side)); }
            FarPiece("cliff", Field(cliff.x - 118, cliff.x + 72, cliff.y - 52, cliff.y + 70, 150, 100, Cliff, (x, y, z) => rock * 0.92f), near, true, root);
            var c2 = new FarMesh(); { float mx = cliff.x + 4, mz = cliff.y + 14; float my = Cliff(mx, mz) - 3; var o = new Vector3(mx, my, mz); c2.Box(o, new Vector3(26, 13, 9), 6, wall); c2.Gable(o + Vector3.up * 13, new Vector3(9.8f, 6.5f, 27), 96, tile, wall); c2.Tower(o + new Vector3(-15, 0, -1), 3f, 25, 13, wall, tile, rnd); c2.Tower(o + new Vector3(14, 0, 1), 2.3f, 17, 8, wall, tile, rnd); c2.Box(o + new Vector3(3, 0, -9), new Vector3(9, 9, 8), 0, wall); c2.Gable(o + new Vector3(3, 9, -9), new Vector3(9.8f, 5, 8.8f), 0, tile, wall); }
            foreach (var (fx, wide) in new[] { (cliff.x - 22f, 5.5f), (cliff.x + 27f, 3.4f) })
            {   // water from the edge down to the mist; it keeps two metres before the rock
                float ez = cliff.y - 50; while (ez < cliff.y + 60 && Cliff(fx, ez) < -6f) ez += 0.5f; float yTop = Cliff(fx, ez) + 1f; var prev = new Vector3(fx, yTop, ez + 1); for (int i = 1; i <= 16; i++) { float y = Mathf.Lerp(yTop, -74f, i / 16f), z = ez + 1; while (z > cliff.y - 60 && Cliff(fx, z) > y - 1f) z -= 0.5f; z = Mathf.Min(z - 1.5f, prev.z); var now = new Vector3(fx, y, z); float w0 = wide * (0.5f + (i - 1) / 22f), w1 = wide * (0.5f + i / 22f); var l = Vector3.left; c2.Quad(now + l * w1, prev + l * w0, prev - l * w0, now - l * w1, water); prev = now; }
            }
            FarPiece("monastery", c2, near, false, root);
            var br = new FarMesh(); br.Bridge(new Vector3(cliff.x - 78, -40, cliff.y - 6), new Vector3(city.x + 44, -40, city.y + 4), 13f, 4.2f, 52f, new Color(0.34f, 0.32f, 0.32f, 0.05f), lamp); br.Bridge(new Vector3(city.x - 40, -40, city.y + 4), new Vector3(city.x - 210, -40, city.y + 60), 13f, 4.2f, 52f, new Color(0.34f, 0.32f, 0.32f, 0.05f), lamp); FarPiece("bridge", br, near, false, root);

            // ---------------------------------------------- the burning mountain and three chains
            var vol = new Vector2(104, 560); float Vol(float x, float z) { float d = new Vector2((x - vol.x) / 1.15f, z - vol.y).magnitude, n = Fbm(x * 0.012f + 3, z * 0.012f + 5, 5); float h = -70f + 118f * Mathf.Pow(Mathf.Clamp01(1f - d / 165f), 1.75f) + (n - 0.55f) * Mathf.Clamp(d * 0.55f, 4f, 40f); return d < 13 ? Mathf.Min(h, 24f + d * 0.8f) : h; }
            FarPiece("fire mountain", Field(vol.x - 185, vol.x + 185, vol.y - 165, vol.y + 40, 170, 100, Vol, (x, y, z) => { float d = new Vector2(x - vol.x, z - vol.y).magnitude, a = Mathf.Atan2(z - vol.y, x - vol.x); bool vein = d < 16 || d < 92 && Mathf.Abs(Mathf.Sin(a * 3.5f + 0.9f + Mathf.PerlinNoise(d * 0.05f, 3f) * 1.6f)) < 0.10f - d * 0.0006f; return vein ? fire : new Color(0.17f, 0.15f, 0.16f, 0f); }), mid, true, root);
            FarMesh Chain(float z, float deep, float half, float foot, float high, float wave, float seed, float shade) => Field(-half + 20, half + 20, z, z + deep, 220, 26, (x, zz) => { float v = (zz - z) / deep, up = Mathf.Sin(Mathf.Clamp01(v * 1.15f) * Mathf.PI * 0.5f), n = Fbm(x * wave + seed, zz * wave * 1.2f + seed, 6), big = Mathf.PerlinNoise(x * wave * 0.45f + seed * 3, seed); return foot + (high - foot) * up * Mathf.Pow(n, 1.7f) * (0.75f + 1.0f * big); }, (x, y, zz) => rock * shade);
            FarPiece("chain 1", Chain(430, 70, 420, -76, 34, 0.0105f, 11f, 0.9f), mid, true, root); FarPiece("chain 2", Chain(640, 80, 560, -70, 88, 0.0072f, 23f, 0.95f), last, true, root); FarPiece("chain 3", Chain(760, 70, 640, -60, 150, 0.0050f, 37f, 1f), last, true, root);

            // ---------------------------------------------- mist between them, smoke over the fire
            var air = Overwrite(new Material(Shader.Find("NewGame/FarAir")) { name = "FarAir" }, $"{VArt}/FarAir.mat"); var mi = new FarMesh(); void Card(float x, float y, float z, float w, float h, Color k) => mi.Quad(new Vector3(x - w / 2, y, z), new Vector3(x - w / 2, y + h, z), new Vector3(x + w / 2, y + h, z), new Vector3(x + w / 2, y, z), k);
            Card(20, -78, 625, 1200, 84, new Color(0, 0.4f, 0.1f, 0.85f)); Card(vol.x + 12, 20, vol.y + 4, 190, 150, new Color(1, 0, 0, 0.9f)); Card(20, -84, 415, 900, 70, new Color(0, 0.9f, 0.5f, 0.85f)); Card(40, -84, 300, 640, 58, new Color(0, 1.5f, 0.8f, 0.7f)); Card(30, -88, 196, 420, 46, new Color(0, 2.2f, 0.3f, 0.65f)); FarPiece("mist", mi, air, false, root);
        }

        /// <summary>Only the far background new, in the village as it is (to try things). "ng.sh village" builds the same.</summary>
        public static string FarOnly()
        {
            var s = EditorSceneManager.OpenScene(SceneVillage); foreach (var g in s.GetRootGameObjects()) if (g.GetComponentInChildren<Village>() != null) _lv = g.GetComponentInChildren<Village>().gameObject; FarAway(); int v = 0; foreach (var f in _lv.transform.Find("Far away").GetComponentsInChildren<MeshFilter>()) v += f.sharedMesh.vertexCount; EditorSceneManager.SaveScene(s); AssetDatabase.SaveAssets(); return $"far ok, {v} points";
        }
    }
}
