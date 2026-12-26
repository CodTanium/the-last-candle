using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>A hole in the floor: abyss or lava. Whoever is knocked in is gone; the hero is pulled back with a wound.</summary>
    public sealed class DeathPit : MonoBehaviour
    {
        public Vector2 Size; public float Surface = -4f; public bool Lava;
        public static readonly List<DeathPit> All = new List<DeathPit>(); public static int Kills;
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { All.Clear(); Kills = 0; }
        public static DeathPit At(Vector3 p, float grow = 0f) { foreach (var z in All) { var d = p - z.transform.position; if (Mathf.Abs(d.x) < z.Size.x / 2 + grow && Mathf.Abs(d.z) < z.Size.y / 2 + grow) return z; } return null; }
    }
}
