using UnityEngine;

namespace TypeO
{
    /// <summary>A thing a villager holds: small ones in the fist (Length = size in metres), big ones before the chest.</summary>
    public sealed class HeldThing : MonoBehaviour { public bool Big; public float Length = 0.8f; }
}
