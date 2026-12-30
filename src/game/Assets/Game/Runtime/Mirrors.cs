using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// Planar reflection: a second camera stands under the water (or under wet ground when it rains) and looks up, half as large, without shadows. The shaders Water, River and LitScene read the picture (Shaders/Mirror.hlsl), blurred by the roughness of the surface; alpha = there is a thing here (no thing = the sky, which the shader paints itself).
    /// One plane at a time, the one nearest to the hero; no plane near = no second camera. Level Ultra: every picture, High: every second one, Fast: never. Made by Picture.cs.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public sealed class Mirrors : MonoBehaviour
    {
        public static bool Off; public static float Height { get; private set; } public static bool On { get; private set; }
        static readonly int NTex = Shader.PropertyToID("_NGMirror"), NAt = Shader.PropertyToID("_NGMirrorAt"), NVp = Shader.PropertyToID("_NGMirrorVP"), NWet = Shader.PropertyToID("_NGWet");
        Camera _cam; RenderTexture _rt; float _look, _y, _k; bool _want; readonly List<(MeshRenderer r, Vector3[] v)> _water = new List<(MeshRenderer, Vector3[])>(); float _list; static Shader _sea, _river;

        void OnDisable() { Shader.SetGlobalVector(NAt, Vector4.zero); if (_rt != null) { _rt.Release(); Destroy(_rt); } if (_cam != null) Destroy(_cam.gameObject); On = false; }

        void Find(Vector3 hero)
        {
            // the water of a place is searched when the place opens (now, after 3 and after 10 seconds), never in the middle of a fight
            float open = Time.timeSinceLevelLoad; if (open < _list) { _list = 0f; _water.Clear(); } if (_list == 0f || _list < 3f && open >= 3f || _list < 10f && open >= 10f)
            {
                _list = Mathf.Max(open, 0.01f); _water.Clear(); if (_sea == null) { _sea = Shader.Find("NewGame/Water"); _river = Shader.Find("NewGame/River"); } foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var m = r.sharedMaterial; if (m == null || m.shader != _sea && m.shader != _river) continue; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue; Vector3[] v = null;
                    if (f.sharedMesh.isReadable) { v = f.sharedMesh.vertices; var t = r.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) v[i] = t.MultiplyPoint3x4(v[i]); } _water.Add((r, v));
                }
            }
            float best = 24f * 24f; _want = false; _soon = false; float y = 0; foreach (var (r, v) in _water)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds; var c = b.ClosestPoint(hero); float d = (c - hero).sqrMagnitude; if (d >= best) continue; if (v == null) { best = d; y = b.center.y; _want = true; continue; }
                foreach (var p in v) { float q = (p - hero).sqrMagnitude; if (q < best) { best = q; y = p.y; _want = true; } }
            }
            if (Shader.GetGlobalFloat(NWet) > 0.25f && House.Now == null && !(Grotto.Current != null && Grotto.Current.Under) && (!_want || best > 49f)) { _want = true; y = hero.y; _soon = true; }
            if (_want) { if (_k <= 0.01f || Mathf.Abs(y - _y) < 0.12f) { _y = y; _ground = _soon; } else _swap = true; _next = y; }
        }
        bool _swap, _ground, _soon; float _next; readonly float[] _far = new float[32];

        void LateUpdate()
        {
            var main = Camera.main; var pc = PlayerController.Instance; int level = Settings.Picture; bool may = !Off && level > 0 && main != null && pc != null; if (may && (_look -= Time.unscaledDeltaTime) <= 0f) { _look = 0.3f; Find(pc.transform.position); }
            if (!may) _want = false; _k = Mathf.MoveTowards(_k, _want && !_swap ? 1f : 0f, Time.unscaledDeltaTime * 2.5f); if (_swap && _k <= 0.01f) { _swap = false; _y = _next; _ground = _soon; } On = _k > 0.01f; Height = _y;
            if (!On || main == null) { if (_cam != null) _cam.enabled = false; Shader.SetGlobalVector(NAt, Vector4.zero); return; }
            int h = Mathf.Clamp(Screen.height * (level > 1 ? 5 : 4) / 10, 240, 1080), w = Mathf.RoundToInt(h * main.aspect); if (_rt == null || _rt.height != h || _rt.width != w)
            {
                if (_rt != null) { _rt.Release(); Destroy(_rt); } _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { name = "Mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; if (_cam != null) _cam.targetTexture = _rt;
            }
            if (_cam == null)
            {
                var g = new GameObject("Mirror camera") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform); _cam = g.AddComponent<Camera>(); _cam.targetTexture = _rt; _cam.allowMSAA = false; _cam.useOcclusionCulling = false; var d = g.AddComponent<UniversalAdditionalCameraData>(); d.renderShadows = false; d.renderPostProcessing = false; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off;
                if (UniversalRenderPipeline.asset.rendererDataList.Length > 1) d.SetRenderer(1); _cam.layerCullSpherical = true;
            }
            _cam.enabled = level > 1 || (Time.frameCount & 1) == 0; float k = _k; if (_cam.enabled)
            {
                var t = main.transform; var p = t.position; p.y = 2f * _y - p.y; var f = t.forward; f.y = -f.y; var u = t.up; u.y = -u.y; _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, u)); _cam.fieldOfView = main.fieldOfView * 1.08f; _cam.aspect = main.aspect; _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 200f; _cam.depth = main.depth - 5f; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0f, 0f, 0f, 0f); _cam.cullingMask = main.cullingMask & ~(1 << 5);
                float reach = Mathf.Round((p - pc.transform.position).magnitude + 34f); if (Mathf.Abs(reach - _far[0]) > 1.5f) { for (int i = 0; i < 32; i++) _far[i] = reach; _cam.layerCullDistances = _far; } _cam.ResetProjectionMatrix(); var v = _cam.worldToCameraMatrix; var at = v.MultiplyPoint(new Vector3(0, _y + (_ground ? 0.4f : 0.03f), 0)); var n = v.MultiplyVector(Vector3.up).normalized; _cam.projectionMatrix = _cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(at, n))); Shader.SetGlobalMatrix(NVp, _cam.projectionMatrix * v);
            }
            Shader.SetGlobalTexture(NTex, _rt); Shader.SetGlobalVector(NAt, new Vector4(_y, k, Mathf.Log(h, 2f) - 2f, 0));
        }
    }
}
