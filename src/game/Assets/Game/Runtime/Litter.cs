using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>
    /// Thousands of tiny things on the floor (bones, shards, leaves, candle stubs) without thousands of objects: the places are
    /// laid out by the builders, the pictures are drawn in batches, and only round the hero.
    /// </summary>
    public sealed class Litter : MonoBehaviour
    {
        [System.Serializable] public sealed class Kind { public string Name; public Mesh Mesh; public Material[] Mats; public Matrix4x4 Pre = Matrix4x4.identity; public Vector4[] At = new Vector4[0]; public Vector4[] Turn = new Vector4[0]; }   // At: place + size, Turn: rotation
        public List<Kind> Kinds = new List<Kind>(); public float Cell = 14f, Reach = 44f; public int Total => Kinds.Sum(k => k.At.Length); public int Drawn { get; private set; }
        sealed class Batch { public Mesh M; public Material[] Mats; public Matrix4x4[] Tr; public Bounds B; }
        readonly List<Batch> _all = new List<Batch>(); readonly Plane[] _planes = new Plane[6];

        void Start()
        {
            foreach (var k in Kinds)
            {
                if (k.Mesh == null) continue; var cells = new Dictionary<Vector2Int, List<Matrix4x4>>();
                for (int i = 0; i < k.At.Length; i++) { var p = k.At[i]; var q = k.Turn[i]; var key = new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell)); if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<Matrix4x4>(); l.Add(Matrix4x4.TRS(p, new Quaternion(q.x, q.y, q.z, q.w), Vector3.one * p.w) * k.Pre); }
                foreach (var c in cells.Values) for (int i = 0; i < c.Count; i += 500) { var tr = c.Skip(i).Take(500).ToArray(); var b = new Bounds((Vector3)tr[0].GetColumn(3), Vector3.one * 2f); foreach (var m in tr) b.Encapsulate((Vector3)m.GetColumn(3)); b.Expand(2.5f); _all.Add(new Batch { M = k.Mesh, Mats = k.Mats, Tr = tr, B = b }); }
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main; var pc = PlayerController.Instance; if (cam == null || pc == null || global::TypeO.Meadow.Off) return; GeometryUtility.CalculateFrustumPlanes(cam, _planes); var p = pc.transform.position; Drawn = 0;
            foreach (var b in _all)
            {
                if (b.B.SqrDistance(p) > Reach * Reach || !GeometryUtility.TestPlanesAABB(_planes, b.B)) continue; Drawn += b.Tr.Length;
                for (int s = 0; s < b.M.subMeshCount && s < b.Mats.Length; s++) Graphics.RenderMeshInstanced(new RenderParams(b.Mats[s]) { worldBounds = b.B, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, renderingLayerMask = 1u }, b.M, s, b.Tr);
            }
        }
    }
}
