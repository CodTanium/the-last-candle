using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// Enemy AI (guide Part 9.4): idle/patrol -> detect -> chase -> attack (telegraphed) -> recover, ranged keep distance,
    /// at most 3 melee attackers at once (attack tokens) so crowds circle instead of stacking, stagger on poise break,
    /// knockback through NavMeshAgent.Move so enemies never leave the mesh. Elites add affix behaviour; bosses add phases.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Actor))]
    public sealed partial class EnemyBrain : MonoBehaviour
    {
        public string EnemyId = "husk";
        public EliteAffix[] Affixes = new EliteAffix[0];
        public Vector3[] PatrolPoints = new Vector3[0];
        public Transform Body;
        public CharacterVisual Visual;

        public EnemyDef Def { get; private set; }
        public AiState State { get; private set; } = AiState.Idle;
        public Actor Actor { get; private set; }
        public int BossPhase { get; private set; } = 1;
        public int Tier = 1; /// <summary>One of the crowd round the real pack: falls fast, hits softer, gives less.</summary>
        public bool Lesser;
        /// <summary>The room it lives in: when one sees the hero, its neighbours hear it.</summary>
        [System.NonSerialized] public RoomZone Pack;
        float _wanderAt;
        public bool IsElite => Affixes != null && Affixes.Length > 0;
        /// <summary>How far its blows reach; a boss is a giant and reaches further.</summary>
        float Range => Def.AttackRange * (IsBoss ? 2.2f : 1f);
        public bool IsBoss => Def != null && Def.Role == EnemyRole.Boss;
        public static event System.Action<EnemyBrain, int> BossPhaseChanged;
        public static event System.Action<EnemyBrain> Killed;

        NavMeshAgent _agent; Actor _target;
        float _stateTime, _attackCd, _repath, _summonCd = 6f, _trailCd, _strafeSign = 1f;
        int _patrolIdx; bool _hasToken;
        Telegraph _tele; Vector3 _telePos, _teleFwd; float _teleRadius, _teleArc; string _attackKind = "swing";
        static readonly HashSet<EnemyBrain> Tokens = new HashSet<EnemyBrain>();
        const int MaxMeleeTokens = 4;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            Actor = GetComponent<Actor>();
        }

        void Start()
        {
            Def = EnemyDef.Defaults.TryGetValue(EnemyId, out var d) ? d : EnemyDef.Defaults["husk"];
            var stats = Def.ToStats();
            Elites.ApplyAll(stats, Affixes);
            stats.Add(new StatMod(StatId.MaxHealth, 0f, Realm.Health * (IsBoss ? 1.45f : Lesser ? 0.38f : 1f) - 1f, "tier")); stats.Add(new StatMod(StatId.Damage, Realm.Damage * (Lesser ? 0.55f : 1f) - 1f, 0f, "tier"));
            Actor.Init(stats);
            Actor.Team = Team.Enemy; Actor.DisplayName = IsElite ? $"{Def.Name} ({string.Join(", ", Affixes)})" : Def.Name;
            Actor.XpValue = Def.Xp * 1.9f * (1f + 0.35f * (CryptRoom.Depth - 1)) * (IsElite ? 3f : Lesser ? 0.34f : 1f);
            Actor.Radius = Def.Role == EnemyRole.Boss ? 2.3f : Def.Role == EnemyRole.Brute ? 0.8f : 0.45f;
            if (IsElite) { var ec = EliteColor(Affixes[0]); Actor.SetTint(ec * 0.09f); var aura = new GameObject("aura").AddComponent<Light>(); aura.transform.SetParent(transform, false); aura.transform.localPosition = Vector3.up * 0.7f; aura.type = LightType.Point; aura.color = ec; aura.range = 4.5f; aura.intensity = 5f; aura.shadows = LightShadows.None; }
            if (IsBoss) { var glow = new GameObject("boss light").AddComponent<Light>(); glow.transform.SetParent(transform, false); var side = Quaternion.Inverse(transform.rotation) * -CameraRig.Forward; glow.transform.localPosition = side * (Actor.Radius + 3.5f) + Vector3.up * 8f; glow.type = LightType.Point; glow.color = Color.Lerp(new Color(1f, 0.72f, 0.5f), BossGlow, 0.35f); glow.range = 16f; glow.intensity = 55f; glow.shadows = LightShadows.None; }   // so the giant is seen in a dark hall
            if (Small) { stats.Add(new StatMod(StatId.MaxHealth, 0f, -0.65f, "small")); stats.Add(new StatMod(StatId.Damage, -0.4f, 0f, "small")); transform.localScale = Vector3.one * 0.68f; Actor.Health.Revive(1f); }
            if (Has(EliteAffix.Shielded)) Actor.Guard = Ward; if (Buried) foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            if (IsBoss) MindStart(); if (_echo) { Actor.SetTint(BossGlow * 0.25f); }
            Actor.OnHit += OnHit;
            Actor.OnDeath += OnDeath;
            _agent.speed = stats[StatId.MoveSpeed];
            _agent.acceleration = 30f; _agent.angularSpeed = 720f;
            _agent.stoppingDistance = Def.KeepDistance > 0 ? Def.KeepDistance : Range * 0.8f;
            _agent.radius = Mathf.Min(1.4f, Actor.Radius);
            _agent.avoidancePriority = Def.Role == EnemyRole.Boss ? 10 : Def.Role == EnemyRole.Brute ? 30 : 50 + Random.Range(0, 20);
            _attackCd = Random.Range(0.2f, 1f);
            _strafeSign = Random.value < 0.5f ? -1f : 1f;
            if (PatrolPoints.Length > 0) State = AiState.Patrol;
        }

        static Color EliteColor(EliteAffix a) => a switch
        {
            EliteAffix.Swift => new Color(0.2f, 0.9f, 1f), EliteAffix.Brutal => new Color(1f, 0.2f, 0.1f),
            EliteAffix.Warded => new Color(0.9f, 0.9f, 0.3f), EliteAffix.MoltenTrail => new Color(1f, 0.45f, 0f),
            EliteAffix.Summoner => new Color(0.6f, 0.2f, 1f), EliteAffix.Shielded => new Color(0.35f, 0.65f, 1f), EliteAffix.Volatile => new Color(1f, 0.75f, 0.1f), EliteAffix.Splitter => new Color(0.4f, 1f, 0.35f), _ => new Color(0.6f, 0f, 0.2f)
        };

        BodyMotion _motion;
        void OnHit(Actor attacker, DamageResult r, HitReaction reaction)
        {
            if (_motion == null) _motion = BodyMotion.On(Visual, IsBoss ? 2.4f : Def.Role == EnemyRole.Brute ? 1.6f : 1f); if (_motion != null) _motion.Kick(attacker != null ? transform.position - attacker.transform.position : -transform.forward, 0.6f + r.Weight * 0.9f + (r.Crit ? 0.5f : 0f));
            if (_target == null && attacker != null) _target = attacker;   // aggro on hit
            if (reaction == HitReaction.Stagger) { Enter(AiState.Stagger); if (Visual != null) { if (r.Weight >= 0.7f && !IsBoss) Visual.Act(CharacterVisual.Move.Knock, 0.3f); else Visual.Act(CharacterVisual.Move.HitHead, 0.3f); } }
            else if (reaction == HitReaction.Flinch && State != AiState.Windup && Def.Role != EnemyRole.Boss) Visual?.Hit();   // flinch on every hit, but never cancels a telegraphed attack
        }

        // ---- MasimousII monster mods
        [System.NonSerialized] public bool Small, Buried; int _ward = 3; float _wardAt, _rise = -1f; bool _glint;
        bool Has(EliteAffix a) => Affixes != null && System.Array.IndexOf(Affixes, a) >= 0;
        bool Ward(Actor by, ref HitSpec h)
        {
            if (by == null || by.Team != Team.Player) return false; if (_ward <= 0) { if (Time.time < _wardAt) return false; _ward = 3; }
            _ward--; if (_ward == 0) { _wardAt = Time.time + 6f; FloatingText.Say(transform.position + Vector3.up * 2.4f, "WARD BROKEN", new Color(0.5f, 0.8f, 1f)); } var c = new Color(0.35f, 0.7f, 1f, 0.6f); Strike.Shock(transform.position + Vector3.up, 1.8f, c, 0.07f, 0.35f, true); Strike.Ghost(Visual?.gameObject, c * 1.5f, 0.25f); Sfx.Play("ice", transform.position, 0.8f, 1.2f); _target ??= by; return true;
        }
        /// <summary>Ambush: waits under the floor, bursts out when the hero is close.</summary>
        bool Buried_Tick()
        {
            if (!Buried) return false; Actor.Health.InvulnerableTime = 0.2f; Stop(); var pc = PlayerController.Instance; if (pc == null) return true;
            if (_rise < 0f) { if ((pc.transform.position - transform.position).sqrMagnitude > 30f) return true; _rise = 0f; Strike.Ground(transform.position, 1.1f, new Color(0.6f, 0.75f, 0.4f)); CameraRig.Shake(0.2f); foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true; _target = pc.Actor; }
            _rise += Time.deltaTime; float k = Mathf.Clamp01(_rise / 0.45f); Body.localPosition = Vector3.down * 1.9f * (1f - k) * (1f - k); if (k < 1f) return true; Body.localPosition = Vector3.zero; Buried = false; return false;
        }
        void LastWish()
        {
            if (_fell != null) return; if (Has(EliteAffix.Volatile)) VolatileCorpse.Arm(transform.position, 3.4f, 22f + 8f * Tier);
            if (Has(EliteAffix.Splitter) && !Small) for (int i = 0; i < 2; i++) { var e = Spawner.SpawnEnemy(EnemyId, transform.position + Quaternion.Euler(0, i * 180f + 40f, 0) * Vector3.forward * 1.1f, null, null, Tier); e.Small = true; e._target = _target; e.Pack = Pack; if (Pack != null) Pack.Alive.Add(e); }
        }

        /// <summary>A neighbour shouted: come and help.</summary>
        public void Hear(Actor target) { if (_target == null && State != AiState.Dead) _target = target; }

        /// <summary>Knocked towards a hole in the floor: over the edge it goes. Bosses are too heavy.</summary>
        bool FallIntoPit()
        {
            float v = Actor.Knockback.magnitude; if (v < 2.2f || IsBoss || DeathPit.All.Count == 0) return false;
            var dir = Flat(Actor.Knockback).normalized; var pit = DeathPit.At(transform.position + dir * (Actor.Radius + 0.75f)); if (pit == null) return false;
            DeathPit.Kills++; _fell = pit; Actor.Knockback = dir * Mathf.Max(5f, v); Actor.Health.Apply(new DamageResult { Amount = 1e6f }); Hud.Toast(pit.Lava ? "Burned in the lava!" : "Into the abyss!");
            return true;
        }
        DeathPit _fell; bool _bodyDone, _ragdoll;

        void OnDeath(Actor a)
        {
            Enter(AiState.Dead);
            Visual?.Dead(true);
            // layer 2 death physics: the killing blow throws the body (lighter = further), then gravity + ground friction
            _deathVel = Actor.Knockback * 1.3f + Vector3.up * Mathf.Clamp(Actor.Knockback.magnitude * 0.5f, 1.5f, 6f);
            _groundY = transform.position.y;   // the killing blow's knockback arrives after this event: DeathAnim picks it up
            ReleaseToken();
            if (_tele != null) _tele.Cancel();
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (IsBoss) MindEnd(); LastWish(); if (!Small && !_echo && (!Lesser || Random.value < 0.3f)) LootDrop.Spawn(transform.position, IsBoss, IsElite, transform.position + Vector3.up);
            if (IsBoss && !_echo) { var hoard = transform.position; if (!SetHoard.Drop(5, hoard, 0.02f) && !SetHoard.Drop(4, hoard, 0.06f)) SetHoard.Drop(3, hoard, 0.1f); }
            Killed?.Invoke(this);
            PlayerController.Instance?.OnEnemyDown(this);
        }

        void Enter(AiState s) { if (State == AiState.Dead) return; State = s; _stateTime = 0f; if (s != AiState.Windup && _tele != null) { _tele.Cancel(); _tele = null; } }

        void Update()
        {
            float dt = Time.deltaTime;
            if (State == AiState.Dead) { DeathAnim(dt); return; }
            _stateTime += dt; _attackCd -= dt; _repath -= dt;
            if (_agent.isOnNavMesh) _agent.speed = Actor.Stats[StatId.MoveSpeed] * Actor.Status.MoveFactor;

            if (Buried_Tick()) return; if (FallIntoPit()) return;
            if (Rush(dt)) return; _life += dt; if (IsBoss) { MindTick(dt); BossRain(dt); }
            if (Actor.Knockback.sqrMagnitude > 0.01f && _agent.isOnNavMesh) _agent.Move(Actor.Knockback * dt);   // stays on the navmesh
            if (Actor.Status.CannotAct) { Stop(); if (_tele != null) { _tele.Cancel(); _tele = null; State = AiState.Recover; } return; }

            Affixes_Tick(dt);
            if (_target == null || !_target.Alive) { _target = FindTarget(); if (_target != null && Pack != null) Pack.Alarm(transform.position, _target); }

            switch (State)
            {
                case AiState.Idle: Stop(); if (_target != null) Enter(AiState.Chase); break;
                case AiState.Patrol: Patrol(); if (_target != null) Enter(AiState.Chase); break;
                case AiState.Chase: Chase(); break;
                case AiState.Reposition: Reposition(); break;
                case AiState.Windup: Windup(); break;
                case AiState.Recover:
                    Stop();
                    if (_stateTime >= Def.Recovery / Actor.Stats[StatId.AttackSpeed]) { ReleaseToken(); Enter(AiState.Chase); }
                    break;
                case AiState.Stagger:
                    Stop(); ReleaseToken();
                    if (!Actor.Health.Staggered) Enter(AiState.Chase);
                    break;
            }
            AnimateBody(dt);
        }

        Actor FindTarget()
        {
            var p = PlayerController.Instance;
            if (p == null || !p.Actor.Alive) return null;
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (d > Def.SightRange) return null;
            // line of sight: walls block detection (not for bosses, they own the arena)
            if (!IsBoss && Physics.Linecast(transform.position + Vector3.up, p.transform.position + Vector3.up, out var hit, Physical.Solid, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<Actor>() == null) return null;
            return p.Actor;
        }

        void Patrol()
        {
            if (PatrolPoints.Length == 0 || !_agent.isOnNavMesh) return;
            if (Time.time < _wanderAt) { Stop(); return; }   // stands, looks around, walks on
            _agent.isStopped = false; _agent.speed *= 0.4f;
            if (!_agent.pathPending && _agent.remainingDistance < 0.5f) { _wanderAt = Time.time + Random.Range(1f, 4f); _patrolIdx = (_patrolIdx + 1) % PatrolPoints.Length; _agent.SetDestination(PatrolPoints[_patrolIdx]); }
        }

        void Chase()
        {
            if (_target == null) { Enter(PatrolPoints.Length > 0 ? AiState.Patrol : AiState.Idle); return; }
            var tp = _target.transform.position;
            float dist = Flat(tp - transform.position).magnitude - _target.Radius;
            bool ranged = Def.KeepDistance > 0f;

            if (ranged && dist < Def.KeepDistance * 0.6f && _attackCd > -1.2f) { Enter(AiState.Reposition); return; }   // cornered for over a second: shoot instead
            // gap closer: the bigger ones run you down in a straight, marked line
            if (!ranged && !IsBoss && dist > 3.6f && dist < 7.5f && _attackCd <= 0f && Def.Role != EnemyRole.Swarm && Random.value < 0.5f * Time.deltaTime * 2f && !NavMesh.Raycast(transform.position, tp, out _, NavMesh.AllAreas)) { BeginCharge(tp); return; }
            bool inRange = dist <= Range;
            if (inRange && _attackCd <= 0f && (ranged || IsBoss || TryTakeToken())) { BeginAttack(); return; }

            if (!_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            if (inRange && !ranged && !IsBoss && !_hasToken)
            {
                // no token: circle at the edge instead of pushing into the player (readable crowds)
                var side = Vector3.Cross(Vector3.up, Flat(transform.position - tp).normalized) * _strafeSign;
                if (_repath <= 0f) { _agent.SetDestination(tp + Flat(transform.position - tp).normalized * (Range + 1.2f) + side * 1.5f); _repath = 0.5f; }
                return;
            }
            if (_repath <= 0f) { _agent.SetDestination(tp); _repath = 0.2f; }
            if (ranged && inRange) { Stop(); Face(tp, Time.deltaTime); }
        }

        void Reposition()
        {
            if (_target == null || !_agent.isOnNavMesh) { Enter(AiState.Chase); return; }
            var away = Flat(transform.position - _target.transform.position).normalized;
            var dest = transform.position + away * 4f + Vector3.Cross(Vector3.up, away) * _strafeSign * 2f;
            if (NavMesh.SamplePosition(dest, out var hit, 3f, NavMesh.AllAreas)) { _agent.isStopped = false; _agent.SetDestination(hit.position); }
            if (_stateTime > 1.2f) Enter(AiState.Chase);
        }

        bool TryTakeToken()
        {
            if (_hasToken) return true;
            Tokens.RemoveWhere(b => b == null || b.State == AiState.Dead);
            if (Def.Role == EnemyRole.Brute || Tokens.Count < MaxMeleeTokens) { Tokens.Add(this); _hasToken = true; }
            return _hasToken;
        }
        void ReleaseToken() { if (_hasToken) { Tokens.Remove(this); _hasToken = false; } }

        void BeginAttack()
        {
            Stop();
            var tp = _target.transform.position;
            Face(tp, 1f);
            _teleFwd = Flat(tp - transform.position).normalized;
            if (_teleFwd.sqrMagnitude < 0.01f) _teleFwd = transform.forward;
            float windup = Def.Windup / Actor.Stats[StatId.AttackSpeed];
            _attackKind = "swing"; _telePos = transform.position; _teleRadius = Range + 0.4f; _teleArc = 110f;
            if (Def.KeepDistance > 0f) { _attackKind = "shoot"; _teleRadius = 0f; }
            else if (Def.Role == EnemyRole.Brute) { _teleArc = 70f; _teleRadius = Range + 0.8f; }
            else if (IsBoss) PickBossAttack(tp, ref windup);
            if (_teleRadius > 0f && IsBoss) _tele = Telegraph.Show(_telePos, _teleFwd, _teleRadius, _teleArc, windup);
            if (Visual != null && windup > 0.1f) Swing(windup);
            Enter(AiState.Windup);
            _stateTime = 0f; _windupTime = windup; _glint = false;
        }
        int _last = -1;
        /// <summary>Which move the body shows: by weapon and by kind of attack, never the same twice in a row.</summary>
        void Swing(float w)
        {
            void Do(CharacterVisual.Move m) => Visual.Act(m, w); int Roll(int n) { int i = Random.Range(0, n); if (i == _last) i = (i + 1) % n; _last = i; return i; }
            if (IsBoss) { switch (_attackKind) { case "slam": if (Roll(2) == 0) Do(CharacterVisual.Move.Chop); else Visual.Heavy(w); return; case "sweep": if (Roll(3) == 0) Visual.Heavy(w); else Visual.Swing(_last, w); return; case "nova": case "sign": case "rain": case "summon": Visual.Shout(w); return; case "barrage": Do(CharacterVisual.Move.Throw); return; default: Visual.Heavy(w); return; } }
            if (_attackKind == "shoot") { if (Def.Weapon is "staff" or "bow" or "") Visual.Shout(w); else Do(CharacterVisual.Move.Throw); return; }
            if (Def.Role == EnemyRole.Brute) { int r = Roll(4); if (r == 0) Do(CharacterVisual.Move.Chop); else if (r == 1) Visual.Swing(2, w); else if (r == 2 && Def.Weapon == "none") Do(CharacterVisual.Move.Rise); else Visual.Heavy(w); return; }
            switch (Def.Weapon)
            {
                case "none": switch (Roll(4)) { case 0: Do(CharacterVisual.Move.Cross); return; case 1: Do(CharacterVisual.Move.Rise); return; default: Visual.Attack(9f, w); return; }
                case "spear": case "scythe": switch (Roll(3)) { case 0: Visual.Swing(1, w); return; default: Do(CharacterVisual.Move.Thrust); return; }
                case "dagger": switch (Roll(4)) { case 0: Do(CharacterVisual.Move.Thrust); return; case 1: Do(CharacterVisual.Move.Cross); return; default: Visual.Swing(_last - 2, w); return; }
                case "": Visual.Swing(Roll(3), w); return;
                default: switch (Roll(4)) { case 3: Do(CharacterVisual.Move.Chop); return; default: Visual.Swing(_last, w); return; }
            }
        }
        float _windupTime, _rush = -1f; bool _rushHit; public static int Charges;
        void BeginCharge(Vector3 tp)
        {
            Stop(); Face(tp, 1f); Charges++; _teleFwd = Flat(tp - transform.position).normalized; _telePos = transform.position; _attackKind = "charge"; float w = Def.Role == EnemyRole.Brute ? 0.85f : 0.6f; if (IsBoss) _tele = Telegraph.Show(_telePos, _teleFwd, 8f, 14f, w); Visual?.Heavy(w + 0.25f); Enter(AiState.Windup); _stateTime = 0f; _windupTime = w; _glint = false;
        }
        /// <summary>The run itself: 7.5 m, one hit, stops at the edge of the walkable floor.</summary>
        bool Rush(float dt)
        {
            if (_rush < 0f) return false; _rush -= dt; if (_agent.isOnNavMesh) _agent.Move(_teleFwd * 19f * dt); if (Random.value < dt * 25f) Particles.Puff(transform.position, 0.5f);
            var pc = PlayerController.Instance; if (!_rushHit && pc != null && Flat(pc.transform.position - transform.position).magnitude < Actor.Radius + 0.95f) { _rushHit = true; int was = pc.Power.Parries; pc.Actor.TakeHit(Blow(1.25f), Actor, transform.position); if (pc.Power.Parries > was) _rush = -1f; }
            if (_rush <= 0f) { _rush = -1f; _attackCd = Def.AttackCooldown * 1.4f; Enter(AiState.Recover); } return true;
        }
        HitSpec Blow(float k) { var h = new HitSpec { BaseDamage = Def.Damage * k, Type = Def.HitType, Force = Def.Force * 1.5f, PoiseDamage = Def.Damage, Weight = 0.6f, ApplyChill = Def.HitChill, ApplyBurnDps = Def.HitBurnDps, ApplyPoisonDps = Def.HitPoisonDps }; RealmTouch(ref h); return h; }
        /// <summary>Plain blows take the element of the realm.</summary>
        static void RealmTouch(ref HitSpec h) { if (h.Type != DamageType.Physical || Realm.Index == 0) return; h.Type = Realm.Now.Element; if (h.Type == DamageType.Cold) h.ApplyChill = 0.6f; else if (h.Type == DamageType.Poison) h.ApplyPoisonDps = 1.2f; else if (h.Type == DamageType.Fire) h.ApplyBurnDps = 2f; }
        Color BossGlow => HeroPower.Glow(Realm.Now.BossElement); float _rain; int _rainLeft;
        void BossRain(float dt) { if (_rainLeft <= 0 || (_rain -= dt) > 0f) return; _rain = 0.32f; _rainLeft--; var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position + pc.PlanarVelocity * 0.45f + (Random.insideUnitSphere * 1.2f).WithY(0); if (NavMesh.SamplePosition(p, out var h, 3f, NavMesh.AllAreas)) GroundStrike.At(h.position, 2f, 0.85f, Blow(0.7f), Actor, BossGlow); }

        void PickBossAttack(Vector3 tp, ref float windup)
        {
            if (PickMove(tp, ref windup)) return; float r = Random.value;
            if (BossPhase >= 2 && _summonCd <= 0f) { _summonCd = 22f; if (KinAlive < 2) { _attackKind = "summon"; _teleRadius = 0f; windup = 0.8f; return; } }
            if (BossPhase >= 3 && r < 0.3f) { _attackKind = "nova"; _telePos = transform.position; _teleRadius = 11f; _teleArc = 360f; windup = 1.4f; return; }
            if (r > 0.88f || (BossPhase >= 2 && r > 0.8f)) { _attackKind = "sign"; _teleRadius = 0f; windup = 0.9f; return; }
            if (r > 0.74f) { _attackKind = "barrage"; _teleRadius = 0f; windup = 0.75f; return; }
            if (BossPhase >= 2 && r > 0.58f && _rainLeft <= 0) { _attackKind = "rain"; _teleRadius = 0f; windup = 0.8f; return; }
            if (r < 0.42f) { _attackKind = "slam"; _telePos = tp; _teleRadius = 5f; _teleArc = 360f; windup = 1.0f / Actor.Stats[StatId.AttackSpeed]; return; }
            _attackKind = "sweep"; _telePos = transform.position; _teleRadius = 10f; _teleArc = 160f;
        }

        void Windup()
        {
            if (!_glint && _windupTime > 0.3f && _stateTime > _windupTime - 0.26f && Def.Role != EnemyRole.Swarm && _attackKind != "summon") { _glint = true; Strike.Glint(transform.position + Vector3.up * (Actor.Radius * 2f + 0.9f) + transform.forward * 0.5f, _attackKind == "nova" ? new Color(1f, 0.3f, 0.1f) : new Color(1f, 0.85f, 0.4f)); }   // "parry now"
            if (_stateTime < _windupTime) { if (_attackKind == "shoot" && _target != null) Face(_target.transform.position, Time.deltaTime); return; }
            _tele = null; if (IsBoss && Move(_attackKind)) return;
            var hit = new HitSpec { BaseDamage = Def.Damage, Type = DamageType.Physical, Force = Def.Force, PoiseDamage = Def.Damage, Weight = IsBoss ? 1f : Def.Role == EnemyRole.Brute ? 0.8f : 0.3f };
            if (Affixes != null && System.Array.IndexOf(Affixes, EliteAffix.Brutal) >= 0) hit.BaseDamage *= 1.6f;
            if (Def.HitType != DamageType.Physical) { hit.Type = Def.HitType; hit.ApplyChill = Def.HitChill; hit.ApplyBurnDps = Def.HitBurnDps; hit.ApplyPoisonDps = Def.HitPoisonDps; }
            RealmTouch(ref hit);
            switch (_attackKind)
            {
                case "charge": _rush = 0.39f; _rushHit = false; Enter(AiState.Recover); Sfx.Play("swing", transform.position, 0.9f, 0.6f); return;
                case "barrage": int n = 10 + 4 * BossPhase; for (int i = 0; i < n; i++) Projectile.Fire(transform.position + Vector3.up * 1.2f, Quaternion.Euler(0, i * 360f / n, 0) * transform.forward, 9f, Blow(0.55f), Actor, BossGlow); Strike.Shock(transform.position + Vector3.up, 4f, new Color(BossGlow.r, BossGlow.g, BossGlow.b, 0.8f), 0.06f, 0.5f); Sfx.Play("boss_phase", transform.position, 0.6f, 1.5f); break;
                case "rain": _rainLeft = 5 + 3 * BossPhase; _rain = 0f; Sfx.Play("boss_phase", transform.position, 0.7f, 0.9f); Strike.Shock(transform.position + Vector3.up, 5f, new Color(BossGlow.r, BossGlow.g, BossGlow.b, 0.9f), 0.05f, 0.8f); break;
                case "sign": BossSigns.Cast(this, Blow(0.7f), BossGlow, BossPhase); break;
                case "shoot":
                    if (_target != null) Projectile.Fire(transform.position + Vector3.up * 1.2f + transform.forward * 0.6f, Flat(_target.transform.position - transform.position).normalized, 16f, hit, Actor);
                    break;
                case "summon":
                    Call(3); CameraRig.Shake(0.3f);
                    break;
                case "nova": hit.Type = DamageType.Fire; hit.ApplyBurnDps = 6f; DealArea(hit, _telePos, _teleFwd, _teleRadius, 360f); break;
                default: DealArea(hit, _telePos, _teleFwd, _teleRadius, _teleArc); break;
            }
            _attackCd = Def.AttackCooldown * Random.Range(0.85f, 1.2f) / Actor.Stats[StatId.AttackSpeed];
            Enter(AiState.Recover);
        }

        void DealArea(HitSpec hit, Vector3 pos, Vector3 fwd, float radius, float arc)
        {
            var c = Def.HitType switch { DamageType.Fire => new Color(1f, 0.4f, 0.1f), DamageType.Cold => new Color(0.4f, 0.75f, 1f), DamageType.Poison => new Color(0.5f, 1f, 0.25f), DamageType.Shadow => new Color(0.65f, 0.25f, 1f), _ => IsBoss ? BossGlow : new Color(0.95f, 0.35f, 0.25f) };
            if (_attackKind == "nova") { for (int i = 0; i < 3; i++) Strike.Shock(pos + Vector3.up * i * 0.6f, radius - i, new Color(c.r, c.g, c.b, 1f), 0.06f, 0.6f + i * 0.15f); for (int i = 0; i < 6; i++) Strike.Ground(pos + Quaternion.Euler(0, i * 60, 0) * Vector3.forward * radius * 0.6f, 1.2f, c); }
            else if (_attackKind == "slam") { GroundMark.Foe = true; Strike.Ground(pos, radius * 0.75f, c); GroundMark.Foe = false; FlashLight.At(pos + Vector3.up, c, 30f, 9f, 0.3f); }
            else if (IsBoss) { bool big = IsBoss || Def.Role == EnemyRole.Brute; Strike.Slash(transform, fwd, radius, arc, big ? (Random.value < 0.5f ? Strike.Cut.Right : Strike.Cut.Left) : Random.value < 0.33f ? Strike.Cut.Rising : Random.value < 0.5f ? Strike.Cut.Right : Strike.Cut.Left, c, big ? 0.9f : 0.15f); if (big) Strike.Ground(pos + fwd * radius * 0.7f, 0.9f, c); }
            foreach (var t in Actor.Query(pos, fwd, radius, arc, Team.Enemy))
                if (t.Team == Team.Player && t.TakeHit(hit, Actor, pos) != HitReaction.None && Has(EliteAffix.Vampiric)) { Actor.Health.Heal(hit.BaseDamage * 1.5f); Strike.Ghost(Visual?.gameObject, new Color(1f, 0.1f, 0.15f), 0.4f); }
            Physical.Push(pos, fwd, radius, arc, hit.Force * 0.6f);
            if (IsBoss && radius >= 3f) { Fx.Ring(pos, radius, new Color(1f, 0.4f, 0.1f)); CameraRig.Shake(0.25f); }
        }

        void Affixes_Tick(float dt)
        {
            if (IsBoss) _summonCd -= dt;
            if (Affixes == null) return;
            foreach (var a in Affixes)
            {
                if (a == EliteAffix.MoltenTrail && (_trailCd -= dt) <= 0f) { Hazard.Fire(transform.position, 1.4f, 5f, 8f); _trailCd = 0.9f; }
                if (a == EliteAffix.Summoner && (_summonCd -= dt) <= 0f && _target != null)
                { for (int i = 0; i < 2; i++) Spawner.SpawnEnemy("thrall", transform.position + Random.insideUnitSphere.WithY(0f) * 2.5f, null); _summonCd = 9f; }
            }
        }

        void Stop() { if (_agent.isOnNavMesh) { _agent.isStopped = true; _agent.velocity = Vector3.zero; } }
        void Face(Vector3 p, float t)
        {
            var d = Flat(p - transform.position);
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 720f * Mathf.Max(t, 0.016f));
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void AnimateBody(float dt)
        {
            if (Visual != null) { if (_motion == null && _target != null) _motion = BodyMotion.On(Visual, IsBoss ? 2.4f : Def.Role == EnemyRole.Brute ? 1.6f : 1f); if (_motion != null) _motion.Watch = _target != null && State != AiState.Dead ? _target.transform : null; Visual.Stepping(_agent.enabled ? _agent.velocity : Vector3.zero); return; }   // the Animator shows it
            if (Body == null) return;
            float lean = State == AiState.Windup ? -15f * Mathf.Clamp01(_stateTime / Mathf.Max(0.01f, _windupTime))
                : State == AiState.Recover && _stateTime < 0.15f ? 25f : State == AiState.Stagger ? -25f : Actor.FlinchTime > 0f ? -10f : 0f;
            Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.Euler(lean, 0f, 0f), 1f - Mathf.Exp(-20f * dt));
        }

        float _deathT, _groundY;
        Vector3 _deathVel;
        public float DeathTravel { get; private set; }   // for the game test
        void DeathAnim(float dt)
        {
            if (!_bodyDone)
            {
                // first frame after the killing blow: the knockback has arrived, now the body becomes real physics
                _bodyDone = true; var v = Vector3.ClampMagnitude(Actor.Knockback * 1.15f, 13f); v.y = Mathf.Clamp(v.magnitude * 0.35f, 0.6f, 4f);
                if (_fell == null || !_fell.Lava) Gore.Blood(transform.position, 1.1f + Actor.Radius * 1.6f);
                _ragdoll = Ragdoll.Make(Visual, gameObject, v);
                if (!_ragdoll) Destroy(gameObject, 4f);
                if (_fell != null && _fell.Lava) { FlashLight.At(transform.position, new Color(1f, 0.5f, 0.15f), 30f, 8f, 0.8f); Fx.Ring(transform.position, 2f, new Color(1f, 0.5f, 0.1f)); }
            }
            if (_ragdoll) return;
            _deathT += dt;
            if (Body != null && Visual == null) Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.Euler(-85f, 0f, 0f), 1f - Mathf.Exp(-8f * dt));
            var p = transform.position;
            if (Actor.Knockback.sqrMagnitude > 0.01f)
            {
                var kb = Actor.Knockback; Actor.Knockback = Vector3.zero;
                _deathVel += kb * 1.3f; _deathVel.y = Mathf.Max(_deathVel.y, Mathf.Clamp(kb.magnitude * 0.5f, 1.5f, 6f));
            }
            if (_deathT < 2f)
            {
                _deathVel.y -= 22f * dt;
                var step = _deathVel * dt;
                // do not fly through walls: stop horizontal travel at the first wall
                var flat = new Vector3(step.x, 0f, step.z);
                if (flat.sqrMagnitude > 1e-6f && Actor.WallAhead(p + Vector3.up * 0.6f, flat.normalized, flat.magnitude + 0.3f, out _))
                { step.x = 0f; step.z = 0f; _deathVel.x = 0f; _deathVel.z = 0f; }
                p += step;
                if (p.y <= _groundY) { p.y = _groundY; _deathVel.y = 0f; _deathVel.x *= 1f - Mathf.Clamp01(8f * dt); _deathVel.z *= 1f - Mathf.Clamp01(8f * dt); }
                DeathTravel += flat.magnitude;
            }
            else p += Vector3.down * 0.5f * dt;   // sink away
            transform.position = p;
        }

        void OnDestroy() => Tokens.Remove(this);
    }
}
