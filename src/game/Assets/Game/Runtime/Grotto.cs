using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>The cave under the square (Editor/ColosseumBuilder.cs, Cave): a stair goes down beside the great candle. While the hero is below, the world above steps out of the picture; while nobody is there, the cave does.</summary>
    public sealed class Grotto : MonoBehaviour
    {
        public static Grotto Current { get; private set; } public static bool Back; public GameObject Below; public Renderer Lid; public Transform Mark; public Light Mouth; public Bounds Room; public float Deep = -1.5f; public bool Under { get; private set; } readonly List<Renderer> _world = new List<Renderer>(); bool _told;
        void Awake() { Current = this; } void OnDestroy() { if (Current == this) Current = null; } void Start() { Below.SetActive(false); }
        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null || Time.timeSinceLevelLoad < 0.2f) return; if (Back) { Back = false; pc.Teleport(Mark.position); CameraRig.Snap(); }
            var l = transform.InverseTransformPoint(pc.transform.position); bool under = l.y < Deep - (Under ? -0.3f : 0f) && Room.Contains(l); if (under != Under) World(under); if (Mouth != null) Mouth.intensity = 5f + 2f * Mathf.Sin(Time.time * 1.9f) * Mathf.Sin(Time.time * 0.7f);
        }
        void World(bool under)
        {
            Under = under; var cam = Camera.main; var sun = Village.Current != null ? Village.Current.Sun : null; if (sun != null) sun.enabled = !under; Meadow.Off = under; Below.SetActive(under); if (Lid != null) Lid.enabled = !under; if (cam != null) { cam.clearFlags = under ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox; cam.backgroundColor = new Color(0.008f, 0.006f, 0.012f); }
            if (!under) { foreach (var r in _world) if (r != null) r.forceRenderingOff = false; _world.Clear(); return; } if (!_told) { _told = true; Hud.Banner("The Dark Under the Candle"); Sfx.Play("key", transform.position, 0.4f, 0.4f); }
            var hero = PlayerController.Instance.transform; foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (!r.forceRenderingOff && !r.transform.IsChildOf(hero) && !r.transform.IsChildOf(transform) && !(r is ParticleSystemRenderer or TrailRenderer) ) { r.forceRenderingOff = true; _world.Add(r); }
        }
    }
}
