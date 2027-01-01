using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>The eight newer spells, and the pieces that the powers and the combos build with (light from above, leaping lightning, a pull). Every one uses the reused effects of FxPool, so a full screen stays smooth.</summary>
    public static class Spells
    {
        static Actor By => PlayerController.Instance.Actor;
        static Vector3 Floor(Vector3 p) => NavMesh.SamplePosition(p, out var n, 2.5f, NavMesh.AllAreas) ? n.position : p;
        static void Area(HitSpec h, Vector3 at, float r, float stun = 0f) { foreach (var t in Actor.Query(at, Vector3.forward, r, 360f, Team.Player)) { t.TakeHit(h, By, at); if (stun > 0f) t.Status.AddStun(stun); } }

        /// <summary>False = this kind is not known.</summary>
        public static bool Release(string kind, HeroPower p, Actor a, Vector3 dir, float dist, HitSpec h, Color c)
        {
            var me = p.transform.position; var aim = Floor(me + dir * Mathf.Clamp(dist, 1.5f, 11f)); var v = PlayerController.Instance.Visual;
            switch (kind)
            {
                case "meteor": v?.Act(CharacterVisual.Move.Cast, 0.2f); p.StartCoroutine(Meteor(aim, h, 3.2f, c)); return true;
                case "chain": v?.Act(CharacterVisual.Move.Throw, 0.1f); { Actor first = null; float best = 1e9f; foreach (var t in Actor.Query(me, dir, 11f, 100f, Team.Player)) { float d = (t.transform.position - aim).sqrMagnitude; if (d < best) { best = d; first = t; } } if (first == null) { Bolt(me + Vector3.up * 1.3f, aim + Vector3.up * 0.4f, c); return true; } Bolt(me + Vector3.up * 1.3f, first.transform.position + Vector3.up * 1.1f, c); GroundMark.At(first.transform.position, 1.7f, c, GroundMark.Level(1.7f)); first.TakeHit(h, a, me); Leap(first, h.BaseDamage * 0.8f, 5, c, p); } return true;
                case "blizzard": v?.Act(CharacterVisual.Move.Cast, 0.2f); p.StartCoroutine(Rain(aim, h, c)); return true;
                case "judgement": v?.Act(CharacterVisual.Move.Cast, 0.2f); p.StartCoroutine(Judgement(p, aim, h)); return true;
                case "vortex": v?.Act(CharacterVisual.Move.Cast, 0.2f); p.StartCoroutine(Vortex(aim, h, c, 2.4f)); return true;
                case "ward": v?.Act(CharacterVisual.Move.Block, 0.1f); p.Boost("def", 30f + h.BaseDamage * 0.6f, 8f, "Stone ward", "sp_runes-royal-1"); a.Health.Heal(a.Health.Max * 0.1f); Strike.Shock(me, 4f, new Color(c.r, c.g, c.b, 0.8f)); Strike.Ground(me, 2f, c); Physical.Push(me, dir, 4f, 360f, 9f); foreach (var t in Actor.Query(me, dir, 4f, 360f, Team.Player)) t.TakeHit(h, a, me); return true;
                case "blades": v?.Act(CharacterVisual.Move.Throw, 0.1f); for (int i = 0; i < 8; i++) SpellBolt.Fire(me + Vector3.up * 1.1f, Quaternion.Euler(0, i * 45f, 0) * dir, 15f, h, a, c, 0f, 0.2f, true, 0.55f); Sfx.Play("swing", me, 0.9f, 1.3f); return true;
                case "vines": v?.Act(CharacterVisual.Move.Chop, 0.15f); p.StartCoroutine(Vines(aim, h, c)); return true;
            }
            return false;
        }

        /// <summary>A stone of fire from the sky.</summary>
        public static IEnumerator Meteor(Vector3 at, HitSpec h, float r, Color c)
        {
            Fx.Shape(at + Vector3.up * 0.05f, Vector3.forward, r, 360f, Fx.AddMat, new Color(c.r, c.g, c.b, 0.25f), 0.55f); var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(g.GetComponent<Collider>()); g.name = "meteor"; g.transform.localScale = Vector3.one * 0.9f; var q = g.GetComponent<Renderer>(); q.sharedMaterial = Fx.AddMat; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c * 3f); q.SetPropertyBlock(b);
            var from = at + new Vector3(-4f, 13f, 3f); for (float t = 0f; t < 0.5f; t += Time.deltaTime) { g.transform.position = Vector3.Lerp(from, at, t * t * 4f); Strike.Trail(g.transform.position, (from - at).normalized, c); yield return null; } Object.Destroy(g);
            Strike.Ground(at, r * 0.65f, c); Strike.Shock(at + Vector3.up * 0.2f, r * 1.3f, new Color(c.r, c.g, c.b, 0.9f)); FlashLight.At(at + Vector3.up * 1.5f, c, 40f, 12f, 0.45f); Particles.Puff(at, 3f); Gore.Scorch(at, r * 0.7f); CameraRig.Shake(0.5f); Sfx.Play("explode", at, 0.9f, 0.8f); Physical.Push(at, Vector3.forward, r, 360f, 8f); Area(h, at, r);
        }
        /// <summary>A pillar of light that strikes the ground.</summary>
        public static void Light(Vector3 at, float damage, float r)
        {
            var c = HeroPower.Glow("holy"); Juice.Pillar(at, c, r * 0.6f, 9f, 0.7f); GroundMark.At(at, r * 1.15f, c, GroundMark.Level(r)); Strike.Shock(at + Vector3.up * 0.1f, r * 1.2f, new Color(c.r, c.g, c.b, 0.8f)); FlashLight.At(at + Vector3.up * 1.5f, c, 24f, 8f, 0.35f); Sfx.Play("key", at, 0.5f, 0.8f); Area(new HitSpec { BaseDamage = damage, Type = DamageType.Holy, PoiseDamage = 25f, Weight = 0.5f, Force = 3f }, at, r);
        }
        static IEnumerator Judgement(HeroPower p, Vector3 at, HitSpec h) { var near = Actor.Query(at, Vector3.forward, 5f, 360f, Team.Player); for (int i = 0; i < 5; i++) { var q = i < near.Count && near[i] != null ? near[i].transform.position : Floor(at + Quaternion.Euler(0, i * 72f, 0) * Vector3.forward * 2f); Light(q, h.BaseDamage, 1.7f); yield return new WaitForSeconds(0.13f); } }
        static IEnumerator Rain(Vector3 at, HitSpec h, Color c)
        {
            h.BaseDamage *= 0.28f; h.Weight = 0.2f; h.Force = 0.5f; h.PoiseDamage = 6f; Fx.Shape(at + Vector3.up * 0.05f, Vector3.forward, 3.8f, 360f, Fx.AddMat, new Color(c.r, c.g, c.b, 0.12f), 2.8f); GroundMark.At(at, 4f, c, GroundMark.Level(4f, 1));
            for (int i = 0; i < 9; i++) { for (int k = 0; k < 2; k++) { var d = Random.insideUnitCircle * 3.3f; var q = at + new Vector3(d.x, 0f, d.y); Strike.Star4(q + Vector3.up * 0.4f, 1.1f, c); Strike.Trail(q + Vector3.up * 3f, Vector3.down * 3f, c); } if (i % 3 == 0) { Strike.Shock(at + Vector3.up * 0.1f, 4f, new Color(c.r, c.g, c.b, 0.35f)); Sfx.Play("stone", at, 0.35f, 1.8f); } Area(h, at, 3.8f); yield return new WaitForSeconds(0.3f); }
        }
        /// <summary>Drags everybody (no boss) to one point, then bursts.</summary>
        public static IEnumerator Vortex(Vector3 at, HitSpec h, Color c, float time)
        {
            var tick = h; tick.BaseDamage *= 0.15f; tick.Weight = 0.15f; tick.Force = 0f; tick.PoiseDamage = 5f; GroundMark.At(at, 3.4f, c, GroundMark.Level(3f, 1)); float next = 0f; for (float t = 0f; t < time; t += Time.deltaTime)
            {
                if (t >= next) { next = t + 0.4f; Strike.Shock(at + Vector3.up * 0.4f, 5f - t, new Color(c.r, c.g, c.b, 0.55f)); Area(tick, at, 2.6f); }
                foreach (var a in Actor.Query(at, Vector3.forward, 6f, 360f, Team.Player)) { if (a.Health.Max > 3000f) continue; var d = (at - a.transform.position).WithY(0); if (d.magnitude > 0.8f) a.Knockback = Vector3.ClampMagnitude(d * 2.4f, 7f); } yield return null;
            }
            Strike.Ground(at, 2f, c); FlashLight.At(at + Vector3.up, c, 26f, 9f, 0.35f); Sfx.Play("explode", at, 0.7f, 0.7f); CameraRig.Shake(0.35f); Area(h, at, 3f);
        }
        static IEnumerator Vines(Vector3 at, HitSpec h, Color c)
        {
            h.BaseDamage *= 0.4f; h.ApplyPoisonDps = Mathf.Max(h.ApplyPoisonDps, h.BaseDamage * 0.3f); h.Force = 0f; GroundMark.At(at, 3.6f, c, GroundMark.Level(3f)); for (int i = 0; i < 3; i++) { for (int k = 0; k < 6; k++) StoneThorns.Line(Floor(at + Quaternion.Euler(0, k * 60f + i * 25f, 0) * Vector3.forward * (0.8f + i * 1.1f)), Vector3.forward, 1, default, By, c); Area(h, at, 1.5f + i, 1.3f); Sfx.Play("stone", at, 0.6f, 1.2f + i * 0.2f); yield return new WaitForSeconds(0.2f); }
        }

        // ---- lightning
        /// <summary>From one enemy to the next, each a little weaker.</summary>
        public static void Leap(Actor from, float damage, int jumps, Color c, HeroPower p) { if (p != null) p.StartCoroutine(Go(from, damage, jumps, c)); }
        static IEnumerator Go(Actor from, float damage, int jumps, Color c)
        {
            var seen = new HashSet<Actor> { from }; var at = from.transform.position; for (int i = 0; i < jumps; i++)
            {
                Actor to = null; float best = 1e9f; foreach (var t in Actor.Query(at, Vector3.forward, 6f, 360f, Team.Player)) { float d = (t.transform.position - at).sqrMagnitude; if (d < best && !seen.Contains(t)) { best = d; to = t; } } if (to == null) yield break;
                seen.Add(to); Bolt(at + Vector3.up * 1.1f, to.transform.position + Vector3.up * 1.1f, c); at = to.transform.position; to.TakeHit(new HitSpec { BaseDamage = damage, Type = DamageType.Lightning, PoiseDamage = 18f, Weight = 0.35f, Force = 1f }, By, at + Vector3.up); damage *= 0.85f; yield return new WaitForSeconds(0.07f);
            }
        }
        static readonly List<LineRenderer> _bolts = new List<LineRenderer>();
        /// <summary>A crooked line of light that is gone in a moment (12 lines, used again and again).</summary>
        public static void Bolt(Vector3 a, Vector3 b, Color c)
        {
            _bolts.RemoveAll(x => x == null); var l = _bolts.Find(x => !x.enabled); if (l == null) { if (_bolts.Count >= 12) l = _bolts[0]; else { l = new GameObject("lightning").AddComponent<LineRenderer>(); l.sharedMaterial = Fx.AddMat; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.gameObject.AddComponent<BoltFade>(); _bolts.Add(l); } }
            int n = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude * 1.6f), 3, 14); l.positionCount = n + 1; for (int i = 0; i <= n; i++) l.SetPosition(i, Vector3.Lerp(a, b, i / (float)n) + (i == 0 || i == n ? Vector3.zero : Random.insideUnitSphere * 0.32f)); l.startColor = l.endColor = c; l.GetComponent<BoltFade>().Begin(); FlashLight.At(b, c, 14f, 6f, 0.15f); Sfx.Play("parry", b, 0.25f, 2f);
        }
    }
}
