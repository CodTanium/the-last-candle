using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The hero in the inventory's paper doll (owner 2026-12-03: "make the inventory like this", Diablo-style screenshot).
    /// A small camera in front of the hero renders him, lit by its own soft light, into a RenderTexture that the
    /// inventory draws between the equipment slots. Only renders while the inventory is open (no cost otherwise);
    /// the far clip (4 m) keeps the world behind him out, the dark clear colour matches the panel.
    /// </summary>
    public sealed class HeroPortrait : MonoBehaviour
    {
        static HeroPortrait _inst;
        Camera _cam; Light _light, _fill; RenderTexture _rt;
        public static float Turn;   // the player turns the hero in the inventory
        public static int Frames;   // for the game test

        /// <summary>Render one frame of a body (call from LateUpdate while a window is open, never from OnGUI). Face = head and shoulders.</summary>
        public static void Tick(Transform who, bool face = false)
        {
            if (who == null) return; if (_inst == null) _inst = new GameObject("HeroPortrait").AddComponent<HeroPortrait>(); _was.Clear();
            foreach (var r in who.GetComponentsInChildren<Renderer>()) if (r is SkinnedMeshRenderer || r is MeshRenderer) { _was.Add((r, r.gameObject.layer, r.renderingLayerMask)); r.gameObject.layer = Studio; r.renderingLayerMask = Lamps; }
            _inst.Render(who, face); foreach (var (r, l, m) in _was) { r.gameObject.layer = l; r.renderingLayerMask = m; }
        }
        /// <summary>The face of a giant (dragon, messenger).</summary>
        public static void TickBig(Npc n)
        {
            if (_inst == null) _inst = new GameObject("HeroPortrait").AddComponent<HeroPortrait>(); _was.Clear(); foreach (var r in n.Big.GetComponentsInChildren<Renderer>()) if (r is SkinnedMeshRenderer || r is MeshRenderer) { _was.Add((r, r.gameObject.layer, r.renderingLayerMask)); r.gameObject.layer = Studio; r.renderingLayerMask = Lamps; }
            _inst._big = n; _inst.Render(n.Big, true); _inst._big = null; foreach (var (r, l, m) in _was) { r.gameObject.layer = l; r.renderingLayerMask = m; }
        }
        Npc _big;
        const int Studio = 28; const uint Lamps = 1u << 7;   // only the two lamps of the portrait shine on the body: no blue from a lamp in the street
        static void Only(Light l) { var d = l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(); d.renderingLayers = Lamps; }
         static readonly System.Collections.Generic.List<(Renderer, int, uint)> _was = new System.Collections.Generic.List<(Renderer, int, uint)>();
        /// <summary>The last rendered picture (null before the first Tick).</summary>
        public static Texture Picture => _inst != null ? _inst._rt : null;

        Texture Render(Transform hero, bool face)
        {
            if (_rt == null) { _rt = new RenderTexture(768, 1024, 24) { name = "HeroPortrait", antiAliasing = 4 }; _rt.Create(); }
            if (_cam == null)
            {
                _cam = gameObject.AddComponent<Camera>(); _cam.enabled = false; _cam.cullingMask = 1 << Studio;
                _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.11f, 0.085f, 0.075f, 1f);
                _cam.fieldOfView = 30f; _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 6f; _cam.targetTexture = _rt;
                _light = new GameObject("PortraitLight").AddComponent<Light>(); _light.transform.SetParent(transform, false);
                _light.type = LightType.Point; _light.range = 8f; _light.intensity = 5f; _light.color = new Color(1f, 0.85f, 0.7f); _light.shadows = LightShadows.None;
                _light.transform.localPosition = new Vector3(0.9f, 0.9f, 0.6f); Only(_light);
                _fill = new GameObject("PortraitFill").AddComponent<Light>(); _fill.transform.SetParent(transform, false);   // cool rim from behind-left
                _fill.type = LightType.Point; _fill.range = 7f; _fill.intensity = 3f; _fill.color = new Color(0.6f, 0.7f, 1f); _fill.shadows = LightShadows.None; _fill.transform.localPosition = new Vector3(-1.4f, 1.2f, 4.6f); Only(_fill);
            }
            // in front of the hero, slightly above, looking at the chest
            var fwd = hero.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize(); if (!face) fwd = Quaternion.Euler(0f, Turn, 0f) * fwd;
            var target = hero.position + Vector3.up * (face ? 1.58f * hero.lossyScale.y : 0.98f * hero.lossyScale.y); if (face) { var an = hero.GetComponentInChildren<Animator>(); var b = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null; if (b != null) target.y = b.position.y + 0.09f * b.lossyScale.y; }   // children are smaller if (face) fwd = Quaternion.Euler(0f, 16f, 0f) * fwd;
            if (face) target.y -= 0.13f * hero.lossyScale.y;   // head in the upper half of the frame
            transform.position = target + fwd * (face ? 1.5f : 3.75f) + Vector3.up * (face ? 0.05f : 0.25f);
            transform.rotation = Quaternion.LookRotation(target - transform.position);
            _cam.farClipPlane = 6f; _light.range = 8f; _light.intensity = face ? 5f : 9f; if (_big != null) { transform.position = hero.TransformPoint(_big.FaceFrom); target = hero.TransformPoint(_big.FaceAt); transform.rotation = Quaternion.LookRotation(target - transform.position); float far = (target - transform.position).magnitude; _cam.farClipPlane = far * 2f; _light.range = far * 2f; _light.intensity = 2.2f * far * far * 0.4f; }
            _light.enabled = true; _fill.enabled = true; _cam.Render(); _light.enabled = false; _fill.enabled = false;   // its light only shines for this one render
            Frames++;
            return _rt;
        }

        void OnDestroy() { if (_rt != null) _rt.Release(); }
    }
}
