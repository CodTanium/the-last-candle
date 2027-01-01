using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Something that turns: the sails of the mill with the wind, the mill stone while somebody grinds.</summary>
    public sealed class FarmTurn : MonoBehaviour
    {
        public string Kind = "sails"; float _v; void Update() { float want = Kind == "sails" ? Ambience.Now is Ambience.Sky.Storm ? 60f : Ambience.Now is Ambience.Sky.Clear ? 16f : 28f : FarmWork.On && FarmWork.Doing.StartsWith("Grind") && (FarmWork.At - transform.position).sqrMagnitude < 9f ? 90f : 0f; _v = Mathf.MoveTowards(_v, want, Time.deltaTime * 30f); if (_v > 0.01f) transform.Rotate(Kind == "sails" ? Vector3.forward : Vector3.up, _v * Time.deltaTime, Space.Self); }
    }
}
