using TypeO.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// The dark look (graphics pass G1): a global post-processing volume built in code, so every scene gets it with no
    /// setup. ACES tonemapping, a desaturated contrasty grade, cool shadows / warm highlights, bloom for fire and magic,
    /// a vignette that frames the hero, light film grain. In the open world the grade and the fog follow the region
    /// (warm Thornwick, cold Frostreach, green Mire, red Ashen Reach) and fade over a few seconds.
    /// </summary>
    public sealed class PostFx : MonoBehaviour
    {
        public static PostFx Instance { get; private set; }
        public static bool Active => Instance != null && Instance._vol != null && Instance._vol.enabled;
        Volume _vol;
        ColorAdjustments _ca; ColorCurves _cu; SplitToning _split; Vignette _vig; Bloom _bloom; ShadowsMidtonesHighlights _smh; LiftGammaGain _lift; static readonly int NNight = Shader.PropertyToID("_NGNight");
        Color _tint = Color.white, _fog;
        bool _world;
        Light _heroLight, _key;
        /// <summary>The village sets its own look every frame (hour and weather): exposure, saturation, colour, glow, and 0..1 how dark it is.</summary>
        public static void Mood(float exposure, float sat, Color filter, float bloom, float dark)
        {
            var i = Instance; if (i == null || i._heroLight == null || i._key == null) return; i._ca.postExposure.value = exposure + Mathf.Lerp(0.35f, 0.05f, dark); i._ca.saturation.value = sat; i._ca.colorFilter.value = filter; i._bloom.intensity.value = bloom; i._bloom.threshold.value = Mathf.Lerp(1.05f, 0.9f, dark); i._heroLight.intensity = Mathf.Lerp(0.5f, 4f, dark); i._heroLight.range = Mathf.Lerp(7f, 10f, dark); i._key.intensity = Mathf.Lerp(0.85f, 0.6f, dark);
        }
        public static bool HeroLight => Instance != null && Instance._heroLight != null;

        /// <summary>A light from behind that only touches characters: it draws a bright line round every head and shoulder, so a pack never melts into the floor.</summary>
        void Rim(Color c, float power)
        {
            var rim = new GameObject("Rim light").AddComponent<Light>(); rim.transform.SetParent(transform, false); rim.transform.rotation = Quaternion.Euler(24f, 205f, 0f); rim.type = LightType.Directional; rim.intensity = power; rim.color = c; rim.shadows = LightShadows.None; rim.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2u;
        }

        struct Look { public Color Tint, Fog; public float Sat, Exposure; public Look(Color t, Color f, float s, float e) { Tint = t; Fog = f; Sat = s; Exposure = e; } }
        static Look For(Region r) => r switch
        {
            Region.Village => new Look(new Color(0.97f, 0.96f, 0.93f), new Color(0.42f, 0.45f, 0.5f), -16f, 0.2f),   // L1: neutral, cool haze (was warm brown)
            Region.Frostreach => new Look(new Color(0.86f, 0.93f, 1f), new Color(0.6f, 0.66f, 0.74f), -24f, 0.15f),
            Region.SunkenMire => new Look(new Color(0.88f, 0.95f, 0.86f), new Color(0.3f, 0.35f, 0.32f), -24f, 0.15f),
            Region.AshenReach => new Look(new Color(1f, 0.87f, 0.8f), new Color(0.34f, 0.25f, 0.22f), -18f, 0.12f),
            _ => new Look(new Color(0.9f, 0.96f, 0.93f), new Color(0.32f, 0.37f, 0.38f), -20f, 0.25f),   // Gloamwood (dense ferns: a bit brighter)
        };

        public static void Ensure()
        {
            if (Instance != null) return;
            new GameObject("PostFx").AddComponent<PostFx>();
        }

        void Awake()
        {
            Instance = this;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            _ca = p.Add<ColorAdjustments>(true);
            _ca.postExposure.Override(0.2f); _ca.contrast.Override(26f); _ca.saturation.Override(-18f); _ca.colorFilter.Override(Color.white);
            _smh = p.Add<ShadowsMidtonesHighlights>(true);
            _lift = p.Add<LiftGammaGain>(true); _lift.lift.Override(new Vector4(1f, 1f, 1f, 0f));   // set each picture: at night the darkest things turn dark blue, not black
            _smh.shadows.Override(new Vector4(0.92f, 0.98f, 1.10f, 0.02f));       // cool shadows, a little open so nothing drowns in black
            _smh.highlights.Override(new Vector4(1.02f, 1.0f, 0.97f, 0f));         // neutral highlights: only fire is warm
            _split = p.Add<SplitToning>(true); _split.shadows.Override(new Color(0.44f, 0.49f, 0.56f)); _split.highlights.Override(new Color(0.52f, 0.50f, 0.485f)); _split.balance.Override(-12f);   // film: blue-violet in the dark, a breath of rose in the light
            Curves(p);
            _bloom = p.Add<Bloom>(true); _bloom.threshold.Override(0.95f); _bloom.intensity.Override(0.7f); _bloom.scatter.Override(0.65f);
            _vig = p.Add<Vignette>(true); _vig.intensity.Override(0.34f); _vig.smoothness.Override(0.45f); _vig.color.Override(new Color(0.015f, 0.015f, 0.05f));
            var grain = p.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.12f);
            var go = new GameObject("Global Volume"); go.transform.SetParent(transform, false);
            _vol = go.AddComponent<Volume>(); _vol.isGlobal = true; _vol.priority = 10f; _vol.sharedProfile = p;
            _fog = RenderSettings.fogColor; gameObject.AddComponent<Atmosphere>();
        }

        /// <summary>Colour by colour: the yellow-orange of stone, wood and dust is calmed and turned a little to rose; cyan, blue, violet and magenta glow a little more; dark parts of the picture carry less yellow, fire stays fire (bright parts are left alone).</summary>
        void Curves(VolumeProfile p)
        {
            TextureCurve Hue(params (float h, float v)[] k) { var ks = new Keyframe[k.Length]; for (int i = 0; i < k.Length; i++) ks[i] = new Keyframe(k[i].h, k[i].v, 0f, 0f); var b = new Vector2(0f, 1f); return new TextureCurve(ks, 0.5f, true, in b); }
            _cu = p.Add<ColorCurves>(true); _cu.hueVsSat.Override(Hue((0f, 0.50f), (0.055f, 0.42f), (0.11f, 0.33f), (0.17f, 0.34f), (0.28f, 0.47f), (0.48f, 0.58f), (0.62f, 0.58f), (0.80f, 0.60f), (0.93f, 0.55f))); _cu.hueVsHue.Override(Hue((0f, 0.5f), (0.06f, 0.492f), (0.13f, 0.488f), (0.24f, 0.51f), (0.5f, 0.5f), (0.8f, 0.5f)));
            var bb = new Vector2(0f, 1f); _cu.satVsSat.Override(new TextureCurve(new[] { new Keyframe(0f, 0.5f, 0f, 0f), new Keyframe(0.5f, 0.5f, 0f, 0f), new Keyframe(1f, 0.44f, 0f, 0f) }, 0.5f, false, in bb));
        }

        void Start() { _world = WorldInfo.Layout != null && FindAnyObjectByType<WorldInfo>() != null; }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null && !data.renderPostProcessing) { data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
            }
            float dark = Village.Current != null ? Shader.GetGlobalFloat(NNight) : 0f; _lift.lift.value = new Vector4(1f - 0.015f * dark, 1f, 1f + 0.03f * dark, 0.0035f * dark);
            var pc = PlayerController.Instance; if (pc == null) return;
            if (Village.Current != null || Fortress.Current != null || Outland.Current != null)
            {
                if (_heroLight == null)
                {   // the mountain: clear warm air, strong colours, soft glow
                    _ca.colorFilter.value = Fortress.Current != null ? new Color(1f, 0.99f, 0.98f) : Color.white; _ca.postExposure.value = Fortress.Current != null ? 0.6f : 0.5f; _ca.contrast.value = 12f; _ca.saturation.value = 2f; _smh.shadows.value = new Vector4(0.97f, 1f, 1.05f, 0.02f); _bloom.threshold.value = 1.05f; _bloom.intensity.value = 0.55f; _vig.intensity.value = 0.28f;
                    _heroLight = new GameObject("Hero light").AddComponent<Light>(); _heroLight.transform.SetParent(pc.transform, false); _heroLight.transform.localPosition = new Vector3(-1.2f, 3.4f, -1.2f); _heroLight.type = LightType.Point; _heroLight.range = 7f; _heroLight.intensity = 1.6f; _heroLight.color = new Color(0.96f, 0.95f, 1f); _heroLight.shadows = LightShadows.None; var key = new GameObject("Character light").AddComponent<Light>(); key.transform.SetParent(transform, false); key.transform.rotation = Quaternion.Euler(32f, 30f, 0f); key.type = LightType.Directional; key.intensity = 1.5f; _key = key; key.color = new Color(0.97f, 0.98f, 1f); key.shadows = LightShadows.None; key.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2u; Rim(new Color(0.75f, 0.88f, 1f), 1.5f);
                }
                return;
            }
            if (!_world)
            {
                // dungeons: a soft warm light rides with the hero (the classic dungeon-crawler light radius)
                if (_heroLight == null)
                {
                    _ca.colorFilter.value = Realm.Now.Grade * new Color(0.95f, 0.98f, 1.03f);                // near neutral: the lights bring the colour (cold moon against warm fire)
                    _smh.shadows.value = new Vector4(0.96f, 1f, 1.06f, 0.02f);
                    _ca.postExposure.value = 0.55f; _ca.contrast.value = 20f; _ca.saturation.value = 6f; if (CameraRig.Instance != null) CameraRig.Instance.Distance = 14.8f;
                    _heroLight = new GameObject("Hero light").AddComponent<Light>(); _heroLight.transform.SetParent(pc.transform, false);
                    _heroLight.transform.localPosition = new Vector3(-1.2f, 4.2f, -1.2f); _heroLight.type = LightType.Point;
                    _heroLight.range = 12f; _heroLight.intensity = 2.6f; _heroLight.color = new Color(0.86f, 0.92f, 1f); _heroLight.shadows = LightShadows.None;
                    // characters only (light layer 2): a cool-white key from the camera side, so fighters read against the dark floor
                    var key = new GameObject("Character light").AddComponent<Light>(); key.transform.SetParent(transform, false);
                    key.transform.rotation = Quaternion.Euler(38f, 20f, 0f); key.type = LightType.Directional; key.intensity = 2.2f; key.color = new Color(0.95f, 0.98f, 1f); key.shadows = LightShadows.None;
                    key.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 2u;
                    Rim(new Color(0.55f, 0.8f, 1f), 3.4f);
                }
                return;
            }
            var look = For(WorldInfo.Layout.RegionAt(pc.transform.position.x, pc.transform.position.z));
            float k = 1f - Mathf.Exp(-0.8f * Time.unscaledDeltaTime);
            _tint = Color.Lerp(_tint, look.Tint, k); _fog = Color.Lerp(_fog, look.Fog, k);
            _ca.colorFilter.value = _tint;
            _ca.saturation.value = Mathf.Lerp(_ca.saturation.value, look.Sat, k);
            _ca.postExposure.value = Mathf.Lerp(_ca.postExposure.value, look.Exposure, k);
            RenderSettings.fogColor = _fog;
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = _fog;
        }
    }
}
