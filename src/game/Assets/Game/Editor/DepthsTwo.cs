using System.Linq;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>The second floor plan (even floors): a bone gallery with a bridge over the abyss, library in the north, forge in the south, and a hall of arms before the vault.</summary>
    public static partial class CryptBuilder
    {
        static Rect[] RoomsTwo(Material water, Material lava, Material aF, Material aW)
        {
            Corridor(RR(-40.8f, -36.4f, -72, -62), true, aF, aW); Hall(new Vector3(-36.5f, 0, -67));

            // ---------------------------------------------------------------- B: gallery; the short way east is a bridge
            var bF = Stone("OssuaryFloor", "PavingStones149", new Color(0.55f, 0.55f, 0.55f), 3.5f, 0.6f); var bW = Stone("OssuaryWall", "Bricks113B", new Color(0.5f, 0.48f, 0.45f), 3.5f, 0.35f);
            var B = RR(-54, -20, -62, -46); var h1 = RR(-34, -25, -60, -55.7f); var h2 = RR(-34, -25, -52.3f, -48); Shell("Gallery", B, bF, bW, new[] { new Door('S', -38.6f), new Door('N', -46), new Door('E', -54) }, h1, h2);
            var zb = Zone("Ossuary Hall", B, new Color(0.15f, 0.18f, 0.2f), new Color(0.01f, 0.015f, 0.017f), 0.75f); Abyss(h1, new Color(0.25f, 0.6f, 0.5f)); Abyss(h2, new Color(0.25f, 0.6f, 0.5f));
            Pack(zb, "thrall", 4, -48, -56, 2f); Pack(zb, "archer", 2, -22.4f, -54, 1.5f); Pack(zb, "bone_crawler", 4, -39, -50, 1.6f);
            foreach (var (x, y) in new[] { (-52.4f, 90f), (-49.6f, 90f) }) Coffin(new Vector3(x, 0, -48.6f), y, x < -51 ? "husk" : "thrall"); Coffin(new Vector3(-51.5f, 0, -60.3f), 0, "thrall"); Coffin(new Vector3(-46.5f, 0, -60.3f), 0, "husk");
            foreach (var (x, z) in new[] { (-50f, -54f), (-42.5f, -54f), (-35.4f, -47.6f), (-23.6f, -60.4f) }) { Column(new Vector3(x, 0, z), 4.8f, bW); Torch(_lv, _trim, new Vector3(x, 2.4f, z - 0.75f)); }
            foreach (var (x, z) in new[] { (-21.2f, -47.3f), (-22.4f, -47.1f), (-53f, -57.4f), (-35.6f, -61f) }) Vase(new Vector3(x, 0, z)); Barrel(new Vector3(-36, 0, -58), true); Barrel(new Vector3(-22, 0, -49), true); Rats(B, 3);

            // ---------------------------------------------------------------- D: library, shelves in rings around the reader
            Corridor(RR(-48.2f, -43.8f, -46, -38), true, bF, bW); Hall(new Vector3(-43.9f, 0, -42));
            var dF = Stone("LibraryFloor", "Planks037A", new Color(0.42f, 0.34f, 0.28f), 3f, 0.35f); var dW = Stone("LibraryWall", "Bricks111B", new Color(0.42f, 0.35f, 0.32f), 3.5f, 0.3f);
            var D = RR(-58, -34, -38, -14); Shell("Library", D, dF, dW, new[] { new Door('S', -46), new Door('N', -47.5f) }); var zd = Zone("The Burnt Library", D, new Color(0.34f, 0.26f, 0.2f), new Color(0.03f, 0.02f, 0.014f), 0.7f, true);
            Pack(zd, "tome_horror", 1, -46, -22, 0, true, true); Pack(zd, "archer", 2, -53, -18, 1.5f); Pack(zd, "imp", 4, -39, -30, 1.8f); Pack(zd, "husk", 4, -53, -32, 1.8f); Later(zd, "imp", 5, -46, -31, 2f);
            foreach (var (x, z, y) in new[] { (-51f, -28f, 0f), (-41f, -28f, 0f), (-54f, -24f, 90f), (-38f, -24f, 90f), (-51f, -18.5f, 0f), (-41f, -18.5f, 0f), (-54.5f, -34.5f, 0f), (-38.5f, -34.5f, 0f) }) Shelf(new Vector3(x, 0, z), y);
            for (int i = 0; i < 6; i++) if (i != 2) Prop(_lv, "wooden_bookshelf_worn", new Vector3(-55.5f + i * 4f, 0, -14.45f), 180, 2.5f, true);
            Prop(_lv, "WoodenTable_01", new Vector3(-46, 0, -18), 80, 0.85f, true); Candle(new Vector3(-46, 0.85f, -18)); for (int i = 0; i < 10; i++) Loose("book_encyclopedia_set_01", new Vector3(R(-56, -36), 0.05f, R(-36, -16)), 0.24f, 2f); Loose("WoodenChair_01", new Vector3(-44.3f, 0, -18.6f), 0.95f, 7f);
            Lamp(new Vector3(-46, 3.1f, -26)); foreach (var at in new[] { new Vector3(-34.9f, 2.4f, -31), new Vector3(-34.9f, 2.4f, -19), new Vector3(-41.4f, 2.5f, -14.9f) }) Torch(_lv, _trim, at); Chest(new Vector3(-56.4f, 0, -16.2f), 135, false);

            // ---------------------------------------------------------------- C: cistern with a chasm in the middle
            var cF = Stone("CisternFloor", "PavingStones005", new Color(0.5f, 0.56f, 0.56f), 3.5f, 0.9f); var cW = Stone("CisternWall", "Bricks096", new Color(0.42f, 0.48f, 0.47f), 3.5f, 0.7f);
            Corridor(RR(-20, -12, -56.2f, -51.8f), false, cF, cW); Hall(new Vector3(-16, 0, -51.9f));
            var C = RR(-12, 20, -66, -32); var p1 = RR(-9, 3, -64, -58.5f); var p2 = RR(-9.5f, -3.5f, -48, -35); var p3 = RR(4, 16, -42, -35); var gap = RR(4.5f, 10.5f, -57, -48);
            Shell("Cistern", C, cF, cW, new[] { new Door('W', -54), new Door('S', 14), new Door('E', -46), new Door('N', 0) }, p1, p2, p3, gap); foreach (var p in new[] { p1, p2, p3 }) Pool(p, cF, water); Abyss(gap, new Color(0.2f, 0.5f, 0.6f));
            var zc = Zone("The Flooded Cistern", C, new Color(0.13f, 0.22f, 0.25f), new Color(0.01f, 0.022f, 0.026f), 0.8f);
            Pack(zc, "bog_troll", 1, -6.5f, -42, 0); Pack(zc, "mire_lurker", 3, 10, -38.5f, 1.8f); Pack(zc, "watcher", 2, 15, -53, 1.5f); Pack(zc, "bone_crawler", 5, 7, -61, 1.4f); Pack(zc, "thrall", 4, 0, -45, 1.8f); Later(zc, "mire_lurker", 4, 0, -53, 2f);
            foreach (var p in new[] { p1, p2, p3 }) { Column(new Vector3(p.center.x, -0.35f, p.center.y), 5f, cW); for (int i = 0; i < 2; i++) { var fb = Barrel(new Vector3(R(p.xMin + 1, p.xMax - 1), 0.1f, p.yMin + 1.2f + i * (p.height - 2.4f)), false); fb.AddComponent<Buoyant>(); } }
            foreach (var (x, z) in new[] { (3.4f, -58.1f), (11.6f, -58.1f), (3.4f, -46.9f), (11.6f, -46.9f) }) { Column(new Vector3(x, 0, z), 3.2f, cW); Torch(_lv, _trim, new Vector3(x, 2.1f, z - 0.75f)); }
            foreach (var at in new[] { new Vector3(19.1f, 2.5f, -60), new Vector3(19.1f, 2.5f, -38), new Vector3(-6.5f, 2.5f, -32.9f), new Vector3(10, 2.5f, -32.9f) }) Torch(_lv, _trim, at);
            for (int i = 0; i < 9; i++) { var p = new[] { p1, p2, p3 }[i % 3]; Prop(_lv, i % 3 == 0 ? "rock_moss_set_02" : "fern_02", new Vector3(i % 2 == 0 ? p.xMin - 0.5f : p.xMax + 0.4f, 0, R(p.yMin, p.yMax)), R(0, 360), R(0.4f, 0.7f), false); } Rats(C, 3);

            // ---------------------------------------------------------------- E: forge in the south, a road between two lava rivers
            var eF = Stone("ForgeFloor", "PavingStones049", new Color(0.45f, 0.42f, 0.41f), 3.5f, 0.4f); var eW = Stone("ForgeWall", "Rock061", new Color(0.42f, 0.36f, 0.34f), 4f, 0.35f);
            Corridor(RR(11.8f, 16.2f, -76, -66), true, cF, cW); Hall(new Vector3(16.1f, 0, -71)); var E = RR(0, 28, -100, -76); var l1 = RR(4, 7.5f, -96, -81); var l2 = RR(20.5f, 24, -96, -81); var l3 = RR(11, 17, -97.5f, -95);
            Shell("Forge", E, eF, eW, new[] { new Door('N', 14), new Door('E', -85) }, l1, l2, l3); foreach (var l in new[] { l1, l2, l3 }) Lava(l, lava); var ze = Zone("The Drowned Forge", E, new Color(0.24f, 0.13f, 0.1f), new Color(0.03f, 0.012f, 0.007f), 0.4f, true);
            Pack(ze, "cyclops", 1, 14, -90, 0, true, true); Pack(ze, "ember_wraith", 2, 26, -90, 1.2f); Pack(ze, "imp", 4, 10, -84, 1.6f); Pack(ze, "ash_cinder", 4, 2, -88, 1.2f); Pack(ze, "husk", 3, 18, -84, 1.3f); Later(ze, "imp", 5, 14, -84, 1.8f);
            foreach (var (z, ph) in new[] { (-80.4f, 0f), (-89.8f, 0.35f), (-95f, 0.7f) }) Jet(new Vector3(27.6f, 0.75f, z), -90, ph); foreach (var (z, ph) in new[] { (-85f, 0.2f), (-92f, 0.6f) }) Jet(new Vector3(0.5f, 0.75f, z), 90, ph);
            Block(new Vector3(18, 0.55f, -80.5f), new Vector3(1.5f, 1.1f, 0.8f), _iron, "Anvil"); Block(new Vector3(18, 1.2f, -80.5f), new Vector3(2f, 0.25f, 0.7f), _iron, "Anvil top"); foreach (var (x, z) in new[] { (9.4f, -98f), (18.6f, -98.2f), (2f, -78f), (26f, -78f) }) Barrel(new Vector3(x, 0, z), true);
            foreach (var x in new[] { 6f, 22f }) Torch(_lv, _trim, new Vector3(x, 2.5f, -76.9f)); Loose("brass_pot_01", new Vector3(16.2f, 0, -79.4f), 0.5f, 9f); Chest(new Vector3(26.4f, 0, -98.2f), 315, false);

            // ---------------------------------------------------------------- hall of arms, then blades, then the vault
            Corridor(RR(20, 32, -48.2f, -43.8f), false, cF, cW); Hall(new Vector3(26, 0, -43.9f)); foreach (var (x, z, ph) in new[] { (24f, -45f, 0f), (24f, -47f, 0.5f), (28f, -45f, 0.5f), (28f, -47f, 0f) }) Spikes(new Vector3(x, 0, z), ph);
            var fF = Stone("VaultFloor", "Marble006", new Color(0.6f, 0.57f, 0.5f), 3f, 0.42f); var fW = Stone("VaultWall", "Bricks108B", new Color(0.47f, 0.42f, 0.34f), 3.5f, 0.45f);
            var H = RR(32, 54, -56, -36); Shell("Arms", H, bF, fW, new[] { new Door('W', -46), new Door('N', 43), new Door('E', -46) }); var zh = Zone("The Hall of Arms", H, new Color(0.2f, 0.19f, 0.2f), new Color(0.014f, 0.014f, 0.018f), 0.75f);
            Pack(zh, "husk", 4, 43, -46, 2.6f); Pack(zh, "flayed_one", 1, 50, -52, 0, true); Pack(zh, "archer", 3, 50, -39, 1.4f); Pack(zh, "thrall", 4, 36, -53, 1.4f); Later(zh, "husk", 4, 43, -42, 2f); foreach (var (x, z) in new[] { (38f, -51f), (48f, -51f), (38f, -41f), (48f, -41f) }) { Column(new Vector3(x, 0, z), 4.8f, fW); Torch(_lv, _trim, new Vector3(x, 2.4f, z - 0.75f)); }
            foreach (var x in new[] { 35f, 51f }) { Block(new Vector3(x, 0.4f, -37.6f), new Vector3(1.5f, 0.8f, 1.3f), _trimM, "Plinth"); Prop(_lv, "horse_statue_01", new Vector3(x, 0.8f, -37.6f), 180, 1.7f, false); } Thing("crypt_weapon_rack", new Vector3(37.4f, 0, -37f), 180); Thing("crypt_weapon_rack", new Vector3(48.6f, 0, -37f), 180); Thing("crypt_broken_statue", new Vector3(52.4f, 0, -54.4f), 315); Crate(new Vector3(33.2f, 0, -54.8f), 0.8f); Crate(new Vector3(34.2f, 0, -54.6f), 0.6f); Barrel(new Vector3(52.8f, 0, -50.4f), true); Lamp(new Vector3(43, 3.1f, -46));
            Corridor(RR(40.8f, 45.2f, -36, -24), true, bF, fW); for (int i = 0; i < 3; i++) Blade(new Vector3(43, 0, -33.2f + i * 3.2f), i * 0.33f);
            var F = RR(33, 53, -24, -6); Shell("Vault", F, fF, fW, new[] { new Door('S', 43) }); var zf = Zone("The King's Vault", F, new Color(0.24f, 0.21f, 0.14f), new Color(0.02f, 0.017f, 0.01f), 0.8f);
            Pack(zf, "flayed_one", 1, 43, -12, 0, true); Pack(zf, "thrall", 6, 43, -17, 3f); Later(zf, "archer", 3, 43, -12, 2f); foreach (var (x, z, ph) in new[] { (41.6f, -20f, 0f), (44.4f, -20f, 0.5f), (38f, -14f, 0.25f), (48f, -14f, 0.75f) }) Spikes(new Vector3(x, 0, z), ph);
            Chest(new Vector3(43, 0, -8), 180, true); Chest(new Vector3(36, 0, -8.2f), 160, false); Chest(new Vector3(50, 0, -8.2f), 200, false); foreach (var (x, z) in new[] { (34.4f, -22.6f), (51.6f, -22.4f), (52f, -13f), (34f, -12f) }) Vase(new Vector3(x, 0, z));
            foreach (var x in new[] { 38.5f, 47.5f }) Torch(_lv, _trim, new Vector3(x, 2.5f, -6.9f)); Torch(_lv, _trim, new Vector3(52.1f, 2.5f, -19)); Lamp(new Vector3(43, 3.2f, -14));
            _crossF = cF; _crossW = cW; return new[] { B, C, D, E, F, H }.Concat(WingsTwo()).ToArray();
        }
    }
}
