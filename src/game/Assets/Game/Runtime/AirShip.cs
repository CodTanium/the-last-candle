using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The ship itself: the envelope breathes, the wings beat, the burner roars when it climbs.</summary>
    public sealed class AirShip : MonoBehaviour
    {
        public Transform WingL, WingR, Envelope, Prop; public Light Flame; public static AirShip Now { get; private set; } public float Beat = 0.12f, Heat; float _w, _puff; void OnEnable() => Now = this; void OnDisable() { if (Now == this) Now = null; }
        void Update()
        {
            _w += Time.deltaTime * Mathf.Lerp(0.7f, 3.4f, Beat); float a = Mathf.Sin(_w) * Mathf.Lerp(3f, 24f, Beat) + Mathf.Lerp(38f, 4f, Mathf.Clamp01(Beat * 3f)); if (WingR != null) WingR.localRotation = Quaternion.Euler(0, 0, a); if (WingL != null) WingL.localRotation = Quaternion.Euler(0, 180, a); float b = 1f + 0.006f * Mathf.Sin(Time.time * 1.3f); if (Envelope != null) { Envelope.localScale = new Vector3(b, 2f - b, b); Envelope.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 0.8f, 0, Mathf.Sin(Time.time * 0.9f) * 0.8f); }
            if (Flame != null) Flame.intensity = (5f + 26f * Heat) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 9f, 1f)); if (Heat > 0.5f && Time.time > _puff) { _puff = Time.time + 0.12f; Juice.Rise(transform.TransformPoint(new Vector3(0, 2.6f, 0)), new Color(1f, 0.6f, 0.2f), 3, 0.25f, 4f); }
        }
    }
}
