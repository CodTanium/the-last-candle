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
    /// Builds the crypt room from code: Assets/Game/Generated/Dungeon.unity (rebuilt every time, never edit by hand).
    /// Menu: Tools > NewGame > Build Crypt. The camera looks to +X +Z, so the north and east walls are high and the
    /// south and west walls are low ruins: nothing stands between the camera and the hero.
    /// </summary>
    public static partial class CryptBuilder
    {
        const string Art = "Assets/Game/Generated/Crypt", SceneOne = "Assets/Game/Generated/Dungeon.unity", SceneTwo = "Assets/Game/Generated/Dungeon2.unity"; public static bool MapB; static string ScenePath => MapB ? SceneTwo : SceneOne;
        const float HX = 13f, HZ = 17f, WallH = 6.5f;
        static readonly Vector3 CircleAt = new Vector3(0f, 0f, 1f), DaisAt = new Vector3(0f, 0f, 13.6f);
        static System.Random _rng;
        static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        [MenuItem("Tools/NewGame/Build Crypt")]
        public static void Build() { MapB = true; try { Make(); } finally { MapB = false; } Make(); }
        static void Make()
        {
            _rng = new System.Random(MapB ? 11 : 7);
            Directory.CreateDirectory(Art); AssetDatabase.Refresh();
            PolyHavenMaterials.Fix(null);
            var floor = Stone("CryptFloor", "PavingStones119", new Color(0.55f, 0.56f, 0.6f), 4f, 0.75f);
            var wall = Stone("CryptWall", "Bricks089", new Color(0.5f, 0.5f, 0.54f), 3.5f, 0.45f);
            var pillar = Stone("CryptPillar", "Bricks066", new Color(0.62f, 0.6f, 0.58f), 3f, 0.4f);
            var trim = Stone("CryptTrim", "Rock030", new Color(0.8f, 0.78f, 0.76f), 2.5f, 0.5f);
            var cloth = Lit("CryptBanner", new Color(0.22f, 0.025f, 0.02f), 0.1f); cloth.SetFloat("_Cull", 0f);
            var glass = Glow("CryptGlass", GlassTexture(), new Color(1.9f, 1.15f, 0.5f, 1f), false);
            var shaft = Glow("CryptShaft", ShaftTexture(), new Color(0.8f, 0.58f, 0.32f, 0.14f), true);
            var ring = Glow("CryptCircle", CircleTexture(), new Color(1f, 0.25f, 0.06f, 1f), true);
            var grime = Glow("CryptGrime", BlobTexture(), new Color(0.01f, 0.01f, 0.015f, 0.75f), true, false);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var level = new GameObject("Level");
            Lighting(level);

            // ---------------------------------------------------------------- shell
            var fl = new Mesher();
            fl.Quad(new Vector3(-HX, 0, -HZ), new Vector3(-HX, 0, HZ), new Vector3(HX, 0, HZ), new Vector3(HX, 0, -HZ), Vector3.up);
            fl.Save(level, "Floor", floor); Solid(level, "Floor collider", new Vector3(0, -0.5f, 0), new Vector3(HX * 2, 1, HZ * 2));

            var w = new Mesher(); var p = new Mesher(); var t = new Mesher();
            w.Block(new Vector3(0, WallH / 2, HZ + 0.6f), new Vector3(HX * 2 + 2.4f, WallH, 1.2f), 0.02f);
            w.Block(new Vector3(HX + 0.6f, WallH / 2, 0), new Vector3(1.2f, WallH, HZ * 2), 0.02f);
            t.Block(new Vector3(0, 0.25f, HZ - 0.1f), new Vector3(HX * 2, 0.5f, 0.35f), 0.06f);           // plinths and cornices
            t.Block(new Vector3(HX - 0.1f, 0.25f, 0), new Vector3(0.35f, 0.5f, HZ * 2), 0.06f);
            t.Block(new Vector3(0, WallH, HZ + 0.35f), new Vector3(HX * 2 + 2.6f, 0.4f, 1.9f), 0.08f);
            t.Block(new Vector3(HX + 0.35f, WallH, 0), new Vector3(1.9f, 0.4f, HZ * 2 + 1f), 0.08f);
            for (float x = -HX + 0.7f; x < HX; x += 1.4f) Ruin(w, new Vector3(x, 0, -HZ - 0.45f), Mathf.Abs(x) < 2.2f);   // gap = the entrance
            for (float z = -HZ + 0.7f; z < HZ; z += 1.4f) Ruin(w, new Vector3(-HX - 0.45f, 0, z), false);
            Solid(level, "Wall N", new Vector3(0, 3, HZ + 0.4f), new Vector3(HX * 2 + 2, 6, 1.2f)); Solid(level, "Wall E", new Vector3(HX + 0.4f, 3, 0), new Vector3(1.2f, 6, HZ * 2));
            foreach (var s in new[] { -1, 1 }) Solid(level, "Wall S", new Vector3(s * 8.1f, 1.5f, -HZ - 0.4f), new Vector3(11.8f, 3, 1f)); Solid(level, "Wall W", new Vector3(-HX - 0.4f, 1.5f, 0), new Vector3(1f, 3, HZ * 2));

            // north wall: pilasters, pointed windows with moonlight; the middle bay belongs to the statue
            float[] nx = { -13f, -7.8f, -2.9f, 2.9f, 7.8f, 13f };
            foreach (var x in nx) Pilaster(p, t, new Vector3(x, 0, HZ - 0.35f), true);
            foreach (var x in new[] { -10.4f, -5.35f, 5.35f, 10.4f })
            {
                var at = new Vector3(x, 1.7f, HZ - 0.05f);
                t.Arch(at, Vector3.right, Vector3.back, 1.7f, 3.7f, 0.28f, 0.32f);
                var g = new Mesher(); g.ArchFill(at + Vector3.back * 0.02f, Vector3.right, Vector3.back, 1.7f, 3.7f); g.Save(level, "Window", glass, false);
                t.Block(at + new Vector3(0, 1.75f, -0.08f), new Vector3(0.09f, 3.6f, 0.12f), 0.02f); t.Block(at + new Vector3(0, 1.6f, -0.08f), new Vector3(1.7f, 0.09f, 0.12f), 0.02f);
                Shaft(level, shaft, at + Vector3.up * 1.9f, at + new Vector3(-1.2f, -1.7f, -6.5f), 1.7f);
            }
            t.Arch(new Vector3(0, 0, HZ - 0.05f), Vector3.right, Vector3.back, 4.4f, 6f, 0.4f, 0.5f);
            // east wall: blind arches with banners and shelves
            for (int i = 0; i < 7; i++) Pilaster(p, t, new Vector3(HX - 0.35f, 0, -HZ + i * (HZ * 2 / 6f)), false);
            for (int i = 0; i < 6; i++)
            {
                float z = -HZ + (i + 0.5f) * (HZ * 2 / 6f);
                t.Arch(new Vector3(HX - 0.05f, 0, z), Vector3.back, Vector3.left, 3.4f, 5.2f, 0.3f, 0.35f);
                if (i % 2 == 1) Banner(level, cloth, new Vector3(HX - 0.25f, 4.4f, z));
                else if (i != 4) Bookcase(new Vector3(HX - 0.75f, 0, z), -90f, level);
            }

            // free pillars: tall ones on the far side, broken ones near the camera
            foreach (var (x, z, h) in new[] { (7.2f, 9f, 6f), (7.2f, 1f, 6f), (7.2f, -7f, 6f), (-7.2f, 9f, 6f), (-7.2f, 1f, 1.7f), (-7.2f, -7f, 0.9f) }) Pillar(level, p, t, new Vector3(x, 0, z), h);

            // dais with altar, statue and braziers
            for (int s = 0; s < 3; s++) t.Block(new Vector3(0, 0.09f + s * 0.18f, 14.2f + s * 0.35f), new Vector3(8.4f - s * 0.9f, 0.18f, 5.4f - s * 0.7f), 0.04f);
            for (int s = 0; s < 3; s++) Solid(level, "Dais " + s, new Vector3(0, 0.09f + s * 0.18f, 14.2f + s * 0.35f), new Vector3(8.4f - s * 0.9f, 0.18f, 5.4f - s * 0.7f));
            t.Block(new Vector3(0, 1.0f, 14.3f), new Vector3(2.6f, 0.9f, 0.95f), 0.05f); t.Block(new Vector3(0, 1.5f, 14.3f), new Vector3(3f, 0.16f, 1.25f), 0.04f);
            Solid(level, "Altar", new Vector3(0, 1.05f, 14.3f), new Vector3(3f, 1.1f, 1.25f));
            Prop(level, "gothic_statue", new Vector3(0, 0.54f, 15.9f), 180f, 3.6f, true);
            Prop(level, "brass_candleholders", new Vector3(-0.8f, 1.58f, 14.3f), 20f, 0.5f, false); Prop(level, "brass_candleholders", new Vector3(0.85f, 1.58f, 14.35f), -35f, 0.45f, false);
            Point(level, "Altar candles", new Vector3(0, 2.5f, 13.7f), new Color(1f, 0.62f, 0.3f), 5f, 6f, false, 0f);
            foreach (var x in new[] { -5.2f, 5.2f }) { Prop(level, "stone_fire_pit", new Vector3(x, 0, 12.2f), 0f, 0.55f, true); Point(level, "Brazier", new Vector3(x, 1.25f, 12.2f), new Color(1f, 0.5f, 0.2f), 22f, 14f, true, 0.85f); }
            // torches on the pillars and the east wall
            foreach (var at in new[] { new Vector3(7.2f, 2.9f, 0.25f), new Vector3(7.2f, 2.9f, -7.75f), new Vector3(-7.2f, 2.9f, 8.25f), new Vector3(HX - 0.85f, 2.9f, -HZ + 2f * HZ / 6f * 1f), new Vector3(HX - 0.85f, 2.9f, -HZ + 2f * HZ / 6f * 4f) }) Torch(level, t, at);
            foreach (var x in new[] { -11.6f, 3f, -3f }) { Prop(level, "wooden_candlestick", new Vector3(x, 0, -14.6f), R(0, 360), 1.3f, false); Point(level, "Candle", new Vector3(x, 1.6f, -14.6f), new Color(1f, 0.6f, 0.28f), 2.6f, 5f, false, 0f); }
            Prop(level, "Chandelier_02", new Vector3(10f, 3.7f, 12.4f), 0f, 1.5f, false); Point(level, "Chandelier", new Vector3(10f, 4.2f, 12.4f), new Color(1f, 0.65f, 0.35f), 6f, 8f, false, 0f);
            Prop(level, "treasure_chest", new Vector3(-9.8f, 0, 14.6f), 150f, 0.95f, true);

            // rubble, grime, breakables
            for (int i = 0; i < 46; i++)
            {
                bool south = i % 2 == 0; var at = south ? new Vector3(R(-HX, HX), 0, R(-HZ, -HZ + 1.6f)) : new Vector3(R(-HX, -HX + 1.8f), 0, R(-HZ, HZ));
                if (south && Mathf.Abs(at.x) < 2.6f) continue;
                float s = R(0.12f, 0.5f); w.Block(at + Vector3.up * s * 0.3f, new Vector3(s * R(0.8f, 1.6f), s * 0.8f, s), s * 0.12f, Quaternion.Euler(R(-18, 18), R(0, 360), R(-18, 18)));
            }
            foreach (var (x, z, y) in new[] { (-10.6f, -4f, 40f), (-11.2f, 6.5f, 190f), (10.6f, -15f, 100f) }) Prop(level, "rock_moss_set_01", new Vector3(x, -0.05f, z), y, 0.7f, false);
            var gr = new Mesher();
            void Grime(float x, float z, float s) => gr.Flat(new Vector3(x, 0.012f + R(0, 0.006f), z), s, R(0, 360));
            for (float x = -HX; x <= HX; x += 1.8f) { Grime(x, HZ - 0.3f, R(2.5f, 4.5f)); Grime(x, -HZ + 0.2f, R(2, 4)); }
            for (float z = -HZ; z <= HZ; z += 1.8f) { Grime(HX - 0.3f, z, R(2.5f, 4.5f)); Grime(-HX + 0.2f, z, R(2, 4)); }
            for (int i = 0; i < 16; i++) Grime(R(-10, 10), R(-14, 10), R(1.5f, 4f));
            gr.Save(level, "Grime", grime, false);
            foreach (var (x, z) in new[] { (-10.5f, -12f), (-9.4f, -12.9f), (9.6f, -12.4f), (10.7f, -11.4f), (10.4f, 5.6f) }) Breakable(level, "wine_barrel_01", new Vector3(x, 0, z), 1.05f, true);
            foreach (var (x, z) in new[] { (-11f, -10.6f), (9.4f, -13.8f), (-10.8f, 11.4f), (-9.7f, 10.7f), (10.9f, 7f) }) Breakable(level, "wooden_crate_01", new Vector3(x, 0, z), 0.8f, false);

            w.Save(level, "Walls", wall); p.Save(level, "Pillars", pillar); t.Save(level, "Trim", trim);

            // ritual circle
            var c = new Mesher(); c.Flat(CircleAt + Vector3.up * 0.03f, 8.5f, 0f); var glow = c.Save(level, "Ritual circle", ring, false);
            var cl = Point(level, "Ritual light", CircleAt + Vector3.up * 0.8f, new Color(1f, 0.28f, 0.1f), 4f, 7f, false, 0f);

            Depths(level, trim, grime);
            // ---------------------------------------------------------------- game objects
            new GameObject("PlayerStart").AddComponent<PlayerStart>().transform.position = new Vector3(-38f, 0, -83f);
            var room = new GameObject("CryptRoom").AddComponent<CryptRoom>();
            room.Circle = new GameObject("Circle").transform; room.Circle.SetParent(room.transform); room.Circle.position = CircleAt;
            room.RewardSpot = new GameObject("Reward").transform; room.RewardSpot.SetParent(room.transform); room.RewardSpot.position = new Vector3(0, 0, 9.3f);
            room.CircleGlow = glow;
            new GameObject("Atmosphere").AddComponent<CryptAtmosphere>();
            new GameObject("GameDirector").AddComponent<GameDirector>();
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
            cam.gameObject.AddComponent<AudioListener>(); cam.fieldOfView = 32f; cam.transform.rotation = Quaternion.Euler(50f, 45f, 0f); cam.transform.position = new Vector3(0, 1, -10) - cam.transform.forward * 18f;

            Relics(MapB ? "DungeonB" : "DungeonA"); var surface = level.AddComponent<NavMeshSurface>(); surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh(); SolidFit.Fit(surface); Strew(level, 1.5f, null, 60f, HallLitter); Overwrite(surface.navMeshData, $"{Art}/NavMesh{(MapB ? "2" : "")}.asset", d => surface.navMeshData = d);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Scenes();
            PlayerSettings.companyName = "CodTanium"; PlayerSettings.productName = "The Last Candle";   // own save folder, never typeO's
            AssetDatabase.SaveAssets();
            Debug.Log($"[game] crypt built: {level.GetComponentsInChildren<Renderer>().Length} renderers, {level.GetComponentsInChildren<Light>().Length} lights");
        }

        // -------------------------------------------------------------------- light
        static void Lighting(GameObject level)
        {
            var moon = new GameObject("Moon").AddComponent<Light>(); moon.transform.SetParent(level.transform);
            moon.type = LightType.Directional; moon.color = new Color(0.62f, 0.78f, 1f); moon.intensity = 1.05f; moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.9f;
            moon.transform.rotation = Quaternion.Euler(40f, 68f, 0f);   // low sun over the broken west walls, as in the village above
            RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.17f, 0.2f, 0.28f);
            RenderSettings.ambientEquatorColor = new Color(0.13f, 0.14f, 0.19f); RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.10f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.012f, 0.016f, 0.024f);
            RenderSettings.fogStartDistance = 22f; RenderSettings.fogEndDistance = 62f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0f;
        }

        static Light Point(GameObject level, string name, Vector3 at, Color c, float intensity, float range, bool shadows, float fireHeight)
        {
            var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(level.transform); l.transform.position = at;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.85f;
            var f = l.gameObject.AddComponent<Flame>(); f.Intensity = intensity; f.Flicker = 0.18f; f.ShowFire = fireHeight > 0f; f.FireHeight = fireHeight;
            return l;
        }

        static void Torch(GameObject level, Mesher iron, Vector3 at)
        {
            iron.Block(at + new Vector3(0, -0.25f, 0), new Vector3(0.12f, 0.7f, 0.12f), 0.02f); iron.Block(at + new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.12f, 0.3f), 0.03f);
            Point(level, "Torch", at + Vector3.up * 0.45f, new Color(1f, 0.52f, 0.22f), 16f, 13f, true, 0.25f);
        }

        // -------------------------------------------------------------------- parts
        static void Ruin(Mesher m, Vector3 at, bool gap)
        {
            if (gap) return;
            float h = R(0.35f, 1.15f), y = 0f;
            while (y < h) { float b = R(0.3f, 0.45f); m.Block(at + new Vector3(R(-0.05f, 0.05f), y + b / 2, R(-0.05f, 0.05f)), new Vector3(R(1.2f, 1.42f), b, R(0.85f, 1.05f)), 0.05f, Quaternion.Euler(0, at.x < -HX ? 90 + R(-3, 3) : R(-3, 3), 0)); y += b; }
        }

        static void Pilaster(Mesher p, Mesher t, Vector3 at, bool north)
        {
            var s = north ? new Vector3(1f, 5.4f, 0.7f) : new Vector3(0.7f, 5.4f, 1f);
            p.Block(at + Vector3.up * 3.1f, s, 0.07f);
            t.Block(at + Vector3.up * 0.3f, new Vector3(s.x + 0.3f, 0.6f, s.z + 0.3f), 0.06f); t.Block(at + Vector3.up * 5.75f, new Vector3(s.x + 0.35f, 0.4f, s.z + 0.35f), 0.08f);
        }

        static void Pillar(GameObject level, Mesher p, Mesher t, Vector3 at, float h)
        {
            t.Block(at + Vector3.up * 0.2f, new Vector3(1.7f, 0.4f, 1.7f), 0.07f); t.Prism(at + Vector3.up * 0.4f, 0.74f, 0.6f, 0.22f, 8);
            if (h > 3f)
            {
                p.Prism(at + Vector3.up * 0.62f, 0.55f, 0.55f, h - 1.4f, 8); t.Prism(at + Vector3.up * (h - 0.78f), 0.55f, 0.85f, 0.4f, 8);
                t.Block(at + Vector3.up * (h - 0.2f), new Vector3(1.8f, 0.4f, 1.8f), 0.07f);
            }
            else
            {
                p.Prism(at + Vector3.up * 0.62f, 0.55f, 0.52f, h - 0.5f, 8);
                for (int i = 0; i < 6; i++) { float s = R(0.25f, 0.6f); p.Block(at + Quaternion.Euler(0, i * 60 + R(-20, 20), 0) * Vector3.forward * R(1.1f, 1.7f) + Vector3.up * s * 0.35f, new Vector3(s * 1.3f, s * 0.8f, s), 0.05f, Quaternion.Euler(R(-25, 25), R(0, 360), R(-25, 25))); }
            }
            Solid(level, "Pillar collider", at + Vector3.up * h / 2, new Vector3(1.5f, h, 1.5f));
        }

        static void Banner(GameObject level, Material mat, Vector3 top)
        {
            var m = new Mesher(); const int nx = 8, ny = 14; const float w = 1.5f, h = 3.1f;
            Vector3 P(int i, int j) { float u = i / (float)nx - 0.5f, v = j / (float)ny; float hem = 0.35f * Mathf.Abs(u) * 2f; return top + new Vector3(-0.09f * Mathf.Sin(u * 16f + v * 2f) * (0.3f + v) - 0.05f * v, -v * (h - hem * v), u * w * (1f - 0.08f * v)); }
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) m.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), Vector3.left);
            m.Save(level, "Banner", mat);
        }

        static void Shaft(GameObject level, Material mat, Vector3 from, Vector3 to, float width)
        {
            var m = new Mesher(); var d = (to - from).normalized; var side = Vector3.right;
            foreach (var s in new[] { side, Vector3.Cross(d, side).normalized })
            {
                Vector3 a = s * width * 0.5f, b = s * width * 0.85f;
                m.Raw(from - a, from + a, to + b, to - b, new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 0));
            }
            m.Save(level, "Moon shaft", mat, false);
        }

        static void Solid(GameObject level, string name, Vector3 at, Vector3 size)
        { var go = new GameObject(name); go.transform.SetParent(level.transform); go.transform.position = at; go.AddComponent<BoxCollider>().size = size; }

        static Bounds Measure(GameObject go) { var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

        /// <summary>Puts a Poly Haven model on the floor: scaled to a height in metres, centred on the point.</summary>
        static GameObject Prop(GameObject level, string id, Vector3 at, float yaw, float height, bool solid)
        {
            var file = Directory.GetFiles("Assets/ThirdParty/polyhaven-" + id, "*.fbx").First().Replace('\\', '/');
            var root = new GameObject(id); var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(file)); inst.transform.SetParent(root.transform, true);
            var b = Measure(root); float k = height / Mathf.Max(0.01f, b.size.y);
            inst.transform.localScale *= k; inst.transform.localPosition = inst.transform.localPosition * k - new Vector3(b.center.x, b.min.y, b.center.z) * k;
            if (solid) { var c = root.AddComponent<BoxCollider>(); c.size = b.size * k; c.center = Vector3.up * height / 2; }
            root.transform.SetParent(level.transform); root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            return root;
        }

        static void Breakable(GameObject level, string id, Vector3 at, float height, bool explodes)
        {
            var go = Prop(level, id, at, R(0, 360), height, true); go.name = explodes ? "Barrel (explodes)" : "Crate";
            Body(go, explodes ? 28f : height * 22f); go.AddComponent<Actor>(); var b = go.AddComponent<Breakable>(); b.Explodes = explodes; b.Health = explodes ? 8f : 15f;
            var box = go.GetComponent<BoxCollider>(); var o = go.AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.carving = true; o.shape = UnityEngine.AI.NavMeshObstacleShape.Box; o.size = box.size; o.center = box.center;
        }

        // -------------------------------------------------------------------- materials and textures
        /// <summary>Puts a new shape into a mesh that is already saved. Copying it the usual way leaves the old shape on the graphics card.</summary>
        static void Refill(Mesh a, Mesh b)
        {
            b.Clear(false); b.indexFormat = a.indexFormat; b.vertices = a.vertices; if (a.normals.Length > 0) b.normals = a.normals; if (a.tangents.Length > 0) b.tangents = a.tangents; if (a.colors.Length > 0) b.colors = a.colors; var uv = new List<Vector4>(); for (int i = 0; i < 4; i++) { a.GetUVs(i, uv); if (uv.Count == 0) continue; int d = a.GetVertexAttributeDimension((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + i)); if (d == 2) b.SetUVs(i, uv.ConvertAll(u => new Vector2(u.x, u.y))); else if (d == 3) b.SetUVs(i, uv.ConvertAll(u => new Vector3(u.x, u.y, u.z))); else b.SetUVs(i, uv); }
            if (a.bindposes.Length > 0) { b.boneWeights = a.boneWeights; b.bindposes = a.bindposes; } b.subMeshCount = a.subMeshCount; for (int i = 0; i < a.subMeshCount; i++) b.SetIndices(a.GetIndices(i), a.GetTopology(i), i, false); b.bounds = a.bounds; b.UploadMeshData(false);
        }
        static T Overwrite<T>(T obj, string path, System.Action<T> use = null) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old == null) AssetDatabase.CreateAsset(obj, path); else { if (obj is Mesh from && old is Mesh to && from.isReadable && from.blendShapeCount == 0) Refill(from, to); else EditorUtility.CopySerialized(obj, old); old.name = Path.GetFileNameWithoutExtension(path); obj = old; EditorUtility.SetDirty(old); }   // without the upload the picture keeps the old shape
            use?.Invoke(obj); return obj;
        }

        static Material Lit(string name, Color c, float smooth)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            return Overwrite(m, $"{Art}/{name}.mat");
        }

        /// <summary>ambientCG photo stone: colour, normal, occlusion and a smoothness mask made from the roughness picture (wet look).</summary>
        static Material Stone(string name, string pack, Color tint, float metres, float wet)
        {
            if (Shader.Find("NewGame/Carved") != null) return Carve(name, pack, tint, metres, wet);
            var files = Directory.GetFiles("Assets/ThirdParty/ambientcg-" + pack, "*.jpg", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).ToArray();
            string F(string kind) => files.First(f => f.EndsWith("_" + kind + ".jpg"));
            var ti = (TextureImporter)AssetImporter.GetAtPath(F("NormalGL")); if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.anisoLevel = 8; ti.SaveAndReimport(); }
            var ci = (TextureImporter)AssetImporter.GetAtPath(F("Color")); if (ci.anisoLevel != 8) { ci.anisoLevel = 8; ci.SaveAndReimport(); }
            var maskPath = $"{Art}/{name}_Mask.png";
            if (!File.Exists(maskPath))
            {
                var src = new Texture2D(2, 2); src.LoadImage(File.ReadAllBytes(F("Roughness"))); var px = src.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, (byte)(255 - px[i].r));
                var dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false); dst.SetPixels32(px); File.WriteAllBytes(maskPath, dst.EncodeToPNG()); Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
                AssetDatabase.ImportAsset(maskPath); var mi = (TextureImporter)AssetImporter.GetAtPath(maskPath); mi.sRGBTexture = false; mi.SaveAndReimport();
            }
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", tint); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(F("Color"))); m.SetTextureScale("_BaseMap", Vector2.one / metres);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(F("NormalGL"))); m.SetFloat("_BumpScale", 1.4f); m.EnableKeyword("_NORMALMAP");
            if (files.Any(f => f.EndsWith("_AmbientOcclusion.jpg"))) { m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(F("AmbientOcclusion"))); m.EnableKeyword("_OCCLUSIONMAP"); }
            m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath)); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", wet);
            return Overwrite(m, $"{Art}/{name}.mat");
        }

        static Material Glow(string name, Texture2D tex, Color c, bool transparent, bool additive = true)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name }; m.SetColor("_BaseColor", c); if (tex != null) m.SetTexture("_BaseMap", tex); m.SetFloat("_Cull", 0f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", additive ? 2f : 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", 1f); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent - (additive ? 0 : 50);
            }
            return Overwrite(m, $"{Art}/{name}.mat");
        }

        static Texture2D Paint(string name, int size, System.Func<float, float, float> alpha)
        {
            var path = $"{Art}/{name}.png"; var t = new Texture2D(size, size, TextureFormat.RGBA32, false); var px = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + 0.5f) / size, (y + 0.5f) / size)));
            t.SetPixels(px); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 8; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Old leaded glass: small panes, each a little different, darker towards the bottom.</summary>
        static Texture2D GlassTexture()
        {
            const int n = 256; var path = $"{Art}/GlassTex.png"; var t = new Texture2D(n, n, TextureFormat.RGB24, false);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float a = (x + y) / 32f, b = (x - y + n) / 32f, fa = Mathf.Abs(a - Mathf.Round(a)), fb = Mathf.Abs(b - Mathf.Round(b));   // diamonds
                float pane = 0.35f + 0.4f * Mathf.Abs(Mathf.Sin(Mathf.Round(a - 0.5f) * 12.9f + Mathf.Round(b - 0.5f) * 78.2f)); float v = Mathf.Min(fa, fb) < 0.05f ? 0.03f : pane;
                t.SetPixel(x, y, new Color(v * 0.75f, v * 0.9f, v));
            }
            File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D ShaftTexture() => Paint("ShaftTex", 256, (u, v) => Mathf.Pow(Mathf.Sin(u * Mathf.PI), 1.6f) * Mathf.SmoothStep(0f, 1f, v) * (0.75f + 0.25f * Mathf.PerlinNoise(u * 9f, 0.3f)));
        static Texture2D BlobTexture() => Paint("BlobTex", 256, (u, v) => { float r = Vector2.Distance(new Vector2(u, v), Vector2.one * 0.5f) * 2f; return Mathf.SmoothStep(0.75f, 0f, r + 0.45f * (Mathf.PerlinNoise(u * 6f, v * 6f) - 0.5f)); });

        /// <summary>Three rings, a seven-pointed star and rune ticks, worn away by noise.</summary>
        static Texture2D CircleTexture() => Paint("CircleTex", 1024, (u, v) =>
        {
            var q = new Vector2(u - 0.5f, v - 0.5f) * 2f; float r = q.magnitude, a = Mathf.Atan2(q.y, q.x);
            float Line(float d, float w) => Mathf.SmoothStep(1f, 0f, Mathf.Abs(d) / w);
            float s = Mathf.Max(Line(r - 0.95f, 0.012f), Mathf.Max(Line(r - 0.78f, 0.009f), Line(r - 0.3f, 0.009f)));
            for (int i = 0; i < 7; i++)
            {
                float a0 = i * Mathf.PI * 2f / 7f, a1 = (i + 3) * Mathf.PI * 2f / 7f; Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.78f, p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.78f, d = p1 - p0;
                float k = Mathf.Clamp01(Vector2.Dot(q - p0, d) / d.sqrMagnitude); s = Mathf.Max(s, Line((q - p0 - d * k).magnitude, 0.009f));
            }
            float cell = (a / (Mathf.PI * 2f) + 1f) * 42f, id = Mathf.Floor(cell), f = cell - id - 0.5f, rr = (r - 0.865f) / 0.055f;   // runes between the outer rings
            if (Mathf.Abs(rr) < 1f && Mathf.Abs(f) < 0.32f) s = Mathf.Max(s, Mathf.Max(Line(f - 0.2f * Mathf.Sin(id * 7.3f), 0.07f), Mathf.Max(Line(rr - 0.6f * Mathf.Sin(id * 3.1f), 0.2f), Line(f + rr * 0.3f * Mathf.Sin(id * 5.7f), 0.07f))));
            float halo = 0.10f * Mathf.SmoothStep(1f, 0.2f, r);
            return r > 0.99f ? 0f : s * Mathf.Lerp(0.35f, 1f, Mathf.PerlinNoise(u * 14f, v * 14f)) + halo;
        });

        // -------------------------------------------------------------------- mesh building (world-space UVs: 1 unit = 1 metre)
        sealed class Mesher
        {
            readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); readonly List<Vector2> _uv = new List<Vector2>(); readonly List<int> _t = new List<int>(); readonly List<Color> _c = new List<Color>(); float _g = 0.5f;

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 hint)
            {
                var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) return; if (Vector3.Dot(n, hint) < 0) { (b, c) = (c, b); n = -n; } n.Normalize();
                foreach (var p in new[] { a, b, c }) { _t.Add(_v.Count); _v.Add(p); _n.Add(n); _uv.Add(UV(p, n)); _c.Add(new Color(0.5f, _g, 0f)); }
            }
            static Vector2 UV(Vector3 p, Vector3 n)
            {
                if (Mathf.Abs(n.y) > 0.7f) return new Vector2(p.x, p.z);
                var side = Vector3.Cross(Vector3.up, n).normalized; return new Vector2(Vector3.Dot(p, side), Vector3.Dot(p, Vector3.Cross(n, side)));
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint) { Tri(a, b, c, hint); Tri(a, c, d, hint); }
            public void Raw(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = _v.Count; var n = Vector3.Cross(b - a, c - a).normalized; _v.AddRange(new[] { a, b, c, d }); _uv.AddRange(new[] { ua, ub, uc, ud }); for (int k = 0; k < 4; k++) { _n.Add(n); _c.Add(new Color(0.5f, _g, 0f)); } _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            /// <summary>Square on the floor with its own 0..1 UVs (decals).</summary>
            public void Flat(Vector3 at, float size, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0); float h = size / 2; Raw(at + q * new Vector3(-h, 0, -h), at + q * new Vector3(-h, 0, h), at + q * new Vector3(h, 0, h), at + q * new Vector3(h, 0, -h), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            public void Block(Vector3 c, Vector3 size, float bevel, Quaternion? rot = null)
            {
                _g = Mathf.Max(size.x, size.z) > 1.7f ? 0.5f : Mathf.Lerp(0.2f, 0.8f, Mathf.Repeat(Mathf.Sin(c.x * 12.9898f + c.y * 37.7f + c.z * 78.233f) * 43758.5453f, 1f)); var q = rot ?? Quaternion.identity; var h = size / 2; float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
                Vector3 P(int axis, int sx, int sy, int sz) => c + q * new Vector3(sx * (h.x - (axis == 0 ? 0 : b)), sy * (h.y - (axis == 1 ? 0 : b)), sz * (h.z - (axis == 2 ? 0 : b)));
                foreach (var s in new[] { -1, 1 })
                {
                    Quad(P(0, s, -1, -1), P(0, s, 1, -1), P(0, s, 1, 1), P(0, s, -1, 1), q * Vector3.right * s);
                    Quad(P(1, -1, s, -1), P(1, 1, s, -1), P(1, 1, s, 1), P(1, -1, s, 1), q * Vector3.up * s);
                    Quad(P(2, -1, -1, s), P(2, 1, -1, s), P(2, 1, 1, s), P(2, -1, 1, s), q * Vector3.forward * s);
                    foreach (var r in new[] { -1, 1 })
                    {
                        Quad(P(0, s, r, -1), P(0, s, r, 1), P(1, s, r, 1), P(1, s, r, -1), q * new Vector3(s, r, 0));
                        Quad(P(0, s, -1, r), P(0, s, 1, r), P(2, s, 1, r), P(2, s, -1, r), q * new Vector3(s, 0, r));
                        Quad(P(1, -1, s, r), P(1, 1, s, r), P(2, 1, s, r), P(2, -1, s, r), q * new Vector3(0, s, r));
                        foreach (var u in new[] { -1, 1 }) Tri(P(0, s, r, u), P(1, s, r, u), P(2, s, r, u), q * new Vector3(s, r, u));
                    }
                }
                _g = 0.5f;
            }
            public void Prism(Vector3 foot, float r0, float r1, float h, int sides)
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 D(int k) => Quaternion.Euler(0, (k + 0.5f) * 360f / sides, 0) * Vector3.forward; Vector3 a = D(i), b = D(i + 1), up = Vector3.up * h;
                    Quad(foot + a * r0, foot + a * r1 + up, foot + b * r1 + up, foot + b * r0, a + b); Tri(foot + up, foot + a * r1 + up, foot + b * r1 + up, Vector3.up);
                }
            }
            static List<Vector2> Outline(float w, float h)
            {
                // pointed arch: straight sides, then two arcs that meet in the tip
                var pts = new List<Vector2>(); float half = w / 2, spring = Mathf.Max(0.2f, h - w * 0.95f); pts.Add(new Vector2(-half, 0));
                for (int i = 0; i <= 10; i++) { float k = i / 10f; pts.Add(new Vector2(-half * Mathf.Cos(k * Mathf.PI / 2), spring + (h - spring) * (0.55f * Mathf.Sin(k * Mathf.PI / 2) + 0.45f * k))); }
                for (int i = pts.Count - 2; i >= 0; i--) pts.Add(new Vector2(-pts[i].x, pts[i].y)); return pts;
            }
            public void Arch(Vector3 foot, Vector3 right, Vector3 front, float w, float h, float thick, float depth)
            {
                var inner = Outline(w, h); var outer = Outline(w + thick * 2, h + thick * 1.4f); Vector3 P(Vector2 q, float d) => foot + right * q.x + Vector3.up * q.y + front * d;
                for (int i = 0; i + 1 < inner.Count; i++)
                {
                    Vector2 a = inner[i], b = inner[i + 1], c = outer[i + 1], d = outer[i], mid = (a + b) / 2; var inw = right * -mid.x + Vector3.up * (h * 0.4f - mid.y);
                    Quad(P(a, depth), P(b, depth), P(c, depth), P(d, depth), front); Quad(P(a, 0), P(b, 0), P(b, depth), P(a, depth), inw); Quad(P(d, 0), P(c, 0), P(c, depth), P(d, depth), -inw);
                }
            }
            public void ArchFill(Vector3 foot, Vector3 right, Vector3 front, float w, float h)
            { var o = Outline(w, h); Vector3 P(Vector2 q) => foot + right * q.x + Vector3.up * q.y; var c = P(new Vector2(0, h * 0.4f)); for (int i = 0; i < o.Count; i++) Tri(c, P(o[i]), P(o[(i + 1) % o.Count]), front); }

            public Renderer Save(GameObject level, string name, Material mat, bool shadows = true)
            {
                var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetTriangles(_t, 0); m.RecalculateBounds(); m.RecalculateTangents();
                // carved stone: dark and mossy at the foot of a wall
                if (mat.shader.name == "NewGame/Carved") { bool foot = !name.StartsWith("Wall t"); for (int i = 0; i < _v.Count; i++) if (_n[i].y < 0.5f) { float up = foot ? Mathf.Clamp01(_v[i].y / 0.9f) : 1f; _c[i] = new Color(Mathf.Lerp(0.2f, 0.5f, up), _c[i].g, Mathf.Lerp(0.75f, 0.2f, up)); } m.SetColors(_c); }
                var go = new GameObject(name); go.transform.SetParent(level.transform);
                var file = $"{Art}/Mesh{(MapB ? "2" : "")}_{name.Replace(' ', '_')}_{level.transform.childCount:000}.asset"; m = Overwrite(m, file);
                go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; r.receiveShadows = shadows; return r;
            }
        }
    }
}
