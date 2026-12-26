using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TypeO
{
    /// <summary>
    /// The feedback layer on top of the rules: every blow, wound, heal, level, chest, pickup, step and curse gets its own
    /// picture. Two screen moods (hurt = red edge, crit = lens punch) are volumes whose weight fades by itself.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        static Juice _i; public static int Made, Crits, Wounds, Heals;   // for the play test
        static readonly Color Gold = new Color(1f, 0.74f, 0.25f), Blood = new Color(0.9f, 0.06f, 0.04f), Leaf = new Color(0.35f, 1f, 0.45f);
        Volume _hurt, _punch; float _hurtW, _punchW, _hp = -1f, _healed, _healAt, _beat; int _level = -1; PlayerController _pc; Vector3 _side; float _sideAt = -9f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (_i != null) return; var g = new GameObject("Juice"); DontDestroyOnLoad(g); _i = g.AddComponent<Juice>(); EnemyBrain.Killed -= Fallen; EnemyBrain.Killed += Fallen; }

        void Awake()
        {
            Volume Vol(string n, System.Action<VolumeProfile> fill) { var g = new GameObject(n); g.transform.SetParent(transform, false); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 30; v.weight = 0f; var p = ScriptableObject.CreateInstance<VolumeProfile>(); fill(p); v.sharedProfile = p; return v; }
            _hurt = Vol("Hurt", p => { var v = p.Add<Vignette>(false); v.intensity.Override(0.47f); v.color.Override(new Color(0.55f, 0.01f, 0.01f)); v.smoothness.Override(0.6f); p.Add<ChromaticAberration>(false).intensity.Override(0.55f); });
            _punch = Vol("Punch", p => { p.Add<ChromaticAberration>(false).intensity.Override(0.7f); var l = p.Add<LensDistortion>(false); l.intensity.Override(-0.2f); l.scale.Override(1.05f); });
        }

        // ------------------------------------------------------------------ particle makers (three shared systems)
        static ParticleSystem _mote, _ray, _coin;
        static ParticleSystem New(string n, float gravity, float glow, bool ray)
        {
            var g = new GameObject("FX " + n); DontDestroyOnLoad(g); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = false; m.playOnAwake = false; m.maxParticles = 1500; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity; var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false;
            var c = ps.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(ray ? 1f : 0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = gr;
            var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f)); if (!ray && gravity <= 0f) { var no = ps.noise; no.enabled = true; no.strength = 0.5f; no.frequency = 0.6f; var d = ps.limitVelocityOverLifetime; d.enabled = true; d.dampen = 0.08f; d.limit = 1.2f; }
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Weather.SoftMaterial(new Color(glow, glow, glow, 1f)); r.shadowCastingMode = ShadowCastingMode.Off; if (ray) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.6f; } return ps;
        }
        static ParticleSystem Mote => _mote != null ? _mote : _mote = New("motes", -0.03f, 2.2f, false);
        static ParticleSystem Ray => _ray != null ? _ray : _ray = New("rays", 0.4f, 2.6f, true);
        static ParticleSystem Coin
        {
            get { if (_coin != null) return _coin; _coin = New("coins", 1.7f, 1.8f, false); var c = _coin.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.bounce = 0.5f; c.dampen = 0.35f; c.quality = ParticleSystemCollisionQuality.Medium; c.collidesWith = 1; return _coin; }
        }
        static void One(ParticleSystem ps, Vector3 at, Vector3 vel, Color c, float size, float life) { var e = new ParticleSystem.EmitParams { position = at, velocity = vel, startColor = c, startSize = size, startLifetime = life }; ps.Emit(e, 1); }

        /// <summary>Lights that rise round a body: healing, blessings, a finished quest.</summary>
        public static void Rise(Vector3 at, Color c, int n, float radius = 0.7f, float speed = 1.8f) { Made++; for (int i = 0; i < n; i++) { float a = Random.value * 6.28f, r = radius * Mathf.Sqrt(Random.value); One(Mote, at + new Vector3(Mathf.Cos(a) * r, Random.value * 1.1f, Mathf.Sin(a) * r), Vector3.up * speed * Random.Range(0.5f, 1.4f), Color.Lerp(c, Color.white, Random.value * 0.25f), Random.Range(0.07f, 0.17f), Random.Range(0.7f, 1.5f)); } }
        /// <summary>Straight rays from one point: crits, deaths, opened chests.</summary>
        public static void Rays(Vector3 at, Color c, int n, float speed, float size = 0.07f) { Made++; for (int i = 0; i < n; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.7f + 0.1f; One(Ray, at + d * 0.15f, d * speed * Random.Range(0.6f, 1.2f), Color.Lerp(c, Color.white, Random.value * 0.35f), size * Random.Range(0.7f, 1.3f), Random.Range(0.16f, 0.36f)); } }
        /// <summary>A fountain of coins.</summary>
        public static void Coins(Vector3 at, int n) { Made++; for (int i = 0; i < n; i++) { var d = Random.insideUnitCircle * 2.4f; One(Coin, at, new Vector3(d.x, Random.Range(4f, 7.5f), d.y), Color.Lerp(Gold, new Color(1f, 0.95f, 0.6f), Random.value), Random.Range(0.07f, 0.13f), Random.Range(0.9f, 1.8f)); } }

        /// <summary>A column of light that opens and closes.</summary>
        public static void Pillar(Vector3 at, Color c, float width, float height, float life)
        {
            Made++; var root = new GameObject("pillar"); root.transform.position = at; for (int i = 0; i < 3; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(root.transform, false); q.transform.localRotation = Quaternion.Euler(0, 45 + i * 60f, 0); q.transform.localPosition = Vector3.up * height * 0.42f; q.transform.localScale = new Vector3(width * 1.6f, height * 1.5f, 1f); var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = Soft; r.shadowCastingMode = ShadowCastingMode.Off; q.AddComponent<FxDrive>().Set(r, life, c * 1.1f, 0f, 0f); } Destroy(root, life + 0.1f);
        }
        static Material _soft; static Material Soft => _soft != null ? _soft : _soft = Weather.SoftMaterial(Color.white);

        // ------------------------------------------------------------------ blows
        /// <summary>Called by Actor for every blow that landed.</summary>
        public static void Struck(Actor who, Actor by, in DamageResult r, HitReaction re, Vector3 at, Vector3 dir, Color c)
        {
            if (_i == null) return; bool hero = who.Team == Team.Player, mine = by != null && by.Team == Team.Player;
            if (hero) { Wounds++; float k = Mathf.Clamp01(r.Amount / Mathf.Max(1f, who.Health.Max) * 5f); _i._hurtW = Mathf.Max(_i._hurtW, 0.32f + 0.6f * k); _i._side = -dir; _i._sideAt = Time.unscaledTime; Rays(at, Blood, 8 + (int)(14 * k), 6f, 0.06f); if (r.Crit || k > 0.6f) Punch(0.8f); return; }
            if (!mine) return;
            if (r.Crit)
            {
                Crits++; Punch(0.55f + 0.45f * r.Weight); Rays(at, Gold, 22, 11f, 0.085f); Strike.Shock(at, 1.7f + r.Weight, new Color(1f, 0.7f, 0.25f, 0.55f), 0.05f, 0.32f, true); Strike.Star4(at, 2.3f + r.Weight, Gold); FlashLight.At(at, Gold, 16f, 7f, 0.2f); CameraRig.Kick(dir, 0.35f);
            }
            else if (r.Weight >= 0.6f) { Rays(at, c, 10, 8f); Punch(0.3f * r.Weight); }
            if (re == HitReaction.Stagger) { Strike.Shock(at, 1.5f, new Color(0.8f, 0.9f, 1f, 0.5f), 0.04f, 0.3f, true); for (int i = 0; i < 5; i++) { float a = i * 1.257f; One(Mote, who.transform.position + new Vector3(Mathf.Cos(a) * 0.4f, who.Radius * 2f + 1.3f, Mathf.Sin(a) * 0.4f), new Vector3(-Mathf.Sin(a), 0.1f, Mathf.Cos(a)) * 1.2f, new Color(1f, 0.95f, 0.5f), 0.16f, 0.8f); } }
        }
        /// <summary>The lens takes a blow.</summary>
        public static void Punch(float k) { if (_i != null && Settings.ScreenShake) _i._punchW = Mathf.Max(_i._punchW, Mathf.Clamp01(k)); }

        static void Fallen(EnemyBrain e)
        {
            if (e == null || _i == null || _i._pc == null || (e.transform.position - _i._pc.transform.position).sqrMagnitude > 900f) return; var p = e.transform.position; bool big = e.IsBoss, el = e.IsElite; var c = big ? Gold : el ? new Color(0.8f, 0.45f, 1f) : new Color(0.55f, 0.85f, 1f);
            Rise(p, c, big ? 90 : el ? 34 : 12, big ? 2.2f : 0.7f, big ? 3.2f : 1.8f); Rays(p + Vector3.up, c, big ? 60 : el ? 26 : 9, big ? 14f : 8f); if (el || big) { Pillar(p, c, big ? 2.4f : 1.1f, big ? 14f : 7f, big ? 2.2f : 1.1f); Coins(p + Vector3.up * 0.6f, big ? 70 : 20); Strike.Shock(p, big ? 7f : 3f, new Color(c.r, c.g, c.b, 0.7f), 0.05f, big ? 1f : 0.6f); Punch(big ? 1f : 0.5f); FlashLight.At(p + Vector3.up * 2f, c, big ? 70f : 26f, big ? 16f : 8f, big ? 1.2f : 0.5f); }
            else Strike.Shock(p, 1.5f, new Color(c.r, c.g, c.b, 0.4f), 0.03f, 0.4f);
        }

        // ------------------------------------------------------------------ gifts
        public static void Chest(Vector3 at, bool rich) { Coins(at, rich ? 80 : 36); Rays(at, Gold, 24, 8f); Rise(at, Gold, rich ? 50 : 24, 0.9f, 2.4f); Pillar(at, new Color(1f, 0.7f, 0.28f, 0.8f), rich ? 1.6f : 1f, rich ? 9f : 6f, 1.6f); FlashLight.At(at + Vector3.up, Gold, 40f, 9f, 0.9f); }
        public static void Pick(Vector3 at, Color c, int rarity) { Rise(at - Vector3.up * 0.4f, c, 6 + 5 * rarity, 0.35f, 2f); if (rarity >= 2) Strike.Star4(at, 0.9f + 0.3f * rarity, c); }
        public static void Quest(bool done) { if (_i == null || _i._pc == null) return; var p = _i._pc.transform.position; Rise(p, Gold, done ? 60 : 24, 1.1f, 2.2f); Strike.Shock(p, done ? 5f : 2.6f, new Color(1f, 0.75f, 0.3f, 0.7f), 0.03f, 0.8f); if (done) { Pillar(p, new Color(1f, 0.78f, 0.35f, 0.7f), 1.4f, 9f, 1.5f); Coins(p + Vector3.up * 1.4f, 30); } }
        public static void Level(Vector3 p)
        {
            Pillar(p, new Color(1f, 0.75f, 0.3f), 2.2f, 16f, 2.1f); Rise(p, Gold, 90, 1.5f, 3.4f); Rays(p + Vector3.up, Gold, 40, 11f); for (int i = 0; i < 3; i++) Strike.Shock(p + Vector3.up * i * 0.5f, 6f - i * 1.4f, new Color(1f, 0.75f, 0.35f, 0.8f), 0.05f, 0.8f + 0.2f * i); Punch(0.5f);
        }

        // ------------------------------------------------------------------ every frame
        float _tick, _walk; Vector3 _last;
        void Update()
        {
            float u = Time.unscaledDeltaTime, dt = Time.deltaTime; _punchW = Mathf.MoveTowards(_punchW, 0f, u * 4.5f); _hurtW = Mathf.MoveTowards(_hurtW, 0f, u * 1.9f);
            var pc = PlayerController.Instance; if (pc != _pc) { _pc = pc; _hp = -1f; _level = -1; _hurtW = 0f; } if (pc == null || pc.Actor == null || pc.Actor.Health == null) { _hurt.weight = _punch.weight = 0f; return; }
            var h = pc.Actor.Health; var p = pc.transform.position; float low = pc.Actor.Alive ? Mathf.Clamp01((0.35f - h.Fraction) / 0.25f) : 0f;
            if (low > 0f && dt > 0f) { _beat += dt * (1.1f + 0.7f * low); if (_beat >= 1f) { _beat -= 1f; Sfx.Play("hit_heavy", p, 0.16f + 0.16f * low, 0.45f); } } else _beat = 0f; float pulse = low * (0.42f + 0.38f * Mathf.Exp(-_beat * 5f)); _hurt.weight = Title.Open ? 0f : Mathf.Max(_hurtW * _hurtW * (3f - 2f * _hurtW), pulse); _punch.weight = _punchW * _punchW;
            // healing: small ones add up, big ones show at once
            if (_hp < 0f) _hp = h.Health; float d = h.Health - _hp; _hp = h.Health; if (d > 0f) _healed += d; if (_healed >= h.Max * 0.12f || _healed >= 1f && Time.unscaledTime - _healAt > 2.5f && d <= 0f) { if (_healed > h.Max * 0.05f && Time.timeSinceLevelLoad > 1f) { Heals++; Rise(p, Leaf, 14 + (int)(40 * Mathf.Clamp01(_healed / h.Max)), 0.8f, 2.2f); Strike.Shock(p, 2f, new Color(0.3f, 1f, 0.4f, 0.45f), 0.02f, 0.6f); FloatingText.Heal(p + Vector3.up * 2.1f, _healed); } _healed = 0f; _healAt = Time.unscaledTime; }
            int lv = pc.Progress.Level; if (_level >= 0 && lv > _level && Time.timeSinceLevelLoad > 1f) Level(p); _level = lv; if (dt <= 0f) return;
            // feet: dust, snow or grass
            var step = p - _last; step.y = 0f; _last = p; if (step.magnitude < 1f) _walk += step.magnitude; if (_walk > 1.15f) { _walk = 0f; bool vil = Village.Current != null; var c = vil ? new Color(0.65f, 0.85f, 0.35f, 0.5f) : Realm.Now.Key == "frost" ? new Color(0.75f, 0.9f, 1f, 0.5f) : new Color(0.6f, 0.5f, 0.4f, 0.28f); for (int i = 0; i < 3; i++) One(Coin, p + Vector3.up * 0.06f + Random.insideUnitSphere * 0.12f, -step.normalized * 0.8f + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.8f, 1.8f), Random.Range(-0.6f, 0.6f)), c * 0.6f, 0.05f, 0.4f); }
            if ((_tick -= dt) > 0f) return; _tick = 0.09f; foreach (var a in Actor.All) if (a != null && a.Alive && (a.transform.position - p).sqrMagnitude < 700f) Curse(a);
        }

        /// <summary>What a body carries: fire, frost, poison, stars, and the aura of an elite.</summary>
        static void Curse(Actor a)
        {
            var s = a.Status; var at = a.transform.position + new Vector3(Random.Range(-1f, 1f) * a.Radius, Random.Range(0.2f, 1.7f), Random.Range(-1f, 1f) * a.Radius);
            if (s.BurnTime > 0f) for (int i = 0; i < 2; i++) One(Mote, at + Random.insideUnitSphere * 0.2f, Vector3.up * Random.Range(1.2f, 2.4f), Color.Lerp(new Color(1f, 0.28f, 0.04f), new Color(1f, 0.7f, 0.2f), Random.value), Random.Range(0.1f, 0.24f), 0.5f);
            if (s.PoisonTime > 0f) One(Mote, at, Vector3.up * 0.6f, new Color(0.45f, 1f, 0.15f), Random.Range(0.08f, 0.16f), 0.9f);
            if (s.Chill > 0f || s.Frozen) One(Mote, at, Vector3.down * 0.35f + Random.insideUnitSphere * 0.2f, new Color(0.55f, 0.85f, 1f), Random.Range(0.05f, 0.12f), 1f);
            if (s.Stunned) { float t = Time.time * 5f + a.GetInstanceID(); One(Mote, a.transform.position + new Vector3(Mathf.Cos(t) * 0.45f, a.Radius * 2f + 1.35f, Mathf.Sin(t) * 0.45f), Vector3.zero, new Color(1f, 0.92f, 0.45f), 0.15f, 0.35f); }
            if (a.Team == Team.Enemy && a.TryGetComponent<EnemyBrain>(out var b) && (b.IsElite || b.IsBoss)) { float w = a.Radius + 0.35f, t = Random.value * 6.28f; One(Mote, a.transform.position + new Vector3(Mathf.Cos(t) * w, 0.1f, Mathf.Sin(t) * w), Vector3.up * 1.1f, b.IsBoss ? new Color(1f, 0.35f, 0.12f) : new Color(0.75f, 0.4f, 1f), 0.11f, 1.1f); }
        }

        /// <summary>A red claw at the side the wound came from (drawn by the HUD).</summary>
        public static void Draw()
        {
            var cam = Camera.main; if (_i == null || cam == null || Event.current.type != EventType.Repaint) return; float k = 1f - (Time.unscaledTime - _i._sideAt) / 0.7f; if (k <= 0f) return; var s = cam.transform.InverseTransformDirection(_i._side); float an = Mathf.Atan2(s.x, s.y == 0f ? s.z : s.y + s.z * 0.6f) * Mathf.Rad2Deg; var mid = new Vector2(Screen.width / 2f, Screen.height / 2f); var keep = GUI.matrix; GUIUtility.RotateAroundPivot(an, mid); float r = Screen.height * 0.27f, w = Screen.height * 0.24f; UiArt.Draw(new Rect(mid.x - w / 2, mid.y - r - 26, w, 40), Claw, new Color(1f, 0.12f, 0.06f, k * 0.9f)); GUI.matrix = keep;
        }
        static Texture2D _claw; static Texture2D Claw { get { if (_claw != null) return _claw; _claw = new Texture2D(128, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 32; y++) for (int x = 0; x < 128; x++) { float u = (x - 63.5f) / 64f, bow = 24f - 16f * u * u, d = Mathf.Abs(y - bow) / (7f * (1f - Mathf.Abs(u)) + 0.4f); _claw.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - d) * (1f - u * u))); } _claw.Apply(); return _claw; } }
    }
}
