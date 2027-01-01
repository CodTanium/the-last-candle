using System.Collections.Generic;
using Effekseer;
using UnityEngine;

namespace TypeO
{
    /// <summary>Effects made with Effekseer (effekseer.github.io, samples CC0): Efk.Play("v16/Aura01", place, size). A missing effect is only silent, never an error.</summary>
    public static class Efk
    {
        public static int Played; static readonly Dictionary<string, EffekseerEffectAsset> _all = new Dictionary<string, EffekseerEffectAsset>(); static float _hit;
        public static EffekseerHandle Play(string name, Vector3 at, float size = 1f, Color? tint = null, float speed = 1f, float life = 3f)
        {
            if (!_all.TryGetValue(name, out var a) || a == null) _all[name] = a = Resources.Load<EffekseerEffectAsset>("Effekseer/" + name); if (a == null || !EffekseerSystem.IsValid) return default;
            var h = EffekseerSystem.PlayEffect(a, at); h.SetScale(Vector3.one * size); h.speed = speed; if (tint.HasValue) h.SetAllColor(tint.Value); Played++; if (_clock == null) _clock = new GameObject("Efk clock").AddComponent<Clock>(); _clock.All.Add((h, Time.time + life)); return h;
        }
        /// <summary>Reads an effect from the disk before it is needed.</summary>
        public static void Load(string name) { if (!_all.TryGetValue(name, out var a) || a == null) _all[name] = Resources.Load<EffekseerEffectAsset>("Effekseer/" + name); }
        static Clock _clock;
        /// <summary>Some effects run for ever: this lets every one of them fade out in time.</summary>
        sealed class Clock : MonoBehaviour { public readonly List<(EffekseerHandle h, float end)> All = new List<(EffekseerHandle, float)>(); void Update() { for (int i = All.Count - 1; i >= 0; i--) { var (h, end) = All[i]; if (Time.time < end) continue; if (h.exists) { if (Time.time > end + 3f) h.Stop(); else { h.StopRoot(); continue; } } All.RemoveAt(i); } } void OnDestroy() { foreach (var (h, _) in All) h.Stop(); } }
        public static int Alive => _clock == null ? 0 : _clock.All.Count;
        /// <summary>A heavy blow: at most seven a second, so a big fight stays readable.</summary>
        public static void Hit(Vector3 at, float weight) { if (Time.unscaledTime < _hit) return; _hit = Time.unscaledTime + 0.14f; Play("tktk/ToonHit", at, 0.22f + 0.2f * Mathf.Clamp01(weight)); }
        public static void Level(Vector3 at) { Play("v16/Aura01", at, 0.6f); Play("basic/Simple_Turbulence_Fireworks", at + Vector3.up * 1.5f, 0.35f); }
        public static void Arrive(Vector3 at) { Play("v16/ForceFieldTornado", at, 0.9f); Play("v16/Barrior02", at, 1.4f); }
        public static void Fall(Vector3 at) { Play("tktk/Light", at + Vector3.up, 1.2f); Play("basic/Simple_Turbulence_Fireworks", at + Vector3.up * 2f, 0.6f); }
    }
}
