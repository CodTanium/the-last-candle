using UnityEngine;

namespace TypeO
{
    /// <summary>A wisp that rises from the dead, then flies to the hero and becomes mana (MasimousII).</summary>
    public sealed class SoulOrb : MonoBehaviour
    {
        Vector3 _v; float _t, _delay; static Material _m;
        public static void Rise(Vector3 at, float delay)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>()); go.name = "soul"; go.transform.position = at; go.transform.localScale = Vector3.one * 0.13f; if (_m == null) { _m = new Material(Fx.AddMat); _m.SetColor("_BaseColor", new Color(0.7f, 1.5f, 3f, 1f)); } var r = go.GetComponent<Renderer>(); r.sharedMaterial = _m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tr = go.AddComponent<TrailRenderer>(); tr.sharedMaterial = Fx.AddMat; tr.time = 0.28f; tr.startWidth = 0.12f; tr.endWidth = 0f; tr.startColor = new Color(0.4f, 0.8f, 1f, 0.8f); tr.endColor = new Color(0.2f, 0.4f, 1f, 0f); var o = go.AddComponent<SoulOrb>(); o._delay = delay; o._v = Random.insideUnitSphere * 1.5f + Vector3.up * 3f;
        }
        void Update()
        {
            _t += Time.deltaTime; var pc = PlayerController.Instance; if (pc == null || _t > 6f) { Destroy(gameObject); return; } var to = pc.transform.position + Vector3.up * 1.1f - transform.position;
            if (_t < _delay) _v *= 1f - 2.5f * Time.deltaTime; else { _v = Vector3.Lerp(_v, to.normalized * Mathf.Min(20f, 5f + _t * 12f), 7f * Time.deltaTime); if (to.magnitude < 0.5f) { pc.Power.GainMana(2.5f); pc.Power.Orbs++; Destroy(gameObject); return; } }
            transform.position += _v * Time.deltaTime;
        }
    }
}
