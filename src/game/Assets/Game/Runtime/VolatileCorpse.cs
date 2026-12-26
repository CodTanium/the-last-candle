using UnityEngine;

namespace TypeO
{
    /// <summary>Volatile monsters burst one second after they fall. Step out of the red ring.</summary>
    public sealed class VolatileCorpse : MonoBehaviour
    {
        float _t = 1f, _r, _d; public static int Bursts;
        public static void Arm(Vector3 at, float radius, float damage) { var v = new GameObject("Volatile").AddComponent<VolatileCorpse>(); v.transform.position = at; v._r = radius; v._d = damage; Telegraph.Show(at, Vector3.forward, radius, 360f, 1f); var l = v.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.1f); l.range = 6f; }
        void Update() { _t -= Time.deltaTime; GetComponent<Light>().intensity = (1f - _t) * 25f * (0.6f + 0.4f * Mathf.Sin(_t * 50f)); if (_t > 0f) return; Bursts++; Physical.Explode(transform.position, _r, _d); Strike.Ground(transform.position, _r * 0.6f, new Color(1f, 0.5f, 0.1f)); Sfx.Play("explode", transform.position); Destroy(gameObject); }
    }
}
