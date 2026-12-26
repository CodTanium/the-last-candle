using TypeO.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>Scroll of Home Town: rings of candle light close around the hero, sparks climb, a beam falls; after two seconds the hero stands at the starting place of Candlepeak.</summary>
    public sealed class HomeScroll : MonoBehaviour
    {
        public const float Seconds = 2f; static readonly Color Gold = new Color(1f, 0.72f, 0.25f), Teal = new Color(0.25f, 1f, 0.85f);
        static HomeScroll _on; static bool _arriving; public static bool Reading => _on != null;
        PlayerController _pc; float _t, _beat; readonly LineRenderer[] _rings = new LineRenderer[4]; LineRenderer _beam; Light _light; ParticleSystem _sparks; bool _end;

        /// <summary>False when it cannot be read now (the scroll is kept).</summary>
        public static bool Read(PlayerController pc)
        {
            if (_on != null) return false; if (HardRun.On) { Hud.Toast("There is no way out of a Hard Run"); return false; }
            BackpackUi.Hide(); _on = Make(pc, pc.transform.position); pc.Visual?.Shout(0.5f); Hud.Toast("The light takes you home..."); Sfx.Play("boss_phase", pc.transform.position, 0.6f, 1.5f); return true;
        }
        /// <summary>Called when the village starts: the rest of the effect plays where the hero lands.</summary>
        public static void Arrive() { if (!_arriving) return; _arriving = false; var pc = PlayerController.Instance; if (pc != null) Land(pc); }

        static HomeScroll Make(PlayerController pc, Vector3 at)
        {
            var h = new GameObject("HomeScroll").AddComponent<HomeScroll>(); h._pc = pc; h.transform.position = at; var warm = Weather.SoftMaterial(Gold); var cool = Weather.SoftMaterial(Teal);
            LineRenderer Line(string n, Material m, float w, int points, bool loop) { var g = new GameObject(n); g.transform.SetParent(h.transform, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.sharedMaterial = m; l.widthMultiplier = w; l.positionCount = points; l.loop = loop; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.numCornerVertices = 2; return l; }
            for (int i = 0; i < 4; i++) h._rings[i] = Line("Ring", i % 2 == 0 ? warm : cool, 0.16f, i == 1 ? 7 : 49, i == 1); h._beam = Line("Beam", warm, 0.1f, 2, false); h._beam.SetPosition(0, Vector3.zero); h._beam.SetPosition(1, Vector3.up * 14f);
            h._light = h.gameObject.AddComponent<Light>(); h._light.type = LightType.Point; h._light.color = Gold; h._light.range = 11f; h._light.intensity = 0f;
            var s = new GameObject("Sparks"); s.transform.SetParent(h.transform, false); var p = h._sparks = s.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m0 = p.main; m0.loop = true; m0.startLifetime = 1.1f; m0.startSpeed = 0f; m0.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f); m0.startColor = new ParticleSystem.MinMaxGradient(Gold, Teal); m0.maxParticles = 400; m0.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.6f; sh.rotation = new Vector3(90f, 0f, 0f); var v = p.velocityOverLifetime; v.enabled = true; v.orbitalY = 3.5f; v.y = 2.6f; v.x = v.z = 0f; v.radial = -0.9f; var e = p.emission; e.rateOverTime = 60f; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(Color.white); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play(); return h;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (_pc == null || !_pc.Actor.Alive) { Destroy(gameObject); return; } _t += dt; float k = Mathf.Clamp01(_t / Seconds), fast = k * k; transform.position = _pc.transform.position + Vector3.up * 0.06f;
            for (int i = 0; i < 4; i++)
            {
                var l = _rings[i]; float a = _t * (i % 2 == 0 ? 2.2f : -3f) * (1f + 2f * fast), rad = Mathf.Lerp(2.6f - i * 0.35f, 0.75f, fast), up = i < 2 ? 0f : Mathf.PingPong(_t * (1.1f + i * 0.3f), 1f) * 2.1f; int n = l.positionCount;
                for (int j = 0; j < n; j++) { float b = a + j * Mathf.PI * 2f * (i == 1 ? 3f / 7f : i == 0 ? 1f / 48f : 0.8f / 48f); l.SetPosition(j, new Vector3(Mathf.Cos(b) * rad, up, Mathf.Sin(b) * rad)); } l.widthMultiplier = 0.09f + 0.1f * k;   // ring 1 is a seven-pointed star
            }
            _beam.widthMultiplier = Mathf.Lerp(0.05f, 2.1f, fast * k); _light.intensity = Mathf.Lerp(2f, 34f, fast); var e = _sparks.emission; e.rateOverTime = 60f + 260f * k;
            if ((_beat -= dt) <= 0f) { _beat = Mathf.Lerp(0.5f, 0.16f, k); Strike.Shock(transform.position, Mathf.Lerp(3.2f, 1.6f, k), new Color(Gold.r, Gold.g, Gold.b, 0.7f), 0.05f, 0.45f); Strike.Ghost(_pc.Visual?.gameObject, Color.Lerp(Gold, Teal, Random.value) * (0.5f + k), 0.35f); Sfx.Play("key", transform.position, 0.25f + 0.35f * k, 0.8f + 0.9f * k); }
            if (_t < Seconds || _end) return; _end = true; _on = null; FlashLight.At(transform.position + Vector3.up, Gold, 60f, 14f, 0.5f);
            if (Village.Current != null) { var start = FindFirstObjectByType<PlayerStart>(); _pc.Teleport(start != null ? start.transform.position : Vector3.zero); CameraRig.Snap(); Land(_pc); } else { _arriving = true; Session.Travel("Village"); }
            Destroy(gameObject);
        }
        void OnDestroy() { if (_on == this) _on = null; }

        static void Land(PlayerController pc)
        {
            var at = pc.transform.position; Strike.Ground(at, 2.2f, Gold); for (int i = 0; i < 3; i++) Strike.Shock(at + Vector3.up * (0.1f + i * 0.5f), 4.5f - i, new Color(i == 1 ? Teal.r : Gold.r, i == 1 ? Teal.g : Gold.g, i == 1 ? Teal.b : Gold.b, 0.9f), 0.06f, 0.6f + i * 0.15f);
            Strike.Ghost(pc.Visual?.gameObject, Gold * 1.4f, 1f); FlashLight.At(at + Vector3.up * 1.5f, Gold, 45f, 12f, 0.9f); Particles.Puff(at, 2.5f); CameraRig.Shake(0.25f); Sfx.Play("boss_phase", at, 0.5f, 1.8f);
        }
    }
}
