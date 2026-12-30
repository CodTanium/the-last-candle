using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>The person on the platform who opens the way to the arena.</summary>
    public sealed class ArenaKeeper : MonoBehaviour { public static readonly List<ArenaKeeper> All = new List<ArenaKeeper>(); void Update() { var pc = PlayerController.Instance; if (!Arena.Back || pc == null || Time.timeSinceLevelLoad < 0.2f) return; Arena.Back = false; pc.Teleport(transform.position + transform.forward * 1.7f); CameraRig.Snap(); } void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this); }
}
