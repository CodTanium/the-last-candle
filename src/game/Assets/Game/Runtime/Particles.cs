using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Code-made particle bursts (no asset needed): hit sparks along the blow, blood drops with gravity, dust puffs.
    /// One pooled system per kind; Emit() with per-particle velocity keeps 40-enemy fights cheap.
    /// </summary>
    public static class Particles
    {
        static ParticleSystem _sparks, _blood, _dust;
        public static int Bursts;   // for the game test

        internal static ParticleSystem Make(string name, float gravity, float lifetime, Material mat)
        {
            var go = new GameObject("FX " + name); Object.DontDestroyOnLoad(go);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.maxParticles = 2000;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = gravity; main.startLifetime = lifetime;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1f;
            return ps;
        }

        static ParticleSystem Sparks => _sparks != null ? _sparks : (_sparks = Make("sparks", 0.6f, 0.3f, Resources.Load<Material>("Materials/FxSpark")));
        static ParticleSystem Blood => _blood != null ? _blood : (_blood = Make("blood", 2.2f, 0.6f, Resources.Load<Material>("Materials/FxBlood")));
        static ParticleSystem Dust
        {
            get
            {
                if (_dust != null) return _dust;
                _dust = Make("dust", -0.05f, 1.1f, Resources.Load<Material>("Materials/FxSmoke"));
                _dust.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
                var s = _dust.sizeOverLifetime; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));
                return _dust;
            }
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 dir, int count, float speed, float spread, Color c, float size)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var v = (dir.normalized + Random.insideUnitSphere * spread).normalized * speed * Random.Range(0.5f, 1.2f);
                ep.position = pos + Random.insideUnitSphere * 0.1f; ep.velocity = v;
                ep.startColor = c; ep.startSize = size * Random.Range(0.6f, 1.3f);
                ps.Emit(ep, 1);
            }
            Bursts++;
        }

        /// <summary>A blade hit: sparks in the blow direction (more for heavy hits), plus blood for living flesh.</summary>
        public static void Hit(Vector3 pos, Vector3 blowDir, float weight, bool flesh, bool crit, bool byHero = false)
        {
            float share = FxPool.Share(0.5f);   // the hero's own blows get their sparks from Strike.Impact
            blowDir.y = Mathf.Max(0.2f, blowDir.y);
            Emit(Sparks, pos, blowDir, (int)(((byHero ? 2 : 6) + 10 * weight + (crit ? 6 : 0)) * share), 7f + 6f * weight, 0.6f, crit ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.6f, 0.25f), 0.03f);
            if (flesh) Emit(Blood, pos, blowDir + Vector3.up * 0.6f, Mathf.Max(2, (int)((4 + 10 * weight) * share)), 3.5f + 2f * weight, 0.7f, new Color(0.3f, 0.01f, 0.01f, 0.95f), 0.13f);
        }

        public static void Puff(Vector3 pos, float amount)
        {
            Emit(Dust, pos + Vector3.up * 0.1f, Vector3.up, Mathf.Max(2, (int)(6 * amount * FxPool.Share(0.3f))), 1.2f, 1.2f, new Color(0.2f, 0.18f, 0.16f, 0.32f), 0.9f * Mathf.Max(0.5f, amount));
        }
    }
}
