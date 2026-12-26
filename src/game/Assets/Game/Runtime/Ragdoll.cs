using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Human-shaped models become a real ragdoll when they die: the killing blow throws the body, it tumbles over ledges and
    /// props, and the weapon falls out of the hand. The oldest bodies are cleaned up first.
    /// </summary>
    public sealed class Ragdoll : MonoBehaviour
    {
        const int MaxBodies = 14; const float Stay = 9f;
        static readonly List<Ragdoll> _all = new List<Ragdoll>();
        public static int Made;
        readonly List<Rigidbody> _parts = new List<Rigidbody>(); GameObject _owner; float _t; bool _sink;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { _all.Clear(); Made = 0; }

        public static bool Make(CharacterVisual v, GameObject owner, Vector3 velocity)
        {
            var a = v != null ? v.Animator : null; if (a == null || !a.isHuman) return false;
            var hips = a.GetBoneTransform(HumanBodyBones.Hips); var head = a.GetBoneTransform(HumanBodyBones.Head); if (hips == null || head == null) return false;
            float size = Mathf.Max(0.5f, (head.position - a.transform.position).magnitude) / 1.6f;   // 1 = a 1.8 m human
            a.enabled = false;
            var r = v.gameObject.AddComponent<Ragdoll>(); r._owner = owner;
            var chest = a.GetBoneTransform(HumanBodyBones.Chest) ?? a.GetBoneTransform(HumanBodyBones.Spine);
            var hb = r.Part(hips, chest, 0.15f * size, 14f, null, 0f, 0f);
            var cb = r.Part(chest, head, 0.16f * size, 14f, hb, 15f, 20f);
            r.Part(head, null, 0.13f * size, 5f, cb, 25f, 30f);
            foreach (var (up, low, end) in new[] { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
            { var u = r.Part(a.GetBoneTransform(up), a.GetBoneTransform(low), 0.06f * size, 3f, cb, 40f, 70f); r.Part(a.GetBoneTransform(low), a.GetBoneTransform(end), 0.05f * size, 2f, u, 10f, 60f); }
            foreach (var (up, low, end) in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot), (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
            { var u = r.Part(a.GetBoneTransform(up), a.GetBoneTransform(low), 0.08f * size, 7f, hb, 15f, 50f); r.Part(a.GetBoneTransform(low), a.GetBoneTransform(end), 0.06f * size, 4f, u, 5f, 55f); }
            foreach (var p in r._parts) { p.linearVelocity = velocity; p.angularVelocity = Random.insideUnitSphere * 2f; }
            cb.AddForce(velocity * cb.mass * 0.6f, ForceMode.Impulse);   // the blow lands high: the body turns over
            foreach (var s in v.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            DropWeapon(v, velocity);
            _all.Add(r); Made++; _all.RemoveAll(x => x == null);
            for (int i = 0; i < _all.Count - MaxBodies; i++) _all[i]._t = Mathf.Max(_all[i]._t, Stay);
            return true;
        }

        Rigidbody Part(Transform bone, Transform next, float radius, float mass, Rigidbody parent, float twist, float swing)
        {
            if (bone == null) return parent;
            bone.gameObject.layer = Physical.DebrisLayer; float s = Mathf.Max(1e-4f, Mathf.Abs(bone.lossyScale.x));
            var to = next != null ? bone.InverseTransformPoint(next.position) : Vector3.zero; Vector3 axis = Vector3.right; int dir = 0;
            if (next != null)
            {
                float ax = Mathf.Abs(to.x), ay = Mathf.Abs(to.y), az = Mathf.Abs(to.z); dir = ax > ay && ax > az ? 0 : ay > az ? 1 : 2; axis = dir == 0 ? Vector3.right : dir == 1 ? Vector3.up : Vector3.forward;
                var c = bone.gameObject.AddComponent<CapsuleCollider>(); c.direction = dir; c.center = to * 0.5f; c.radius = radius / s; c.height = Mathf.Max(to.magnitude, 2f * radius / s);
            }
            else { var c = bone.gameObject.AddComponent<SphereCollider>(); c.radius = radius / s; c.center = bone.InverseTransformVector(Vector3.up * radius * 0.6f); }
            var rb = bone.gameObject.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearDamping = 0.1f; rb.angularDamping = 0.6f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.maxDepenetrationVelocity = 3f; rb.solverIterations = 10;
            if (parent != null)
            {
                var j = bone.gameObject.AddComponent<CharacterJoint>(); j.connectedBody = parent; j.axis = axis; j.swingAxis = dir == 1 ? Vector3.right : Vector3.up; j.enablePreprocessing = false; j.enableProjection = true;
                j.lowTwistLimit = new SoftJointLimit { limit = -twist }; j.highTwistLimit = new SoftJointLimit { limit = twist }; j.swing1Limit = new SoftJointLimit { limit = swing }; j.swing2Limit = new SoftJointLimit { limit = swing * 0.6f };
            }
            _parts.Add(rb); return rb;
        }

        static void DropWeapon(CharacterVisual v, Vector3 velocity)
        {
            if (v.Trail == null || v.Trail.transform.parent == null) return;
            var w = v.Trail.transform.parent; v.SetTrail(false); w.SetParent(null, true);
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) { var b = mf.gameObject.AddComponent<BoxCollider>(); b.center = mf.sharedMesh.bounds.center; b.size = mf.sharedMesh.bounds.size; mf.gameObject.layer = Physical.DebrisLayer; }
            var rb = w.gameObject.AddComponent<Rigidbody>(); rb.mass = 3f; rb.linearVelocity = velocity * 0.7f + Vector3.up * 2f; rb.angularVelocity = Random.insideUnitSphere * 9f; Destroy(w.gameObject, Stay);
        }

        void Update()
        {
            _t += Time.deltaTime; if (_t < Stay) return;
            if (!_sink)
            {
                _sink = true;
                foreach (var p in _parts) if (p != null) { p.isKinematic = true; p.detectCollisions = false; }
                Destroy(_owner, 2f);
            }
            transform.position += Vector3.down * 0.5f * Time.deltaTime;
        }
        void OnDestroy() => _all.Remove(this);
    }
}
