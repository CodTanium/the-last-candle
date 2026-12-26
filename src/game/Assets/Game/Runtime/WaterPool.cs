using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Shallow water: slows whoever wades through it and shows rings and splashes.</summary>
    public sealed class WaterPool : MonoBehaviour
    {
        public Vector2 Size; public float Level = -0.1f; public static readonly List<WaterPool> All = new List<WaterPool>(); float _next;
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public bool Has(Vector3 p) { var d = p - transform.position; return Mathf.Abs(d.x) < Size.x / 2 && Mathf.Abs(d.z) < Size.y / 2; }
        public static WaterPool At(Vector3 p) { foreach (var w in All) if (w.Has(p)) return w; return null; }
        public static bool Wading(Vector3 p) { var w = At(p); return w != null && p.y < w.Level; }
        void Update()
        {
            if (Time.time < _next) return; _next = Time.time + 0.22f;
            foreach (var a in Actor.All) if (a != null && a.Alive && a.Team != Team.Neutral && Has(a.transform.position) && a.transform.position.y < Level) Ripple.At(new Vector3(a.transform.position.x, Level + 0.015f, a.transform.position.z), 0.5f + a.Radius);
        }
    }
}
