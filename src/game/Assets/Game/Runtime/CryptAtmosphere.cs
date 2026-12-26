using UnityEngine;

namespace TypeO
{
    /// <summary>Air of the crypt: slow mist over the floor and dust that floats through the light.</summary>
    public sealed class CryptAtmosphere : MonoBehaviour
    {
        public Vector3 Size = new Vector3(26f, 5f, 34f);
        public Color Mist = new Color(0.45f, 0.55f, 0.7f, 0.05f), Dust = new Color(0.9f, 0.85f, 0.7f, 0.35f);

        void Start()
        {
            Make("Mist", new Vector3(0f, 0.35f, 0f), new Vector3(Size.x, 0.4f, Size.z), Mist, 9f, 5f, 8f, 0.25f, 60);
            Make("Dust", new Vector3(0f, Size.y * 0.5f, 0f), Size, Dust, 8f, 0.02f, 0.05f, 0.12f, 260);
        }

        void Make(string name, Vector3 at, Vector3 box, Color c, float life, float sizeMin, float sizeMax, float drift, int count)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = life; m.startSpeed = 0f; m.maxParticles = count;
            m.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var e = ps.emission; e.rateOverTime = count / life;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
            var n = ps.noise; n.enabled = true; n.strength = drift; n.frequency = 0.2f; n.scrollSpeed = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.maxParticleSize = 3f;
            ps.Play();
        }
    }
}
