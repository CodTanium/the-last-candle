using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    static class TrapHit
    {
        /// <summary>Traps hurt everyone: luring monsters into them is part of the game.</summary>
        public static void Box(Transform t, Vector3 half, float damage, float force, DamageType type, float burn, Dictionary<Actor, float> cd, Vector3 from)
        {
            foreach (var a in new List<Actor>(Actor.All))
            {
                if (a == null || !a.Alive) continue; if (cd.TryGetValue(a, out var until) && Time.time < until) continue;
                var p = t.InverseTransformPoint(a.transform.position + Vector3.up * 0.8f); if (Mathf.Abs(p.x) > half.x + a.Radius || Mathf.Abs(p.y) > half.y + 0.8f || Mathf.Abs(p.z) > half.z + a.Radius) continue;
                cd[a] = Time.time + 0.8f; a.TakeHit(new HitSpec { BaseDamage = damage * (a.Team == Team.Player ? 1f : 1.6f), Type = type, Force = force, PoiseDamage = damage * 2f, Weight = 0.8f, ApplyBurnDps = burn }, null, from);
            }
        }
    }
}
