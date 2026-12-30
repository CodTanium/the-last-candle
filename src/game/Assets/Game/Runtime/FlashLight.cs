using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Short light burst: explosions, spells. Never more than six at once: a new one takes the place of the weakest, or is left out if it is weaker itself.</summary>
    public sealed class FlashLight : MonoBehaviour
    {
        const int Max = 6; static readonly List<FlashLight> _all = new List<FlashLight>();
        Light _l; float _life, _t, _i;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() => _all.Clear();
        public static void At(Vector3 pos, Color c, float intensity, float range, float life)
        {
            _all.RemoveAll(x => x == null); FlashLight f = null; foreach (var x in _all) if (!x.gameObject.activeSelf) { f = x; break; }
            if (f == null && _all.Count < Max) { var l = new GameObject("flash light").AddComponent<Light>(); DontDestroyOnLoad(l.gameObject); l.type = LightType.Point; l.shadows = LightShadows.None; f = l.gameObject.AddComponent<FlashLight>(); f._l = l; _all.Add(f); }
            if (f == null) { foreach (var x in _all) if (f == null || x._l.intensity < f._l.intensity) f = x; if (f._l.intensity > intensity) return; }
            f.gameObject.SetActive(true); f.transform.position = pos; f._l.color = c; f._l.intensity = intensity; f._l.range = range; f._life = life; f._i = intensity; f._t = 0f;
        }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { gameObject.SetActive(false); return; } float k = 1f - _t / _life; _l.intensity = _i * k * k; }
    }
}
