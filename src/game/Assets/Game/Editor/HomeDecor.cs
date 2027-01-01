using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>The inside of the seven houses, with our own furniture (tools/blender/homeware.py), and the bodies of things on the ground (Resources/Loot).</summary>
    public static partial class CryptBuilder
    {
        /// <summary>Things that hang on a wall go away together with that wall.</summary>
        static readonly List<(Renderer r, Vector3 o)> _hung = new List<(Renderer, Vector3)>();
        const float HomeSize = 1.15f;

        static void Decor(int index, int k, Transform h, House.Level lv, float y, float dz)
        {
            _hung.Clear(); float yaw0 = h.eulerAngles.y, back = -dz + 0.55f; const float left = -3.45f; int seed = Homes[index].seed; bool odd = index % 2 == 1; var warm = new Color(1f, 0.66f, 0.34f);
            GameObject H(string id, float x, float z, float yaw, bool solid = true, float up = 0f, float size = HomeSize)
            {
                var g = Old(id, Vector3.zero, 0, size, 0); if (g == null) return null; var b = Measure(g); if (solid) { var c = g.AddComponent<BoxCollider>(); var s = g.transform.lossyScale; c.center = Vector3.Scale(g.transform.InverseTransformPoint(b.center), Vector3.one); var e = g.transform.InverseTransformVector(b.size); c.size = new Vector3(Mathf.Abs(e.x) * 0.92f, Mathf.Abs(e.y), Mathf.Abs(e.z) * 0.92f); }
                g.transform.SetPositionAndRotation(h.TransformPoint(new Vector3(x, y + up, z)), Quaternion.Euler(0, yaw0 + yaw, 0) * g.transform.rotation); g.transform.SetParent(lv.In.transform, true); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = id.StartsWith("rug") ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; return g;
            }
            Light L(float x, float z, float up, Color c, float power, float range, float fire = 0f) { var l = Point(_lv, "Hearth light", h.TransformPoint(new Vector3(x, y + up, z)), c, power, range, false, fire); l.transform.SetParent(lv.In.transform, true); return l; }
            // the walls are made of pieces of 2 m: which of them has a window (the same rule as in House), and the nearest one that is free
            (Vector3 n, Vector3 at, float yaw, bool win, bool door) Seg(int s, int j) { int segs = s < 2 ? 4 : (int)dz; var n = new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left }[s]; var along = new[] { Vector3.right, Vector3.left, Vector3.back, Vector3.forward }[s]; bool door = k == 0 && s == 0 && j == 1; return (n, n * ((s < 2 ? dz : 4f) - 0.2f) + along * ((j - (segs - 1) * .5f) * 2f), new[] { 180f, 0f, -90f, 90f }[s], !door && k >= 0 && (j + s + k + seed) % 2 == 0, door); }
            void Hang(string id, int s, float want, float mid, bool window = false)
            {
                int segs = s < 2 ? 4 : (int)dz; int best = -1; float near = 99f; for (int j = 0; j < segs; j++) { var q = Seg(s, j); if (q.door || q.win != window) continue; float a = s < 2 ? q.at.x : q.at.z, d = Mathf.Abs(a - want); if (d < near) { near = d; best = j; } } if (best < 0 || near > 1.3f) return; var w = Seg(s, best); var g = H(id, w.at.x, w.at.z, w.yaw, false); if (g == null) return; g.transform.position += Vector3.up * (h.TransformPoint(new Vector3(0, y + mid, 0)).y - Measure(g).center.y); foreach (var r in g.GetComponentsInChildren<Renderer>()) _hung.Add((r, w.n));
            }
            if (k == 0)
            {
                var t = H("kitchen_table_set", -1.7f, -0.2f, 0, false); if (t != null) { var c = new GameObject("Table body"); c.transform.SetParent(lv.In.transform, false); c.transform.localPosition = new Vector3(-1.7f, y + 0.4f, -0.2f); c.AddComponent<BoxCollider>().size = new Vector3(1.6f, 0.8f, 0.85f); }
                if (KidsIn(index) > 1) H("chair_cushion", -0.5f, -0.2f, 270, false, 0f, 1f); H("fireplace", left + 0.05f, -2.7f, 90); L(left + 0.75f, -2.7f, 0.7f, new Color(1f, 0.48f, 0.16f), 9f, 7f, 0.3f); H("cupboard_open", -1.6f, back, 0); H("barrel_shelf", 0.6f, back - 0.05f, 0); H("firewood_stack", 2.5f, back, 0); H("basket_apples", 1.7f, back + 0.75f, 30); H("rug_long", -1f, dz - 2.1f, 90, false); H("rug_round", 0.7f, -1.9f, 0, false); H("chandelier_small", 0.5f, 0.6f, 20, false, 1.75f); L(0.5f, 0.6f, 1.9f, warm, 8f, 9f); L(-1.7f, 0.4f, 1.6f, warm, 6f, 6f); L(-1f, dz - 1.4f, 2f, warm, 4f, 7f);
                H("potted_plants", 1.4f, dz - 0.6f, 180); H("chair_cushion", 1.2f, -2.9f, 200, false); Hang("wall_shelf_full", 3, 0.4f, 1.6f); Hang("painting_a", 3, 3f, 1.75f); Hang("painting_b", 0, 3f, 1.8f); Hang("hanging_herbs", 1, 1f, 2.15f); Hang("painting_a", 2, -3f, 1.75f); foreach (float z in new[] { -4f, 0f, 4f }) Hang("curtain_window", 3, z, 1.9f, true); Hang("curtain_window", 1, -1f, 1.9f, true); Hang("curtain_window", 0, 3f, 1.9f, true);
                switch (index) { case 0: H("barrel_shelf", left + 0.05f, 2.6f, 90); break; case 1: H("loom", left + 0.1f, 2.6f, 90); break; case 2: H("weapon_rack", left + 0.05f, 2.6f, 90); break; case 3: H("cooking_pot", left + 0.2f, 2.4f, 0); H("basket_apples", -2.6f, dz - 0.8f, 100); break; case 4: H("weapon_rack", left + 0.05f, 2.6f, 90); break; case 5: H("washing_tub", left + 0.15f, 2.4f, 40); break; case 7: H("basket_apples", left + 0.2f, 2.0f, 60); H("cooking_pot", left + 0.2f, 2.9f, 0); break; case 8: H("weapon_rack", left + 0.05f, 2.6f, 90); break; default: H("firewood_stack", left + 0.05f, 2.4f, 90); break; }
            }
            else if (k == 1)
            {
                foreach (float x in new[] { -2.9f, -0.6f }) H("bed_quilt", x, back + 0.75f, 0); H("candle_holder", -1.75f, back, 0, false, 0.5f, 0.8f); H("cupboard_open", left, 2f, 90); int kids = KidsIn(index); if (kids > 0) H("bed_quilt", 1.3f, back + 0.6f, 0, true, 0f, 0.92f); else H("mirror_stand", 1.1f, back + 0.15f, 10); if (kids > 1) H("bed_quilt", 1.3f, dz - 0.95f, 180, true, 0f, 0.92f); H("rug_round", 0.2f, 0.6f, 0, false); H("rug_long", -1.75f, back + 2.6f, 0, false); H(odd || kids > 0 ? "toy_horse" : "cradle", kids > 0 ? 1.6f : 1.2f, kids > 0 ? -0.5f : -1.7f, odd ? 40 : 70); H("potted_plants", -2.9f, dz - 0.6f, 180); H("chair_cushion", 1.1f, 1.6f, 220, false); H("washing_tub", 2.9f, back + 0.1f, 0);
                Hang("painting_b", 3, -0.6f, 1.75f); Hang("painting_a", 1, 1f, 1.75f); Hang("painting_a", 0, -1f, 1.75f); Hang("wall_shelf_full", 2, 3.5f, 1.6f); foreach (float z in new[] { -3f, 1f, 4f }) Hang("curtain_window", 3, z, 1.9f, true); foreach (float x in new[] { -2.5f, 1.5f }) { Hang("curtain_window", 1, x, 1.9f, true); Hang("curtain_window", 0, x, 1.9f, true); } L(-1.75f, back + 0.5f, 1.3f, warm, 7f, 8f); L(-0.6f, 1.8f, 2f, warm, 7f, 9f);
            }
            else if (k == 2)
            {
                H("rug_long", -2.2f, back + 1.6f, 0, false); H("rug_round", -0.6f, 1f, 0, false); H("candle_holder", 0.9f, back + 0.1f, 0, false, 0f, 1.5f); H("potted_plants", left + 0.45f, 0.2f, 90); H(odd ? "loom" : "toy_horse", left + 0.35f, 2.9f, odd ? 90 : 40); H("chair_cushion", -0.4f, 2.2f, 160, false); Hang("painting_a", 1, 1f, 1.8f); Hang("painting_b", 2, 3f, 1.8f); Hang("wall_shelf_full", 0, -1f, 1.6f); foreach (float x in new[] { -2.5f, 1.5f }) { Hang("curtain_window", 1, x, 1.9f, true); Hang("curtain_window", 0, x, 1.9f, true); } Hang("curtain_window", 3, 1f, 1.9f, true);
            }
            else
            {
                // the cellars have their own builder (CellarBuilder.cs)
            }
        }

        /// <summary>What a thing looks like when it lies on the ground.</summary>
        static void LootBodies()
        {
            const string dir = "Assets/Game/Resources/Loot"; System.IO.Directory.CreateDirectory(dir);
            foreach (var (name, piece, swap) in new[] { ("bread", "basket_apples", ""), ("potion_red", "loot_potion_red", ""), ("potion_blue", "loot_potion_blue", ""), ("potion_green", "loot_potion_red", "Emerald"), ("skill", "loot_scroll", ""), ("scroll", "loot_scroll", ""), ("ring", "loot_ring", ""), ("amulet", "loot_amulet", ""), ("head", "loot_helmet", ""), ("chest", "loot_chest_armour", ""), ("hands", "loot_gloves", ""), ("legs", "loot_boots", ""), ("shield", "loot_shield", ""), ("ore", "loot_gem", ""), ("material", "loot_gem", "Sapphire"), ("trophy", "loot_belt", ""), ("coins", "loot_coins", "") })
            {
                var g = Old(piece, Vector3.zero, 0, 1f, 0); if (g == null) continue; g.transform.SetParent(null, true); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => { string n = m.name.Replace("Old ", ""); return KeepMat(swap != "" && (n == "Ruby" || n == "Emerald") ? Kind(swap) : m); }).ToArray(); if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(g), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); PrefabUtility.SaveAsPrefabAsset(g, $"{dir}/{name}.prefab"); Object.DestroyImmediate(g);
            }
        }
        static Material KeepMat(Material m) => AssetDatabase.Contains(m) ? m : Overwrite(m, $"{VArt}/{m.name}.mat");
    }
}
