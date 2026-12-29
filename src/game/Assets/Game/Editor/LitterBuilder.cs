using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO.EditorTools
{
    public static partial class CryptBuilder
    {
        /// <summary>Strews small things over every floor the hero can walk on (call it after the walk mesh is baked): thick along the walls and in patches, thin where people walk. set: piece, how often, smallest and largest size.</summary>
        static void Strew(GameObject level, float perMetre, System.Func<Vector3, bool> where, params (string id, float weight, float a, float b)[] set)
        {
            var kinds = new List<(Litter.Kind k, float w, float a, float b, List<Vector4> at, List<Vector4> turn)>();
            foreach (var (id, w, a, b) in set)
            {
                string path = Piece(id); if (!File.Exists(path)) { Debug.LogWarning("[litter] no piece " + id); continue; } if (AssetImporter.GetAtPath(path) is ModelImporter mi && (mi.importAnimation || mi.animationType != ModelImporterAnimationType.None)) { mi.importAnimation = mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.importTangents = ModelImporterTangents.None; mi.SaveAndReimport(); }
                var f = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>(); kinds.Add((new Litter.Kind { Name = id, Mesh = f.sharedMesh, Mats = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => { var k = Kind(m.name.Split('.', ' ')[0]); if (!k.enableInstancing) { k.enableInstancing = true; EditorUtility.SetDirty(k); } return k; }).ToArray(), Pre = f.transform.localToWorldMatrix }, w, a, b, new List<Vector4>(), new List<Vector4>()));
            }
            if (kinds.Count == 0) return; float sum = kinds.Sum(k => k.w); var rng = new System.Random(4242); float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a); var tri = NavMesh.CalculateTriangulation(); int made = 0; Physics.SyncTransforms();
            for (int i = 0; i < tri.indices.Length; i += 3)
            {
                Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]]; float n = Vector3.Cross(b - a, c - a).magnitude * 0.5f * perMetre; int count = (int)n + (rng.NextDouble() < n - (int)n ? 1 : 0);
                for (int j = 0; j < count; j++)
                {
                    float u = Mathf.Sqrt((float)rng.NextDouble()), v = (float)rng.NextDouble(); var p = a * (1 - u) + b * (u * (1 - v)) + c * (u * v); float patch = Mathf.PerlinNoise(p.x * 0.23f + 50, p.z * 0.23f + 90), edge = NavMesh.FindClosestEdge(p, out var h, NavMesh.AllAreas) ? h.distance : 9f; if (Rnd(0, 1) > Mathf.Lerp(1f, 0.10f, Mathf.InverseLerp(0.2f, 2.6f, edge)) + Mathf.InverseLerp(0.52f, 0.75f, patch) * 0.8f) continue;
                    if (edge < 0.5f) p -= (h.position - p).normalized * -Rnd(0f, 0.3f); if (!Physics.Raycast(p + Vector3.up * 0.8f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.8f || where != null && !where(hit.point)) continue;
                    float pick = Mathf.Repeat((float)rng.NextDouble() * 0.6f + Mathf.PerlinNoise(p.x * 0.11f, p.z * 0.11f + 30) * 0.9f, 1f) * sum; int q = 0; while (q < kinds.Count - 1 && (pick -= kinds[q].w) > 0) q++; var t = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0, Rnd(0, 360), 0); kinds[q].at.Add(new Vector4(hit.point.x, hit.point.y, hit.point.z, Rnd(kinds[q].a, kinds[q].b))); kinds[q].turn.Add(new Vector4(t.x, t.y, t.z, t.w)); made++;
                }
            }
            var l = new GameObject("Litter").AddComponent<Litter>(); l.transform.SetParent(level.transform); foreach (var k in kinds) { k.k.At = k.at.ToArray(); k.k.Turn = k.turn.ToArray(); l.Kinds.Add(k.k); } Debug.Log($"[litter] {made} small things of {kinds.Count} kinds");
        }
        static readonly (string, float, float, float)[] HallLitter = { ("lt_stones_a", 5, .7f, 1.3f), ("lt_stones_b", 5, .7f, 1.3f), ("lt_bones_a", 2.2f, .8f, 1.2f), ("lt_bones_b", 2.2f, .8f, 1.2f), ("lt_skull", .7f, .9f, 1.1f), ("lt_ribs", .8f, .8f, 1.1f), ("lt_shards", 2.4f, .8f, 1.3f), ("lt_slab", .8f, .5f, .9f), ("lt_candles", .8f, .9f, 1.2f), ("lt_arrows", .8f, .9f, 1.1f), ("lt_chain", .6f, .8f, 1.1f), ("lt_mush", .45f, .8f, 1.2f), ("lt_roots", 1.6f, .8f, 1.4f), ("lt_books", .5f, .9f, 1.1f), ("lt_coins", .35f, .9f, 1.2f) };
        static readonly (string, float, float, float)[] FortLitter = { ("lt_ash", 3, .7f, 1.4f), ("lt_cinder", 4, .7f, 1.4f), ("lt_stones_a", 4, .7f, 1.3f), ("lt_stones_b", 4, .7f, 1.3f), ("lt_bones_a", 1.6f, .8f, 1.2f), ("lt_skull", .6f, .9f, 1.1f), ("lt_ribs", .7f, .8f, 1.1f), ("lt_blade", .5f, .9f, 1.1f), ("lt_helmet", .5f, .9f, 1.1f), ("lt_cloth", .7f, .8f, 1.2f), ("lt_arrows", 1.2f, .9f, 1.1f), ("lt_slab", 1.5f, .7f, 1.2f), ("lt_chain", .6f, .9f, 1.1f) };
        static readonly (string, float, float, float)[] TownLitter = { ("lt_tuft_a", 5, .7f, 1.3f), ("lt_tuft_b", 5, .7f, 1.3f), ("lt_clover", 4, .7f, 1.4f), ("lt_flowers_a", 1.6f, .8f, 1.2f), ("lt_flowers_b", 1.6f, .8f, 1.2f), ("lt_leaves_a", 3, .8f, 1.3f), ("lt_leaves_b", 3, .8f, 1.3f), ("lt_twigs", 1.4f, .8f, 1.2f), ("lt_stones_a", 2, .6f, 1f) };
        static readonly (string, float, float, float)[] WoodLitter = { ("lt_leaves_a", 5, .9f, 1.6f), ("lt_leaves_b", 5, .9f, 1.6f), ("lt_twigs", 3, .8f, 1.4f), ("lt_roots", 2, .9f, 1.6f), ("lt_clover", 3, .8f, 1.5f), ("lt_tuft_a", 3, .8f, 1.4f), ("lt_mush", 1.3f, .9f, 1.5f), ("lt_stones_a", 1.4f, .7f, 1.2f), ("lt_flowers_a", 1.2f, .8f, 1.2f) };
    }
}
