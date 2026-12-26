using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>
    /// The air of the village: the hour (day, sunset, neon night, dawn), the weather (clear, mist, rain, storm, snow) and everything that glows in the dark.
    /// Added by Village. Shaders read _NGNight, _NGWet, _NGRain and _NGSnow (Scenery.hlsl, Sky, Neon). The slider "Weather" in the pause menu sets the amount.
    /// </summary>
    public sealed class Ambience : MonoBehaviour
    {
        public enum Sky { Clear, Mist, Rain, Storm, Snow }
        public static Ambience Current { get; private set; }
        /// <summary>0..24. Kept while the hero is in the dungeon. A whole day lasts DayMinutes.</summary>
        public static float Hour = 18.1f; public const float DayMinutes = 12f;
        public static Sky Now { get; private set; } = Sky.Clear;
        /// <summary>Tests and pictures: hour and weather stand still.</summary>
        public static bool Frozen;
        public static int Signs, Crystals, Flashes;
        public float Night { get; private set; } public float Wet { get; private set; } public float Snow { get; private set; }

        static readonly int NNight = Shader.PropertyToID("_NGNight"), NWet = Shader.PropertyToID("_NGWet"), NRain = Shader.PropertyToID("_NGRain"), NSnow = Shader.PropertyToID("_NGSnow");
        static float _left = 50f; static bool _first = true;
        struct Mood { public Color Sun, Sky, Side, Ground, Fog, Top, Mid, Rim, Disc, Cloud, Shade; public float Power; }
        Mood _day; Light _sun, _flash; Quaternion _sunAt; Material _sky; float _cover, _dull, _rain, _mist, _snowing, _bolt = 6f, _flashT = 9f, _thunder = -1f, _fogFar, _mirror; Transform _stuff;
        ParticleSystem _flies, _low, _drops; readonly List<(Flame f, float i)> _lamps = new List<(Flame, float)>(); readonly List<(Light l, float i)> _glow = new List<(Light, float)>(); readonly List<(Transform t, float y)> _bob = new List<(Transform, float)>();

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static readonly Mood Dusk = new Mood { Sun = C(1f, 0.52f, 0.26f), Power = 1.9f, Sky = C(0.42f, 0.38f, 0.62f), Side = C(0.5f, 0.35f, 0.38f), Ground = C(0.22f, 0.17f, 0.17f), Fog = C(0.74f, 0.47f, 0.46f), Top = C(0.1f, 0.14f, 0.42f), Mid = C(0.66f, 0.36f, 0.52f), Rim = C(1f, 0.5f, 0.24f), Disc = C(1f, 0.6f, 0.3f), Cloud = C(1f, 0.66f, 0.55f), Shade = C(0.42f, 0.3f, 0.5f) };
        static readonly Mood Dark = new Mood { Sun = C(0.5f, 0.66f, 1f), Power = 0.75f, Sky = C(0.15f, 0.2f, 0.42f), Side = C(0.13f, 0.14f, 0.3f), Ground = C(0.08f, 0.07f, 0.14f), Fog = C(0.07f, 0.09f, 0.2f), Top = C(0.008f, 0.014f, 0.06f), Mid = C(0.03f, 0.05f, 0.17f), Rim = C(0.17f, 0.1f, 0.34f), Disc = C(0.6f, 0.75f, 1f), Cloud = C(0.16f, 0.17f, 0.32f), Shade = C(0.05f, 0.05f, 0.13f) };

        public static void Set(float hour, Sky sky, bool freeze) { Hour = hour; Now = sky; Frozen = freeze; if (Current != null) Current.Jump(); }
        void Jump() { _rain = Raining; _mist = Now == Sky.Mist ? 1f : 0f; _snowing = Now == Sky.Snow ? 1f : 0f; _dull = Dull; Wet = _rain; Snow = _snowing; }
        /// <summary>How hard it rains, 0..1.</summary>
        public static float Force => Current != null ? Mathf.Max(0.35f, Current._rain) : 1f;
        static float Raining => Now == Sky.Storm ? 1f : Now == Sky.Rain ? 0.65f : 0f; static float Dull => Now == Sky.Storm ? 1f : Now == Sky.Rain ? 0.7f : Now == Sky.Snow ? 0.55f : Now == Sky.Mist ? 0.45f : 0f;
        /// <summary>What Weather has to let fall here.</summary>
        public static Weather.Kind Falls => Now == Sky.Rain || Now == Sky.Storm ? Weather.Kind.Rain : Now == Sky.Snow ? Weather.Kind.Snow : Weather.Kind.Clear;

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; foreach (var n in new[] { NNight, NWet, NRain, NSnow }) Shader.SetGlobalFloat(n, 0f); }

        void Start()
        {
            _sun = Village.Current.Sun; _sunAt = _sun.transform.rotation; _sky = new Material(RenderSettings.skybox); RenderSettings.skybox = _sky; _cover = _sky.GetFloat("_Cover"); _fogFar = RenderSettings.fogEndDistance; _mirror = RenderSettings.reflectionIntensity;
            _day = new Mood { Sun = _sun.color, Power = _sun.intensity, Sky = RenderSettings.ambientSkyColor, Side = RenderSettings.ambientEquatorColor, Ground = RenderSettings.ambientGroundColor, Fog = RenderSettings.fogColor, Top = _sky.GetColor("_Top"), Mid = _sky.GetColor("_Mid"), Rim = _sky.GetColor("_Rim"), Disc = _sky.GetColor("_Sun"), Cloud = _sky.GetColor("_Cloud"), Shade = _sky.GetColor("_Shade") };
            foreach (var f in FindObjectsByType<Flame>(FindObjectsSortMode.None)) _lamps.Add((f, f.Intensity));
            _stuff = new GameObject("Neon").transform; _stuff.SetParent(transform, false); if (GetComponent<Weather>() == null) gameObject.AddComponent<Weather>().FadeSeconds = 6f;
            _flash = new GameObject("Lightning").AddComponent<Light>(); _flash.transform.SetParent(transform, false); _flash.transform.rotation = Quaternion.Euler(55f, 250f, 0f); _flash.type = LightType.Directional; _flash.color = C(0.75f, 0.82f, 1f); _flash.intensity = 0f; _flash.shadows = LightShadows.None;
            _flies = Dust("Fireflies", 6f, 0.05f, 0.13f, new Color(0.55f, 1f, 0.6f, 1f), new Vector3(46f, 2.4f, 46f), null, 1.1f, 260); _low = Dust("Low mist", 13f, 5f, 10f, new Color(0.8f, 0.86f, 1f, 0.15f), new Vector3(56f, 0.6f, 56f), Resources.Load<Material>("Materials/FxPuff"), 0.25f, 160); _drops = Dust("Splashes", 0.22f, 0.05f, 0.14f, new Color(0.75f, 0.85f, 1f, 0.6f), new Vector3(34f, 0f, 34f), null, 0f, 400);
            Neon(); Jump();
        }

        ParticleSystem Dust(string name, float life, float s0, float s1, Color c, Vector3 box, Material mat, float wander, int max)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); m.startSpeed = 0f; m.maxParticles = max; m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.simulationSpace = ParticleSystemSimulationSpace.World; var e = ps.emission; e.rateOverTime = 0f; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            if (wander > 0f) { var n = ps.noise; n.enabled = true; n.strength = wander; n.frequency = 0.25f; } var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.7f, 0.65f), new GradientAlphaKey(0f, 1f) }); col.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = mat != null ? mat : Weather.SoftMaterial(c); ps.Play(); return ps;
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || _sky == null) return; float dt = Time.deltaTime, amount = Settings.WeatherAmount;
            if (!Frozen) { Hour = Mathf.Repeat(Hour + dt * 24f / (DayMinutes * 60f), 24f); if ((_left -= dt) <= 0f) Next(); }
            _rain = Mathf.MoveTowards(_rain, Raining, dt / 7f); _mist = Mathf.MoveTowards(_mist, Now == Sky.Mist ? 1f : 0f, dt / 9f); _snowing = Mathf.MoveTowards(_snowing, Now == Sky.Snow ? 1f : 0f, dt / 7f); _dull = Mathf.MoveTowards(_dull, Dull, dt / 9f); Wet = Mathf.MoveTowards(Wet, _rain > 0.3f ? 1f : 0f, dt * (_rain > 0.3f ? 0.07f : 0.018f)); Snow = Mathf.MoveTowards(Snow, _snowing > 0.5f ? 1f : 0f, dt * (_snowing > 0.5f ? 0.045f : 0.03f));

            // the hour: how much night, how much sunset; the rest is day
            float h = Hour; Night = h > 12f ? Mathf.SmoothStep(0f, 1f, (h - 18.6f) / 1.6f) : 1f - Mathf.SmoothStep(0f, 1f, (h - 4.6f) / 1.5f); float dusk = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(h - (h > 12f ? 18.6f : 6.1f)) / 1.7f) * (1f - Night * 0.75f), dull = _dull * Mathf.Min(1f, amount);
            Color M(Color day, Color set, Color dark) => Color.Lerp(Color.Lerp(day, set, dusk), dark, Night); Color Gray(Color c, float k) { float v = c.r * 0.3f + c.g * 0.55f + c.b * 0.15f; return Color.Lerp(c, new Color(v * 0.88f, v * 0.95f, v * 1.08f, c.a), k); }
            bool moon = Night > 0.5f; _sun.transform.rotation = moon ? Quaternion.Euler(48f, 158f, 0f) : Quaternion.Slerp(_sunAt, Quaternion.Euler(15f, h > 12f ? 96f : 130f, 0f), dusk); _sun.color = moon ? Dark.Sun : Color.Lerp(_day.Sun, Dusk.Sun, dusk); _sun.intensity = (moon ? Dark.Power : Mathf.Lerp(_day.Power, Dusk.Power, dusk)) * Mathf.Clamp01(Mathf.Abs(Night - 0.5f) * 3f) * (1f - 0.72f * dull);
            float flash = Lightning(pc, dt, amount); var white = C(0.55f, 0.62f, 0.85f) * flash; float dim = 1f - 0.28f * dull; RenderSettings.ambientSkyColor = Gray(M(_day.Sky, Dusk.Sky, Dark.Sky), dull * 0.7f) * dim + white; RenderSettings.ambientEquatorColor = Gray(M(_day.Side, Dusk.Side, Dark.Side), dull * 0.7f) * dim + white * 0.7f; RenderSettings.ambientGroundColor = M(_day.Ground, Dusk.Ground, Dark.Ground) * dim;
            var fog = Gray(M(_day.Fog, Dusk.Fog, Dark.Fog), dull * 0.8f) * (1f - 0.35f * dull) + white * 0.3f; RenderSettings.fogColor = fog; float thick = Mathf.Clamp01(_mist + _rain * 0.45f + _snowing * 0.5f) * Mathf.Min(1f, amount); float veil = _mist * Mathf.Min(1f, amount); RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(45f, 14f, thick), 9f, veil); RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(_fogFar, 95f, Mathf.Sqrt(thick)), 58f, veil); RenderSettings.reflectionIntensity = Mathf.Lerp(_mirror, 0.16f, Night) * (1f - 0.4f * dull);
            _sky.SetColor("_Top", Gray(M(_day.Top, Dusk.Top, Dark.Top), dull) * dim); _sky.SetColor("_Mid", Gray(M(_day.Mid, Dusk.Mid, Dark.Mid), dull) * dim); _sky.SetColor("_Rim", Color.Lerp(M(_day.Rim, Dusk.Rim, Dark.Rim), fog, dull)); _sky.SetColor("_Sun", M(_day.Disc, Dusk.Disc, Dark.Disc) * (1f - 0.85f * dull)); _sky.SetColor("_Cloud", Gray(M(_day.Cloud, Dusk.Cloud, Dark.Cloud), dull) * (1f - 0.4f * dull) + white); _sky.SetColor("_Shade", Gray(M(_day.Shade, Dusk.Shade, Dark.Shade), dull) * (1f - 0.45f * dull)); _sky.SetFloat("_Cover", Mathf.Lerp(_cover, 0.12f, dull));

            // neon also wakes under dark clouds
            float neon = Mathf.Clamp01(Night + dusk * 0.45f + dull * 0.35f); Shader.SetGlobalFloat(NNight, Night * (1f - 0.8f * dull)); Shader.SetGlobalFloat("_NGNeon", neon); Shader.SetGlobalFloat(NWet, Wet * Mathf.Min(1f, amount)); Shader.SetGlobalFloat(NRain, _rain * Mathf.Min(1f, amount)); Shader.SetGlobalFloat(NSnow, Snow * Mathf.Min(1f, amount));
            foreach (var (f, i) in _lamps) if (f != null) f.Intensity = i * Mathf.Lerp(0.8f, 1.9f, neon); foreach (var (l, i) in _glow) l.intensity = i * neon * (0.92f + 0.08f * Mathf.Sin(Time.time * 2.3f + l.transform.position.x)); foreach (var (t, y) in _bob) { var q = t.position; q.y = y + 0.07f * Mathf.Sin(Time.time * 1.4f + q.x); t.position = q; }
            PostFx.Mood(Mathf.Lerp(0.35f, 0.62f, Night) - 0.05f * dull, Mathf.Lerp(14f, 20f, Night) - 16f * dull, Color.Lerp(new Color(1f, 0.985f, 0.96f), new Color(0.9f, 0.94f, 1.06f), Mathf.Max(Night, dull * 0.6f)), Mathf.Lerp(0.55f, 1.05f, neon), neon);
            var p = pc.transform.position; Rate(_flies, p + Vector3.up * 1.4f, 26f * Night * (1f - _rain) * (1f - _snowing)); Rate(_low, p + Vector3.up * 0.5f, amount * (15f * _mist + 3f * Night + 2.5f * _rain)); Rate(_drops, p + Vector3.up * 0.06f, 1300f * _rain * amount);
        }
        static void Rate(ParticleSystem ps, Vector3 at, float rate) { ps.transform.position = at; var e = ps.emission; e.rateOverTime = rate; }

        void Next()
        {
            var was = Now; if (_first) { _first = false; Now = Sky.Rain; } else if (was != Sky.Clear && Random.value < 0.7f) Now = Sky.Clear; else { float r = Random.value; Now = r < 0.3f ? Sky.Rain : r < 0.52f ? Sky.Storm : r < 0.78f ? Sky.Mist : Sky.Snow; if (Now == was) Now = Sky.Clear; } _left = Now == Sky.Clear ? Random.Range(70f, 130f) : Random.Range(55f, 95f);
        }

        /// <summary>Storm: two soft blinks, then thunder from far away. Never faster than every six seconds.</summary>
        float Lightning(PlayerController pc, float dt, float amount)
        {
            if (_thunder > 0f && (_thunder -= dt) <= 0f) Sfx.Play("explode", pc.transform.position, 0.3f, 0.32f); _flashT += dt; if (Now == Sky.Storm && _rain > 0.7f && amount > 0f && (_bolt -= dt) <= 0f) { _bolt = Random.Range(6f, 14f); _flashT = 0f; _thunder = Random.Range(0.5f, 1.7f); Flashes++; _flash.transform.rotation = Quaternion.Euler(55f, Random.Range(200f, 300f), 0f); }
            float k = _flashT > 1.2f ? 0f : Mathf.Exp(-_flashT * 9f) * 0.6f + (_flashT > 0.22f ? Mathf.Exp(-(_flashT - 0.22f) * 5f) : 0f); _flash.intensity = 1.9f * k; return k;
        }

        // ------------------------------------------------------------------ neon
        static readonly Vector2[][] Roads = { new[] { new Vector2(0, 0), new Vector2(-6, 13), new Vector2(-9, 24), new Vector2(-10, 35) }, new[] { new Vector2(0, 0), new Vector2(14, 2), new Vector2(27, 4) }, new[] { new Vector2(26, 17), new Vector2(30, 8), new Vector2(31, -4), new Vector2(27, -15) }, new[] { new Vector2(0, 0), new Vector2(12, 13), new Vector2(24, 25), new Vector2(33, 33) } };   // the paved ones of VillageBuilder
        static readonly Color Cyan = C(0.05f, 0.85f, 1f), Pink = C(1f, 0.12f, 0.65f), Violet = C(0.55f, 0.2f, 1f), Lime = C(0.35f, 1f, 0.25f), Amber = C(1f, 0.5f, 0.08f);
        static Material _tube; static Mesh _gem;

        void Neon()
        {
            Signs = Crystals = 0; var sh = Resources.Load<Shader>("Shaders/Neon"); if (sh == null || !sh.isSupported) return; if (_tube == null) _tube = new Material(sh) { hideFlags = HideFlags.DontSave };
            // the great candle stands in a circle of runes
            var a = new Pen(); a.Ring(4.35f, 72); a.Ring(4.6f, 72); a.Ring(7.35f, 96); var b = new Pen(); for (int i = 0; i < 12; i++) b.Rune(i, i * 30f, 5.95f, 0.62f); for (int i = 0; i < 24; i++) { float an = i * 15f + 7.5f; b.Line(Pen.On(an, 7.05f), Pen.On(an, 7.35f)); } Tube("Rune circle", a.Build(0.16f), Vector3.up * 0.05f, Quaternion.Euler(90f, 0f, 0f), Cyan, 0.1f); Tube("Runes", b.Build(0.13f), Vector3.up * 0.05f, Quaternion.Euler(90f, 0f, 0f), Pink, 0f); Glow(new Vector3(4.6f, 1f, 4.6f), Cyan, 5f, 8f); Glow(new Vector3(-4.6f, 1f, -4.6f), Pink, 5f, 8f);
            foreach (var g in WorldGate.All) { if (g.Key == "crypt") continue; var c = g.Key == "ember" ? C(1f, 0.28f, 0.03f) : g.Key == "frost" ? C(0.05f, 0.45f, 1f) : g.Key == "grove" ? C(0.12f, 1f, 0.2f) : C(0.5f, 0.12f, 1f); Glow(g.transform.position + g.transform.forward * 3.4f + Vector3.up, c, 6f, 7f); var r = new Pen(); r.Ring(3.35f, 64); r.Ring(3.95f, 64); for (int i = 0; i < 16; i++) r.Rune(i * 3 + g.Key.Length, i * 22.5f, 3.65f, 0.34f); Tube("Gate circle", r.Build(0.11f), g.transform.position + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f), c, 0.12f); }
            // crystals beside the paved roads, turn by turn cyan and pink
            var made = new List<Vector3>(); int n = 0; foreach (var road in Roads) for (int i = 0; i + 1 < road.Length; i++) { var d = road[i + 1] - road[i]; var side = new Vector2(-d.y, d.x).normalized; for (float m = 2.5f; m < d.magnitude; m += 5.5f) { n++; var q = road[i] + d.normalized * m + side * (n % 2 == 0 ? 2.5f : -2.5f); var at = new Vector3(q.x, 0f, q.y); if (q.magnitude < 10f || !NavMesh.SamplePosition(at, out var hit, 0.4f, NavMesh.AllAreas) || made.Exists(o => (o - at).sqrMagnitude < 9f) || WorldGate.All.Exists(g => (g.transform.position - at).WithY(0).magnitude < 4.6f)) continue; made.Add(at); Crystal(at, n % 4 < 2 ? Cyan : n % 4 == 2 ? Pink : Violet, n); } }
            foreach (var p in Npc.All) { var s = Sign(p.Id); if (s.pen == null) continue; var at = p.transform.position + new Vector3(0f, 3.75f, 0f); var t = Tube("Sign " + p.Id, s.pen.Build(0.2f), at, Quaternion.Euler(18f, 45f, 0f), s.c, 0f); t.localScale = Vector3.one * 0.62f; var ring = new Pen(); ring.Ring(1.3f, 48); var o = Tube("Sign ring", ring.Build(0.15f), at, t.rotation, s.rim, 0.24f); o.localScale = t.localScale; _bob.Add((t, at.y)); _bob.Add((o, at.y)); Glow(at + new Vector3(-0.5f, -0.9f, -0.5f), s.c, 6f, 6.5f); Signs++; }
        }

        static (Pen pen, Color c, Color rim) Sign(string id)
        {
            var p = new Pen(); switch (id)
            {
                case "nim": p.Path(-.22f, .85f, .22f, .85f); p.Path(-.14f, .85f, -.14f, .35f, -.6f, -.5f, -.45f, -.78f, .45f, -.78f, .6f, -.5f, .14f, .35f, .14f, .85f); p.Path(-.4f, -.15f, .4f, -.15f); p.Path(-.12f, -.45f, -.08f, -.4f); p.Path(.18f, -.5f, .22f, -.45f); return (p, Lime, Violet);
                case "tamsin": p.Path(-.3f, .7f, -.9f, .3f, -.62f, -.1f, -.45f, .05f, -.45f, -.78f, .45f, -.78f, .45f, .05f, .62f, -.1f, .9f, .3f, .3f, .7f, 0f, .45f, -.3f, .7f); return (p, Cyan, Pink);
                case "sahra": p.Ring(.4f, 24); for (int i = 0; i < 8; i++) p.Line(Pen.On(i * 45f, .58f), Pen.On(i * 45f, .92f)); return (p, Amber, Pink);
                case "rook": p.Arc(0f, -.62f, 1.05f, 143f, 37f); p.Arc(0f, .62f, 1.05f, -143f, -37f); p.Ring(.28f, 20); return (p, Violet, Cyan);
                case "dagna": p.Path(-.65f, .15f, .5f, .15f, .5f, .7f, -.65f, .7f, -.65f, .15f); p.Path(-.1f, .15f, -.1f, -.88f); p.Path(.1f, .15f, .1f, -.88f, -.1f, -.88f); return (p, Amber, Cyan);
                case "quill": for (int i = 0; i < 5; i++) { p.Line(Pen.On(i * 72f, .9f), Pen.On(i * 72f + 36f, .38f)); p.Line(Pen.On(i * 72f + 36f, .38f), Pen.On(i * 72f + 72f, .9f)); } return (p, Cyan, Violet);
                case "hald": p.Path(-.55f, .4f, -.45f, -.75f, .3f, -.75f, .4f, .4f, -.55f, .4f); p.Path(.37f, .2f, .75f, .15f, .7f, -.4f, .33f, -.45f); p.Path(-.6f, .45f, -.4f, .72f, -.1f, .58f, .15f, .78f, .45f, .45f); return (p, Pink, Amber);
                default: return (null, Color.white, Color.white);
            }
        }

        Transform Tube(string name, Mesh m, Vector3 at, Quaternion rot, Color c, float flow)
        {
            var g = new GameObject(name); g.transform.SetParent(_stuff, false); g.transform.SetPositionAndRotation(at, rot); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = _tube; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; var b = new MaterialPropertyBlock(); b.SetColor("_Color", c * 2f); b.SetFloat("_Flow", flow); b.SetFloat("_Seed", _stuff.childCount * 0.37f); r.SetPropertyBlock(b); return g.transform;
        }
        void Glow(Vector3 at, Color c, float power, float range) { var l = new GameObject("Neon light").AddComponent<Light>(); l.transform.SetParent(_stuff, false); l.transform.position = at; l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 0f; l.shadows = LightShadows.None; _glow.Add((l, power)); }

        void Crystal(Vector3 at, Color c, int seed)
        {
            if (_gem == null) { var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < 6; i++) { Vector3 P(int k, float r, float y) => new Vector3(Mathf.Cos(k * Mathf.PI / 3f) * r, y, Mathf.Sin(k * Mathf.PI / 3f) * r); foreach (var f in new[] { new[] { P(i, 0.6f, 0f), P(i, 1f, 2.4f), P(i + 1, 1f, 2.4f), P(i + 1, 0.6f, 0f) }, new[] { P(i, 1f, 2.4f), new Vector3(0.1f, 3.9f, 0f), P(i + 1, 1f, 2.4f) } }) { int o = v.Count; v.AddRange(f); t.AddRange(new[] { o, o + 1, o + 2 }); if (f.Length == 4) t.AddRange(new[] { o, o + 2, o + 3 }); } } _gem = new Mesh { name = "Crystal" }; _gem.SetVertices(v); _gem.SetTriangles(t, 0); _gem.RecalculateNormals(); _gem.RecalculateBounds(); }
            var mat = new Material(Resources.Load<Material>("Materials/Actor")); mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; mat.SetColor("_BaseColor", Color.Lerp(c, Color.black, 0.55f)); mat.SetColor("_EmissionColor", c * 1.5f); mat.SetFloat("_Smoothness", 0.92f); var rng = new System.Random(seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 4; i++) { var g = new GameObject("Crystal"); g.transform.SetParent(_stuff, false); float s = i == 0 ? 0.24f : R(0.09f, 0.16f); g.transform.position = at + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 120f + R(-20, 20), 0) * Vector3.forward * 0.26f) + Vector3.down * 0.06f; g.transform.rotation = Quaternion.Euler(i == 0 ? R(-6, 6) : R(14, 30), i * 120f, 0f); g.transform.localScale = new Vector3(s, s * R(0.9f, 1.25f), s); g.AddComponent<MeshFilter>().sharedMesh = _gem; g.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            Glow(at + Vector3.up * 1.1f, c, 5f, 5.5f); Crystals++;
        }

        /// <summary>Draws lines of light in the x-y plane and turns them into one flat mesh.</summary>
        sealed class Pen
        {
            readonly List<(Vector2 a, Vector2 b)> _s = new List<(Vector2, Vector2)>();
            public static Vector2 On(float deg, float r) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * r;
            public void Line(Vector2 a, Vector2 b) => _s.Add((a, b));
            public void Path(params float[] p) { for (int i = 0; i + 3 < p.Length; i += 2) Line(new Vector2(p[i], p[i + 1]), new Vector2(p[i + 2], p[i + 3])); }
            public void Ring(float r, int n) { for (int i = 0; i < n; i++) Line(On(i * 360f / n, r), On((i + 1) * 360f / n, r)); }
            /// <summary>Part of a circle round (x, y); degrees count from the right, against the clock.</summary>
            public void Arc(float x, float y, float r, float from, float to) { Vector2 P(float d) => new Vector2(x + Mathf.Cos(d * Mathf.Deg2Rad) * r, y + Mathf.Sin(d * Mathf.Deg2Rad) * r); for (int i = 0; i < 14; i++) Line(P(Mathf.Lerp(from, to, i / 14f)), P(Mathf.Lerp(from, to, (i + 1) / 14f))); }
            /// <summary>An invented letter: a stem with two or three strokes, standing on the circle.</summary>
            public void Rune(int seed, float deg, float r, float size) { var g = new System.Random(seed * 7919 + 13); var up = On(deg, 1f); var side = new Vector2(up.y, -up.x); Vector2 P(float x, float y) => up * (r + y * size) + side * (x * size); Line(P(0, -.8f), P(0, .8f)); for (int i = 0, n = 2 + g.Next(2); i < n; i++) { float y = -.6f + 1.2f * i / (n - 1f + .01f), s = g.Next(2) == 0 ? 1f : -1f; Line(P(0, y), P(.5f * s, y + (g.Next(2) == 0 ? .38f : -.38f))); } }
            public Mesh Build(float w)
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); float run = 0f; w *= 0.5f; foreach (var (a, b) in _s) { var d = b - a; float l = d.magnitude; if (l < 1e-4f) continue; d /= l; var n = new Vector2(-d.y, d.x) * w; var e = d * w * 0.12f; int o = v.Count; v.Add(a - e - n); v.Add(a - e + n); v.Add(b + e + n); v.Add(b + e - n); uv.Add(new Vector2(run, 0)); uv.Add(new Vector2(run, 1)); run += l; uv.Add(new Vector2(run, 1)); uv.Add(new Vector2(run, 0)); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
                var m = new Mesh { name = "Neon tube" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
            }
        }
    }
}
