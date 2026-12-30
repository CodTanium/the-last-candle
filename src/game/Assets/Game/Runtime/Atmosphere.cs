using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// The air you can see: fog that lies on the ground and drifts with the wind, light of the sun and of the fires in it, and rain or snow in four layers of depth.
    /// Every place has its own air (village by hour and weather, Cinderhold, each realm of the dungeon). The slider "Weather" in the pause menu sets the amount; 0 = off.
    /// Drawn by Resources/Shaders/Atmosphere.shader for the game camera only (not the map, not the portrait). Added by PostFx.
    /// </summary>
    public sealed class Atmosphere : MonoBehaviour
    {
        public static Atmosphere Instance { get; private set; } public static bool Off;   // Off: for before / after pictures
        /// <summary>For the tests: fog at the ground now, lamps that glow in it.</summary>
        public void Jump() => _set = false; public float Density => _now.Fog; public int Lamps { get; private set; }
        struct Air { public float Fog, Fall, Noise, Haze, Beam, Lamp; public Color Tint; }
        Air _now; bool _set; Pass _pass; Material _mat; Vector2 _blown; float _look, _ground; readonly List<Light> _lights = new List<Light>(); readonly Vector4[] _at = new Vector4[16], _color = new Vector4[16];
        static Texture2D _noise;
        static readonly int NFog = Shader.PropertyToID("_AirFog"), NColor = Shader.PropertyToID("_AirColor"), NSun = Shader.PropertyToID("_AirSun"), NWind = Shader.PropertyToID("_AirWind"), NHero = Shader.PropertyToID("_AirHero"), NFall = Shader.PropertyToID("_AirFall"), NFallColor = Shader.PropertyToID("_AirFallColor"), NAt = Shader.PropertyToID("_AirLampAt"), NLamp = Shader.PropertyToID("_AirLampColor"), NCount = Shader.PropertyToID("_AirLamps"), NNoise = Shader.PropertyToID("_AirNoise");

        void OnEnable()
        {
            Instance = this; var sh = Resources.Load<Shader>("Shaders/Atmosphere"); if (sh == null || !sh.isSupported) { enabled = false; return; }
            _mat = CoreUtils.CreateEngineMaterial(sh); _mat.SetTexture(NNoise, Noise()); _pass = new Pass { Mat = _mat }; RenderPipelineManager.beginCameraRendering += Begin;
        }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; CoreUtils.Destroy(_mat); _mat = null; if (Instance == this) Instance = null; }

        void Begin(ScriptableRenderContext ctx, Camera cam)
        {
            if (Off || !_set || _mat == null || cam.cameraType != CameraType.Game || cam != Camera.main) return; if (_now.Fog < 0.0005f && Lamps == 0 && _mat.GetVector(NFall).x + _mat.GetVector(NFall).y < 0.003f) return;
            var data = cam.GetUniversalAdditionalCameraData(); if (data != null && data.scriptableRenderer != null) data.scriptableRenderer.EnqueuePass(_pass);
        }

        /// <summary>The air of this place and hour.</summary>
        static Air Here()
        {
            if (Village.Current != null || Outland.Jungle)
            {
                var a = Ambience.Current; if (a == null) return default; float h = Ambience.Hour, dawn = Mathf.Clamp01(1f - Mathf.Abs(h - 6f) / 1.8f), dusk = Mathf.Clamp01(1f - Mathf.Abs(h - 18.8f) / 1.8f); float rain = a.Raindrops, mist = a.Misty, snow = a.Snowfall;
                return new Air { Fog = 0.014f + 0.05f * dawn + 0.03f * dusk + 0.028f * a.Night + 0.065f * mist + 0.055f * rain + 0.05f * snow, Fall = Mathf.Lerp(0.42f, 0.24f, mist), Noise = Mathf.Lerp(1f, 0.72f, mist), Haze = 0.0008f + 0.0055f * mist + 0.004f * rain + 0.004f * snow, Beam = Mathf.Lerp(1f, 1.6f, dawn + dusk), Lamp = 0.003f + 0.004f * a.Night + 0.007f * mist + 0.004f * rain + 0.003f * snow, Tint = Color.Lerp(RenderSettings.ambientSkyColor, RenderSettings.fogColor, 0.55f) * Mathf.Lerp(0.95f, 1.25f, Mathf.Max(mist, snow)) };
            }
            if (Outland.Games) return new Air { Fog = 0.020f + 0.050f * Weather.Gust, Fall = 0.30f, Noise = 1f, Haze = 0.0010f + 0.0030f * Weather.Gust, Beam = 0.5f, Lamp = 0.005f, Tint = new Color(0.115f, 0.082f, 0.075f) };
            if (Outland.Wreck) return new Air { Fog = 0.034f, Fall = 0.5f, Noise = 1f, Haze = 0.0009f, Beam = 0.6f, Lamp = 0.006f, Tint = new Color(0.010f, 0.026f, 0.028f) };
            if (Fortress.Current != null) return new Air { Fog = 0.036f, Fall = 0.38f, Noise = 1f, Haze = 0.0008f, Beam = 0.6f, Lamp = 0.005f, Tint = new Color(0.085f, 0.075f, 0.085f) };
            if (WorldInfo.Layout != null) return default;
            var r = Realm.Now; bool plain = r.Key == ""; return new Air { Fog = r.Key switch { "frost" => 0.11f, "elder" => 0.12f, "rift" => 0.1f, "brass" => 0.09f, _ => 0.085f }, Fall = r.Key == "brass" ? 0.6f : 0.95f, Noise = 1f, Haze = 0.0012f, Beam = 0.6f, Lamp = 0.006f, Tint = plain ? new Color(0.055f, 0.065f, 0.075f) : r.Sky * 0.13f + r.Fog * 0.5f };
        }

        void LateUpdate()
        {
            var pc = PlayerController.Instance; if (pc == null || _mat == null) return; float dt = Time.deltaTime, amount = Settings.WeatherAmount; var want = Here(); bool cave = Grotto.Current != null && Grotto.Current.Under; if (cave) { want.Fog = 0.012f; want.Haze = 0f; want.Beam = 0f; want.Tint = new Color(0.03f, 0.015f, 0.05f); } if (House.Now != null) { want.Fog *= 0.08f; want.Haze *= 0.2f; want.Lamp *= 0.35f; }
            var p = pc.transform.position; float k = _set ? 1f - Mathf.Exp(-1.6f * dt) : 1f; if (!_set) _ground = p.y; _set = true; _ground = Mathf.Lerp(_ground, p.y, 1f - Mathf.Exp(-2.5f * dt));
            float L(float a, float b) => Mathf.Lerp(a, b, k); _now = new Air { Fog = L(_now.Fog, want.Fog), Fall = L(_now.Fall, want.Fall), Noise = L(_now.Noise, want.Noise), Haze = L(_now.Haze, want.Haze), Beam = L(_now.Beam, want.Beam), Lamp = L(_now.Lamp, want.Lamp), Tint = Color.Lerp(_now.Tint, want.Tint, k) };
            var amb = Ambience.Current; float rain = amb != null ? amb.Raindrops : 0f, snow = amb != null ? amb.Snowfall : 0f, gale = Ambience.Now == Ambience.Sky.Storm && amb != null ? 1f : 0f; bool roof = House.Now != null || cave; _blown += new Vector2(0.55f, 0.32f) * (0.7f + 1.6f * rain + 1.2f * gale + 0.8f * snow) * dt; if (_blown.sqrMagnitude > 1e6f) _blown = Vector2.zero;
            _mat.SetVector(NFog, new Vector4(_now.Fog * amount, _now.Fall, _ground, _now.Noise)); _mat.SetVector(NColor, new Vector4(_now.Tint.r, _now.Tint.g, _now.Tint.b, _now.Haze * amount));
            var sun = RenderSettings.sun; if (Village.Current != null) sun = Village.Current.Sun; else if (Fortress.Current != null) sun = Fortress.Current.Sun; else if (Outland.Current != null) sun = Outland.Current.Sun; var s = sun != null && sun.isActiveAndEnabled ? sun.color * sun.intensity * 0.16f * _now.Beam : Color.black; _mat.SetVector(NSun, new Vector4(s.r, s.g, s.b, 3f));
            _mat.SetVector(NWind, new Vector4(_blown.x, _blown.y, Mathf.Repeat(Time.time, 600f), 0.07f + 0.16f * gale)); _mat.SetVector(NHero, new Vector4(p.x, p.y, p.z, 3.4f));
            _mat.SetVector(NFall, roof ? Vector4.zero : new Vector4(Mathf.Clamp01(rain * 1.25f) * Mathf.Min(1.4f, amount), snow * Mathf.Min(1.4f, amount), Mathf.Lerp(0.55f, 0.8f, snow), Mathf.Lerp(0.55f, 0.85f, gale))); var c = RenderSettings.ambientSkyColor * 1.5f + s * 1.2f + new Color(0.05f, 0.06f, 0.08f); if (snow > rain) c = c * 1.5f + new Color(0.12f, 0.13f, 0.15f); _mat.SetVector(NFallColor, c);
            Glow(p, amount);
        }

        /// <summary>The sixteen nearest lamps, fires and portals light the air around them.</summary>
        void Glow(Vector3 p, float amount)
        {
            if ((_look -= Time.deltaTime) <= 0f)
            {
                _look = 0.6f; _lights.Clear(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Point && l.range > 2.4f && l.name != "Hero light" && (l.transform.position - p).sqrMagnitude < 1600f) _lights.Add(l);
                _lights.Sort((a, b) => (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude));
            }
            int n = 0; foreach (var l in _lights) { if (n >= 16) break; if (l == null || !l.isActiveAndEnabled || l.intensity < 0.05f) continue; var q = l.transform.position; float far = Mathf.InverseLerp(34f, 20f, (q - p).magnitude); if (far <= 0f) continue; var c = l.color * Mathf.Min(l.intensity, 14f) * _now.Lamp * far * amount; _at[n] = new Vector4(q.x, q.y, q.z, Mathf.Min(l.range * 0.75f, 7f)); _color[n] = c; n++; }
            Lamps = n; _mat.SetInt(NCount, n); _mat.SetVectorArray(NAt, _at); _mat.SetVectorArray(NLamp, _color);
        }

        /// <summary>Soft noise that repeats without a seam, made in code (r coarse, g another cut).</summary>
        static Texture2D Noise()
        {
            if (_noise != null) return _noise; const int N = 128; _noise = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Air noise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear }; var rng = new System.Random(7); var px = new Color[N * N];
            float[] Layer(int cells) { var g = new float[cells * cells]; for (int i = 0; i < g.Length; i++) g[i] = (float)rng.NextDouble(); var o = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = (float)x / N * cells, v = (float)y / N * cells; int x0 = (int)u, y0 = (int)v, x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells; float a = Mathf.SmoothStep(0, 1, u - x0), b = Mathf.SmoothStep(0, 1, v - y0); o[y * N + x] = Mathf.Lerp(Mathf.Lerp(g[y0 * cells + x0], g[y0 * cells + x1], a), Mathf.Lerp(g[y1 * cells + x0], g[y1 * cells + x1], a), b); } return o; }
            float[] Mix() { var a = Layer(5); var b = Layer(11); var c = Layer(23); var o = new float[N * N]; for (int i = 0; i < o.Length; i++) o[i] = a[i] * 0.55f + b[i] * 0.3f + c[i] * 0.15f; return o; } var r = Mix(); var gg = Mix(); for (int i = 0; i < px.Length; i++) px[i] = new Color(r[i], gg[i], 0f, 1f); _noise.SetPixels(px); _noise.Apply(true, true); return _noise;
        }

        sealed class Pass : ScriptableRenderPass
        {
            public Material Mat;
            public Pass() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; ConfigureInput(ScriptableRenderPassInput.Depth); }
            sealed class Data { public Material Mat; public TextureHandle Fog; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); if (res.isActiveTargetBackBuffer || !res.activeColorTexture.IsValid()) return;
                var d = graph.GetTextureDesc(res.activeColorTexture); d.name = "Air (half)"; d.width = Mathf.Max(1, d.width / 2); d.height = Mathf.Max(1, d.height / 2); d.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat; d.depthBufferBits = 0; d.msaaSamples = MSAASamples.None; d.clearBuffer = false; d.filterMode = FilterMode.Bilinear; d.bindTextureMS = false; var half = graph.CreateTexture(d);
                using (var b = graph.AddRasterRenderPass<Data>("Atmosphere fog", out var data))
                { data.Mat = Mat; data.Fog = TextureHandle.nullHandle; b.UseAllGlobalTextures(true); if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture); if (res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.SetRenderAttachment(half, 0, AccessFlags.WriteAll); b.SetRenderFunc(static (Data x, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, new Vector4(1, 1, 0, 0), x.Mat, 0)); }
                using (var b = graph.AddRasterRenderPass<Data>("Atmosphere over the picture", out var data))
                { data.Mat = Mat; data.Fog = half; b.UseAllGlobalTextures(true); b.UseTexture(half); if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture); b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite); b.SetRenderFunc(static (Data x, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, x.Fog, new Vector4(1, 1, 0, 0), x.Mat, 1)); }
            }
        }
    }
}
