using UnityEngine;

namespace TypeO
{
    /// <summary>The Mayur, the maharaja's own submarine for one person: it rides on the river, its screw turns slowly, its lamps breathe. Later the hero may borrow it.</summary>
    public sealed class RoyalSub : MonoBehaviour
    {
        public Transform Screw; public Light Lamp; Vector3 _at; Quaternion _q; float _power;
        void Awake() { _at = transform.position; _q = transform.rotation; if (Lamp != null) _power = Lamp.intensity; }
        void Update()
        {
            float t = Time.time; transform.SetPositionAndRotation(_at + new Vector3(0, 0.055f * Mathf.Sin(t * 0.9f) + 0.02f * Mathf.Sin(t * 2.3f + 1), 0), _q * Quaternion.Euler(1.5f * Mathf.Sin(t * 0.7f), 0.8f * Mathf.Sin(t * 0.31f), 0.9f * Mathf.Sin(t * 0.55f + 2)));
            if (Screw != null) Screw.Rotate(70f * Time.deltaTime, 0, 0, Space.Self); if (Lamp != null) Lamp.intensity = _power * (0.9f + 0.1f * Mathf.Sin(t * 1.7f));
        }
    }
}
