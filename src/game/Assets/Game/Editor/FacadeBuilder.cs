using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The outside of the houses: trade signs, awnings, flower boxes, roses, barrels, tubs, roof things (made by tools/blender/facade.py).
    /// Dressed are the walls the game camera can see. Wall things belong to their wall and step aside with it; roof things to the roof.
    /// </summary>
    public static partial class CryptBuilder
    {
        static readonly string[] Trades = { "sign_mug", "sign_spool", "sign_shield", "sign_bread", "sign_bow", "sign_leaf", "sign_pick", "sign_wheat", "sign_anvil" };
        /// <summary>Room for a thing at a house wall: off the roads, the brook, the gates and everything placed before.</summary>
        static bool YardFree(float x, float z, float rad)
        {
            if (!NearLand(x, z) || Line(Brook, x, z) < 2.6f + rad) return false; foreach (var p in Roads) if (Line(p, x, z) < 1.1f + rad) return false; foreach (var g in Doors) if ((V2(g.x, g.z) - V2(x, z)).magnitude < 3.4f + rad) return false;
            foreach (var t in _taken) if ((V2(t.x, t.z) - V2(x, z)).sqrMagnitude < (t.y + rad) * (t.y + rad)) return false; return !InHome(x, z, rad * 0.4f);
        }

        static void Outside(int index, Transform h, Action<int, GameObject, Vector3> wall, List<Renderer> roof, List<Renderer> leaves)
        {
            int seed = Homes[index].seed, D = Homes[index].depth; float dz = D / 2f, yaw0 = h.eulerAngles.y; const float doorX = -1f; var toCam = Quaternion.Euler(0, 45, 0) * Vector3.back;
            GameObject Set(string id, Vector3 at, float yaw, float size = 1f) { var g = Old(id, h.TransformPoint(at), yaw0 + yaw, size * HS, 0); if (g != null) g.transform.SetParent(h, true); return g; }
            void Body(GameObject g, float shrink = 0.9f) { if (g == null) return; var b = Measure(g); var c = new GameObject("Body of " + g.name); c.transform.SetParent(_lv.transform); c.transform.position = b.center; var k = c.AddComponent<BoxCollider>(); k.size = new Vector3(b.size.x * shrink * 0.85f, b.size.y, b.size.z * shrink * 0.85f); Take(b.center.x, b.center.z, Mathf.Max(b.size.x, b.size.z) * 0.45f); }
            var sides = new[] { (n: Vector3.forward, yaw: 0f, segs: 4, half: dz, along: Vector3.right), (n: Vector3.back, yaw: 180f, segs: 4, half: dz, along: Vector3.left), (n: Vector3.right, yaw: 90f, segs: D / 2, half: HW / 2, along: Vector3.back), (n: Vector3.left, yaw: -90f, segs: D / 2, half: HW / 2, along: Vector3.forward) };
            bool Seen(int s) => Vector3.Dot(h.TransformDirection(sides[s].n), toCam) > 0.1f; bool Window(int s, int j, int k) => !(k == 0 && s == 0 && j == 1) && (j + s + k + seed) % 2 == 0;
            Vector3 At(int s, int j, float y, float off) => sides[s].n * (sides[s].half + off) + sides[s].along * ((j - (sides[s].segs - 1) * .5f) * 2f) + Vector3.up * y;

            // the door: what the house is for
            wall(1, Set(Trades[index], new Vector3(doorX + 1.35f, HF + 2.35f, dz + 0.12f), 0), Vector3.forward); if (index is 0 or 1 or 3) wall(1, Set("awning", new Vector3(doorX, HF + 2.45f, dz + 0.12f), 0, 0.92f), Vector3.forward);
            foreach (float x in index % 2 == 0 ? new[] { -1.65f, 1.65f } : new[] { -1.65f }) { var p = h.TransformPoint(new Vector3(doorX + x, 0, dz + 0.72f)); if (!YardFree(p.x, p.z, 0.35f)) continue; Body(Set("tree_tub", new Vector3(doorX + x, 0.06f, dz + 0.72f), x * 40, 0.85f)); }
            // the doors look at the square, away from the camera: a second, bigger sign on the wall that is in the picture
            { int s = Enumerable.Range(1, 3).OrderByDescending(q => Vector3.Dot(h.TransformDirection(sides[q].n), toCam)).First(); int j = Enumerable.Range(0, sides[s].segs).Where(q => !Window(s, q, 1)).OrderBy(q => Mathf.Abs(q - (sides[s].segs - 1) * .5f)).First(); wall(2, Set(Trades[index], At(s, j, HF + 3.1f, 0.12f), sides[s].yaw, 1.7f), sides[s].n); if (index is 0 or 1 or 3 or 6) wall(3, Set("pennants", sides[s].n * (sides[s].half + 0.36f) + Vector3.up * (HF + 7.95f), sides[s].yaw, sides[s].segs * 0.2f), sides[s].n); }
            // flowers under the windows, roses where a wall is bare, a string of flags on the houses that sell something
            int roses = 0; for (int s = 0; s < 4; s++) { if (!Seen(s)) continue; for (int k = 0; k < 3; k++) for (int j = 0; j < sides[s].segs; j++) {
                bool wide = k == 0 && seed % 3 == 1 || (seed + k) % 2 == 0; if (Window(s, j, k)) { if ((j / 2 + s + k + index) % 3 != 2) wall(k + 1, Set("window_box", At(s, j, HF + k * 3f + 0.66f, 0.1f), sides[s].yaw, wide ? 0.95f : 0.7f), sides[s].n); }
                else if (k == 0 && roses < 1 && (j + s) % 2 == 0 && !(s == 0 && j <= 2)) { var g = Set("rose_trellis", At(s, j, 0.1f, 0.14f), sides[s].yaw); if (g != null) { leaves.AddRange(g.GetComponentsInChildren<Renderer>()); roses++; } } } }
            if (index is 0 or 3 or 5) wall(2, Set("pennants", new Vector3(0, HF + 4.95f, dz + 0.34f), 0, 0.8f), Vector3.forward);

            // along the walls: goods, tools, a bench
            string[] goods = index switch { 0 => new[] { "barrel_stack", "house_bench", "firewood_stack" }, 1 => new[] { "house_bench", "washing_tub", "wheelbarrow" }, 2 => new[] { "barrel_stack", "firewood_stack", "house_bench" }, 3 => new[] { "market_crates", "barrel_stack", "house_bench" }, 4 => new[] { "firewood_stack", "barrel_stack", "wheelbarrow" }, 5 => new[] { "wheelbarrow", "market_crates", "house_bench" }, 7 => new[] { "wheelbarrow", "house_bench", "market_crates" }, 8 => new[] { "firewood_stack", "barrel_stack", "house_bench" }, _ => new[] { "barrel_stack", "market_crates", "firewood_stack" } };
            int next = 0, put = 0; for (int pass = 0; pass < 2; pass++) foreach (int s in new[] { 0, 2, 3, 1 }) for (int j = 0; j < sides[s].segs; j++)
            {
                if (next >= goods.Length || Seen(s) != (pass == 0) || s == 0 && j <= 2 && j > 0 || (j + s + index) % 2 != 0) continue; var at = At(s, j, 0.06f, 0.75f); var w = h.TransformPoint(at); if (!YardFree(w.x, w.z, 0.9f)) continue; Body(Set(goods[next], at, sides[s].yaw)); next++; put++;
            }
            if (index % 2 == 0) { int s = Seen(2) ? 2 : 3; for (int j = sides[s].segs - 1; j >= 0; j--) if (!Window(s, j, 0) && !Window(s, j, 1)) { wall(1, Set("ladder", At(s, j, 0.06f, 0.16f), sides[s].yaw), sides[s].n); break; } }

            // the roof: from the camera's height it is half of the picture
            float top = HF + 9f; var tiles = roof.FirstOrDefault(r => r != null && r.name.StartsWith("Roof_RoundTiles")) ?? roof.FirstOrDefault(); float ridge = tiles != null ? h.InverseTransformPoint(tiles.bounds.max).y : top + 3f;
            void Up(GameObject g) { if (g != null) roof.AddRange(g.GetComponentsInChildren<Renderer>()); }
            if (index is 0 or 4 or 6) Up(Set("weather_vane", new Vector3(0, ridge - 0.12f, dz - 0.9f), 40f + index * 25f, 1.25f)); if (index is 2 or 5 or 7) Up(Set("stork_nest", new Vector3(0, ridge - 0.12f, -dz * 0.35f), 60f, 1.15f)); if (index is 1 or 3) Up(Set("cat_asleep", new Vector3(0, ridge - 0.05f, dz * 0.3f), 30f, 1.5f));
            foreach (int sx in new[] { -1, 1 }) { if (Vector3.Dot(h.TransformDirection(Vector3.right * sx), toCam) < -0.35f) continue; foreach (float z in D > 11 ? new[] { -D * 0.2f, D * 0.2f } : new[] { D * 0.06f }) if (sx < 0 || z > 0) Up(Kit("Roof_Dormer_RoundTile", h, new Vector3(sx * HW * 0.27f, top + (ridge - top) * 0.32f, z), sx * 90)); }
            Debug.Log($"[outside] {HouseNames[index]}: ridge {ridge:0.0}, goods {put}, roses {roses}");
        }

        /// <summary>Washing between the houses, where there is room.</summary>
        static void Washing()
        {
            foreach (var (x, z, yaw) in new[] { (-29f, -21f, 70f), (0f, -31f, 170f), (13f, -34f, 120f) }) for (int i = 0; i < 80; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = 9f * Mathf.Sqrt(i / 80f), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (!Free(px, pz, 2.1f)) continue; Old("washing_line", new Vector3(px, 0, pz), yaw, 1f, 0, 2.2f); foreach (int s in new[] { -1, 1 }) Solid(_lv, "Washing pole", new Vector3(px, 1, pz) + Quaternion.Euler(0, yaw, 0) * Vector3.right * 2.05f * s, new Vector3(0.2f, 2f, 0.2f)); break;
            }
        }
    }
}
