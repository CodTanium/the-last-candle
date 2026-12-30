using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The Warden. Movement has weight (acceleration, turn rate, exact stop), click-to-move follows NavMesh paths,
    /// WASD/stick moves camera-relative. Attacks: wind-up/active/recovery with lunge, buffered combos, dodge with i-frames.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Actor))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement feel")]
        public float Acceleration = 45f, Deceleration = 60f, TurnSpeed = 1080f, Gravity = 25f, StopDistance = 0.15f;
        [Header("Refs")] public Transform Body;   // visual child: leans on wind-up, squashes on impact (capsule only)
        public CharacterVisual Visual;            // animated model, when built (then the Animator replaces the lean)
        float _lastSwing = -9f; bool _wasStaggered, _wasDodging;

        public static PlayerController Instance { get; private set; }
        public GameInput Input { get; private set; }
        public Actor Actor { get; private set; }
        public ResourcePool Fury { get; private set; }
        public Progression Progress { get; } = new Progression();
        public readonly Cooldowns Cooldowns = new Cooldowns();
        public readonly AttackRunner Runner = new AttackRunner();
        public AbilityDef Cleave, Sunder, Leap, Shout;
        public Backpack Bag { get; private set; } public HeroPower Power { get; private set; }
        public readonly PotionBelt Potions = new PotionBelt();
        public SkillTree Tree { get; private set; }
        static bool IsLeap(AbilityDef a) => a != null && a.Shape == AbilityShape.Leap;

        /// <summary>Snapshot for saving / carrying the character into another scene.</summary>
        public SaveData ToSave(string map)
        {
            var d = new SaveData { Level = Progress.Level, Xp = Progress.Xp, SkillPoints = Progress.SkillPoints, Gold = 0,
                                   HealthFraction = Mathf.Max(0.1f, Actor.Health.Fraction), Map = map };
            d.Pack.AddRange(Bag.Lines()); d.Pack.AddRange(Power.Lines()); d.Pack.AddRange(FarmBook.S.Lines()); d.Pack.AddRange(MarketBook.M.Lines(MarketBook.Now)); d.Pack.AddRange(HomeBook.Lines()); d.Pack.AddRange(Scars.Lines()); d.Pack.Add("d|" + CryptRoom.Depth); d.Pack.Add(HeroLook.Line()); if (Session.Detour > 0) d.Pack.Add("r|" + Session.Detour); foreach (var c in LootChest.Taken) d.Pack.Add("c|" + c);
            foreach (var kv in Tree.Ranks) d.Tree[kv.Key] = kv.Value;
            if (QuestBook.Log != null) d.Quests = QuestBook.Log.Snapshot();
            return d;
        }

        public void ApplySave(SaveData d)
        {
            Progress.Restore(d.Level, d.Xp, d.SkillPoints);
            if (d.Pack.Count > 0) { Bag.Load(d.Pack); Power.Load(d.Pack); }
            LootChest.Taken.Clear(); foreach (var l in d.Pack) if (l.StartsWith("c|")) LootChest.Taken.Add(l.Substring(2)); Year.Load(); FarmBook.S.Load(d.Pack); MarketBook.M.Load(d.Pack, MarketBook.Now); HomeBook.Load(d.Pack); Scars.Load(d.Pack); HeroLook.Load(d.Pack);
            Tree.Ranks.Clear(); foreach (var kv in d.Tree) Tree.Ranks[kv.Key] = kv.Value; Tree.Reapply();
            Actor.Health.Revive(d.HealthFraction);
            if (d.Quests.Count > 0) { if (QuestBook.Log != null) QuestBook.Log.Restore(d.Quests); else QuestBook.Pending = d.Quests; }
            QuestBook.CountChests();
        }
        /// <summary>New clothes: another body in the place of the old one, with everything that hangs on it.</summary>
        public void Redress()
        {
            if (Body == null) return; if (Visual != null) { Visual.gameObject.SetActive(false); Visual.transform.SetParent(null, false); Destroy(Visual.gameObject); } if (_fx != null) { Destroy(_fx); _fx = null; Actor.OnHit -= Struck; } _motion = null; SetAura.Forget(); Visual = HeroLook.Make(Body, HeroLook.Key); _look = null; Look();
        }
        public AbilityDef[] Bar => new[] { Cleave, Sunder, Leap, Shout };
        public Vector3 PlanarVelocity => _vel; public Vector3 RealVelocity { get; private set; } HeroFx _fx;
        public bool Dodging => _dodgeLeft > 0f;
        public int HitsLanded { get; private set; }
        public int Kills { get; private set; }

        CharacterController _cc; Camera _cam;
        Vector3 _vel, _face = Vector3.forward, _moveTarget, _leapFrom, _leapTo, _dodgeDir;
        bool _hasTarget, _leapLanded; float _vy, _dodgeLeft;
        Actor _attackTarget;
        AbilityDef _pending; Vector3 _pendingAim; float _pendingAge, _stepDist;
        readonly List<Vector3> _corners = new List<Vector3>(); int _corner;
        NavMeshPath _path;
        int _groundMask;

        void Awake()
        { Progress.LevelUp += _ => Efk.Level(transform.position);
            Instance = this;
            _cc = GetComponent<CharacterController>(); gameObject.layer = Physical.HeroLayer;
            Actor = GetComponent<Actor>();
            Actor.Team = Team.Player; Actor.DisplayName = "Warden";
            Actor.Init(WardenKit.BaseStats());
            Fury = new ResourcePool(100f, 0f, 6f, 4f);
            GameData.Load(); Bag = new Backpack(Actor.Stats) { HeroLevel = () => Progress.Level, Say = Hud.Toast }; Power = gameObject.AddComponent<HeroPower>(); Bag.Changed += Look;
            Tree = new SkillTree(Actor.Stats, SkillTree.WardenTree());
            Cleave = GameData.Ability("cleave", WardenKit.Cleave); Sunder = GameData.Ability("sunder", WardenKit.Sunder);
            Leap = GameData.Ability("leap", WardenKit.LeapStrike); Shout = GameData.Ability("shout", WardenKit.IronShout);
            { var call = Title.Callings[Title.Calling]; Bag.Starter(call.weapon, call.spell, call.name.ToLowerInvariant()); }
            Input = new GameInput();
            _path = new NavMeshPath();
            _groundMask = LayerMask.GetMask("Default", "Ground");
            Actor.OnDeath += _ => { Runner.Interrupt(); _hasTarget = false; };
        }

        void OnDestroy() { Input?.Dispose(); if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (PauseMenu.Open) { Input.ClearSim(); return; }   // clicks on the menu must not move the hero
            if (_cam == null) _cam = Camera.main; if (_look == null) Look();
            Cooldowns.Tick(dt); Fury.Tick(dt); Potions.Tick(dt);
            if (Input.Potion.WasPressedThisFrame() && !Pad.Block && Potions.TryDrink(Actor.Health)) { Visual?.Potion(); Fx.Ring(transform.position, 1.5f, new Color(0.9f, 0.1f, 0.1f, 0.6f)); Sfx.Play("potion", transform.position); }
            Runner.Speed = Actor.Stats[StatId.AttackSpeed];

            if (!Actor.Alive) { if (Visual != null) { Visual.Dead(true); Visual.SetTrail(false); Visual.Stepping(Vector3.zero); } ApplyMotion(Vector3.zero, dt); Input.ClearSim(); return; }

            bool cannotAct = Actor.Status.CannotAct || Actor.Health.Staggered;
            if (cannotAct && Runner.Busy) Runner.Interrupt();

            if (!cannotAct) ReadCommands();
            if (_pending != null)
            {
                _pendingAge += dt;
                if (_pendingAge > AttackRunner.BufferTime || cannotAct) _pending = null;
                else if (!Runner.Busy || Runner.CanCancel) { var p = _pending; _pending = null; TryAbility(p, _pendingAim); }
            }
            bool wasActive = Runner.Phase == AttackPhase.Active;
            Runner.Tick(dt);
            if (Runner.ActiveStarted) OnActive(Runner.Current);
            if (wasActive && Runner.Phase != AttackPhase.Active && IsLeap(Runner.Current) && !_leapLanded) LandLeap();

            Vector3 desired = cannotAct ? Vector3.zero : DesiredVelocity(dt);
            ApplyMotion(desired, dt);
            AnimateBody(dt);
            Input.ClearSim();
        }

        // ---------------------------------------------------------------- commands
        int _press; static bool _keys; LootDrop _pick; Npc _greet; Altar _offer; Place _place;   // _press: what the held mouse button does (1 monster, 2 strike, 3 nothing more, 4 walk)
        /// <summary>The mouse button went down: a thing on the floor, a person, a monster, a blow into the air or a walk.</summary>
        int Press(Vector3 cursor, bool moving, bool stay)
        {
            var ray = Input.Ray(_cam); _pick = null; _greet = null; _offer = null; _place = null;
            if (!stay && LootDrop.Under(_cam, Input.Point.ReadValue<Vector2>()) is { } loot) { _pick = loot; if (!moving) SetMoveTarget(loot.Spot); return 3; }
            if (Hud.PanelOpen) return 3;
            if (EnemyUnderCursor(cursor) != null) return 1; if (GreatDragon.Current != null && GreatDragon.Current.Aimed(ray, transform.position)) return 2;   // E talks with the dragon, a click on its face strikes it
            foreach (var s in Altar.All) if (!stay && !s.Full && !s.Portal.Lit && RayGap(ray, s.transform.position, 1.2f) < 0.6f) { _offer = s; if (!moving) SetMoveTarget(s.transform.position + (transform.position - s.transform.position).WithY(0f).normalized * 1.5f); return 3; }
            foreach (var n in Npc.All) if (!stay && !(GreatDragon.Current != null && n == GreatDragon.Current.Voice) && (n.transform.position - transform.position).sqrMagnitude < 400f && RayGap(ray, n.transform.position, 1.9f) < 0.55f) { _greet = n; if (!moving) SetMoveTarget(n.transform.position + (transform.position - n.transform.position).WithY(0f).normalized * 1.7f); return 3; }
            if (!stay && Place.Under(ray, transform.position) is { } spot) { _place = spot; if (spot.Near) { spot.Clicked(); _place = null; } else if (!moving) SetMoveTarget(spot.Stand(transform.position)); return 3; }
            if (moving || stay || _keys) return 2;
            var to = (cursor - transform.position).WithY(0f); if (to.magnitude < 1.3f) return 2;
            foreach (var a in Actor.All) { if (a == null || !a.Alive || a.Team == Team.Player) continue; var d = (a.transform.position - transform.position).WithY(0f); if (d.magnitude - a.Radius < 4f && Vector3.Angle(d, to) < 100f) return 2; }   // in a fight the button strikes
            return 4;
        }
        /// <summary>Walks to what was clicked: picks the thing up or speaks with the person.</summary>
        void Reach()
        {
            if (_pick != null && (_pick.Spot - transform.position).WithY(0f).magnitude < 2.1f) { _pick.Take(); _pick = null; if (_attackTarget == null) _hasTarget = false; }
            if (_offer != null && _offer.Near) { var s = _offer; _offer = null; _hasTarget = false; s.Offer(); } else if (_offer != null && !_hasTarget) _offer = null;
            if (_greet != null && (_greet.transform.position - transform.position).WithY(0f).magnitude < 2.6f) { var n = _greet; _greet = null; _hasTarget = false; if (Npc.Talking == null) n.Talk(); }
            if (_place != null && _place.Near && (!_hasTarget || _place.Deep(transform.position))) { var s = _place; _place = null; _hasTarget = false; s.Clicked(); } else if (_place != null && !_hasTarget) _place = null;
            if (!_hasTarget && Input.MoveVector.sqrMagnitude > 0.01f) _greet = null; if (Runner.Busy) _greet = null;
        }
        static float RayGap(Ray r, Vector3 foot, float tall) { float best = 99f; for (int i = 0; i < 6; i++) { var p = foot + Vector3.up * tall * i / 5f; best = Mathf.Min(best, Vector3.Cross(r.direction, p - r.origin).magnitude); } return best; }

        void ReadCommands()
        {
            Vector3 cursor = transform.position + _face * 3f;
            bool hasCursor = Input.CursorGround(_cam, transform.position.y, out var cp, _groundMask);
            if (hasCursor) cursor = cp;
            bool pad = Pad.Active && !Input.SimPrimary; if (pad) { hasCursor = true; cursor = Pad.Aim(this, _face, CameraRelative(Input.MoveVector)); }
            if (Input.SimMoveTarget.HasValue) { SetMoveTarget(Input.SimMoveTarget.Value); Input.SimMoveTarget = null; }

            if (Input.DodgeDown && Cooldowns.Ready("dodge") && Power.Spend(18f)) { StartDodge(cursor); return; }
            if (Dodging) return;

            int skill = Input.SkillDown;
            if (skill == 1) TryAbility(Leap, cursor);
            else if (skill == 2) TryAbility(Shout, cursor);
            if (Input.SecondaryDown) TryAbility(Sunder, cursor);

            if (pad) { if (Input.PrimaryHeld && !Hud.PanelOpen) { _attackTarget = null; _hasTarget = false; TryAbility(Cleave, cursor); } }   // the pad strikes at once, also while walking
            else if (Input.SimPrimary) { if (Input.MoveVector.sqrMagnitude < 0.01f) { _attackTarget = NearPoint(cursor); _hasTarget = false; } }
            else
            {
                bool moving = Input.MoveVector.sqrMagnitude > 0.01f; if (moving) _keys = true; var kb = UnityEngine.InputSystem.Keyboard.current; bool stay = kb != null && kb.leftCtrlKey.isPressed;
                if (Input.PrimaryDown) _press = BackpackUi.Covers(Input.Point.ReadValue<Vector2>()) || DaySwitch.Covers(Input.Point.ReadValue<Vector2>()) || Hud.Covers(Input.Point.ReadValue<Vector2>()) || Tidings.Covers(Input.Point.ReadValue<Vector2>()) || FarmAuto.Covers(Input.Point.ReadValue<Vector2>()) || FarmUi.Open ? 3 : Press(cursor, moving, stay); else if (!Input.PrimaryHeld) _press = 0;
                if (_press is 1 or 2 or 4 && !Hud.PanelOpen)
                {
                    var enemy = EnemyUnderCursor(cursor);
                    if (enemy != null && !moving && !stay) { _attackTarget = enemy; _hasTarget = false; }   // walks up to it and strikes
                    else if (_press != 4) { if (_attackTarget == null || moving || stay) { _attackTarget = null; _hasTarget = false; TryAbility(Cleave, enemy != null ? enemy.transform.position : cursor); } }
                    else if (Input.PrimaryDown || !Runner.Busy) { _attackTarget = null; if (hasCursor) SetMoveTarget(cursor); }
                }
            }
            Reach();
            // attack-move: walk to the clicked enemy, swing when in reach (held button keeps swinging)
            if (_attackTarget != null)
            {
                if (!_attackTarget.Alive) _attackTarget = null;
                else
                {
                    var to = _attackTarget.transform.position - transform.position; to.y = 0f;
                    if (to.magnitude <= Power.Reach * 0.9f + _attackTarget.Radius)
                    {
                        _hasTarget = false;
                        if (Input.PrimaryHeld || Input.PrimaryDown) TryAbility(Cleave, _attackTarget.transform.position);
                        if (!Input.PrimaryHeld) _attackTarget = null;
                    }
                    else SetMoveTarget(_attackTarget.transform.position);
                }
            }
            else if (Input.SimPrimary) TryAbility(Cleave, cursor);
        }

        /// <summary>The monster the mouse points at, by its whole body: head, chest or feet.</summary>
        Actor EnemyUnderCursor(Vector3 cursor)
        {
            var ray = Input.Ray(_cam); Actor best = null; float bestD = 0.4f;
            foreach (var a in Actor.All)
            {
                if (a == null || !a.Alive || a.Team == Team.Player || (a.transform.position - transform.position).sqrMagnitude > 900f) continue;
                float m = RayGap(ray, a.transform.position, a.TryGetComponent<CapsuleCollider>(out var c) ? c.height * a.transform.lossyScale.y : 1.8f) - a.Radius; if (m < bestD) { bestD = m; best = a; }
            }
            return best != null ? best : NearPoint(cursor);
        }
        static Actor NearPoint(Vector3 cursor)
        {
            Actor best = null; float bestD = 1.2f;
            foreach (var a in Actor.All)
            {
                if (a == null || !a.Alive || a.Team == Team.Player) continue;
                var d = a.transform.position - cursor; d.y = 0f;
                float m = d.magnitude - a.Radius;
                if (m < bestD) { bestD = m; best = a; }
            }
            return best;
        }

        readonly System.Collections.Generic.Dictionary<string, int> _uses = new System.Collections.Generic.Dictionary<string, int>();
        /// <summary>How often a skill was used; the HUD slot flashes when it changes.</summary>
        public int Uses(string id) => _uses.TryGetValue(id, out var n) ? n : 0;
        public bool TryAbility(AbilityDef a, Vector3 aimPoint)
        {
            if (Dodging || !Cooldowns.Ready(a.Id)) return false;
            // busy: buffer it here (not in the runner) so cost, cooldown and facing are applied when it really starts
            if (Runner.Busy && !Runner.CanCancel) { _pending = a; _pendingAim = aimPoint; _pendingAge = 0f; return false; }
            a = Tree != null ? Tree.Modify(a) : a;   // skill-tree upgrades (damage, cooldown, cost)
            if (a.Cost > 0f && !Fury.TrySpend(a.Cost)) return false;
            Power.Arm(a); Runner.Request(a);
            if (Runner.Current != a) return false;
            Cooldowns.Start(a.Id, a.Cooldown, Actor.Stats[StatId.CooldownReduction]); _uses[a.Id] = Uses(a.Id) + 1;
            if (Visual != null)
            {
                float hitAt = (a.Windup + (a.Shape == AbilityShape.Leap ? a.Active : 0f)) / Mathf.Max(0.1f, Actor.Stats[StatId.AttackSpeed]);   // when the hit lands
                switch (a.Id)
                {
                    case "cleave": Power.Animate(Visual, hitAt); break;
                    case "sunder": Visual.Heavy(hitAt); break;
                    case "leap": Visual.Leap(hitAt); break;
                    case "shout": Visual.Shout(hitAt); break;
                }
            }
            var dir = aimPoint - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) { _face = dir.normalized; transform.rotation = Quaternion.LookRotation(_face); }   // snap: responsiveness
            _hasTarget = false;
            if (a.Shape == AbilityShape.Leap)
            {
                _leapFrom = transform.position;
                var off = Vector3.ClampMagnitude(dir, a.Range);
                _leapTo = transform.position + off;
                if (NavMesh.SamplePosition(_leapTo, out var hit, 2f, NavMesh.AllAreas)) _leapTo = hit.position;
                _leapLanded = false;
            }
            return true;
        }

        void OnActive(AbilityDef a)
        {
            if (a.Shape == AbilityShape.Self)
            {
                if (a.SelfDr > 0f) Actor.Status.AddDamageReduction(a.SelfDr, a.SelfDrTime);
                CameraRig.Shake(0.15f);
                return;
            }
            if (a.Shape == AbilityShape.Leap) { Actor.Health.InvulnerableTime = Mathf.Max(Actor.Health.InvulnerableTime, a.Active); return; }
            HitArea(a, transform.position, _face, a.Range, a.ArcDegrees);
        }

        void LandLeap()
        {
            _leapLanded = true;
            var lp = Runner.Current != null && Runner.Current.Id == "leap" ? Runner.Current : Leap;
            HitArea(lp, transform.position, _face, lp.Radius, 360f);
            CameraRig.Shake(0.5f); Particles.Puff(transform.position, 3f);
        }

        void HitArea(AbilityDef a, Vector3 origin, Vector3 fwd, float range, float arc)
        {
            var targets = Actor.Query(origin, fwd, range, arc, Team.Player);
            var spec = a.ToHit(); spec.Plain = a.Id == "cleave"; if (a.Id is "cleave" or "sunder" or "leap") Power.Imbue(ref spec, Power.Element); Power.Show(a, origin, fwd, range, arc, targets.Count > 0);
            foreach (var t in targets)
            {
                var reaction = t.TakeHit(spec, Actor, origin);
                if (reaction == HitReaction.None) continue;
                HitsLanded++;
                if (a.Vulnerable > 0f) t.Status.AddVulnerable(a.Vulnerable);
                if (a.Stun > 0f) t.Status.AddStun(a.Stun);
                if (reaction == HitReaction.Dead)
                {
                    if (t.Team != Team.Enemy) { Kills++; Progress.AddXp(t.XpValue); }   // enemies report themselves (OnEnemyDown)
                }
            }
            if (targets.Count > 0 && a.Generate > 0f) Fury.Gain(a.Generate, 1f + Actor.Stats[StatId.ResourceGen]);
            if (a.Id is "cleave" or "sunder" or "leap") { SetPowers.Blow(Power, a, origin, fwd, targets); Combos.Did(a.Id == "cleave" ? Power.Combo >= 5 ? "spin" : Power.Combo == 3 ? "third" : "blow" : a.Id, "", "", fwd, range); }
            if (targets.Count > 0 && a.Id != "cleave") CameraRig.Kick(fwd, 0.12f + 0.3f * a.Weight);   // layer 2: the view moves with the blow
            Physical.Push(origin, fwd, range + 0.4f, arc, 2.5f + 4.5f * a.Weight);
            Sfx.Play("swing", origin, 0.45f, a.Weight >= 0.7f ? 0.8f : 1f);
        }

        /// <summary>Every fallen enemy counts for the hero: by blade, trap, fall, fire or a toppled shelf.</summary>
        public void OnEnemyDown(EnemyBrain e)
        {
            if (!Actor.Alive) return;
            Kills++; float worth = e.Actor.XpValue * (e.Small ? 0.25f : 1f); Progress.AddXp(worth); Bag.Ashes += Mathf.CeilToInt(worth * Random.Range(0.4f, 0.7f));   // helpers a boss calls are worth little: nobody can farm them
            Power.Killed(e, e.Actor.HitWhileStunned); SetPowers.Slain(Power, e);
            if (Random.value < 0.05f) { Potions.Refill(); Hud.Toast("Potion refilled"); }
        }

        Vector3 _safe; float _safeAt; public int Falls { get; private set; }
        /// <summary>Remembers solid ground; a fall into a pit or lava costs 15% health and puts the hero back.</summary>
        void PitCheck()
        {
            var p = transform.position;
            if (_cc.isGrounded && !Dodging && !Runner.Busy && Time.time > _safeAt && DeathPit.At(p, 0.8f) == null) { _safe = p; _safeAt = Time.time + 0.3f; }
            var pit = DeathPit.At(p, 0.3f);
            if (p.y > -30f && (pit == null || p.y > pit.transform.position.y + pit.Surface)) return;
            Falls++; _cc.enabled = false; transform.position = _safe + Vector3.up * 0.1f; _cc.enabled = true; _vel = Vector3.zero; _vy = 0f; Actor.Knockback = Vector3.zero; _hasTarget = false; Runner.Interrupt();
            if (Actor.Alive) { Actor.Health.InvulnerableTime = 0f; Actor.TakeHit(new HitSpec { BaseDamage = Actor.Health.Max * 0.15f, Type = pit != null && pit.Lava ? DamageType.Fire : DamageType.Shadow, Weight = 0.5f }, null, p); Actor.Knockback = Vector3.zero; Actor.Health.InvulnerableTime = 1f; }
            Hud.Toast(pit != null && pit.Lava ? "The lava burns!" : "You claw your way back up");
        }

        void StartDodge(Vector3 cursor)
        {
            Runner.Interrupt();   // dodge cancels everything: the player is never locked in
            var mv = CameraRelative(Input.MoveVector);
            _dodgeDir = mv.sqrMagnitude > 0.01f ? mv.normalized : (cursor - transform.position).WithY(0f).normalized;
            if (_dodgeDir.sqrMagnitude < 0.01f) _dodgeDir = _face;
            _dodgeLeft = WardenKit.DodgeTime; _dodgeSpeed = WardenKit.DodgeDistance / WardenKit.DodgeTime;
            Actor.Health.InvulnerableTime = WardenKit.DodgeIFrames;
            Cooldowns.Start("dodge", WardenKit.DodgeCooldown);
            Visual?.Dodge(WardenKit.DodgeTime);
            _face = _dodgeDir; _hasTarget = false; _attackTarget = null; SetPowers.Dodged(Power); Combos.Did("dodge");
        }

        float _dodgeSpeed = 15f;
        /// <summary>Skill dash: like the roll but any length; nothing can hurt the hero on the way.</summary>
        public void Dash(Vector3 dir, float dist, float time) { Runner.Interrupt(); _dodgeDir = dir; _face = dir; _dodgeLeft = time; _dodgeSpeed = dist / time; Actor.Health.InvulnerableTime = Mathf.Max(Actor.Health.InvulnerableTime, time + 0.08f); _hasTarget = false; _attackTarget = null; }
        public void FaceTo(Vector3 dir) { _face = dir; transform.rotation = Quaternion.LookRotation(dir); _hasTarget = false; }
        public void Teleport(Vector3 p) { _cc.enabled = false; transform.position = p + Vector3.up * 0.1f; _cc.enabled = true; if (DeathPit.At(p, 0.5f) == null) _safe = p; _vel = Vector3.zero; _hasTarget = false; _attackTarget = null; }
        public Vector3 Cursor() { if (_cam == null) _cam = Camera.main; if (Pad.Active) return Pad.Aim(this, _face, CameraRelative(Input.MoveVector)); return Input.CursorGround(_cam, transform.position.y, out var c, _groundMask) ? c : transform.position + _face * 4f; }
        string _look; void Look() { if (Visual == null) return; var w = Bag.Weapon?.Def; var sh = Bag.Worn["shield"]?.Def; var k = (w == null ? "" : w.id) + "/" + sh?.id; if (k == _look) return; _look = k; Visual.Shield(sh); Visual.Wield(w?.@class, w == null ? Color.white : HeroPower.Glow(w.elem), w?.rarity ?? 0, w?.reach ?? 76f, CharacterVisual.ModelOf(w)); }

        public void SetMoveTarget(Vector3 p)
        {
            _moveTarget = p; _hasTarget = true; _corners.Clear(); _corner = 0;
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, _path) && _path.status != NavMeshPathStatus.PathInvalid)
            { _corners.AddRange(_path.corners); _corner = _corners.Count > 1 ? 1 : 0; }
            else _corners.Add(p);   // no navmesh (editor test scene): walk straight, CharacterController still collides
        }

        /// <summary>Straight to a point, without the floor plan (the last steps into a gate).</summary>
        public void WalkStraight(Vector3 p) { _moveTarget = p; _hasTarget = true; _corners.Clear(); _corner = 0; _corners.Add(p); }
        public void Halt() { _hasTarget = false; _attackTarget = null; _corners.Clear(); }

        // ---------------------------------------------------------------- movement
        Vector3 CameraRelative(Vector2 v)
        {
            if (v.sqrMagnitude < 0.0001f) return Vector3.zero;
            var cf = _cam != null ? _cam.transform.forward : Vector3.forward; cf.y = 0f; cf.Normalize();
            var cr = new Vector3(cf.z, 0f, -cf.x);
            return cr * v.x + cf * v.y;
        }

        Vector3 DesiredVelocity(float dt)
        {
            float speed = Actor.Stats[StatId.MoveSpeed] * Actor.Status.MoveFactor * (Power.Guarding || Power.Parrying ? 0.4f : 1f) * (WaterPool.Wading(transform.position) ? 0.72f : 1f);
            if (Dodging)
            {
                _dodgeLeft -= dt;
                return _dodgeDir * _dodgeSpeed;
            }
            if (Runner.Busy && Runner.Current != null)
            {
                var a = Runner.Current;
                if (a.Shape == AbilityShape.Leap) return Vector3.zero;   // position driven in ApplyMotion
                var go = CameraRelative(Input.MoveVector); bool aside = go.sqrMagnitude > 0.01f && Vector3.Dot(go.normalized, _face) < 0.3f;   // he runs aside or back while he strikes: no jerk of a lunge against his own way
                if (Runner.Phase == AttackPhase.Active && a.Lunge > 0f && !aside) return _face * (a.Lunge / Mathf.Max(0.02f, a.Active));
                float free = Runner.Phase == AttackPhase.Recovery ? 0.5f : 1f - a.MoveLock;
                return go * speed * (aside ? 0.5f : free);
            }
            var wasd = CameraRelative(Input.MoveVector);
            if (wasd.sqrMagnitude > 0.01f) { _hasTarget = false; _attackTarget = null; return wasd * speed; }
            if (_hasTarget && _corners.Count > 0)
            {
                var c = _corners[Mathf.Min(_corner, _corners.Count - 1)];
                var to = c - transform.position; to.y = 0f;
                bool last = _corner >= _corners.Count - 1;
                if (to.magnitude < (last ? StopDistance : 0.4f)) { if (last) { _hasTarget = false; return Vector3.zero; } _corner++; return DesiredVelocity(0f); }
                // arrive: slow down inside the braking distance so the stop is exact (no overshoot, no jitter)
                float brake = speed * speed / (2f * Deceleration);
                float s = last && to.magnitude < brake ? Mathf.Lerp(0.2f, 1f, to.magnitude / brake) * speed : speed;
                // jammed on a corner? slide along it for a moment, first one way, then the other
                if (dt > 0f) { float moved = (transform.position - _wasAt).WithY(0f).magnitude; _wasAt = transform.position; _jam = moved < speed * dt * 0.25f ? _jam + dt : Mathf.Max(0f, _jam - dt * 0.5f); if (_jam > 0.22f) { _jam = 0f; _slide = 0.35f; _side = -_side; } if (_slide > 0f) { _slide -= dt; return (to.normalized * 0.35f + Vector3.Cross(Vector3.up, to.normalized) * _side).normalized * speed; } }
                return to.normalized * s;
            }
            return Vector3.zero;
        }

        Vector3 _wasAt; float _jam, _slide, _side = 1f;
        void ApplyMotion(Vector3 desired, float dt)
        {
            if (dt <= 0f) return;
            if (Runner.Busy && IsLeap(Runner.Current) && !_leapLanded)
            {
                float t = Runner.Phase == AttackPhase.Windup ? 0f : Mathf.Clamp01(Runner.PhaseTime / Runner.Current.Active);
                var p = Vector3.Lerp(_leapFrom, _leapTo, t);
                p.y = Mathf.Lerp(_leapFrom.y, _leapTo.y, t) + Mathf.Sin(t * Mathf.PI) * 2.2f;
                _cc.Move(p - transform.position); _vel = Vector3.zero; _vy = 0f; return;
            }
            float rate = desired.sqrMagnitude > _vel.sqrMagnitude ? Acceleration : Deceleration;
            if (Dodging) rate = 1000f;
            // roll just ended: drop straight to walking speed (no 1 m slide at roll speed = no floaty feel)
            else if (_wasDodging) _vel = Vector3.ClampMagnitude(_vel, Actor.Stats[StatId.MoveSpeed] * 0.5f);
            _wasDodging = Dodging;
            // layer 2 momentum: a sharp turn at speed bleeds speed first (plant the feet), then accelerates the new way
            if (!Dodging && _vel.sqrMagnitude > 4f && desired.sqrMagnitude > 1f)
            {
                float turn = Vector3.Angle(_vel, desired);
                if (turn > 50f) _vel *= Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((turn - 50f) / 130f) * Mathf.Clamp01(dt * 12f));
            }
            _vel = Vector3.MoveTowards(_vel, desired, rate * dt);
            if (_cc.isGrounded && _vy < 0f) _vy = -2f; else _vy -= Gravity * dt;
            var motion = (_vel + Actor.Knockback) * dt + Vector3.up * _vy * dt;
            _cc.Move(motion); PitCheck();
            if (_cc.isGrounded) { if (_fx == null) { _stepDist += _vel.magnitude * dt; if (_stepDist > 2.2f) { _stepDist = 0f; Sfx.Play("footstep", transform.position, 0.22f); Particles.Puff(transform.position, 0.4f); } } }   // no model: steps by distance; else HeroFx, foot by foot
            var look = Runner.Busy ? _face : _vel;
            look.y = 0f;
            if (look.sqrMagnitude > 0.04f)
            {
                if (!Runner.Busy) _face = look.normalized;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), TurnSpeed * dt);
            }
        }

        /// <summary>Layer 2 crowd physics: walking into an enemy shoulders it aside by mass instead of stopping dead.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                var to = hit.moveDirection; to.y = 0f; float sp = Dodging ? 7f : Mathf.Min(_vel.magnitude, 5f);
                if (to.sqrMagnitude > 0.01f && Vector3.Dot(rb.linearVelocity, to) < sp) rb.AddForceAtPosition(to.normalized * sp * Mathf.Min(rb.mass, 60f) * (Dodging ? 0.5f : 0.12f), hit.point, ForceMode.Impulse);   // heavy things move less
            }
            var other = hit.collider.GetComponentInParent<Actor>();
            if (other == null || other == Actor || !other.Alive || other.Team == Team.Player) return;
            var push = hit.moveDirection; push.y = 0f;
            if (push.sqrMagnitude < 0.01f) return;
            float ratio = Actor.Stats[StatId.Mass] / Mathf.Max(0.3f, other.Stats[StatId.Mass]);
            other.Knockback += push.normalized * Mathf.Clamp(ratio, 0.1f, 2.5f) * 0.6f;
            ShoulderPushes++;
        }
        public int ShoulderPushes { get; private set; }

        BodyMotion _motion; float _watchAt, _blow;
        /// <summary>The nearest living enemy: the hero keeps an eye on it.</summary>
        Transform Foe(float far) { Transform best = null; float d = far * far; foreach (var a in Actor.All) { if (a == null || !a.Alive || a.Team != Team.Enemy) continue; float q = (a.transform.position - transform.position).sqrMagnitude; if (q < d) { d = q; best = a.transform; } } return best; }
        void Struck(Actor by, DamageResult r, HitReaction how) { _blow = r.Weight; if (_motion != null) _motion.Kick(by != null ? transform.position - by.transform.position : -transform.forward, 0.6f + r.Weight); }
        void AnimateBody(float dt)
        {
            if (Visual != null)
            {
                if (_fx == null) { Visual.Pace = 1.12f; _fx = HeroFx.Add(this); _motion = BodyMotion.On(Visual); BodyGait.On(Visual)?.Hero(); if (Visual.GetComponent<FootLock>() is { } feet) feet.Stand = true; Actor.OnHit += Struck; }
                if (_motion != null && Time.time > _watchAt) { _watchAt = Time.time + 0.25f; _motion.Watch = Foe(9f); }
                var real = _cc.velocity - Actor.Knockback; real.y = 0f; if (Time.deltaTime > 0f) RealVelocity = Vector3.Lerp(RealVelocity, Vector3.ClampMagnitude(real, _vel.magnitude + 0.5f), 1f - Mathf.Exp(-35f * dt)); Visual.Stepping(RealVelocity);   // the way really covered: legs stop at a wall
                var cur = Runner.Current;   // trail from the second half of the wind-up through the first part of recovery
                Visual.SetTrail(cur != null && cur.Id != "cleave" && cur.Shape != AbilityShape.Self && (Runner.Phase == AttackPhase.Active || (Runner.Phase == AttackPhase.Windup && Runner.PhaseTime > cur.Windup * 0.5f) || (Runner.Phase == AttackPhase.Recovery && Runner.PhaseTime < 0.12f)));
                Visual.Dead(!Actor.Alive);
                if (Actor.Health.Staggered && !_wasStaggered) { if (_blow >= 0.75f) Visual.Act(CharacterVisual.Move.Knock, 0.3f); else Visual.Hit(); }
                _wasStaggered = Actor.Health.Staggered;
                return;
            }
            if (Body == null) return;
            float lean = 0f, squash = 1f;
            if (Runner.Busy && Runner.Current != null)
            {
                var a = Runner.Current;
                if (Runner.Phase == AttackPhase.Windup) lean = -12f * (Runner.PhaseTime / Mathf.Max(0.01f, a.Windup));
                else if (Runner.Phase == AttackPhase.Active) { lean = 22f; squash = 0.9f; }
                else lean = 22f * (1f - Mathf.Clamp01(Runner.PhaseTime / Mathf.Max(0.01f, a.Recovery)));
            }
            if (Dodging) { lean = 35f; squash = 0.75f; }
            if (Actor.Health.Staggered) lean = -20f;
            Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.Euler(lean, 0f, 0f), 1f - Mathf.Exp(-25f * dt));
            var targetScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
            Body.localScale = Vector3.Lerp(Body.localScale, targetScale, 1f - Mathf.Exp(-20f * dt));
        }
    }
}
