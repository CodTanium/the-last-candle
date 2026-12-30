using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The strange thing in a cellar, and the sign on the floor in front of it. The seven houses of Candlepeak stand on an older town; every cellar holds one piece of it.
    /// The thing is a little alive (Kind). Its page is a Remnant next to it ("cellar_..."): when that is read, the sign burns. When all seven burn, something below answers:
    /// Taken "under_all" and the quest event Reach "cellars" are there for a later questline. Placed by Editor/CellarBuilder.cs, read more in docs/CELLARS.md.
    /// </summary>
    public sealed class Oddity : MonoBehaviour
    {
        public string Key = "", Kind = "breathe"; public Transform Thing; public Renderer[] Sign = new Renderer[0]; public Light Glow; public Color Tint = new Color(0.4f, 0.8f, 1f);
        public static readonly string[] Seven = { "kettle", "weaver", "hunter", "healer", "miner", "farm", "smith" }; public static readonly List<Oddity> All = new List<Oddity>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public bool Awake_ => LootChest.Taken.Contains("read_cellar_" + Key); public static int Lit => Seven.Count(k => LootChest.Taken.Contains("read_cellar_" + k)); public static bool Whole => LootChest.Taken.Contains("under_all");
        static readonly int Base = Shader.PropertyToID("_BaseColor"); MaterialPropertyBlock _b; Quaternion _turn; Vector3 _size, _at, _hero; float _burn, _power, _next, _still; bool _was; ParticleSystem _motes;
        void Start()
        {
            if (Thing != null) { _turn = Thing.localRotation; _size = Thing.localScale; _at = Thing.localPosition; } if (Glow != null) _power = Glow.intensity; _was = Awake_; _burn = _was ? 1f : 0f;
            var g = new GameObject("Motes"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 0.2f; g.SetActive(false); _motes = g.AddComponent<ParticleSystem>(); var m = _motes.main; m.startLifetime = 5f; m.startSpeed = 0.12f; m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f); m.startColor = new Color(Tint.r, Tint.g, Tint.b, 0.7f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World; var e = _motes.emission; e.rateOverTime = 7f; var s = _motes.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(3.4f, 0.2f, 3.4f); var n = _motes.noise; n.enabled = true; n.strength = 0.12f; n.frequency = 0.4f; g.GetComponent<ParticleSystemRenderer>().sharedMaterial = Weather.SoftMaterial(Tint); g.SetActive(true);
        }
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || Mathf.Abs(pc.transform.position.y - transform.position.y) > 1.8f) return; var d = (transform.position - pc.transform.position).WithY(0); float near = Mathf.Clamp01(1f - (d.magnitude - 1.5f) / 7f), t = Time.time; if (near <= 0f) return;
            bool on = Awake_; if (on && !_was) Wake(pc); _was = on; _burn = Mathf.MoveTowards(_burn, on ? 1f : 0f, Time.deltaTime / 2.5f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (Whole ? 1.1f : 1.7f)); var c = Whole ? new Color(1f, 0.72f, 0.3f) : Tint; float k = Mathf.Lerp(0.05f + 0.10f * near * pulse, 1.5f + 0.7f * pulse, _burn); _b ??= new MaterialPropertyBlock(); _b.SetColor(Base, new Color(c.r * k, c.g * k, c.b * k, 1f)); foreach (var r in Sign) if (r != null) r.SetPropertyBlock(_b); if (Glow != null) Glow.intensity = _power * (0.55f + 0.45f * near) * (0.82f + 0.18f * pulse) * (1f + 0.5f * _burn);
            if (Thing == null) return; bool turned = Vector3.Dot(pc.transform.forward, (Thing.position - pc.transform.position).WithY(0).normalized) < 0.1f; _still = (pc.transform.position - _hero).sqrMagnitude < 0.0004f ? _still + Time.deltaTime : 0f; _hero = pc.transform.position;
            switch (Kind)
            {
                case "breathe": { float b = Mathf.Sin(t * 1.15f); Thing.localScale = Vector3.Scale(_size, new Vector3(1f + 0.012f * b, 1f + 0.022f * b, 1f + 0.012f * b)); if (t > _next && near > 0.5f) { _next = t + 5.46f; Sfx.Play("train_steam", Thing.position, 0.07f, 0.35f); } break; }
                case "watch": if (turned) { var to = (pc.transform.position - Thing.position).WithY(0); if (to.sqrMagnitude > 0.5f) Thing.rotation = Quaternion.RotateTowards(Thing.rotation, Quaternion.LookRotation(to), 40f * Time.deltaTime); } break;   // only while you look away
                case "float": Thing.localPosition = _at + Vector3.up * (0.25f + 0.07f * Mathf.Sin(t * 0.9f)); Thing.localRotation = _turn * Quaternion.Euler(0, t * 9f, 0); break;
                case "tick": if (_still > 2.5f && t > _next) { _next = t + 1f; Thing.localRotation = _turn * Quaternion.Euler(0, 0, _next % 2f < 1f ? 1.6f : -1.6f); Sfx.Play("ui", Thing.position, 0.35f, 0.42f); } else if (_still <= 0f) Thing.localRotation = _turn; break;   // stops as soon as you move
                case "work": Thing.localRotation = _turn * Quaternion.Euler(1.1f * Mathf.Sin(t * 5.2f), 0, 0); if (t > _next) { _next = t + 1.21f; Sfx.Play("wood_hit", Thing.position, 0.10f, 1.7f); } break;
            }
        }
        void Wake(PlayerController pc)
        {
            int n = Lit; Sfx.Play("bell_big", transform.position, 0.35f, 0.55f); Fx.Ring(transform.position, 3f, new Color(Tint.r, Tint.g, Tint.b, 0.6f)); CameraRig.Shake(0.12f); QuestBook.Event(ObjectiveKind.Reach, "cellar_" + Key); if (n < 7) { Hud.Toast($"A sign wakes under the house. {n} of 7."); return; }
            if (!LootChest.Taken.Add("under_all")) return; pc.Progress.AddXp(400); QuestBook.Event(ObjectiveKind.Reach, "cellars"); Juice.Quest(true); CameraRig.Shake(0.5f); Sfx.Play("bell_big", transform.position, 0.8f, 0.4f); Hud.Toast("All seven signs burn. Far below, very slowly, somebody knocks back. +400 experience");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => All.Clear();
    }
}
