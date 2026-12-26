using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Straight projectile; dodge i-frames avoid it, walls stop it.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        HitSpec _hit; Actor _owner; Vector3 _dir; float _speed, _life = 3f;
        public static Projectile Fire(Vector3 pos, Vector3 dir, float speed, HitSpec hit, Actor owner, Color? glow = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = pos; go.transform.localScale = Vector3.one * 0.3f;
            go.GetComponent<MeshRenderer>().sharedMaterial = Fx.AddMat; var c = glow ?? hit.Type switch { DamageType.Fire => new Color(1f, 0.45f, 0.12f), DamageType.Cold => new Color(0.4f, 0.8f, 1f), DamageType.Poison => new Color(0.6f, 1f, 0.25f), DamageType.Lightning => new Color(0.9f, 0.4f, 1f), DamageType.Shadow => new Color(0.65f, 0.3f, 1f), _ => new Color(1f, 0.75f, 0.5f) }; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c * 3f); go.GetComponent<MeshRenderer>().SetPropertyBlock(b);
            var tr = go.AddComponent<TrailRenderer>(); tr.sharedMaterial = Fx.AddMat; tr.time = 0.22f; tr.startWidth = 0.28f; tr.endWidth = 0f; tr.startColor = c; tr.endColor = new Color(c.r, c.g, c.b, 0f);
            var p = go.AddComponent<Projectile>();
            p._hit = hit; p._owner = owner; p._dir = dir.normalized; p._speed = speed;
            return p;
        }
        void Update()
        {
            float step = _speed * Time.deltaTime;
            if (Physics.Raycast(transform.position, _dir, out var wall, step, Physical.Solid, QueryTriggerInteraction.Ignore) && wall.collider.GetComponentInParent<Actor>() == null)
            { Strike.Impact(wall.point, wall.normal, new Color(1f, 0.7f, 0.4f), 0.2f, false); Destroy(gameObject); return; }
            transform.position += _dir * step;
            var pc = PlayerController.Instance;
            if (pc != null && pc.Actor.Alive)
            {
                var d = pc.transform.position + Vector3.up - transform.position;
                if (d.magnitude < pc.Actor.Radius + 0.3f) { int was = pc.Power.Parries; pc.Actor.TakeHit(_hit, _owner, transform.position - _dir); Strike.Impact(transform.position, _dir, new Color(1f, 0.7f, 0.4f), 0.4f, false); if (pc.Power.Parries > was && _owner != null) { var back = _hit; back.BaseDamage *= 3f; SpellBolt.Fire(transform.position, (_owner.transform.position - pc.transform.position).WithY(0).normalized, 22f, back, pc.Actor, new Color(1f, 0.9f, 0.5f), 0f, 0.3f, false); } Destroy(gameObject); return; }
            }
            if ((_life -= Time.deltaTime) <= 0f) Destroy(gameObject);
        }
    }
}
