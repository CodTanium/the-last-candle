using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The farmland on the right side of the village map: a bridge of rock, the great barn (threshing, mill stones, seeds), the kitchen house (oven, hearth, still, the room to let), the windmill, the moon house, thirteen beds, the common wheat field and a pasture.
    /// Everything in plan coordinates (screen right, screen up). Models: tools/blender/farm.py. Rules: Core/Farming.cs. docs/FARMING.md.
    /// </summary>
    public static partial class CryptBuilder
    {
        const float FarmX0 = 56f, FarmX1 = 114f, FarmZ0 = -44f, FarmZ1 = 8f; static readonly Vector2 FarmBarn = new Vector2(72, 1), FarmHouse = new Vector2(92, 1), FarmMill = new Vector2(107, 2), FarmDome = new Vector2(102, -14);
        static float FarmGap(float x, float z) => Mathf.Min(BoxGap(x, z, FarmX0, FarmX1, FarmZ0, FarmZ1), BoxGap(x, z, 36f, 58f, -3.2f, 3.2f));
        static bool InFarm(float wx, float wz, float grow) { if (wx * wx + wz * wz < 39.5f * 39.5f) return false; var (x, z) = PlanOf(wx, wz); return FarmGap(x, z) < grow; }
        /// <summary>The rock under the farmland: flat on top, broken cliffs all round.</summary>
        static float Farmland(float wx, float wz, float h)
        {
            var (x, z) = PlanOf(wx, wz); if (x < 20f || x > 160f || z < -92f || z > 40f) return h; float d = Mathf.Max(0f, FarmGap(x, z)); if (d > 42f) return h; float rough = Ridge(wx, wz, 0.06f) - 0.45f;
            return Mathf.Max(h, d <= 0f ? -0.02f : -0.35f - Smooth(0f, 4f, d) * 7f - Smooth(3f, 26f, d) * 36f - Mathf.Max(0f, d - 22f) * 1.4f + rough * Mathf.Min(d, 12f) * 1.4f);
        }
        static float FarmLane(float x, float z) { float d = Mathf.Min(BoxGap(x, z, 36f, 60f, -1.6f, 1.6f), BoxGap(x, z, 59f, 109f, -8.2f, -5.8f)); d = Mathf.Min(d, BoxGap(x, z, 59f, 61.5f, -8f, 1.6f)); d = Mathf.Min(d, BoxGap(x, z, 75.2f, 76.8f, -30f, -7f)); d = Mathf.Min(d, BoxGap(x, z, 100.8f, 103.2f, -11f, -7f)); return Mathf.Min(d, BoxGap(x, z, 61f, 91f, -28.6f, -27.4f)); }
        static (float dirt, float pave) FarmGround(float wx, float wz)
        {
            var (x, z) = PlanOf(wx, wz); float n = (Nz(wx, wz, 0.3f, 4f) - 0.5f) * 1.6f, lane = FarmLane(x, z) + n; float yard = Mathf.Min(BoxGap(x, z, 63f, 100f, -4.6f, 6.8f), (new Vector2(x, z) - FarmMill).magnitude - 3.8f) + n, bed = BoxGap(x, z, 64f, 88f, -25.6f, -10.4f) + n, field = BoxGap(x, z, 62f, 89f, -42f, -30.4f) + n * 0.5f, moon = (new Vector2(x, z) - FarmDome).magnitude - 5.4f + n;
            float dirt = Mathf.Max(Mathf.Max(1f - Smooth(0f, 1.4f, lane), 0.85f * (1f - Smooth(0f, 1.6f, yard))), Mathf.Max(0.62f * (1f - Smooth(0f, 1.5f, bed)), Mathf.Max(1f - Smooth(0f, 0.8f, field), 0.7f * (1f - Smooth(0f, 1.2f, moon))))); return (dirt, 1f - Smooth(-0.6f, 0.6f, lane));
        }
        /// <summary>Room for grass: off the lanes, the yards, the beds and the field.</summary>
        static bool FarmFree(float wx, float wz) { var g = FarmGround(wx, wz); if (g.dirt > 0.3f) return false; var (x, z) = PlanOf(wx, wz); return FarmGap(x, z) < -0.5f; }

        /// <summary>Metres between the hero and the middle of a place; everything on the farm that answers a click or E.</summary>
        static T PlaceAt<T>(string n, float x, float z, float yaw, Vector3 box, float y = 0f) where T : Place { var g = new GameObject(n); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(W3(x, z, y), Quaternion.Euler(0, yaw + 45, 0)); var p = g.AddComponent<T>(); p.Box = box; return p; }
        static FarmStation Works(string kind, string id, float x, float z, float yaw, Vector3 box, float y = 0.06f, float size = 1f) { if (id != null) Rw(id, x, z, yaw, y, size); var s = PlaceAt<FarmStation>("Farm " + kind, x, z, yaw, box); s.Kind = kind; if (id != null) FBox(id, x, z, box.y / 2, box.x, box.y, box.z, yaw); return s; }

        /// <summary>One prefab for each plant, for beds that are planted while the game runs.</summary>
        static void FarmPlants()
        {
            System.IO.Directory.CreateDirectory("Assets/Game/Resources/Farm"); foreach (var id in TypeO.Core.Farming.Seeds.Select(s => s.CropItem).Append("crop_sprout"))
            {
                var g = Old(id, Vector3.zero, 0, 1f, 0); if (g == null) { Debug.LogWarning("[village] no crop " + id); continue; } g.transform.SetParent(null); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => { if (!m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); } return m; }).ToArray(); if (id is "crop_sprout" or "crop_carrot" or "crop_berry") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                PrefabUtility.SaveAsPrefabAsset(g, $"Assets/Game/Resources/Farm/{id}.prefab"); Object.DestroyImmediate(g);
            }
        }

        static void Farm()
        {
            _castling = true; FarmPlants(); var warm = new Color(1f, 0.66f, 0.34f); var moon = new Color(0.45f, 0.72f, 1f);
            // ------------------------------------------------ floor and walls nobody sees
            FBox("Farm floor", (FarmX0 + FarmX1) / 2, (FarmZ0 + FarmZ1) / 2, -0.5f, FarmX1 - FarmX0, 1, FarmZ1 - FarmZ0); FBox("Farm floor", 47f, 0, -0.5f, 21, 1, 6.4f);
            float mx = (FarmX0 + FarmX1) / 2, mz = (FarmZ0 + FarmZ1) / 2, w = FarmX1 - FarmX0; FBox("Farm edge", mx, FarmZ1 + 0.1f, 1.5f, w, 5, 0.6f); FBox("Farm edge", mx, FarmZ0 - 0.1f, 1.5f, w, 5, 0.6f); FBox("Farm edge", FarmX1 + 0.1f, mz, 1.5f, 0.6f, 5, FarmZ1 - FarmZ0); FBox("Farm edge", FarmX0 - 0.1f, (FarmZ0 - 3.2f) / 2, 1.5f, 0.6f, 5, -FarmZ0 - 3.2f); FBox("Farm edge", FarmX0 - 0.1f, (FarmZ1 + 3.2f) / 2, 1.5f, 0.6f, 5, FarmZ1 - 3.2f); foreach (var s in new[] { -1, 1 }) FBox("Farm edge", 48f, s * 3.3f, 1.5f, 16.5f, 5, 0.6f);
            // ------------------------------------------------ fences
            void Fence(float x0, float z0, float x1, float z1) { float dx = x1 - x0, dz = z1 - z0, len = Mathf.Sqrt(dx * dx + dz * dz); int n = Mathf.Max(1, Mathf.RoundToInt(len / 4.2f)); for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; Rw("farm_fence", x0 + dx * t, z0 + dz * t, -Mathf.Atan2(dz, dx) * Mathf.Rad2Deg, 0, len / n / 4.2f); } }
            foreach (var s in new[] { -1, 1 }) Fence(41.5f, s * 2.9f, 56.4f, s * 2.9f); Fence(56.5f, 3f, 56.5f, 7.5f); Fence(56.5f, 7.6f, 113.4f, 7.6f); Fence(113.4f, 7.6f, 113.4f, -43.4f); Fence(113.4f, -43.4f, 56.5f, -43.4f); Fence(56.5f, -43.4f, 56.5f, -3f);
            Rw("farm_arch", 58.4f, 0, 270); foreach (var s in new[] { -1, 1 }) FBox("arch", 58.4f, s * 2.6f, 1.5f, 1f, 3, 1f); foreach (var (x, z) in new[] { (50f, 2.2f), (62.6f, -9.6f), (98.4f, -9.6f), (90.4f, -27f) }) { Rw("rw_lamp", x, z); FBox("lamp", x, z, 1.5f, 0.5f, 3, 0.5f); FLight("Farm lamp", x, z - 0.3f, 3.3f, warm, 12f, 11f); }
            // ------------------------------------------------ the great barn: thresh, grind, seeds, hay
            float bx = FarmBarn.x, bz = FarmBarn.y; Rw("farm_barn", bx, bz); Veiled("barn", 1.4f, bx - CastleU, -bz, 0, () => Rw("farm_barn_top", bx, bz)); FBox("barn back", bx, bz + 4.5f, 2, 14, 4, 0.5f); foreach (var s in new[] { -1, 1 }) { FBox("barn side", bx + s * 7, bz, 2, 0.5f, 4, 9); FBox("barn front", bx + s * 4.5f, bz - 4.5f, 2, 5.1f, 4, 0.5f); }
            Works("thresh", "farm_thresh", bx - 4.2f, bz + 1.4f, 180, new Vector3(2.6f, 0.5f, 2.2f)); Works("quern", "farm_quern", bx + 4.3f, bz + 1.5f, 180, new Vector3(2.2f, 1.3f, 2.2f)); { var st = Rw("farm_stone", bx + 4.3f, bz + 1.5f, 180, 0.06f + StoneTop()); if (st != null) st.AddComponent<FarmTurn>().Kind = "quern"; } Works("seeds", "farm_seeds", bx, bz + 3.8f, 180, new Vector3(2.4f, 1.7f, 0.8f));
            foreach (var (x, z, s) in new[] { (bx - 5.8f, bz + 3.4f, 0.62f), (bx + 5.9f, bz - 3.1f, 0.5f) }) Rw("farm_hay", x, z, R(0, 360), 0.05f, s); Rw("market_crates", bx - 5.6f, bz - 2.9f, 160, 0.06f, 0.9f); FBox("crates", bx - 5.6f, bz - 2.9f, 0.6f, 1.7f, 1.2f, 1.1f); FLight("Barn lamp", bx, bz + 0.5f, 3.4f, warm, 12f, 12f); FLight("Barn lamp", bx + 2.35f, bz - 5.4f, 2.8f, warm, 7f, 7f); FLight("Barn lamp", bx - 2.35f, bz - 5.4f, 2.8f, warm, 7f, 7f);
            // ------------------------------------------------ the kitchen house: oven, hearth, still, the room
            float kx = FarmHouse.x, kz = FarmHouse.y; Rw("farm_kitchen", kx, kz); Veiled("kitchen", 1.4f, kx - CastleU, -kz, 0, () => Rw("farm_kitchen_top", kx, kz)); FBox("kitchen back", kx, kz + 4.2f, 2, 12, 4, 0.6f); foreach (var s in new[] { -1, 1 }) { FBox("kitchen side", kx + s * 6, kz, 2, 0.6f, 4, 8.5f); FBox("kitchen front", kx + s * 3.7f, kz - 4.2f, 2, 4.7f, 4, 0.6f); }
            Works("oven", "farm_oven", kx - 4.3f, kz + 2.7f, 180, new Vector3(2.2f, 1.9f, 1.8f)); Works("hearth", "farm_hearth", kx - 0.3f, kz + 2.7f, 180, new Vector3(3f, 1.1f, 1.6f)); Works("still", "farm_still", kx + 4.2f, kz + 2.7f, 180, new Vector3(2.4f, 1.6f, 1.6f));
            FLight("Oven fire", kx - 4.3f, kz + 1.6f, 1f, new Color(1f, 0.45f, 0.15f), 9f, 6f, false, 0.3f); FLight("Hearth fire", kx - 0.3f, kz + 1.9f, 1.1f, new Color(1f, 0.5f, 0.2f), 11f, 8f, false, 0.3f); FLight("Still", kx + 4.2f, kz + 1.6f, 1.6f, new Color(0.45f, 1f, 0.65f), 5f, 5f); FLight("Kitchen door", kx + 1.75f, kz - 5.1f, 2.2f, warm, 7f, 7f);
            Rw("bed_quilt", kx + 4.7f, kz - 2.4f, 270, 0.07f); FBox("bed", kx + 4.7f, kz - 2.4f, 0.4f, 2.1f, 0.8f, 1.2f); Rw("rug_round", kx + 2.4f, kz - 1.6f, 0, 0.075f, 0.8f, false); { var c = Works("room", null, kx + 4.7f, kz - 2.4f, 270, new Vector3(2.1f, 1f, 1.4f)); c.Reach = 1.6f; } Rw("cupboard_open", kx - 5.2f, kz - 1.8f, 90, 0.06f); FBox("cupboard", kx - 5.2f, kz - 1.8f, 1, 0.8f, 2, 1.5f); Prop(_lv, "treasure_chest", W3(kx + 2.9f, kz - 3.1f, 0.06f), 45, 0.8f, true); Works("chest", null, kx + 2.9f, kz - 3.1f, 0, new Vector3(1.1f, 0.8f, 0.8f));
            // ------------------------------------------------ windmill
            float wx = FarmMill.x, wz = FarmMill.y; Veiled("mill", 2.2f, wx - CastleU, -wz, 0, () => Rw("farm_mill", wx, wz)); var hub = new GameObject("Mill sails"); hub.transform.SetParent(_lv.transform); hub.transform.SetPositionAndRotation(W3(wx, wz - 3.35f, 8f), Turn45 * Quaternion.Euler(0, 180, 0)); Part("farm_sails", hub.transform, Vector3.zero, 0); hub.AddComponent<FarmTurn>().Kind = "sails"; { var c = new GameObject("Mill body"); c.transform.SetParent(_lv.transform); c.transform.position = W3(wx, wz); var cc = c.AddComponent<CapsuleCollider>(); cc.radius = 2.9f; cc.height = 12f; }
            // ------------------------------------------------ yard: well, board, compost, hay, scarecrow
            Works("well", "farm_well", 82.6f, -0.6f, 180, new Vector3(2.4f, 1.1f, 2.2f), 0); Works("board", "farm_board", 62.6f, -3.6f, 180, new Vector3(2.2f, 2.2f, 0.5f), 0); Rw("farm_compost", 60.2f, -14.6f, 90); FBox("compost", 60.2f, -14.6f, 0.5f, 1.4f, 1f, 3.2f); Rw("farm_scarecrow", 76f, -31.6f, 168); FBox("scarecrow", 76f, -31.6f, 1, 0.5f, 2, 0.5f); foreach (var (x, z, s) in new[] { (59.4f, -36f, 1.1f), (59.6f, -31.6f, 0.9f), (111f, -20.5f, 1f) }) { Rw("farm_hay", x, z, R(0, 360), 0, s); FBox("hay", x, z, 1, 2.2f * s, 2, 2.2f * s); } Rw("wheelbarrow", 64.4f, -26.9f, 200); Rw("farm_scarecrow", 69.9f, -10.2f, 190, 0, 0.8f); FBox("scarecrow", 69.9f, -10.2f, 1, 0.4f, 2, 0.4f);
            // ------------------------------------------------ the beds: six free ones, six to let, the moon bed
            int bed = 0; foreach (float x in new[] { 66.4f, 72.4f, 79.6f, 85.6f }) foreach (float z in new[] { -13f, -18f, -23f }) Bed(bed++, x, z); Bed(bed, FarmDome.x, FarmDome.y + 0.4f);
            void Bed(int i, float x, float z)
            {
                var b = PlaceAt<FarmBed>("Farm bed " + (i + 1), x, z, 180, new Vector3(4.3f, 0.5f, 3.3f)); b.Index = i; Transform P(string id) { var t = Part(id, b.transform, Vector3.zero, 0); foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return t; }
                b.Frame = P("farm_bed"); b.Rows = P("farm_rows").gameObject; b.Weeds = P("farm_weeds").gameObject; b.Sign = null;
            }
            // ------------------------------------------------ the moon house
            float dx0 = FarmDome.x, dz0 = FarmDome.y; Rw("farm_dome", dx0, dz0); Veiled("moon house", 1f, dx0 - CastleU, -dz0, 0, () => Rw("farm_dome_top", dx0, dz0, 180, 0, 1, false)); for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * 22.5f, q = a * Mathf.Deg2Rad; if (Mathf.Abs(Mathf.DeltaAngle(a, 270f)) < 24f) continue; FBox("moon wall", dx0 + Mathf.Cos(q) * 4.4f, dz0 + Mathf.Sin(q) * 4.4f, 1f, 1.8f, 2f, 0.5f, 90f - a); } FLight("Moon light", dx0, dz0 + 0.5f, 3.2f, moon, 16f, 10f); FLight("Moon light", dx0, dz0 - 5.4f, 1.6f, moon, 6f, 6f);
            // ------------------------------------------------ the common field: grows and falls with the year
            { var root = new GameObject("Common field"); root.transform.SetParent(_lv.transform); root.transform.position = W3(75.5f, -36f); var f = root.AddComponent<Field>(); f.PerRow = 18; var ps = new List<Transform>(); for (int r = 0; r < 6; r++) for (int i = 0; i < 18; i++) { var g = Rw("crop_wheat", 63.6f + i * 1.4f + R(-0.12f, 0.12f), -40.8f + r * 1.75f + R(-0.12f, 0.12f), R(0, 360), 0, R(1.15f, 1.35f)); if (g == null) continue; g.transform.SetParent(root.transform, true); if (r % 2 == 1) foreach (var q in g.GetComponentsInChildren<Renderer>()) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ps.Add(g.transform); } f.Plants = ps.ToArray();
              // the farm hands: field, beds, well, compost; in the evening the fire
              WorkSpot Do(string job, float x, float z, float tx, float tz, string clip, string tool, WorkSpot.Fx fx, string sound, float sec = 16f, float speed = 1f) => Spot(job, W3(x, z), W3(tx, tz), clip, tool, fx, sound, 0, "", sec, speed);
              for (int r = 0; r < 6; r += 2) foreach (float x in new[] { 67.5f, 83f }) { var s = Do("farmland", x, -40f + r * 1.75f, x + 1f, -40.8f + r * 1.75f, "Farm_Harvest", "", WorkSpot.Fx.Dust, "", 20f); s.Crop = f; s.Row = r; }
              foreach (var (x, z) in new[] { (69.4f, -15.5f), (82.6f, -15.5f), (69.4f, -20.5f), (82.6f, -20.5f) }) { Do("farmland", x, z, x - 2f, z + 1.2f, "Farm_Watering", "bucket", WorkSpot.Fx.Water, "", 12f); } Do("farmland", 76f, -12.6f, 74f, -12.8f, "Farm_PlantSeed", "", WorkSpot.Fx.Dust, "", 14f); Do("farmland", 61.7f, -15.3f, 60.2f, -15.3f, "TreeChopping_Loop", "pick", WorkSpot.Fx.Dust, "", 16f, 0.8f); Do("farmland", 82.6f, -2.3f, 82.6f, -0.6f, "Interact", "", WorkSpot.Fx.Water, "", 8f); Do("farmland", 66.8f, -5.4f, 66.8f, -3.9f, "PickUp_Table", "", WorkSpot.Fx.None, "", 7f);
              Rw("fire_stand", 94.4f, -23.6f); FBox("fire", 94.4f, -23.6f, 0.8f, 0.9f, 1.6f, 0.9f); FLight("Farm fire", 94.4f, -23.6f, 1.8f, new Color(1f, 0.52f, 0.2f), 9f, 9f, false, 0.35f); int k = 0; foreach (var c in new[] { "Idle_Talking_Loop", "Consume", "Dance_Loop", "Idle_FoldArms_Loop", "Idle_Talking_Loop" }) { float a = (k * 62f + 200f) * Mathf.Deg2Rad; Do("farmland_night", 94.4f + Mathf.Cos(a) * 1.9f, -23.6f + Mathf.Sin(a) * 1.9f, 94.4f, -23.6f, c, c == "Consume" ? "mug" : "", WorkSpot.Fx.None, "", 30f); k++; } }
            // ------------------------------------------------ pasture
            Fence(92f, -27.6f, 100.6f, -27.6f); Fence(104.4f, -27.6f, 112.8f, -27.6f); Fence(91.6f, -27.6f, 91.6f, -43f); foreach (var (x0, x1) in new[] { (92f, 100.6f), (104.4f, 113f) }) FBox("pasture fence", (x0 + x1) / 2, -27.6f, 0.6f, x1 - x0, 1.2f, 0.3f); FBox("pasture fence", 91.6f, -35.4f, 0.6f, 0.3f, 1.2f, 15.6f);
            foreach (var (kind, x, z) in new[] { ("cow", 97f, -33f), ("cow", 104f, -38f), ("cow", 108.6f, -32f), ("sheep", 101f, -31.6f), ("sheep", 95f, -39.6f), ("sheep", 99.4f, -37f), ("sheep", 110f, -39f), ("goat", 105f, -31.4f), ("hen", 78.2f, -5f), ("hen", 80.6f, -4.2f), ("hen", 84.6f, -3.4f), ("rooster", 79.4f, -6.2f), ("hen", 98f, -4.6f), ("cat", 87.6f, -5.2f), ("dog", 64f, -5.6f) }) AnimalBuilder.Make(kind, W3(x, z), R(0, 360), R(0.92f, 1.1f), _lv.transform);
            // ------------------------------------------------ people
            SWho("bertil", "Bertil the Farm Master", "villager_m|8A6A3A|1.04|0", 65.2f, -6.4f, 200, "Plough, feed, sow, water, weed, wait. Then you eat. Nobody has found a shorter way, and I have asked everybody."); SWho("ottilia", "Ottilia the Cook", "villager_f|C07038|1.03|2", 89.2f, -4.9f, 170, "Bring me what you grew and I will show you what it wanted to be."); SWho("selene", "Selene of the Moon House", "villager_f|5A78C8|1.0|2", 98.8f, -20f, 150, "These seeds fell with a star. They are shy by day. So was I.");
            foreach (var (id, name, look) in new[] { ("hand_jory", "Jory", "villager_m|7A5A3A|1.0|0"), ("hand_petra", "Petra", "villager_f|A88A4A|0.98|0"), ("hand_wat", "Wat", "villager_m|5A7A4A|1.03|2"), ("hand_isla", "Isla", "villager_f|B0604A|1.0|2") }) { var g = new GameObject(name); g.transform.SetParent(_lv.transform); g.transform.position = W3(70f + _rng.Next(16), -9.4f); var v = g.AddComponent<Villager>(); v.Id = id; v.Look = look; v.Always = "farmland"; v.Shift = _rng.Next(7); }
            foreach (var (kind, p) in new[] { (Air.What.Butterflies, W3(76, -18, 0.9f)), (Air.What.Motes, W3(FarmDome.x, FarmDome.y, 1.5f)), (Air.What.Motes, W3(80, -34, 1.5f)) }) { var g = new GameObject(kind.ToString()); g.transform.SetParent(_lv.transform); g.transform.position = p; g.AddComponent<Air>().Kind = kind; }
            CPageAt("farm_almanac", "The Farm Almanac", W3(64.2f, -3.2f, 0.4f), "Ten parts has the year on this mountain, and every seed has the ones it likes. Carrots are not proud. Corn wants high summer. The frost melon sleeps until everything else is dead.\n\nOne ear in four goes back into the ground. Who eats his seed eats twice and starves once.\n\nOn the last page, in silver ink: \"The first light of the mountain was not lit. It was grown. Bed thirteen.\""); _castling = false;
        }
        /// <summary>Height of the lower mill stone in farm_quern.</summary>
        static float StoneTop() => 0.7f;

        /// <summary>The market stand on the square: it chooses its place before the houses of the smaller things.</summary>
        static void FarmStand()
        {
            var at = Room(9.5f, -9.5f, 9f, 2.5f); if (at is not Vector3 p) return; Take(p.x, p.z, 2.9f); _castling = true; float yaw = 225f; Old("farm_stand", p, yaw, 1f, 0); var g = new GameObject("Farm market stand"); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1f, 0.4f); c.size = new Vector3(3.6f, 2f, 1.4f); var s = g.AddComponent<FarmStation>(); s.Kind = "stand"; s.Box = new Vector3(3.8f, 2.6f, 2.6f); Point(_lv, "Stand lamp", p + Vector3.up * 2.4f, new Color(1f, 0.66f, 0.34f), 6f, 7f, false, 0f); _castling = false;
        }
    }
}
