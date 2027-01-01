using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The old stone of Candlepeak: the temple with its round terrace over the way down, broken arches over the east road, walls along the cliff,
    /// fire bowls, moss rocks, palms and stalls. The pieces come from tools/blender/ruins.py (Models/Ruins), the look from Shaders/Carved.shader.
    /// </summary>
    public static partial class CryptBuilder
    {
        const string Ruins = "Assets/Game/Models/Ruins/"; static readonly Vector3 TempleAt = new Vector3(-10f, 1.8f, 40.4f);
        static readonly Dictionary<string, Material> _old = new Dictionary<string, Material>();

        /// <summary>One material for each kind of surface; the pieces name the kind.</summary>
        static Material Kind(string n)
        {
            if (_old.TryGetValue(n, out var have) && have != null) return have; var m = new Material(Shader.Find("NewGame/Carved")) { name = "Old " + n, enableInstancing = true };
            void Set(string photo, Color a, Color b, float scale, float relief, float moss, float smooth) { if (photo != null) { m.SetTexture("_Map", Tex(Photo(photo, "Color"))); m.SetTexture("_Nrm", Tex(Photo(photo, "NormalGL"), true)); } m.SetColor("_Tint", a); m.SetColor("_Tint2", b); m.SetFloat("_Scale", scale); m.SetFloat("_Relief", relief); m.SetFloat("_Moss", moss); m.SetFloat("_Smooth", smooth); }
            Color C(float r, float g, float b) => new Color(r, g, b);
            switch (n)
            {
                case "Stone": Set("Rock030", C(0.92f, 0.88f, 0.77f), C(1.42f, 1.32f, 1.1f), 0.45f, 1.5f, 1f, 0.12f); break;
                case "Trim": Set("Rock030", C(0.94f, 0.73f, 0.58f), C(1.36f, 1.04f, 0.8f), 0.5f, 1.3f, 0.7f, 0.16f); break;
                case "Floor": Set("Rock030", C(0.8f, 0.72f, 0.61f), C(1.2f, 1.08f, 0.9f), 0.4f, 1.4f, 1f, 0.18f); break;
                case "Rock": Set("Rocks011", C(0.8f, 0.82f, 0.77f), C(1.12f, 1.1f, 0.98f), 0.3f, 1.6f, 1f, 0.12f); break;
                case "Wood": Set("Planks037A", C(1.1f, 0.85f, 0.62f), C(1.5f, 1.15f, 0.82f), 0.6f, 1f, 0f, 0.15f); break;
                case "Bark": Set("Rock061", C(1.15f, 0.98f, 0.74f), C(1.5f, 1.27f, 0.93f), 0.8f, 1f, 0f, 0.1f); break;
                case "Leaf": Set(null, C(0.17f, 0.36f, 0.06f), C(0.42f, 0.58f, 0.12f), 1f, 0f, 0f, 0.3f); m.SetFloat("_Wind", 0.09f); m.SetFloat("_Through", 0.5f); break;
                case "ClothA": Set(null, C(0.72f, 0.25f, 0.13f), C(0.8f, 0.3f, 0.16f), 1f, 0f, 0f, 0.05f); m.SetFloat("_Through", 0.25f); break;
                case "ClothB": Set(null, C(0.34f, 0.24f, 0.42f), C(0.42f, 0.31f, 0.5f), 1f, 0f, 0f, 0.05f); m.SetFloat("_Through", 0.25f); break;
                case "Clay": Set(null, C(0.38f, 0.17f, 0.09f), C(0.5f, 0.27f, 0.14f), 1f, 0f, 0f, 0.35f); break;
                case "Iron": Set(null, C(0.05f, 0.048f, 0.05f), C(0.07f, 0.065f, 0.06f), 1f, 0f, 0f, 0.45f); break;
                case "Void": Set(null, C(0.004f, 0.004f, 0.005f), C(0.004f, 0.004f, 0.005f), 1f, 0f, 0f, 0f); break;
                case "Fire": Set(null, C(1f, 0.3f, 0.05f), C(1f, 0.62f, 0.2f), 1f, 0f, 0f, 0f); m.SetColor("_Glow", new Color(5f, 5f, 5f, 1f)); break;
                default: if (!Look(n, m)) Debug.LogWarning("[old] no surface " + n); break;
                case "Glass": Set(null, C(0.75f, 0.3f, 0.06f), C(1f, 0.72f, 0.3f), 1f, 0f, 0f, 0f); m.SetColor("_Glow", new Color(1.25f, 1.25f, 1.25f, 0.4f)); break;
            }
            Closer(n, m); return _old[n] = Overwrite(m, $"{VArt}/Old {n}.mat");
        }

        /// <summary>A place may dress the same surfaces in its own stone and cloth (the colosseum: sunlit marble without moss).</summary>
        static Dictionary<string, string> _dress; static string Dressed(string n) => _dress != null && _dress.TryGetValue(n, out var o) ? o : n;
        /// <summary>Puts one piece down. Front of the piece = the way it looks at yaw. solid: 0 = nothing, 1 = its own shape stops the hero, 2 = only a trunk.</summary>
        static GameObject Old(string id, Vector3 at, float yaw, float size = 1f, int solid = 1, float room = -1f)
        {
            if (!_castling && InCastle(at.x, at.z, 1f)) return null; string path = Piece(id); var mi = AssetImporter.GetAtPath(path) as ModelImporter; if (mi == null) { Debug.LogWarning("[village] no piece " + id); return null; }
            if (!mi.isReadable || mi.importAnimation || mi.animationType != ModelImporterAnimationType.None) { mi.isReadable = true; mi.importAnimation = mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.importTangents = ModelImporterTangents.None; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; mi.SaveAndReimport(); }
            var g = Model(path, _lv.transform, at, yaw, size); if (g == null) return null; g.name = "Old " + id;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => Kind(Dressed(m.name.Split('.', ' ')[0]))).ToArray(); r.shadowCastingMode = id == "slabs" || id == "plaza" || id == "pebbles" || id == "broadleaf" || id == "vines" ? ShadowCastingMode.Off : ShadowCastingMode.On; if (solid == 1) r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; }
            if (solid == 2) { var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.35f; c.height = 4f; c.center = Vector3.up * 2f; } if (room > 0) Take(at.x, at.z, room); if (id == "fern" || id == "pebbles" || id == "broadleaf" || id == "slabs") { var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.035f, g.GetComponentsInChildren<Renderer>()) }); lod.RecalculateBounds(); } return g;
        }

        static void Fire(float x, float z, float size = 1f) { Old("fire_stand", new Vector3(x, 0, z), R(0, 360), size, 0, 0.9f); Solid(_lv, "Fire stand", new Vector3(x, 0.8f, z), new Vector3(0.9f, 1.6f, 0.9f)); Point(_lv, "Fire bowl", new Vector3(x, 1.75f * size, z), new Color(1f, 0.52f, 0.2f), 5f, 7f, false, 0.35f); }
        static void Stall(float x, float z, float yaw) { var p = new Vector3(x, 0, z) - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.1f; Old("stall", p, yaw, 1f, 0, 2.3f); var g = new GameObject("Stall body"); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1f, 0.55f); c.size = new Vector3(3.7f, 2f, 1.2f); }

        /// <summary>Keeps the ground of the big pieces free before anything else is placed.</summary>
        static void OldTake() { _old.Clear(); foreach (var w in Ways) Take(w.X, w.Z, 5f); foreach (var (x, z, r) in new[] { (-10f, 38f, 8f), (-18.5f, 40f, 5.5f), (-1.5f, 40f, 5.5f), (-10f, 30.5f, 5f), (19.5f, 6.2f, 2.3f), (19.5f, -0.4f, 2.3f), (19.5f, 12.6f, 2.3f) }) Take(x, z, r); }

        /// <summary>The way down: a carved front over the dark door, a round terrace before it, ten worn steps between moss rocks.</summary>
        static void Temple()
        {
            var o = TempleAt; const float H = 1.8f, R0 = 7.6f, Gap = 2.75f; Old("temple", o, 180, 1, 0); Old("terrace", new Vector3(o.x, 0, o.z), 180, 1, 0); float lip = Mathf.Sqrt(R0 * R0 - Gap * Gap); Old("steps", new Vector3(o.x, 0, o.z - lip), 180, 1, 0);
            void Box(string n, float x, float y, float z, float w, float h, float d) => Solid(_lv, n, new Vector3(o.x + x, y, o.z - z), new Vector3(w, h, d));
            // stage you can stand on, its wall, the front of the temple and the pillars of the door
            var v = new List<Vector3>(); var t = new List<int>(); const int N = 24; v.Add(new Vector3(o.x, H + 0.05f, o.z + 0.6f)); for (int i = 0; i <= N; i++) { float a = Mathf.PI * i / N; v.Add(new Vector3(o.x + Mathf.Cos(a) * R0, H + 0.05f, o.z - Mathf.Sin(a) * R0)); if (i > 0) t.AddRange(new[] { 0, i, i + 1 }); } var m = new Mesh { name = "Terrace floor" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); if (m.normals[0].y < 0) { m.SetTriangles(t.AsEnumerable().Reverse().ToArray(), 0); m.RecalculateNormals(); } m = Overwrite(m, $"{VArt}/Terrace floor.asset"); var g = new GameObject("Terrace floor"); g.transform.SetParent(_lv.transform); g.AddComponent<MeshCollider>().sharedMesh = m;
            for (int i = 0; i < N; i++) { float a = Mathf.PI * (i + 0.5f) / N, x = Mathf.Cos(a) * R0, z = Mathf.Sin(a) * R0; if (Mathf.Abs(x) < Gap + 0.1f) continue; var w = new GameObject("Terrace wall"); w.transform.SetParent(_lv.transform); w.transform.SetPositionAndRotation(new Vector3(o.x + x, 1.6f, o.z - z), Quaternion.LookRotation(new Vector3(x, 0, -z))); w.AddComponent<BoxCollider>().size = new Vector3(Mathf.PI * R0 / N + 0.25f, 3.2f, 0.8f); }
            foreach (var s in new[] { -1, 1 }) { Box("Temple front", s * 8.2f, 4f, 0.1f, 12.4f, 8f, 2f); Box("Door side", s * 3.2f, 4f, 1.4f, 2.2f, 5f, 2.4f); Box("Step rocks", s * 3.6f, 1f, lip + 2.2f, 1.5f, 3f, 4.6f); } Box("Door back", 0, 4f, -1.4f, 5f, 6f, 1f);
            var ramp = new GameObject("Steps"); ramp.transform.SetParent(_lv.transform); float run = 4.55f, slope = Mathf.Atan2(H, run) * Mathf.Rad2Deg; ramp.transform.SetPositionAndRotation(new Vector3(o.x, H / 2, o.z - lip - run / 2), Quaternion.Euler(slope, 180, 0)); var rb = ramp.AddComponent<BoxCollider>(); rb.size = new Vector3(5.5f, 0.3f, Mathf.Sqrt(H * H + run * run) + 0.3f); rb.center = Vector3.down * 0.13f;
            foreach (var s in new[] { -1, 1 }) { Point(_lv, "Niche fire", o + new Vector3(s * 8f, 2.6f, -1f), new Color(1f, 0.48f, 0.18f), 20f, 10f, true, 0f); Point(_lv, "Glass glow", o + new Vector3(s * 8f, 8f, -1.4f), new Color(1f, 0.66f, 0.3f), 4f, 6f, false, 0f); Old("vines", o + new Vector3(s * 11.9f, 2.4f, -0.45f), 180, 1.3f, 0); Fire(o.x + s * 6.6f, o.z - lip - 4.2f, 1.1f); }
            Old("vines", o + new Vector3(4.6f, 6.4f, -1.55f), 180, 1f, 0);
            var gate = new GameObject("Gate crypt"); gate.transform.SetParent(_lv.transform); gate.transform.SetPositionAndRotation(o + Vector3.back * 0.6f, Quaternion.Euler(0, 180, 0)); Surface(gate, "crypt", new Color(0.55f, 0.16f, 0.03f), new Color(0.5f, 0.28f, 0.1f), 1.95f, 2.5f, 0.2f); var cg = gate.AddComponent<WorldGate>(); cg.Key = "crypt"; cg.Title = "The Drowned Halls"; cg.Line = "Down to the dead"; cg.Scene = "Dungeon"; cg.Tint = new Color(1f, 0.7f, 0.35f); Statue(-17.4f, 30.2f, 160);
        }

        /// <summary>Low walls and round posts along the cliff, broken here and there.</summary>
        static void Rim()
        {
            int n = 0; for (float d = -72; d < 60;) { float r = Edge(d) - 1.3f, step = 4.15f / r * Mathf.Rad2Deg, r2 = Edge(d + step) - 1.3f; Vector3 P(float a, float q) => new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * q, 0, Mathf.Sin(a * Mathf.Deg2Rad) * q); var a0 = P(d, r); var b0 = P(d + step, r2); bool view = Mathf.Abs(Mathf.DeltaAngle(d + step / 2, 45)) < 7f; var mid = (a0 + b0) / 2; if (!view && Line(Brook, mid.x, mid.z) > 4f) { float yaw = Quaternion.LookRotation(b0 - a0).eulerAngles.y + 90f; Old(n % 5 == 3 ? "wall_broken" : "wall_low", mid, yaw, 1f, 0); if (n % 2 == 0) Old("post_round", a0, yaw, 1f, 0); Take(mid.x, mid.z, 1.8f); } n++; d += step; }
        }

        static void OldStone()
        {
            Old("broken_arches", new Vector3(19.5f, 0, 6.1f), 90, 1f, 0); for (int i = -1; i <= 1; i++) Solid(_lv, "Pier", new Vector3(19.5f, 2.5f, 6.1f + i * 6.4f), new Vector3(3.1f, 5f, 2.75f)); foreach (var z in new[] { 12.4f, 6f, -0.2f }) Old("vines", new Vector3(18.1f, 1.7f, z), 270, 1.15f, 0);
            bool Put(string id, float x, float z, float reach, float room, float yaw, float size, int solid) { for (int i = 0; i < 70; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = reach * Mathf.Sqrt(i / 70f), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (Free(px, pz, room)) { Old(id, new Vector3(px, 0, pz), yaw, size, solid, room); return true; } } return false; }
            foreach (var (x, z) in new[] { (-4f, 19f), (24f, 1f), (7f, -21f) })   // few and far apart: each one is a place, not a lamp in a row
            { for (int i = 0; i < 40; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = 0.8f * Mathf.Sqrt(i), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (Free(px, pz, 0.6f)) { Fire(px, pz); break; } } }
            foreach (var (id, x, z, room, yaw) in new[] { ("pillar_tall", 11.5f, 4.6f, 0.9f, 0f), ("pillar_tall", 11.5f, -1.8f, 0.9f, 0f), ("pillar_tall", -11.5f, 3.8f, 0.9f, 0f), ("pillar_tall", -4f, -12f, 0.9f, 0f), ("column_broken", 15.5f, -11f, 1.3f, 40f), ("column_broken", -6f, 14f, 1.3f, 120f), ("column_broken", 22f, 18f, 1.3f, 75f), ("column_broken", -20f, 9f, 1.3f, 10f), ("wall_broken", 16f, 12f, 2f, 45f), ("wall_broken", -14f, 10f, 2f, 200f), ("wall_broken", 9f, -17f, 2f, -30f), ("wall_broken", -20f, -3f, 2f, 95f), ("wall_low", 22f, -11f, 2f, 45f), ("wall_low", 5f, 15f, 2f, 45f), ("wall_low", -10f, -20f, 2f, 45f), ("wall_broken", 24f, 14f, 2f, 0f), ("post_round", 8f, 12f, 0.8f, 0f), ("post_round", 16f, 0f, 0.8f, 0f) }) Put(id, x, z, 5f, room, yaw, 1f, 1);
            for (int i = 0; i < 26; i++) { float a = R(0, 6.28f), r = R(11f, 36f), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r; if (NearLand(x, z) && !InHome(x, z, 1f) && Line(Brook, x, z) > 5.5f && (V2(x, z) - V2(-10, 35)).magnitude > 10) Old("slabs", new Vector3(x, 0.02f, z), R(0, 360), R(0.8f, 1.15f), 0); }
        }

        /// <summary>Palms, ferns, broad leaves and moss rocks in groups, the way they grow: round stones, at walls, at the edge.</summary>
        static void Jungle()
        {
            bool Low(float x, float z) => x + z < -14f; int Group(float x, float z, int n, float spread, bool tall)
            {
                int k = 0; if (Free(x, z, 1.5f)) { Old("moss_rock_" + (tall ? _rng.Next(4, 6) : _rng.Next(1, 4)), new Vector3(x, -0.12f, z), R(0, 360), R(0.75f, 1.15f), 1, 1.3f); k++; }
                for (int i = 0; i < n * 4 && k < n; i++) { float a = R(0, 6.28f), r = R(1.2f, spread), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; string id = R(0, 1) < 0.42f ? "fern" : R(0, 1) < 0.45f ? "broadleaf" : R(0, 1) < 0.6f ? "moss_rock_" + _rng.Next(2, 4) : "pebbles"; bool stone = id.StartsWith("moss"); if (!Free(px, pz, stone ? 0.8f : 0.45f)) continue; Old(id, new Vector3(px, stone ? -0.1f : 0, pz), R(0, 360), stone ? R(0.45f, 0.85f) : R(0.7f, 1.25f), stone ? 1 : 0, stone ? 0.7f : 0.4f); k++; } return k;
            }
            foreach (var (x, z, s, id) in new[] { (11f, 21f, 1f, 1), (-15f, 14f, 1f, 2), (23f, -8f, 1f, 1), (-3.5f, -18f, 0.9f, 3), (15f, 27f, 1f, 2), (29f, 14f, 0.9f, 2), (-24f, 9f, 1.05f, 1), (3f, 22f, 0.95f, 3), (2f, 36f, 1.1f, 1), (-22f, 33f, 1f, 2), (24f, 32f, 0.9f, 3), (17f, -9f, 0.8f, 3), (-28f, -8f, 1f, 1), (10f, -26f, 1f, 2), (-14f, -23f, 0.95f, 1), (-20f, -22f, 1f, 3), (27f, -22f, 1.05f, 1), (18f, 16f, 1f, 1) })
                for (int i = 0; i < 50; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = 0.9f * Mathf.Sqrt(i), px = x + Mathf.Cos(a) * r, pz = z + Mathf.Sin(a) * r; if (!Free(px, pz, 0.9f)) continue; Old("palm_" + id, new Vector3(px, -0.05f, pz), R(0, 360), s * R(0.92f, 1.1f), 2, 0.8f); Group(px + R(-1.8f, 1.8f), pz + R(-1.8f, 1.8f), 5, 3f, false); break; }
            for (int i = 0, made = 0; i < 900 && made < 34; i++) { float x = R(-55, 44), z = R(-55, 44); if (!Free(x, z, 1.6f)) continue; bool rim = Mathf.Sqrt(x * x + z * z) > Edge(Deg(x, z)) - 9f; Group(x, z, rim ? 7 : 4, 3.2f, rim && (Low(x, z) || Shoulder(Deg(x, z)) > 0.4f)); made++; }
            // cliffs under and beyond the edge
            for (int i = 0; i < 90; i++) { float a = i * 4f + R(-1.5f, 1.5f), d = R(0.3f, 4.5f), r = Edge(a) + d, x = Mathf.Cos(a * Mathf.Deg2Rad) * r, z = Mathf.Sin(a * Mathf.Deg2Rad) * r; if (Line(Brook, x, z) < 4.5f || Mathf.Abs(Mathf.DeltaAngle(a, 45)) < 5 || (Mathf.Abs(x + 10) < 14.5f && z > 36)) continue; bool up = Shoulder(a) > 0.4f; Old("moss_rock_" + _rng.Next(4, 6), new Vector3(x, Mathf.Min(Land(x, z), 0) - (up ? 0.4f : 1.6f), z), R(0, 360), R(0.9f, 1.7f), 0); if (i % 5 == 0 && !up) Old("palm_" + _rng.Next(1, 4), new Vector3(x, Mathf.Max(Land(x, z), -4f), z), R(0, 360), R(0.8f, 1.1f), 0); }
        }
    }
}
