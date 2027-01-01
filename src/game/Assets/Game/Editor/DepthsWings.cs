using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Four side wings per floor: the catacombs, the great nave, the gaol and the brood pit. Optional rooms: no seal hangs on them, but the most monsters and good chests do.
    /// Every wing keeps a free cross through its middle, so a door can be cut into any side.
    /// </summary>
    public static partial class CryptBuilder
    {
        /// <summary>First floor: catacombs behind the library, the nave behind them; the gaol east of the ossuary; the brood pit behind the forge.</summary>
        static Rect[] WingsOne()
        {
            var g = RR(-54, -26, -26, -4); var n = RR(-54, -26, 6, 32); var i = RR(26, 52, -93, -70); var k = RR(64, 90, -52, -28); Stones(out var sF, out var sW, out var gF, out var gW, out var kF, out var kW);
            Corridor(RR(-48.2f, -43.8f, -34, -26), true, sF, sW); Hall(new Vector3(-43.9f, 0, -30)); Catacombs(g, sF, sW, new[] { new Door('S', -46), new Door('N', -40) });
            Corridor(RR(-42.2f, -37.8f, -4, 6), true, sF, sW); Hall(new Vector3(-37.9f, 0, 1)); Nave(n, sF, sW, new[] { new Door('S', -40) });
            Corridor(RR(14, 26, -83.2f, -78.8f), false, gF, gW); Hall(new Vector3(20, 0, -78.9f)); Gaol(i, gF, gW, new[] { new Door('W', -81) });
            Corridor(RR(52, 64, -41.2f, -36.8f), false, kF, kW); Hall(new Vector3(58, 0, -36.9f)); Brood(k, kF, kW, new[] { new Door('W', -39) });
            return new[] { g, n, i, k };
        }

        /// <summary>Second floor: catacombs and nave north of the library, the gaol east of the forge, the brood pit behind the hall of arms.</summary>
        static Rect[] WingsTwo()
        {
            var g = RR(-61, -33, -4, 18); var n = RR(-61, -33, 28, 54); var i = RR(40, 66, -97, -74); var k = RR(66, 92, -58, -34); Stones(out var sF, out var sW, out var gF, out var gW, out var kF, out var kW);
            Corridor(RR(-49.7f, -45.3f, -14, -4), true, sF, sW); Hall(new Vector3(-45.4f, 0, -9)); Catacombs(g, sF, sW, new[] { new Door('S', -47.5f), new Door('N', -47) });
            Corridor(RR(-49.2f, -44.8f, 18, 28), true, sF, sW); Hall(new Vector3(-44.9f, 0, 23)); Nave(n, sF, sW, new[] { new Door('S', -47) });
            Corridor(RR(28, 40, -87.2f, -82.8f), false, gF, gW); Hall(new Vector3(34, 0, -82.9f)); Gaol(i, gF, gW, new[] { new Door('W', -85) });
            Corridor(RR(54, 66, -48.2f, -43.8f), false, kF, kW); Hall(new Vector3(60, 0, -43.9f)); Brood(k, kF, kW, new[] { new Door('W', -46) });
            return new[] { g, n, i, k };
        }

        static Material _naveF, _pew;
        static void Stones(out Material sF, out Material sW, out Material gF, out Material gW, out Material kF, out Material kW)
        {
            sF = Stone("CatacombFloor", "PavingStones149", new Color(0.36f, 0.34f, 0.31f), 2.6f, 0.4f); _naveF = Stone("NaveFloor", "PavingStones138", new Color(0.4f, 0.37f, 0.35f), 5.5f, 0.55f); _pew = Carve("LibraryPew", "Planks037A", new Color(0.4f, 0.27f, 0.17f), 1.6f, 0.4f); sW = Stone("CatacombWall", "Bricks089", new Color(0.5f, 0.46f, 0.4f), 3.5f, 0.3f);
            gF = Stone("GaolFloor", "PavingStones119", new Color(0.47f, 0.48f, 0.5f), 3.5f, 0.7f); gW = Stone("GaolWall", "Bricks105", new Color(0.42f, 0.42f, 0.44f), 3.5f, 0.45f);
            kF = Stone("BroodFloor", "PavingStones005", new Color(0.42f, 0.46f, 0.38f), 3.5f, 0.8f); kW = Stone("BroodWall", "Rock064", new Color(0.4f, 0.42f, 0.35f), 4f, 0.6f);
        }

        /// <summary>What lies outside the walls: a dark cavern floor nine metres down with rock spires and a few lost fires, so the halls stand somewhere.</summary>
        static void Cavern()
        {
            var rock = Carve("CavernFloor", "Rocks011", new Color(0.3f, 0.3f, 0.33f), 7f, 0.3f); var all = _map.Floors; float x0 = all.Min(f => f.xMin) - 45, x1 = all.Max(f => f.xMax) + 45, z0 = all.Min(f => f.yMin) - 45, z1 = all.Max(f => f.yMax) + 45; const float Deep = -9f; var g = new Mesher(); const float cell = 6f;
            float H(float x, float z) => Deep + (Mathf.PerlinNoise(x * 0.045f + 50, z * 0.045f + 50) - 0.5f) * 3.4f + (Mathf.PerlinNoise(x * 0.17f + 9, z * 0.17f + 9) - 0.5f) * 1.1f; Vector3 P(float x, float z) => new Vector3(x, H(x, z), z);
            for (float x = x0; x < x1; x += cell) for (float z = z0; z < z1; z += cell) g.Quad(P(x, z), P(x, z + cell), P(x + cell, z + cell), P(x + cell, z), Vector3.up); var fr = g.Save(_lv, "Cavern floor", rock); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var spires = new Mesher(); int made = 0; for (int i = 0; i < 2600 && made < 260; i++)
            {
                float x = R(x0, x1), z = R(z0, z1), h = R(2.5f, 7.5f), w = h * R(0.22f, 0.4f); if (all.Any(f => RR(f.xMin - w - 2, f.xMax + w + 2, f.yMin - w - 2, f.yMax + w + 2).Contains(new Vector2(x, z)))) continue; made++; var at = new Vector3(x, H(x, z) - 0.4f, z);
                spires.Prism(at, w, w * 0.62f, h * 0.45f, 7); spires.Prism(at + Vector3.up * h * 0.45f + new Vector3(R(-0.1f, 0.1f), 0, R(-0.1f, 0.1f)), w * 0.6f, w * 0.3f, h * 0.35f, 6); spires.Prism(at + Vector3.up * h * 0.8f, w * 0.29f, 0.03f, h * 0.3f, 5); for (int k = 0; k < 3; k++) spires.Block(at + new Vector3(R(-1, 1) * w * 1.5f, 0.5f, R(-1, 1) * w * 1.5f), Vector3.one * R(0.5f, 1.3f), 0.2f, Quaternion.Euler(R(0, 90), R(0, 90), 0));
            }
            spires.Save(_lv, "Cavern spires", rock);
        }

        static void Later(RoomZone z, string id, int count, float x, float zz, float spread) => z.Later.Add(new RoomZone.Pack { Id = id, Count = count, At = new Vector3(x, 0, zz), Spread = spread });

        /// <summary>A baked thing from Resources/Props (tools/blender/objects.py) with a solid box.</summary>
        static GameObject Thing(string id, Vector3 at, float yaw, float size = 1f, bool solid = true)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Resources/Props/{id}.prefab"); if (p == null) { Debug.LogWarning("[wings] no thing " + id); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.name = id; g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(at, Quaternion.identity); g.transform.localScale *= size; var b = Measure(g); g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (solid && g.GetComponentInChildren<Collider>() == null) { var c = g.AddComponent<BoxCollider>(); var s = g.transform.lossyScale; c.center = new Vector3((b.center.x - at.x) / s.x, (b.center.y - at.y) / s.y, (b.center.z - at.z) / s.z); c.size = new Vector3(b.size.x * 0.85f / s.x, b.size.y / s.y, b.size.z * 0.85f / s.z); }
            foreach (var l in g.GetComponentsInChildren<Light>()) l.shadows = LightShadows.None; return g;
        }

        /// <summary>Low burial walls with niches make four chambers around a free cross; the coffins open.</summary>
        static void Catacombs(Rect r, Material f, Material w, Door[] doors)
        {
            Shell("Catacombs", r, f, w, doors); float cx = r.center.x, cz = r.center.y; var z = Zone("The Catacombs", r, new Color(0.2f, 0.19f, 0.17f), new Color(0.018f, 0.015f, 0.012f), 0.7f);
            var low = new Mesher();
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 })
            {
                // the chamber wall: an L with a gap, 1.5 m high, so the camera sees over it
                float x = cx + sx * 7.5f, zz = cz + sz * 3.4f;
                foreach (var (at, size) in new[] { (new Vector3(x + sx * 2.2f, 0.75f, zz), new Vector3(5.2f, 1.5f, 0.8f)), (new Vector3(cx + sx * 4.7f, 0.75f, cz + sz * 7.6f), new Vector3(0.8f, 1.5f, 3.2f)) })
                {
                    low.Block(at, size, 0.05f); _trim.Block(new Vector3(at.x, 1.55f, at.z), new Vector3(size.x + 0.2f, 0.16f, size.z + 0.2f), 0.04f); _trim.Block(new Vector3(at.x, 0.12f, at.z), new Vector3(size.x + 0.16f, 0.24f, size.z + 0.16f), 0.04f); Solid(_lv, "Burial wall", at, size + Vector3.up);
                }
                Coffin(new Vector3(cx + sx * 7.6f, 0, cz + sz * 6.2f), sx * sz > 0 ? 90 : 0, sx > 0 ? "thrall" : "husk"); Coffin(new Vector3(cx + sx * 11.4f, 0, cz + sz * 7.4f), 0, sz > 0 ? "archer" : "thrall");
                Thing(sx > 0 ? "crypt_gravestone_cross" : "crypt_gravestone_round", new Vector3(cx + sx * 11.9f, 0, cz + sz * 1.6f), sx > 0 ? 270 : 90); Vase(new Vector3(cx + sx * 5.8f, 0, cz + sz * 4.6f)); Torch(_lv, _trim, new Vector3(cx + sx * 4.7f, 1.9f, cz + sz * 5.8f));
            }
            low.Save(_lv, "Burial walls", w); Thing("crypt_bone_pile", new Vector3(cx + 2.9f, 0, cz + 8.6f), 30); Thing("crypt_tomb_knight", new Vector3(cx - 2.6f, 0, cz + 8.8f), 180); Thing("crypt_skull_totem", new Vector3(cx + 12.2f, 0, cz + 9.4f), 215); Lamp(new Vector3(cx, 3.1f, cz)); Rats(r, 4);
            Pack(z, "thrall", 6, cx - 8, cz, 2f); Pack(z, "bone_crawler", 5, cx + 8, cz, 1.8f); Pack(z, "archer", 2, cx, cz + 7.5f, 1.5f); Pack(z, "husk", 1, cx, cz, 0, true); Later(z, "thrall", 5, cx - 9, cz + 6.5f, 1.5f); Later(z, "husk", 3, cx + 9, cz - 6.5f, 1.5f);
            Chest(new Vector3(cx + 11.6f, 0, cz - 9.3f), 0, false);
        }

        /// <summary>The nave: two rows of columns, broken pews, an altar with a statue; a knightly guard stands before it.</summary>
        static void Nave(Rect r, Material f, Material w, Door[] doors)
        {
            Shell("Nave", r, _naveF, w, doors); float cx = r.center.x, cz = r.center.y; var z = Zone("The Great Nave", r, new Color(0.24f, 0.21f, 0.2f), new Color(0.02f, 0.016f, 0.014f), 0.85f);
            foreach (var sx in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++) { var at = new Vector3(cx + sx * 6.2f, 0, cz - 8.4f + i * 5.2f); Column(at, 4.8f, w); if (i % 2 == 1) Torch(_lv, _trim, at + new Vector3(0, 2.4f, -0.75f)); }
                for (int i = 0; i < 3; i++) if (!(sx < 0 && i == 1)) { var at = new Vector3(cx + sx * 9.6f, 0.28f, cz - 7f + i * 5f); Block(at, new Vector3(4.2f, 0.12f, 0.6f), _pew, "Pew"); Block(at + new Vector3(0, 0.35f, -0.3f), new Vector3(4.2f, 0.6f, 0.1f), _pew, "Pew back"); foreach (var e in new[] { -1.9f, 1.9f }) Block(at + new Vector3(e, -0.12f, 0), new Vector3(0.14f, 0.3f, 0.6f), _pew, "Pew foot"); }
                Prop(_lv, "wooden_candlestick", new Vector3(cx + sx * 2.9f, 0, cz + 9.2f), 0, 1.3f, false); Point(_lv, "Altar candles", new Vector3(cx + sx * 2.9f, 1.6f, cz + 9.2f), new Color(1f, 0.62f, 0.3f), 6f, 7f, false, 0.2f); Thing("crypt_gargoyle", new Vector3(cx + sx * 11.6f, 0, cz + 11f), sx > 0 ? 215 : 145);
            }
            for (int i = 0; i < 3; i++) Block(new Vector3(cx, 0.1f + i * 0.14f, cz + 10.6f + i * 0.35f), new Vector3(8f - i * 1.1f, 0.2f, 4f - i * 0.7f), _trimM, "Altar step");
            Prop(_lv, "gothic_statue", new Vector3(cx, 0.48f, cz + 11.5f), 180, 3.4f, true); Block(new Vector3(cx, 0.95f, cz + 9.9f), new Vector3(2.6f, 0.9f, 0.9f), _trimM, "Altar"); Candle(new Vector3(cx - 0.8f, 1.4f, cz + 9.9f)); Candle(new Vector3(cx + 0.8f, 1.4f, cz + 9.9f));
            foreach (var sx in new[] { -1, 1 }) { Thing("crypt_shrine_window", new Vector3(cx + sx * 9.4f, 0, r.yMax - 0.9f), 180, 1.15f); Thing("crypt_tomb_knight", new Vector3(cx + sx * 12f, 0, cz + 3.4f), 0); Thing("crypt_broken_statue", new Vector3(cx + sx * 12.2f, 0, cz - 10.4f), sx > 0 ? 300 : 60); }
            Lamp(new Vector3(cx, 3.2f, cz - 3)); Lamp(new Vector3(cx, 3.2f, cz + 4));
            Pack(z, "flayed_one", 1, cx, cz + 6, 0, true); Pack(z, "thrall", 7, cx, cz, 3.2f); Pack(z, "archer", 3, cx + 9.5f, cz + 7.5f, 1.4f); Pack(z, "husk", 4, cx - 9.5f, cz, 1.8f); Later(z, "ember_wraith", 3, cx, cz + 3, 3f); Later(z, "husk", 4, cx, cz - 6, 2.4f);
            Chest(new Vector3(cx + 7.6f, 0, cz + 11.2f), 180, true); Chest(new Vector3(cx - 7.6f, 0, cz + 11.2f), 180, false);
        }

        /// <summary>Barred cells along two walls, some of them broken open; a torture floor with spikes in the middle.</summary>
        static void Gaol(Rect r, Material f, Material w, Door[] doors)
        {
            Shell("Gaol", r, f, w, doors); float cx = r.center.x, cz = r.center.y; var z = Zone("The Sunken Gaol", r, new Color(0.16f, 0.18f, 0.22f), new Color(0.012f, 0.014f, 0.018f), 0.65f); var bars = new Mesher(); var low = new Mesher();
            foreach (var sz in new[] { -1, 1 })
            {
                float back = sz > 0 ? r.yMax : r.yMin, front = back - sz * 4.6f;
                for (int c = 0; c < 4; c++)
                {
                    float x0 = r.xMin + 2f + c * 5.6f, x1 = x0 + 5.6f; if (c > 0) { var at = new Vector3(x0, 0.7f, back - sz * 2.3f); low.Block(at, new Vector3(0.55f, 1.4f, 4.6f), 0.05f); _trim.Block(at + Vector3.up * 0.75f, new Vector3(0.75f, 0.14f, 4.7f), 0.03f); Solid(_lv, "Cell wall", at, new Vector3(0.55f, 2f, 4.6f)); }
                    bool open = (c + (sz > 0 ? 1 : 0)) % 2 == 0;   // every second cell stands open
                    for (float x = x0 + 0.35f; x < x1 - 0.1f; x += 0.38f) { float u = (x - x0) / 5.6f; if (open && u > 0.28f && u < 0.75f) continue; bars.Block(new Vector3(x, 1.1f, front), new Vector3(0.07f, 2.2f, 0.07f), 0.01f); }
                    foreach (var y in new[] { 0.35f, 1.9f }) { if (!open) bars.Block(new Vector3((x0 + x1) / 2, y, front), new Vector3(5.6f, 0.09f, 0.1f), 0.01f); else { bars.Block(new Vector3(x0 + 0.8f, y, front), new Vector3(1.5f, 0.09f, 0.1f), 0.01f); bars.Block(new Vector3(x1 - 0.7f, y, front), new Vector3(1.4f, 0.09f, 0.1f), 0.01f); } }
                    if (open) { Solid(_lv, "Bars", new Vector3(x0 + 0.8f, 1.2f, front), new Vector3(1.6f, 2.4f, 0.25f)); Solid(_lv, "Bars", new Vector3(x1 - 0.7f, 1.2f, front), new Vector3(1.4f, 2.4f, 0.25f)); } else Solid(_lv, "Bars", new Vector3((x0 + x1) / 2, 1.2f, front), new Vector3(5.6f, 2.4f, 0.25f));
                    float mx = (x0 + x1) / 2, mz = back - sz * 1.4f; if (!open) Thing(c % 2 == 0 ? "crypt_bone_pile" : "crypt_open_coffin", new Vector3(mx, 0, mz - sz * 0.7f), sz > 0 ? 180 : 0); else { Block(new Vector3(mx - 1.6f, 0.35f, mz), new Vector3(1f, 0.14f, 2.1f), _pew, "Bunk"); Loose("wooden_bucket_01", new Vector3(mx + 1.5f, 0, mz), 0.42f, 4f); }
                }
            }
            bars.Save(_lv, "Cell bars", _iron); low.Save(_lv, "Cell walls", w);
            foreach (var (x, zz, ph) in new[] { (cx - 3.4f, cz, 0f), (cx + 3.4f, cz, 0.5f) }) Spikes(new Vector3(x, 0, zz), ph); Thing("crypt_weapon_rack", new Vector3(r.xMax - 1f, 0, cz - 0.0f + 6.0f), 270); Thing("crypt_iron_maiden", new Vector3(r.xMax - 1.6f, 0, cz + 3.6f), 270); Thing("crypt_hanging_cage", new Vector3(r.xMax - 2f, 0, cz - 3.4f), 270); Prop(_lv, "WoodenTable_01", new Vector3(cx + 8, 0, cz), 90, 0.85f, true); Candle(new Vector3(cx + 8, 0.85f, cz)); Barrel(new Vector3(cx - 8.4f, 0, cz + 4.4f), true);
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Torch(_lv, _trim, new Vector3(cx + sx * 5.4f, 1.8f, cz + sz * (r.height / 2 - 5.1f))); Lamp(new Vector3(cx, 3.1f, cz)); Rats(r, 5);
            Pack(z, "ghoul", 4, cx + 3, cz - 3, 1.8f); Pack(z, "husk", 4, cx + 5, cz + 3, 1.8f); Pack(z, "imp", 4, cx - 5, cz - 3.4f, 1.4f); Pack(z, "cyclops", 1, cx + 8.4f, cz + 3f, 0, true); Later(z, "ghoul", 4, cx - 4, cz + 3, 1.8f); Later(z, "thrall", 5, cx + 3, cz - 2, 2.2f);
            Chest(new Vector3(r.xMin + 4.8f, 0, r.yMin + 1.2f), 0, false); Chest(new Vector3(r.xMax - 1.7f, 0, cz), 270, true);
        }

        /// <summary>A nest: four pits, roots and mushrooms, eggs that crawl; the troll mother sleeps at the far end.</summary>
        static void Brood(Rect r, Material f, Material w, Door[] doors)
        {
            float cx = r.center.x, cz = r.center.y; var holes = new[] { RR(cx - 9, cx - 4, cz + 3.4f, cz + 8), RR(cx + 3, cx + 8, cz + 3.8f, cz + 8.4f), RR(cx - 8, cx - 3, cz - 8.4f, cz - 3.8f), RR(cx + 4, cx + 9, cz - 8, cz - 3.4f) }; Shell("Brood", r, f, w, doors, holes);
            var z = Zone("The Brood Pit", r, new Color(0.15f, 0.21f, 0.14f), new Color(0.012f, 0.02f, 0.011f), 0.65f); foreach (var h in holes) Abyss(h, new Color(0.45f, 0.8f, 0.2f));
            foreach (var (x, zz, y, s) in new[] { (-11.4f, 10.4f, 20f, 1.7f), (11.2f, 10.6f, 140f, 1.9f), (11.4f, -10.4f, 250f, 1.6f), (-11.2f, -10.4f, 300f, 1.5f), (0.2f, 10.6f, 80f, 1.4f) }) Prop(_lv, "root_cluster_01", new Vector3(cx + x, 0, cz + zz), y, s, false);
            foreach (var (id, x, zz) in new[] { ("elder_glow_mushrooms", -1.4f, 10.4f), ("elder_giant_mushroom", 11.2f, 4.6f), ("elder_glow_mushrooms", 11.6f, -4.4f), ("elder_man_trap", -11.4f, -7f), ("elder_glow_flower", -11.4f, 7f) }) Thing(id, new Vector3(cx + x, 0, cz + zz), R(0, 360));
            var silk = Lit("BroodSilk", new Color(0.72f, 0.72f, 0.64f), 0.55f); var eggs = new Mesher();   // the clutches: soft white eggs in heaps
            foreach (var (x, zz) in new[] { (-10.6f, 1.9f), (0f, 6f), (0.4f, -6.2f), (10.8f, -1.8f), (9.6f, 9.6f), (2.4f, 10.8f) }) for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = 0.16f + i * 0.075f, q = R(0.16f, 0.27f); var at = new Vector3(cx + x + Mathf.Cos(a) * d, 0, cz + zz + Mathf.Sin(a) * d); eggs.Prism(at, q * 0.55f, q, q * 0.8f, 9); eggs.Prism(at + Vector3.up * q * 0.8f, q, q * 0.75f, q * 0.75f, 9); eggs.Prism(at + Vector3.up * q * 1.55f, q * 0.75f, 0.02f, q * 0.45f, 9); }
            eggs.Save(_lv, "Eggs", silk);
            foreach (var at in new[] { new Vector3(cx - 6f, 2.5f, r.yMax - 0.9f), new Vector3(cx + 5.4f, 2.5f, r.yMax - 0.9f), new Vector3(r.xMax - 0.9f, 2.5f, cz) }) Torch(_lv, _trim, at); Rats(r, 4);
            Pack(z, "bone_crawler", 7, cx, cz, 2.2f); Pack(z, "mire_lurker", 4, cx - 1, cz + 9, 1.4f); Pack(z, "watcher", 3, cx + 9.4f, cz, 1.6f); Pack(z, "bog_troll", 1, cx + 6f, cz, 0, true); Later(z, "bone_crawler", 7, cx, cz, 2.4f); Later(z, "mire_lurker", 3, cx - 1, cz - 9, 1.4f);
            Chest(new Vector3(r.xMax - 1.6f, 0, cz + 1.8f), 270, true); Chest(new Vector3(cx, 0, r.yMin + 1.6f), 0, false);
        }
    }
}
