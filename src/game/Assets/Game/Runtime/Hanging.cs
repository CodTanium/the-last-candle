using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Hangs from a point and swings when hit or when something explodes near it (chandeliers, cages, chains).</summary>
    public sealed class Hanging : MonoBehaviour
    {
        public float Length = 2.5f; public float Breeze = 0.35f; Rigidbody _rb; float _seed;
        void Start()
        {
            _seed = Random.value * 50f; _rb = GetComponent<Rigidbody>(); var j = gameObject.AddComponent<ConfigurableJoint>(); j.autoConfigureConnectedAnchor = false; j.anchor = transform.InverseTransformVector(Vector3.up * Length); j.connectedAnchor = transform.position + Vector3.up * Length;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked;
        }
        void FixedUpdate() { if (_rb != null) _rb.AddForce(new Vector3(Mathf.PerlinNoise(_seed, Time.time * 0.4f) - 0.5f, 0f, Mathf.PerlinNoise(_seed + 9f, Time.time * 0.4f) - 0.5f) * Breeze * 2f, ForceMode.Acceleration); }
    }
}
