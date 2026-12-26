using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Portcullis: heavy, slow, shakes the ground. Closed it also blocks path finding.</summary>
    public sealed class Gate : MonoBehaviour
    {
        public Transform Bars; public float Height = 4.4f; public bool Open; public int Lit; public Renderer[] Lamps; NavMeshObstacle _o; Collider _c; float _y; bool _done; MaterialPropertyBlock _b;
        void Start() { _o = GetComponent<NavMeshObstacle>(); _c = GetComponent<Collider>(); _b = new MaterialPropertyBlock(); }
        void Update()
        {
            for (int i = 0; i < Lamps.Length; i++) { bool on = i < Lit; _b.SetColor("_BaseColor", on ? new Color(0.5f, 2.2f, 2.6f) * (1f + 0.2f * Mathf.Sin(Time.time * 3f)) : new Color(1.4f, 0.12f, 0.06f)); Lamps[i].SetPropertyBlock(_b); }
            if (!Open || _done) return; if (_y == 0f) Sfx.Play("explode", transform.position, 0.7f, 0.5f); _y = Mathf.Min(Height, _y + Time.deltaTime * 1.6f); Bars.localPosition = Vector3.up * _y; CameraRig.Shake(0.02f);
            if (_y > 2.4f) { _o.enabled = false; _c.enabled = false; } if (_y >= Height) { _done = true; CameraRig.Shake(0.4f); }
        }
    }
}
