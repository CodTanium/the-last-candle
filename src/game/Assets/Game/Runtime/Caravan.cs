using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The travelling bazaar. Camels, wagons and guides come up the mountain road in one line, everyone finds their place, the tents rise and the traders open.
    /// Eight minutes later it all folds up again and walks away; four minutes later the next one comes. One clock drives it, as with the train.
    /// </summary>
    public sealed class Caravan : MonoBehaviour
    {
        public const float Walk = 66f, Rise = 12f, Stay = 480f, Fold = 10f, Away = 240f, Round = Walk + Rise + Stay + Fold + Walk + Away; const float Gap = 2.6f, Pace = 1.55f;
        [System.Serializable] public sealed class Member { public Transform Body; public Vector3 Slot; public float Yaw; public Grazer Beast; public Walker Man; public Transform[] Wheels = new Transform[0]; [System.NonSerialized] public Vector3[] Way; [System.NonSerialized] public float[] Len; [System.NonSerialized] public float Was; [System.NonSerialized] public bool Seen = true; [System.NonSerialized] public CharacterVisual Skin; }
        public static Caravan Now { get; private set; } public List<Member> Line = new List<Member>(); public List<Transform> Tents = new List<Transform>(), Traders = new List<Transform>(), Empty = new List<Transform>(); public Vector3[] Road = new Vector3[0]; public Npc Watcher;
        /// <summary>Seconds in the round. A new game starts with the bazaar open and six minutes left.</summary>
        public static float Clock = Walk + Rise + 120f; static float _left = -1f; public bool Open => Clock >= Walk + Rise && Clock < Walk + Rise + Stay; public float LeavesIn => Walk + Rise + Stay - Clock; float _last, _bell; int _said = -99; Vector3[] _size;

        void Awake() { Now = this; if (_left >= 0f) Clock += Time.realtimeSinceStartup - _left; while (Clock >= Round) Clock -= Round; _last = Clock; _size = Tents.ConvertAll(t => t.localScale).ToArray(); foreach (var m in Line) { var w = new List<Vector3>(Road); var into = Quaternion.Euler(0, m.Yaw, 0) * Vector3.forward; w.Add(m.Slot - into * 3.2f); w.Add(m.Slot); m.Way = w.ToArray(); m.Len = new float[w.Count]; for (int i = 1; i < w.Count; i++) m.Len[i] = m.Len[i - 1] + (w[i] - w[i - 1]).magnitude; } }
        void OnDestroy() { _left = Time.realtimeSinceStartup; if (Now == this) Now = null; } void Start() { Tent(); foreach (var m in Line) if (m.Man != null) m.Man.Stand(m.Slot, m.Yaw); Places(0f); }

        static Vector3 On(Member m, float s) { s = Mathf.Clamp(s, 0, m.Len[m.Len.Length - 1]); int i = 1; while (i < m.Len.Length - 1 && s > m.Len[i]) i++; return Vector3.Lerp(m.Way[i - 1], m.Way[i], Mathf.InverseLerp(m.Len[i - 1], m.Len[i], s)); }
        void Places(float dt)
        {
            bool goes = Clock >= Walk + Rise + Stay + Fold; float t = goes ? Clock - (Walk + Rise + Stay + Fold) : Clock;
            for (int i = 0; i < Line.Count; i++)
            {
                var m = Line[i]; float all = m.Len[m.Len.Length - 1], s = goes ? all - Mathf.Max(0f, t - (Line.Count - 1 - i) * Gap) * Pace : (t - i * Gap) * Pace; bool seen = s > 0.3f; if (seen != m.Seen) { m.Seen = seen; m.Body.gameObject.SetActive(seen); } if (!seen) { m.Was = s; continue; } s = Mathf.Min(s, all); float v = dt > 0 ? Mathf.Abs(s - m.Was) / dt : 0f; if (v > 9f) v = 0f; m.Was = s;
                var p = On(m, s); float ahead = 1.1f; var d = goes ? On(m, s - ahead) - On(m, s + ahead * 0.3f) : On(m, s + ahead) - On(m, s - ahead * 0.3f); var want = goes || s < all - 0.02f ? d.WithY(0).sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.WithY(0)) : m.Body.rotation : Quaternion.Euler(0, m.Yaw, 0); m.Body.SetPositionAndRotation(p, dt == 0f ? want : Quaternion.Slerp(m.Body.rotation, want, 1f - Mathf.Exp(-3.2f * dt)));
                if (m.Beast != null) m.Beast.Led = v; if (m.Man != null) { if (m.Skin == null) m.Skin = m.Man.GetComponentInChildren<CharacterVisual>(); m.Skin?.Stepping(m.Body.forward * v); } if (m.Wheels.Length > 0) foreach (var w in m.Wheels) w.Rotate(0, 0, (goes ? 1 : 1) * v * dt / 0.5f * -Mathf.Rad2Deg, Space.Self);
            }
        }
        void Tent()
        {
            float up = Mathf.Min(Clock - Walk, Walk + Rise + Stay + Fold - Clock); for (int i = 0; i < Tents.Count; i++) { float k = Mathf.Clamp01((up - i * 1.1f) / 1.6f); bool on = k > 0f; var t = Tents[i]; if (t.gameObject.activeSelf != on) { t.gameObject.SetActive(on); if (Clock > _last && Clock - _last < 1f) { Particles.Puff(t.position + Vector3.up * 0.6f, 1.6f); Sfx.Play("wood_hit", t.position, 0.5f * Loud(40f)); } } if (!on) continue; float e = k < 1f ? 1f + 1.9f * Mathf.Pow(k - 1f, 3) + 0.9f * (k - 1f) * (k - 1f) : 1f; t.localScale = Vector3.Scale(_size[i], new Vector3(Mathf.Lerp(0.55f, 1f, k), Mathf.Max(0.03f, e), Mathf.Lerp(0.55f, 1f, k))); }
            foreach (var t in Traders) if (t.gameObject.activeSelf != Open) t.gameObject.SetActive(Open); bool none = up <= 0f; foreach (var e in Empty) if (e.gameObject.activeSelf != none) e.gameObject.SetActive(none);
        }
        float Loud(float reach) { var pc = PlayerController.Instance; return pc == null ? 0f : Mathf.Clamp01(1.15f - (pc.transform.position - transform.position).magnitude / reach); }
        void Update()
        {
            float dt = Time.deltaTime; Clock += dt; if (Clock >= Round) { Clock -= Round; _last = Clock - dt; } bool Past(float s) => _last < s && Clock >= s; bool still = Clock >= Walk && Clock < Walk + Rise + Stay + Fold; if (!still || dt == 0f || _last < Walk) Places(dt); else foreach (var m in Line) if (m.Beast != null) m.Beast.Led = 0f; if (!Open || _last < Walk + Rise) Tent(); if (Past(Walk + Rise + Stay)) Tent();
            if (Past(4f) && Loud(120f) > 0f) Hud.Toast("Bells on the mountain road: a caravan is coming."); if (Past(Walk + Rise) && Loud(60f) > 0f) Hud.Toast("The bazaar is open."); if (Past(Walk + Rise + Stay - 60f) && Loud(60f) > 0f) Hud.Toast("The bazaar closes in one minute.");
            _bell -= dt; if (_bell < 0f && Line.Count > 0) { _bell = still ? Random.Range(5f, 12f) : Random.Range(0.7f, 1.5f); var m = Line[Random.Range(0, Line.Count)]; if (m.Seen && m.Beast != null) Sfx.Play(Random.value < (still ? 0.35f : 0.08f) ? "camel" : "bell_camel", m.Body.position, 0.42f * Loud(48f)); }
            int min = Open ? Mathf.CeilToInt(LeavesIn / 60f) : -1 - Mathf.CeilToInt((Clock < Walk + Rise ? Walk + Rise - Clock : Round - Clock + Walk + Rise) / 60f); if (Watcher != null && min != _said) { _said = min; Watcher.Idle = Open ? $"They stay {min} more minute{(min == 1 ? "" : "s")}. Buy now, regret later. That is the caravan's whole trade." : $"Empty, yes. Listen for bells on the road: about {-min - 1} minute{(min == -2 ? "" : "s")}."; } _last = Clock;
        }
    }
}
