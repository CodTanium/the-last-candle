using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// What makes twenty bosses twenty fights. Every boss has a kit: its own moves, its own kin, a change of form at two thirds and at one third of its life,
    /// and some rise a second time. Rules taken from Dark Souls and Elden Ring: a clear signal before every blow, chains with a late last hit,
    /// a long opening after the big moves, and a phase that changes what the hero has to do, not only the numbers.
    /// </summary>
    public sealed partial class EnemyBrain
    {
        public sealed class Kit { public string Kin, Two, Three, Second = ""; public string[] Moves; public Kit(string kin, string two, string three, string moves, string second = "") { Kin = kin; Two = two; Three = three; Moves = moves.Split(' '); Second = second; } }
        /// <summary>Forms: shell (kin guard it), swarm (calls kin, eats them), giant, wraith (blinks), mirror (two false ones), burn (fire where it walks), storm (the sky falls), beast:model (another body).</summary>
        public static readonly Dictionary<string, Kit> Kits = new Dictionary<string, Kit>
        {
            ["rootking"] = new Kit("needle_wasp thorn_shaman", "shell", "beast:vine_brute", "leap pull fan", "The Regent, Uncrowned"), ["iron_leviathan"] = new Kit("drowned_sailor pipe_eel", "swarm", "storm", "pull delay dash beam", "The Captain, Unanchored"),
            ["ashen_abbot"] = new Kit("candle_imp crypt_monk", "shell", "burn", "combo fan delay", "The Abbot, Unburied"), ["bishop_of_moths"] = new Kit("crypt_bat", "swarm", "wraith", "fan pull leap"), ["drowned_admiral"] = new Kit("drowned_one eel_priest", "shell", "giant", "combo dash delay"), ["grave_mother"] = new Kit("thrall crypt_rat", "swarm", "mirror", "beam pull delay"),
            ["rime_abbess"] = new Kit("frozen_monk ice_mite", "wraith", "storm", "fan beam delay", "The Abbess under the Ice"), ["white_mammoth"] = new Kit("snow_goblin sled_thief", "giant", "storm", "dash leap delay"), ["glass_king"] = new Kit("ice_mite rime_knight", "mirror", "shell", "combo beam dash"), ["wolf_queen"] = new Kit("wolf frost_wolfkin", "swarm", "beast:frost_wolfkin", "leap combo dash"),
            ["antlered_elder"] = new Kit("leaf_sprite moss_walker", "shell", "beast:stag_knight", "leap delay pull", "The Elder, Uprooted"), ["spore_king"] = new Kit("sporeling", "swarm", "burn", "pull fan leap"), ["serpent_prophet"] = new Kit("swamp_lizard leaf_sprite", "mirror", "beast:swamp_lizard", "fan beam dash"), ["thorn_regent"] = new Kit("thorn_stalker leaf_sprite", "giant", "shell", "combo delay leap"),
            ["hollow_signal"] = new Kit("static_imp echo_soldier", "wraith", "mirror", "beam dash fan", "The Signal, Unmasked"), ["many_eyed"] = new Kit("rift_crawler eye_cultist", "swarm", "storm", "beam fan pull"), ["star_eater"] = new Kit("puppet static_imp", "giant", "wraith", "pull delay leap"), ["last_librarian"] = new Kit("page_wraith puppet", "shell", "mirror", "fan beam pull"),
            ["furnace_saint"] = new Kit("cog_soldier brass_rat", "burn", "giant", "delay combo pull", "The Saint, Overheated"), ["iron_calf"] = new Kit("bomb_goblin brass_rat", "burn", "beast:forge_bull", "dash leap delay"), ["clock_tyrant"] = new Kit("copper_beetle gear_monk", "mirror", "storm", "combo delay beam"), ["ash_phoenix"] = new Kit("salamander brass_rat", "burn", "swarm", "leap fan beam", "The Phoenix, Reborn"),
        };
        static readonly Kit Plain = new Kit("thrall", "swarm", "burn", "combo leap delay");
        Kit _kit; readonly List<EnemyBrain> _kin = new List<EnemyBrain>(); readonly HashSet<string> _forms = new HashSet<string>(); float _formTick, _shellEnd, _kinCd = 10f, _grow = 1f, _growTo = 1f; bool _second; string _lastMove = ""; GameObject _bubble; string _title;
        public static int Forms, Seconds, Moves; public Kit Mind => _kit; public string Title => _title ?? Def.Name; public bool Shell => _bubble != null; public bool HasSecond => _kit != null && _kit.Second != "" && !_second; public IReadOnlyCollection<string> Shapes => _forms; public int KinAlive => _kin.Count(k => k != null && k.State != AiState.Dead);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetMind() { Forms = Seconds = Moves = 0; }

        void MindStart() { _kit = Kits.TryGetValue(Def.ModelId, out var k) ? k : Plain; Actor.Health.Unyielding = _kit.Second != ""; Actor.Guard = ShellGuard; }
        bool Free => State != AiState.Dead && Actor.Alive && !Actor.Status.CannotAct && !Actor.Health.Staggered;
        Color Soft(float a) => new Color(BossGlow.r, BossGlow.g, BossGlow.b, a);

        // ------------------------------------------------------------------ phases and forms
        void MindTick(float dt)
        {
            CheckPhase(); if (Actor.Health.Unyielding && Actor.Health.Health <= 1.01f) { Rise(); return; }
            if (Mathf.Abs(_grow - _growTo) > 0.001f && Body != null) { _grow = Mathf.MoveTowards(_grow, _growTo, dt * 0.35f); Body.localScale = Vector3.one * _grow; }
            if (_bubble != null) { float s = Actor.Radius * 2.6f * (1f + 0.03f * Mathf.Sin(Time.time * 5f)); _bubble.transform.localScale = new Vector3(s, s * 1.5f, s); if (KinAlive == 0 || Time.time > _shellEnd) { Destroy(_bubble); _bubble = null; Strike.Shock(transform.position + Vector3.up, 6f, Soft(1f), 0.08f, 0.6f); FloatingText.Say(transform.position + Vector3.up * 3f, "THE SHIELD BREAKS", new Color(0.6f, 0.9f, 1f)); Sfx.Play("ice", transform.position, 1f, 0.7f); StopAllCoroutines(); Enter(AiState.Recover); _stateTime = -2.2f; } }
            if ((_formTick -= dt) > 0f || State == AiState.Idle || _target == null) return; _formTick = 0.45f; _kinCd -= 0.45f;
            if (_forms.Contains("burn") && _agent.velocity.sqrMagnitude > 0.4f) Hazard.Fire(transform.position - transform.forward * 1.2f, 1.7f, 4f, 6f + 2f * Tier);
            if (_forms.Contains("storm") && _rainLeft <= 0 && Random.value < 0.4f) { var p = _target.transform.position + (Random.insideUnitSphere * 7f).WithY(0f); if (NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas)) GroundStrike.At(h.position, 1.8f, 1.1f, Blow(0.5f), Actor, BossGlow); }
            if (_forms.Contains("swarm")) { if (_kinCd <= 0f && KinAlive < 3) { _kinCd = 13f; Call(2 + (BossPhase > 2 ? 1 : 0)); } foreach (var k in _kin) if (k != null && k.State != AiState.Dead && k._life > 9f && (k.transform.position - transform.position).magnitude < Actor.Radius + 2.5f) { k.Actor.Health.Apply(new DamageResult { Amount = 1e6f }); Actor.Health.Heal(Actor.Health.Max * 0.02f); FloatingText.Heal(transform.position + Vector3.up * 3f, Actor.Health.Max * 0.02f); Strike.Ghost(Visual?.gameObject, new Color(0.3f, 1f, 0.4f), 0.5f); break; } }
        }
        float _life;
        void CheckPhase()
        {
            int p = Mathf.Max(BossPhase, BossPhases.PhaseFor(Actor.Health.Fraction)); if (p == BossPhase || _second) return; BossPhase = p;
            Actor.Stats.Add(new StatMod(StatId.AttackSpeed, 0f, 0.14f, "phase")); Actor.Stats.Add(new StatMod(StatId.MoveSpeed, 0f, 0.12f, "phase")); Roar(1.6f); BossPhaseChanged?.Invoke(this, p); Shape(p == 2 ? _kit.Two : _kit.Three);
        }
        /// <summary>A break both sides can read: it cannot be hurt, throws the hero back a little and shows what it became.</summary>
        void Roar(float t)
        {
            StopAllCoroutines(); if (_tele != null) { _tele.Cancel(); _tele = null; } if (Body != null) Body.localPosition = Vector3.zero; Actor.Health.InvulnerableTime = t; Visual?.Shout(0.6f); CameraRig.Shake(0.8f); Sfx.Play("boss_phase", transform.position, 1f, 0.6f); Fx.Ring(transform.position, 7f, Soft(1f)); for (int i = 0; i < 3; i++) Strike.Shock(transform.position + Vector3.up * (0.5f + i), 5f + 2f * i, Soft(0.9f), 0.08f, 0.6f + 0.15f * i); FlashLight.At(transform.position + Vector3.up * 4f, BossGlow, 60f, 16f, 0.9f);
            var pc = PlayerController.Instance; if (pc != null) { var d = Flat(pc.transform.position - transform.position); if (d.magnitude < 7f) pc.Actor.Knockback += d.normalized * 9f; } Enter(AiState.Recover); _stateTime = -t;
        }
        public void Shape(string form)
        {
            Forms++; string kind = form.Split(':')[0]; _forms.Add(kind); string say = "";
            switch (kind)
            {
                case "shell": say = "Its kin guard it: slay them first"; Call(4); _shellEnd = Time.time + 28f; if (_bubble == null) { _bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(_bubble.GetComponent<Collider>()); _bubble.name = "shell"; _bubble.transform.SetParent(transform, false); _bubble.transform.localPosition = Vector3.up * Actor.Radius * 1.6f; var r = _bubble.GetComponent<MeshRenderer>(); r.sharedMaterial = Strike.GhostMat != null ? Strike.GhostMat : Fx.AddMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", Soft(0.35f)); b.SetColor("_Color", Soft(0.35f)); r.SetPropertyBlock(b); } break;
                case "swarm": say = "It calls its kin, and feeds on them"; _kinCd = 13f; Call(3); break;
                case "giant": say = "It grows"; _growTo = 1.28f; Actor.Stats.Add(new StatMod(StatId.Damage, 0.2f, 0f, "form")); Actor.Stats.Add(new StatMod(StatId.MaxPoise, 0f, 0.6f, "form")); Actor.Radius *= 1.15f; break;
                case "wraith": say = "It is no longer all here"; Dye(new Color(BossGlow.r, BossGlow.g, BossGlow.b) * 0.55f); break;
                case "mirror": say = "Three stand where one stood"; Mirror(); break;
                case "burn": say = "The ground burns under its feet"; Dye(BossGlow * 0.45f); break;
                case "storm": say = "The sky comes down"; _rainLeft = 8; break;
                case "beast": say = "The skin tears"; Reskin(form.Split(':')[1]); Actor.Stats.Add(new StatMod(StatId.MoveSpeed, 0f, 0.35f, "form")); Actor.Stats.Add(new StatMod(StatId.AttackSpeed, 0f, 0.12f, "form")); break;
            }
            if (say != "") Hud.Toast(say);
        }
        void Dye(Color c) { Actor.SetTint(c * 0.5f); var l = new GameObject("form light").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = Vector3.up * 3f; l.type = LightType.Point; l.color = BossGlow; l.range = 11f; l.intensity = 26f; l.shadows = LightShadows.None; }
        /// <summary>Another body in the same place: smoke, a flash, and the beast stands there.</summary>
        void Reskin(string model)
        {
            if (Body == null) return; for (int i = 0; i < 6; i++) Particles.Puff(transform.position + Vector3.up * i + (Random.insideUnitSphere * 1.5f).WithY(0f), 2.5f); FlashLight.At(transform.position + Vector3.up * 3f, BossGlow, 90f, 18f, 0.6f); var v = CharacterVisual.Attach(Body, model, Def.Height * Spawner.BossSize * 0.92f / 1.8f, Color.Lerp(Color.white, BossGlow, 0.25f)); if (v != null) Visual = v;
        }
        void Mirror()
        {
            EnemyDef.Defaults["boss_echo"] = new EnemyDef { Id = "boss_echo", Name = "Echo of " + Def.Name, Role = EnemyRole.Brute, Model = Def.ModelId, Fallback = "ghoul", Health = 95f, Armor = 10f, Poise = 60f, Mass = 6f, MoveSpeed = Def.MoveSpeed * 1.05f, AttackRange = 4.5f, Damage = Def.Damage * 0.5f, Windup = 1.1f, AttackCooldown = 2.6f, Force = 6f, SightRange = 40f, Xp = 5f, Height = Def.Height * Spawner.BossSize * 0.8f };
            for (int i = 0; i < 2; i++) { var e = Spawner.SpawnEnemy("boss_echo", transform.position + transform.right * (i == 0 ? 5f : -5f), null, null, Tier); e._target = _target; e._echo = true; _kin.Add(e); }
        }
        bool _echo;
        void Call(int n)
        {
            var ids = _kit.Kin.Split(' '); _kin.RemoveAll(k => k == null || k.State == AiState.Dead); CameraRig.Shake(0.3f); for (int i = 0; i < n; i++) { var at = transform.position + Quaternion.Euler(0, i * 360f / n + 30f, 0) * Vector3.forward * (Actor.Radius + 2.4f); if (!NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas)) continue; Fx.Ring(h.position, 1.3f, Soft(0.9f)); Particles.Puff(h.position, 1.5f); var e = Spawner.SpawnEnemy(ids[i % ids.Length], h.position, null, null, Tier); e.Small = true; e._target = _target; _kin.Add(e); }
        }
        bool ShellGuard(Actor by, ref HitSpec h) { if (_bubble == null) return false; Strike.Shock(transform.position + Vector3.up * 1.5f, 3f, Soft(0.8f), 0.05f, 0.3f, true); if (Time.time > _wardAt) { _wardAt = Time.time + 1.2f; FloatingText.Say(transform.position + Vector3.up * 3f, $"SHIELDED ({KinAlive})", new Color(0.6f, 0.85f, 1f)); } Sfx.Play("ice", transform.position, 0.4f, 1.5f); return true; }

        /// <summary>It was dead. It gets up again, once: with less life, another name and everything it can do.</summary>
        void Rise()
        {
            Actor.Health.Unyielding = false; _second = true; Seconds++; BossPhase = 3; Actor.Health.Revive(0.55f); if (_bubble != null) { Destroy(_bubble); _bubble = null; } _title = _kit.Second; Roar(3f); Hud.Banner(_kit.Second); Hud.Toast("It is not over"); Efk.Arrive(transform.position); _growTo = Mathf.Max(_growTo, 1.12f); _forms.Add("burn"); _forms.Add("storm"); Dye(BossGlow * 0.6f);
            foreach (var k in _kin) if (k != null && k.State != AiState.Dead) k.Actor.Health.Apply(new DamageResult { Amount = 1e6f });
        }
        void MindEnd() { StopAllCoroutines(); if (_bubble != null) Destroy(_bubble); foreach (var k in _kin) if (k != null && k.State != AiState.Dead) { Particles.Puff(k.transform.position, 1.5f); k.Actor.Health.Apply(new DamageResult { Amount = 1e6f }); } }

        // ------------------------------------------------------------------ moves
        /// <summary>Its own moves come more than half of the time and never twice in a row; the rest is what every boss can do.</summary>
        bool PickMove(Vector3 tp, ref float windup)
        {
            if (_forms.Contains("wraith") && Random.value < 0.35f) Blink(); float dist = Flat(tp - transform.position).magnitude; if (Random.value > 0.5f + 0.08f * BossPhase) return false; var can = _kit.Moves.Where(m => m != _lastMove).ToList(); if (_forms.Contains("beast")) { can.Add("leap"); can.Add("combo"); } if (dist > 9f) can.RemoveAll(m => m == "combo"); if (can.Count == 0) return false;
            _lastMove = can[Random.Range(0, can.Count)]; Moves++; _attackKind = _lastMove; _teleRadius = 0f; windup = 0.05f; return true;
        }
        void Blink() { var pc = PlayerController.Instance; if (pc == null) return; var to = pc.transform.position + Quaternion.Euler(0, Random.Range(70f, 290f), 0) * pc.transform.forward * 5f; if (!NavMesh.SamplePosition(to, out var h, 2.5f, NavMesh.AllAreas)) return; Strike.Ghost(Visual != null ? Visual.gameObject : null, Soft(0.8f), 0.8f); Strike.Shock(transform.position + Vector3.up, 3f, Soft(0.9f), 0.06f, 0.4f); _agent.Warp(h.position); Strike.Shock(h.position + Vector3.up, 3f, Soft(0.9f), 0.06f, 0.4f); Face(pc.transform.position, 1f); }
        public bool Acting => State == AiState.Recover && _stateTime < -15f;
        /// <summary>For tests: do this move now.</summary>
        public void Play(string move) { _target ??= PlayerController.Instance?.Actor; Move(move); }
        bool Move(string m)
        {
            IEnumerator r = m switch { "combo" => Combo(), "leap" => Leap(), "dash" => Dashes(), "beam" => Beam(), "delay" => Late(), "pull" => Pull(), "fan" => Fan(), _ => null }; if (r == null) return false; Enter(AiState.Recover); _stateTime = -30f; StartCoroutine(r); return true;
        }
        /// <summary>The opening after a big move: longer for heavier ones, shorter in later phases.</summary>
        void Open(float t) { _attackCd = Def.AttackCooldown * 0.6f; Enter(AiState.Recover); _stateTime = -t * (1.1f - 0.12f * BossPhase); }
        void Broken() { if (State == AiState.Dead) return; if (Body != null) Body.localPosition = Vector3.zero; Open(0.4f); }
        void Glint(Color c) => Strike.Glint(transform.position + Vector3.up * (Actor.Radius * 2f + 0.9f) + transform.forward * 0.5f, c); static readonly Color Now = new Color(1f, 0.85f, 0.4f);
        Vector3 Hero => PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
        void HitArc(Vector3 at, Vector3 fwd, float r, float arc, float k, string look) { string was = _attackKind; _attackKind = look; DealArea(Blow(k), at, fwd, r, arc); _attackKind = was; }

        /// <summary>Two to four cuts while it walks into the hero; the last one comes late, for those who roll too early.</summary>
        IEnumerator Combo()
        {
            int n = 2 + (BossPhase >= 2 ? 1 : 0) + (_second || _forms.Contains("beast") ? 1 : 0); float s = Actor.Stats[StatId.AttackSpeed]; for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; float w = (last ? 1.05f : i == 0 ? 0.7f : 0.48f) / Mathf.Lerp(1f, s, 0.6f); Face(Hero, 1f); var f = transform.forward; float r = last ? 10.5f : 9f, arc = last ? 100f : 170f; Telegraph.Show(transform.position + f * 1.6f, f, r, arc, w); if (last) Visual?.Heavy(w); else Visual?.Swing(i % 2, w); float t = 0f; bool g = false;
                while (t < w) { t += Time.deltaTime; if (!Free) { Broken(); yield break; } if (_agent.isOnNavMesh) _agent.Move(f * 1.6f / w * Time.deltaTime); if (!g && t > w - 0.26f) { g = true; Glint(Now); } yield return null; } HitArc(transform.position, f, r, arc, last ? 1.15f : 0.7f, "sweep"); Sfx.Play("swing", transform.position, 1f, last ? 0.5f : 0.75f); yield return new WaitForSeconds(0.12f);
            }
            Open(1.5f);
        }
        /// <summary>Up, over, down on the hero; a ring runs out from the crater.</summary>
        IEnumerator Leap()
        {
            const float w = 1.15f; var pc = PlayerController.Instance; var to = Hero + (pc != null ? pc.PlanarVelocity * 0.3f : Vector3.zero); if (NavMesh.SamplePosition(to, out var h, 3f, NavMesh.AllAreas)) to = h.position; var from = transform.position; Face(to, 1f); Telegraph.Show(to, Vector3.forward, 5.5f, 360f, w); Visual?.Leap(w); Sfx.Play("swing", from, 1f, 0.4f); float t = 0f, done = 0f;
            while (t < w) { t += Time.deltaTime; if (State == AiState.Dead) yield break; float k = Mathf.Clamp01((t - 0.4f) / (w - 0.4f)); if (_agent.isOnNavMesh) _agent.Move((to - from) * (k - done)); done = k; if (Body != null) Body.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI) * 6.5f; yield return null; }
            if (Body != null) Body.localPosition = Vector3.zero; CameraRig.Shake(0.7f); HitArc(transform.position, Vector3.forward, 5.5f, 360f, 1.2f, "slam"); for (int i = 0; i < 6; i++) Particles.Puff(transform.position + Quaternion.Euler(0, i * 60f, 0) * Vector3.forward * 3f, 2f);
            if (BossPhase >= 2) { int n = 14; for (int i = 0; i < n; i++) Telegraph.Show(transform.position + Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward * 8f, Vector3.forward, 1.7f, 360f, 0.6f); var c = transform.position; yield return new WaitForSeconds(0.6f); if (State == AiState.Dead) yield break; Strike.Shock(c + Vector3.up * 0.5f, 9.5f, Soft(1f), 0.07f, 0.5f); float d = Flat(Hero - c).magnitude; if (d > 6.2f && d < 9.8f) PlayerController.Instance.Actor.TakeHit(Blow(0.7f), Actor, c); }
            Open(1.7f);
        }
        /// <summary>Straight through the hall, up to three times; each run is marked first.</summary>
        IEnumerator Dashes()
        {
            for (int i = 0; i < BossPhase; i++)
            {
                float w = i == 0 ? 0.85f : 0.6f; Face(Hero, 1f); var f = transform.forward; for (int k = 0; k < 6; k++) Telegraph.Show(transform.position + f * (2f + k * 2.6f), f, 2.2f, 360f, w); Visual?.Heavy(w + 0.2f); float t = 0f; bool g = false; while (t < w) { t += Time.deltaTime; if (!Free) { Broken(); yield break; } if (!g && t > w - 0.26f) { g = true; Glint(Now); } yield return null; }
                bool hit = false; Sfx.Play("swing", transform.position, 1f, 0.45f); t = 0f; while (t < 0.55f) { t += Time.deltaTime; if (State == AiState.Dead) yield break; if (_agent.isOnNavMesh) _agent.Move(f * 28f * Time.deltaTime); if (Random.value < Time.deltaTime * 30f) Particles.Puff(transform.position, 1.6f); if (!hit && Flat(Hero - transform.position).magnitude < Actor.Radius + 1.1f) { hit = true; PlayerController.Instance.Actor.TakeHit(Blow(1.1f), Actor, transform.position); CameraRig.Shake(0.5f); } yield return null; }
                if (_forms.Contains("burn")) for (int k = 0; k < 4; k++) Hazard.Fire(transform.position - f * k * 3f, 1.6f, 3.5f, 6f); yield return new WaitForSeconds(0.2f);
            }
            Open(1.6f);
        }
        /// <summary>A line of light that turns; run with it or through it.</summary>
        IEnumerator Beam()
        {
            Face(Hero, 1f); var f = transform.forward; float side = Random.value < 0.5f ? 1f : -1f; const float w = 1.0f, len = 13f; Telegraph.Show(transform.position, f, len, 130f, w); Visual?.Shout(w); float t = 0f; while (t < w) { t += Time.deltaTime; if (!Free) { Broken(); yield break; } yield return null; } Glint(BossGlow); float next = 0f, run = 0f, dur = 1.5f; Sfx.Play("boss_phase", transform.position, 0.7f, 1.7f);
            var line = new GameObject("beam").AddComponent<LineRenderer>(); line.sharedMaterial = Fx.AddMat; line.positionCount = 2; line.startWidth = 1.1f; line.endWidth = 0.7f; line.startColor = Soft(1f); line.endColor = Soft(0.4f); line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Destroy(line.gameObject, dur + 0.3f);
            while (run < dur) { run += Time.deltaTime; if (!Free) { Destroy(line.gameObject); Broken(); yield break; } var d = Quaternion.Euler(0, side * Mathf.Lerp(-68f, 68f, run / dur), 0) * f; var o = transform.position + Vector3.up * 1.3f; line.SetPosition(0, o + d * Actor.Radius); line.SetPosition(1, o + d * len); transform.rotation = Quaternion.LookRotation(d); if (run > next) { next = run + 0.11f; Strike.Ground(transform.position + d * Random.Range(4f, len), 0.8f, BossGlow); } var v = Flat(Hero - transform.position); float along = Vector3.Dot(v, d); if (along > 0f && along < len && (v - d * along).magnitude < 0.85f && Time.time > _beamAt) { _beamAt = Time.time + 0.7f; PlayerController.Instance.Actor.TakeHit(Blow(0.9f), Actor, transform.position); } yield return null; }
            Open(1.4f);
        }
        float _beamAt;
        /// <summary>The weapon goes up and stays there: nobody knows how long, but the glint always comes a quarter of a second before.</summary>
        IEnumerator Late()
        {
            float w = Random.Range(1.1f, 2.1f); Visual?.Heavy(w); float t = 0f; bool g = false; Telegraph tele = null; Vector3 at = Hero; while (t < w) { t += Time.deltaTime; if (!Free) { if (tele != null) tele.Cancel(); Broken(); yield break; } if (t < w - 0.55f) Face(Hero, Time.deltaTime); else if (tele == null) { at = transform.position + transform.forward * Mathf.Min(6.5f, Flat(Hero - transform.position).magnitude); tele = Telegraph.Show(at, Vector3.forward, 6f, 360f, w - t); } if (!g && t > w - 0.27f) { g = true; Glint(new Color(1f, 0.3f, 0.1f)); } yield return null; }
            CameraRig.Shake(0.8f); HitArc(at, Vector3.forward, 6f, 360f, 1.6f, "slam"); if (BossPhase >= 2) for (int i = 0; i < 5; i++) GroundStrike.At(at + transform.forward * (3f + i * 2.4f), 1.5f, 0.35f + i * 0.1f, Blow(0.6f), Actor, BossGlow); Open(1.9f);
        }
        /// <summary>It draws the hero in, then bursts: run against the pull or roll away.</summary>
        IEnumerator Pull()
        {
            const float w = 1.7f; Telegraph.Show(transform.position, Vector3.forward, 7f, 360f, w); Visual?.Shout(w); Sfx.Play("boss_phase", transform.position, 0.8f, 0.45f); float t = 0f, ring = 0f; while (t < w) { t += Time.deltaTime; if (!Free) { Broken(); yield break; } var pc = PlayerController.Instance; if (pc != null) { var d = Flat(transform.position - pc.transform.position); if (d.magnitude < 15f && d.magnitude > 2f) pc.Actor.Knockback += d.normalized * 26f * Time.deltaTime; } if (t > ring) { ring = t + 0.28f; Strike.Shock(transform.position + Vector3.up * 0.4f, 9f - t * 3f, Soft(0.7f), 0.05f, 0.35f); } yield return null; }
            Glint(new Color(1f, 0.3f, 0.1f)); HitArc(transform.position, Vector3.forward, 7f, 360f, 1.4f, "nova"); CameraRig.Shake(0.8f); Open(1.8f);
        }
        /// <summary>Three fans of bolts; the gaps move.</summary>
        IEnumerator Fan()
        {
            for (int k = 0; k < 2 + BossPhase / 2; k++) { Face(Hero, 1f); Visual?.Shout(0.45f); yield return new WaitForSeconds(0.45f); if (!Free) { Broken(); yield break; } int n = 5 + BossPhase; for (int i = 0; i < n; i++) Projectile.Fire(transform.position + Vector3.up * 1.2f + transform.forward * Actor.Radius, Quaternion.Euler(0, (i - (n - 1) / 2f) * 13f + (k % 2) * 6.5f, 0) * transform.forward, 11f, Blow(0.5f), Actor, BossGlow); Sfx.Play("fire", transform.position, 0.8f, 0.9f + k * 0.1f); }
            Open(1.1f);
        }
    }
}
