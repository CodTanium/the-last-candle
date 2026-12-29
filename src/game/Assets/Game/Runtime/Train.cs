using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>Someone who walks along a line of points and then stands, looks about, or is gone. No thinking, no path search: passengers and caravan folk.</summary>
    public sealed class Walker : MonoBehaviour
    {
        public string Look = "villager_m"; public float Pace = 1.4f; Transform _body; CharacterVisual _v; ActPlayer _act; Vector3[] _way; int _i; bool _hide; float _wait; public bool Moving => _way != null; public string Rest = "";
        void Awake0() { if (_body != null) return; _body = new GameObject("Body").transform; _body.SetParent(transform, false); _v = Folk.Wear(_body, Look); _act = _body.gameObject.AddComponent<ActPlayer>(); }
        public void Go(Vector3[] way, bool hideAtEnd, float wait = 0f, bool jump = false) { gameObject.SetActive(true); Awake0(); if (jump) { transform.position = way[0]; if (way.Length > 1) Face(way[1] - way[0], 1f); } _way = way; _i = jump ? 1 : 0; _hide = hideAtEnd; _wait = wait; _act.Stop(); }
        public void Stand(Vector3 at, float yaw, string clip = "") { gameObject.SetActive(true); Awake0(); _way = null; transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Rest = clip; }
        void Face(Vector3 d, float k) { d.y = 0; if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), k); }
        void Update()
        {
            if (_body == null) return; if (_way == null) { _v?.Stepping(Vector3.zero); if (Rest != "" && _act.Now == "") _act.Play(Rest); return; } if (_wait > 0f) { _wait -= Time.deltaTime; _v?.Stepping(Vector3.zero); return; }
            var d = _way[_i] - transform.position; float step = Pace * Time.deltaTime; if (d.magnitude <= step) { transform.position = _way[_i]; if (++_i >= _way.Length) { _way = null; if (_hide) gameObject.SetActive(false); return; } } else transform.position += d.normalized * step; Face(d, 1f - Mathf.Exp(-9f * Time.deltaTime)); _v?.Stepping(d.normalized * Pace);
        }
    }

    /// <summary>
    /// The night line. The train comes out of the mountain, brakes into the station, stands ten minutes and drives on over the valley; three minutes later it comes again.
    /// Its place follows from one clock, so it never jumps. This object lies on the rail with its own x along the track; the cars are its children. Wheels turn by the way they really go,
    /// rods follow the wheels, and the chimney puffs four times in each turn of the great wheels, as an engine with two cylinders does.
    /// </summary>
    public sealed class Train : MonoBehaviour
    {
        public const float Come = 24f, Stay = 600f, Leave = 30f, Away = 180f, Round = Come + Stay + Leave + Away; const float Brake = 0.85f, Pull = 0.42f, Top = 12f;
        public static Train Line { get; private set; } public Transform Cars, Chimney, Rod, Main, Arm; public Transform[] Big = new Transform[0], Small = new Transform[0]; public float BigR = 0.75f, SmallR = 0.42f, Crank = 0.32f; public Light[] Lamps = new Light[0]; public Transform[] Doors = new Transform[0], Ways = new Transform[0]; public Walker[] Folks = new Walker[0]; public Npc Master;
        /// <summary>Seconds in the round; goes on while the hero is away. 0 = the train starts to come.</summary>
        public static float Clock = -10f; static float _left = -1f; public float At { get; private set; } public float Speed { get; private set; } public bool Here => Clock >= Come && Clock < Come + Stay; public float LeavesIn => Come + Stay - Clock;
        float _x, _turn, _puff, _last, _rail; Vector3 _home; ParticleSystem _smoke, _steam; int _said = -1; Quaternion[] _big0, _small0; Renderer[] _all; bool _shown = true;

        void Awake() { Line = this; _home = Cars.localPosition; if (_left >= 0f) Clock += Time.realtimeSinceStartup - _left; _big0 = System.Array.ConvertAll(Big, w => w.localRotation); _small0 = System.Array.ConvertAll(Small, w => w.localRotation); _all = Cars.GetComponentsInChildren<Renderer>(); }
        void OnDestroy() { _left = Time.realtimeSinceStartup; if (Line == this) Line = null; }
        void Start() { _smoke = Make("Smoke", Chimney, new Color(0.80f, 0.80f, 0.86f, 0.55f), 3.4f, 1.1f, 4.2f, 220); _steam = Make("Steam", Cars, new Color(0.93f, 0.96f, 1f, 0.5f), 1.5f, 0.5f, 2.2f, 160); while (Clock >= Round) Clock -= Round; _last = Clock; bool here = Clock > Come + 3f && Clock < Come + Stay - 20f; foreach (var f in Folks) f.gameObject.SetActive(false); if (here) Waiting(); }
        static ParticleSystem Make(string n, Transform at, Color c, float life, float s0, float s1, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(at, false); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life); m.startSpeed = 0f; m.maxParticles = max; m.startSize = new ParticleSystem.MinMaxCurve(s0 * 0.8f, s0 * 1.3f); m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.simulationSpace = ParticleSystemSimulationSpace.World; var e = ps.emission; e.rateOverTime = 0f; var sh = ps.shape; sh.enabled = false;
            var l = ps.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0.09f; l.limit = 0.9f; var no = ps.noise; no.enabled = true; no.strength = 0.45f; no.frequency = 0.4f; var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(s1 / s0, new AnimationCurve(new Keyframe(0, s0 / s1, 0, 2.2f), new Keyframe(1, 1f, 0.3f, 0))); var ro = ps.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.75f, 0.76f, 0.85f), 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.08f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0, 1) }); col.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = Resources.Load<Material>("Materials/FxPuff"); ps.Play(); return ps;
        }
        void Blow(ParticleSystem ps, Vector3 at, Vector3 v, int n, float spread) { for (int i = 0; i < n; i++) ps.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * spread, velocity = v + Random.insideUnitSphere * spread * 1.6f, applyShapeToPosition = false }, 1); }
        float Loud(float reach) { var pc = PlayerController.Instance; if (pc == null) return 0f; return Mathf.Clamp01(1.15f - (pc.transform.position - Mid).magnitude / reach); } Vector3 Mid => Cars.TransformPoint(new Vector3(Mathf.Min(33f, 33f), 1f, 0));

        /// <summary>Metres from the stopping place at this second of the round (minus = still coming).</summary>
        public static float Way(float t)
        {
            if (t < Come) { float k = Come - t, slow = Top / Brake; return k < slow ? -0.5f * Brake * k * k : -0.5f * Brake * slow * slow - Top * (k - slow); } if (t < Come + Stay) return 0f; { float k = t - Come - Stay, fast = Top / Pull; return k < fast ? 0.5f * Pull * k * k : 0.5f * Pull * fast * fast + Top * (k - fast); }
        }

        void Update()
        {
            float dt = Time.deltaTime; Clock += dt; if (Clock >= Round) { Clock -= Round; _last = Clock - dt; } float t = Clock; bool Past(float s) => _last < s && t >= s;
            At = Way(t); bool show = t > -1f && t < Come + Stay + Leave + 12f; if (show != _shown) { _shown = show; foreach (var r in _all) r.enabled = show; foreach (var l in Lamps) l.enabled = show; } float d = At - _x; _x = At; if (Mathf.Abs(d) > 30f) d = 0f; Speed = dt > 0 ? d / dt : 0f;
            _turn += d / BigR * Mathf.Rad2Deg; float shake = Mathf.Clamp01(Speed / 6f); Cars.localPosition = _home + new Vector3(At, 0.008f * shake * Mathf.Sin(At * 2.4f), 0);
            if (show)
            {
                for (int i = 0; i < Big.Length; i++) Big[i].localRotation = Quaternion.Euler(0, 0, -_turn) * _big0[i]; float s = _turn * BigR / SmallR; for (int i = 0; i < Small.Length; i++) Small[i].localRotation = Quaternion.Euler(0, 0, -s) * _small0[i];
                var pin = Big[1].localPosition + new Vector3(Mathf.Cos(-_turn * Mathf.Deg2Rad), Mathf.Sin(-_turn * Mathf.Deg2Rad), 0) * Crank; Rod.localPosition = pin; Main.localPosition = pin; Main.localRotation = Quaternion.Euler(0, 0, Mathf.Asin(Mathf.Clamp((0.85f - pin.y) / 2.2f, -1, 1)) * Mathf.Rad2Deg);
                float beat = _turn / 90f; if (Mathf.Floor(beat) != Mathf.Floor(_puff) && Speed > 0.05f) { bool pull = t > Come + Stay; Blow(_smoke, Chimney.position, Vector3.up * (pull ? 6f : 3.4f), pull ? 7 : 4, 0.16f); Sfx.Play("train_chuff", Chimney.position, (pull ? 0.85f : 0.45f) * Loud(75f), 1f + Speed * 0.012f); if (pull && Speed < 3f) Steam(3); } _puff = beat;
                if (Speed > 1f) { _rail += d; if (_rail > 4f) { _rail = 0f; Sfx.Play("train_rail", Mid, 0.3f * Loud(45f)); } } else if (Random.value < dt * 2.4f) Blow(_smoke, Chimney.position, Vector3.up * 1.3f, 1, 0.12f); if (Here && Random.value < dt * 0.35f) { Steam(5); if (Random.value < 0.3f) Sfx.Play("train_steam", Mid, 0.25f * Loud(26f)); }
            }
            if (Past(3f)) Sfx.Play("train_whistle", Mid, 0.75f * Loud(170f)); if (Past(Come - 8f)) { Sfx.Play("train_brake", Mid, 0.4f * Loud(70f)); Sfx.Play("bell_station", transform.position, 0.6f * Loud(80f)); } if (Past(Come + 0.2f)) { Sfx.Play("train_steam", Mid, 0.7f * Loud(60f)); Steam(26); Alight(); if (Loud(60f) > 0f) Hud.Toast("The night line is in the station. It leaves in ten minutes."); }
            if (Past(Come + 45f)) Waiting(); if (Past(Come + Stay - 30f)) { Board(); Sfx.Play("bell_station", transform.position, 0.6f * Loud(90f)); if (Loud(60f) > 0f) Hud.Toast("The night line leaves in half a minute."); } if (Past(Come + Stay - 4f)) { Sfx.Play("train_whistle", Mid, 0.8f * Loud(170f)); Steam(20); }
            if (Arm != null) { bool go = t > Come + Stay - 34f && t < Come + Stay + 20f || t > 0f && t < Come - 2f; Arm.localRotation = Quaternion.Slerp(Arm.localRotation, Quaternion.Euler(0, 0, go ? 42f : 0f), 1f - Mathf.Exp(-3f * dt)); }
            int min = Here ? Mathf.CeilToInt(LeavesIn / 60f) : -1 - Mathf.CeilToInt((t < Come ? Come - t : Round - t + Come) / 60f); if (Master != null && min != _said) { _said = min; Master.Idle = Here ? min <= 1 ? "Doors! Doors, please! She goes any moment now." : $"The Eventide stands for ten minutes. {min} left. Mind the edge, and mind the guard's temper." : t < Come && t > 0 ? "There she is! Step back from the edge, she brakes late." : $"Next train in about {-min - 1} minute{(min == -2 ? "" : "s")}. She has not been late since the candle was lit."; } _last = t;
        }
        void Steam(int n) { for (int q = -1; q <= 1; q += 2) Blow(_steam, Cars.TransformPoint(new Vector3(36f, 0.7f, q * 1.5f)), Cars.TransformDirection(new Vector3(0.4f, 0.35f, q * 2.6f)), n / 2 + 1, 0.22f); }

        // ------------------------------------------------ people: out of the doors, over the platform; and back in before it leaves
        Vector3 Door(int i) => Doors[i % Doors.Length].position; Vector3 W(int i) => Ways[i % Ways.Length].position;
        void Alight() { for (int i = 0; i < Folks.Length; i++) { var o = Vector3.Cross(Vector3.up, transform.right).normalized * ((i % 3) * 0.7f - 0.7f); Folks[i].Pace = 1.2f + 0.13f * (i % 4); Folks[i].Go(new[] { Door(i), Door(i) + (W(i) - Door(i)).normalized * 1.6f, W(i) + o, Ways[Ways.Length - 1].position + o }, true, 1.2f + i * 1.7f, true); } }
        void Waiting() { for (int i = 0; i < Folks.Length; i++) { var p = W(i) + transform.right * (i * 1.3f - 3f) * 0.6f; Folks[i].Stand(p, transform.eulerAngles.y + (i % 3 - 1) * 50f, i % 3 == 0 ? "Idle_Talking_Loop" : i % 3 == 1 ? "Idle_FoldArms_Loop" : ""); } }
        void Board() { for (int i = 0; i < Folks.Length; i++) { if (!Folks[i].gameObject.activeSelf) continue; Folks[i].Go(new[] { Folks[i].transform.position, Door(i) }, true, i * 1.1f); } }
    }
}
