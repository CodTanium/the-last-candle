using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO.EditorTools
{
    /// <summary>The Depths: the way to the crypt. Six rooms from floor plans; high walls N and E, low ruins S and W (camera side).</summary>
    public static partial class CryptBuilder
    {
        const float RoomH = 5f, BaseH = 0.9f, Thick = 1f;
        static GameObject _lv; static DungeonMap _map; static Mesher _trim; static Material _trimM, _grimeM, _iron, _wood; static Mesh _cyl; static Mesher _grimes;

        struct Door { public char Side; public float At, Width; public Door(char s, float at, float w = 4.4f) { Side = s; At = at; Width = w; } }
        static Rect RR(float x0, float x1, float z0, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        static void Depths(GameObject level, Material trim, Material grime)
        {
            _lv = level; _trimM = trim; _grimeM = grime; _trim = new Mesher(); _grimes = new Mesher(); _doorsAt.Clear(); _doorsAt.Add(new Vector3(0, 0, -HZ));
            _iron = Lit("DungeonIron", new Color(0.25f, 0.225f, 0.205f), 0.42f); _iron.SetFloat("_Metallic", 0.45f); _wood = Lit("DungeonWood", new Color(0.13f, 0.085f, 0.05f), 0.2f);
            var cm = new Mesher(); cm.Prism(Vector3.zero, 0.5f, 0.5f, 1f, 12); var cy = cm.Save(level, "Cylinder", _iron, false); _cyl = cy.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(cy.gameObject);
            var blood = Glow("BloodMark", Splat("BloodTex", 11f, 0.75f), new Color(0.085f, 0.006f, 0.005f, 0.88f), true, false); var burn = Glow("ScorchMark", BlobTexture(), new Color(0.01f, 0.008f, 0.006f, 0.85f), true, false);
            foreach (var m in new[] { blood, burn }) Overwrite(new Material(m), $"Assets/Game/Resources/Materials/{m.name}.mat");
            var water = Shaded("DungeonWater", "NewGame/Water"); var lava = Shaded("DungeonLava", "NewGame/Lava");

            var run = new GameObject("DungeonRun").AddComponent<DungeonRun>(); run.Moon = RenderSettings.sun; _map = run.gameObject.AddComponent<DungeonMap>();
            _map.Floors.Add(RR(-HX, HX, -HZ, HZ));
            Zone("The Drowned Crypt", RR(-HX, HX, -HZ, HZ), new Color(0.17f, 0.2f, 0.28f), new Color(0.012f, 0.016f, 0.024f), 0.9f);

            // ---------------------------------------------------------------- A: the landing, last safe place
            var aF = Stone("LandingFloor", "PavingStones138", new Color(0.6f, 0.58f, 0.55f), 3.5f, 0.45f); var aW = Stone("LandingWall", "Rock064", new Color(0.55f, 0.53f, 0.5f), 4f, 0.3f);
            var A = RR(-44, -24, -90, -72); Shell("Landing", A, aF, aW, new[] { MapB ? new Door('N', -38.6f) : new Door('E', -81) });
            Effects(); Refuge();
            Zone("The Last Candle", A, new Color(0.25f, 0.23f, 0.22f), new Color(0.02f, 0.017f, 0.014f), 0.7f);
            Prop(level, "stone_fire_pit", new Vector3(-34, 0, -80), 0, 0.5f, true); Point(level, "Camp fire", new Vector3(-34, 1.1f, -80), new Color(1f, 0.55f, 0.24f), 26f, 15f, true, 1f);
            Prop(level, "WoodenTable_01", new Vector3(-28.4f, 0, -75f), 90, 0.85f, true); Prop(level, "WoodenChair_01", new Vector3(-30f, 0, -75.6f), 60, 0.95f, false); Candle(new Vector3(-28.4f, 0.85f, -75f));
            Prop(level, "root_cluster_01", new Vector3(-41.5f, 0, -74.4f), 30, 1.6f, false); foreach (var (x, z) in new[] { (-42f, -86f), (-41f, -88f), (-26.5f, -88f), (-43f, -76f) }) Prop(level, "fern_02", new Vector3(x, 0, z), R(0, 360), R(0.5f, 0.8f), false);
            Prop(level, "boulder_01", new Vector3(-26.3f, -0.1f, -74f), 40, 1.3f, true); foreach (var z in new[] { -87.6f, -86.4f }) Barrel(new Vector3(-25.6f, 0, z), false); Crate(new Vector3(-26.8f, 0, -87.4f), 0.8f); Crate(new Vector3(-26.7f, 0.82f, -87.4f), 0.6f);
            var rooms = MapB ? RoomsTwo(water, lava, aF, aW) : RoomsOne(water, lava, aF, aW); var C = rooms[1]; var D = rooms[2]; var E = rooms[3]; var cF = _crossF; var cW = _crossW;

            // ---------------------------------------------------------------- the sealed gate to the crypt
            Corridor(RR(-2.2f, 2.2f, -32, -17), true, cF, cW); run.Gate = SealGate(new Vector3(0, 0, -27.5f)); Torch(level, _trim, new Vector3(-2.25f, 2.3f, -28.4f)); Torch(level, _trim, new Vector3(2.25f, 2.3f, -28.4f));

            OldHalls(rooms.Prepend(A).Append(RR(-HX, HX, -HZ, HZ)), A, D, E);
            Clutter(A, rooms, RR(-HX, HX, -HZ, HZ)); Cavern();
            _trim.Save(level, "Depths trim", _trimM); _grimes.Save(level, "Depths grime", _grimeM, false);
            foreach (var r in rooms.Prepend(A)) { var air = new GameObject("Air").AddComponent<CryptAtmosphere>(); air.transform.position = new Vector3(r.center.x, 0, r.center.y); air.Size = new Vector3(r.width, 4.5f, r.height); if (r == E) { air.Dust = new Color(1f, 0.45f, 0.12f, 0.9f); air.Mist = new Color(0.5f, 0.25f, 0.15f, 0.045f); } else if (r == D) { air.Dust = new Color(1f, 0.7f, 0.4f, 0.5f); air.Mist = new Color(0.45f, 0.35f, 0.28f, 0.04f); } else if (r == C) air.Mist = new Color(0.35f, 0.65f, 0.65f, 0.07f); }
        }

        static Material _crossF, _crossW;
        /// <summary>First floor plan: a crossroads with the library in the west and the forge in the east.</summary>
        static Rect[] RoomsOne(Material water, Material lava, Material aF, Material aW)
        {
            Corridor(RR(-24, -14, -83.2f, -78.8f), false, aF, aW); Hall(new Vector3(-19, 0, -78.9f));

            // ---------------------------------------------------------------- B: ossuary, coffins around a bone pit
            var bF = Stone("OssuaryFloor", "PavingStones149", new Color(0.55f, 0.55f, 0.55f), 3.5f, 0.6f); var bW = Stone("OssuaryWall", "Bricks113B", new Color(0.5f, 0.48f, 0.45f), 3.5f, 0.35f);
            var B = RR(-14, 14, -92, -70); var pit = RR(-4.5f, 4.5f, -85, -79); Shell("Ossuary", B, bF, bW, new[] { new Door('W', -81), new Door('N', 0), new Door('E', -81) }, pit);
            var zb = Zone("Ossuary Hall", B, new Color(0.15f, 0.18f, 0.2f), new Color(0.01f, 0.015f, 0.017f), 0.75f); Abyss(pit, new Color(0.25f, 0.6f, 0.5f));
            Pack(zb, "thrall", 4, 6, -74.5f, 1.8f); Pack(zb, "bone_crawler", 3, 9, -87.5f, 1.6f); Pack(zb, "husk", 2, -8, -74, 1.4f);
            int n = 0; foreach (var (x, z, y) in new[] { (-9.5f, -89f, 0f), (0f, -89.2f, 0f), (10f, -88.6f, 0f), (-9.2f, -76.2f, 0f) }) Coffin(new Vector3(x, 0, z), y, n++ % 2 == 0 ? "thrall" : "husk");
            foreach (var (x, z) in new[] { (-6.6f, -87f), (6.6f, -87f), (-6.6f, -77f), (6.6f, -77f) }) { Column(new Vector3(x, 0, z), 4.8f, bW); Torch(_lv, _trim, new Vector3(x, 2.4f, z - 0.75f)); }
            foreach (var (x, z) in new[] { (12.6f, -90.8f), (11.4f, -90.9f), (12.7f, -71.5f), (-12.6f, -90.6f) }) Vase(new Vector3(x, 0, z)); Barrel(new Vector3(2.8f, 0, -71.6f), true); Barrel(new Vector3(-12.8f, 0, -72f), true); Lamp(new Vector3(9, 3f, -74)); Rats(B, 3);
            Corridor(RR(-2.2f, 2.2f, -70, -60), true, bF, bW); Hall(new Vector3(2.1f, 0, -65));

            // ---------------------------------------------------------------- C: flooded cistern, the crossroads
            var cF = Stone("CisternFloor", "PavingStones005", new Color(0.5f, 0.56f, 0.56f), 3.5f, 0.9f); var cW = Stone("CisternWall", "Bricks096", new Color(0.42f, 0.48f, 0.47f), 3.5f, 0.7f);
            var C = RR(-16, 16, -60, -32); var p1 = RR(-13, -4, -57, -50); var p2 = RR(4, 13, -57, -50); var p3 = RR(-13, -4, -42, -35); var p4 = RR(4, 13, -42, -35);
            Shell("Cistern", C, cF, cW, new[] { new Door('S', 0), new Door('W', -46), new Door('E', -46), new Door('N', 0) }, p1, p2, p3, p4);
            foreach (var p in new[] { p1, p2, p3, p4 }) Pool(p, cF, water);
            var zc = Zone("The Flooded Cistern", C, new Color(0.13f, 0.22f, 0.25f), new Color(0.01f, 0.022f, 0.026f), 0.8f);
            Pack(zc, "watcher", 2, 10, -46, 1.5f); Pack(zc, "bone_crawler", 4, -8.5f, -38.5f, 2f); Pack(zc, "bog_troll", 1, 8.5f, -38.5f, 0); Pack(zc, "mire_lurker", 4, 0, -39, 1.6f); Pack(zc, "thrall", 4, 0, -54, 1.8f); Later(zc, "bone_crawler", 5, 0, -39, 2f);
            Well(new Vector3(0, 0, -46)); foreach (var p in new[] { p1, p2, p3, p4 }) { Column(new Vector3(p.center.x, -0.35f, p.center.y), 5f, cW); for (int i = 0; i < 2; i++) { var fb = Barrel(new Vector3(R(p.xMin + 1, p.xMax - 1), 0.1f, p.yMin + 1.3f + i * 4.4f), false); fb.AddComponent<Buoyant>(); } }
            foreach (var at in new[] { new Vector3(-15.1f, 2.5f, -58), new Vector3(15.1f, 2.5f, -52), new Vector3(15.1f, 2.5f, -40), new Vector3(-8.5f, 2.5f, -32.9f), new Vector3(8.5f, 2.5f, -32.9f), new Vector3(-2.9f, 2.5f, -58.8f) }) Torch(_lv, _trim, at);
            for (int i = 0; i < 10; i++) { var p = new[] { p1, p2, p3, p4 }[i % 4]; Prop(_lv, i % 3 == 0 ? "rock_moss_set_02" : "fern_02", new Vector3(i % 2 == 0 ? p.xMin - 0.5f : p.xMax + 0.4f, 0, R(p.yMin, p.yMax)), R(0, 360), R(0.4f, 0.7f), false); } Rats(C, 3);

            // ---------------------------------------------------------------- D: burnt library, shelves that fall
            Corridor(RR(-28, -16, -48.2f, -43.8f), false, cF, cW); Hall(new Vector3(-22, 0, -43.9f));
            var dF = Stone("LibraryFloor", "Planks037A", new Color(0.42f, 0.34f, 0.28f), 3f, 0.35f); var dW = Stone("LibraryWall", "Bricks111B", new Color(0.42f, 0.35f, 0.32f), 3.5f, 0.3f);
            var D = RR(-52, -28, -58, -34); Shell("Library", D, dF, dW, new[] { new Door('E', -46), new Door('N', -46) }); var zd = Zone("The Burnt Library", D, new Color(0.34f, 0.26f, 0.2f), new Color(0.03f, 0.02f, 0.014f), 0.7f, true);
            Pack(zd, "tome_horror", 1, -46, -46, 0, true, true); Pack(zd, "archer", 2, -48, -38, 2); Pack(zd, "husk", 3, -36, -53, 1.8f); Pack(zd, "imp", 4, -36, -38.5f, 1.6f); Pack(zd, "bone_crawler", 3, -48, -53, 1.4f); Later(zd, "husk", 4, -34, -46, 1.8f);
            foreach (var z in new[] { -55f, -51f, -41f, -37f }) for (int i = 0; i < 3; i++) Shelf(new Vector3(-48.5f + i * 5.2f + (z < -46 ? 1f : 0f), 0, z), 0);
            for (int i = 0; i < 6; i++) if (i != 3 && i != 1) Bookcase(new Vector3(-50.4f + i * 4.2f, 0, -34.45f), 180);
            Prop(_lv, "WoodenTable_01", new Vector3(-41, 0, -46), 15, 0.85f, true); Candle(new Vector3(-41, 0.85f, -46)); for (int i = 0; i < 9; i++) Loose("book_encyclopedia_set_01", new Vector3(R(-50, -30), 0.05f, R(-56, -36)), 0.24f, 2f);
            Loose("WoodenChair_01", new Vector3(-39.5f, 0, -47), 0.95f, 7f); Loose("WoodenChair_01", new Vector3(-42.4f, 0, -44.8f), 0.95f, 7f); Lamp(new Vector3(-41, 3.1f, -51)); Lamp(new Vector3(-45, 3.1f, -41));
            foreach (var at in new[] { new Vector3(-28.9f, 2.4f, -54), new Vector3(-28.9f, 2.4f, -38), new Vector3(-37.4f, 2.5f, -34.9f) }) Torch(_lv, _trim, at); Chest(new Vector3(-50.4f, 0, -56.3f), 45, false);

            // ---------------------------------------------------------------- E: forge, lava and fire vents
            Corridor(RR(16, 28, -48.2f, -43.8f), false, cF, cW); Hall(new Vector3(22, 0, -43.9f));
            var eF = Stone("ForgeFloor", "PavingStones049", new Color(0.45f, 0.42f, 0.41f), 3.5f, 0.4f); var eW = Stone("ForgeWall", "Rock061", new Color(0.42f, 0.36f, 0.34f), 4f, 0.35f);
            var E = RR(28, 52, -58, -34); var l1 = RR(33, 47, -55.5f, -53); var l2 = RR(33, 35.5f, -53, -49.5f); var l3 = RR(45.5f, 48, -43, -36); Shell("Forge", E, eF, eW, new[] { new Door('W', -46), new Door('N', 40), new Door('E', -39) }, l1, l2, l3);
            var ze = Zone("The Drowned Forge", E, new Color(0.24f, 0.13f, 0.1f), new Color(0.03f, 0.012f, 0.007f), 0.4f, true);
            Pack(ze, "cyclops", 1, 41, -45, 0, true, true); Pack(ze, "ember_wraith", 2, 49.5f, -48, 1.4f); Pack(ze, "imp", 4, 39, -38, 1.8f); Pack(ze, "ash_cinder", 3, 38, -50.5f, 1.5f); Pack(ze, "husk", 3, 31, -40, 1.3f); Later(ze, "imp", 5, 40, -40, 2f);
            foreach (var l in new[] { l1, l2, l3 }) Lava(l, lava); foreach (var (x, z, y, ph) in new[] { (51.6f, -50f, -90f, 0f), (28.5f, -40f, 90f, 0.5f), (51.6f, -45.6f, -90f, 0.3f) }) Jet(new Vector3(x, 0.75f, z), y, ph);
            Block(new Vector3(37, 0.55f, -41.5f), new Vector3(1.5f, 1.1f, 0.8f), _iron, "Anvil"); Block(new Vector3(37, 1.2f, -41.5f), new Vector3(2f, 0.25f, 0.7f), _iron, "Anvil top"); foreach (var (x, z) in new[] { (43.8f, -51f), (44.7f, -50.2f), (30.5f, -36f), (31.6f, -35.7f), (36.8f, -47.8f), (50.4f, -36f), (30.2f, -56f) }) Barrel(new Vector3(x, 0, z), true);
            foreach (var x in new[] { 33f, 47f }) Torch(_lv, _trim, new Vector3(x, 2.5f, -34.9f)); Loose("brass_pot_01", new Vector3(38.8f, 0, -40.6f), 0.5f, 9f); Loose("wooden_bucket_01", new Vector3(35.6f, 0, -40.7f), 0.45f, 4f);

            // ---------------------------------------------------------------- F: vault behind the blades
            Corridor(RR(37.8f, 42.2f, -34, -22), true, eF, eW); for (int i = 0; i < 3; i++) Blade(new Vector3(40, 0, -31.2f + i * 3.2f), i * 0.33f);
            var fF = Stone("VaultFloor", "Marble006", new Color(0.6f, 0.57f, 0.5f), 3f, 0.42f); var fW = Stone("VaultWall", "Bricks108B", new Color(0.47f, 0.42f, 0.34f), 3.5f, 0.45f);
            var F = RR(30, 50, -22, -4); Shell("Vault", F, fF, fW, new[] { new Door('S', 40) }); var zf = Zone("The King's Vault", F, new Color(0.24f, 0.21f, 0.14f), new Color(0.02f, 0.017f, 0.01f), 0.8f);
            Pack(zf, "flayed_one", 1, 40, -10, 0, true); Pack(zf, "flayed_one", 2, 35, -9, 1.5f); Pack(zf, "thrall", 5, 45, -9, 1.8f); Later(zf, "archer", 3, 40, -9, 2f); foreach (var (x, z, ph) in new[] { (38.6f, -17.5f, 0f), (41.4f, -17.5f, 0.5f), (35f, -13f, 0.25f), (45f, -13f, 0.75f) }) Spikes(new Vector3(x, 0, z), ph);
            Chest(new Vector3(40, 0, -6), 180, true); Chest(new Vector3(33, 0, -6.2f), 160, false); Chest(new Vector3(47, 0, -6.2f), 200, false);
            foreach (var x in new[] { 36.6f, 43.4f }) { Block(new Vector3(x, 0.4f, -5.6f), new Vector3(1.5f, 0.8f, 1.3f), _trimM, "Plinth"); Prop(_lv, "horse_statue_01", new Vector3(x, 0.8f, -5.6f), 180, 1.7f, false); }
            foreach (var (x, z) in new[] { (32f, -20.5f), (48.4f, -20.4f), (49f, -12f), (31f, -10f) }) Vase(new Vector3(x, 0, z)); foreach (var (x, z) in new[] { (34.5f, -4.9f), (45.5f, -4.9f) }) Torch(_lv, _trim, new Vector3(x, 2.5f, z)); Torch(_lv, _trim, new Vector3(49.1f, 2.5f, -17)); Lamp(new Vector3(40, 3.2f, -12));
            _crossF = cF; _crossW = cW; return new[] { B, C, D, E, F }.Concat(WingsOne()).ToArray();
        }

        // -------------------------------------------------------------------- shells
        /// <summary>Materials of the sword arcs, shockwaves, afterimages and cracks (Runtime/Strike.cs loads them).</summary>
        static void Effects()
        {
            const string R = "Assets/Game/Resources/Materials/"; Material S(string n, string sh) => Overwrite(new Material(Shader.Find(sh)) { name = n }, R + n + ".mat"); S("FxSlash", "NewGame/Slash"); S("FxShock", "NewGame/Shock"); S("FxGhost", "NewGame/Ghost"); foreach (var (n, add, puff, boost) in new[] { ("FxSpark", 1f, 0f, 3f), ("FxSmoke", 0f, 1f, 1f), ("FxBlood", 0f, 0f, 1f) }) { var q = new Material(Shader.Find("NewGame/Mote")) { name = n }; q.SetFloat("_Add", add); q.SetFloat("_Puff", puff); q.SetFloat("_Boost", boost); Overwrite(q, R + n + ".mat"); }
            var stone = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "FxStone" }; stone.SetColor("_BaseColor", new Color(0.16f, 0.14f, 0.13f)); stone.SetFloat("_Smoothness", 0.35f); Overwrite(stone, R + "FxStone.mat");
            var rays = new float[9]; var rnd = new System.Random(5); for (int i = 0; i < rays.Length; i++) rays[i] = (float)((i + rnd.NextDouble() * 0.8) / rays.Length * System.Math.PI * 2);
            var tex = Paint("CrackTex", 512, (u, v) =>
            {   // broken lines that run out from the middle and fork
                float x = u * 2 - 1, y = v * 2 - 1, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), best = 0f; float n = (Mathf.PerlinNoise(r * 7f + 3f, a * 1.3f + 9f) - 0.5f) * 0.9f + (Mathf.PerlinNoise(r * 23f, a * 2f + 31f) - 0.5f) * 0.3f;
                for (int i = 0; i < rays.Length; i++) { float len = 0.55f + 0.4f * Mathf.Abs(Mathf.Sin(i * 7.3f)); if (r > len) continue; for (int f = 0; f < 2; f++) { float d = Mathf.Abs(Mathf.DeltaAngle((a + n) * Mathf.Rad2Deg, (rays[i] + (f == 1 ? Mathf.Max(0, r - 0.3f) * 0.9f : 0f)) * Mathf.Rad2Deg)) * Mathf.Deg2Rad * r, w = 0.018f * (1f - r / len) + 0.003f; best = Mathf.Max(best, Mathf.Clamp01(1f - d / w) + 0.22f * Mathf.Exp(-d * 26f) * (1f - r / len)); } }
                return best * Mathf.Clamp01(r * 14f) + Mathf.Exp(-r * r * 60f) * 0.8f;
            });
            var m = Glow("CrackGlow", tex, Color.white, true); var c = new Material(m) { name = "FxCrack" }; Overwrite(c, R + "FxCrack.mat");
        }

        /// <summary>The people of the refuge, the stash and the anvil.</summary>
        static void Refuge()
        {
            {   // the way home: up to Candlepeak
                var root = new GameObject("Gate home"); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(new Vector3(-39.6f, 0, -73.2f), Quaternion.Euler(0, 180, 0)); var mat = Scenery("Gate stone home", Photo("Rock030", "Color"), Photo("Rock030", "NormalGL"), new Color(0.75f, 0.68f, 0.58f)); var m = new Mesher(); m.Prism(Vector3.zero, 2.1f, 2f, 0.12f, 10);
                for (int i = 0; i < 13; i++) { float an = Mathf.Lerp(-38f, 218f, i / 12f); m.Block(new Vector3(Mathf.Cos(an * Mathf.Deg2Rad) * 1.45f, 1.75f + Mathf.Sin(an * Mathf.Deg2Rad) * 1.45f, 0), new Vector3(0.52f, 0.66f, 0.5f), 0.07f, Quaternion.Euler(0, 0, an - 90)); } foreach (var s in new[] { -1, 1 }) m.Block(new Vector3(s * 1.3f, 0.5f, 0), new Vector3(0.75f, 0.9f, 0.7f), 0.08f); var r = m.Save(_lv, "Gate arch home", mat); r.transform.SetParent(root.transform, false); r.transform.localPosition = Vector3.zero; r.transform.localRotation = Quaternion.identity;
                Surface(root, "home", new Color(0.35f, 0.75f, 1.3f), new Color(1.9f, 1.6f, 0.9f), 1.25f, 1.75f, 0.35f); var g = root.AddComponent<WorldGate>(); g.Key = "home"; g.Title = "Candlepeak"; g.Line = "Up, to the village and the wind"; g.Scene = "Village"; g.Tint = new Color(1f, 0.9f, 0.6f);
            }
            void Person(string id, string name, string role, float x, float z, float yaw, string idle, string merchant = "", string service = "") { var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); var n = g.AddComponent<Npc>(); n.Id = id; n.DisplayName = name; n.Role = role; n.Idle = idle; n.Merchant = merchant; n.Service = service; }
            Person("ilse", "Captain Ilse Marrow", "healer", -36.2f, -75.4f, 160, "Stay near the fire if you must. But the candle is burning down.");
            Person("brenn", "Brenn Halloway", "guard", -41.6f, -76.2f, 120, "Good steel, honest price. The dead do not pay, so you must.", "Brenn Halloway");
            Person("odile", "Odile the Chandler", "healer", -41.8f, -81.5f, 90, "Candles, bread, red bottles. Everything that keeps a light in you.", "Odile the Chandler");
            Person("vey", "Mistress Vey", "healer", -31f, -87.6f, 0, "Every spell is a debt. I only sell the paper.", "Mistress Vey");
            Person("corin", "Corin Mallet", "smith", -40.6f, -87.4f, 45, "Bring me ore and ashes. I will teach your steel to sing.", "Corin Mallet", "smith");
            Person("torin", "Torin the Survivor", "guard", -28.6f, -76.6f, 230, "Nine of us went down. I still set out nine cups.");
            Person("maelis", "Maelis the Bone Reader", "folk", -36.8f, -88.0f, 20, "They changed again. The bones say other monsters walk these halls each time.");
            Person("dunstan", "Dunstan the Digger", "smith", -27.4f, -83.2f, 270, "Four bosses for every hall, twenty in all. I counted the thrones when I dug them out.");
            var chest = Prop(_lv, "treasure_chest", new Vector3(-32.2f, 0, -74.2f), 180, 0.95f, true); chest.name = "Stash"; chest.AddComponent<Station>().Kind = "stash";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/quaternius-fantasy-props/Anvil_Log.fbx"); if (fbx != null) { var a = (GameObject)PrefabUtility.InstantiatePrefab(fbx); a.name = "Anvil"; a.transform.SetParent(_lv.transform); a.transform.position = Vector3.zero; var rs = a.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) { b.Encapsulate(r.bounds); r.sharedMaterials = r.sharedMaterials.Select(mm => mm != null && mm.name.ToLower().Contains("wood") ? _wood : _iron).ToArray(); } a.transform.localScale *= 1.05f / b.size.y; a.transform.position = new Vector3(-38.6f, 0, -86.6f); a.transform.rotation = Quaternion.Euler(0, 30, 0); a.AddComponent<Station>().Kind = "anvil"; Solid(_lv, "Anvil", new Vector3(-38.6f, 0.5f, -86.6f), new Vector3(0.9f, 1f, 0.9f)); Point(_lv, "Forge glow", new Vector3(-39.4f, 1.6f, -86.4f), new Color(1f, 0.5f, 0.2f), 9f, 7f, false, 0.6f); }
        }

        static RoomZone Zone(string title, Rect r, Color sky, Color fog, float moon, bool seal = false)
        { var z = new GameObject("Zone " + title).AddComponent<RoomZone>(); z.transform.position = new Vector3(r.center.x, 0, r.center.y); z.Title = title; z.Size = r.size; z.Sky = Color.Lerp(sky, new Color(0.27f, 0.23f, 0.18f) * (0.5f + sky.maxColorComponent * 2f), 0.6f); z.Fog = Color.Lerp(fog, new Color(0.05f, 0.036f, 0.022f), 0.55f); z.Moon = moon * 1.5f; z.HasSeal = seal; return z; }
        static void Pack(RoomZone z, string id, int count, float x, float zz, float spread, bool elite = false, bool guardian = false) => z.Packs.Add(new RoomZone.Pack { Id = id, Count = count, At = new Vector3(x, 0, zz), Spread = spread, Elite = elite, Guardian = guardian });

        static void FloorOf(string name, Rect r, Material mat, params Rect[] holes)
        {
            _map.Floors.Add(r); var m = new Mesher(); var xs = new List<float> { r.xMin, r.xMax }; var zs = new List<float> { r.yMin, r.yMax }; foreach (var h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); zs.Add(h.yMin); zs.Add(h.yMax); }
            xs = xs.Distinct().OrderBy(v => v).ToList(); zs = zs.Distinct().OrderBy(v => v).ToList();
            for (int j = 0; j + 1 < zs.Count; j++) { float from = float.NaN; for (int i = 0; i < xs.Count; i++)
            {
                bool open = i + 1 < xs.Count && !holes.Any(h => h.Contains(new Vector2((xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2)));
                if (open && float.IsNaN(from)) from = xs[i]; if (open || float.IsNaN(from)) continue; float x0 = from, x1 = xs[i], z0 = zs[j], z1 = zs[j + 1]; from = float.NaN;
                m.Quad(new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0), Vector3.up); Solid(_lv, name + " floor", new Vector3((x0 + x1) / 2, -0.5f, (z0 + z1) / 2), new Vector3(x1 - x0, 1, z1 - z0));
            } }
            foreach (var h in holes)
            {
                Vector3 V(float x, float y, float z) => new Vector3(x, y, z); const float d = -8f;
                m.Quad(V(h.xMin, 0, h.yMin), V(h.xMin, 0, h.yMax), V(h.xMin, d, h.yMax), V(h.xMin, d, h.yMin), Vector3.right); m.Quad(V(h.xMax, 0, h.yMin), V(h.xMax, 0, h.yMax), V(h.xMax, d, h.yMax), V(h.xMax, d, h.yMin), Vector3.left);
                m.Quad(V(h.xMin, 0, h.yMin), V(h.xMax, 0, h.yMin), V(h.xMax, d, h.yMin), V(h.xMin, d, h.yMin), Vector3.forward); m.Quad(V(h.xMin, 0, h.yMax), V(h.xMax, 0, h.yMax), V(h.xMax, d, h.yMax), V(h.xMin, d, h.yMax), Vector3.back);
            }
            m.Save(_lv, name + " floor", mat);
        }

        static void Shell(string name, Rect r, Material floor, Material wall, Door[] doors, params Rect[] holes)
        {
            foreach (var d in doors) _doorsAt.Add(d.Side == 'N' ? new Vector3(d.At, 0, r.yMax) : d.Side == 'S' ? new Vector3(d.At, 0, r.yMin) : d.Side == 'E' ? new Vector3(r.xMax, 0, d.At) : new Vector3(r.xMin, 0, d.At));
            FloorOf(name, r, floor, holes); var low = new Mesher();
            foreach (var side in "NESW")
            {
                bool alongX = side == 'N' || side == 'S', high = side == 'N' || side == 'E'; float a = alongX ? r.xMin : r.yMin, b = alongX ? r.xMax : r.yMax, line = side == 'N' ? r.yMax + Thick / 2 : side == 'S' ? r.yMin - Thick / 2 : side == 'E' ? r.xMax + Thick / 2 : r.xMin - Thick / 2;
                Vector3 P(float t, float y) => alongX ? new Vector3(t, y, line) : new Vector3(line, y, t); Vector3 S(float len, float h, float w) => alongX ? new Vector3(len, h, w) : new Vector3(w, h, len); var inward = side == 'N' ? Vector3.back : side == 'S' ? Vector3.forward : side == 'E' ? Vector3.left : Vector3.right;
                var cuts = new List<(float a, float b)>(); float at = a - (alongX ? Thick : 0); foreach (var d in doors.Where(d => d.Side == side).OrderBy(d => d.At)) { cuts.Add((at, d.At - d.Width / 2)); at = d.At + d.Width / 2; if (high) DoorTop(wall, P(d.At, 0), alongX, inward, d.Width); else foreach (var s in new[] { -1, 1 }) _trim.Block(P(d.At + s * (d.Width / 2 + 0.3f), 0.8f), new Vector3(0.95f, 1.6f, 0.95f), 0.08f); }
                cuts.Add((at, b + (alongX ? Thick : 0)));
                foreach (var (c0, c1) in cuts)
                {
                    float len = c1 - c0; if (len < 0.1f) continue; var mid = (c0 + c1) / 2; Solid(_lv, name + " wall " + side, P(mid, 2.5f), S(len, 5, Thick));
                    _trim.Block(P(mid, 0.2f) + inward * (Thick / 2), S(len, 0.4f, 0.24f), 0.05f);
                    if (high)
                    {
                        low.Block(P(mid, BaseH / 2), S(len, BaseH, Thick), 0.02f); int k = Mathf.Max(1, Mathf.RoundToInt(len / 4f)); float step = len / k;
                        for (int i = 0; i < k; i++)
                        {
                            var c = P(c0 + (i + 0.5f) * step, 0); var up = new Mesher(); up.Block(c + Vector3.up * (RoomH - BaseH) / 2, S(step, RoomH - BaseH, Thick), 0.01f); var post = new Mesher(); var foot = P(c0 + i * step + 0.45f, 0) + inward * (Thick / 2 + 0.1f);
                            post.Block(foot + Vector3.up * (RoomH - BaseH) / 2, S(0.7f, RoomH - BaseH, 0.45f), 0.06f); post.Block(c + Vector3.up * (RoomH - BaseH), S(step + 0.02f, 0.35f, Thick + 0.5f), 0.07f); post.Block(foot + Vector3.up * (RoomH - BaseH - 0.45f), S(1f, 0.3f, 0.65f), 0.06f); if (step > 3f && i % 2 == 0) post.Arch(P(c0 + (i + 0.5f) * step + 0.25f, 0) + inward * (Thick / 2 - 0.02f), alongX ? Vector3.right : Vector3.back, inward, 1.9f, 3f, 0.2f, 0.2f);
                            low.Block(foot + Vector3.down * 0, S(0f, 0f, 0f), 0f); _trim.Block(foot - Vector3.up * 0 + Vector3.up * BaseH / 2, S(0.8f, BaseH, 0.55f), 0.06f); Cut(up, wall, post, c, S(step, RoomH - BaseH, Thick));
                        }
                    }
                    else for (float t = c0 + 0.6f; t < c1 - 0.2f; t += 1.2f) { float h = R(0.3f, 1.05f), y = 0; low.Block(P(t, 0.12f), S(1.25f, 0.24f, Thick), 0.04f); while (y < h) { float q = R(0.28f, 0.42f); low.Block(P(t + R(-0.06f, 0.06f), y + q / 2), S(R(1.05f, 1.25f), q, R(0.75f, 1f)), 0.05f, Quaternion.Euler(0, R(-4, 4), 0)); y += q; } }
                }
                for (float t = a + 1; t < b; t += 1.7f) _grimes.Flat(P(t, 0.012f + R(0, 0.006f)) + inward * (Thick / 2 + 0.2f), R(2, 4), R(0, 360));
            }
            for (int i = 0; i < 22; i++)   // rubble along the broken sides
            {
                var q = i % 2 == 0 ? new Vector3(R(r.xMin, r.xMax), 0, r.yMin + R(0.1f, 1.3f)) : new Vector3(r.xMin + R(0.1f, 1.3f), 0, R(r.yMin, r.yMax)); if (doors.Any(d => (d.Side == 'S' && i % 2 == 0 && Mathf.Abs(q.x - d.At) < 3.2f) || (d.Side == 'W' && i % 2 == 1 && Mathf.Abs(q.z - d.At) < 3.2f))) continue;
                float s = R(0.12f, 0.45f); low.Block(q + Vector3.up * s * 0.3f, new Vector3(s * R(0.8f, 1.6f), s * 0.8f, s), s * 0.12f, Quaternion.Euler(R(-18, 18), R(0, 360), R(-18, 18)));
            }
            for (int i = 0; i < 12; i++) { var q = new Vector2(R(r.xMin + 2, r.xMax - 2), R(r.yMin + 2, r.yMax - 2)); float s = R(1.5f, 3.2f); if (!holes.Any(h => RR(h.xMin - s, h.xMax + s, h.yMin - s, h.yMax + s).Contains(q))) _grimes.Flat(new Vector3(q.x, 0.012f + R(0, 0.006f), q.y), s, R(0, 360)); }
            // the camera sees the south and west faces from outside: they go down into the cavern as foundations with buttresses
            var deep = new Mesher(); deep.Block(new Vector3(r.center.x, -4.55f, r.yMin - Thick / 2), new Vector3(r.width + Thick * 2, 9f, Thick), 0.05f); deep.Block(new Vector3(r.xMin - Thick / 2, -4.55f, r.center.y), new Vector3(Thick, 9f, r.height + Thick * 2), 0.05f);
            for (float t = r.xMin; t <= r.xMax + 0.1f; t += r.width / Mathf.Round(r.width / 5f)) { deep.Block(new Vector3(t, -4.9f, r.yMin - Thick - 0.35f), new Vector3(1.1f, 9f, 0.9f), 0.1f); deep.Block(new Vector3(t, -7f, r.yMin - Thick - 0.9f), new Vector3(1.5f, 5f, 1.6f), 0.14f); }
            for (float t = r.yMin; t <= r.yMax + 0.1f; t += r.height / Mathf.Round(r.height / 5f)) { deep.Block(new Vector3(r.xMin - Thick - 0.35f, -4.9f, t), new Vector3(0.9f, 9f, 1.1f), 0.1f); deep.Block(new Vector3(r.xMin - Thick - 0.9f, -7f, t), new Vector3(1.6f, 5f, 1.5f), 0.14f); }
            foreach (var y in new[] { -0.12f, -3.1f }) { deep.Block(new Vector3(r.center.x, y, r.yMin - Thick - 0.12f), new Vector3(r.width + Thick * 2 + 0.5f, 0.3f, 0.5f), 0.05f); deep.Block(new Vector3(r.xMin - Thick - 0.12f, y, r.center.y), new Vector3(0.5f, 0.3f, r.height + Thick * 2 + 0.5f), 0.05f); } deep.Save(_lv, name + " foundations", wall);
            low.Save(_lv, name + " walls", wall);
        }

        /// <summary>Upper wall piece with its pivot on the base: at runtime it sinks when it hides the hero.</summary>
        static void Cut(Mesher up, Material wall, Mesher post, Vector3 at, Vector3 size)
        {
            var r = up.Save(_lv, "Wall top", wall); r.transform.position = Vector3.up * BaseH; var c = r.gameObject.AddComponent<Cutaway>(); c.Box = new Bounds(at + Vector3.up * (BaseH + size.y / 2), size + Vector3.one * 0.5f);
            if (post == null) return; var p = post.Save(_lv, "Wall trim", _trimM); p.transform.position = Vector3.up * BaseH; p.transform.SetParent(r.transform, true);
        }
        static void DoorTop(Material wall, Vector3 at, bool alongX, Vector3 inward, float w)
        {
            var up = new Mesher(); up.Block(at + Vector3.up * (3.1f - BaseH + (RoomH - 3.1f) / 2), alongX ? new Vector3(w + 0.1f, RoomH - 3.1f, Thick) : new Vector3(Thick, RoomH - 3.1f, w + 0.1f), 0.02f); var arch = new Mesher(); arch.Arch(at - Vector3.up * 0.2f + inward * (Thick / 2 - 0.05f), alongX ? Vector3.right : Vector3.back, inward, w - 0.5f, 3.6f, 0.45f, 0.4f);
            foreach (var s in new[] { -1, 1 }) _trim.Block(at + (alongX ? Vector3.right : Vector3.forward) * s * (w / 2 - 0.02f) + Vector3.up * BaseH / 2, new Vector3(0.7f, BaseH, 0.7f) + inward * 0, 0.06f); arch.Block(at + Vector3.up * (RoomH - BaseH), alongX ? new Vector3(w + 0.2f, 0.35f, Thick + 0.5f) : new Vector3(Thick + 0.5f, 0.35f, w + 0.2f), 0.07f);
            Cut(up, wall, arch, at, alongX ? new Vector3(w, RoomH - BaseH, Thick) : new Vector3(Thick, RoomH - BaseH, w));
        }
        static void Corridor(Rect r, bool alongZ, Material floor, Material wall)
        {
            FloorOf("Corridor", r, floor); var m = new Mesher(); float len = alongZ ? r.height : r.width;
            foreach (var s in new[] { -1, 1 })
            {
                var c = alongZ ? new Vector3(r.center.x + s * (r.width / 2 + 0.35f), 0, r.center.y) : new Vector3(r.center.x, 0, r.center.y + s * (r.height / 2 + 0.35f)); m.Block(c + Vector3.up * 0.3f, alongZ ? new Vector3(0.7f, 0.6f, len) : new Vector3(len, 0.6f, 0.7f), 0.05f); Solid(_lv, "Curb", c + Vector3.up * 1.5f, alongZ ? new Vector3(0.7f, 3, len) : new Vector3(len, 3, 0.7f));
                for (float t = 1.5f; t < len; t += 3f) { var p = c + (alongZ ? Vector3.forward : Vector3.right) * (t - len / 2); float h = s > 0 ? R(1.6f, 2.8f) : R(0.7f, 1f); _trim.Block(p + Vector3.up * h / 2, new Vector3(0.85f, h, 0.85f), 0.07f); }
                for (float t = 0; t < len; t += 1.6f) _grimes.Flat(c + (alongZ ? Vector3.forward : Vector3.right) * (t - len / 2) - (alongZ ? Vector3.right : Vector3.forward) * s * 0.6f + Vector3.up * (0.012f + R(0, 0.006f)), R(1.6f, 2.8f), R(0, 360));
            }
            {   // a bridge over the cavern: arches and piers under the passage
                float x0 = r.xMin - 0.7f, z0 = r.yMin - 0.7f; if (alongZ) { m.Block(new Vector3(x0 + 0.35f, -0.8f, r.center.y), new Vector3(0.7f, 1.5f, len), 0.05f); } else m.Block(new Vector3(r.center.x, -0.8f, z0 + 0.35f), new Vector3(len, 1.5f, 0.7f), 0.05f);
                int piers = Mathf.Max(1, Mathf.RoundToInt(len / 6f)); for (int i = 0; i < piers; i++) { float t = (i + 0.5f) / piers * len; m.Block(alongZ ? new Vector3(r.center.x, -5f, r.yMin + t) : new Vector3(r.xMin + t, -5f, r.center.y), alongZ ? new Vector3(r.width + 1f, 9f, 1.6f) : new Vector3(1.6f, 9f, r.height + 1f), 0.1f); }
            }
            m.Save(_lv, "Corridor curbs", wall);
        }
        static void Hall(Vector3 at) => Torch(_lv, _trim, at + Vector3.up * 2.1f);

        // -------------------------------------------------------------------- things
        static Material Shaded(string name, string shader) => Overwrite(new Material(Shader.Find(shader)) { name = name }, $"{Art}/{name}.mat");
        static Texture2D Splat(string name, float freq, float fill) => Paint(name, 256, (u, v) => { var q = new Vector2(u - 0.5f, v - 0.5f) * 2f; float a = Mathf.Atan2(q.y, q.x), r = q.magnitude, edge = 0.45f + 0.35f * Mathf.PerlinNoise(5f + Mathf.Cos(a) * 2.2f, 5f + Mathf.Sin(a) * 2.2f); float drops = Mathf.PerlinNoise(u * freq * 2f, v * freq * 2f) > 0.74f && r < 0.92f ? 0.8f : 0f; return Mathf.Max(Mathf.SmoothStep(1f, 0f, (r - edge + 0.12f) / 0.14f) * (fill + 0.25f * Mathf.PerlinNoise(u * 9f, v * 9f)), drops); });
        static GameObject Block(Vector3 at, Vector3 size, Material mat, string name) { var m = new Mesher(); m.Block(Vector3.zero, size, 0.05f); var r = m.Save(_lv, name, mat); r.transform.position = at; r.gameObject.AddComponent<BoxCollider>().size = size; return r.gameObject; }
        static GameObject Part(Mesher m, Material mat, string name, Transform parent, Vector3 local) { var r = m.Save(_lv, name, mat); r.transform.SetParent(parent, false); r.transform.localPosition = local; return r.gameObject; }
        static Rigidbody Body(GameObject go, float mass) { var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.angularDamping = 0.4f; rb.interpolation = RigidbodyInterpolation.Interpolate; if (go.GetComponent<NavMeshModifier>() == null) go.AddComponent<NavMeshModifier>().ignoreFromBuild = true; return rb; }
        static GameObject Loose(string id, Vector3 at, float height, float mass) { var g = Prop(_lv, id, at + Vector3.up * 0.03f, R(0, 360), height, true); Body(g, mass); g.AddComponent<LooseBody>(); return g; }
        static GameObject Barrel(Vector3 at, bool explodes)
        {
            Breakable(_lv, "wine_barrel_01", at, 1.05f, explodes); var g = _lv.transform.GetChild(_lv.transform.childCount - 1).gameObject; if (!explodes) g.name = "Barrel"; var box = g.GetComponent<BoxCollider>(); var s = box.size; Object.DestroyImmediate(box);
            var c = new GameObject("shape"); c.transform.SetParent(g.transform, false); c.transform.localScale = new Vector3(s.x, s.y, s.z); var mc = c.AddComponent<MeshCollider>(); mc.sharedMesh = _cyl; mc.convex = true; if (g.GetComponent<Rigidbody>() == null) Body(g, 28f); return g;
        }
        static void Crate(Vector3 at, float h) => Breakable(_lv, h < 0.7f ? "wooden_crate_02" : "wooden_crate_01", at, h, false);
        static void Vase(Vector3 at) { Breakable(_lv, new[] { "ceramic_vase_01", "ceramic_vase_02", "ceramic_vase_03", "antique_ceramic_vase_01" }[_rng.Next(4)], at, R(0.55f, 0.9f), false); var g = _lv.transform.GetChild(_lv.transform.childCount - 1).gameObject; g.name = "Vase"; g.GetComponent<Breakable>().Health = 3f; }
        static void Shelf(Vector3 at, float yaw)
        { var g = Bookcase(at, Mathf.Abs(yaw % 180) < 45 ? 180 : 270);   // the books look at the camera
          g.name = "Shelf (falls)"; var rb = Body(g, 55f); rb.centerOfMass = Vector3.up * 1.45f; var l = g.AddComponent<LooseBody>(); l.Topples = true; var b = g.GetComponent<BoxCollider>(); var o = g.AddComponent<NavMeshObstacle>(); o.carving = true; o.shape = NavMeshObstacleShape.Box; o.size = b.size; o.center = b.center; }
        static void Candle(Vector3 at) { Prop(_lv, "brass_candleholders", at, R(0, 360), 0.45f, false); Point(_lv, "Candles", at + Vector3.up * 0.8f, new Color(1f, 0.62f, 0.3f), 4f, 6f, false, 0f); }
        static void Column(Vector3 at, float h, Material mat) { _trim.Block(at + Vector3.up * 0.2f, new Vector3(1.4f, 0.4f, 1.4f), 0.07f); var p = new Mesher(); p.Prism(at + Vector3.up * (0.4f - BaseH), 0.5f, 0.5f, h - 0.9f, 8); var c = new Mesher(); c.Prism(at + Vector3.up * (h - 0.6f - BaseH), 0.5f, 0.75f, 0.35f, 8); c.Block(at + Vector3.up * (h - 0.1f - BaseH), new Vector3(1.6f, 0.35f, 1.6f), 0.07f); Cut(p, mat, c, at, new Vector3(1.2f, h - BaseH, 1.2f)); Solid(_lv, "Column", at + Vector3.up * h / 2, new Vector3(1.1f, h, 1.1f)); }
        static void Abyss(Rect r, Color glow)
        { _map.Holes.Add(r); var d = new GameObject("Abyss").AddComponent<DeathPit>(); d.transform.SetParent(_lv.transform); d.transform.position = new Vector3(r.center.x, 0, r.center.y); d.Size = r.size; d.Surface = -4f; Rim(r); Point(_lv, "Abyss glow", new Vector3(r.center.x, -3.4f, r.center.y), glow, 9f, 9f, false, 0f); }
        static void Lava(Rect r, Material mat)
        { _map.Holes.Add(r); var d = new GameObject("Lava").AddComponent<DeathPit>(); d.transform.SetParent(_lv.transform); d.transform.position = new Vector3(r.center.x, 0, r.center.y); d.Size = r.size; d.Surface = -0.6f; d.Lava = true; Rim(r); Sheet(r, -0.55f, mat, "Lava surface"); int k = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(r.width, r.height) / 5f)); for (int i = 0; i < k; i++) { float t = (i + 0.5f) / k; Point(_lv, "Lava light", new Vector3(r.width > r.height ? Mathf.Lerp(r.xMin, r.xMax, t) : r.center.x, 0.7f, r.width > r.height ? r.center.y : Mathf.Lerp(r.yMin, r.yMax, t)), new Color(1f, 0.36f, 0.1f), 11f, 9f, false, 0f); } }
        static void Pool(Rect r, Material floor, Material water)
        { _map.Water.Add(r); var m = new Mesher(); m.Quad(new Vector3(r.xMin, -0.35f, r.yMin), new Vector3(r.xMin, -0.35f, r.yMax), new Vector3(r.xMax, -0.35f, r.yMax), new Vector3(r.xMax, -0.35f, r.yMin), Vector3.up); m.Save(_lv, "Pool floor", floor); Solid(_lv, "Pool bottom", new Vector3(r.center.x, -0.85f, r.center.y), new Vector3(r.width, 1, r.height)); var w = new GameObject("Pool").AddComponent<WaterPool>(); w.transform.SetParent(_lv.transform); w.transform.position = new Vector3(r.center.x, 0, r.center.y); w.Size = r.size; w.Level = -0.08f; Sheet(r, -0.08f, water, "Water"); Rim(r); Pads(r); }
        /// <summary>Round leaves and a few flowers that lie on the water, in loose groups near the edges.</summary>
        static void Pads(Rect r)
        {
            var q = new System.Random((int)(r.xMin * 7 + r.yMin * 13)); float N(float a, float b) => a + (float)q.NextDouble() * (b - a); var leaf = new Mesher(); var bloom = new Mesher();
            for (int g = 0; g < 4; g++)
            {
                float cx = N(0, 1) < 0.5f ? N(r.xMin + 0.7f, r.xMin + 2f) : N(r.xMax - 2f, r.xMax - 0.7f), cz = N(r.yMin + 0.9f, r.yMax - 0.9f);
                for (int i = 0; i < 7; i++)
                {
                    float a = N(0, 6.28f), d = N(0, 1.1f), s = N(0.14f, 0.34f), x = cx + Mathf.Cos(a) * d, z = cz + Mathf.Sin(a) * d; if (x < r.xMin + s || x > r.xMax - s || z < r.yMin + s || z > r.yMax - s) continue; float y = -0.065f + i * 0.0035f, cut = N(0, 6.28f); const int n = 11; var c = new Vector3(x, y, z);
                    for (int k = 0; k < n; k++) { float u = cut + 0.25f + 5.8f * k / n, v = cut + 0.25f + 5.8f * (k + 1) / n; var p = c + new Vector3(Mathf.Cos(u) * s, 0.008f, Mathf.Sin(u) * s); var o = c + new Vector3(Mathf.Cos(v) * s, 0.008f, Mathf.Sin(v) * s); leaf.Quad(c, o, p, c, Vector3.up); }
                    if (i == 0 && g % 2 == 0) for (int k = 0; k < 8; k++) { float u = k * Mathf.PI / 4; bloom.Block(c + new Vector3(Mathf.Cos(u) * 0.07f, 0.07f, Mathf.Sin(u) * 0.07f), new Vector3(0.05f, 0.12f, 0.02f), 0.008f, Quaternion.Euler(25f, -u * Mathf.Rad2Deg + 90f, 0)); }
                }
            }
            leaf.Save(_lv, "Water leaves", Lit("WaterLeaf", new Color(0.13f, 0.27f, 0.09f), 0.45f), false); bloom.Save(_lv, "Water flowers", Lit("WaterFlower", new Color(0.85f, 0.7f, 0.78f), 0.4f), false);
        }
        static void Sheet(Rect r, float y, Material mat, string name) { var m = new Mesher(); m.Quad(new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin), Vector3.up); m.Save(_lv, name, mat, false); }
        static void Rim(Rect r) { const float w = 0.35f; _trim.Block(new Vector3(r.center.x, 0.03f, r.yMin - w / 2), new Vector3(r.width + w * 2, 0.12f, w), 0.03f); _trim.Block(new Vector3(r.center.x, 0.03f, r.yMax + w / 2), new Vector3(r.width + w * 2, 0.12f, w), 0.03f); _trim.Block(new Vector3(r.xMin - w / 2, 0.03f, r.center.y), new Vector3(w, 0.12f, r.height), 0.03f); _trim.Block(new Vector3(r.xMax + w / 2, 0.03f, r.center.y), new Vector3(w, 0.12f, r.height), 0.03f); }
        static void Coffin(Vector3 at, float yaw, string enemy)
        {
            var root = Block(at + Vector3.up * 0.4f, new Vector3(1.25f, 0.8f, 2.5f), _trimM, "Sarcophagus"); var lid = new Mesher(); lid.Block(Vector3.zero, new Vector3(1.4f, 0.2f, 2.65f), 0.05f); lid.Block(Vector3.up * 0.14f, new Vector3(0.9f, 0.12f, 2.1f), 0.05f); lid.Block(Vector3.up * 0.23f + Vector3.forward * 0.55f, new Vector3(0.16f, 0.08f, 0.8f), 0.02f); lid.Block(Vector3.up * 0.23f + Vector3.forward * 0.7f, new Vector3(0.5f, 0.08f, 0.16f), 0.02f);
            root.transform.rotation = Quaternion.Euler(0, yaw, 0); var l = Part(lid, _trimM, "Lid", root.transform, Vector3.up * 0.52f); l.AddComponent<BoxCollider>().size = new Vector3(1.35f, 0.2f, 2.6f); var rb = Body(l, 90f); rb.isKinematic = true; var s = root.AddComponent<Sarcophagus>(); s.Lid = rb; s.EnemyId = enemy;
        }
        static void Lamp(Vector3 at)
        {
            var g = Prop(_lv, "lantern_chandelier_01", at, R(0, 360), 0.9f, true); Body(g, 14f); g.GetComponent<BoxCollider>().size *= 0.7f; var h = g.AddComponent<Hanging>(); h.Length = 2.6f; var m = new Mesher(); m.Block(Vector3.up * 1.75f, new Vector3(0.05f, 1.8f, 0.05f), 0.01f); Part(m, _iron, "Chain", g.transform, Vector3.zero); var l = Point(_lv, "Lantern", at + Vector3.up * 0.35f, new Color(1f, 0.66f, 0.34f), 8f, 9f, false, 0f); l.transform.SetParent(g.transform, true);
        }
        static void Jet(Vector3 at, float yaw, float phase) { var g = Block(at, new Vector3(0.9f, 0.9f, 0.6f), _iron, "Fire vent"); g.transform.rotation = Quaternion.Euler(0, yaw, 0); var j = new GameObject("Jet").AddComponent<FlameJet>(); j.transform.SetParent(g.transform, false); j.transform.localPosition = Vector3.forward * 0.35f; j.Length = 6f; j.Phase = phase; }
        static void Blade(Vector3 at, float phase)
        {
            foreach (var s in new[] { -1, 1 }) Block(at + new Vector3(s * 2.75f, 2.6f, 0), new Vector3(0.35f, 5.2f, 0.35f), _wood, "Blade post"); Block(at + Vector3.up * 5.3f, new Vector3(6.4f, 0.35f, 0.4f), _wood, "Blade beam");
            var pv = new GameObject("Swinging blade"); pv.transform.SetParent(_lv.transform); pv.transform.position = at + Vector3.up * 5.1f; var rod = new Mesher(); rod.Block(Vector3.down * 1.9f, new Vector3(0.09f, 3.8f, 0.09f), 0.02f); Part(rod, _iron, "Rod", pv.transform, Vector3.zero);
            var b = new Mesher(); for (int i = 0; i < 12; i++) { float a0 = Mathf.Lerp(-70, 70, i / 12f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-70, 70, (i + 1) / 12f) * Mathf.Deg2Rad; Vector3 E(float a, float r, float y, float z) => new Vector3(Mathf.Sin(a) * r, y - Mathf.Cos(a) * r, z); foreach (var z in new[] { -0.05f, 0.05f }) b.Quad(E(a0, 0.95f, 0.5f, 0), E(a1, 0.95f, 0.5f, 0), E(a1, 0.35f, 0.35f, z), E(a0, 0.35f, 0.35f, z), Vector3.forward * z); }
            var steel = Lit("DungeonSteel", new Color(0.55f, 0.56f, 0.6f), 0.75f); steel.SetFloat("_Metallic", 0.9f); var bl = Part(b, steel, "Blade", pv.transform, Vector3.down * 4.1f); var sb = pv.AddComponent<SwingBlade>(); sb.Blade = bl.transform; sb.Phase = phase;
        }
        static void Spikes(Vector3 at, float phase)
        {
            var root = new GameObject("Spike trap"); root.transform.SetParent(_lv.transform); root.transform.position = at; var plate = new Mesher(); plate.Block(Vector3.up * 0.015f, new Vector3(2.4f, 0.05f, 2.4f), 0.01f); for (int i = -1; i <= 1; i += 2) { plate.Block(new Vector3(i * 1.24f, 0.04f, 0), new Vector3(0.16f, 0.1f, 2.64f), 0.03f); plate.Block(new Vector3(0, 0.04f, i * 1.24f), new Vector3(2.64f, 0.1f, 0.16f), 0.03f); } var rust = Lit("DungeonRust", new Color(0.34f, 0.25f, 0.19f), 0.35f); rust.SetFloat("_Metallic", 0.3f); Part(plate, rust, "Plate", root.transform, Vector3.zero);
            var holes = new Mesher(); var sp = new Mesher(); for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) { var p = new Vector3(x * 0.45f, 0, z * 0.45f); holes.Flat(p + Vector3.up * 0.045f, 0.26f, 0); sp.Prism(p, 0.06f, 0.004f, 0.95f, 6); } Part(holes, _grimeM, "Holes", root.transform, Vector3.zero);
            var steel = Lit("DungeonSteel", new Color(0.55f, 0.56f, 0.6f), 0.75f); steel.SetFloat("_Metallic", 0.9f); var s = Part(sp, steel, "Spikes", root.transform, Vector3.down * 1.05f); var t = root.AddComponent<SpikeTrap>(); t.Spikes = s.transform; t.Phase = phase;
        }
        static void Chest(Vector3 at, float yaw, bool rich) { var g = Prop(_lv, "treasure_chest", at, yaw, rich ? 1.2f : 0.9f, true); var c = g.AddComponent<LootChest>(); c.Rich = rich; var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 1.1f, 0.7f); l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.4f); l.range = 4f; l.intensity = 1.5f; c.Glow = l; }
        static void Well(Vector3 at)
        {
            for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0); _trim.Block(at + q * Vector3.forward * 1.35f + Vector3.up * 0.35f, new Vector3(0.75f, 0.7f, 0.35f), 0.05f, q); } Solid(_lv, "Well", at + Vector3.up * 0.4f, new Vector3(2.7f, 0.8f, 2.7f)); var m = new Mesher(); m.Prism(at + Vector3.up * 0.3f, 1.2f, 1.2f, 0.12f, 16); m.Save(_lv, "Well water", Glow("WellGlow", null, new Color(0.12f, 0.75f, 0.85f, 0.55f), true), false);
            var w = new GameObject("Healing well").AddComponent<HealingWell>(); w.transform.position = at; var l = new GameObject("Well light").AddComponent<Light>(); l.transform.SetParent(w.transform, false); l.transform.localPosition = Vector3.up * 1.3f; l.type = LightType.Point; l.color = new Color(0.25f, 0.85f, 1f); l.range = 9f; l.intensity = 9f; w.Glow = l;
        }
        static void Rats(Rect r, int n) { for (int i = 0; i < n; i++) { var g = Prop(_lv, "street_rat", new Vector3(R(r.xMin + 2, r.xMax - 2), 0, r.yMin + R(1.5f, 3f)), R(0, 360), 0.17f, false); g.AddComponent<Critter>(); } }
        static Gate SealGate(Vector3 at)
        {
            var root = new GameObject("Sealed gate"); root.transform.SetParent(_lv.transform); root.transform.position = at; foreach (var s in new[] { -1, 1 }) Block(at + new Vector3(s * 2.55f, 1.9f, 0), new Vector3(0.9f, 3.8f, 1f), _trimM, "Gate post"); Block(at + Vector3.up * 3.95f, new Vector3(6.2f, 0.6f, 1.2f), _trimM, "Gate lintel");
            var m = new Mesher(); for (int i = 0; i < 9; i++) { m.Block(new Vector3(-1.96f + i * 0.49f, 1.75f, 0), new Vector3(0.1f, 3.5f, 0.1f), 0.02f); m.Prism(new Vector3(-1.96f + i * 0.49f, 3.5f, 0), 0.07f, 0f, 0.2f, 4); } for (int i = 0; i < 4; i++) m.Block(new Vector3(0, 0.45f + i * 0.9f, 0), new Vector3(4.2f, 0.1f, 0.13f), 0.02f); var bars = Part(m, _iron, "Bars", root.transform, Vector3.zero);
            var c = root.AddComponent<BoxCollider>(); c.size = new Vector3(4.4f, 4f, 0.5f); c.center = Vector3.up * 2f; root.AddComponent<NavMeshModifier>().ignoreFromBuild = true; var o = root.AddComponent<NavMeshObstacle>(); o.carving = true; o.size = new Vector3(4.6f, 3f, 0.8f); o.center = Vector3.up * 1.5f; var g = root.AddComponent<Gate>(); g.Bars = bars.transform; var gm = Glow("SealLamp", null, Color.white, false); var lamps = new List<Renderer>();
            foreach (var s in new[] { -1, 1 }) { var l = new Mesher(); l.Prism(Vector3.zero, 0.02f, 0.24f, 0.28f, 4); l.Prism(Vector3.up * 0.28f, 0.24f, 0.02f, 0.28f, 4); lamps.Add(Part(l, gm, "Seal lamp", root.transform, new Vector3(s * 1.1f, 3.75f, -0.8f)).GetComponent<Renderer>()); } g.Lamps = lamps.ToArray(); return g;
        }
    }
}
