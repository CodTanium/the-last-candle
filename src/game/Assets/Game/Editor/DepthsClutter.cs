using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The small things that say who lived here: full bookcases, heaps of books, candles, bones, dead guards, rugs, banners, chains (tools/blender/objects_small.py).
    /// Each room gets things that fit its story. They go only where the colliders say the place is free; flat and small ones have no collider, so nobody trips.
    /// </summary>
    public static partial class CryptBuilder
    {
        /// <summary>A bookcase full of books, 2.5 m high, with one plain box as collider (it can stand or fall).</summary>
        static GameObject Bookcase(Vector3 at, float yaw, GameObject level = null)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/Props/hall_bookcase.prefab"); if (p == null) return Prop(level ?? _lv, "wooden_bookshelf_worn", at, yaw, 2.5f, true);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); g.name = "Bookcase"; g.transform.SetParent((level ?? _lv).transform);
            foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); var b = Measure(g); var box = g.AddComponent<BoxCollider>(); box.center = g.transform.InverseTransformPoint(b.center); box.size = b.size; g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); return g;
        }

        /// <summary>The camera hangs far away: what is hand-sized is made a bit bigger, as other isometric games do.</summary>
        static readonly Dictionary<string, float> Tiny = new Dictionary<string, float> { { "hall_bones", 1.3f }, { "hall_book_pile", 1.35f }, { "hall_dead_guard", 1.3f }, { "hall_weapons", 1.2f }, { "hall_chains", 1.15f }, { "hall_candles", 1.15f }, { "hall_pots", 1.15f }, { "hall_banner", 1.2f }, { "hall_rug", 1.25f } };

        static void Clutter(Rect landing, Rect[] rooms, Rect crypt)
        {
            Physics.SyncTransforms(); var put = new List<Vector3>(); var bad = _map.Holes.Concat(_map.Water).ToList(); var count = new SortedDictionary<string, int>();
            bool Clear(float x, float z, float rad, float door, float low = 0.12f)
            {
                var p = new Vector3(x, 0, z); if (_doorsAt.Any(d => (d - p).sqrMagnitude < (door + rad) * (door + rad)) || bad.Any(h => RR(h.xMin - rad - 0.5f, h.xMax + rad + 0.5f, h.yMin - rad - 0.5f, h.yMax + rad + 0.5f).Contains(new Vector2(x, z)))) return false;
                return put.All(q => (new Vector2(q.x, q.z) - new Vector2(x, z)).magnitude > q.y + rad) && !Physics.CheckBox(new Vector3(x, low + 0.8f, z), new Vector3(rad, 0.8f, rad), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            }
            GameObject Put(string id, float x, float z, float rad, float yaw, bool solid, float size = 1f, bool lamp = true)
            {
                if (Tiny.TryGetValue(id, out var up)) size *= up; var g = Thing(id, new Vector3(x, 0, z), yaw, size, solid); if (g == null) return null; if (!solid) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var l in g.GetComponentsInChildren<Light>()) { l.enabled = lamp; l.color = new Color(1f, 0.62f, 0.3f); l.intensity = id == "hall_candles" ? 1.3f : 1.6f; l.range = 5f; l.transform.position += Vector3.up * 0.2f; }
                put.Add(new Vector3(x, rad, z)); count[id] = (count.TryGetValue(id, out var n) ? n : 0) + 1; Physics.SyncTransforms(); return g;
            }
            var all = new List<Rect> { landing }; all.AddRange(rooms); all.Add(crypt);
            foreach (var r in all)
            {
                int n = System.Array.IndexOf(rooms, r); bool library = n == 2, forge = n == 3, wet = n == 1, nave = n > 3 && r.width > 27.5f && r.height > 25f, home = r == landing, boss = r == crypt; float area = r.width * r.height;   // rooms: 0 ossuary, 1 cistern, 2 library, 3 forge, then the vault and the wings
                (float x, float z, float yaw) Side(char s, float t, float off) => s == 'N' ? (Mathf.Lerp(r.xMin + 1, r.xMax - 1, t), r.yMax - off, 180f) : s == 'E' ? (r.xMax - off, Mathf.Lerp(r.yMin + 1, r.yMax - 1, t), 270f) : s == 'S' ? (Mathf.Lerp(r.xMin + 1, r.xMax - 1, t), r.yMin + off, 0f) : (r.xMin + off, Mathf.Lerp(r.yMin + 1, r.yMax - 1, t), 90f);
                void Wall(string id, string sides, float off, float rad, bool solid, int times = 1, float turn = 12f) { for (int k = 0; k < times; k++) for (int i = 0; i < 40; i++) { var (x, z, yaw) = Side(sides[_rng.Next(sides.Length)], R(0, 1), off); if (!Clear(x, z, rad, 2.7f)) continue; Put(id, x, z, rad, yaw + R(-turn, turn), solid); break; } }
                void Floor(string id, float rad, int times, float size = 1f, bool lamp = true) { for (int k = 0; k < times; k++) for (int i = 0; i < 40; i++) { float x = R(r.xMin + 2, r.xMax - 2), z = R(r.yMin + 2, r.yMax - 2); if (!Clear(x, z, rad, 1.6f)) continue; Put(id, x, z, rad, R(0, 360), false, size * R(0.9f, 1.1f), lamp); break; } }
                void High(string id, int times, float gap) { for (int k = 0; k < times; k++) for (int i = 0; i < 40; i++) { var (x, z, yaw) = Side("NE"[_rng.Next(2)], R(0.04f, 0.96f), 0.3f); if (!Clear(x, z, 0.25f, 3f, 1.1f) || put.Any(q => (new Vector2(q.x, q.z) - new Vector2(x, z)).magnitude < gap)) continue; var g = Put(id, x, z, 0.1f, yaw, false); if (g == null) break; g.transform.position += Vector3.up * 0.35f; var at = new Vector3(x, 1f, z); var wall = _lv.GetComponentsInChildren<Cutaway>().Where(c => c.Box.Contains(at) || c.Box.Contains(at + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.4f)).FirstOrDefault(); if (wall != null) g.transform.SetParent(wall.transform, true); break; } }
                int big = Mathf.RoundToInt(area / 260f);
                if (home) { Wall("hall_feast", "E", 1.2f, 1.1f, true, 1, 3); Wall("hall_alchemy", "NE", 0.9f, 0.8f, true, 1, 2); Floor("hall_rug", 1.1f, 1); Wall("hall_crates", "SW", 1.1f, 0.8f, true); High("hall_banner", 2, 3f); Wall("hall_book_pile", "NESW", 1f, 0.5f, false); continue; }
                if (boss) { Wall("hall_dead_guard", "NESW", 0.8f, 0.5f, false, 4); Wall("hall_candles", "NE", 1.1f, 0.5f, false, 3); High("hall_banner", 3, 3f); Floor("hall_bones", 0.6f, 3); Floor("hall_weapons", 0.7f, 2); continue; }
                if (library) { Floor("hall_rug", 1.2f, 2); Wall("hall_alchemy", "NE", 0.9f, 0.8f, true, 1, 2); Wall("hall_book_pile", "NESW", 1.1f, 0.5f, false, 4); Floor("hall_book_pile", 0.6f, 4, 1f, false); Wall("hall_candles", "NE", 1.1f, 0.5f, false, 1); High("hall_cobweb", 2, 3f); continue; }
                if (forge) { Wall("hall_crates", "NESW", 1.1f, 0.8f, true, 2); Floor("hall_weapons", 0.7f, 4); High("hall_chains", 4, 2.5f); Wall("hall_dead_guard", "NE", 0.8f, 0.5f, false, 1); continue; }
                // the others: a dead guard against the wall, bones on the floor, jars, heaps of fallen stone, chains, webs
                Wall("hall_dead_guard", "NE", 0.8f, 0.5f, false, 1 + big / 2); Floor("hall_bones", 0.6f, 1 + big); Floor("hall_weapons", 0.7f, big); Wall("hall_pots", "NESW", 1f, 0.6f, true, wet ? 1 : 1 + big / 2, 180); Wall("hall_rubble", "NESW", 1.2f, 0.7f, true, 1 + big / 2, 180);
                High(nave ? "hall_banner" : "hall_chains", 1 + big, 3f); High("hall_cobweb", 1 + big / 2, 3f); if (nave) { Floor("hall_rug", 1.1f, 2); Wall("hall_candles", "NE", 1.1f, 0.5f, false, 2); Floor("hall_book_pile", 0.6f, 2, 0.8f, false); } else if (!wet) Wall("hall_crates", "NESW", 1.1f, 0.8f, true); Wall("hall_candles", "NE", 1.1f, 0.5f, false, 1);
            }
            Debug.Log("[halls] small things: " + string.Join(", ", count.Select(c => c.Key.Substring(5) + " " + c.Value)));
        }

        /// <summary>The same small things in Cinderhold: guards who met the dragon, broken arms, crates, banners. The way through the middle stays open.</summary>
        static void FortressClutter(float up)
        {
            Physics.SyncTransforms(); var put = new List<Vector3>(); int made = 0;
            void Scatter(string id, float rad, int times, float x0, float x1, float z0, float z1, float y, bool solid, float yaw = -1)
            {
                for (int k = 0; k < times; k++) for (int i = 0; i < 40; i++)
                {
                    float x = R(x0, x1), z = R(z0, z1); var at = W3(x, z, y); if (solid && Mathf.Abs(x) < 6) continue; if (put.Any(q => (new Vector2(q.x, q.z) - new Vector2(at.x, at.z)).magnitude < q.y + rad) || Physics.CheckBox(at + Vector3.up * 1.1f, new Vector3(rad, 0.8f, rad), Turn45, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var g = Thing(id, at, (yaw < 0 ? R(0, 360) : yaw + R(-14, 14)) + 45, (Tiny.TryGetValue(id, out var up2) ? up2 : 1f) * R(1f, 1.15f), solid); if (g == null) return; if (!solid) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                    foreach (var l in g.GetComponentsInChildren<Light>()) { l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 1.5f; l.range = 5f; l.transform.position += Vector3.up * 0.2f; } put.Add(new Vector3(at.x, rad, at.z)); made++; Physics.SyncTransforms(); break;
                }
            }
            foreach (var (x0, x1, z0, z1, y, much) in new[] { (-19f, 19f, 38f, 68f, 0f, 3), (-19f, 19f, 78f, 103f, up, 3), (-18f, 18f, 106f, 118f, up, 1), (26f, 47f, 45f, 65f, 0f, 2) })
            {
                Scatter("hall_bones", 0.7f, much + 1, x0, x1, z0, z1, y, false); Scatter("hall_weapons", 0.8f, much, x0, x1, z0, z1, y, false); Scatter("hall_rubble", 0.9f, much, x0, x1, z0, z1, y, true);
                if (much < 2) continue; foreach (var s in new[] { -1, 1 }) { float w = s < 0 ? x0 : x1; Scatter("hall_dead_guard", 0.6f, 1, w - 1.2f, w + 1.2f, z0, z1, y, false, -s * 90); Scatter(s < 0 ? "hall_crates" : "hall_pots", 0.9f, 1, w - 1f, w + 1f, z0, z1, y, true, -s * 90); }
            }
            Scatter("hall_feast", 1.2f, 1, 13f, 18f, 80f, 100f, up, true, 270); Scatter("hall_rug", 1.4f, 2, -8f, 8f, 78f, 100f, up, false, 180); Scatter("hall_crates", 0.9f, 1, -11f, -8f, -6f, 0f, 0f, true, 90); Debug.Log($"[fortress] {made} small things");
        }

        /// <summary>The same makers' things in the seven houses, along the walls where nothing stands yet; doors, stairs, beds, seats and the people keep their room.</summary>
        static int _homeThings;
        static void HomeClutter(int index, int k, Transform h, House.Level lv, float y, float dz)
        {
            Physics.SyncTransforms(); var keep = new List<Vector2> { new Vector2(-1, dz), new Vector2(-1, dz - 1.4f), new Vector2(3, -2.6f), new Vector2(3, 2.6f), new Vector2(-2.2f, 0.45f), new Vector2(-1.77f, -0.9f) }; foreach (var r in Residents) if (r.house == index && r.floor == k) keep.Add(new Vector2(r.x, r.z));
            if (k == 1) { keep.Add(new Vector2(-2.2f, -dz + 3.2f)); keep.Add(new Vector2(-0.7f, -dz + 3.2f)); }
            void N(string id, float wide, float deep, bool solid, float size = 0.9f)
            {
                float off = deep / 2 + 0.3f; for (int i = 0; i < 90; i++)
                {
                    int wall = _rng.Next(3); float x = wall == 0 ? -4f + off : R(-3.3f + wide / 2, 1.3f - wide / 2), z = wall == 0 ? R(-dz + 0.4f + wide / 2, dz - 0.4f - wide / 2) : wall == 1 ? -dz + off : dz - off, yaw = wall == 0 ? 90 : wall == 1 ? 0 : 180;
                    if (keep.Any(q => (q - new Vector2(x, z)).magnitude < Mathf.Max(wide, deep) / 2 + 0.75f)) continue; var at = h.TransformPoint(new Vector3(x, y, z)); var turn = Quaternion.Euler(0, h.eulerAngles.y + yaw, 0);
                    if (Physics.CheckBox(at + Vector3.up * 0.95f, new Vector3(wide / 2 + 0.05f, 0.75f, deep / 2 + 0.02f) * HS * 0.95f, turn, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var g = id == "hall_bookcase" ? Bookcase(at, turn.eulerAngles.y) : Thing(id, at, turn.eulerAngles.y, size, solid); if (g == null) return; if (id == "hall_bookcase") g.transform.localScale *= 0.92f; if (!solid) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var l in g.GetComponentsInChildren<Light>()) l.intensity = 1f;
                    g.transform.SetParent(lv.In.transform, true); keep.Add(new Vector2(x, z)); _homeThings++; Physics.SyncTransforms(); return;
                }
            }
            if (k == 0) { if (index == 0) { N("hall_feast", 2.2f, 0.95f, true, 0.85f); N("hall_crates", 1.6f, 1.1f, true, 0.8f); } if (index == 5) { N("hall_alchemy", 1.6f, 0.7f, true); N("hall_book_pile", 0.9f, 0.8f, false, 0.8f); } if (index == 3 || index == 6) N("hall_crates", 1.6f, 1.1f, true, 0.8f); if (index == 1) N("hall_pots", 1f, 1f, true, 0.8f); if (index == 2 || index == 4) N("hall_weapons", 1.6f, 1.2f, false, 0.8f); }
            else if (k == 1) { N("hall_bookcase", 1.45f, 0.45f, true); N("hall_book_pile", 0.9f, 0.8f, false, 0.8f); }
            else if (k == 2) { N("hall_bookcase", 1.45f, 0.45f, true); N("hall_book_pile", 0.9f, 0.8f, false, 0.9f); if (index % 2 == 1) N("hall_crates", 1.6f, 1.1f, true, 0.8f); if (index == 5) N("hall_alchemy", 1.6f, 0.7f, true); }
            else { N("hall_pots", 1.1f, 1f, true); N("hall_crates", 1.6f, 1.1f, true, 0.85f); if (index == 5 || index == 1) N("hall_alchemy", 1.6f, 0.7f, true); else if (index % 2 == 0) N("hall_weapons", 1.6f, 1.2f, false, 0.8f); }
            if (index == 6 && k == 2) Debug.Log($"[village] {_homeThings} more things in the houses");
        }
    }
}
