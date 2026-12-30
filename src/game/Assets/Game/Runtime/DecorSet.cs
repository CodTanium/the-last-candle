using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Everything you can put in a rented home, and the floors and walls to choose from. Made by Editor/DecorBuilder.cs: Resources/DecorSet.</summary>
    public sealed class DecorSet : ScriptableObject
    {
        /// <summary>floor = stands and blocks the way; rug = lies flat; wall = hangs; small = may stand on something else.</summary>
        [Serializable] public sealed class Thing { public string Id = "", Name = "", Group = "", Kind = "floor"; public int Price; public GameObject Prefab; public Texture2D Icon; public Vector3 Size, Middle; }
        [Serializable] public sealed class Paint { public string Id = "", Name = ""; public int Price; public Material Mat; public Color Show = Color.white; }
        public List<Thing> Things = new List<Thing>(); public List<Paint> Floors = new List<Paint>(), Walls = new List<Paint>(); static DecorSet _i; static Dictionary<string, Thing> _by;
        public static DecorSet All { get { if (_i == null) { _i = Resources.Load<DecorSet>("DecorSet"); _by = null; } return _i; } }
        public static Thing Get(string id) { if (All == null) return null; if (_by == null) { _by = new Dictionary<string, Thing>(); foreach (var t in _i.Things) _by[t.Id] = t; } return _by.TryGetValue(id, out var v) ? v : null; }
        public static readonly string[] Groups = { "Beds, seats", "Tables", "Storage", "Light, fire", "Rugs", "Walls", "Plants", "Curiosities", "Statues" };
    }
}
