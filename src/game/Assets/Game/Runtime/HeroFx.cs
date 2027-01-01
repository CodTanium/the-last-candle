using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// What the hero's movement does to the world: dust, prints and sound from each foot as it lands, a push of dust at a start, a skid at a stop
    /// or sharp turn, water splashes, air lines at full speed, embers when Fury is high; and the lean of the upper body into speed and turns.
    /// </summary>
    public sealed class HeroFx : MonoBehaviour
    {
        PlayerController _pc; FootLock _feet; Vector3 _was, _acc, _dir; bool _still = true; float _speed, _calm, _air, _ember, _roll; static ParticleSystem _prints, _wind, _embers, _bits, _dust;
        public static int Steps, Prints, Pushes, Skids, Splashes, Embers, Lines;   // counters for the tests

        public static HeroFx Add(PlayerController pc)
        {
            var f = pc.gameObject.AddComponent<HeroFx>(); f._pc = pc; f._feet = pc.Visual.GetComponent<FootLock>(); if (f._feet != null) f._feet.Planted += f.Foot; return f;
        }

        static ParticleSystem Sys(ref ParticleSystem ps, string n, float gravity, float life, string mat, ParticleSystemRenderMode mode)
        {
            if (ps != null) return ps; ps = Particles.Make(n, gravity, life, Resources.Load<Material>("Materials/" + mat)); var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return ps;
        }
        static ParticleSystem PrintSys { get { if (_prints != null) return _prints; Sys(ref _prints, "footprints", 0f, 5f, "FxSmoke", ParticleSystemRenderMode.HorizontalBillboard); var s = _prints.sizeOverLifetime; s.enabled = false; return _prints; } }
        static ParticleSystem DustSys { get { if (_dust != null) return _dust; Sys(ref _dust, "step dust", -0.03f, 0.7f, "FxSmoke", ParticleSystemRenderMode.Billboard); var s = _dust.sizeOverLifetime; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1.5f)); return _dust; } }
        static ParticleSystem WindSys { get { if (_wind != null) return _wind; Sys(ref _wind, "air lines", 0f, 0.28f, "FxSpark", ParticleSystemRenderMode.Stretch); var r = _wind.GetComponent<ParticleSystemRenderer>(); r.velocityScale = 0.22f; r.lengthScale = 1f; return _wind; } }
        static ParticleSystem EmberSys { get { if (_embers != null) return _embers; Sys(ref _embers, "fury embers", -0.25f, 0.9f, "FxSpark", ParticleSystemRenderMode.Billboard); return _embers; } }
        static ParticleSystem BitSys => Sys(ref _bits, "ground bits", 1.8f, 0.55f, "FxBlood", ParticleSystemRenderMode.Billboard);

        /// <summary>Colour of what the feet throw up on this ground.</summary>
        static Color Ground => House.Now != null ? new Color(0.5f, 0.42f, 0.33f, 0.3f) : Realm.Now.Key switch { "frost" => new Color(0.85f, 0.93f, 1f, 0.75f), "elder" => new Color(0.45f, 0.5f, 0.3f, 0.55f), "rift" => new Color(0.6f, 0.45f, 0.85f, 0.55f), "brass" => new Color(0.68f, 0.5f, 0.3f, 0.55f), _ => Village.Current != null ? new Color(0.78f, 0.66f, 0.5f, 0.6f) : new Color(0.5f, 0.47f, 0.44f, 0.55f) };

        static void Dust(Vector3 at, Vector3 way, int n, float size, float speed)
        {
            var e = new ParticleSystem.EmitParams(); var c = Ground; for (int i = 0; i < n; i++) { e.position = at + new Vector3(Random.Range(-0.08f, 0.08f), 0.06f, Random.Range(-0.08f, 0.08f)); e.velocity = way * speed * Random.Range(0.4f, 1.1f) + Vector3.up * Random.Range(0.25f, 0.8f) + Random.insideUnitSphere * 0.25f; e.startSize = size * Random.Range(0.7f, 1.3f); e.rotation = Random.Range(0f, 360f); e.startColor = c; DustSys.Emit(e, 1); }
        }
        static void Bits(Vector3 at, Vector3 way, int n)
        {
            var g = Ground; g.a = 0.9f; bool grass = Village.Current != null && House.Now == null; var e = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++) { e.position = at + Vector3.up * 0.05f; e.velocity = way * Random.Range(0.6f, 2f) + Vector3.up * Random.Range(1f, 2.4f) + Random.insideUnitSphere * 0.7f; e.startSize = Random.Range(0.05f, 0.1f); e.startColor = grass && i % 2 == 0 ? new Color(0.28f, 0.5f, 0.12f, 0.95f) : g * 0.7f + new Color(0, 0, 0, 0.3f); BitSys.Emit(e, 1); }
        }

        void Foot(Vector3 at, int side)
        {
            var v = _pc.RealVelocity; float s = v.magnitude; if (s < 0.8f || _pc.Dodging || !_pc.Actor.Alive) return; Steps++; float k = Mathf.InverseLerp(1f, 6f, s); var back = -v / s; at.y = _pc.transform.position.y;
            if (WaterPool.Wading(_pc.transform.position))
            {
                Splashes++; var e = new ParticleSystem.EmitParams { startColor = new Color(0.65f, 0.8f, 0.95f, 0.7f) }; for (int i = 0; i < 5 + (int)(7 * k); i++) { e.position = at + Vector3.up * 0.15f; e.velocity = -back * Random.Range(0f, 1.6f) + Vector3.up * Random.Range(1.2f, 3f) + Random.insideUnitSphere * 1.1f; e.startSize = Random.Range(0.04f, 0.09f); BitSys.Emit(e, 1); }
                Sfx.Play("footstep", at, 0.2f, 1.5f); return;
            }
            Sfx.Play(Realm.Now.Key == "frost" ? "step_snow" : "footstep", at, 0.12f + 0.1f * k, side == 0 ? 0.96f : 1.05f);
            Dust(at, back, 3 + (int)(3 * k), 0.25f + 0.2f * k, 1.4f * k); if (k > 0.6f) Bits(at, back, 4);
            Prints++; var p = new ParticleSystem.EmitParams { position = at + Vector3.up * 0.035f, startSize3D = new Vector3(0.15f, 0.34f, 1f), velocity = Vector3.zero, rotation3D = new Vector3(0f, 0f, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg), startColor = Realm.Now.Key == "frost" ? new Color(0.25f, 0.35f, 0.5f, 0.55f) : new Color(0.05f, 0.04f, 0.03f, House.Now != null ? 0.22f : 0.38f), startLifetime = 5f }; PrintSys.Emit(p, 1);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _pc == null || _pc.Visual == null) return; var v = _pc.RealVelocity; float s = v.magnitude; var a = (v - _was) / dt; _was = v; _acc = Vector3.Lerp(_acc, Vector3.ClampMagnitude(a, 45f), 1f - Mathf.Exp(-14f * dt)); bool ground = _pc.Actor.Alive && !WaterPool.Wading(_pc.transform.position); var here = _pc.transform.position; _calm -= dt; if (s < 0.6f) _still = true;
            // start, stop and turn back
            if (_calm <= 0f && ground && !_pc.Dodging)
            {
                if (_still && s > 2.2f) { _still = false; Pushes++; _calm = 0.35f; Dust(here - v / s * 0.25f, -v / s, 12, 0.75f, 2.6f); Bits(here, -v / s, 8); }
                else if (_speed > 4.2f && (s < 2.4f || Vector3.Dot(v, _dir) < 0f)) { Skids++; _calm = 0.35f; Dust(here + _dir * 0.3f, _dir, 14, 0.8f, 2.8f); Bits(here + _dir * 0.3f, _dir, 9); Sfx.Play(Realm.Now.Key == "frost" ? "step_snow" : "footstep", here, 0.28f, 0.75f); }
            }
            _speed = Mathf.MoveTowards(_speed, s, dt * 26f); if (s > 1f) _dir = Vector3.Slerp(_dir == Vector3.zero ? v / s : _dir, v / s, 1f - Mathf.Exp(-10f * dt)).normalized;
            if (_pc.Dodging && ground && (_roll -= dt) <= 0f) { _roll = 0.05f; Dust(here, -_pc.transform.forward, 4, 0.8f, 1.5f); }
            // air lines at full speed
            if (s > 5f && (_air -= dt) <= 0f) { _air = _pc.Dodging ? 0.012f : 0.07f; Lines++; var d = v / s; var side = Vector3.Cross(Vector3.up, d); var e = new ParticleSystem.EmitParams { position = here + d * Random.Range(-0.2f, 0.7f) + side * (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.3f, 0.65f) + Vector3.up * Random.Range(0.3f, 1.7f), velocity = -d * Random.Range(2f, 3.5f), startSize = 0.018f, startColor = new Color(0.8f, 0.9f, 1f, _pc.Dodging ? 0.5f : 0.22f) }; WindSys.Emit(e, 1); }
            // embers when Fury is high: the more Fury, the more
            float f = _pc.Fury.Value / Mathf.Max(1f, _pc.Fury.Max); if (f > 0.5f && _pc.Actor.Alive && (_ember -= dt) <= 0f) { _ember = Mathf.Lerp(0.12f, 0.018f, (f - 0.5f) * 2f); Embers++; var r = Random.insideUnitCircle * 0.42f; var e = new ParticleSystem.EmitParams { position = here + new Vector3(r.x, Random.Range(0.1f, 1.3f), r.y), velocity = new Vector3(r.x * 0.5f, Random.Range(0.4f, 1.2f), r.y * 0.5f) + v * 0.35f, startSize = Random.Range(0.06f, 0.13f), startColor = Color.Lerp(new Color(1f, 0.25f, 0.05f), new Color(1f, 0.75f, 0.25f), Random.value) }; EmberSys.Emit(e, 1); }
            // lean into speed, starts, stops and turns
            var t = _pc.transform; float fwd = Vector3.Dot(v, t.forward), push = Vector3.Dot(_acc, t.forward), turn = Vector3.Dot(_acc, t.right); bool free = !_pc.Runner.Busy && !_pc.Dodging && _pc.Actor.Alive;
            var want = free ? new Vector2(BodyRules.On ? 0f : Mathf.Clamp(fwd * -0.8f + push * 0.16f, -7f, 7f), Mathf.Clamp(turn * 0.15f, -5f, 5f)) : Vector2.zero; _pc.Visual.Lean = Vector2.Lerp(_pc.Visual.Lean, want, 1f - Mathf.Exp(-12f * dt)); if (_pc.Visual.Lean.sqrMagnitude < 0.01f) _pc.Visual.Lean = Vector2.zero;
        }
    }
}
