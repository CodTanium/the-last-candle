using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>Everyday life in Candlepeak: a storehouse that gets built, a field, a chopping block, who lives in which house and which job they have.</summary>
    public static partial class CryptBuilder
    {
        static readonly List<House> _homes = new List<House>();
        static readonly string[] ActClips = { "Sitting_Idle_Loop", "Sitting_Talking_Loop", "LayToIdle", "TreeChopping_Loop", "Farm_PlantSeed", "Farm_Harvest", "Farm_Watering", "Walk_Carry_Loop", "Fixing_Kneeling", "Interact", "PickUp_Table", "Dance_Loop", "Idle_Talking_Loop", "Consume", "Idle_FoldArms_Loop", "Push_Loop", "Idle_Lantern_Loop" };

        /// <summary>The first free round place near a point.</summary>
        static Vector3? Room(float x, float z, float reach, float r) { foreach (float far in new[] { reach, reach * 2.2f }) for (int i = 0; i < 900; i++) { float a = i * 137.5f * Mathf.Deg2Rad, d = far * Mathf.Sqrt(i / 900f), px = x + Mathf.Cos(a) * d, pz = z + Mathf.Sin(a) * d; if (Free(px, pz, r)) return new Vector3(px, 0, pz); } Debug.LogWarning($"[village] no place for work at {x} {z}"); return null; }
        static WorkSpot Spot(string job, Vector3 at, Vector3 look, string clip, string tool, WorkSpot.Fx fx, string sound, int step = 0, string carry = "", float sec = 18f, float speed = 1f) { var g = new GameObject("Work " + job); g.transform.SetParent(_lv.transform); g.transform.position = at; var d = (look - at).WithY(0); if (d.sqrMagnitude > 0.001f) g.transform.rotation = Quaternion.LookRotation(d); var s = g.AddComponent<WorkSpot>(); s.Job = job; s.Clip = clip; s.Tool = tool; s.Effect = fx; s.Sound = sound; s.Step = step; s.Carry = carry; s.Seconds = sec; s.Speed = speed; return s; }

        static void Held(string id, string prop, float height, bool big, float length, float pitch = 0)
        {
            var g = Model($"Assets/ThirdParty/quaternius-fantasy-props/Exports/FBX/{prop}.fbx", null, Vector3.zero, 0, 1); if (g == null) return; var b = Measure(g); float k = big ? height / b.size.y : 1f; Dress(g, "quaternius-fantasy-props", new Color(0.8f, 0.7f, 0.58f)); var o = new GameObject(id); g.transform.SetParent(o.transform, false); g.transform.localScale = Vector3.one * k; if (big) g.transform.localPosition = -b.center * k; var h = o.AddComponent<HeldThing>(); h.Big = big; h.Length = length; System.IO.Directory.CreateDirectory("Assets/Game/Resources/Folk/Things"); PrefabUtility.SaveAsPrefabAsset(o, $"Assets/Game/Resources/Folk/Things/{id}.prefab"); Object.DestroyImmediate(o);
        }

        static void Work()
        {
            var all = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty/quaternius-animation-library-1", "Assets/ThirdParty/quaternius-animation-library-2" }).Select(AssetDatabase.GUIDToAssetPath).SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToList(); var set = ScriptableObject.CreateInstance<ActSet>(); set.name = "Acts"; set.Names = ActClips; set.Clips = ActClips.Select(n => all.FirstOrDefault(c => c.name.EndsWith("|" + n))).ToArray(); foreach (var (n, c) in ActClips.Zip(set.Clips, (a, b) => (a, b))) if (c == null) Debug.LogWarning("[village] no clip " + n); Overwrite(set, "Assets/Game/Resources/Folk/Acts.asset");
            Held("axe", "Axe_Bronze", 0, false, 0.8f); Held("pick", "Pickaxe_Bronze", 0, false, 0.85f); Held("bucket", "Bucket_Wooden_1", 0, false, 0.36f); Held("mug", "Mug", 0, false, 0.16f); Held("crate", "Crate_Wooden", 0.42f, true, 0); Held("bag", "Bag", 0.45f, true, 0); Held("basket", "FarmCrate_Carrot", 0.3f, true, 0); Held("bread", "Pouch_Large", 0, false, 0.16f); Held("hammer", "Axe_Bronze", 0, false, 0.6f);

            // the field needs the most ground: it chooses first, as near to the farmhouse as it can
            var field0 = Room(3f, -28f, 14f, 3.5f); if (field0 is Vector3 q0) Take(q0.x, q0.z, 3.7f);
            // the storehouse
            if (Room(-7f, -18f, 14f, 3.4f) is Vector3 s)
            {
                Take(s.x, s.z, 3.6f); var root = new GameObject("Building site"); root.transform.SetParent(_lv.transform); root.transform.position = s; var yaw = Quaternion.Euler(0, 45, 0); root.transform.rotation = yaw; var site = root.AddComponent<BuildSite>(); var cube = new Mesher(); cube.Block(Vector3.zero, Vector3.one, 0.05f); var tmp = cube.Save(_lv, "Building stone", _trimM); var mesh = tmp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(tmp.gameObject); var parts = new List<GameObject>(); var stone = Kind("Stone"); var trim = Kind("Trim");
                void P(string n, Vector3 at, Vector3 size, Material m, Quaternion? q = null) { var g = new GameObject(n); g.transform.SetParent(root.transform, false); g.transform.localPosition = at; g.transform.localRotation = q ?? Quaternion.identity; g.transform.localScale = size; g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = m; parts.Add(g); }
                const float W = 1.75f, D = 1.4f; for (int c = 0; c < 6; c++) { float y = 0.17f + c * 0.34f; bool odd = c % 2 == 1; var m = _trimM; for (int side = 0; side < 4; side++) { float half = side % 2 == 0 ? W : D, off = side % 2 == 0 ? D : W; var q = Quaternion.Euler(0, side * 90, 0); float a = -half + (odd ? 0.22f : 0f); while (a < half - 0.05f) { float w = Mathf.Min(R(0.5f, 0.85f), half - a); if (half - a - w < 0.25f) w = half - a; float mid = a + w / 2; if (!(side == 0 && Mathf.Abs(mid) < 0.62f && c < 6)) P("Stone", q * new Vector3(mid, 0, off) + Vector3.up * y, new Vector3(w - 0.02f, 0.33f, 0.36f + R(-0.03f, 0.04f)), m, q * Quaternion.Euler(0, R(-1.5f, 1.5f), 0)); a += w; } } }
                foreach (var x in new[] { -0.62f, 0.62f }) P("Post", new Vector3(x, 1.02f, D), new Vector3(0.16f, 2.04f, 0.42f), _wood); P("Lintel", new Vector3(0, 2.12f, D), new Vector3(1.7f, 0.2f, 0.46f), _wood); foreach (var z in new[] { -D, D }) { P("Beam", new Vector3(0, 2.2f, z), new Vector3(2 * W + 0.5f, 0.18f, 0.24f), _wood); P("King post", new Vector3(0, 2.75f, z), new Vector3(0.16f, 1f, 0.16f), _wood); } P("Ridge", new Vector3(0, 3.25f, 0), new Vector3(0.18f, 0.18f, 2 * D + 0.9f), _wood);
                float slope = Mathf.Atan2(1.05f, W + 0.1f) * Mathf.Rad2Deg, len = Mathf.Sqrt(1.05f * 1.05f + (W + 0.1f) * (W + 0.1f)) + 0.35f; for (int i = 0; i < 5; i++) foreach (var sd in new[] { -1, 1 }) P("Rafter", new Vector3(sd * (W + 0.25f) / 2, 2.7f, -D - 0.2f + i * (2 * D + 0.4f) / 4), new Vector3(len, 0.12f, 0.12f), _wood, Quaternion.Euler(0, 0, -sd * slope)); for (int r = 0; r < 7; r++) foreach (var sd in new[] { -1, 1 }) { float f = (r + 0.5f) / 7f; P("Roof board", new Vector3(sd * Mathf.Lerp(W + 0.4f, 0.1f, f), Mathf.Lerp(2.23f, 3.38f, f), 0), new Vector3(0.42f, 0.05f, 2 * D + R(0.7f, 0.95f)), _wood, Quaternion.Euler(0, 0, -sd * (slope - 5f))); }
                site.Parts = parts.ToArray(); var bc = root.AddComponent<BoxCollider>(); bc.center = Vector3.up * 1.2f; bc.size = new Vector3(2 * W + 0.4f, 2.4f, 2 * D + 0.4f);
                for (int i = 0; i < 4; i++) { var q = yaw * Quaternion.Euler(0, i * 90, 0); var at = s + q * Vector3.forward * (i % 2 == 0 ? D + 0.95f : W + 0.95f); var w = Spot("build", at, s, i % 2 == 0 ? "TreeChopping_Loop" : "Fixing_Kneeling", "hammer", WorkSpot.Fx.Dust, "stone", 0, "", 26f); w.Site = site; }
                var pile = s + yaw * new Vector3(3.1f, 0, -1.6f); Prp("Crate_Wooden", pile.x, pile.z, 20, 0.7f); var from = Spot("carry", new Vector3(-6.4f, 0, -19.6f), new Vector3(-5f, 0, -20f), "PickUp_Table", "", WorkSpot.Fx.None, "", 1, "crate", 4f); Spot("carry", s + yaw * new Vector3(2.6f, 0, -2.4f), pile, "PickUp_Table", "", WorkSpot.Fx.Dust, "", 2, "", 4f); Spot("carry", new Vector3(3.4f, 0, -12.6f), new Vector3(2.5f, 0, -15.2f), "Interact", "", WorkSpot.Fx.None, "", 3, "bag", 5f); Spot("carry", new Vector3(12.2f, 0, -2f), new Vector3(14.1f, 0, -3.5f), "PickUp_Table", "", WorkSpot.Fx.None, "", 4, "", 5f);
            }
            // the field
            if (field0 is Vector3 f0)
            {
                var root = new GameObject("Field"); root.transform.SetParent(_lv.transform); root.transform.position = f0; root.transform.rotation = Quaternion.Euler(0, 45, 0); var field = root.AddComponent<Field>(); field.PerRow = 7; var soil = Scenery("Soil", Photo("Ground103", "Color"), Photo("Ground103", "NormalGL"), new Color(0.42f, 0.3f, 0.2f)); var bed = new Mesher(); const int Rows = 4; for (int r = 0; r < Rows; r++) for (int i = 0; i < 9; i++) bed.Block(new Vector3(-2.4f + i * 0.6f, 0.02f, -1.8f + r * 1.2f), new Vector3(0.66f, 0.2f + R(-0.03f, 0.05f), 0.55f), 0.08f, Quaternion.Euler(0, R(-6, 6), 0)); var br = bed.Save(_lv, "Field soil", soil); br.transform.SetParent(root.transform, false); br.transform.localPosition = Vector3.zero; br.transform.localRotation = Quaternion.identity;
                var plants = new List<Transform>(); for (int r = 0; r < Rows; r++) for (int i = 0; i < 7; i++) { var p = root.transform.TransformPoint(new Vector3(-2.1f + i * 0.7f, 0.1f, -1.8f + r * 1.2f)); GameObject g = r % 2 == 0 ? Prp("Carrot", p.x, p.z, R(0, 360), 0.34f, false, 0.06f) : Old("fern", p, R(0, 360), 0.42f, 0); if (g == null) continue; g.transform.SetParent(root.transform, true); plants.Add(g.transform); } field.Plants = plants.ToArray();
                for (int r = 0; r < Rows; r++) { var a = root.transform.TransformPoint(new Vector3(-3.1f, 0, -1.8f + r * 1.2f)); var mid = root.transform.TransformPoint(new Vector3(0, 0, -1.8f + r * 1.2f)); var w = Spot("farm", root.transform.TransformPoint(new Vector3(-1.2f + r * 0.8f, 0, -1.2f + r * 1.2f - (r == 3 ? 1.2f : 0))), mid + (mid - a) * 0.2f, r % 2 == 0 ? "Farm_Harvest" : "Farm_PlantSeed", "", WorkSpot.Fx.Dust, "", 0, "", 16f); w.Crop = field; w.Row = r; }
                // at harvest the whole village cuts: a second place on every row, from the other end
                for (int r = 0; r < Rows; r++) { var w = Spot("farm", root.transform.TransformPoint(new Vector3(2.0f - r * 0.5f, 0, -1.2f + r * 1.2f - (r == 3 ? 1.2f : 0))), root.transform.TransformPoint(new Vector3(-2f, 0, -1.8f + r * 1.2f)), r % 2 == 0 ? "Farm_PlantSeed" : "Farm_Harvest", "", WorkSpot.Fx.Dust, "", 0, "", 15f); w.Crop = field; w.Row = r; }
                Spot("water", new Vector3(-18.6f, 0, 17.2f), new Vector3(-25, 0, 21), "Farm_PlantSeed", "", WorkSpot.Fx.Water, "", 1, "", 6f); Spot("water", new Vector3(-20.3f, 0, 15.8f), new Vector3(-25, 0, 21), "Farm_PlantSeed", "", WorkSpot.Fx.Water, "", 1, "", 6f); for (int r = 0; r < 2; r++) { var w = Spot("water", root.transform.TransformPoint(new Vector3(3.2f, 0, -0.6f + r * 1.2f)), f0, "Farm_Watering", "bucket", WorkSpot.Fx.Water, "", 2 + r, "", 12f); w.Crop = field; w.Row = r * 2; } foreach (var (x, z) in new[] { (-3f, -2.7f), (3f, 2.7f) }) { var p = root.transform.TransformPoint(new Vector3(x, 0, z)); Prp("FarmCrate_Carrot", p.x, p.z, 45, 0.5f); }
            }
            // wood, forge, lamps
            if (Room(-15f, -13f, 14f, 1.7f) is Vector3 c0) { Take(c0.x, c0.z, 1.8f); var log = new Mesher(); log.Prism(c0, 0.42f, 0.45f, 0.62f, 10); log.Save(_lv, "Chopping block", _wood); var lg = new Mesher(); lg.Block(c0 + Vector3.up * 0.78f, new Vector3(0.22f, 0.34f, 0.24f), 0.03f, Quaternion.Euler(0, 20, 6)); for (int i = 0; i < 14; i++) lg.Block(c0 + new Vector3(1.05f + R(-0.12f, 0.12f), 0.1f + (i / 5) * 0.17f, -0.55f + (i % 5) * 0.25f), new Vector3(0.75f, 0.17f, 0.2f), 0.04f, Quaternion.Euler(R(-6, 6), R(-8, 8), 0)); lg.Save(_lv, "Firewood", _wood); Solid(_lv, "Block", c0 + Vector3.up * 0.4f, new Vector3(0.8f, 0.8f, 0.8f)); Spot("chop", c0 + new Vector3(-0.75f, 0, -0.55f), c0, "TreeChopping_Loop", "axe", WorkSpot.Fx.Chips, "break_wood", 0, "", 40f); Spot("chop", c0 + new Vector3(0.1f, 0, 1.35f), c0 + new Vector3(1.05f, 0, 0), "PickUp_Table", "", WorkSpot.Fx.None, "", 0, "", 14f); }
            Take(-19.9f, -12.2f, 1.9f); Take(-16.2f, -11.6f, 1.2f);   // the way to the anvil stays free
            Spot("forge", new Vector3(-19.3f, 0, -12.6f), new Vector3(-20.4f, 0, -13.6f), "Interact", "hammer", WorkSpot.Fx.Sparks, "parry", 0, "", 24f, 1.2f); Spot("forge", new Vector3(-16.2f, 0, -11.6f), new Vector3(-17.2f, 0, -10.6f), "TreeChopping_Loop", "hammer", WorkSpot.Fx.Sparks, "parry", 0, "", 22f);
            for (int i = 1; i < 8; i += 2) { float a = i * 45 + 22.5f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; Spot("lamps", d * 6.9f, d * 8.1f, "Interact", "", WorkSpot.Fx.Sparks, "", 0, "", 7f); }
            Trades_();
        }

        /// <summary>A place to work close to a house (x, z in house measures; the door is in the front wall, z = +): the thing they work on and where they stand. More hands: 'hands' people around the same thing.</summary>
        static void Yard(string house, float x, float z, float room, string job, System.Action<Vector3> thing, int hands, string clip, string tool, WorkSpot.Fx fx, string sound, float sec = 18f, float off = 1.05f, string clip2 = null)
        {
            var h = _homes.FirstOrDefault(q => q.Title == house); if (h == null) return; var w = h.transform.TransformPoint(new Vector3(x, 0, z)); if (Room(w.x, w.z, 16f, room) is not Vector3 at) return; Take(at.x, at.z, room); thing(at);
            for (int i = 0; i < hands; i++) { var d = Quaternion.Euler(0, h.transform.eulerAngles.y + 30f + i * 360f / hands, 0) * Vector3.forward; Spot(job, at + d * off, at, i % 2 == 1 && clip2 != null ? clip2 : clip, tool, fx, sound, 0, "", sec); }
        }

        /// <summary>The work of the families: Citizens.cs says who does what in which part of the year.</summary>
        static void Trades_()
        {
            void Prop1(Vector3 at, string id, float height, float yaw = 0f) { Prp(id, at.x, at.z, yaw, height, true); }
            // the farm: hay, animals, the fence that the snow broke
            Yard("The farmhouse", 5.5f, 3f, 1.6f, "hay", at => Prp("Stall_Cart_Empty", at.x, at.z, 30, 1.5f), 3, "PickUp_Table", "", WorkSpot.Fx.Dust, "", 12f, 1.75f, "Farm_Harvest"); Yard("The farmhouse", -6f, 2f, 1.3f, "hay", at => { var g = Old("market_crates", at, 40, 0.9f, 1); }, 2, "PickUp_Table", "", WorkSpot.Fx.Dust, "", 12f, 1.5f);
            Yard("The farmhouse", 3f, 8f, 1.1f, "feed", at => Prop1(at, "FarmCrate_Empty", 0.45f, 25), 3, "Farm_PlantSeed", "", WorkSpot.Fx.Dust, "", 14f);
            Yard("The farmhouse", -4f, 8f, 1.7f, "mend", at => { var m = new Mesher(); for (int i = 0; i < 4; i++) m.Block(at + new Vector3(-1.5f + i, 0.55f, 0), new Vector3(0.13f, 1.15f, 0.13f), 0.03f, Quaternion.Euler(R(-4, 4), R(-20, 20), i == 2 ? 14f : R(-3, 3))); foreach (float y in new[] { 0.42f, 0.86f }) m.Block(at + new Vector3(-0.5f, y, 0.02f), new Vector3(2.1f, 0.11f, 0.06f), 0.02f, Quaternion.Euler(0, 0, R(-2, 2))); m.Block(at + new Vector3(1f, 0.3f, 0.1f), new Vector3(1.2f, 0.11f, 0.06f), 0.02f, Quaternion.Euler(0, 0, -24)); m.Save(_lv, "Broken fence", _wood); Solid(_lv, "Fence", at + Vector3.up * 0.6f, new Vector3(3.2f, 1.2f, 0.25f)); }, 3, "Fixing_Kneeling", "hammer", WorkSpot.Fx.Chips, "break_wood", 20f, 0.95f, "TreeChopping_Loop");
            // the smithy: the fire and the anvil stand beside it since the first day; here the water that hisses
            Yard("The smithy", 1.5f, 8f, 0.9f, "forge", at => Prop1(at, "Cauldron", 0.8f), 1, "Interact", "", WorkSpot.Fx.Water, "", 9f);
            // the inn, the weavers, the hunters, the healers, the masons
            Yard("The Warm Kettle", 3f, 8.5f, 1.1f, "kettle", at => Prop1(at, "Barrel_Holder", 1f, 60), 2, "Interact", "", WorkSpot.Fx.None, "", 14f, 1.3f, "PickUp_Table");
            Yard("Weaver's house", 3f, 7.5f, 1.1f, "dye", at => Prop1(at, "Cauldron", 0.95f), 3, "Farm_Watering", "", WorkSpot.Fx.Water, "", 18f, 1.1f); Yard("Weaver's house", -4f, 7.5f, 1.0f, "wash", at => Old("washing_tub", at, 30, 1.1f, 1), 2, "Farm_PlantSeed", "", WorkSpot.Fx.Water, "", 16f);
            Yard("Hunter's house", 3f, 8f, 2.1f, "hides", at => Prop1(at, "Workbench", 1f, 90), 2, "Interact", "", WorkSpot.Fx.Dust, "", 18f, 1.25f, "PickUp_Table"); Yard("Healer's house", 3f, 8f, 1.5f, "herbs", at => { for (int i = 0; i < 6; i++) Old("fern", at + new Vector3(-0.7f + i % 3 * 0.7f, 0, i / 3 * 0.8f - 0.4f), R(0, 360), 0.55f, 0); }, 2, "Farm_Harvest", "", WorkSpot.Fx.Dust, "", 16f, 1.35f, "Farm_PlantSeed");
            Yard("Miner's house", 3f, 8f, 1.4f, "stone", at => Old("moss_rock_2", at + Vector3.down * 0.1f, R(0, 360), 0.8f, 1), 2, "TreeChopping_Loop", "pick", WorkSpot.Fx.Chips, "stone", 24f, 1.45f);
            // the feast: a ring on the square, some dance, some drink, some talk
            var fun = new[] { "Dance_Loop", "Consume", "Idle_Talking_Loop", "Dance_Loop", "Idle_Talking_Loop" }; for (int i = 0, n = 0; i < 48 && n < 18; i++) { float a = i * 137.5f, r = 7.6f + i % 3 * 0.9f; var p = Quaternion.Euler(0, a, 0) * Vector3.forward * r; Spot("feast", p, i % 2 == 0 ? Vector3.zero : p + Quaternion.Euler(0, a + 90f, 0) * Vector3.forward, fun[n % 5], n % 5 == 1 ? "mug" : "", WorkSpot.Fx.None, "", 0, "", 16f); n++; }
        }

        /// <summary>A bed on the second floor and a chair at the kitchen table for each of the family: parents 0 and 1, children 2 and 3 (smaller beds, HomeDecor.cs).</summary>
        static void Settle(Villager v, House h, Citizen c)
        {
            var kin = Citizens.All.Where(q => q.House == c.House).ToArray(); int side = System.Array.IndexOf(kin, c); float dz = h.Size.y / 2, back = -dz + 0.55f, yaw = h.transform.eulerAngles.y; v.Home = h; v.Shift = System.Array.IndexOf(Citizens.All, c) * 5 % 14 * 0.5f; var up = Vector3.up;
            (v.Bed, v.BedSide, v.BedYaw) = side switch { 0 => (h.Spot(1, -2.9f, back + 0.5f) + up * 0.84f, h.Spot(1, -2.2f, back + 2.7f), yaw + 180f), 1 => (h.Spot(1, -0.6f, back + 0.5f) + up * 0.84f, h.Spot(1, -0.7f, back + 2.7f), yaw + 180f), 2 => (h.Spot(1, 1.3f, back + 0.45f) + up * 0.7f, h.Spot(1, 1.1f, back + 2.4f), yaw + 180f), _ => (h.Spot(1, 1.3f, dz - 0.8f) + up * 0.7f, h.Spot(1, 1.1f, dz - 2.6f), yaw) };
            (v.Seat, v.SeatSide, v.SeatYaw) = side switch { 0 => (h.Spot(0, -2.2f, 0.45f) + up * 0.62f, h.Spot(0, -2.3f, 1.5f), yaw + 180f), 1 => (h.Spot(0, -1.77f, -0.99f) + up * 0.62f, h.Spot(0, -1.75f, -2f), yaw), 2 => (h.Spot(0, -1.25f, 0.55f) + up * 0.62f, h.Spot(0, -1.1f, 1.5f), yaw + 180f), _ => (h.Spot(0, -0.5f, -0.2f) + up * 0.62f, h.Spot(0, 0.4f, -0.2f), yaw + 270f) };
            v.transform.position = h.Spot(0, -1f, dz - 1.4f);
        }
    }
}
