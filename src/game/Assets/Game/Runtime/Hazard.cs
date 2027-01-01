using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Ground hazard (molten trail, fire pools): damages the player standing in it, twice per second.</summary>
    public sealed class Hazard : MonoBehaviour
    {
        float _radius, _dps, _life, _tick;
        public static Hazard Fire(Vector3 pos, float radius, float life, float dps)
        {
            var go = new GameObject("Fire on the floor"); go.transform.position = pos + Vector3.up * 0.05f; Flames(go, radius, life); Scars.Hit(pos, 0.6f); Destroy(go, life + 0.8f);
            var h = go.AddComponent<Hazard>(); h._radius = radius; h._life = life; h._dps = dps;
            return h;
        }
        /// <summary>Small flames and a burnt spot instead of a red disk: red marks on the floor belong to bosses.</summary>
        static void Flames(GameObject go, float radius, float life)
        {
            var p = go.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.duration = life; m.loop = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.38f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.42f, 0.08f, 0.8f), new Color(1f, 0.7f, 0.25f, 0.8f)); m.maxParticles = 40; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = p.emission; e.rateOverTime = 15f * radius; var s = p.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = radius * 0.8f; s.rotation = new Vector3(90f, 0f, 0f); var v = p.velocityOverLifetime; v.enabled = true; v.x = v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f); v.y = new ParticleSystem.MinMaxCurve(0.6f, 1.5f); var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));
            if (_mat == null) _mat = Weather.SoftMaterial(Color.white); var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = _mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play();
        }
        static Material _mat;
        void Update()
        {
            if (_life <= 0f) return; _life -= Time.deltaTime; _tick -= Time.deltaTime;
            if (_tick > 0f) return;
            _tick = 0.5f;
            var pc = PlayerController.Instance;
            if (pc == null || !pc.Actor.Alive) return;
            var d = pc.transform.position - transform.position; d.y = 0f;
            if (d.magnitude <= _radius) pc.Actor.TakeHit(new HitSpec { BaseDamage = _dps * 0.5f, Type = DamageType.Fire }, null, pc.transform.position);
        }
    }
}
