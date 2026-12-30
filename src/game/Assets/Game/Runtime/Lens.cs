using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// Two passes of the camera. Occlusion: darkness in folds and corners, measured by horizon angles (GTAO), written over the picture of Unity's simpler SSAO; from the level High on.
    /// Motion blur: only things that move over the screen by themselves, so the ground stays sharp while the hero runs. Settings.Blur 0 = off. Made by Picture.cs.
    /// </summary>
    public sealed class Lens : MonoBehaviour
    {
        /// <summary>For before and after pictures.</summary>
        public static bool NoOcclusion, NoBlur, ShowBlur; Material _ao, _mb; Occlusion _occ; Motion _mot; Matrix4x4 _was; int _frame;

        void OnEnable() { var sh = Resources.Load<Shader>("Shaders/Lens"); if (sh == null || !sh.isSupported) return; _ao = CoreUtils.CreateEngineMaterial(sh); _mb = CoreUtils.CreateEngineMaterial(sh); _occ = new Occlusion { Mat = _ao }; _mot = new Motion { Mat = _mb }; RenderPipelineManager.beginCameraRendering += Begin; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; CoreUtils.Destroy(_ao); CoreUtils.Destroy(_mb); }

        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != Camera.main) return; var data = cam.GetUniversalAdditionalCameraData(); if (data == null || data.scriptableRenderer == null) return; int level = Settings.Picture;
            if (level > 0 && !NoOcclusion) { _ao.SetVector("_Lens", new Vector4(1.5f, 1.35f, level > 1 ? 3 : 2, 0.5f * Picture.Tall(cam) * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad))); data.scriptableRenderer.EnqueuePass(_occ); }
            var now = cam.projectionMatrix * cam.worldToCameraMatrix; bool fresh = _frame == Time.frameCount - 1; float dt = Time.unscaledDeltaTime;
            if (fresh && level > 0 && Settings.Blur > 0.02f && !NoBlur && dt > 0.001f && Time.timeScale > 0.01f)
            {
                _mb.SetMatrix("_LensWas", _was); _mb.SetMatrix("_LensNow", now); _mb.SetVector("_LensBlur", new Vector4(Mathf.Clamp(Settings.Blur * (1f / 60f) / dt, 0f, 2f), 0.045f, ShowBlur ? 1f : 0f, 0f)); data.scriptableRenderer.EnqueuePass(_mot);
            }
            _was = now; _frame = Time.frameCount;
        }

        sealed class Occlusion : ScriptableRenderPass
        {
            public Material Mat; public Occlusion() { renderPassEvent = RenderPassEvent.AfterRenderingPrePasses + 2; ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var to = res.ssaoTexture; if (!to.IsValid()) return;
                var d = graph.GetTextureDesc(to); d.name = "Horizon occlusion"; d.width = Mathf.Max(1, d.width / 2); d.height = Mathf.Max(1, d.height / 2); d.filterMode = FilterMode.Point; d.clearBuffer = false; var half = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Data>("Occlusion", out var x)) { x.Mat = Mat; x.Index = 0; b.UseTexture(res.cameraDepthTexture); if (res.cameraNormalsTexture.IsValid()) b.UseTexture(res.cameraNormalsTexture); b.SetRenderAttachment(half, 0, AccessFlags.WriteAll); b.SetRenderFunc(static (Data q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, new Vector4(1, 1, 0, 0), q.Mat, q.Index)); }
                using (var b = graph.AddRasterRenderPass<Data>("Occlusion smooth", out var x)) { x.Mat = Mat; x.Index = 1; x.From = half; b.UseTexture(half); b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(to, 0, AccessFlags.WriteAll); b.SetRenderFunc(static (Data q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.From, new Vector4(1, 1, 0, 0), q.Mat, q.Index)); }
            }
        }
        sealed class Motion : ScriptableRenderPass
        {
            static readonly int Mv = Shader.PropertyToID("_LensMotion"); public Material Mat; public Motion() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; requiresIntermediateTexture = true; ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Motion); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); if (res.isActiveTargetBackBuffer || !res.motionVectorColor.IsValid()) return; var from = res.activeColorTexture; var d = graph.GetTextureDesc(from); d.name = "Motion blur"; d.msaaSamples = MSAASamples.None; d.bindTextureMS = false; d.depthBufferBits = 0; d.clearBuffer = false; d.filterMode = FilterMode.Bilinear; var to = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Data>("Motion blur", out var x)) { x.Mat = Mat; x.Index = 2; x.From = from; x.Way = res.motionVectorColor; b.UseTexture(from); b.UseTexture(res.motionVectorColor); b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(to, 0, AccessFlags.WriteAll); b.SetRenderFunc(static (Data q, RasterGraphContext c) => { q.Mat.SetTexture(Mv, q.Way); Blitter.BlitTexture(c.cmd, q.From, new Vector4(1, 1, 0, 0), q.Mat, q.Index); }); }
                res.cameraColor = to;
            }
        }
        sealed class Data { public Material Mat; public int Index; public TextureHandle From, Way; }
    }
}
