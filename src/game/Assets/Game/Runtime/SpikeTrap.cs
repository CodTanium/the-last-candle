using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Floor spikes: rattle first (0.55 s warning), then shoot up.</summary>
    public sealed class SpikeTrap : MonoBehaviour
    {
        public Transform Spikes; public Vector2 Size = new Vector2(2.4f, 2.4f); public float Period = 2.8f, Phase, Damage = 22f; float _t; int _step; readonly Dictionary<Actor, float> _cd = new Dictionary<Actor, float>();
        void Start() => _t = Phase * Period;
        void Update()
        {
            _t += Time.deltaTime; if (_t > Period) { _t -= Period; _step = 0; } float y;
            if (_t < Period - 1.35f) y = -1.05f;
            else if (_t < Period - 0.8f) { y = -0.9f + 0.03f * Mathf.Sin(Time.time * 70f); if (_step == 0) { _step = 1; if (Near(14f)) Sfx.Play("ui", transform.position, 0.35f, 0.6f); } }
            else if (_t < Period - 0.25f) { y = 0f; if (_step == 1) { _step = 2; if (Near(14f)) Sfx.Play("swing", transform.position, 0.6f, 1.5f); } TrapHit.Box(transform, new Vector3(Size.x / 2 - 0.3f, 1f, Size.y / 2 - 0.3f), Damage, 1f, DamageType.Physical, 0f, _cd, transform.position); }
            else y = Mathf.Lerp(0f, -1.05f, (_t - (Period - 0.25f)) / 0.25f);
            var p = Spikes.localPosition; p.y = Mathf.MoveTowards(p.y, y, (y > p.y ? 16f : 5f) * Time.deltaTime); Spikes.localPosition = p;
        }
        bool Near(float d) => PlayerController.Instance != null && (PlayerController.Instance.transform.position - transform.position).sqrMagnitude < d * d;
    }
}
