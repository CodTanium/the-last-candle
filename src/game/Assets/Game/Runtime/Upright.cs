using UnityEngine;

namespace TypeO
{
    /// <summary>Stays upright although its parent turns to the camera.</summary>
    public sealed class Upright : MonoBehaviour { void LateUpdate() => transform.rotation = Quaternion.Euler(0f, 45f, 0f); }
}
