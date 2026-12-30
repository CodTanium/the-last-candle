using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>Candlepeak, the village on the mountain: camera that opens to the view, far shadows, the round window around the hero, one line of what to do.</summary>
    public sealed class Village : MonoBehaviour
    {
        public static Village Current { get; private set; } public Light Sun; float _shadow; static readonly int Hero = Shader.PropertyToID("_NGHero"); UniversalRenderPipelineAsset _rp;
        void Awake() { Current = this; _rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (_rp != null) { _shadow = _rp.shadowDistance; _rp.shadowDistance = 80f; } DynamicGI.UpdateEnvironment(); }
        void OnDestroy() { if (Current == this) Current = null; if (_rp != null && _shadow > 0) _rp.shadowDistance = _shadow; Shader.SetGlobalVector(Hero, Vector4.zero); CameraRig.Scenic(0, 1, 0); }
        void Start() { gameObject.AddComponent<Ambience>(); gameObject.AddComponent<DaySwitch>(); if (!Title.Open) Hud.Banner("Candlepeak"); }
        bool _met; void Update() { if (_met || PlayerController.Instance == null || CameraRig.Instance == null) return; _met = true; HomeScroll.Arrive(); }
        /// <summary>What to do next, in this order: the first quest, a reward that waits here, the way down, something to do in the village, the door.</summary>
        public string Objective => Next(out _);
        /// <summary>Where the gold marker points (null = the player has to search).</summary>
        public Vector3? Goal { get { Next(out var at); return at; } }
        string Next(out Vector3? at)
        {
            at = Spot("crypt");
            const string door = "The door to the Drowned Halls: over the bridge, north"; var log = QuestBook.Log; if (log == null) return door; if (log.CanStart("way_down")) { at = Spot("maren"); return "Speak with Elder Maren by the great candle"; }
            foreach (var n in Npc.All) { var q = log.TurnInAt(n.Id); if (q != null) { at = n.transform.position; return $"Return to {n.DisplayName}: {q.Title}"; } }
            if (log.Get("way_down") != TypeO.Core.QuestState.Done) return door;
            foreach (var q in log.Active) foreach (var o in q.Objectives) if (!o.Complete && Here(o)) { at = Spot(o.Target.StartsWith("gate_") ? o.Target.Substring(5) : o.Target); return o.Need > 1 ? $"{o.Text} ({o.Have}/{o.Need})" : o.Text; }
            return door;
        }
        /// <summary>The place of a person or a gate by its id; nothing for hidden things.</summary>
        static Vector3? Spot(string id) { foreach (var n in Npc.All) if (n.Id == id) return n.transform.position; foreach (var g in WorldGate.All) if (g.Key == id) return g.transform.position; return null; }
        static bool Here(TypeO.Core.Objective o) { if (o.Kind == TypeO.Core.ObjectiveKind.Reach) return o.Target == "village_chest" || o.Target.StartsWith("gate_"); if (o.Kind != TypeO.Core.ObjectiveKind.Talk) return false; foreach (var n in Npc.All) if (n.Id == o.Target) return true; return false; }
        static readonly (Vector3 at, float r, float pitch, float dist, float fov)[] Views = { (Quaternion.Euler(0, 45, 0) * new Vector3(28, 0, 51), 11f, 19f, 1.55f, 44f), (Quaternion.Euler(0, 45, 0) * new Vector3(50, 0, 27), 10f, 37f, 2f, 32f), (Quaternion.Euler(0, 45, 0) * new Vector3(50, 0, 119), 9f, 24f, 1.9f, 42f), (new Vector3(33, 0, 1), 10f, 36f, 1.9f, 27f), Down(0, 70, 11f, 33f, 1.9f, 30f), Down(0, 113, 15f, 27f, 1.8f, 36f), Down(0, 152, 15f, 18f, 2f, 40f), (new Vector3(17, 0, 36), 6f, 26f, 1f, 44f), (new Vector3(-10, 0, 32), 10f, 37f, 2.15f, 27f) };
        /// <summary>A view for a court of the castle, in its own plan (Editor/CastleBuilder.cs): lower and wider, so the great fronts stand in the picture.</summary>
        static (Vector3, float, float, float, float) Down(float u, float s, float r, float pitch, float dist, float fov) => (Quaternion.Euler(0, 45, 0) * new Vector3(15f + u, 0, -s), r, pitch, dist, fov);
        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position; Shader.SetGlobalVector(Hero, new Vector4(p.x, p.y + 1.1f, p.z, 2.7f)); if (Title.Open) { CameraRig.Scenic(13f, 1.5f, 52f); return; } float pitch = 42f, dist = 2.05f, fov = 24f; foreach (var v in Views) { float k = Mathf.SmoothStep(0, 1, 1.6f - (p - v.at).WithY(0).magnitude / v.r); pitch = Mathf.Lerp(pitch, v.pitch, k); dist = Mathf.Lerp(dist, v.dist, k); fov = Mathf.Lerp(fov, v.fov, k); } if (House.Now != null) { pitch = 47f; dist = 1.45f; fov = 24f; } CameraRig.Scenic(pitch, dist, fov);
        }
    }
}
