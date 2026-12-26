using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Pendulum blade: a real pendulum curve, deadly only at the bottom of the swing.</summary>
    public sealed class SwingBlade : MonoBehaviour
    {
        public Transform Blade; public float Length = 4.2f, Angle = 62f, Period = 2.6f, Phase, Damage = 34f; readonly Dictionary<Actor, float> _cd = new Dictionary<Actor, float>(); float _last;
        void Update()
        {
            float a = Mathf.Sin((Time.time / Period + Phase) * Mathf.PI * 2f) * Angle, v = a - _last; transform.localRotation = Quaternion.Euler(0f, transform.localEulerAngles.y, a);
            if (Mathf.Sign(a) != Mathf.Sign(_last) && PlayerController.Instance != null && (PlayerController.Instance.transform.position - Blade.position).sqrMagnitude < 150f) Sfx.Play("swing", Blade.position, 0.55f, 0.55f);
            _last = a; if (Mathf.Abs(a) < 34f) TrapHit.Box(Blade, new Vector3(0.75f, 0.6f, 0.18f), Damage, 9f, DamageType.Physical, 0f, _cd, Blade.position - transform.right * Mathf.Sign(v));
        }
    }
}
