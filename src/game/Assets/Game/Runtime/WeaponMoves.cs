using System.Collections;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>What makes each weapon class its own: the shape of the heavy hits (chain steps 3 and 5) and the special that comes out of them.</summary>
    public static class WeaponMoves
    {
        public static int Used;
        /// <summary>Changes the numbers of the blow; returns the special to release with it ("" = none).</summary>
        public static string Shape(string cls, int step, AbilityDef a, HeroPower p)
        {
            switch (cls)
            {
                case "dagger": case "claw": a.Windup *= 0.72f; a.Recovery *= 0.72f; a.Damage *= 0.82f; return step == 5 ? "knives" : "";
                case "axe": if (step is 3 or 5) a.Damage *= 1.08f; return step == 3 ? "cleaver" : step == 5 ? "whirl" : "";
                case "club": case "hammer": case "mace": a.Windup *= 1.15f; a.Poise *= 1.35f; return step is 3 or 5 ? "quake" : "";
                case "spear": case "lance": case "polearm": if (step < 5) { p.Cut = Strike.Cut.Thrust; a.ArcDegrees = 48f; a.Range *= 1.22f; } return step is 3 or 5 ? "pierce" : "";
                case "": return "";
                default: return step == 5 ? "wave" : "";
            }
        }

        public static void Release(string kind, AbilityDef a, HeroPower p, Actor by, Vector3 at, Vector3 fwd, float range, Color c)
        {
            Used++; var h = new HitSpec { BaseDamage = a.Damage * 0.45f, Type = DamageType.Physical, Force = 3f, PoiseDamage = a.Poise * 0.5f, Weight = 0.5f }; p.Imbue(ref h, p.Element, 0.6f); var chest = at + Vector3.up * 1.1f;
            switch (kind)
            {
                case "knives": h.BaseDamage *= 0.7f; for (int i = -2; i <= 2; i++) SpellBolt.Fire(chest + fwd * 0.5f, Quaternion.Euler(0, i * 13f, 0) * fwd, 21f, h, by, c, 0f, 0.14f, false); break;
                case "wave": SpellBolt.Fire(chest + fwd * 0.6f, fwd, 15f, h, by, c, 0f, 0.42f, true); Strike.Slash(p.transform, fwd, range + 1.4f, 90f, Strike.Cut.Right, c, 0.8f, 0.45f); break;
                case "cleaver": h.ApplyPoisonDps = 3f; h.BaseDamage *= 0.4f; Hit(h, by, at, fwd, range, 100f); Gore.Scorch(at + fwd * range * 0.7f, 0.7f); break;
                case "whirl": h.ApplyPoisonDps = 3f; p.StartCoroutine(Whirl(h, by, p, range, c)); break;
                case "quake": p.StartCoroutine(Quake(h, by, at, fwd, c)); break;
                case "pierce": p.StartCoroutine(Pierce(h, by, p, fwd, range, c)); break;
            }
        }
        static void Hit(HitSpec h, Actor by, Vector3 at, Vector3 fwd, float r, float arc, float stun = 0f) { foreach (var t in Actor.Query(at, fwd, r, arc, Team.Player)) { t.TakeHit(h, by, at); if (stun > 0f) t.Status.AddStun(stun); } Physical.Push(at, fwd, r, arc, h.Force); }
        /// <summary>Axe: two more turns after the spin.</summary>
        static IEnumerator Whirl(HitSpec h, Actor by, HeroPower p, float r, Color c)
        {
            for (int i = 0; i < 2; i++) { yield return new WaitForSeconds(0.16f); if (!by.Alive) yield break; Strike.Slash(p.transform, p.transform.forward, r + 0.3f + i * 0.3f, 360f, Strike.Cut.Spin, c, 0.7f, 0.3f); Sfx.Play("swing", p.transform.position, 0.6f, 0.8f + i * 0.2f); Hit(h, by, p.transform.position, p.transform.forward, r + i * 0.3f, 360f); }
        }
        /// <summary>Hammer: the ground breaks in a line and stuns.</summary>
        static IEnumerator Quake(HitSpec h, Actor by, Vector3 at, Vector3 fwd, Color c)
        {
            h.BaseDamage *= 0.8f; for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.09f); var q = at + fwd * (2.2f + i * 1.5f); Strike.Ground(q, 0.9f + i * 0.25f, c); Hit(h, by, q, fwd, 1.3f + i * 0.2f, 360f, 0.7f); CameraRig.Shake(0.15f); }
        }
        /// <summary>Spear: three quick thrusts through everybody in the line.</summary>
        static IEnumerator Pierce(HitSpec h, Actor by, HeroPower p, Vector3 fwd, float r, Color c)
        {
            h.BaseDamage *= 0.75f; for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.08f); if (!by.Alive) yield break; var d = Quaternion.Euler(0, (i - 1) * 9f, 0) * fwd; Strike.Slash(p.transform, d, r + 1f, 30f, Strike.Cut.Thrust, c, 0.5f, 0.25f); Sfx.Play("swing", p.transform.position, 0.45f, 1.5f + i * 0.15f); Hit(h, by, p.transform.position, d, r + 0.9f, 34f); }
        }
    }
}
