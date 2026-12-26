using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Stone coffin: the lid is thrown off as a real body and the dead climb out.</summary>
    public sealed class Sarcophagus : MonoBehaviour
    {
        public Rigidbody Lid; public string EnemyId = "thrall"; public float WakeRange = 4.5f, Delay; public static int Opened; bool _open; float _t;
        void Update()
        {
            var pc = PlayerController.Instance; if (_open || pc == null || !pc.Actor.Alive) return;
            if (_t <= 0f) { if ((pc.transform.position - transform.position).sqrMagnitude < WakeRange * WakeRange) _t = 0.001f; return; }
            _t += Time.deltaTime; if (Lid != null) Lid.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 60f) * 0.6f); if (_t < 0.45f + Delay) return;
            _open = true; Opened++; if (Lid != null) { Lid.isKinematic = false; Lid.AddForceAtPosition((transform.right * (Random.value < 0.5f ? 1f : -1f) * 2.6f + Vector3.up * 4.2f) * Lid.mass, Lid.worldCenterOfMass + transform.forward * 0.4f, ForceMode.Impulse); }
            Sfx.Play("break_wood", transform.position, 0.9f, 0.5f); Particles.Puff(transform.position + Vector3.up * 0.8f, 3f); CameraRig.Shake(0.15f);
            var side = Quaternion.LookRotation((pc.transform.position - transform.position).WithY(0f)) * Vector3.forward * 1.5f; var e = Spawner.SpawnEnemy(EnemyId, transform.position + side, null, null, CryptRoom.Depth); e.transform.rotation = Quaternion.LookRotation(side);
        }
    }
}
