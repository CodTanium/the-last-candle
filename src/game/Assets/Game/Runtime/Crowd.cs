using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>
    /// The audience as flocks: three blocks (army and allies, senate and money, the people), each a third of the bowl with its own clothes, order and temper, plus the court of Caesar and the condemned.
    /// A flock is built from a few benches of people that are one mesh each (Editor/ColosseumBuilder.cs, Bench); the graphics card repeats them, and NewGame/Crowd gives everybody on them their own colours and moment.
    /// </summary>
    public sealed class Crowd : MonoBehaviour
    {
        [System.Serializable] public sealed class Flock
        {
            public string Name = ""; public Mesh[] Benches = new Mesh[0]; public int[] Souls = new int[0]; public Vector4[] At = new Vector4[0]; public int[] Bench = new int[0];
            /// <summary>x how much they move as one body, y how fast, z how big, w how easily they stand up.</summary>
            public Vector4 Temper = new Vector4(0, 1, 1, 1); public int Colours; public int People => Bench.Sum(b => Souls[b]);
        }
        public Material Look; public List<Flock> Flocks = new List<Flock>(); Matrix4x4[][][] _m; RenderParams[] _rp; public int Count => Flocks.Sum(f => f.People); public int Benches => Flocks.Sum(f => f.At.Length);
        static readonly int TemperId = Shader.PropertyToID("_Temper"), ColoursId = Shader.PropertyToID("_Colours");
        void Start()
        {
            _m = Flocks.Select(f => Enumerable.Range(0, f.Benches.Length).Select(b => f.At.Where((_, i) => f.Bench[i] == b).Select(s => Matrix4x4.TRS(new Vector3(s.x, s.y, s.z), Quaternion.Euler(0, s.w, 0), Vector3.one)).ToArray()).ToArray()).ToArray();
            _rp = Flocks.Select(f => { var p = new MaterialPropertyBlock(); p.SetVector(TemperId, f.Temper); p.SetFloat(ColoursId, f.Colours); var box = new Bounds(f.At.Length > 0 ? (Vector3)f.At[0] : Vector3.zero, Vector3.one); foreach (var a in f.At) box.Encapsulate((Vector3)a); box.Expand(8f); return new RenderParams(Look) { matProps = p, worldBounds = box, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer, lightProbeUsage = LightProbeUsage.Off }; }).ToArray();
        }
        void Update() { if (_m == null) return; for (int f = 0; f < _m.Length; f++) for (int b = 0; b < _m[f].Length; b++) if (_m[f][b].Length > 0) Graphics.RenderMeshInstanced(_rp[f], Flocks[f].Benches[b], 0, _m[f][b]); }
    }
}
