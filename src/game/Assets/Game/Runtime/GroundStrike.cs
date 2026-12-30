using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>A marked circle that strikes after its warning time (boss rain, traps).</summary>
    public sealed class GroundStrike : MonoBehaviour
    {
        float _t, _r; HitSpec _h; Actor _by; Color _c; public static int Made;
        public static void At(Vector3 p, float radius, float warn, HitSpec h, Actor by, Color c) { Made++; var g = new GameObject("GroundStrike").AddComponent<GroundStrike>(); g.transform.position = p; g._t = warn; g._r = radius; g._h = h; g._by = by; g._c = c; Telegraph.Show(p, Vector3.forward, radius, 360f, warn); }
        void Update() { if ((_t -= Time.deltaTime) > 0f) return; GroundMark.Foe = true; Strike.Ground(transform.position, _r * 0.7f, _c); GroundMark.Foe = false; FlashLight.At(transform.position + Vector3.up, _c, 16f, 7f, 0.25f); Sfx.Play("explode", transform.position, 0.45f, 1.3f); if (_by != null && _by.Alive) foreach (var a in Actor.Query(transform.position, Vector3.forward, _r, 360f, Team.Enemy)) if (a.Team == Team.Player) a.TakeHit(_h, _by, transform.position); Destroy(gameObject); }
    }
}
