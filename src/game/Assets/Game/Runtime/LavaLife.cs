using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO
{
    /// <summary>What moves above the lava near the hero: bubbles that swell and burst, drops thrown up in an arc, thin smoke. On the lava mesh; it follows the hero and stays on the height of the lava.</summary>
    public sealed class LavaLife : MonoBehaviour
    {
        public float Reach = 26f; public static int Bursts; ParticleSystem _drops, _smoke, _skin; Light _light; float _next = 1f, _flash;
        void Start()
        {
            var add = Resources.Load<Material>("Materials/FxAdditive"); if (add == null) add = Weather.SoftMaterial(new Color(1f, 0.6f, 0.2f));
            _drops = Make("Lava drops", new Color(1f, 0.55f, 0.16f), 1.5f, 0.10f, 0.32f, 1.1f, 260, add, true); _skin = Make("Lava bubble", new Color(1f, 0.42f, 0.10f), 0.85f, 1.2f, 2.6f, 0f, 40, add, false); _smoke = Make("Lava smoke", new Color(0.20f, 0.17f, 0.21f, 0.30f), 7f, 3f, 7f, -0.03f, 120, Resources.Load<Material>("Materials/FxPuff"), false);
            _light = new GameObject("Burst light").AddComponent<Light>(); _light.transform.SetParent(transform, false); _light.type = LightType.Point; _light.color = new Color(1f, 0.5f, 0.2f); _light.range = 16f; _light.intensity = 0f; _light.shadows = LightShadows.None;
        }
        ParticleSystem Make(string name, Color c, float life, float s0, float s1, float fall, int max, Material mat, bool fade)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = c; m.gravityModifier = fall; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; var e = ps.emission; e.enabled = false; var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(fade ? new Color(0.8f, 0.2f, 0.06f) : Color.white, 1f) }, new[] { new GradientAlphaKey(fade ? 1f : 0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) }); col.color = gr; var so = ps.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, fade ? AnimationCurve.Linear(0, 1, 1, 0.4f) : AnimationCurve.EaseInOut(0, 0.35f, 1, 1.25f));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = mat != null ? mat : Weather.SoftMaterial(c); if (name == "Lava bubble") r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; return ps;
        }
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null || _drops == null) return; float dt = Time.deltaTime; _flash = Mathf.MoveTowards(_flash, 0f, dt * 2.2f); _light.intensity = 26f * _flash * _flash; if ((_next -= dt) > 0f) return; _next = Random.Range(0.18f, 0.6f);
            var p = pc.transform.position + new Vector3(Random.Range(-Reach, Reach), 0, Random.Range(-Reach, Reach)); p.y = Y + 0.15f; var e = new ParticleSystem.EmitParams { position = p }; if (Random.value < 0.55f) { e.velocity = new Vector3(0.3f, 0.9f, 0.2f); _smoke.Emit(e, 1); }
            e.velocity = Vector3.zero; _skin.Emit(e, 1); if (Random.value > 0.45f) return; Bursts++; _flash = 1f; _light.transform.position = p + Vector3.up * 2f; int n = Random.Range(5, 15); for (int i = 0; i < n; i++) { e.position = p + Random.insideUnitSphere * 0.4f; e.velocity = new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(4f, 9f), Random.Range(-2.2f, 2.2f)); _drops.Emit(e, 1); }
        }
        public float Y = -11f;
    }
}
