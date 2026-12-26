using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// Breakable prop (guide 4.4): has health, breaks into physics debris, optional explosion (barrels).
    /// Debris uses real Rigidbody physics and cleans itself up.
    /// </summary>
    [RequireComponent(typeof(Actor))]
    public sealed class Breakable : MonoBehaviour
    {
        public float Health = 15f; public bool Explodes; public float ExplodeRadius = 3.5f, ExplodeDamage = 30f;
        public Color DebrisColor = new Color(0.45f, 0.3f, 0.18f);
        public static int Broken;

        Rigidbody _rb; float _hitCd;
        void Update()
        {
            // loose crates and barrels: the blow becomes a push of the real body
            _hitCd -= Time.deltaTime; var a = _actor; if (_rb == null || a == null || a.Knockback.sqrMagnitude < 0.05f) return;
            _rb.AddForceAtPosition((a.Knockback * 0.8f + Vector3.up * a.Knockback.magnitude * 0.25f) * _rb.mass, _rb.worldCenterOfMass + Vector3.up * 0.2f, ForceMode.Impulse); a.Knockback = Vector3.zero;
        }
        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude; if (_actor == null || !_actor.Alive || v < 3.5f || _hitCd > 0f || Time.timeSinceLevelLoad < 2f) return; _hitCd = 0.15f;
            var hit = c.collider.GetComponentInParent<Actor>(); if (hit != null && hit.Team == Team.Enemy) hit.TakeHit(new HitSpec { BaseDamage = v * 2.5f, Force = 3f, PoiseDamage = 30f, Weight = 0.5f }, null, transform.position);
            _actor.TakeHit(new HitSpec { BaseDamage = (v - 2.5f) * 4f, Weight = 0.2f }, null, transform.position);
        }
        Actor _actor;

        void Start()
        {
            var a = _actor = GetComponent<Actor>(); _rb = GetComponent<Rigidbody>();
            a.Team = Team.Neutral; a.Radius = 0.5f; a.DisplayName = name;
            a.Init(new Stats().Set(StatId.MaxHealth, Health).Set(StatId.Mass, 3f));
            a.OnDeath += _ => Break();
        }

        void Break()
        {
            Broken++;
            var pos = transform.position;
            Sfx.Play(Explodes ? "explode" : "break_wood", pos, Explodes ? 1f : 0.8f, Explodes ? 0.7f : 1f);
            var look = GetComponentInChildren<Renderer>(); var size = look != null ? look.bounds.size : Vector3.one; if (_rb != null) _rb.detectCollisions = false;
            if (!Rubble.Throw(pos, size, look != null ? look.sharedMaterial : null, Explodes ? 40 : 28, Explodes ? 8f : 4.2f)) for (int i = 0; i < 10; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                d.transform.position = pos + Vector3.up * size.y * 0.5f + Random.insideUnitSphere * 0.3f;
                d.transform.localScale = Vector3.Scale(size, new Vector3(Random.Range(0.08f, 0.2f), Random.Range(0.2f, 0.45f), Random.Range(0.04f, 0.1f)));
                d.transform.rotation = Random.rotation;
                var mr = d.GetComponent<MeshRenderer>(); if (look != null) mr.sharedMaterial = look.sharedMaterial;
                var rb = d.AddComponent<Rigidbody>(); rb.mass = 0.3f;
                rb.AddExplosionForce(Explodes ? 9f : 4f, pos, 3f, 0.6f, ForceMode.Impulse);
                d.layer = Physical.DebrisLayer;
                Object.Destroy(d, 5f + 3f * Random.value);
            }
            if (Explodes)
            {
                Physical.Explode(pos, ExplodeRadius, ExplodeDamage);
            }
            Destroy(gameObject);
        }
    }
}
