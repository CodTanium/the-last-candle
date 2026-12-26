using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Floats on the water of a pool: pushed up in proportion to depth, with drag, plus a slow swell.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Buoyant : MonoBehaviour
    {
        public float Radius = 0.45f; Rigidbody _rb; void Awake() => _rb = GetComponent<Rigidbody>();
        void FixedUpdate()
        {
            var w = WaterPool.At(transform.position); if (w == null) return;
            float level = w.Level + 0.04f * Mathf.Sin(Time.time * 1.3f + transform.position.x * 1.7f), depth = Mathf.Clamp01((level - (_rb.worldCenterOfMass.y - Radius)) / (Radius * 2f)); if (depth <= 0f) return;
            _rb.AddForce(Vector3.up * 9.81f * depth * 1.9f, ForceMode.Acceleration); _rb.AddForce(-_rb.linearVelocity * 1.6f * depth, ForceMode.Acceleration); _rb.AddTorque(-_rb.angularVelocity * 1.2f * depth, ForceMode.Acceleration);
        }
    }
}
