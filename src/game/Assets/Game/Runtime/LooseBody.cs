using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Loose object the hero can shove: heavy ones hurt what they fall on (bookshelves, statues).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LooseBody : MonoBehaviour
    {
        public float HurtSpeed = 2.2f, Damage = 45f; public bool Topples; public string Sound = "break_wood";
        public static int Crushed; public static int Toppled;
        Rigidbody _rb; float _cd; bool _fell; Vector3 _up;
        void Awake() { _rb = GetComponent<Rigidbody>(); _up = transform.up; }

        void Update()
        {
            _cd -= Time.deltaTime;
            if (!Topples || _fell || Vector3.Angle(transform.up, _up) < 35f) return;
            _fell = true; Toppled++;
        }

        void FixedUpdate()
        {
            // a falling shelf sweeps an area: hit whatever is under its upper half (enemies have no rigidbody of their own)
            if (!Topples || _cd > 0f || _rb.angularVelocity.magnitude < 0.8f || Vector3.Angle(transform.up, _up) < 25f) return;
            foreach (var a in new List<Actor>(Actor.All))
            {
                if (a == null || !a.Alive || a.Team == Team.Neutral) continue;
                var p = transform.InverseTransformPoint(a.transform.position + Vector3.up * 0.9f);
                if (Mathf.Abs(p.x) > 1.3f || p.y < 0.2f || p.y > 2.8f || Mathf.Abs(p.z) > 0.9f) continue;
                a.TakeHit(new HitSpec { BaseDamage = Damage * (a.Team == Team.Player ? 0.4f : 1f), Force = 4f, PoiseDamage = 200f, Weight = 1f }, null, transform.position); Crushed++; _cd = 0.5f;
            }
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude; if (v < HurtSpeed || _cd > 0f) return; _cd = 0.25f;
            Sfx.Play(Sound, transform.position, Mathf.Clamp01(v / 9f) * 0.7f, Mathf.Clamp(1.3f - _rb.mass / 150f, 0.5f, 1.2f)); if (v > 3f) Particles.Puff(c.GetContact(0).point, Mathf.Min(2.5f, _rb.mass / 30f));
            var a = c.collider.GetComponentInParent<Actor>();
            if (a != null && a.Alive && a.Team == Team.Enemy && v > 4f) { a.TakeHit(new HitSpec { BaseDamage = Mathf.Min(Damage, v * Mathf.Sqrt(_rb.mass) * 0.7f), Force = 3f, PoiseDamage = 40f, Weight = 0.6f }, null, transform.position); Crushed++; }
        }
    }
}
