using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Short light burst: explosions, spells.</summary>
    public sealed class FlashLight : MonoBehaviour
    {
        Light _l; float _life, _t, _i;
        public static void At(Vector3 pos, Color c, float intensity, float range, float life)
        {
            var l = new GameObject("flash").AddComponent<Light>(); l.transform.position = pos; l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            var f = l.gameObject.AddComponent<FlashLight>(); f._l = l; f._life = life; f._i = intensity;
        }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { Destroy(gameObject); return; } float k = 1f - _t / _life; _l.intensity = _i * k * k; }
    }
}
