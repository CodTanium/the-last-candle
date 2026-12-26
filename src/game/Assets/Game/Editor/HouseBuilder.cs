using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The houses of Candlepeak: three storeys and a basement, all to be walked. House measures: 8 wide, D deep, storeys of 3, door in the front wall
    /// at x = -1, stairs along the right wall; everything is then made HS times bigger. What is seen when: Runtime/House.cs.
    /// </summary>
    public static partial class CryptBuilder
    {
        const float HS = 1.2f, HW = 8f, HF = 0.3f, StA = -1.8f, StB = 1.8f, StX = 2.3f; static bool _dry;
        static readonly string[] HouseNames = { "The Warm Kettle", "Weaver's house", "House of the old guard", "The bakery", "Hunter's house", "Healer's house", "Miner's house" };
        /// <summary>Inside a house, or closer to it than grow (metres).</summary>
        static bool InHome(float x, float z, float grow)
        { foreach (var h in Homes) { var l = Quaternion.Euler(0, -h.yaw, 0) * new Vector3(x - h.x, 0, z - h.z); if (Mathf.Abs(l.x) < HW / 2 * HS + grow && Mathf.Abs(l.z) < h.depth / 2f * HS + grow) return true; } return false; }

        /// <summary>The flat floor without the houses (their basements go through it): cuts each house out of each triangle.</summary>
        static List<Vector3[]> CutHomes(List<Vector3[]> polys)
        {
            foreach (var h in Homes)
            {
                var q = Quaternion.Euler(0, h.yaw, 0); var c = new Vector3(h.x, 0, h.z); var next = new List<Vector3[]>();
                foreach (var p in polys)
                {
                    var rest = p; foreach (var (n, half) in new[] { (q * Vector3.right, HW / 2 * HS), (q * Vector3.left, HW / 2 * HS), (q * Vector3.forward, h.depth / 2f * HS), (q * Vector3.back, h.depth / 2f * HS) })
                    { if (rest.Length < 3) break; var o = Half(rest, v => Vector3.Dot(v - c, n) - half); if (o.Length > 2) next.Add(o); rest = Half(rest, v => half - Vector3.Dot(v - c, n)); }
                }
                polys = next;
            }
            return polys;
        }
        static Vector3[] Half(Vector3[] p, System.Func<Vector3, float> f)
        { var o = new List<Vector3>(); for (int i = 0; i < p.Length; i++) { var a = p[i]; var b = p[(i + 1) % p.Length]; float x = f(a), y = f(b); if (x >= 0) o.Add(a); if (x > 0 && y < 0 || x < 0 && y > 0) o.Add(Vector3.Lerp(a, b, x / (x - y))); } return o.ToArray(); }

        static void House(int index)
        {
            var (hx, hz, yaw, seed, D) = Homes[index]; { var t = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MK + "Wall_Plaster_Straight.fbx")); t.transform.position = Vector3.zero; _kk = 2f / Measure(t).size.x; Object.DestroyImmediate(t); }
            var h = new GameObject("House " + HouseNames[index]).transform; h.SetParent(_lv.transform); h.SetPositionAndRotation(new Vector3(hx, 0, hz), Quaternion.Euler(0, yaw, 0)); h.localScale = Vector3.one * HS; var house = h.gameObject.AddComponent<House>(); house.Title = HouseNames[index]; house.Size = new Vector2(HW, D); house.Foot = HF; house.Levels = new House.Level[4];
            bool brick = seed % 3 == 1; float W = HW, dz = D / 2f; int doorAt = 1; const float doorX = -1f;
            _dry = true; var planks = Scenery("Boards", Photo("Planks037A", "Color"), Photo("Planks037A", "NormalGL"), new Color(1.25f, 0.98f, 0.74f), window: false); var beam = Scenery("Beams", Photo("Planks037A", "Color"), Photo("Planks037A", "NormalGL"), new Color(0.8f, 0.55f, 0.38f), window: false); var cellar = Scenery("Cellar stone", Photo("Bricks096", "Color"), Photo("Bricks096", "NormalGL"), new Color(0.62f, 0.58f, 0.55f), window: false); var cellarFloor = Scenery("Cellar floor", Photo("PavingStones138", "Color"), Photo("PavingStones138", "NormalGL"), new Color(0.6f, 0.56f, 0.52f), window: false); _dry = false;
            Renderer Put(Mesher m, string n, Material mat, Transform to) { var r = m.Save(_lv, $"House{index} {n}", mat); r.transform.SetParent(to, false); r.transform.localPosition = Vector3.zero; r.transform.localRotation = Quaternion.identity; r.transform.localScale = Vector3.one; return r; }
            GameObject Group(string n, Transform to) { var g = new GameObject(n); g.transform.SetParent(to, false); return g; }
            var walls = Enumerable.Range(0, 4).Select(_ => new List<(Renderer r, Vector3 o)>()).ToArray(); var solids = Enumerable.Range(0, 4).Select(_ => new List<(Collider c, Vector3 o)>()).ToArray(); var floors = Enumerable.Range(0, 4).Select(_ => new List<Renderer>()).ToArray(); var roof = new List<Renderer>(); var leaves = new List<Renderer>();
            void Wall(int i, GameObject g, Vector3 o) { if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) walls[i].Add((r, o)); }
            var hard = Group("Solid", h); void Box(int i, Vector3 at, Vector3 size, Vector3 o, Quaternion? q = null) { var g = Group("Box", hard.transform); g.transform.localPosition = at; g.transform.localRotation = q ?? Quaternion.identity; var c = g.AddComponent<BoxCollider>(); c.size = size; solids[i].Add((c, o)); }

            // plinth, doorstep
            var pl = new Mesher(); foreach (var s in new[] { -1, 1 }) { pl.Block(new Vector3(s * (W / 2 + 0.55f), -0.12f, 0), new Vector3(1.1f, 0.36f, D + 2.2f), 0.04f); pl.Block(new Vector3(0, -0.12f, s * (dz + 0.55f)), new Vector3(W, 0.36f, 1.1f), 0.04f); pl.Block(new Vector3(s * (W / 2 + 0.06f), 0.1f, 0), new Vector3(0.3f, 0.4f, D + 0.42f), 0.03f); } pl.Block(new Vector3(0, 0.1f, -dz - 0.06f), new Vector3(W, 0.4f, 0.3f), 0.03f); pl.Block(new Vector3(-3f - 0.0f, 0.1f, dz + 0.06f), new Vector3(2f, 0.4f, 0.3f), 0.03f); pl.Block(new Vector3(2f, 0.1f, dz + 0.06f), new Vector3(4f, 0.4f, 0.3f), 0.03f);
            pl.Block(new Vector3(doorX, 0.1f, dz + 0.3f), new Vector3(2f, 0.4f, 0.7f), 0.04f); pl.Block(new Vector3(doorX, 0.02f, dz + 0.85f), new Vector3(2.3f, 0.3f, 0.7f), 0.04f); Put(pl, "plinth", _trimM, h); { float a = Mathf.Atan2(HF, 1.2f) * Mathf.Rad2Deg, len = Mathf.Sqrt(HF * HF + 1.44f); var q = Quaternion.Euler(a, 0, 0); Box(1, new Vector3(doorX, HF / 2, dz + 1.0f) - q * Vector3.up * 0.1f, new Vector3(2.2f, 0.2f, len), Vector3.zero, q); Box(1, new Vector3(doorX, HF - 0.1f, dz + 0.2f), new Vector3(2.2f, 0.2f, 0.46f), Vector3.zero); }

            var glow = _vm.TryGetValue("Window glow", out var gm) && gm != null ? gm : _vm["Window glow"] = Glow("VillageWindow", null, new Color(1.9f, 1.15f, 0.5f), false);
            var sides = new[] { (Vector3.forward, 0f, (int)W / 2, dz, Vector3.right), (Vector3.back, 180f, (int)W / 2, dz, Vector3.left), (Vector3.right, 90f, D / 2, W * .5f, Vector3.back), (Vector3.left, -90f, D / 2, W * .5f, Vector3.forward) };
            for (int i = 0; i < 4; i++)
            {
                int k = i - 1; float y = HF + k * 3f; var lv = house.Levels[i] = new House.Level { In = Group("Inside " + k, h) }; lv.Folk = Group("People " + k, h);
                // the floor: whole in the basement, with the stair hole above it
                var slab = new Mesher(); void Slab(float x0, float x1, float z0, float z1) { slab.Block(new Vector3((x0 + x1) / 2, y - 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), 0.005f); Box(i, new Vector3((x0 + x1) / 2, y - 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), Vector3.zero); }
                if (k < 0) Slab(-W / 2, W / 2, -dz, dz); else { Slab(-W / 2, StX, -dz, dz); Slab(StX, W / 2, -dz, StA); Slab(StX, W / 2, StB, dz); } floors[i].Add(Put(slab, "floor " + k, k < 0 ? cellarFloor : planks, h));
                // walls to stop the feet
                for (int s = 0; s < 4; s++) { var (n, yw, segs, half, along) = sides[s]; float len = segs * 2f; var c = n * (half - 0.02f) + Vector3.up * (y + 1.5f); Vector3 Sz(float l) => s < 2 ? new Vector3(l, 3f, 0.3f) : new Vector3(0.3f, 3f, l); if (k == 0 && s == 0) { float a = doorX - 0.68f, b = doorX + 0.68f; Box(i, new Vector3((-W / 2 + a) / 2, c.y, c.z), Sz(a + W / 2), n); Box(i, new Vector3((W / 2 + b) / 2, c.y, c.z), Sz(W / 2 - b), n); } else Box(i, c, Sz(len), n); }
                if (k < 0)
                {   // basement walls: stone, no windows, pillars in the corners
                    for (int s = 0; s < 4; s++) { var (n, yw, segs, half, along) = sides[s]; var m = new Mesher(); m.Block(n * (half - 0.05f) + Vector3.up * (y + 1.38f), s < 2 ? new Vector3(W, 2.76f, 0.3f) : new Vector3(0.3f, 2.76f, D), 0.02f); for (float a = -segs + 1; a < segs; a += 2) m.Block(n * (half - 0.22f) + along * a + Vector3.up * (y + 1.38f), s < 2 ? new Vector3(0.35f, 2.76f, 0.2f) : new Vector3(0.2f, 2.76f, 0.35f), 0.03f); walls[i].Add((Put(m, "stone " + s, cellar, h), n)); }
                }
                else
                {
                    string plain = k == 0 ? (brick ? "Wall_UnevenBrick_Straight" : "Wall_Plaster_Straight") : (seed + k) % 2 == 0 ? "Wall_Plaster_WoodGrid" : "Wall_Plaster_Straight"; string win = k == 0 && brick ? "Wall_UnevenBrick_Window_Wide_Round" : (seed + k) % 2 == 0 ? "Wall_Plaster_Window_Wide_Round" : "Wall_Plaster_Window_Thin_Round"; bool wide = win.Contains("Wide");
                    for (int s = 0; s < 4; s++) for (int j = 0; j < sides[s].Item3; j++)
                    {
                        var (n, yw, segs, half, along) = sides[s]; var c = n * half + along * ((j - (segs - 1) * .5f) * 2f) + Vector3.up * y; bool door = k == 0 && s == 0 && j == doorAt, window = !door && (j + s + k + seed) % 2 == 0; var wall = Kit(door ? (brick ? "Wall_UnevenBrick_Door_Round" : "Wall_Plaster_Door_Round") : window ? win : plain, h, c, yw); Wall(i, wall, n);
                        if (door) { var dr = Kit("Door_1_Round", h, c, yw); if (dr != null && wall != null) { var mv = Measure(wall).center - Measure(dr).center; mv.y = 0; dr.transform.position += mv; dr.transform.RotateAround(h.TransformPoint(new Vector3(doorX + 0.6f, 0, dz)), Vector3.up, -108f); Wall(i, dr, n); } Wall(i, Kit("DoorFrame_Round_WoodDark", h, c, yw), n); }
                        else if (window) { Wall(i, Kit(wide ? "Window_Wide_Round1" : "Window_Thin_Round1", h, c, yw), n); if ((j + seed) % 3 == 0) Wall(i, Kit(wide ? "WindowShutters_Wide_Round_Open" : "WindowShutters_Thin_Round_Open", h, c, yw), n); if ((j + s + seed) % 3 != 2) { var q = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Window light"; q.transform.SetParent(h, false); var wr = Quaternion.Euler(0, yw, 0); q.transform.localPosition = c + wr * new Vector3(0, 1.85f, -0.12f); q.transform.localRotation = wr; q.transform.localScale = new Vector3(wide ? 1.25f : 0.8f, 1.6f, 0.04f); q.GetComponent<Renderer>().sharedMaterial = glow; Wall(i, q, n); } }
                        if (k == 0 && !door && !window && (j + s) % 2 == 1) { var vi = Kit("Prop_Vine" + new[] { 1, 2, 4, 5, 6 }[(j + s + seed) % 5], h, c + n * 0.05f, yw); if (vi != null) leaves.AddRange(vi.GetComponentsInChildren<Renderer>()); }
                    }
                    foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) Wall(i, Kit(brick && k == 0 ? "Corner_Exterior_Brick" : "Corner_Exterior_Wood", h, new Vector3(sx * W * .5f, y, sz * dz), sx > 0 ? (sz > 0 ? 0 : 90) : (sz > 0 ? -90 : 180)), new Vector3(sx, 0, sz).normalized);
                }
                // stairs up from here, a rail beside them, and nothing to fall into
                bool up = k < 2; var st = new Mesher(); var ra = new Mesher(); float sw = W / 2 - StX, sx0 = (StX + W / 2) / 2;
                if (up)
                {
                    const int N = 12; for (int j = 0; j < N; j++) { float z = Mathf.Lerp(StA, StB, (j + 0.5f) / N), t = y + 3f * (j + 1) / N; st.Block(new Vector3(sx0, t - 0.06f, z), new Vector3(sw - 0.1f, 0.1f, 3.6f / N + 0.05f), 0.015f); st.Block(new Vector3(sx0, t - 0.17f, z - 0.13f), new Vector3(sw - 0.16f, 0.2f, 0.04f), 0.005f); }
                    float an = Mathf.Atan2(3f, StB - StA) * Mathf.Rad2Deg, len = Mathf.Sqrt(9f + (StB - StA) * (StB - StA)); var q = Quaternion.Euler(-an, 0, 0); var mid = new Vector3(sx0, y + 1.5f, 0); foreach (var x in new[] { StX + 0.06f, W / 2 - 0.2f }) ra.Block(new Vector3(x, y + 1.42f, 0), new Vector3(0.09f, 0.3f, len), 0.02f, q); ra.Block(new Vector3(StX + 0.06f, y + 2.45f, 0), new Vector3(0.09f, 0.09f, len), 0.02f, q); for (int j = 0; j <= 6; j++) { float f = j / 6f; ra.Block(new Vector3(StX + 0.06f, y + 3f * f + 0.48f, Mathf.Lerp(StA, StB, f)), new Vector3(0.06f, 0.98f, 0.06f), 0.01f); }
                    Box(i, mid - q * Vector3.up * 0.1f, new Vector3(sw, 0.2f, len), Vector3.zero, q); Box(i, new Vector3(StX + 0.02f, y + 1.5f, 0.25f), new Vector3(0.1f, 3f, StB - StA - 0.5f), Vector3.up); if (k < 0) Box(i, new Vector3(sx0, y + 1.2f, StB - 0.1f), new Vector3(sw, 2.3f, 0.1f), Vector3.up);
                }
                else
                {   // top floor: rail along the hole
                    ra.Block(new Vector3(StX - 0.05f, y + 1f, 0), new Vector3(0.09f, 0.09f, StB - StA), 0.02f); ra.Block(new Vector3(sx0, y + 1f, StA - 0.05f), new Vector3(sw, 0.09f, 0.09f), 0.02f); for (int j = 0; j <= 6; j++) ra.Block(new Vector3(StX - 0.05f, y + 0.5f, Mathf.Lerp(StA, StB, j / 6f)), new Vector3(0.06f, 1f, 0.06f), 0.01f); foreach (var x in new[] { StX + 0.5f, StX + 1.1f }) ra.Block(new Vector3(x, y + 0.5f, StA - 0.05f), new Vector3(0.06f, 1f, 0.06f), 0.01f);
                    Box(i, new Vector3(StX - 0.05f, y + 1.2f, 0), new Vector3(0.1f, 2.4f, StB - StA), Vector3.up); Box(i, new Vector3(sx0, y + 1.2f, StA - 0.05f), new Vector3(sw, 2.4f, 0.1f), Vector3.up);
                }
                if (up) Put(st, "stairs " + k, planks, lv.In.transform); Put(ra, "rail " + k, beam, lv.In.transform);
                Furnish(index, k, h, lv, y, dz);
            }
            // roof, chimney, smoke
            float top = HF + 9f; foreach (var g in new[] { Kit($"Roof_RoundTiles_{HW:0}x{D}", h, new Vector3(0, top, 0), 0), Kit($"Roof_Front_Brick{HW:0}", h, new Vector3(0, top, dz), 0), Kit($"Roof_Front_Brick{HW:0}", h, new Vector3(0, top, -dz), 180), Kit(seed % 2 == 0 ? "Prop_Chimney" : "Prop_Chimney2", h, new Vector3(W * .5f - 1.1f, top - .3f, -D * .25f), 0) }) if (g != null) roof.AddRange(g.GetComponentsInChildren<Renderer>()); else Debug.LogWarning("[village] roof piece missing " + D);
            var sm = new GameObject("Chimney smoke"); sm.transform.SetParent(h); sm.transform.position = h.TransformPoint(new Vector3(W * .5f - 1.1f, top + 2.6f, -D * .25f)); sm.AddComponent<Air>().Kind = Air.What.Smoke; Point(_lv, "Door lamp", h.TransformPoint(new Vector3(doorX + 1.3f, 2.7f, dz + 0.7f)), new Color(1f, 0.7f, 0.38f), 3f, 7f, false, 0f);
            for (int i = 0; i < 4; i++) { var l = house.Levels[i]; l.Walls = walls[i].Select(w => w.r).ToArray(); l.Out = walls[i].Select(w => w.o).ToArray(); l.Floor = floors[i].ToArray(); l.Solid = solids[i].Select(w => w.c).ToArray(); l.SolidOut = solids[i].Select(w => w.o).ToArray(); } house.Roof = roof.ToArray(); house.Leaves = leaves.ToArray(); house.Smoke = sm;
        }

        // ------------------------------------------------------------------ furniture and the people who live there
        static readonly (string id, string name, string look, int house, int floor, float x, float z, float yaw, string idle)[] Residents =
        {
            ("berta", "Berta of the Kettle", "villager_f|B0603A|1.02|0", 0, 0, -2.2f, -3.6f, 0, "Sit, eat. The soup is honest and the bread is only a day old."), ("corvin", "Corvin the Traveller", "archer|6A7FA0|1.0|2", 0, 1, 0.4f, 2.6f, 200, "I paid for one night. That was in spring. The view keeps me here."), ("lotte", "Lotte", "villager_f|D090B0|0.68|2", 0, 2, -0.8f, 0.6f, 140, "I am not hiding. I am guarding the attic."),
            ("edda", "Edda the Weaver", "villager_f|7A6AC0|0.99|2", 1, 0, -1.8f, -2.6f, 20, "Every thread in this village went through my hands once."), ("silas", "Silas the Dyer", "villager_m|C04A60|1.0|2", 1, -1, -1.4f, -1.6f, 60, "Red is beetles, blue is weeds, and black is a secret."),
            ("osric", "Osric of the Old Guard", "Warden|8A8FA0|1.05|2", 2, 0, -1.4f, -3.4f, 10, "Shield up, knees soft. You would be surprised how many forget the knees."), ("yrsa", "Yrsa the Recruit", "Warden|A06A50|0.97|0", 2, 1, -0.6f, 2.4f, 190, "Osric says I may go down there when I can beat him. So, soon."),
            ("milo", "Milo the Baker", "villager_m|E0C090|1.06|0", 3, 0, -2.0f, -3.0f, 0, "Smell that? That is why nobody here sleeps past dawn."), ("tilda", "Tilda the Miller", "villager_f|C0A070|1.0|2", 3, -1, -1.0f, 1.6f, 180, "Forty sacks. The rats and I have an agreement."),
            ("ragna", "Ragna the Trapper", "archer|7A8A4A|1.03|0", 4, 0, -1.6f, -2.4f, 20, "Tracks go up to the crypt. None come back down."), ("ivo", "Ivo the Apprentice", "villager_m|70A060|0.86|0", 4, 2, -1.0f, 0.4f, 150, "From up here I can see every roof. Yours has no holes. Yet."),
            ("ottilie", "Sister Ottilie", "villager_f|E8E0D0|0.98|2", 5, 0, -1.8f, -3.2f, 10, "Rest a moment. The dark waits; it is good at waiting."), ("bastian", "Bastian the Scribe", "villager_m|506090|1.0|2", 5, 2, -1.2f, 1.2f, 170, "I write down every name that goes below. I leave room for a second line."),
            ("gunnar", "Gunnar the Miner", "villager_m|907050|1.08|0", 6, 0, -1.7f, -2.4f, 20, "We dug the cellar a bit too deep once. We put the wall back."), ("hedda", "Hedda the Lampwright", "villager_f|D0A040|0.97|0", 6, -1, -1.2f, 1.0f, 170, "A lamp is just a promise with oil in it."),
            // the newer neighbours (2026-12-25): every floor of every house has someone now
            ("jorun", "Jorun the Brewer", "villager_f|C88A3A|1.04|0", 0, -1, -1.2f, 1.0f, 170, "The good barrel is behind the bad barrel. Tell nobody."),
            ("emrys", "Emrys the Tailor's Son", "villager_m|A04A80|0.9|2", 1, 1, 0.4f, 2.6f, 200, "Mother cuts, I sew, Silas complains about the colour."), ("wilda", "Wilda the Dreamer", "villager_f|70B0C8|0.94|2", 1, 2, -0.8f, 0.6f, 140, "I dreamed of a fifth door. It was small, and it was in this room."),
            ("harek", "Harek the Armourer", "Warden|6A5A4A|1.08|2", 2, -1, -1.2f, 1.0f, 170, "Every dent in these has a name. Some of the names are dead."), ("siv", "Siv the Watcher", "archer|4A7A9A|1.0|0", 2, 2, -1.0f, 0.4f, 150, "I count the lights in the valley. One fewer than last week."),
            ("elsbet", "Elsbet the Pastry Cook", "villager_f|E8A0A0|1.02|0", 3, 1, -0.6f, 2.4f, 190, "Milo bakes for the stomach. I bake for the heart."), ("oskar", "Oskar the Night Baker", "villager_m|8090A0|1.0|2", 3, 2, -1.2f, 1.2f, 170, "I work while you sleep. Please sleep more quietly."),
            ("brina", "Brina the Tanner", "villager_f|8A5A30|1.05|2", 4, -1, -1.4f, -1.6f, 60, "You stop smelling it after a year. Or people stop telling you."), ("alrik", "Alrik One-Eye", "archer|8A7A4A|1.06|2", 4, 1, 0.4f, 2.6f, 200, "I had two eyes and shot badly. Now I have one, and I never miss."),
            ("mirela", "Mirela the Herb Wife", "villager_f|6A9A50|0.97|0", 5, -1, -1.0f, 1.6f, 180, "This root heals. That root does not. They look the same to you, so touch neither."), ("joss", "Joss the Patient", "villager_m|D0D0C0|0.98|0", 5, 1, -0.6f, 2.4f, 190, "Something down there bit me. Ottilie says I must stop calling it handsome."),
            ("katla", "Katla the Stonecutter", "villager_f|909090|1.07|2", 6, 1, 0.4f, 2.6f, 200, "Granite is honest. Marble lies to you and then cracks."), ("finn", "Little Finn", "villager_m|50A0D0|0.7|2", 6, 2, -0.8f, 0.6f, 140, "Papa found a tooth in the cellar as big as my arm!")
        };

        static void Furnish(int index, int k, Transform h, House.Level lv, float y, float dz)
        {
            _dry = true; var rnd = new System.Random(index * 10 + k + 3); float yaw0 = h.eulerAngles.y; float V(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            GameObject P(string id, float x, float z, float yaw, float height, bool solid = true, float up = 0f, Color? tint = null) { var w = h.TransformPoint(new Vector3(x, y + up, z)); var g = Prp(id, w.x, w.z, yaw0 + yaw, height * HS, solid, w.y, tint); if (g != null) g.transform.SetParent(lv.In.transform, true); return g; }
            void L(float x, float z, float up, Color c, float power, float range) { var l = Point(_lv, "Lamp", h.TransformPoint(new Vector3(x, y + up, z)), c, power, range, false, 0f); l.transform.SetParent(lv.In.transform, true); }
            var warm = new Color(1f, 0.68f, 0.36f); var cloth = Color.HSVToRGB((index * 0.17f) % 1f, 0.45f, 1f); float back = -dz + 0.55f, left = -3.45f;
            if (k == 0)
            {
                P("Table_Large", -1.9f, -0.4f, 0, 0.85f); P("Chair_1", -3.1f, -0.4f, 90, 1.05f, false); P("Chair_1", -0.6f, -0.9f, -90, 1.05f, false); P("Stool", -0.7f, 0.2f, 0, 0.5f, false); P("CandleStick_Triple", -1.9f, -0.4f, 0, 0.4f, false, 0.85f); P("Table_Plate", -1.6f, 0.1f, 0, 0.04f, false, 0.85f); P("Mug", -2.2f, 0.1f, 30, 0.16f, false, 0.85f); P("Bottle_1", -2.1f, -0.9f, 0, 0.32f, false, 0.85f);
                P(index % 2 == 0 ? "Cabinet" : "Bookcase_2", -1.0f, back, 0, 1.9f); P("Barrel", 0.6f, back + 0.1f, 0, 0.95f); P("Shelf_Small_Bottles", -2.6f, back - 0.15f, 0, 0.4f, false, 1.5f);
                switch (index) { case 0: P("Barrel_Holder", left + 0.2f, -2.6f, 90, 1.3f); P("Barrel_Apples", left, 2.0f, 0, 0.95f); break; case 1: P("Bag", left, 1.6f, 0, 0.6f, true, 0, cloth); P("Workbench_Drawers", left + 0.1f, -2.8f, 90, 0.95f); break; case 2: P("WeaponStand", left + 0.1f, -2.6f, 90, 1.5f); P("Shield_Wooden", -3.4f, back - 0.1f, 0, 0.8f, false, 1.2f); P("Dummy", left + 0.3f, 2.4f, 90, 1.7f); break; case 3: P("Cauldron", left + 0.2f, -2.8f, 0, 0.85f); P("FarmCrate_Apple", left, 1.6f, 90, 0.5f); P("Bag", left + 0.1f, 2.5f, 20, 0.6f); break; case 4: P("Workbench", left + 0.1f, -2.6f, 90, 1f); P("Peg_Rack", left - 0.2f, 1.8f, 90, 0.4f, false, 1.5f); break; case 5: P("Shelf_Arch", left, -2.7f, 90, 1.8f); P("Cauldron", left + 0.1f, 1.9f, 0, 0.8f); break; default: P("Anvil_Log", left + 0.3f, -2.6f, 0, 0.95f); P("Pickaxe_Bronze", left, 1.9f, 0, 0.9f, false); P("Crate_Metal", left, 2.6f, 0, 0.6f); break; }
                L(-1.9f, -0.4f, 1.9f, warm, 9f, 10f); L(0.6f, 2.8f, 2.2f, warm, 5f, 8f); L(1.6f, -2.8f, 2.2f, warm, 5f, 8f);
            }
            else if (k == 1)
            {
                P("Bed_Twin1", -2.9f, back + 0.75f, 0, 1f, true, 0, cloth); P("Nightstand_Shelf", -1.75f, back, 0, 0.6f); P("Candle_1", -1.75f, back, 0, 0.2f, false, 0.62f); P("Bed_Twin2", -0.6f, back + 0.75f, 0, 1f, true, 0, cloth); P("Chest_Wood", left + 0.1f, 0.2f, 90, 0.6f); P("Cabinet", left + 0.05f, 1.8f, 90, 1.9f); P("Bookcase_2", -0.4f, dz - 0.5f, 180, 1.9f); P("Vase_2", 1.4f, back, 0, 0.6f); P("Bench", 0.9f, -0.4f, 90, 0.5f);
                L(-1.75f, back + 0.4f, 1.4f, warm, 7f, 8.5f); L(-1f, 1.8f, 2.1f, warm, 6f, 8.5f);
            }
            else if (k == 2)
            {
                P("Workbench_Drawers", -2.4f, back + 0.05f, 0, 0.95f); P("Chair_1", -2.4f, back + 1f, 180, 1.05f, false); P("Book_Stack_1", -2.8f, back, 20, 0.22f, false, 0.95f); P("Scroll_1", -2.1f, back + 0.1f, 70, 0.08f, false, 0.95f); P("CandleStick", -1.7f, back, 0, 0.35f, false, 0.95f); P("Bookcase_2", 0.2f, back - 0.05f, 0, 2f); P("Bookcase_2", left, 0.2f, 90, 2f); P("BookStand", -2.4f, 2.2f, 140, 1.1f); P("Chest_Wood", 1.5f, back + 0.1f, 0, 0.6f); P(index % 2 == 0 ? "Banner_1_Cloth" : "Banner_2_Cloth", left - 0.15f, -1.8f, 90, 1.7f, false, 0.9f, cloth); P("Crate_Wooden", 1.8f, dz - 0.8f, 10, 0.7f); P("Pot_1", 0.9f, dz - 0.7f, 0, 0.28f);
                L(-1.9f, back + 0.5f, 1.7f, warm, 7f, 9f); L(-0.8f, 1.8f, 2.1f, new Color(1f, 0.8f, 0.55f), 5f, 8.5f);
            }
            else
            {
                P("Barrel_Holder", -2.6f, back + 0.35f, 0, 1.1f); P("Barrel", -0.8f, back + 0.1f, 0, 1f); P("Barrel", 0.1f, back + 0.2f, 40, 1f); P("Crate_Wooden", left + 0.15f, -1.4f, 10, 0.8f); P("Crate_Wooden", left + 0.1f, -0.4f, -8, 0.8f); P("Crate_Wooden", left + 0.1f, -0.9f, 4, 0.7f, false, 0.82f); P("Shelf_Arch", left, 1.6f, 90, 1.7f); P("Bag", -2.9f, dz - 0.7f, V(0, 90), 0.6f); P("Bag", -2.1f, dz - 0.6f, V(0, 90), 0.6f); P("Bucket_Metal", 0.6f, dz - 0.7f, 0, 0.4f); P("Rope_1", 1.4f, back, 0, 0.3f, false); P("Chain_Coil", 1.4f, back + 0.7f, 0, 0.2f, false); P("Lantern_Wall", -0.4f, dz - 0.3f, 180, 0.5f, false, 1.6f);
                if (index % 2 == 0) P("SmallBottles_1", -3.4f, 1.6f, 0, 0.25f, false, 1.75f); if (index % 2 == 0 || index == 3) { var w = h.TransformPoint(new Vector3(1.2f, y, dz - 0.9f)); Chest(w, yaw0 + 180, index == 6); var c = _lv.transform.GetChild(_lv.transform.childCount - 1); c.GetComponent<LootChest>().Key = "home_" + index; c.SetParent(lv.In.transform, true); }
                L(-1.2f, back + 0.8f, 2f, warm, 5f, 8f); L(-0.6f, dz - 1.0f, 1.9f, warm, 4f, 7f); L(3.1f, -3.2f, 2f, new Color(1f, 0.55f, 0.28f), 3f, 6f);
            }
            _dry = false; foreach (var r in Residents) if (r.house == index && r.floor == k) { var n = Who(r.id, r.name, r.look, 0, 0, yaw0 + r.yaw, r.idle, role: r.id == "ottilie" ? "healer" : r.house == 2 ? "guard" : "folk"); n.transform.position = h.TransformPoint(new Vector3(r.x, y, r.z)); n.transform.SetParent(lv.Folk.transform, true); }
        }
    }
}
