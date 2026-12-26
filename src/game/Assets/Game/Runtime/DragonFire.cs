using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The answer of the great dragon to a blow: it opens its mouth, draws in air (the throat glows), then breathes one burst of fire that
    /// grows wider and longer until it fills the hall. Whoever the fire reaches burns to death, also behind a shield or in a dodge.
    /// </summary>
    public sealed class DragonFire : MonoBehaviour
    {
        public const float Inhale = 1.15f, Burst = 2.6f, Speed = 17f, Reach = 30f; public float Age { get; private set; } = -1f; public bool On => Age >= 0f; public int Burned { get; private set; }
        /// <summary>How big the fire is now, 0 to 1.</summary>
        public float Size => Age < Inhale ? 0f : Mathf.Clamp01((Age - Inhale) / (Burst * 0.7f));
        /// <summary>How far the jaw is open, in degrees.</summary>
        public float Open => !On ? 0f : Age < Inhale ? 25f * Mathf.SmoothStep(0f, 1f, Age / (Inhale * 0.8f)) : Age < Inhale + Burst ? 26f + 1.5f * Mathf.Sin(Age * 31f) : 26f * Mathf.Clamp01(1f - (Age - Inhale - Burst) / 0.7f);
        ParticleSystem _core, _body, _smoke, _spark; Light[] _glow; Vector3 _dir; float _owed; bool _loud; Transform _floor; int _boom;

        public void Light() { if (On) return; Age = 0f; _loud = false; _boom = 0; _dir = transform.forward; Sfx.Play("boss_phase", transform.position, 1f, 0.36f); Hud.Banner("You should not have done that"); }

        void Start()
        {
            _core = Make("Fire core", Glow(new Color(2f, 1f, 0.3f, 1f)), new Color(1f, 0.93f, 0.72f), new Color(1f, 0.42f, 0.08f), new Color(0.75f, 0.06f, 0.01f), 900, 4.5f); _body = Make("Fire body", Glow(new Color(1.25f, 0.38f, 0.085f, 1f)), new Color(1f, 0.6f, 0.25f), new Color(1f, 0.25f, 0.04f), new Color(0.35f, 0.02f, 0f), 900, 6f);
            _smoke = Make("Fire smoke", Resources.Load<Material>("Materials/FxPuff"), new Color(0.5f, 0.2f, 0.08f), new Color(0.16f, 0.1f, 0.08f), new Color(0.05f, 0.045f, 0.045f), 260, 5f); _spark = Make("Fire sparks", Glow(new Color(4f, 2f, 0.7f, 1f)), Color.white, new Color(1f, 0.6f, 0.2f), new Color(1f, 0.2f, 0.05f), 500, 0.6f);
            _glow = new Light[3]; for (int i = 0; i < 3; i++) { var l = new GameObject("Fire light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.color = new Color(1f, 0.45f, 0.13f); l.range = 16f; l.shadows = LightShadows.None; l.enabled = false; _glow[i] = l; }
        }
        static Material Glow(Color c) => Weather.SoftMaterial(c);
        ParticleSystem Make(string name, Material mat, Color a, Color b, Color c, int max, float grow)
        {
            var g = new GameObject(name); g.transform.SetParent(null); g.transform.position = transform.position; var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.startSpeed = 0f; m.gravityModifier = -0.06f; var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false;
            var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, grow)); var o = p.colorOverLifetime; o.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.4f), new GradientColorKey(c, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.06f), new GradientAlphaKey(0.6f, 0.55f), new GradientAlphaKey(0f, 1f) }); o.color = gr;
            var n = p.noise; n.enabled = true; n.strength = 1.1f; n.frequency = 0.35f; n.scrollSpeed = 1.4f; if (_floor == null) { _floor = new GameObject("Fire floor").transform; _floor.SetParent(transform, false); _floor.position = transform.position + Vector3.up * 0.25f; _floor.rotation = Quaternion.identity; } var col = p.collision; col.enabled = true; col.type = ParticleSystemCollisionType.Planes; col.AddPlane(_floor); col.bounce = 0.12f; col.dampen = 0f; col.radiusScale = 0.02f;   // it rolls on over the floor
            var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f); var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 3f; p.Play(); return p;
        }
        void OnDestroy() { foreach (var p in new[] { _core, _body, _smoke, _spark }) if (p != null) Destroy(p.gameObject); }

        /// <summary>One step. The mouth is given by the dragon, because it moves with the head.</summary>
        public void Step(Vector3 mouth, float dt)
        {
            if (!On || _core == null) return; Age += dt; var pc = PlayerController.Instance; var goal = pc != null ? pc.transform.position + Vector3.up * 1f - mouth : transform.forward;
            if (Vector3.Dot(goal.WithY(0).normalized, transform.forward) < 0.35f) goal = transform.forward * 8f + Vector3.down * 1.5f; { var flat = goal.WithY(0f); float far = Mathf.Max(9f, flat.magnitude); goal = flat.normalized * far + Vector3.up * (transform.position.y + 0.6f - mouth.y); }   // out over the floor, not straight down
             _dir = Vector3.Slerp(_dir, goal.normalized, dt * (Age < Inhale ? 6f : 1.6f)).normalized;
            if (Age < Inhale)
            {   // air and sparks are drawn into the mouth
                CameraRig.Shake(0.05f); for (int i = 0; i < 3; i++) { var at = mouth + _dir * Random.Range(3f, 8f) + Random.insideUnitSphere * 3f; float life = Random.Range(0.3f, 0.5f); _spark.Emit(new ParticleSystem.EmitParams { position = at, velocity = (mouth - at) / life, startLifetime = life, startSize = Random.Range(0.07f, 0.16f) }, 1); }
                Shine(mouth, 0f, 10f + 60f * Age / Inhale); return;
            }
            float t = Age - Inhale; if (!_loud) { _loud = true; Sfx.Play("explode", transform.position, 1f, 0.45f); Sfx.Play("boss_phase", transform.position, 1f, 0.6f); CameraRig.Shake(1f); Strike.Shock(mouth, 6f, new Color(1f, 0.5f, 0.15f, 0.9f), 0.06f, 0.5f, true); } if (t > (_boom + 1) * 0.45f && t < Burst) { _boom++; Sfx.Play("explode", transform.position, 0.8f, 0.4f + 0.05f * _boom); }
            if (t < Burst)
            {
                CameraRig.Shake(0.16f); float k = Mathf.Lerp(0.4f, 2.4f, Size), wide = Mathf.Lerp(0.07f, 0.5f, Size), sp = Speed * Mathf.Lerp(0.85f, 1.35f, Size); _owed += dt * Mathf.Lerp(130f, 260f, Size); var side = Vector3.Cross(Vector3.up, _dir).normalized; var up = Vector3.Cross(_dir, side);
                for (; _owed >= 1f; _owed -= 1f)
                {
                    var q = Random.insideUnitCircle; var v = (_dir + side * q.x * wide + up * q.y * wide * 0.6f).normalized * sp * Random.Range(0.8f, 1.1f); var from = mouth + (side * q.x + up * q.y * 0.5f) * 0.7f + v * Random.value * dt; float life = Mathf.Lerp(0.6f, 1.5f, Size) * Random.Range(0.75f, 1.1f);
                    _body.Emit(new ParticleSystem.EmitParams { position = from, velocity = v, startLifetime = life, startSize = k * Random.Range(0.55f, 0.95f), rotation = Random.value * 360f }, 1); if (Random.value < 0.6f) _core.Emit(new ParticleSystem.EmitParams { position = from, velocity = v * 1.05f, startLifetime = life * 0.7f, startSize = k * Random.Range(0.3f, 0.6f), rotation = Random.value * 360f }, 1);
                    if (Random.value < 0.14f) _smoke.Emit(new ParticleSystem.EmitParams { position = from + v * 0.3f, velocity = v * 0.75f + Vector3.up * 1.5f, startLifetime = life * 1.7f, startSize = k * 0.8f, rotation = Random.value * 360f }, 1); if (Random.value < 0.3f) _spark.Emit(new ParticleSystem.EmitParams { position = from, velocity = v * Random.Range(0.8f, 1.3f) + Random.insideUnitSphere * 4f, startLifetime = life * 1.3f, startSize = Random.Range(0.08f, 0.2f) }, 1);
                }
                Burn(mouth, Mathf.Min(Reach, t * sp), 1.4f, wide * 1.1f);
            }
            Shine(mouth, Mathf.Min(Reach * 0.6f, t * Speed), t < Burst ? Mathf.Lerp(40f, 110f, Size) * Random.Range(0.85f, 1.1f)   : 110f * Mathf.Clamp01(1f - (t - Burst) / 0.7f)); if (t > Burst + 0.8f) { Age = -1f; foreach (var l in _glow) l.enabled = false; }
        }
        void Shine(Vector3 mouth, float far, float power) { for (int i = 0; i < 3; i++) { var l = _glow[i]; l.enabled = true; l.transform.position = mouth + _dir * (0.8f + far * i / 2f) + Vector3.up * 0.8f; l.intensity = i > 0 && far <= 0f ? 0f : power; } }

        /// <summary>Everyone inside the cone of fire, up to its front.</summary>
        void Burn(Vector3 mouth, float front, float start, float wide)
        {
            foreach (var a in Actor.All.ToArray())
            {
                if (a == null || !a.Alive) continue; var d = (a.transform.position - mouth).WithY(0f); var flat = _dir.WithY(0f).normalized; float along = Vector3.Dot(d, flat); if (along < -3.5f || along > front || (d - flat * along).magnitude > start + 1.6f + Mathf.Max(0f, along) * wide + a.Radius) continue; var pc = PlayerController.Instance; bool hero = pc != null && a == pc.Actor; if (hero && Age < Inhale + 1.15f) continue;   // first you see it grow
                if (hero) { a.Health.InvulnerableTime = 0f; Burned++; Strike.Ghost(pc.Visual != null ? pc.Visual.gameObject : a.gameObject, new Color(1f, 0.4f, 0.08f), 1.1f); }
                a.TakeHit(new HitSpec { BaseDamage = 9999f, Type = DamageType.Fire, Force = 9f, Weight = 1f }, null, a.transform.position - _dir); if (a.Alive) a.Health.Apply(new DamageResult { Amount = a.Health.Health + 1f }); Strike.Ground(a.transform.position, 1.6f, new Color(1f, 0.4f, 0.1f));
            }
        }
    }
}
