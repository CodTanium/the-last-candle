using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Physics rules shared by everything loose: layers, pushes from blows and explosions. The hero has his own layer so
    /// small debris and corpses never block him, while barrels, shelves and crates do (and get pushed).
    /// </summary>
    public static class Physical
    {
        public const int HeroLayer = 29, DebrisLayer = 30;
        /// <summary>Everything except debris: line of sight, projectiles, ground checks.</summary>
        public const int Solid = ~((1 << DebrisLayer) | (1 << 2));
        static readonly Collider[] _hits = new Collider[128];
        public static int Pushed;   // for the play test

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Setup() { Physics.IgnoreLayerCollision(HeroLayer, DebrisLayer, true); Pushed = 0; }

        /// <summary>A blow or blast moves loose bodies inside an arc. force = metres per second for a 10 kg body.</summary>
        public static void Push(Vector3 origin, Vector3 forward, float range, float arc, float force, float up = 0.35f)
        {
            int n = Physics.OverlapSphereNonAlloc(origin + Vector3.up * 0.8f, range, _hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = _hits[i].attachedRigidbody; if (rb == null || rb.isKinematic) continue;
                var d = rb.worldCenterOfMass - origin; d.y = 0f; float m = d.magnitude;
                if (m > 0.05f && arc < 359f && Vector3.Angle(forward, d) > arc * 0.5f + 12f) continue;
                var dir = (m > 0.05f ? d / m : forward) + Vector3.up * up;
                float fall = 1f - 0.5f * Mathf.Clamp01(m / range), speed = force * fall * Mathf.Clamp(Mathf.Sqrt(10f / rb.mass), 0.25f, 1.6f);
                rb.AddForceAtPosition(dir * speed * rb.mass, rb.worldCenterOfMass + Vector3.up * 0.35f, ForceMode.Impulse); Pushed++;
            }
        }

        /// <summary>Explosion: hurts hero, enemies and breakables (so barrels set each other off) and throws loose bodies.</summary>
        public static void Explode(Vector3 pos, float radius, float damage)
        {
            Push(pos, Vector3.forward, radius * 1.3f, 360f, 9f, 0.8f);
            foreach (var t in new List<Actor>(Actor.All))
            {
                if (t == null || !t.Alive) continue; var d = t.transform.position - pos; if (d.magnitude > radius + t.Radius) continue;
                t.TakeHit(new HitSpec { BaseDamage = t.Team == Team.Player ? damage * 0.5f : damage * 1.5f, Type = DamageType.Fire, Force = 10f, PoiseDamage = 60f, Weight = 1f, ApplyBurnDps = 5f }, null, pos);
            }
            Fx.Ring(pos, radius, new Color(1f, 0.5f, 0.1f)); CameraRig.Shake(0.6f); FlashLight.At(pos + Vector3.up, new Color(1f, 0.55f, 0.2f), 60f, radius * 3f, 0.35f);
            Gore.Scorch(pos, radius * 0.8f);
        }
    }

    /// <summary>Marks that stay: blood where something died, scorch where something burst. Oldest marks go first.</summary>
    public static class Gore
    {
        const int Max = 70; static readonly Queue<GameObject> _marks = new Queue<GameObject>(); static Material _blood, _burn;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _marks.Clear(); _blood = _burn = null; }
        static Material Mat(string n) => Resources.Load<Material>("Materials/" + n);
        public static void Blood(Vector3 p, float size) { if (_blood == null) _blood = Mat("BloodMark"); Mark(p, size, _blood); }
        public static void Scorch(Vector3 p, float size) { if (_burn == null) _burn = Mat("ScorchMark"); Mark(p, size * 2f, _burn); }
        static void Mark(Vector3 p, float size, Material m)
        {
            if (m == null || !Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var hit, 1.6f, Physical.Solid & ~(1 << Physical.HeroLayer), QueryTriggerInteraction.Ignore) || hit.collider.attachedRigidbody != null || hit.normal.y < 0.8f) return;
            GameObject go = null; while (_marks.Count >= Max && go == null) go = _marks.Dequeue(); if (go == null) { go = new GameObject("mark"); go.AddComponent<MeshFilter>().sharedMesh = FxPool.Quad; go.AddComponent<MeshRenderer>(); }   // the oldest mark moves
            go.transform.SetPositionAndRotation(hit.point + Vector3.up * (0.014f + 0.004f * Random.value), Quaternion.Euler(90f, Random.Range(0f, 360f), 0f)); go.transform.localScale = Vector3.one * size;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _marks.Enqueue(go);

        }
    }
}
