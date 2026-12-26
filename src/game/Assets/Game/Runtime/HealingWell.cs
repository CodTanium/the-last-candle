using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Glowing well: heals and refills potions once.</summary>
    public sealed class HealingWell : MonoBehaviour
    {
        public Light Glow; public static int Used; bool _used;
        void Update()
        {
            var pc = PlayerController.Instance; if (_used || pc == null || !pc.Actor.Alive) return; if (Glow != null) Glow.intensity = 9f + 2f * Mathf.Sin(Time.time * 1.7f);
            if ((pc.transform.position - transform.position).WithY(0f).magnitude > 2.6f || pc.Actor.Health.Fraction > 0.8f) return;
            _used = true; Used++; pc.Actor.Health.Revive(1f); pc.Potions.Refill(3); Hud.Toast("The old waters heal you"); Sfx.Play("potion", transform.position, 1f, 0.7f); Fx.Ring(transform.position, 4f, new Color(0.2f, 0.9f, 1f, 0.7f)); FlashLight.At(transform.position + Vector3.up * 2f, new Color(0.3f, 0.9f, 1f), 40f, 12f, 0.8f); if (Glow != null) Glow.intensity = 1f;
        }
    }
}
