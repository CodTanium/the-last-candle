using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Candlepeak: the village on the mountain top where the game begins. One height function makes the whole land
    /// (flat village, cliffs, the shoulder with the waterfall, the valley far below, snow peaks around it).
    /// Screen up = north-east (+x +z): that side is kept open, so the valley is always in the picture.
    /// </summary>
    public static partial class CryptBuilder
    {
        public const string SceneVillage = "Assets/Game/Generated/Village.unity"; const string VArt = "Assets/Game/Generated/Village";
        const float ValleyY = -78f, WaterY = -80.6f;
        static readonly Vector2[][] Roads =
        {
            new[] { V2(0, 0), V2(-6, 13), V2(-9, 24), V2(-10, 35) }, new[] { V2(0, 0), V2(14, 2), V2(27, 4) }, new[] { V2(26, 17), V2(30, 8), V2(31, -4), V2(27, -15) },
            new[] { V2(0, 0), V2(12, 13), V2(24, 25), V2(33, 33) }, new[] { V2(0, 0), V2(-12, 2), V2(-21, 4) }, new[] { V2(0, 0), V2(-9, -9), V2(-17, -18) }, new[] { V2(0, 0), V2(2, -14), V2(4, -25) }, new[] { V2(2, -14), V2(12, -18), V2(20, -22) }, new[] { V2(-12, 2), V2(-20, -8), V2(-23, -9) },
            new[] { V2(-26.5f, 4), V2(-21, 4) }, new[] { V2(-29.7f, -10.2f), V2(-24, -10), V2(-23, -9) }, new[] { V2(-18.5f, -28.6f), V2(-18, -23), V2(-17, -18) }, new[] { V2(-7.6f, -31.5f), V2(-10, -31), V2(-14, -28), V2(-18, -27) }, new[] { V2(4.8f, -35.4f), V2(4, -33), V2(4, -25) }, new[] { V2(8.6f, -27.8f), V2(4, -28) }, new[] { V2(-31, -22.3f), V2(-25, -22), V2(-18, -22) }
        };
        static readonly Vector2[] Brook = { V2(-25, 21), V2(-18, 22.5f), V2(-9, 24.5f), V2(2, 27.5f), V2(12, 33), V2(18, 41), V2(21, 50) };
        static readonly (float x, float z, float yaw, int seed, int depth)[] Homes = { (-35, 3.3f, 93.2f, 0, 12), (-36.5f, -12.8f, 78.6f, 4, 10), (-26, -34.7f, 58, 7, 14), (-6, -39.8f, -2.6f, 1, 12), (7, -42.4f, -8.1f, 3, 10), (16.7f, -30.2f, -65.4f, 6, 12), (-36.6f, -27, 59.7f, 2, 10) };   // places searched so that nothing overlaps
        static readonly (string key, float x, float z)[] Doors = { ("ember", 27.5f, 19f), ("frost", 33.5f, 8.5f), ("grove", 34.5f, -4f), ("storm", 30f, -17f) };
        static Vector2 V2(float x, float z) => new Vector2(x, z);
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Nz(float x, float z, float s, float o = 0) => Mathf.PerlinNoise(x * s + 300.3f + o, z * s + 700.7f + o);
        static float Ridge(float x, float z, float s) { float v = 0, a = 0.55f; for (int i = 0; i < 4; i++) { v += (1f - Mathf.Abs(Nz(x, z, s, i * 17.7f) * 2 - 1)) * a; a *= 0.45f; s *= 2.13f; } return v; }
        static float Deg(float x, float z) => Mathf.Repeat(Mathf.Atan2(z, x) * Mathf.Rad2Deg, 360f);
        static float Edge(float deg) { float a = deg * Mathf.Deg2Rad; return 42.5f + 15f * (1f - Smooth(45f, 85f, Mathf.Abs(Mathf.DeltaAngle(deg, 235f)))) + 3.2f * Mathf.Sin(a * 3 + 1) + 1.8f * Mathf.Sin(a * 7 + 2) + 1.0f * Mathf.Sin(a * 13); }
        static float Shoulder(float deg) => 1f - Smooth(38f, 62f, Mathf.Abs(Mathf.DeltaAngle(deg, 142f)));
        static float Line(Vector2[] p, float x, float z) { float best = 1e9f; var q = V2(x, z); for (int i = 0; i + 1 < p.Length; i++) { var d = p[i + 1] - p[i]; float t = Mathf.Clamp01(Vector2.Dot(q - p[i], d) / d.sqrMagnitude); best = Mathf.Min(best, (q - p[i] - d * t).magnitude); } return best; }
        static float River(float x, float z) => Mathf.Abs(z - x * -0.55f - 175f - 45f * Mathf.Sin(x / 75f)) * 0.87f;

        static float Land(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z), a = Deg(x, z), d = r - Edge(a); float brook = Line(Brook, x, z); float carve = 1.5f * (1f - Smooth(1.6f, 2.9f, brook)); float pool = 1.7f * (1f - Smooth(4.2f, 6.2f, (V2(x, z) - Brook[0]).magnitude)); carve = Mathf.Max(carve, pool);
            if (d <= 0) return -carve;
            float rough = Ridge(x, z, 0.035f) - 0.45f, k = Shoulder(a);
            float drop = -(Smooth(0, 3.5f, d) * 7f + Smooth(1.5f, 13f, d) * 26f + Smooth(8f, 95f, d) * 45f) + rough * Mathf.Min(d, 16f) * 1.1f;
            float rise = Smooth(0, 7f, d) * 11f + Smooth(4f, 70f, d) * 58f + rough * Mathf.Min(d, 32f) * 1.25f; rise = Mathf.Lerp(rise, drop, Smooth(75f, 190f, d));
            float h = Mathf.Lerp(drop, rise, k) - carve * (1f - Smooth(0f, 6f, d));
            float valley = ValleyY + (Nz(x, z, 0.013f) - 0.5f) * 14f + (Nz(x, z, 0.05f) - 0.5f) * 2.5f; h = Mathf.Max(h, valley); if (h < valley + 6f) h -= 6f * Mathf.Exp(-Mathf.Pow(River(x, z) / 11f, 2f)) * (1f - Mathf.Clamp01((h - valley) / 6f));
            float m = Smooth(270f, 520f, r); if (m > 0) h = Mathf.Lerp(h, Mathf.Max(h, ValleyY + 14f + Mathf.Pow(Ridge(x, z, 0.0047f), 2.6f) * 175f), m); return h;
        }

        static Color Ground(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z), pave = 1f - Smooth(8.2f, 9.4f, r), dirt = 0f; for (int i = 0; i < Roads.Length; i++) { float d = Line(Roads[i], x, z); if (i <= 3) pave = Mathf.Max(pave, 1f - Smooth(1.2f, 1.9f, d)); dirt = Mathf.Max(dirt, 1f - Smooth(1.2f, 3.1f, d)); }
            foreach (var g in Doors) pave = Mathf.Max(pave, 1f - Smooth(3.4f, 4.4f, (V2(g.x, g.z) - V2(x, z)).magnitude)); if (InHome(x, z, 1.5f)) dirt = Mathf.Max(dirt, 0.8f);
            float b = Line(Brook, x, z), p = (V2(x, z) - Brook[0]).magnitude; if (r < 60) { dirt = Mathf.Max(dirt, 1f - Smooth(2.4f, 3.6f, b)); dirt = Mathf.Max(dirt, 1f - Smooth(6f, 7.5f, p)); } if (b < 2.6f || p < 6) pave = 0;
            float forest = r > 85 ? Smooth(0.42f, 0.62f, Nz(x, z, 0.018f, 5f)) * Smooth(16f, 30f, River(x, z)) * (r < 300 ? 1 : 0.6f) : 0; return new Color(dirt, pave, forest * 0.85f, 1f);
        }

        /// <summary>True when nothing stands or runs here (roads, water, houses, gates and things placed before).</summary>
        static readonly List<Vector3> _taken = new List<Vector3>();
        static bool Free(float x, float z, float rad, bool roads = true)
        {
            float r = Mathf.Sqrt(x * x + z * z); if (r > Edge(Deg(x, z)) - 1.2f || r < 9.8f + rad) return false; if (Line(Brook, x, z) < 3f + rad || (V2(x, z) - Brook[0]).magnitude < 6.6f + rad) return false;
            if (roads) foreach (var p in Roads) if (Line(p, x, z) < 1.7f + rad) return false; if (InHome(x, z, 1.6f + rad)) return false; foreach (var g in Doors) if ((V2(g.x, g.z) - V2(x, z)).magnitude < 4f + rad) return false;
            foreach (var t in _taken) if ((V2(t.x, t.z) - V2(x, z)).sqrMagnitude < (t.y + rad) * (t.y + rad)) return false; return true;
        }
        static void Take(float x, float z, float r) => _taken.Add(new Vector3(x, r, z));

        // ------------------------------------------------------------------ materials
        static readonly Dictionary<string, Material> _vm = new Dictionary<string, Material>();
        static Texture2D Tex(string path, bool normal = false)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter ti) return null; bool cut = path.Contains("stylized-nature") && !normal; if ((normal && ti.textureType != TextureImporterType.NormalMap) || ti.anisoLevel != 8 || (cut && !ti.mipMapsPreserveCoverage)) { if (normal) ti.textureType = TextureImporterType.NormalMap; ti.anisoLevel = 8; if (cut) { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; ti.alphaIsTransparency = true; } ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static string Photo(string pack, string kind) => Directory.GetFiles("Assets/ThirdParty/ambientcg-" + pack, "*_" + kind + ".jpg", SearchOption.AllDirectories).First().Replace('\\', '/');
        static Material Scenery(string name, string tex, string normal, Color tint, float cut = 0, float wind = 0, float flutter = 0, float through = 0, float round = 0, float vary = 0, float smooth = 0.15f, bool window = true, float root = 0)
        {
            if (_dry) { name += " dry"; window = false; } if (_vm.TryGetValue(name, out var have) && have != null) return have; var m = new Material(Shader.Find("NewGame/Scenery")) { name = name, enableInstancing = true }; if (tex != null) m.SetTexture("_BaseMap", Tex(tex)); if (normal != null && File.Exists(normal)) m.SetTexture("_BumpMap", Tex(normal, true)); m.SetColor("_BaseColor", tint);
            m.SetFloat("_Cutoff", cut); m.SetFloat("_Wind", wind); m.SetFloat("_Flutter", flutter); m.SetFloat("_Through", through); m.SetFloat("_Round", round); m.SetFloat("_Vary", vary); m.SetFloat("_Smooth", smooth); m.SetFloat("_Window", window ? 1 : 0); m.SetFloat("_Root", root); m.SetFloat("_Dry", _dry ? 1 : 0); return _vm[name] = Overwrite(m, $"{VArt}/{name}.mat");
        }
        const string NT = "Assets/ThirdParty/quaternius-stylized-nature/Textures/";
        static Material Leaf(string name, string tex, Color c, float mono = 0) { var m = Scenery(name, NT + tex, null, c, 0.4f, 0.012f, 0.012f, 0.38f, 0.75f, 0.3f, 0.08f); m.SetFloat("_Mono", mono); EditorUtility.SetDirty(m); return m; }
        static Material Bark(string kind, Color c) => Scenery("Bark " + kind, NT + $"Bark_{kind}.png", NT + $"Bark_{kind}_Normal.png", c, 0, 0.012f);
        static Material Herb(string name, string tex, Color c, float wind = 0.35f) => Scenery(name, NT + tex, null, c, 0.4f, wind, 0.006f, 0.35f, 0.9f, 0.3f, 0.08f, false, 0.75f);

        /// <summary>Kit pieces come with empty materials: match them by name with the textures of their own pack.</summary>
        static void Dress(GameObject go, string pack, Color tint)
        {
            var tex = Directory.GetFiles("Assets/ThirdParty/" + pack, "*.png", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => p.ToLower().Contains("basecolor")).ToArray();
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string key = m == null ? "" : System.Text.RegularExpressions.Regex.Replace(m.name.ToLower(), "^(mi|m|mat|t)_", ""); var words = System.Text.RegularExpressions.Regex.Split(key, "[^a-z]+").Where(w => w.Length > 2).ToArray(); string best = null; int score = 0;
                foreach (var t in tex) { var n = Path.GetFileNameWithoutExtension(t).ToLower(); int s = words.Count(w => n.Contains(w)) * 10 - n.Length / 8; if (key.Contains("unevenbrick") && n.Contains("unevenbrick")) s += 20; if (s > score) { score = s; best = t; } }
                if (best == null) { if (key.Contains("glass") || key.Contains("window")) return Scenery("Pane", null, null, new Color(0.14f, 0.2f, 0.26f), smooth: 0.85f); return Scenery("Kit " + (key == "" ? "plain" : key), null, null, m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") * tint : tint); }
                return Scenery("Kit " + Path.GetFileNameWithoutExtension(best) + (tint == Color.white ? "" : ColorUtility.ToHtmlStringRGB(tint)), best, best.Replace("BaseColor", "Normal"), tint, smooth: 0.18f);
            }).ToArray();
        }

        static GameObject Model(string path, Transform parent, Vector3 at, float yaw, float scale, bool still = true)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (pf == null) { Debug.LogWarning("[village] missing " + path); return null; } var root = new GameObject(Path.GetFileNameWithoutExtension(path)); root.transform.SetParent(parent, false); var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, root.transform); g.transform.localPosition = Vector3.zero; foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); root.transform.localScale = Vector3.one * scale; return root;
        }

        static GameObject Plant(string id, float x, float z, float height, Material leaf, Material bark, float solid = 0f, bool shadow = true, float sink = 0.05f)
        {
            var g = Model($"Assets/ThirdParty/quaternius-stylized-nature/FBX (Unity)/{id}.fbx", _lv.transform, Vector3.zero, 0, 1); if (g == null) return null; var b = Measure(g); float k = height / b.size.y; g.transform.localScale = Vector3.one * k; g.transform.SetPositionAndRotation(new Vector3(x, Land(x, z) - sink - b.min.y * k, z), Quaternion.Euler(0, R(0, 360), 0));
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => m != null && (m.name.StartsWith("Bark") || m.name.StartsWith("Rocks")) ? bark ?? leaf : m != null && m.name.StartsWith("Flowers") ? Herb("Blooms", "Flowers.png", Color.white, 0.1f) : m != null && m.name.StartsWith("Mushrooms") ? Herb("Caps", "Mushrooms.png", Color.white, 0f) : leaf).ToArray(); r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            if (solid > 0) { var c = g.AddComponent<CapsuleCollider>(); c.radius = solid / k; c.height = 4f / k; c.center = Vector3.up * 2f / k; Take(x, z, solid + 0.7f); } return g;
        }

        // ------------------------------------------------------------------ build
        [MenuItem("NewGame/Build the village")]
        public static void Village()
        {
            _rng = new System.Random(21); _taken.Clear(); _vm.Clear(); Directory.CreateDirectory(VArt); AssetDatabase.StartAssetEditing(); AssetDatabase.StopAssetEditing(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var level = _lv = new GameObject("Level");
            _iron = Scenery("Iron", null, null, new Color(0.17f, 0.17f, 0.19f), smooth: 0.5f); _wood = Scenery("Wood", Photo("Planks037A", "Color"), Photo("Planks037A", "NormalGL"), new Color(0.95f, 0.78f, 0.6f)); var stone = Scenery("Hewn stone", Photo("Rock030", "Color"), Photo("Rock030", "NormalGL"), new Color(0.95f, 0.92f, 0.88f)); _trimM = stone;
            Overwrite(new Material(Shader.Find("NewGame/Puff")) { name = "FxPuff" }, "Assets/Game/Resources/Materials/FxPuff.mat"); Sky(); Mountain(); Floor(); Water(stone); Square(stone); Town(); Gates(stone); Things(); Growth(); Below(); People();

            new GameObject("PlayerStart").AddComponent<PlayerStart>().transform.position = new Vector3(-5.5f, 0, -8f);
            var v = new GameObject("Village").AddComponent<Village>(); v.Sun = RenderSettings.sun; new GameObject("GameDirector").AddComponent<GameDirector>();
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 900f; cam.gameObject.AddComponent<AudioListener>(); cam.fieldOfView = 34f; cam.transform.rotation = Quaternion.Euler(38f, 45f, 0f); cam.transform.position = new Vector3(0, 1, 0) - cam.transform.forward * 24f;
            var surface = level.AddComponent<NavMeshSurface>(); surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders; surface.BuildNavMesh(); Overwrite(surface.navMeshData, $"{VArt}/NavMesh.asset", d => surface.navMeshData = d);
            EditorSceneManager.SaveScene(scene, SceneVillage); Scenes(); AssetDatabase.SaveAssets();
        }
        public static void Scenes() { EditorBuildSettings.scenes = new[] { SceneVillage, SceneOne, SceneTwo }.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray(); }

        static void Sky()
        {
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(_lv.transform); sun.type = LightType.Directional; sun.color = new Color(1f, 0.86f, 0.66f); sun.intensity = 2.1f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.82f; sun.transform.rotation = Quaternion.Euler(36f, 108f, 0f); RenderSettings.sun = sun;
            var m = Overwrite(new Material(Shader.Find("NewGame/Sky")) { name = "Sky" }, $"{VArt}/Sky.mat"); RenderSettings.skybox = m; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.5f, 0.62f, 0.86f); RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.5f); RenderSettings.ambientGroundColor = new Color(0.26f, 0.25f, 0.2f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.9f); RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 620f; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = 0.6f;
        }

        static void Mountain()
        {
            var m = new Material(Shader.Find("NewGame/Land")) { name = "Land" }; void T(string slot, string path, bool n = false) => m.SetTexture(slot, Tex(path, n)); T("_Grass", Photo("Grass007", "Color")); T("_GrassN", Photo("Grass007", "NormalGL"), true); T("_Dirt", Photo("Ground103", "Color")); T("_Rock", Photo("Rocks011", "Color")); T("_RockN", Photo("Rocks011", "NormalGL"), true); T("_Snow", Photo("Snow006", "Color")); T("_Pave", Photo("PavingStones138", "Color")); T("_PaveN", Photo("PavingStones138", "NormalGL"), true); m = Overwrite(m, $"{VArt}/Land.mat");
            Sheet("Summit", -66, 66, 0.75f, m, null, (x, z) => InHome(x, z, 0.5f)); Sheet("World", -600, 600, 6f, m, (x, z) => Mathf.Abs(x) < 66 && Mathf.Abs(z) < 66);
        }

        static float Coarse(float x, float z) { float a = Mathf.Floor(x / 6f) * 6f, b = Mathf.Floor(z / 6f) * 6f, u = (x - a) / 6f, w = (z - b) / 6f; return Mathf.Lerp(Mathf.Lerp(Land(a, b), Land(a + 6f, b), u), Mathf.Lerp(Land(a, b + 6f), Land(a + 6f, b + 6f), u), w); }
        static void Sheet(string name, float a, float b, float step, Material mat, System.Func<float, float, bool> skip, System.Func<float, float, bool> hole = null)
        {
            int n = Mathf.RoundToInt((b - a) / step) + 1; var v = new Vector3[n * n]; var nm = new Vector3[n * n]; var c = new Color[n * n]; float e = step * 0.5f;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = a + i * step, z = a + j * step; int k = j * n + i; float y = Land(x, z); if (skip == null) y = Mathf.Lerp(y, Coarse(x, z), Smooth(60f, 65.9f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)))); v[k] = new Vector3(x, y, z); nm[k] = new Vector3(Land(x - e, z) - Land(x + e, z), 2 * e, Land(x, z - e) - Land(x, z + e)).normalized; c[k] = Ground(x, z); }
            var t = new List<int>(); for (int j = 0; j + 1 < n; j++) for (int i = 0; i + 1 < n; i++) { float x = a + (i + 0.5f) * step, z = a + (j + 0.5f) * step; if (skip != null && skip(x, z) || hole != null && hole(x, z)) continue; int k = j * n + i; t.AddRange(new[] { k, k + n, k + n + 1, k, k + n + 1, k + 1 }); }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(nm); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); m = Overwrite(m, $"{VArt}/{name}.asset"); var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = skip == null ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>What feet touch: one flat floor inside the cliff edge, a wall nobody sees around it, and the brook with one bridge.</summary>
        static void Floor()
        {
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>(); const int N = 120; for (int i = 0; i < N; i++) { float d = i * 360f / N, r = Edge(d) - 0.5f; v.Add(new Vector3(Mathf.Cos(d * Mathf.Deg2Rad) * r, 0, Mathf.Sin(d * Mathf.Deg2Rad) * r)); t.AddRange(new[] { 0, (i + 1) % N + 1, i + 1 }); }
            var cut = new List<Vector3[]>(); for (int i = 0; i < t.Count; i += 3) cut.Add(new[] { v[t[i]], v[t[i + 1]], v[t[i + 2]] }); cut = CutHomes(cut); var fv = new List<Vector3>(); var ft = new List<int>(); foreach (var p in cut) { int b = fv.Count; fv.AddRange(p); for (int i = 1; i + 1 < p.Length; i++) ft.AddRange(new[] { b, b + i, b + i + 1 }); }
            var m = new Mesh { name = "Floor" }; m.SetVertices(fv); m.SetTriangles(ft, 0); m.RecalculateNormals(); m = Overwrite(m, $"{VArt}/Floor.asset"); var g = new GameObject("Floor collider"); g.transform.SetParent(_lv.transform); g.AddComponent<MeshCollider>().sharedMesh = m;
            for (int i = 0; i < N; i++) { var p = v[i + 1] * 0.975f; var q = v[(i + 1) % N + 1] * 0.975f; var w = new GameObject("Edge"); w.transform.SetParent(_lv.transform); w.transform.SetPositionAndRotation((p + q) / 2 + Vector3.up * 2, Quaternion.LookRotation(q - p)); w.AddComponent<BoxCollider>().size = new Vector3(0.5f, 4f, (q - p).magnitude + 0.3f); }
            for (int i = 0; i + 1 < Brook.Length; i++) for (float k = 0; k < 1; k += 0.1f) { var p = Vector2.Lerp(Brook[i], Brook[i + 1], k); if (p.magnitude > 52 || Mathf.Abs(p.x + 9) < 2.2f) continue; Solid(_lv, "Brook", new Vector3(p.x, 0.4f, p.y), new Vector3(3.2f, 0.8f, 3.2f)); } var pl = new GameObject("Pool"); pl.transform.SetParent(_lv.transform); pl.transform.position = new Vector3(Brook[0].x, 0, Brook[0].y); var cc = pl.AddComponent<CapsuleCollider>(); cc.radius = 5.4f; cc.height = 12f;
        }

        static void Water(Material stone)
        {
            var w = new Material(Shader.Find("NewGame/Water")) { name = "Brook" }; w.SetColor("_Deep", new Color(0.03f, 0.17f, 0.2f, 0.66f)); w.SetColor("_Light", new Color(0.4f, 0.75f, 0.75f, 1)); w = Overwrite(w, $"{VArt}/Brook.mat"); var m = new Mesher(); for (int i = 0; i + 1 < Brook.Length - 1; i++) { var d = (Brook[i + 1] - Brook[i]).normalized * 0.4f; Vector3 P(Vector2 p, float s) { var n = new Vector2(-d.y, d.x) / 0.4f * 3.2f * s; return new Vector3(p.x + n.x, -0.38f, p.y + n.y); } var a = Brook[i] - d; var b = Brook[i + 1] + d; m.Quad(P(a, -1), P(a, 1), P(b, 1), P(b, -1), Vector3.up); }
            var pool = Brook[0]; for (int i = 0; i < 24; i++) { Vector3 C(int k) => new Vector3(pool.x + Mathf.Cos(k * Mathf.PI / 12) * 6.4f, -0.37f, pool.y + Mathf.Sin(k * Mathf.PI / 12) * 6.4f); m.Tri(new Vector3(pool.x, -0.37f, pool.y), C(i), C(i + 1), Vector3.up); } m.Save(_lv, "Brook water", w, false);
            var f = Overwrite(new Material(Shader.Find("NewGame/Fall")) { name = "Fall" }, $"{VArt}/Fall.mat"); // the great fall: down the shoulder into the pool, in three steps
            var dir = V2(Mathf.Cos(142 * Mathf.Deg2Rad), Mathf.Sin(142 * Mathf.Deg2Rad)); Ribbon("Great fall", f, new[] { (V2(-25, 21) + dir * 26f, 27f, 2f), (V2(-25, 21) + dir * 14.5f, 25f, 2.4f), (V2(-25, 21) + dir * 11.5f, 16f, 2.6f), (V2(-25, 21) + dir * 9f, 14.5f, 3f), (V2(-25, 21) + dir * 5.4f, 5f, 3.2f), (V2(-25, 21) + dir * 3.6f, -0.3f, 3.5f) }, dir);
            var e = (Brook[5] - Brook[4]).normalized; var lip = Brook[5] - e * 1.5f; Ribbon("Cliff fall", f, new[] { (lip, -0.36f, 2.4f), (lip + e * 4f, -1.2f, 2.4f), (lip + e * 7f, -14f, 3f), (lip + e * 9.5f, -40f, 4.5f), (lip + e * 14f, -78f, 7f) }, -e);
            foreach (var (p, y, s) in new[] { (pool + dir * 3.4f, 0.2f, 1f), (lip + e * 6f, -6f, 1.6f) }) Mist(new Vector3(p.x, y, p.y), s);
            // rocks round the pool and under the falls
            var rock = Scenery("Rock", Photo("Rocks011", "Color"), Photo("Rocks011", "NormalGL"), new Color(1.15f, 1.1f, 1.02f)); for (int i = 0; i < 26; i++) { float an = i * 360f / 26 * Mathf.Deg2Rad, rr = R(6.3f, 7.2f); float x = pool.x + Mathf.Cos(an) * rr, z = pool.y + Mathf.Sin(an) * rr; if (Line(Brook, x, z) < 3f || Vector2.Dot(V2(x, z) - pool, new Vector2(0.4f, -0.9f)) > 5.8f && i % 2 == 0) continue; Plant("Rock_Medium_" + _rng.Next(1, 4), x, z, R(0.5f, 1.5f), rock, rock, 0, true, 0.25f); }
            for (int i = 1; i < 6; i++) for (int s = -1; s <= 1; s += 2) { var d = (Brook[i] - Brook[i - 1]).normalized; for (float k = 0; k < 1; k += 0.12f) { var p = Vector2.Lerp(Brook[i - 1], Brook[i], k) + new Vector2(-d.y, d.x) * s * R(2.7f, 3.4f); if (Mathf.Abs(p.x + 9) < 2.6f || p.magnitude > 43 || (p - pool).magnitude < 7 || R(0, 1) < 0.35f) continue; Plant("Rock_Medium_" + _rng.Next(1, 4), p.x, p.y, R(0.25f, 0.7f), rock, rock, 0, true, 0.12f); } }
            // the bridge
            var br = new Mesher(); for (int i = 0; i < 17; i++) { float z = 20.6f + i * 0.46f, y = 0.42f * Mathf.Sin(i / 16f * Mathf.PI) + 0.04f; br.Block(new Vector3(-9 + R(-0.04f, 0.04f), y, z), new Vector3(3.5f, 0.12f, 0.42f), 0.03f, Quaternion.Euler(0, R(-2, 2), 0)); } foreach (var x in new[] { -10.75f, -7.25f }) { for (int i = 0; i < 5; i++) br.Block(new Vector3(x, 0.55f + 0.4f * Mathf.Sin(i / 4f * Mathf.PI), 20.7f + i * 1.8f), new Vector3(0.18f, 1.2f, 0.18f), 0.03f); for (int i = 0; i < 4; i++) { float y0 = 1f + 0.4f * Mathf.Sin(i / 4f * Mathf.PI), y1 = 1f + 0.4f * Mathf.Sin((i + 1) / 4f * Mathf.PI); br.Block(new Vector3(x, (y0 + y1) / 2, 21.6f + i * 1.8f), new Vector3(0.12f, 0.12f, 1.9f), 0.03f, Quaternion.Euler(-Mathf.Atan2(y1 - y0, 1.8f) * Mathf.Rad2Deg, 0, 0)); } Solid(_lv, "Rail", new Vector3(x, 0.6f, 24.3f), new Vector3(0.25f, 1.2f, 7.4f)); } br.Save(_lv, "Bridge", _wood);
        }

        static void Ribbon(string name, Material mat, (Vector2 p, float y, float w)[] pts, Vector2 back)
        {
            var side = new Vector3(-back.y, 0, back.x); var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); float len = 0; for (int i = 0; i < pts.Length; i++) { var c = new Vector3(pts[i].p.x, pts[i].y, pts[i].p.y); if (i > 0) len += (c - new Vector3(pts[i - 1].p.x, pts[i - 1].y, pts[i - 1].p.y)).magnitude; v.Add(c - side * pts[i].w); v.Add(c + side * pts[i].w); uv.Add(new Vector2(0, len / 12f)); uv.Add(new Vector2(1, len / 12f)); if (i > 0) { int k = i * 2; t.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); } }
            for (int i = 0; i < uv.Count; i++) uv[i] = new Vector2(uv[i].x, len / 12f - uv[i].y); var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); m = Overwrite(m, $"{VArt}/{name}.asset"); var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off;
        }
        static void Mist(Vector3 at, float size) { var g = new GameObject("Spray"); g.transform.SetParent(_lv.transform); g.transform.position = at; var a = g.AddComponent<Air>(); a.Kind = Air.What.Spray; a.Size = size; }

        static GameObject Prp(string id, float x, float z, float yaw, float height, bool solid = true, float y = 0, Color? tint = null)
        {
            if (y == 0 && InHome(x, z, 1.4f)) return null; var g = Model($"Assets/ThirdParty/quaternius-fantasy-props/Exports/FBX/{id}.fbx", _lv.transform, Vector3.zero, 0, 1); if (g == null) return null; var b = Measure(g); float k = height / b.size.y; g.transform.localScale = Vector3.one * k; Dress(g, "quaternius-fantasy-props", tint ?? Color.white); g.transform.SetPositionAndRotation(new Vector3(x, y - b.min.y * k, z), Quaternion.Euler(0, yaw, 0)); if (solid) { var c = g.AddComponent<BoxCollider>(); c.size = b.size; c.center = b.center; Take(x, z, Mathf.Max(b.size.x, b.size.z) * k * 0.5f); } return g;
        }

        /// <summary>The square: the last candle itself, taller than a house, on its worn steps.</summary>
        static void Square(Material stone)
        {
            var s = new Mesher(); for (int i = 0; i < 3; i++) s.Prism(new Vector3(0, i * 0.24f, 0), 3.7f - i * 0.75f, 3.55f - i * 0.75f, 0.24f, 12); s.Prism(new Vector3(0, 0.72f, 0), 1.35f, 1.05f, 0.7f, 8); s.Prism(new Vector3(0, 1.42f, 0), 1.3f, 1.4f, 0.25f, 8); s.Save(_lv, "Candle steps", stone);
            var wax = Scenery("Wax", null, null, new Color(0.96f, 0.88f, 0.72f), through: 0.5f, smooth: 0.45f); var c = new Mesher(); c.Prism(new Vector3(0, 1.6f, 0), 0.95f, 0.8f, 3.6f, 14); for (int i = 0; i < 16; i++) { float a = i * 22.5f + R(-6, 6), h = R(0.5f, 2.4f); var d = Quaternion.Euler(0, a, 0) * Vector3.forward; c.Prism(d * 0.82f + Vector3.up * (5.15f - h), 0.11f, 0.17f, h, 6); } c.Save(_lv, "The last candle", wax); var wick = new Mesher(); wick.Prism(new Vector3(0, 5.2f, 0), 0.06f, 0.05f, 0.4f, 6); wick.Save(_lv, "Wick", _iron);
            Point(_lv, "Candle flame", new Vector3(0, 5.9f, 0), new Color(1f, 0.7f, 0.32f), 14f, 17f, false, 1.5f); var cap = new GameObject("Candle body").AddComponent<CapsuleCollider>(); cap.transform.SetParent(_lv.transform); cap.radius = 3.3f; cap.height = 12f; Take(0, 0, 4.5f);
            for (int i = 0; i < 8; i++) { float a = i * 45 + 22.5f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward * 8.1f; if (i % 2 == 0) { Prp("Bench", d.x, d.z, a, 0.75f); continue; } var post = new Mesher(); post.Block(d + Vector3.up * 1.4f, new Vector3(0.16f, 2.8f, 0.16f), 0.03f); post.Block(d * 0.96f + Vector3.up * 2.72f, new Vector3(0.12f, 0.12f, 0.8f), 0.02f, Quaternion.Euler(0, a, 0)); post.Save(_lv, "Lamp post", _iron); Prop(_lv, "Lantern_01", d * 0.93f + Vector3.up * 2.15f, a, 0.5f, false); Point(_lv, "Lamp", d * 0.93f + Vector3.up * 2.4f, new Color(1f, 0.72f, 0.38f), 2.4f, 7f, false, 0f); Solid(_lv, "Post", d + Vector3.up, new Vector3(0.3f, 2f, 0.3f)); Take(d.x, d.z, 0.5f); }
        }

        static void Town()
        {
            for (int i = 0; i < Homes.Length; i++) House(i);
            // market: four stalls, each trader with their own cloth
            foreach (var (x, z, yaw, col, goods) in new[] { (13.2f, -6.2f, 295f, new Color(1f, 0.55f, 0.5f), "FarmCrate_Apple"), (8.6f, -12.4f, 325f, new Color(0.6f, 0.75f, 1f), "FarmCrate_Carrot"), (14f, 7.4f, 235f, new Color(1f, 0.85f, 0.5f), "Barrel_Apples"), (-13.4f, -4.8f, 80f, new Color(0.7f, 1f, 0.7f), "Crate_Wooden") })
            { var q = Quaternion.Euler(0, yaw, 0); Prp("Stall_Empty", x, z, yaw, 2.7f, true, 0, Color.Lerp(Color.white, col, 0.6f)); foreach (var (g, dx, dz, h) in new[] { (goods, 1.9f, 0.4f, 0.6f), ("Crate_Wooden", 1.9f, -0.6f, 0.7f), ("Bag", -1.8f, 0.5f, 0.6f), ("Barrel", -1.9f, -0.5f, 0.95f) }) { var p = new Vector3(x, 0, z) + q * new Vector3(dx, 0, dz); Prp(g, p.x, p.z, yaw + R(-20, 20), h); } }
            Prp("Stall_Cart_Empty", -5f, -20f, 70, 1.9f); Prp("Workbench", -20.4f, -13.6f, 60, 1.05f); Prp("WeaponStand", -18.4f, -13f, 60, 1.5f); Prp("Barrel", -21.8f, -25.2f, 0, 1f); foreach (var (id, x, z, h) in new[] { ("Dummy", -13f, -14.5f, 1.8f), ("Dummy", -15.4f, -12.6f, 1.8f), ("Cauldron", 16.5f, -21.5f, 0.9f), ("FarmCrate_Empty", 14.5f, -23f, 0.5f), ("Bucket_Wooden_1", -11.6f, 19.6f, 0.5f), ("Barrel", -22f, 0.6f, 1f), ("Barrel", -22.7f, 1.2f, 1f), ("Crate_Wooden", 4.4f, -28.4f, 0.8f), ("Barrel_Apples", 6.2f, -27.6f, 1f), ("Bag", 17f, -24.6f, 0.6f) }) Prp(id, x, z, R(0, 360), h);
            var anvil = Prp("Anvil_Log", -17.2f, -10.6f, 30, 1.05f); if (anvil != null) { anvil.name = "Anvil"; anvil.AddComponent<Station>().Kind = "anvil"; } Point(_lv, "Forge", new Vector3(-19f, 1.2f, -12f), new Color(1f, 0.5f, 0.18f), 5f, 6f, false, 0f); var fire = Prop(_lv, "stone_fire_pit", new Vector3(16.5f, 0, -19.6f), 0, 0.5f, true); Point(_lv, "Camp fire", new Vector3(16.5f, 0.6f, -19.6f), new Color(1f, 0.55f, 0.2f), 6f, 8f, false, 1.1f); Take(16.5f, -19.6f, 1.4f);
            var st = Prop(_lv, "treasure_chest", new Vector3(-9.2f, 0, -5.6f), 60, 0.95f, true); st.name = "Stash"; st.AddComponent<Station>().Kind = "stash"; Take(-9.2f, -5.6f, 1f);
            foreach (var (x, z, yaw, rich) in new[] { (-15.2f, 34.5f, 150f, true), (24.5f, 32.8f, 225f, false), (-31.5f, -3f, 60f, false), (25f, -27f, 300f, false), (-25.4f, 28.8f, 160f, true) }) { if (!NearLand(x, z)) { Debug.LogWarning($"[village] chest off the ground {x} {z}"); continue; } Chest(new Vector3(x, 0, z), yaw, rich); var c = _lv.transform.GetChild(_lv.transform.childCount - 1).GetComponent<LootChest>(); c.Key = $"peak_{x:0}_{z:0}"; Take(x, z, 1.2f); }
            // fences along the open edge, broken here and there
            var fe = new Mesher(); for (float d = -72; d < 56; d += 2.4f) { float r = Edge(d) - 1.5f, r2 = Edge(d + 2.4f) - 1.5f; var a = new Vector3(Mathf.Cos(d * Mathf.Deg2Rad) * r, 0, Mathf.Sin(d * Mathf.Deg2Rad) * r); var b = new Vector3(Mathf.Cos((d + 2.4f) * Mathf.Deg2Rad) * r2, 0, Mathf.Sin((d + 2.4f) * Mathf.Deg2Rad) * r2); fe.Block(a + Vector3.up * 0.5f, new Vector3(0.17f, 1.15f, 0.17f), 0.03f, Quaternion.Euler(R(-4, 4), R(0, 90), R(-4, 4))); if (R(0, 1) < 0.12f) continue; foreach (var y in new[] { 0.45f, 0.85f }) fe.Block((a + b) / 2 + Vector3.up * (y + R(-0.04f, 0.04f)), new Vector3(0.08f, 0.13f, (b - a).magnitude), 0.02f, Quaternion.LookRotation(b - a) * Quaternion.Euler(R(-2, 2), 0, 0)); } fe.Save(_lv, "Edge fence", _wood);
            // the lookout: a wooden deck over the edge
            var dk = new Mesher(); var o = new Vector3(33.4f, 0.05f, 33.4f) * 0.93f; var q45 = Quaternion.Euler(0, 45, 0); for (int i = 0; i < 12; i++) dk.Block(o + q45 * new Vector3(R(-0.05f, 0.05f), 0.02f, i * 0.5f - 3.5f), new Vector3(6.2f, 0.1f, 0.46f), 0.03f, q45); foreach (var x in new[] { -2.6f, 0, 2.6f }) dk.Block(o + q45 * new Vector3(x, -2.2f, 1.4f), new Vector3(0.25f, 5f, 0.25f), 0.04f, q45 * Quaternion.Euler(18, 0, 0)); dk.Save(_lv, "Lookout", _wood); Prp("Bench", o.x - 2.4f, o.z + 1.2f, 45, 0.75f); foreach (var s in new[] { -1, 1 }) Prp(s < 0 ? "Banner_1" : "Banner_2", (o + q45 * new Vector3(3.4f * s, 0, -2.5f)).x, (o + q45 * new Vector3(3.4f * s, 0, -2.5f)).z, 45, 3.4f);
        }
        /// <summary>Own objects (Resources/Props, made in Blender) near a place: the first free spot in growing circles.</summary>
        static bool Thing(string id, float x, float z, float reach, float? yaw = null, float size = 1f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Resources/Props/{id}.prefab"); if (pf == null) { Debug.LogWarning("[village] no " + id); return false; } var b = pf.GetComponentInChildren<Renderer>().bounds.size * size; float rad = Mathf.Max(b.x, b.z) * 0.5f;
            for (int i = 0; i < 90; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = reach * Mathf.Sqrt(i / 90f), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (!Free(px, pz, rad + 0.25f)) continue; var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, _lv.transform); g.transform.SetPositionAndRotation(new Vector3(px, 0, pz), Quaternion.Euler(0, yaw ?? Mathf.Atan2(-px, -pz) * Mathf.Rad2Deg + R(-25, 25), 0)); g.transform.localScale = Vector3.one * size; Take(px, pz, rad); return true; }
            Debug.LogWarning($"[village] no room for {id}"); return false;
        }
        static void Things()
        {
            foreach (var (id, x, z, r) in new[] { ("village_wishing_well", 14f, 10f, 12f), ("village_flower_cart", -13f, 6f, 10f), ("village_bee_skep", -20f, 18f, 12f), ("village_hay_bales", 18f, -24f, 12f), ("village_hay_bales", -28f, -20f, 14f), ("village_pumpkins", 21f, -21f, 10f), ("village_pumpkins", -10f, 22f, 10f), ("village_pumpkins", -30f, 8f, 12f), ("village_scarecrow", 23f, -23f, 9f), ("village_scarecrow", -22f, 22f, 10f), ("village_telescope", 30f, 28f, 9f), ("village_bell_post", 11f, -11f, 10f), ("village_candle_shrine", -11f, 13f, 9f), ("village_candle_shrine", 12f, 26f, 12f), ("village_candle_shrine", -12f, 33f, 9f), ("village_rowboat", 2f, 22f, 16f), ("village_wood_pile", -21f, -12f, 9f), ("village_wood_pile", 16f, 20f, 12f), ("village_wood_pile", -26f, 14f, 12f), ("village_sign_post", 10f, 3f, 8f), ("village_sign_post", -8f, -14f, 8f), ("village_sign_post", 24f, 3f, 8f), ("village_laundry", -16f, -22f, 12f), ("village_laundry", 14f, 30f, 12f), ("village_lute_stand", 5f, 13f, 8f) }) Thing(id, x, z, r);
            foreach (var d in Doors) { string[] near = d.key switch { "frost" => new[] { "frost_ice_lantern", "frost_ice_spire", "frost_snow_idol", "frost_sled" }, "grove" => new[] { "elder_giant_mushroom", "elder_glow_flower", "elder_owl_totem", "elder_man_trap" }, "storm" => new[] { "rift_crystal_cluster", "rift_floating_shards", "rift_eye_statue", "rift_pylon" }, _ => new[] { "brass_spark_coil", "brass_gear_pile", "brass_furnace", "brass_great_anvil" } }; foreach (var id in near) Thing(id, d.x * 0.9f, d.z * 0.9f, 11f); }
            foreach (var id in new[] { "crypt_gravestone_round", "crypt_gravestone_cross", "crypt_gravestone_round", "crypt_gargoyle", "crypt_skull_totem", "crypt_urn", "crypt_gravestone_cross" }) Thing(id, -10f, 31f, 13f);
            foreach (var (id, x, z, h) in new[] { ("Cage_Small", -19f, -20f, 0.8f), ("Coin_Pile", 7f, -24f, 0.25f), ("Crate_Metal", -21f, -15f, 0.8f), ("Barrel_Holder", 8f, 16f, 1.1f), ("FarmCrate_Apple", 13f, -22f, 0.5f), ("FarmCrate_Carrot", 15f, -24f, 0.5f), ("Vase_2", -14f, 9f, 0.7f), ("Vase_4", 12f, 14f, 0.8f), ("Vase_Rubble_Medium", -16f, 28f, 0.5f), ("BookStand", -9f, 17f, 1.2f), ("Bucket_Metal", 3f, 18f, 0.45f), ("Pot_1", 17f, -18f, 0.5f), ("Rope_2", 28f, 27f, 0.3f), ("Stool", 6f, -13f, 0.5f), ("Table_Large", 9f, 19f, 0.85f), ("CandleStick_Stand", -13f, 31f, 1.4f), ("Chest_Wood", -24f, 3f, 0.6f), ("Whetstone", -18f, -15f, 0.8f), ("Stall_Cart_Empty", 18f, 15f, 1.9f), ("Shield_Wooden", -14f, -16f, 0.8f) }) for (int i = 0; i < 40; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = 1.6f * Mathf.Sqrt(i), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (!Free(px, pz, 0.9f)) continue; Prp(id, px, pz, R(0, 360), h); break; }
        }
        static bool NearLand(float x, float z) => Mathf.Sqrt(x * x + z * z) < Edge(Deg(x, z)) - 1.4f;

        // houses from the MegaKit: walls 2 m wide, storeys 3 m, roofs by footprint (measured for typeO's own village)
        const string MK = "Assets/ThirdParty/quaternius-medieval-village-megakit/";
        static GameObject Kit(string n, Transform h, Vector3 at, float yaw)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(MK + n + ".fbx"); if (pf == null) return null; var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, h); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * pf.transform.localRotation; g.transform.localScale = pf.transform.localScale * _kk; Dress(g, "quaternius-medieval-village-megakit", Color.white); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); return g;
        }
        static float _kk = 1f;
        // House(index): Editor/HouseBuilder.cs

        // ------------------------------------------------------------------ gates
        static void Gates(Material stone)
        {
            foreach (var d in Doors)
            {
                var (name, line, a, b, tint) = d.key switch
                {
                    "ember" => ("The Ember Throat", "Heat breathes through the stone. Something behind it is still melting.", new Color(1.6f, 0.35f, 0.05f), new Color(2.4f, 1.1f, 0.25f), new Color(0.42f, 0.32f, 0.3f)),
                    "frost" => ("The White Silence", "Your breath freezes on the rim. Nothing answers.", new Color(0.15f, 0.55f, 1.4f), new Color(1.1f, 1.8f, 2.3f), new Color(0.8f, 0.95f, 1.15f)),
                    "grove" => ("The Drowned Garden", "It smells of rain and flowers that have no names yet.", new Color(0.1f, 0.9f, 0.3f), new Color(1.3f, 1.9f, 0.5f), new Color(0.72f, 0.85f, 0.6f)),
                    _ => ("The Broken Sky", "Lightning, far away, with no thunder.", new Color(0.55f, 0.15f, 1.5f), new Color(1.7f, 0.9f, 2.3f), new Color(0.62f, 0.55f, 0.8f))
                };
                var at = new Vector3(d.x, 0, d.z); var look = Quaternion.LookRotation(new Vector3(-1f, 0, -0.75f).normalized); var root = new GameObject("Gate " + d.key); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(at, look); var mat = Scenery("Gate stone " + d.key, Photo("Rock030", "Color"), Photo("Rock030", "NormalGL"), tint);
                var m = new Mesher(); for (int i = 0; i < 2; i++) m.Prism(new Vector3(0, i * 0.16f, 0), 2.9f - i * 0.4f, 2.8f - i * 0.4f, 0.16f, 10); const int N = 15; for (int i = 0; i < N; i++) { float an = Mathf.Lerp(-38f, 218f, i / (N - 1f)); var p = new Vector3(Mathf.Cos(an * Mathf.Deg2Rad) * 1.95f, 2.15f + Mathf.Sin(an * Mathf.Deg2Rad) * 1.95f, 0); m.Block(p, new Vector3(0.62f, 0.78f, 0.72f) * R(0.92f, 1.14f), 0.08f, Quaternion.Euler(0, 0, an - 90 + R(-4, 4))); } foreach (var s in new[] { -1, 1 }) { m.Block(new Vector3(s * 1.75f, 0.65f, 0), new Vector3(0.95f, 1.1f, 1.05f), 0.1f); }
                if (d.key == "frost" || d.key == "storm") for (int i = 0; i < 9; i++) { float an = R(20, 160); var p = new Vector3(Mathf.Cos(an * Mathf.Deg2Rad) * 2.2f, 2.15f + Mathf.Sin(an * Mathf.Deg2Rad) * 2.2f, R(-0.2f, 0.2f)); m.Block(p, new Vector3(0.16f, R(0.7f, 1.5f), 0.16f), 0.07f, Quaternion.Euler(R(-15, 15), 45, an - 90)); } var r = m.Save(_lv, "Gate arch " + d.key, mat); r.transform.SetParent(root.transform, false); r.transform.localPosition = Vector3.zero; r.transform.localRotation = Quaternion.identity;
                Surface(root, d.key, a, b, 1.72f, 2.15f, 0.55f); var g = root.AddComponent<WorldGate>(); g.Key = d.key; g.Title = name; g.Line = line; g.Tint = new Color(Mathf.Min(1, b.r), Mathf.Min(1, b.g), Mathf.Min(1, b.b)); foreach (var s in new[] { -1.75f, 1.75f }) { var pp = at + look * new Vector3(s, 0, 0); Solid(_lv, "Gate foot", pp + Vector3.up, new Vector3(1.1f, 2f, 1.1f)); }
                if (d.key == "grove") for (int i = 0; i < 6; i++) { float an = R(0, 6.28f); Plant("Fern_1", d.x + Mathf.Cos(an) * 3.1f, d.z + Mathf.Sin(an) * 3.1f, 0.5f, Herb("Fern", "Leaves.png", new Color(0.6f, 0.95f, 0.45f)), null); }
            }
            // the way down: a door in the mountain with candles on its steps
            var o = new Vector3(-10.2f, 0, 38.2f); var q = Quaternion.Euler(0, 172, 0); var gate = new GameObject("Gate crypt"); gate.transform.SetParent(_lv.transform); gate.transform.SetPositionAndRotation(o, q); var w = new Mesher(); foreach (var s in new[] { -1, 1 }) { w.Block(new Vector3(s * 2.5f, 2.3f, 0), new Vector3(1.3f, 4.6f, 1.6f), 0.12f); w.Block(new Vector3(s * 2.5f, 0.3f, 0.1f), new Vector3(1.7f, 0.6f, 2f), 0.1f); w.Block(new Vector3(s * 4.4f, 1.7f, -0.4f), new Vector3(2.6f, 3.4f, 1.6f), 0.15f); } w.Block(new Vector3(0, 5f, 0), new Vector3(6.8f, 0.9f, 1.9f), 0.12f); w.Block(new Vector3(0, 5.75f, -0.1f), new Vector3(4.6f, 0.7f, 1.6f), 0.12f); w.Arch(Vector3.forward * 0.55f, Vector3.right, Vector3.forward, 3.6f, 4.1f, 0.35f, 0.5f); for (int i = 0; i < 3; i++) w.Block(new Vector3(0, 0.05f, 1.5f + i * 0.7f), new Vector3(5f - i * 0.3f, 0.12f, 0.66f), 0.03f);
            var wr2 = w.Save(_lv, "Crypt door", stone); wr2.transform.SetParent(gate.transform, false); wr2.transform.localPosition = Vector3.zero; wr2.transform.localRotation = Quaternion.identity; Surface(gate, "crypt", new Color(1.5f, 0.5f, 0.1f), new Color(1.2f, 0.75f, 0.35f), 1.85f, 2f, 0.3f); var cg = gate.AddComponent<WorldGate>(); cg.Key = "crypt"; cg.Title = "The Drowned Halls"; cg.Line = "Down to the dead"; cg.Scene = "Dungeon"; cg.Tint = new Color(1f, 0.7f, 0.35f); foreach (var s in new[] { -1, 1 }) { Solid(_lv, "Crypt wall", o + q * new Vector3(s * 3.7f, 2, 0), new Vector3(3.6f, 4, 2f)); var tp = o + q * new Vector3(s * 2.5f, 0, 1.6f); Prop(_lv, "wooden_candlestick", tp, 0, 1.4f, false); Point(_lv, "Candle", tp + Vector3.up * 1.6f, new Color(1f, 0.68f, 0.3f), 4f, 7f, false, 0.5f); } Take(-10.2f, 36.5f, 4f); Statue(-14.6f, 32f, 120); Statue(-5.4f, 33.4f, 215);
        }
        static void Statue(float x, float z, float yaw) { if (!NearLand(x, z)) return; Prop(_lv, "gothic_statue", new Vector3(x, 0, z), yaw, 2.6f, true); Take(x, z, 1.2f); }
        static void Surface(GameObject root, string key, Color a, Color b, float rad, float y, float speed)
        {
            var m = new Material(Shader.Find("NewGame/Gate")) { name = "Gate " + key }; m.SetColor("_A", a); m.SetColor("_B", b); m.SetFloat("_Speed", speed); m.SetFloat("_Arms", key == "storm" ? 5 : key == "grove" ? 2 : 3); m = Overwrite(m, $"{VArt}/Gate {key}.mat"); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Surface"; q.transform.SetParent(root.transform, false); q.transform.localPosition = new Vector3(0, y, key == "crypt" ? 0.3f : 0f); q.transform.localScale = new Vector3(rad * 2.1f, rad * 2.1f, 1); var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, y, 1.4f); l.type = LightType.Point; l.color = new Color(b.r, b.g, b.b) / Mathf.Max(b.r, b.g, b.b); l.intensity = 7f; l.range = 9f;
        }

        // ------------------------------------------------------------------ what grows
        static void Growth()
        {
            var bark = Bark("NormalTree", new Color(1.05f, 0.95f, 0.85f)); var barkT = Bark("TwistedTree", Color.white); var pine = Leaf("Pine needles", "Leaf_Pine_C.png", new Color(0.62f, 0.95f, 0.62f)); var green = Leaf("Green leaves", "Leaves_NormalTree_C.png", new Color(0.95f, 1.15f, 0.6f)); var gold = Leaf("Gold leaves", "Leaves_NormalTree.png", new Color(1.0f, 0.62f, 0.14f), 1f); var red = Leaf("Red leaves", "Leaves_NormalTree.png", new Color(0.85f, 0.27f, 0.12f), 1f); var cherry = Leaf("Blossom", "Leaves_TwistedTree_C.png", new Color(1.25f, 0.72f, 0.88f), 1f); var rock = _vm["Rock"];
            int B(string kind, int n, float hMin, float hMax, Material leaf, Material bk, float solid, System.Func<float, float, bool> where, float rad = 1.6f) { int made = 0; for (int i = 0; i < 4000 && made < n; i++) { float x = R(-60, 44), z = R(-60, 44); if (!where(x, z) || !Free(x, z, rad)) continue; Plant(kind + (kind.EndsWith("_") ? _rng.Next(1, kind.StartsWith("Rock") ? 4 : 6).ToString() : ""), x, z, R(hMin, hMax), leaf, bk, solid); if (solid <= 0) Take(x, z, rad); made++; } return made; }
            foreach (var (x, z, h) in new[] { (-10.5f, 9.5f, 8.5f), (11f, 19.5f, 8f), (20.5f, -8.5f, 7.5f), (-3.5f, -13.5f, 6.8f), (22f, 33f, 6f) }) if (Free(x, z, 0.4f)) Plant("TwistedTree_" + _rng.Next(1, 6), x, z, h, cherry, barkT, 0.55f);
            bool Rim(float x, float z) => Mathf.Sqrt(x * x + z * z) > Edge(Deg(x, z)) - 9f; bool High(float x, float z) => Shoulder(Deg(x, z)) > 0.4f; bool Low(float x, float z) => x + z < -6;   // behind the camera line: may be tall
            B("Pine_", 16, 6.5f, 10f, pine, bark, 0.45f, (x, z) => Rim(x, z) && (High(x, z) || Low(x, z)), 1.4f); B("CommonTree_", 7, 5f, 7f, green, bark, 0.4f, (x, z) => x + z < 24); B("CommonTree_", 5, 4.5f, 6.5f, gold, bark, 0.4f, (x, z) => x + z < 24); B("CommonTree_", 4, 4.5f, 6f, red, bark, 0.4f, (x, z) => x + z < 24);
            var bush = Leaf("Bush", "Leaves_NormalTree_C.png", new Color(0.8f, 1.05f, 0.55f)); var bushP = Leaf("Bush rose", "Leaves_TwistedTree_C.png", new Color(0.95f, 0.45f, 0.6f), 1f); B("Bush_Common", 26, 0.7f, 1.3f, bush, bark, 0, (x, z) => true, 0.8f); B("Bush_Common_Flowers", 22, 0.7f, 1.2f, bushP, bark, 0, (x, z) => true, 0.8f); B("Rock_Medium_", 26, 0.5f, 1.5f, rock, rock, 0.5f, (x, z) => Rim(x, z), 0.6f); B("Mushroom_Common", 14, 0.25f, 0.4f, bush, bark, 0, (x, z) => Rim(x, z), 0.2f); B("Fern_1", 26, 0.35f, 0.65f, Herb("Fern", "Leaves.png", new Color(0.6f, 0.95f, 0.45f)), null, 0, (x, z) => High(x, z) || Rim(x, z), 0.5f);
            // trees and rocks on the slopes outside, where nobody walks
            for (int i = 0, made = 0; i < 6000 && made < 150; i++) { float a = R(0, 360), d = R(2f, 62f), r = Edge(a) + d, x = Mathf.Cos(a * Mathf.Deg2Rad) * r, z = Mathf.Sin(a * Mathf.Deg2Rad) * r; float slope = (Land(x + 1, z) - Land(x - 1, z)); float slope2 = Land(x, z + 1) - Land(x, z - 1); float s = Mathf.Sqrt(slope * slope + slope2 * slope2) / 2; if (s > 1.35f || Land(x, z) > 46 || (V2(x, z) - V2(-33, 27)).magnitude < 8 || Line(Brook, x, z) < 7) continue; Plant("Pine_" + _rng.Next(1, 6), x, z, R(5f, 11f), pine, bark, 0, d < 25, 0.6f); made++; }
            for (int i = 0; i < 46; i++) { float a = R(0, 360), d = R(-0.2f, 5f), r = Edge(a) + d, x = Mathf.Cos(a * Mathf.Deg2Rad) * r, z = Mathf.Sin(a * Mathf.Deg2Rad) * r; if (Line(Brook, x, z) < 4 || Mathf.Abs(Mathf.DeltaAngle(a, 45)) < 6 || (V2(x, z) - V2(-10, 40)).magnitude < 7) continue; Plant("Rock_Medium_" + _rng.Next(1, 4), x, z, R(1.4f, 3.6f), rock, rock, 0, true, 0.9f); }
            Meadow("Grass_Common_Short", Herb("Grass", "Grass.png", new Color(0.82f, 1.1f, 0.5f), 0.5f), 12000, 0.3f, 0.55f, 0f); Meadow("Grass_Wispy_Short", Herb("Grass wispy", "Grass.png", new Color(0.9f, 1.08f, 0.5f), 0.5f), 1700, 0.4f, 0.7f, 0f); Meadow("Clover_1", Herb("Clover", "Leaves.png", new Color(0.65f, 1f, 0.45f), 0.3f), 420, 0.22f, 0.36f, 0f); Meadow("Flower_3_Group", null, 210, 0.4f, 0.6f, 1f); Meadow("Flower_4_Group", null, 210, 0.4f, 0.6f, 2f); Meadow("Plant_1", Herb("Plant", "Leaves.png", new Color(0.7f, 0.95f, 0.5f), 0.3f), 200, 0.3f, 0.5f, 0f);
        }

        static void Meadow(string id, Material mat, int count, float hMin, float hMax, float patch)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ThirdParty/quaternius-stylized-nature/FBX (Unity)/{id}.fbx"); var t = Object.Instantiate(pf); t.transform.position = Vector3.zero; var mf = t.GetComponentInChildren<MeshFilter>(); var b = Measure(t); var mesh = Object.Instantiate(mf.sharedMesh); var vs = mesh.vertices; var ns = mesh.normals; var mx = mf.transform.localToWorldMatrix; for (int i = 0; i < vs.Length; i++) { vs[i] = (mx.MultiplyPoint3x4(vs[i]) - new Vector3(b.center.x, b.min.y, b.center.z)) / b.size.y; ns[i] = mx.MultiplyVector(ns[i]).normalized; } mesh.vertices = vs; mesh.normals = ns; mesh.RecalculateBounds(); mesh = Overwrite(mesh, $"{VArt}/Meadow {id}.asset");
            var mats = t.GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(m => mat != null ? mat : m.name.StartsWith("Flowers") ? Herb("Blooms", "Flowers.png", Color.white, 0.1f) : Herb("Stems", "Leaves.png", new Color(0.65f, 1f, 0.45f), 0.1f)).ToArray(); Object.DestroyImmediate(t);
            var at = new List<Vector4>(); for (int i = 0; i < count * 14 && at.Count < count; i++) { float x = R(-60, 46), z = R(-60, 46); if (patch > 0 && Nz(x, z, 0.13f, patch * 31f) < 0.6f) continue; if (patch == 0 && Nz(x, z, 0.09f, 3f) < R(0.1f, 0.5f)) continue; float r = Mathf.Sqrt(x * x + z * z), e = Edge(Deg(x, z)); if (r > e - 0.4f || r < 9.3f) continue; if (Line(Brook, x, z) < 2.9f || (V2(x, z) - Brook[0]).magnitude < 6.6f) continue; var g = Ground(x, z); if (g.r > R(0.15f, 0.55f) || g.g > 0.1f) continue; if (InHome(x, z, 1.5f)) continue; at.Add(new Vector4(x, R(hMin, hMax), z, R(0, 360))); }
            var go = new GameObject("Meadow " + id); go.transform.SetParent(_lv.transform); var c = go.AddComponent<Meadow>(); c.Mesh = mesh; c.Materials = mats; c.At = at.ToArray();
        }

        // ------------------------------------------------------------------ far below
        static void Below()
        {
            var water = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Far water" }; water.SetColor("_BaseColor", new Color(0.1f, 0.3f, 0.42f)); water.SetFloat("_Smoothness", 0.93f); water.SetFloat("_Metallic", 0.35f); water = Overwrite(water, $"{VArt}/Far water.mat"); var m = new Mesher(); m.Quad(new Vector3(-560, WaterY, -560), new Vector3(-560, WaterY, 560), new Vector3(560, WaterY, 560), new Vector3(560, WaterY, -560), Vector3.up); m.Save(_lv, "Far water", water, false);
            var shades = new[] { new Color(0.13f, 0.27f, 0.11f), new Color(0.2f, 0.36f, 0.12f), new Color(0.1f, 0.22f, 0.13f), new Color(0.5f, 0.36f, 0.12f) }; var ms = shades.Select(_ => new Mesher()).ToArray(); int made = 0; for (int i = 0; i < 30000 && made < 3400; i++) { float a = R(-50, 140), r = R(95, 330), x = Mathf.Cos(a * Mathf.Deg2Rad) * r, z = Mathf.Sin(a * Mathf.Deg2Rad) * r; if (River(x, z) < 15 || Ground(x, z).b < 0.35f) continue; float y = Land(x, z); if (y < WaterY + 0.6f || y > 20) continue; float h = R(4.5f, 9.5f); var q = ms[R(0, 1) < 0.06f ? 3 : _rng.Next(0, 3)]; q.Prism(new Vector3(x, y + h * 0.05f, z), h * 0.3f, h * 0.12f, h * 0.5f, 5); q.Prism(new Vector3(x, y + h * 0.42f, z), h * 0.21f, 0.02f, h * 0.6f, 5); made++; } for (int i = 0; i < 4; i++) ms[i].Save(_lv, "Far forest " + i, Lit("FarForest" + i, shades[i], 0.05f), false);
            var walls = new Mesher(); var roofs = new Mesher(); var lights = new Mesher(); for (int i = 0, k = 0; i < 900 && k < 34; i++) { float x = 95 + R(-34, 34), z = 88 + R(-28, 28); if (River(x, z) < 12) continue; float y = Land(x, z); if (y < WaterY + 1f) continue; var q = Quaternion.Euler(0, R(0, 360), 0); float w = R(4, 6), l = R(6, 9), h = R(3, 4.5f); walls.Block(new Vector3(x, y + h / 2 - 0.5f, z), new Vector3(w, h + 1, l), 0.1f, q); roofs.Block(new Vector3(x, y + h, z), new Vector3(w * 0.78f, w * 0.78f, l + 1f), 0.1f, q * Quaternion.Euler(0, 0, 45)); lights.Block(new Vector3(x, y + 1.8f, z), new Vector3(w + 0.15f, 1f, l * 0.35f), 0.05f, q); k++; }
            for (int i = 0; i < 5; i++) { walls.Prism(new Vector3(128 + i % 2 * 9, Land(128, 128) - 2, 122 + i * 5), 3f, 2.6f, 16 + i % 3 * 7, 8); roofs.Prism(new Vector3(128 + i % 2 * 9, Land(128, 128) - 2 + 16 + i % 3 * 7, 122 + i * 5), 3.6f, 0.1f, 6f, 8); } walls.Save(_lv, "Far town", Lit("FarWalls", new Color(0.78f, 0.7f, 0.58f), 0.1f), false); roofs.Save(_lv, "Far roofs", Lit("FarRoofs", new Color(0.62f, 0.25f, 0.16f), 0.1f), false); lights.Save(_lv, "Far windows", Glow("FarWindows", null, new Color(2f, 1.2f, 0.5f), false), false);
            int n = 0; foreach (var (y, cover, alpha, scale) in new[] { (-34f, 0.5f, 0.75f, 0.012f), (-46f, 0.52f, 0.7f, 0.009f), (-25f, 0.62f, 0.5f, 0.016f) }) { var c = new Material(Shader.Find("NewGame/Clouds")) { name = "Clouds " + n }; c.SetFloat("_Cover", cover); c.SetFloat("_Scale", scale); c.SetColor("_Color", new Color(1f, 0.96f, 0.92f, alpha)); c = Overwrite(c, $"{VArt}/Clouds {n}.mat"); var q = new Mesher(); q.Quad(new Vector3(-480, y, -480), new Vector3(-480, y, 480), new Vector3(480, y, 480), new Vector3(480, y, -480), Vector3.up); q.Save(_lv, "Clouds " + n++, c, false); }
            foreach (var (k, p) in new[] { (Air.What.Petals, new Vector3(-2, 6, 2)), (Air.What.Motes, new Vector3(0, 2.5f, 0)), (Air.What.Birds, new Vector3(62, -8, 58)), (Air.What.Birds, new Vector3(-20, 26, 30)), (Air.What.Butterflies, new Vector3(0, 0.9f, 0)) }) { var g = new GameObject(k.ToString()); g.transform.SetParent(_lv.transform); g.transform.position = p; g.AddComponent<Air>().Kind = k; }
        }

        // ------------------------------------------------------------------ people
        static Npc Who(string id, string name, string look, float x, float z, float yaw, string idle, string merchant = "", string service = "", string role = "folk")
        { var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); var n = g.AddComponent<Npc>(); n.Id = id; n.DisplayName = name; n.Role = role; n.Idle = idle; n.Merchant = merchant; n.Service = service; n.Look = look; return n; }
        static void People()
        {
            // look = body | cloth colour | size | second cloth
            Who("maren", "Elder Maren", "villager_f|8C6BB8|1.0|2", -3.6f, -5.2f, 210, "This candle was lit before the first house. While it burns, the dead stay down.", role: "elder"); Who("ysolde", "Ysolde of the Four Doors", "archer|5E7FD0|1.02|2", 25.6f, 6.4f, 250, "Four doors, four worlds. They hum at night. One day they will open."); Who("tove", "Tove the Hunter", "archer|5E8A4A|1.0|0", 10.5f, 17f, 215, "Wind from the valley. Rain by evening."); Who("pim", "Little Pim", "villager_m|E0A040|0.66|2", 3.8f, 6.4f, 200, "Race you to the bridge! ...You are slow."); Who("anwen", "Anwen Greenhand", "villager_f|6FAE5A|0.98|0", 16.8f, -16.6f, 200, "Everything heals if it gets light and water. People too.", role: "healer"); Who("hald", "Hald the Innkeeper", "villager_m|B0603A|1.05|0", -17f, 6f, 140, "Beds upstairs, soup downstairs, songs whenever someone forgets the words."); Who("rurik", "Old Rurik", "Warden|7A7F8C|1.04|2", -7.2f, 31.6f, 180, "I guarded this door for forty years. It never once said thank you.", role: "guard"); Who("sela", "Sela the Finder", "villager_f|D07070|0.96|2", -11.6f, 17.8f, 60, "People hide things. I find them. It is a clean trade.");
            Who("dagna", "Dagna Ironwake", "villager_f|9A5A3A|1.04|0", -15.8f, -9.2f, 60, "Hot iron, cold water, no excuses.", "Dagna Ironwake", "smith", "smith"); Who("nim", "Nim the Alchemist", "villager_m|58B0A0|0.95|2", 12.2f, -5.6f, 295, "Drink the red one. Do not sniff the green one.", "Nim the Alchemist"); Who("tamsin", "Tamsin the Tailor", "villager_f|5A7AD0|0.99|2", 8.1f, -11.4f, 325, "Good cloth forgives a bad day.", "Tamsin the Tailor"); Who("sahra", "Sahra the Nomad", "archer|D8A850|1.0|2", 13.2f, 6.6f, 235, "I carried this up the whole mountain. Buy something heavy.", "Sahra the Nomad"); Who("rook", "Rook the Fence", "Warden|3F4450|0.97|2", -12.4f, -4.6f, 80, "You did not get it here. You never saw me. Good price, no?", "Rook the Fence"); Who("quill", "Astronomer Quill", "villager_m|4A4F9A|1.0|2", 28.4f, 27.6f, 225, "From here you can count the lights in the valley. Some nights there is one more.", "Astronomer Quill");
            Who("asta", "Asta the Bell Keeper", "villager_f|B8A050|1.0|2", -4.6f, 6.4f, 160, "Three strokes means supper. Four means run."); Who("lorcan", "Lorcan the Fisher", "villager_m|4A8A9A|1.03|0", -16.2f, 12.4f, 320, "The fish glow at night. I throw those back. Mostly.");
            Who("vigdis", "Vigdis the Gate Guard", "Warden|7A88B0|1.05|2", -6.2f, 16.6f, 20, "Out is free. In costs you a story.", role: "guard"); Who("perrin", "Perrin the Lute Player", "villager_m|C05070|0.99|2", 5.6f, -6.8f, 330, "I know nine songs. Eight are about the candle. The ninth is about soup.");
            Who("greta", "Greta the Gardener", "villager_f|70A050|1.0|0", -4.4f, -22.6f, 40, "Pumpkins do not care about the dark. Be more like a pumpkin."); Who("aldous", "Aldous the Map Maker", "villager_m|706090|1.0|2", 24.2f, 21.4f, 210, "The halls below move. I have drawn them five times and been right once.");
            // wanderers
            var looks = new[] { "villager_m|A0522D|1.0|0", "villager_f|C08040|0.97|2", "villager_m|507050|1.04|2", "villager_f|B06080|1.0|0", "villager_m|6A6AA0|0.96|0", "villager_f|50908A|1.02|2", "archer|A07850|0.98|0", "Warden|806050|1.0|2", "villager_m|C0A060|0.7|0", "villager_f|D080A0|0.68|2", "villager_m|8A4040|1.02|2", "villager_f|E0C070|0.95|0", "archer|7090A0|1.0|2", "villager_m|405060|1.05|0" }; var names = new[] { "Bram", "Liss", "Odo", "Marit", "Jory", "Wenna", "Skye", "Garrick", "Tam", "Nell", "Hob", "Isa", "Fenn", "Ulf" };
            for (int i = 0; i < looks.Length; i++) { Vector2 p; int t = 0; do { var road = Roads[_rng.Next(Roads.Length)]; int k = _rng.Next(road.Length - 1); p = Vector2.Lerp(road[k], road[k + 1], R(0.3f, 0.9f)); } while (t++ < 60 && (p.magnitude < 6f || p.magnitude > 34 || Mathf.Abs(p.x + 9) < 3 && p.y > 19 && p.y < 29)); var g = new GameObject(names[i]); g.transform.SetParent(_lv.transform); g.transform.position = new Vector3(p.x, 0, p.y); var v = g.AddComponent<Villager>(); v.Look = looks[i]; v.Child = looks[i].Contains("|0.7|") || looks[i].Contains("|0.68|"); }
            foreach (var (kind, x, z, n) in new[] { ("sheep", 19f, 14.5f, 4), ("hen", 7f, -22f, 5), ("hen", -16f, -1f, 3) }) for (int i = 0; i < n; i++) Beast(kind, x + R(-2.5f, 2.5f), z + R(-2.5f, 2.5f));
        }

        static void Beast(string kind, float x, float z)
        {
            var wool = Scenery("Wool", null, null, new Color(0.93f, 0.9f, 0.84f), smooth: 0.02f, window: false); var dark = Scenery("Snout", null, null, new Color(0.16f, 0.13f, 0.12f), window: false); var red = Scenery("Comb", null, null, new Color(0.85f, 0.16f, 0.1f), window: false); var beak = Scenery("Beak", null, null, new Color(0.95f, 0.62f, 0.15f), window: false); var brown = Scenery("Feathers", null, null, new Color(0.72f, 0.42f, 0.2f), window: false); bool sheep = kind == "sheep"; var root = new GameObject(kind); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, R(0, 360), 0)); var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            void Ball(Material m, float px, float py, float pz, float sx, float sy, float sz) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(body, false); g.transform.localPosition = new Vector3(px, py, pz); g.transform.localScale = new Vector3(sx, sy, sz); g.GetComponent<Renderer>().sharedMaterial = m; }
            if (sheep) { Ball(wool, 0, 0.62f, 0, 0.62f, 0.6f, 0.95f); foreach (var (a, b, c) in new[] { (0.2f, 0.72f, 0.25f), (-0.2f, 0.72f, 0.2f), (0.2f, 0.7f, -0.25f), (-0.2f, 0.7f, -0.25f), (0f, 0.85f, 0f), (0f, 0.75f, 0.42f), (0f, 0.7f, -0.45f) }) Ball(wool, a, b, c, 0.42f, 0.38f, 0.42f); Ball(dark, 0, 0.82f, 0.66f, 0.24f, 0.27f, 0.38f); Ball(wool, 0, 0.97f, 0.56f, 0.26f, 0.18f, 0.24f); foreach (var s in new[] { -1, 1 }) { Ball(dark, s * 0.17f, 0.87f, 0.56f, 0.18f, 0.07f, 0.1f); foreach (var f in new[] { -1, 1 }) Ball(dark, s * 0.18f, 0.2f, f * 0.28f, 0.1f, 0.44f, 0.1f); } }
            else { Ball(R(0, 1) < 0.5f ? wool : brown, 0, 0.27f, 0, 0.24f, 0.26f, 0.36f); Ball(brown, 0, 0.36f, -0.18f, 0.1f, 0.22f, 0.14f); Ball(wool, 0, 0.44f, 0.15f, 0.13f, 0.2f, 0.13f); Ball(red, 0, 0.55f, 0.16f, 0.03f, 0.08f, 0.1f); Ball(beak, 0, 0.46f, 0.24f, 0.05f, 0.04f, 0.09f); foreach (var s in new[] { -1, 1 }) Ball(beak, s * 0.05f, 0.08f, 0, 0.03f, 0.16f, 0.03f); } root.AddComponent<Grazer>().Hen = !sheep;
        }
    }
}
