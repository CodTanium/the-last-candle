using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The hero's flying spells: hot core, tail of embers, light, and a blast (or it cuts straight through).</summary>
    public sealed class SpellBolt : MonoBehaviour
    {
        HitSpec _h; Actor _by; Vector3 _d; float _v, _blast, _size, _life = 1.6f, _emit; bool _pierce; Color _c; readonly HashSet<Actor> _hit = new HashSet<Actor>(); Transform _core;
        public static void Fire(Vector3 at, Vector3 dir, float speed, HitSpec h, Actor by, Color c, float blast, float size, bool pierce, float life = 0f)
        {
            var go = new GameObject("bolt"); go.transform.position = at; var b = go.AddComponent<SpellBolt>(); b._h = h; b._by = by; b._d = dir; b._v = speed; b._blast = blast; b._pierce = pierce; b._c = c; b._size = size; if (life > 0f) b._life = life;
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(s.GetComponent<Collider>()); s.transform.SetParent(go.transform, false); s.transform.localScale = Vector3.one * size; var r = s.GetComponent<Renderer>(); r.sharedMaterial = Fx.AddMat; var m = new MaterialPropertyBlock(); m.SetColor("_BaseColor", c * 3f); r.SetPropertyBlock(m); b._core = s.transform; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 2; i++) { var t = new GameObject("tail").AddComponent<TrailRenderer>(); t.transform.SetParent(go.transform, false); t.sharedMaterial = Fx.AddMat; t.time = 0.16f + i * 0.16f; t.startWidth = size * (i == 0 ? 1.5f : 0.7f); t.endWidth = 0f; t.startColor = i == 0 ? c : Color.white; t.endColor = new Color(c.r, c.g, c.b, 0f); }
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = 12f; l.range = 7f;
        }
        void Update()
        {
            float dt = Time.deltaTime, step = _v * dt; _core.localScale = Vector3.one * _size * (1f + 0.25f * Mathf.Sin(Time.time * 40f)); if ((_emit -= dt) <= 0f) { _emit = 0.03f; Strike.Impact(transform.position, -_d, _c, 0f, false); }
            foreach (var a in Actor.Query(transform.position.WithY(transform.position.y - 1.2f), _d, _size + 0.35f, 360f, Team.Player)) if (_hit.Add(a)) { if (!_pierce) { Burst(); return; } a.TakeHit(_h, _by, transform.position - _d); Strike.Impact(transform.position, _d, _c, 0.7f, false); }
            if ((_life -= dt) <= 0f || Physics.Raycast(transform.position, _d, step + 0.1f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore)) { Burst(); return; } transform.position += _d * step;
        }
        void Burst()
        {
            var p = transform.position.WithY(transform.position.y - 1.1f); Strike.Impact(transform.position, -_d, _c, 1f, true);
            if (_blast > 0f) { foreach (var a in Actor.Query(p, _d, _blast, 360f, Team.Player)) a.TakeHit(_h, _by, p); Physical.Push(p, _d, _blast, 360f, 7f, 0.6f); Strike.Ground(p, _blast * 0.6f, _c); FlashLight.At(transform.position, _c, 40f, 10f, 0.35f); CameraRig.Shake(0.3f); Sfx.Play("explode", p, 0.6f, 1.3f); }
            Destroy(gameObject);
        }
    }
}
