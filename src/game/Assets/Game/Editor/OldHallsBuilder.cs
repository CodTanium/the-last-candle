using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The halls below in the same old stone as Candlepeak: carved surfaces for walls, floors and columns, and pieces of the kit (Models/Ruins)
    /// along the walls. Pieces go only where the colliders say the place is free, never near a door, a pit or water, so every path stays open.
    /// </summary>
    public static partial class CryptBuilder
    {
        static readonly List<Vector3> _doorsAt = new List<Vector3>();

        /// <summary>Photo stone with worn corners and moss. The tint keeps the mood of the room, warmed by the sun.</summary>
        static Material Carve(string name, string pack, Color tint, float metres, float wet)
        {
            var m = new Material(Shader.Find("NewGame/Carved")) { name = name, enableInstancing = true }; m.SetTexture("_Map", Tex(Photo(pack, "Color"))); m.SetTexture("_Nrm", Tex(Photo(pack, "NormalGL"), true));
            Color Warm(float k) => new Color(tint.r * k * 0.98f, tint.g * k * 1.00f, tint.b * k * 1.06f); bool floor = name.EndsWith("Floor"), dry = name.StartsWith("Library") || name.StartsWith("Forge"); float bright = name == "LandingFloor" || name == "OssuaryFloor" || name == "CryptFloor" ? 0.5f : name == "CisternFloor" ? 0.6f : name == "VaultFloor" ? 1.15f : floor ? 0.95f : 0.95f; if (floor) bright *= name == "VaultFloor" ? 0.65f : name == "GaolFloor" ? 0.72f : bright < 0.7f ? 1f : 0.82f; /* calm dark floors: whoever stands on them is what the eye finds first */ m.SetColor("_Tint", Warm(1.1f * bright)); m.SetColor("_Tint2", Warm(1.75f * bright)); m.SetFloat("_Scale", 1f / metres); m.SetFloat("_Relief", 1.4f); m.SetFloat("_Moss", dry ? 0f : name.StartsWith("Vault") ? 0.35f : floor ? 0.55f : 1f); m.SetFloat("_Smooth", wet * 0.4f); m.SetFloat("_Window", 0f); return Overwrite(m, $"{Art}/{name}.mat");
        }

        /// <summary>Wall pieces that sink before the camera take what hangs on them along.</summary>
        static void Hang(string id, Vector3 at, float yaw, float size)
        {
            var g = Old(id, at, yaw, size, 0); if (g == null) return; var wall = _lv.GetComponentsInChildren<Cutaway>().Where(c => c.Box.Contains(at)).OrderBy(c => (c.Box.center - at).sqrMagnitude).FirstOrDefault(); if (wall != null) g.transform.SetParent(wall.transform, true);
        }

        static void OldHalls(IEnumerable<Rect> rooms, Rect landing, Rect library, Rect forge)
        {
            _old.Clear(); Physics.SyncTransforms(); var put = new List<Vector3>(); var bad = _map.Holes.Concat(_map.Water).ToList(); int made = 0;
            bool Clear(float x, float z, float rad, float door)
            {
                var p = new Vector3(x, 0, z); if (_doorsAt.Any(d => (d - p).sqrMagnitude < (door + rad) * (door + rad)) || bad.Any(h => RR(h.xMin - rad - 0.6f, h.xMax + rad + 0.6f, h.yMin - rad - 0.6f, h.yMax + rad + 0.6f).Contains(new Vector2(x, z)))) return false;
                return put.All(q => (new Vector2(q.x, q.z) - new Vector2(x, z)).magnitude > q.y + rad) && !Physics.CheckBox(new Vector3(x, 1.1f, z), new Vector3(rad, 0.95f, rad), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            }
            GameObject Put(string id, float x, float z, float rad, float yaw, float size, int solid, float sink = 0f) { var g = Old(id, new Vector3(x, -sink, z), yaw, size, solid); if (g == null) return null; put.Add(new Vector3(x, rad, z)); made++; Physics.SyncTransforms(); return g; }
            foreach (var r in rooms)
            {
                bool dry = r == library || r == forge, home = r == landing; float area = r.width * r.height;
                // a point along a wall, "off" metres away from it; the way the wall looks
                (float x, float z, float yaw) Side(char s, float t, float off) => s == 'N' ? (Mathf.Lerp(r.xMin + 1, r.xMax - 1, t), r.yMax - off, 180f) : s == 'E' ? (r.xMax - off, Mathf.Lerp(r.yMin + 1, r.yMax - 1, t), 270f) : s == 'S' ? (Mathf.Lerp(r.xMin + 1, r.xMax - 1, t), r.yMin + off, 0f) : (r.xMin + off, Mathf.Lerp(r.yMin + 1, r.yMax - 1, t), 90f);
                bool Along(string sides, float off, float rad, System.Action<float, float, float> act) { for (int i = 0; i < 30; i++) { var (x, z, yaw) = Side(sides[_rng.Next(sides.Length)], R(0, 1), off); if (!Clear(x, z, rad, 2.9f)) continue; act(x, z, yaw); return true; } return false; }
                // fire bowls: two at the far walls, one or two at the broken ones
                for (int i = 0; i < (area > 500 ? 4 : 3); i++) Along(i < 2 ? "NE" : "SW", 1.15f, 0.6f, (x, z, yaw) => { Put("fire_stand", x, z, 2.2f, R(0, 360), 1f, 0); Solid(_lv, "Fire stand", new Vector3(x, 0.8f, z), new Vector3(0.9f, 1.6f, 0.9f)); Point(_lv, "Fire bowl", new Vector3(x, 1.8f, z), new Color(1f, 0.54f, 0.22f), 11f, 9.5f, false, 0.35f); });
                // old columns and fallen ones
                for (int i = 0; i < 2; i++) Along("NE", 1.5f, 1.1f, (x, z, yaw) => Put(i == 0 ? "column_broken" : "pillar_tall", x, z, 1.4f, R(0, 360), 0.85f, 1));
                // moss rocks with plants around them, in corners and along the walls; the burnt rooms get only rubble
                for (int i = 0; i < Mathf.RoundToInt(area / 75f); i++) Along(home ? "SW" : "NESW", R(0.9f, 1.3f), 0.8f, (x, z, yaw) =>
                {
                    Put("moss_rock_" + _rng.Next(1, 4), x, z, 0.8f, R(0, 360), R(0.5f, 0.8f), 1, 0.1f);
                    for (int k = 0; k < 5; k++) { float a = R(0, 6.28f), d = R(1f, 1.7f), px = x + Mathf.Cos(a) * d, pz = z + Mathf.Sin(a) * d; if (!r.Contains(new Vector2(px, pz)) || !Clear(px, pz, 0.15f, 2.2f)) continue; Put(dry || k > 3 ? "pebbles" : k % 2 == 0 ? "fern" : "broadleaf", px, pz, 0.35f, R(0, 360), R(0.7f, 1.1f), 0); }
                });
                if (!dry) for (int i = 0; i < Mathf.RoundToInt(area / 40f); i++) Along("NESW", R(0.4f, 0.8f), 0.2f, (x, z, yaw) => Put(R(0, 1) < 0.6f ? "fern" : "broadleaf", x, z, 0.5f, R(0, 360), R(0.75f, 1.2f), 0));
                if (!dry) for (int i = 0; i < (home ? 1 : 2); i++) Along("NE", 1.7f, 0.6f, (x, z, yaw) => Put("palm_" + _rng.Next(1, 4), x, z, 1f, R(0, 360), R(0.62f, 0.78f), 2, 0.05f));
                // vines over the high walls
                if (r != forge) for (int i = 0; i < Mathf.RoundToInt((r.width + r.height) / 7f); i++) { char s = i % 2 == 0 ? 'N' : 'E'; var (x, z, yaw) = Side(s, R(0.03f, 0.97f), 0.12f); if (_doorsAt.All(d => (d - new Vector3(x, 0, z)).magnitude > 3.2f) && put.All(q => q.y > 0 || (new Vector2(q.x, q.z) - new Vector2(x, z)).magnitude > 2.2f)) { Hang("vines", new Vector3(x, R(2.2f, 2.8f), z), yaw, R(0.9f, 1.25f)); put.Add(new Vector3(x, 0, z)); } }
                // small stones
                for (int i = 0; i < 6; i++) Along("NESW", R(0.4f, 1.6f), 0.2f, (x, z, yaw) => Put("pebbles", x, z, 0.4f, R(0, 360), R(0.8f, 1.2f), 0));
            }
            Debug.Log($"[halls] {made} pieces of old stone");
        }
    }
}
