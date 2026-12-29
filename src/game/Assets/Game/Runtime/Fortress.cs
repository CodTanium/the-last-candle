using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>Cinderhold, the fortress behind the Gate of Embers. Its guards fight; its lord, a dragon too big for its own cave, only talks.</summary>
    public sealed class Fortress : MonoBehaviour
    {
        public static Fortress Current { get; private set; } public Light Sun; public Transform Dragon; /// <summary>The way up, away from the camera.</summary>
        public Vector3 Up = new Vector3(0.7071f, 0, 0.7071f); float _shadow; UniversalRenderPipelineAsset _rp; RoomZone _room; float _k; static readonly int Hero = Shader.PropertyToID("_NGHero");
        void Awake() { Current = this; Shader.SetGlobalFloat("_NGAsh", 1f); _rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (_rp != null) { _shadow = _rp.shadowDistance; _rp.shadowDistance = 75f; } DynamicGI.UpdateEnvironment(); }
        void OnDestroy() { if (Current == this) { Current = null; Shader.SetGlobalFloat("_NGAsh", 0f); } if (_rp != null && _shadow > 0) _rp.shadowDistance = _shadow; Shader.SetGlobalVector(Hero, Vector4.zero); CameraRig.Scenic(0, 1, 0); }
        void Start() { if (!Title.Open) Hud.Banner("Cinderhold"); }
        bool Met => LootChest.Taken.Contains("dragon_met");
        public string Objective { get { var pc = PlayerController.Instance; if (Met) return "The dragon let you live. A portal by the bridge leads home"; if (pc != null && Dragon != null && (pc.transform.position - Dragon.position).WithY(0).magnitude < 30f) return "Speak with the lord of Cinderhold"; return "Cross the bridge and find the lord of the fortress"; } }
        void Update() { var pc = PlayerController.Instance; if (pc == null) return; foreach (var r in RoomZone.All) if (r != _room && r.Inside(pc.transform.position, -1f)) { _room = r; if (r.Title != "" && Time.timeSinceLevelLoad > 4f) { Hud.Banner(r.Title); Sfx.Play("key", r.transform.position, 0.35f, 0.5f); } } }

        /// <summary>Far view on the bridge, normal in the courts, and low and wide before the dragon, so the face fills the picture.</summary>
        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position; Shader.SetGlobalVector(Hero, new Vector4(p.x, p.y + 1.1f, p.z, 2.7f)); float d = Dragon != null ? (p - Dragon.position).WithY(0).magnitude : 99f; float want = Mathf.InverseLerp(33f, 18f, d); _k = Mathf.MoveTowards(_k, want, Time.deltaTime * 0.7f); float k = Mathf.SmoothStep(0, 1, _k);
            CameraRig.Scenic(Mathf.Lerp(43f, 10f, k), Mathf.Lerp(1.9f, 1.22f, k), Mathf.Lerp(26f, 48f, k));
        }
    }
}
