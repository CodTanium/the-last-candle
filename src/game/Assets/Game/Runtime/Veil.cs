using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A big building that steps aside: when it stands between the camera and the hero, everything above its foot dissolves in a dotted fade (Carved.shader _Fade), its shadow stays.
    /// The camera of this game always looks north, so without this the hero would vanish behind every tower south of him.
    /// </summary>
    public sealed class Veil : MonoBehaviour
    {
        public Bounds Box; public float Foot = 1.4f; public Renderer[] Parts = new Renderer[0]; public static readonly List<Veil> All = new List<Veil>(); static MaterialPropertyBlock _mpb;
        static readonly int Fade = Shader.PropertyToID("_Fade"), FadeY = Shader.PropertyToID("_FadeY"); float _k; Light[] _lights; bool _lit = true;
        /// <summary>0 = whole, 1 = out of the way.</summary>
        public float Shown => 1f - _k;
        void Awake() { if (Parts.Length == 0) Parts = GetComponentsInChildren<Renderer>(); _lights = GetComponentsInChildren<Light>(); }
        void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        void LateUpdate()
        {
            var pc = PlayerController.Instance; var cam = Camera.main; if (pc == null || cam == null) return; bool aside = !Title.Open && Between(cam.transform.position, pc.transform.position); float to = aside ? 1f : 0f; if (Mathf.Approximately(_k, to)) return;
            _k = Time.timeSinceLevelLoad < 1f ? to : Mathf.MoveTowards(_k, to, Time.unscaledDeltaTime / 0.35f); _mpb ??= new MaterialPropertyBlock(); _mpb.Clear(); if (_k > 0f) { _mpb.SetFloat(Fade, _k); _mpb.SetFloat(FadeY, transform.position.y + Foot); }
            foreach (var r in Parts) if (r != null) r.SetPropertyBlock(_k > 0f ? _mpb : null); bool lit = _k < 0.5f; if (lit != _lit) { _lit = lit; foreach (var l in _lights) if (l != null) l.enabled = lit; }
        }
        bool Between(Vector3 cam, Vector3 hero)
        {
            var side = Vector3.Cross(Vector3.up, (hero - cam).WithY(0)).normalized * 4f; var box = new Bounds(Box.center, Box.size + new Vector3(1.5f, 0f, 1.5f)); if (box.Contains(transform.InverseTransformPoint(hero + Vector3.up * 0.5f))) return true;
            for (int i = -1; i <= 1; i++) { var a = transform.InverseTransformPoint(cam + side * i); var b = transform.InverseTransformPoint(hero + Vector3.up * 0.4f + side * i * 0.5f); if (box.Contains(a)) return true; if (box.IntersectRay(new Ray(a, (b - a).normalized), out float d) && d < (b - a).magnitude - 0.4f) return true; } return false;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => All.Clear();
    }
}
