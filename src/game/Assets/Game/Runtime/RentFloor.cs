using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// One floor of a house that can be rented. Free: the furniture of the owner stands there. Rented: the owner's things and people leave (the people move one floor down) and the hero fills the room.
    /// What stands where, floor, walls and light are kept in HomeBook and saved with the hero. Placed by Editor/HouseBuilder.cs.
    /// </summary>
    public sealed class RentFloor : MonoBehaviour
    {
        public House Home; public int Floor = 2, Rent = 60; public string Key = "", Title = ""; public static readonly List<RentFloor> All = new List<RentFloor>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public House.Level Level => Home.Levels[Floor + 1]; public Transform Box { get; private set; } public readonly List<GameObject> Placed = new List<GameObject>(); Material[][] _floor, _wall; bool _mine; Light _light; public float Half => Home.Size.y / 2f; public const float Wide = 4f, HoleX = 2.3f, HoleZ = 1.8f;
        public bool Here => House.Now == Home && House.Floor == Floor; public HomeBook.Lease Lease => HomeBook.Of(Key); public static RentFloor Now => All.FirstOrDefault(f => f.Here);
        void Start()
        {
            _floor = Level.Floor.Select(r => r.sharedMaterials).ToArray(); _wall = Level.Walls.Select(r => r.sharedMaterials).ToArray(); Box = new GameObject("Home of the hero").transform; Box.SetParent(Level.In.transform, false); Box.localScale = Vector3.one / Home.transform.localScale.x; Refresh();
        }
        public Vector3 World(float x, float z, float y = 0f) => Home.transform.TransformPoint(new Vector3(x, Home.Foot + Floor * House.Storey + y, z)); public Vector3 Local(Vector3 p) { var l = Home.transform.InverseTransformPoint(p); l.y -= Home.Foot + Floor * House.Storey; return l; }

        /// <summary>Makes the room look like what the book says.</summary>
        public void Refresh()
        {
            if (Box == null) return; bool mine = Lease != null && !Lease.Shut; if (mine != _mine)
            {
                _mine = mine; foreach (Transform t in Level.In.transform) if (t != Box && !t.name.Contains("rail") && !t.name.Contains("stairs")) t.gameObject.SetActive(!mine);
                foreach (var w in Level.Walls) if (w != null && w.transform.IsChildOf(Level.In.transform)) w.enabled = !mine;
                // the people of this floor move one floor down, and back when the room is given up
                var below = Home.Levels[Floor]; var from = mine ? Level.Folk.transform : below.Folk.transform; var to = mine ? below.Folk.transform : Level.Folk.transform; foreach (var n in from.GetComponentsInChildren<Npc>(true)) if (mine || _moved.Contains(n)) { n.transform.SetParent(to, true); n.transform.position += Vector3.up * (House.Storey * Home.transform.lossyScale.y * (mine ? -1 : 1)); if (mine) _moved.Add(n); }
                if (!mine) _moved.Clear();
            }
            foreach (var g in Placed) if (g != null) Destroy(g); Placed.Clear(); if (!mine) { Paint(null, null); if (_light != null) _light.gameObject.SetActive(false); return; }
            foreach (var o in Lease.Things) Make(o); Paint(DecorSet.All.Floors.Find(f => f.Id == Lease.Floor)?.Mat, DecorSet.All.Walls.Find(f => f.Id == Lease.Wall)?.Mat);
            if (_light == null) { _light = new GameObject("Room light").AddComponent<Light>(); _light.transform.SetParent(Box, false); _light.transform.position = World(-0.6f, 0, 2.45f); _light.type = LightType.Point; _light.range = 11f; _light.shadows = LightShadows.None; } _light.gameObject.SetActive(true); var (_, c, power) = HomeBook.Lights[Mathf.Clamp(Lease.Light, 0, HomeBook.Lights.Length - 1)]; _light.color = c; _light.intensity = power;
        }
        readonly List<Npc> _moved = new List<Npc>();
        void Paint(Material floor, Material wall) { for (int i = 0; i < Level.Floor.Length; i++) if (Level.Floor[i] != null) Level.Floor[i].sharedMaterials = floor == null ? _floor[i] : _floor[i].Select(_ => floor).ToArray(); for (int i = 0; i < Level.Walls.Length; i++) { var r = Level.Walls[i]; if (r == null) continue; r.sharedMaterials = wall == null ? _wall[i] : _wall[i].Select(m => m != null && (m.name.Contains("Plaster") || m.name.Contains("Brick")) ? wall : m).ToArray(); } }
        public GameObject Make(HomeBook.Item o)
        {
            var d = DecorSet.Get(o.Id); if (d == null || d.Prefab == null) return null; var g = Instantiate(d.Prefab, Box); g.name = "Home " + o.Id; Set(g, o); var c = g.GetComponent<BoxCollider>(); if (c != null && d.Kind == "floor") { var n = g.AddComponent<NavMeshObstacle>(); n.carving = true; n.shape = NavMeshObstacleShape.Box; n.center = c.center; n.size = c.size; } Placed.Add(g); return g;
        }
        public void Set(GameObject g, HomeBook.Item o) { g.transform.position = World(o.X, o.Z, o.Y); g.transform.rotation = Home.transform.rotation * Quaternion.Euler(0, o.Yaw, 0); }
    }
}
