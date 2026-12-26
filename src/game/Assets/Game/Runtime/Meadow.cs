using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>Thousands of small plants drawn straight on the graphics card, only near the camera's target. At = x, height, z, turn.</summary>
    public sealed class Meadow : MonoBehaviour
    {
        public Mesh Mesh; public Material[] Materials; public Vector4[] At = new Vector4[0]; public float Radius = 40f; public static int Drawn; public static bool Off;
        const float Cell = 12f; readonly Dictionary<Vector2Int, Matrix4x4[]> _cells = new Dictionary<Vector2Int, Matrix4x4[]>();
        void Start()
        {
            var tmp = new Dictionary<Vector2Int, List<Matrix4x4>>(); foreach (var a in At) { var k = new Vector2Int(Mathf.FloorToInt(a.x / Cell), Mathf.FloorToInt(a.z / Cell)); if (!tmp.TryGetValue(k, out var l)) tmp[k] = l = new List<Matrix4x4>(); if (l.Count < 1023) l.Add(Matrix4x4.TRS(new Vector3(a.x, -0.02f, a.z), Quaternion.Euler(0, a.w, 0), new Vector3(a.y, a.y, a.y))); }
            foreach (var kv in tmp) _cells[kv.Key] = kv.Value.ToArray();
        }
        void Update()
        {
            var pc = PlayerController.Instance; if (Off || pc == null || Mesh == null) return; if (Time.frameCount != _frame) { _frame = Time.frameCount; Drawn = 0; } var cam = Camera.main; var c = pc.transform.position; if (cam != null) c += new Vector3(cam.transform.forward.x, 0, cam.transform.forward.z).normalized * 9f;
            foreach (var kv in _cells)
            {
                var m = new Vector3((kv.Key.x + 0.5f) * Cell, 0, (kv.Key.y + 0.5f) * Cell); if ((m - c).WithY(0).magnitude > Radius) continue;
                for (int s = 0; s < Mesh.subMeshCount && s < Materials.Length; s++) Graphics.RenderMeshInstanced(new RenderParams(Materials[s]) { worldBounds = new Bounds(m, new Vector3(Cell + 2, 6, Cell + 2)), receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off }, Mesh, s, kv.Value); Drawn += kv.Value.Length;
            }
        }
        static int _frame;
    }
}
