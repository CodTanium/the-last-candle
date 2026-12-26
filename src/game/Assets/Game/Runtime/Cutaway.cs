using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Upper part of a wall: slides down when it stands between the camera and the hero, and comes back after.</summary>
    public sealed class Cutaway : MonoBehaviour
    {
        public Bounds Box; float _k = 1f; Renderer _r; void Awake() => _r = GetComponent<Renderer>(); public static int Down;
        void LateUpdate()
        {
            var pc = PlayerController.Instance; var cam = Camera.main; if (pc == null || cam == null) return; var hero = pc.transform.position + Vector3.up * 0.9f; if ((Box.center - hero).sqrMagnitude > 600f) return;
            var back = -cam.transform.forward; bool hide = false; var side = cam.transform.right;
            for (int i = -1; i <= 1 && !hide; i++) { var ray = new Ray(hero + side * i * 1.6f, back); hide = Box.IntersectRay(ray, out float d) && d < 16f; }
            float to = hide ? 0f : 1f; if (Mathf.Approximately(_k, to)) return; _k = Mathf.MoveTowards(_k, to, Time.deltaTime * 4.5f); float e = Mathf.SmoothStep(0f, 1f, _k); transform.localScale = new Vector3(1f, Mathf.Max(0.002f, e), 1f); _r.enabled = e > 0.01f;
        }
    }
}
