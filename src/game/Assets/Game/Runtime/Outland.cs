using TypeO.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// A place outside the halls: the jungle behind the Gate of Tides ("Jungle") and the iron wreck in its river ("Submarine").
    /// Holds the camera views, the line of what to do, and the change of day and night: when the light turns, the hunting grounds fill again with who hunts at that hour.
    /// </summary>
    public sealed class Outland : MonoBehaviour
    {
        [System.Serializable] public struct View { public Vector3 At; public float Reach, Pitch, Dist, Fov; }
        public static Outland Current { get; private set; } public static string From = "";
        public string Kind = "Jungle", Title = "The Drowned Green"; public Light Sun; public float Shadows = 75f; public View Plain = new View { Pitch = 42f, Dist = 2f, Fov = 26f }; public List<View> Views = new List<View>(); public List<Renderer> Glowing = new List<Renderer>(); public float LastNight { get; private set; }
        public static bool Jungle => Current != null && Current.Kind == "Jungle"; public static bool Wreck => Current != null && Current.Kind == "Submarine"; public static bool Ring => Current != null && Current.Kind == "Arena"; public static bool Games => Current != null && Current.Kind == "Colosseum";
        static readonly int Hero = Shader.PropertyToID("_NGHero"), Canopy = Shader.PropertyToID("_NGCanopy"), GlowId = Shader.PropertyToID("_Glow"); float _shadow; UniversalRenderPipelineAsset _rp; RoomZone _room; bool _night, _set; readonly Dictionary<Material, (Material live, Color c)> _lights = new Dictionary<Material, (Material, Color)>();

        static void Slain(EnemyBrain e) { if (e.Def.Id is "iron_leviathan" or "rootking") { LootChest.Taken.Add("slain_" + e.Def.Id); foreach (var id in e.Def.Id == "rootking" ? new[] { "lg_wick" } : new[] { "lg_anchor", "lg_hatch" }) if (ItemDb.Get(id) != null) LootDrop.Drop(new ItemStack(ItemDb.Get(id), 1), e.transform.position, e.transform.position + Vector3.up * 2f); } } void OnEnable() => EnemyBrain.Killed += Slain; void OnDisable() => EnemyBrain.Killed -= Slain;
        void Awake() { Current = this; _rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (_rp != null) { _shadow = _rp.shadowDistance; _rp.shadowDistance = Shadows; } DynamicGI.UpdateEnvironment(); }
        void OnDestroy() { if (Current == this) Current = null; if (_rp != null && _shadow > 0) _rp.shadowDistance = _shadow; Shader.SetGlobalVector(Hero, Vector4.zero); Shader.SetGlobalFloat(Canopy, 0f); CameraRig.Scenic(0, 1, 0); }
        void Start()
        {
            if (Kind == "Jungle") gameObject.AddComponent<Ambience>(); if (!Title.StartsWith("-")) Hud.Banner(Title);
            foreach (var r in Glowing) if (r != null) { var s = r.sharedMaterials; for (int i = 0; i < s.Length; i++) if (s[i] != null && (s[i].name.StartsWith("Neon") || s[i].name.StartsWith("JGl") || s[i].name.StartsWith("JNight"))) { if (!_lights.TryGetValue(s[i], out var g)) { var m = new Material(s[i]); _lights[s[i]] = g = (m, m.GetColor(GlowId)); } s[i] = g.live; } r.sharedMaterials = s; }
        }
        void Arrive() { _set = true; if (From == "") return; foreach (var s in FindObjectsByType<SceneMark>(FindObjectsSortMode.None)) if (s.From == From) { PlayerController.Instance.Teleport(s.transform.position); CameraRig.Snap(); } From = ""; }
        public static bool Beaten(string boss) => LootChest.Taken.Contains("slain_" + boss);
        public string Objective => Arena.Current != null ? Arena.Current.Objective : Colosseum.Current != null ? Colosseum.Current.Objective : Kind == "Submarine" ? Beaten("iron_leviathan") ? "The Captain rests. Climb out to the river" : "Go down through the wreck. Something breathes at the bottom"
            : Beaten("iron_leviathan") ? Beaten("rootking") ? "The Drowned Green is yours. The night still hunts" : "Cross the river. Someone rules the far bank" : "Follow the path to the river and find the iron wreck";

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; if (!_set) Arrive(); var p = pc.transform.position;
            foreach (var r in RoomZone.All) if (r != _room && r.Inside(p, -1f)) { _room = r; if (r.Title != "" && Time.timeSinceLevelLoad > 4f) { Hud.Banner(r.Title); Sfx.Play("key", r.transform.position, 0.35f, 0.5f); } }
            if (Kind != "Jungle") return; bool night = Ambience.IsNight; if (night != _night || LastNight == 0f) { if (LastNight != 0f) { Hud.Toast(night ? "Night falls. The hunters wake." : "Morning. The jungle fills again."); Sfx.Play(night ? "jungle_roar" : "jungle_macaw", p + Vector3.forward * 12f, 0.7f); } _night = night; LastNight = Time.time; foreach (var r in RoomZone.All) r.Again(night); }
            float dark = Ambience.Current != null ? Ambience.Current.Night : 0f; Shader.SetGlobalFloat(Canopy, 0.75f * (1f - 0.6f * dark)); float wake = Mathf.Lerp(0.25f, 1.3f, Mathf.Max(dark, Ambience.Current != null ? 0.5f * Ambience.Current.Raindrops : 0f)) * (0.9f + 0.1f * Mathf.Sin(Time.time * 1.3f)); foreach (var g in _lights.Values) { var c = g.c * wake; c.a = g.c.a; g.live.SetColor(GlowId, c); }
        }

        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position; Shader.SetGlobalVector(Hero, new Vector4(p.x, p.y + 1.1f, p.z, 3f)); float a = Plain.Pitch, d = Plain.Dist, f = Plain.Fov;
            foreach (var v in Views) { float k = Mathf.SmoothStep(0, 1, 1.6f - (p - v.At).WithY(0).magnitude / v.Reach); a = Mathf.Lerp(a, v.Pitch, k); d = Mathf.Lerp(d, v.Dist, k); f = Mathf.Lerp(f, v.Fov, k); } CameraRig.Scenic(a, d, f);
        }
    }
}
