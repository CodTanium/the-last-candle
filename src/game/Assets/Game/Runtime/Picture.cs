using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// How clean the picture is. The world is drawn larger than the screen and made smaller again (render scale), every edge is sampled more than once (MSAA), SMAA smooths what is left, and a last pass sharpens.
    /// Three levels, chosen from the graphics card at the first start; the player changes them under Settings, Screen.
    /// </summary>
    public sealed class Picture : MonoBehaviour
    {
        public static readonly string[] Names = { "Fast", "High", "Ultra" };
        static Picture _i; static UniversalRenderPipelineAsset _own; Pass _pass; Material _mat;
        /// <summary>What a card with this much memory (MB) can do well at 1920 x 1080.</summary>
        public static int Best => SystemInfo.graphicsMemorySize >= 7000 ? 2 : SystemInfo.graphicsMemorySize >= 3500 ? 1 : 0;
        /// <summary>1 on a 4K screen, up to 1.5 at 1080p: more pixels than 2880 x 1620 bring nothing the eye sees.</summary>
        public static float Scale(int level, int height) => level <= 0 ? 1f : Mathf.Clamp(1620f / Mathf.Max(480, height), 1f, level == 1 ? 1.25f : 1.5f);

        /// <summary>Height of the picture the world is drawn in.</summary>
        public static float Tall(Camera c) => c.pixelHeight * (_own != null ? _own.renderScale : 1f);

        public static void Set(int level)
        {
            if (_i == null) { var g = new GameObject("Picture"); DontDestroyOnLoad(g); _i = g.AddComponent<Picture>(); g.AddComponent<Lens>(); g.AddComponent<Mirrors>(); }
            if (_own == null) { if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset a) return; _own = Instantiate(a); _own.name = a.name + " (player)"; QualitySettings.renderPipeline = _own; }   // a copy: the settings of a player never change the project
            _own.msaaSampleCount = level >= 2 ? 4 : level == 1 ? 2 : 1; _own.renderScale = Scale(level, Screen.height); _own.mainLightShadowmapResolution = level >= 2 ? 4096 : 2048; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }
        // ------------------------------------------------------------------ holds the speed: the world is drawn a little smaller while a place is heavy, and larger again when there is room
        const float Slow = 12.5f, Room = 10.5f; int _tall; float _gpu, _wait; readonly FrameTiming[] _ft = new FrameTiming[1];
        /// <summary>Milliseconds the graphics card needs for one picture (smoothed). 0 = the card does not tell.</summary>
        public static float Card => _i == null ? 0f : _i._gpu;
        void Update()
        {
            if (_own == null) return; float most = Scale(Settings.Picture, Screen.height); if (Screen.height != _tall) { _tall = Screen.height; _own.renderScale = most; _wait = 3f; }
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, _ft) == 0) return; float ms = (float)_ft[0].gpuFrameTime; if (ms <= 0f || ms > 200f) return;
            _gpu = _gpu <= 0f ? ms : Mathf.Lerp(_gpu, ms, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime)); if ((_wait -= Time.unscaledDeltaTime) > 0f) return; float now = _own.renderScale;
            if (_gpu > Slow && now > 1f) { _own.renderScale = Mathf.Max(1f, Mathf.Floor(now * Mathf.Sqrt(Slow / _gpu) * 16f) / 16f); _wait = 1.2f; }
            else if (_gpu > Slow && _own.msaaSampleCount > 2) { _own.msaaSampleCount = 2; _wait = 2f; }   // comes back with the next choice in the settings or the next start
            else if (now < most) { float up = Mathf.Min(most, now + 0.125f); if (_gpu * up * up / (now * now) < Room) { _own.renderScale = up; _wait = 4f; } }
        }

        void OnEnable() { var sh = Resources.Load<Shader>("Shaders/Sharpen"); if (sh == null || !sh.isSupported) return; _mat = CoreUtils.CreateEngineMaterial(sh); _pass = new Pass { Mat = _mat }; RenderPipelineManager.beginCameraRendering += Begin; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; CoreUtils.Destroy(_mat); if (_i == this) _i = null; }
#if UNITY_EDITOR
        void OnDestroy() { if (_own != null) { QualitySettings.renderPipeline = UnityEditor.AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); Destroy(_own); _own = null; } }
#endif
        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (Settings.Sharp < 0.01f || cam.cameraType != CameraType.Game || cam != Camera.main) return; _mat.SetVector("_Sharp", new Vector4(Settings.Sharp, _own != null ? Mathf.Max(1f, _own.renderScale) : 1f));
            var data = cam.GetUniversalAdditionalCameraData(); if (data != null && data.scriptableRenderer != null) data.scriptableRenderer.EnqueuePass(_pass);
        }

        sealed class Pass : ScriptableRenderPass
        {
            public Material Mat; sealed class Data { public Material Mat; public TextureHandle From; }
            public Pass() { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing; requiresIntermediateTexture = true; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); if (res.isActiveTargetBackBuffer || !res.activeColorTexture.IsValid()) return; var from = res.activeColorTexture;
                var d = graph.GetTextureDesc(from); d.name = "Sharp picture"; d.msaaSamples = MSAASamples.None; d.bindTextureMS = false; d.depthBufferBits = 0; d.clearBuffer = false; d.filterMode = FilterMode.Bilinear; var to = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Data>("Sharpen", out var data)) { data.Mat = Mat; data.From = from; b.UseTexture(from); b.SetRenderAttachment(to, 0, AccessFlags.WriteAll); b.SetRenderFunc(static (Data x, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, x.From, new Vector4(1, 1, 0, 0), x.Mat, 0)); }
                res.cameraColor = to;
            }
        }
    }
}
