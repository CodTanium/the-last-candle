using System;
using System.Collections.Generic;
using Jolt;
using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TypeO
{
    /// <summary>Loose splinters simulated by Jolt Physics on its own threads: only for the eye, they never touch the game's own physics. Every burst brings its own floor and walls and takes them away again.</summary>
    public sealed class Rubble : MonoBehaviour
    {
        public static int Chips, Bursts; static Rubble _i; static bool _off;
        sealed class Burst { public float End; public readonly List<(BodyID id, Transform t, Vector3 size)> Bits = new List<(BodyID, Transform, Vector3)>(); public readonly List<BodyID> Walls = new List<BodyID>(); }
        PhysicsSystem _sys; JobSystem _jobs; bool _up; readonly List<Burst> _all = new List<Burst>(); static readonly Collider[] _near = new Collider[24]; static Mesh _cube;

        /// <summary>False when Jolt is not there: the caller then uses its old pieces.</summary>
        public static bool Throw(Vector3 at, Vector3 size, Material mat, int count, float force)
        {
            if (_off) return false;
            try { if (_i == null) { _i = new GameObject("Rubble (Jolt)").AddComponent<Rubble>(); _i.Open(); } _i.Make(at, size, mat, count, force); return true; }
            catch (Exception e) { _off = true; Debug.LogWarning("Jolt rubble is off: " + e.Message); if (_i != null) Destroy(_i.gameObject); return false; }
        }

        void Open()
        {
            if (!Jolt.Jolt.Initialized && !Jolt.Jolt.Initialize()) throw new Exception("Jolt did not start");
            var pairs = ObjectLayerPairFilterTable.Create(2); pairs.EnableCollision(0, 1); pairs.EnableCollision(1, 1); var broad = BroadPhaseLayerInterfaceTable.Create(2, 2); broad.MapObjectToBroadPhaseLayer(0, 0); broad.MapObjectToBroadPhaseLayer(1, 1);
            _sys = new PhysicsSystem(new PhysicsSystemSettings { MaxBodies = 2048, MaxBodyPairs = 4096, MaxContactConstraints = 4096, ObjectLayerPairFilter = pairs, BroadPhaseLayerInterface = broad, ObjectVsBroadPhaseLayerFilter = ObjectVsBroadPhaseLayerFilterTable.Create(broad, 2, pairs, 2) });
            _jobs = JobSystem.Create(new JobSystemThreadPoolConfig()); _up = true; if (_cube == null) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); _cube = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g); }
        }

        void Wall(Burst b, Vector3 at, Quaternion q, Vector3 half) { half = Vector3.Max(half, Vector3.one * 0.06f); b.Walls.Add(_sys.GetBodyInterface().CreateAndAddBody(BodyCreationSettings.Create(BoxShapeSettings.Create(half), (float3)at, (quaternion)q, MotionType.Static, 0), Activation.DontActivate)); }   // 0 = still, 1 = moving

        void Make(Vector3 at, Vector3 size, Material mat, int count, float force)
        {
            while (_all.Count > 11) End(_all[0]); var b = new Burst { End = Time.time + Random.Range(5f, 7f) }; var bi = _sys.GetBodyInterface(); _all.Add(b); Bursts++;
            float floor = Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 6f, ~(1 << Physical.DebrisLayer), QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<Actor>() == null ? hit.point.y : at.y; Wall(b, new Vector3(at.x, floor - 4f, at.z), Quaternion.identity, new Vector3(14f, 4f, 14f));
            int n = Physics.OverlapSphereNonAlloc(at + Vector3.up, 4.5f, _near, ~(1 << Physical.DebrisLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (_near[i] is BoxCollider c && c.attachedRigidbody == null && c.GetComponentInParent<Actor>() == null && c.bounds.max.y > floor + 0.2f && !c.bounds.Contains(new Vector3(at.x, floor + 0.3f, at.z)) && c.bounds.min.y < floor + 3f) Wall(b, c.transform.TransformPoint(c.center), c.transform.rotation, Vector3.Scale(c.size, c.transform.lossyScale) * 0.5f);
            for (int i = 0; i < count; i++)
            {
                var s = Vector3.Max(Vector3.Scale(size, new Vector3(Random.Range(0.05f, 0.16f), Random.Range(0.12f, 0.42f), Random.Range(0.03f, 0.08f))), Vector3.one * 0.03f); var off = Vector3.Scale(size, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.9f), Random.Range(-0.4f, 0.4f))); var p = new Vector3(at.x, floor, at.z) + off; var q = Random.rotation;
                var id = bi.CreateAndAddBody(BodyCreationSettings.Create(BoxShapeSettings.Create(s * 0.5f, 0.01f), (float3)p, (quaternion)q, MotionType.Dynamic, 1), Activation.Activate); bi.SetRestitution(id, 0.35f); bi.SetFriction(id, 0.7f);
                var flat = new Vector3(off.x, 0, off.z).normalized; bi.SetLinearVelocity(id, (float3)((flat * Random.Range(0.4f, 1f) + Vector3.up * Random.Range(0.3f, 1f)) * force)); bi.SetAngularVelocity(id, (float3)(Random.insideUnitSphere * 14f));
                var g = new GameObject("chip") { layer = Physical.DebrisLayer }; g.transform.SetParent(transform); g.transform.SetPositionAndRotation(p, q); g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = _cube; g.AddComponent<MeshRenderer>().sharedMaterial = mat; b.Bits.Add((id, g.transform, s)); Chips++;
            }
        }

        void End(Burst b) { var bi = _sys.GetBodyInterface(); foreach (var x in b.Bits) { bi.RemoveAndDestroyBody(x.id); if (x.t != null) Destroy(x.t.gameObject); } foreach (var w in b.Walls) bi.RemoveAndDestroyBody(w); _all.Remove(b); }

        void Update()
        {
            if (!_up || _all.Count == 0) return; float dt = Mathf.Min(Time.deltaTime, 1f / 30f); if (dt <= 0f) return; if (!_sys.Update(dt, 1, _jobs, out var err)) { Debug.LogWarning("Jolt: " + err); }
            var bi = _sys.GetBodyInterface(); for (int k = _all.Count - 1; k >= 0; k--) { var b = _all[k]; float left = b.End - Time.time; if (left <= 0) { End(b); continue; } float s = Mathf.Clamp01(left); foreach (var x in b.Bits) { bi.GetPositionAndRotation(x.id, out var p, out var q); x.t.SetPositionAndRotation((Vector3)(float3)p, (Quaternion)q); if (s < 1f) x.t.localScale = x.size * s; } }
        }
        void OnDestroy() { if (!_up) return; _up = false; while (_all.Count > 0) End(_all[0]); _sys.Destroy(); _jobs.Dispose(); if (_i == this) _i = null; }
    }
}
