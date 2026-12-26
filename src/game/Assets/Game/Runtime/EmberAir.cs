using UnityEngine;

namespace TypeO
{
    /// <summary>Glowing ash that rises over the lava and drifts through the courts of Cinderhold.</summary>
    public sealed class EmberAir : MonoBehaviour
    {
        public Vector3 Box = new Vector3(34f, 4f, 34f); public float Rate = 26f;
        void Start()
        {
            var c = new Color(1f, 0.5f, 0.15f, 1f); var p = gameObject.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 9f); m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.1f); m.startColor = c; m.maxParticles = 320; m.simulationSpace = ParticleSystemSimulationSpace.World; var e = p.emission; e.rateOverTime = Rate; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = Box;
            var v = p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(0.1f, 0.6f); v.y = new ParticleSystem.MinMaxCurve(0.3f, 1.1f); v.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f); var n = p.noise; n.enabled = true; n.strength = 0.6f; n.frequency = 0.3f; var o = p.colorOverLifetime; o.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0, 1) }); o.color = g; var r = GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(c); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play();
        }
    }
}
