using UnityEngine;

namespace TypeO
{
    /// <summary>One flying piece of stone (see FxPool.Stone). It goes to sleep by itself and is used again.</summary>
    public sealed class Chip : MonoBehaviour
    {
        public Rigidbody Rb; public MeshRenderer Body; float _end;
        public void Throw(Vector3 at, Vector3 size, Vector3 speed, Material mat, float life) { transform.SetPositionAndRotation(at, Random.rotation); transform.localScale = size; Body.sharedMaterial = mat; Rb.position = at; Rb.linearVelocity = speed; Rb.angularVelocity = Random.insideUnitSphere * 15f; _end = Time.time + life; }
        void Update() { if (Time.time > _end) gameObject.SetActive(false); }
    }
}
