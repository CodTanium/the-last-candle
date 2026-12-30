using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Nobody walks through a thing. After the walking map of a scene is made, every drawn piece is cut into small cells in its own direction; a cell with something at body height (0.35 m to 1.4 m over the floor) where one can still walk
    /// is a hole. Fit() closes the holes with invisible boxes exactly as large as the piece and makes the walking map again. All builders call it as their last step; ThroughTest only counts.
    /// </summary>
    public static class SolidFit
    {
        const float C = 0.2f, Low = 0.35f, High = 1.4f;
        /// <summary>What one may walk through: plants that bend, cloth, light, dirt on the floor.</summary>
        static readonly string[] Soft = { "grass", "flower", "fern", "leaf", "leaves", "water", "fall", "river", "smoke", "mist", "fog", "rug", "carpet", "cloth", "banner", "rope", "chain", "light", "glow", "flame", "neon", "ivy", "moss", "petal", "crop_", "reed", "surface", "shadow", "puddle", "crack", "litter", "pebble", "bush", "elephant_ear", "banana", "monstera", "heliconia", "calathea", "orchid", "pitcher", "bromeliad", "vine", "lily", "steam", "rising code", "claw_marks", "cobweb", "barnacle", "candle", "veil", "ball", "moon shaft", "blade", "rod", "door", "portcullis", "arena wall", "arena trim", "gate arch", "cave dark" };
        /// <summary>Things one stands on or steps into: only what is higher than the hips stops anybody.</summary>
        static readonly string[] Tread = { "portal_", "temple", "plaza", "terrace", "steps", "stair", "bridge", "bank", "summit", "spur", "ground", "cave_hall", "dragon_cave", "cave_mouth" };
        public sealed class Hole { public string Name; public Renderer R; public Transform Under; public float Yaw; public Vector3 Origin; public readonly Dictionary<(int, int), Vector2> Cells = new Dictionary<(int, int), Vector2>(); public Vector3 At; }

        static bool Moves(Component r)
        {
            for (var t = r.transform; t != null; t = t.parent) { if (t.GetComponent<Rigidbody>() || t.GetComponent<Animator>() || t.GetComponent<NavMeshAgent>()) return true; foreach (var m in t.GetComponents<MonoBehaviour>()) if (m != null && m.GetType().Name is "Villager" or "Grazer" or "Npc" or "Door" or "Portcullis" or "Critter" or "Gate" or "Lift" or "Train" or "Caravan") return true; } return false;
        }

        public static List<Hole> Find(Transform root = null)
        {
            Physics.SyncTransforms(); var list = new List<Hole>(); var nav = NavMesh.CalculateTriangulation(); if (nav.vertices.Length == 0) return list;
            var near = new Dictionary<(int, int), Vector2>(); for (int i = 0; i < nav.indices.Length; i += 3) { Vector3 a = nav.vertices[nav.indices[i]], d = nav.vertices[nav.indices[i + 1]], e = nav.vertices[nav.indices[i + 2]], lo = Vector3.Min(a, Vector3.Min(d, e)), hi = Vector3.Max(a, Vector3.Max(d, e)); for (int x = Mathf.FloorToInt(lo.x); x <= Mathf.FloorToInt(hi.x); x++) for (int z = Mathf.FloorToInt(lo.z); z <= Mathf.FloorToInt(hi.z); z++) near[(x, z)] = near.TryGetValue((x, z), out var o) ? new Vector2(Mathf.Min(o.x, lo.y), Mathf.Max(o.y, hi.y)) : new Vector2(lo.y, hi.y); }
            bool Near(Vector3 q) => near.TryGetValue((Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.z)), out var o) && q.y > o.x && q.y < o.y + High + 0.3f; bool Any(Bounds q) { for (int x = Mathf.FloorToInt(q.min.x); x <= Mathf.FloorToInt(q.max.x); x++) for (int z = Mathf.FloorToInt(q.min.z); z <= Mathf.FloorToInt(q.max.z); z++) if (near.TryGetValue((x, z), out var o) && q.max.y > o.x && q.min.y < o.y + High + 0.3f) return true; return false; }
            foreach (var r in root != null ? root.GetComponentsInChildren<MeshRenderer>() : Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled) continue; var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; if (m == null) continue; var par = r.transform.parent; string n = (r.name + " " + (par ? par.name : "") + " " + m.name).ToLowerInvariant(); if (Soft.Any(n.Contains)) continue;
                var b = r.bounds; if (b.size.y < Low || !Any(b) || Moves(r)) continue; float low = Tread.Any(n.Contains) ? 0.9f : Low; var h = new Hole { Name = r.name, R = r, Under = par, Yaw = r.transform.eulerAngles.y, Origin = new Vector3(r.transform.position.x, 0, r.transform.position.z) };
                Vector3[] v; int[] t; try { v = m.vertices; t = m.triangles; } catch { continue; } if (v.Length == 0) continue; var inv = Quaternion.Euler(0, -h.Yaw, 0); var M = r.localToWorldMatrix; var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = inv * (M.MultiplyPoint3x4(v[i]) - h.Origin);
                var floor = new Dictionary<(int, int, int), float>(); var back = Quaternion.Euler(0, h.Yaw, 0);
                void One(Vector3 p)
                {
                    if (!Near(back * p + h.Origin)) return; int x = Mathf.FloorToInt(p.x / C), z = Mathf.FloorToInt(p.z / C), y = Mathf.FloorToInt(p.y / 1.5f); if (!floor.TryGetValue((x, z, y), out float f))
                    {
                        f = float.NaN; var c = back * new Vector3((x + 0.5f) * C, 0, (z + 0.5f) * C) + h.Origin; for (int k = 0; k < 3 && float.IsNaN(f); k++) { c.y = (y + 1) * 1.5f - 0.75f * k - 0.6f; if (NavMesh.SamplePosition(c, out var hit, 0.75f, NavMesh.AllAreas) && new Vector2(hit.position.x - c.x, hit.position.z - c.z).sqrMagnitude < 0.0025f) f = hit.position.y; } floor[(x, z, y)] = f;
                    }
                    if (float.IsNaN(f) || p.y < f + low || p.y > f + High) return; h.Cells[(x, z)] = new Vector2(f, Mathf.Max(p.y, h.Cells.TryGetValue((x, z), out var o) ? o.y : 0f)); h.At = back * p + h.Origin;
                }
                for (int i = 0; i < t.Length; i += 3) { Vector3 a = w[t[i]], d = w[t[i + 1]] - a, e = w[t[i + 2]] - a; int s = Mathf.Clamp((int)(Mathf.Max(d.magnitude, e.magnitude, (d - e).magnitude) / (C * 0.9f)) + 1, 1, 90); if (s == 1) { One(a + (d + e) / 3f); continue; } for (int x = 0; x <= s; x++) for (int y = 0; y <= s - x; y++) One(a + d * x / s + e * y / s); }
                if (h.Cells.Count >= 3) list.Add(h);
            }
            return list;
        }

        static string Short(Hole h) { string k = h.Under != null && (h.Name.StartsWith("Mesh") || h.Name.StartsWith("LOD")) ? h.Under.name : h.Name; return k.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' ', '(', ')'); }
        public static string Report(List<Hole> l, int max = 60) { var sb = new StringBuilder($"holes: {l.Count} pieces, {l.Sum(h => h.Cells.Count) * C * C:0.0} m2\n"); foreach (var g in l.GroupBy(Short).OrderByDescending(g => g.Sum(h => h.Cells.Count)).Take(max)) sb.Append($"{g.Key} x{g.Count()} {g.Sum(h => h.Cells.Count) * C * C:0.0}m2 {g.First().At.x:0},{g.First().At.y:0.0},{g.First().At.z:0}\n"); return sb.ToString(); }

        /// <summary>Every place one can reach from the start: the floor in pieces, and everything one has to come to (people, work, doors, chests, monsters).</summary>
        static List<(Vector3 p, float area, string name, Vector3[] way)> Reach(Vector3 from, Transform level)
        {
            var l = new List<(Vector3, float, string, Vector3[])>(); var path = new NavMeshPath(); if (!NavMesh.SamplePosition(from, out var s, 5f, NavMesh.AllAreas)) return l; bool Can(Vector3 p) => NavMesh.CalculatePath(s.position, p, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            var tri = NavMesh.CalculateTriangulation(); for (int i = 0; i < tri.indices.Length; i += 3) { Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]]; float area = Vector3.Cross(b - a, c - a).magnitude / 2; if (area > 0.8f && Can((a + b + c) / 3)) l.Add(((a + b + c) / 3, area, "", null)); }
            foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (m.GetType().Namespace == "TypeO" && m.GetType().Name is not ("Veil" or "Flicker" or "Outland") && NavMesh.SamplePosition(m.transform.position, out var h, 1.6f, NavMesh.AllAreas) && Can(h.position)) l.Add((h.position, 0f, m.GetType().Name + " " + m.name, path.corners)); foreach (var z in Object.FindObjectsByType<RoomZone>(FindObjectsSortMode.None)) foreach (var k in z.Packs.Concat(z.Night)) if (NavMesh.SamplePosition(k.At, out var h, 1.6f, NavMesh.AllAreas) && Can(h.position)) l.Add((h.position, 0f, "Pack " + k.Id, path.corners)); return l;
        }

        static readonly Collider[] Touch = new Collider[128];
        /// <summary>The last step of a builder. A piece that would close the way to somebody or something is opened again and named; floor where nothing is may be lost, it is only counted.</summary>
        public static string Fit(NavMeshSurface surface)
        {
            Craft.Dress();
            var level = surface.transform; var start = Object.FindFirstObjectByType<PlayerStart>(); var from = start != null ? start.transform.position : Vector3.zero; var holes = Find(); var was = Reach(from, level); int boxes = 0; var made = new List<GameObject>();
            var root = new GameObject("Solid").transform; root.SetParent(level, false); root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var h in holes)
            {
                bool own = h.R.transform.IsChildOf(level); var g = new GameObject("Solid " + Short(h)); g.transform.SetParent(own ? root : h.Under, true); g.transform.SetPositionAndRotation(h.Origin, Quaternion.Euler(0, h.Yaw, 0)); made.Add(g); var left = new HashSet<(int, int)>(h.Cells.Keys);
                foreach (var k in h.Cells.Keys.OrderBy(k => k.Item2).ThenBy(k => k.Item1))
                {
                    if (!left.Contains(k)) continue; float f = h.Cells[k].x; bool Ok(int x, int z) => left.Contains((x, z)) && Mathf.Abs(h.Cells[(x, z)].x - f) < 0.3f; int x1 = k.Item1; while (Ok(x1 + 1, k.Item2)) x1++; int z1 = k.Item2; while (Enumerable.Range(k.Item1, x1 - k.Item1 + 1).All(x => Ok(x, z1 + 1))) z1++;
                    float top = f; for (int x = k.Item1; x <= x1; x++) for (int z = k.Item2; z <= z1; z++) { top = Mathf.Max(top, h.Cells[(x, z)].y); left.Remove((x, z)); }
                    var size = new Vector3((x1 - k.Item1 + 1) * C, top - f + 0.3f, (z1 - k.Item2 + 1) * C); var mid = new Vector3((k.Item1 + x1 + 1) * C / 2, (top + f - 0.3f) / 2, (k.Item2 + z1 + 1) * C / 2); var c = g.AddComponent<BoxCollider>(); c.size = size; c.center = mid; boxes++;
                }
                if (own) continue; var o = g.AddComponent<NavMeshObstacle>(); var all = g.GetComponents<BoxCollider>(); var bb = new Bounds(all[0].center, all[0].size); foreach (var c in all) bb.Encapsulate(new Bounds(c.center, c.size)); o.shape = NavMeshObstacleShape.Box; o.center = bb.center; o.size = bb.size; o.carving = true;   // comes and goes with its set (the rings of the arena)
            }
            Physics.SyncTransforms(); surface.BuildNavMesh(); var opened = new List<string>(); var lost = new List<(Vector3 p, float area, string name, Vector3[] way)>();
            for (int round = 0; round < 4; round++)
            {
                NavMesh.SamplePosition(from, out var s, 5f, NavMesh.AllAreas); var path = new NavMeshPath(); lost.Clear();
                foreach (var w in was) { if (!NavMesh.SamplePosition(w.p, out var h, w.name == "" ? 0.3f : 1.8f, NavMesh.AllAreas)) { if (w.name != "") lost.Add(w); continue; } if (!(NavMesh.CalculatePath(s.position, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)) lost.Add(w); }
                var open = new HashSet<BoxCollider>(); foreach (var l in lost) if (l.way != null) for (int i = 0; i < l.way.Length; i++) for (float k = 0; k < 1f; k += i + 1 < l.way.Length ? 0.4f / Mathf.Max(0.4f, (l.way[i + 1] - l.way[i]).magnitude) : 1f) { var q = i + 1 < l.way.Length ? Vector3.Lerp(l.way[i], l.way[i + 1], k) : l.way[i]; int n = Physics.OverlapSphereNonAlloc(q + Vector3.up * 0.7f, 0.65f + 0.2f * round, Touch); for (int c = 0; c < n; c++) if (Touch[c] is BoxCollider b && b.name.StartsWith("Solid ")) open.Add(b); }
                if (open.Count == 0) break; foreach (var c in open) { opened.Add($"{c.name.Substring(6)} {c.bounds.center.x:0},{c.bounds.center.z:0}"); Object.DestroyImmediate(c); } Physics.SyncTransforms(); surface.BuildNavMesh();
            }
            string text = $"[solid] {holes.Count} pieces, {boxes} boxes, opened again {opened.Count}, lost {lost.Count} ({lost.Sum(l => l.area):0} m2)\nopened: {string.Join("; ", opened.Distinct().Take(60))}\nlost: {string.Join("; ", lost.OrderByDescending(l => l.name != "").ThenByDescending(l => l.area).Take(25).Select(l => $"{l.name} {l.p.x:0},{l.p.y:0},{l.p.z:0} {l.area:0}m2"))}"; System.IO.File.WriteAllText("Temp/solid_" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "_" + level.childCount + ".txt", text); Debug.Log(text); return text;
        }

        /// <summary>For trying: Fit on the open scene, nothing is saved.</summary>
        public static string Try() { var s = Object.FindFirstObjectByType<NavMeshSurface>(); if (s == null) return "no surface"; var t0 = EditorApplication.timeSinceStartup; string r = Fit(s); return r + $"\n{EditorApplication.timeSinceStartup - t0:0} s, after: " + Report(Find(), 10); }
    }
}
