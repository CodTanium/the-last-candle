using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>A place where a villager works: stands here, looks this way (blue arrow), plays the clip with the tool. Jobs with Step 1, 2, 3 are done in that order.</summary>
    public sealed class WorkSpot : MonoBehaviour
    {
        public string Job = "chop", Clip = "TreeChopping_Loop", Tool = ""; /// <summary>What is carried in both arms to the next step.</summary>
        public string Carry = ""; public int Step; public float Seconds = 18f, Speed = 1f; public enum Fx { None, Chips, Dust, Water, Sparks } public Fx Effect; public string Sound = ""; public BuildSite Site; public Field Crop; public int Row;
        public Villager By { get; set; } public static readonly List<WorkSpot> All = new List<WorkSpot>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        /// <summary>The tool lands: chips fly, a stone goes onto the wall, a plant gets water.</summary>
        public void Hit(bool seen)
        {
            if (Site != null) Site.Add(); if (Crop != null) Crop.Work(Row, Effect == Fx.Water ? 1 : 0); if (!seen) return; var at = transform.position + transform.forward * 0.8f + Vector3.up * (Effect == Fx.Water || Effect == Fx.Dust ? 0.15f : 0.8f); var pc = PlayerController.Instance; bool near = pc != null && (pc.transform.position - at).sqrMagnitude < 200f;
            if (near && Sound != "") Sfx.Play(Sound, at, 0.25f, Random.Range(0.9f, 1.25f)); if (Effect != Fx.None && near) WorkFx.Burst(at, Effect);
        }
        void OnDrawGizmos() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, 0.3f); Gizmos.DrawRay(transform.position + Vector3.up * 0.1f, transform.forward); }
    }

    /// <summary>Small bursts for work: wood chips, dust, water drops, sparks.</summary>
    public static class WorkFx
    {
        static readonly Dictionary<WorkSpot.Fx, ParticleSystem> _p = new Dictionary<WorkSpot.Fx, ParticleSystem>();
        public static void Burst(Vector3 at, WorkSpot.Fx k)
        {
            if (!_p.TryGetValue(k, out var p) || p == null)
            {
                var c = k switch { WorkSpot.Fx.Chips => new Color(0.72f, 0.5f, 0.28f, 1f), WorkSpot.Fx.Water => new Color(0.55f, 0.8f, 1f, 0.8f), WorkSpot.Fx.Sparks => new Color(1f, 0.6f, 0.2f, 1f), _ => new Color(0.5f, 0.43f, 0.34f, 0.35f) }; var g = new GameObject("Work " + k); p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, k == WorkSpot.Fx.Sparks ? 4f : 2.4f); m.startSize = k == WorkSpot.Fx.Dust ? new ParticleSystem.MinMaxCurve(0.25f, 0.6f) : new ParticleSystem.MinMaxCurve(0.03f, 0.08f); m.startColor = c; m.gravityModifier = k == WorkSpot.Fx.Dust ? 0f : 1f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 200;
                var e = p.emission; e.enabled = false; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 50f; s.radius = 0.12f; s.rotation = new Vector3(-90, 0, 0); var o = p.colorOverLifetime; o.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); o.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = k == WorkSpot.Fx.Dust ? Resources.Load<Material>("Materials/FxPuff") : Weather.SoftMaterial(c); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play(); _p[k] = p;
            }
            p.transform.position = at; p.Emit(k == WorkSpot.Fx.Dust ? 4 : 10);
        }
    }
}
