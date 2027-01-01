using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// Occlusion: darkness in folds and corners, measured by horizon angles (GTAO), written over the picture of Unity's simpler SSAO; from the level High on.
    /// There was a motion blur here too. It is gone (2026-12-30): the way Unity reports for running monsters is far too long, so whole packs were smeared. Made by Picture.cs.
    /// </summary>
    public sealed class Lens : MonoBehaviour
    {
        /// <summary>For before and after pictures.</summary>
        public static bool NoOcclusion; Material _ao; Occlusion _occ;

        void OnEnable() { var sh = Resources.Load<Shader>("Shaders/Lens"); if (sh == null || !sh.isSupported) return; _ao = CoreUtils.CreateEngineMaterial(sh); _occ = new Occlusion { Mat = _ao }; RenderPipelineManager.beginCameraRendering += Begin; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; CoreUtils.Destroy(_ao); }

        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam.cameraType != CameraType.Game || cam != Camera.main) return; var data = cam.GetUniversalAdditionalCameraData(); if (data == null || data.scriptableRenderer == null) return; int level = Settings.Picture;
            if (level > 0 && !NoOcclusion) { _ao.SetVector("_Lens", new Vector4(1.5f, 1.35f, level > 1 ? 3 : 2, 0.5f * Picture.Tall(cam) * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad))); data.scriptableRenderer.EnqueuePass(_occ); }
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
        sealed class Data { public Material Mat; public int Index; public TextureHandle From; }
    }
}
