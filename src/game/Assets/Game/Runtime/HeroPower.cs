using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>
    /// MasimousII's hero on the typeO Warden: mana and stamina, the five-hit chain, weapon power and element, masteries,
    /// parry with riposte, shield guard, three equipped spells (Q E R), scroll buffs, kill chains and executions.
    /// </summary>
    public sealed class HeroPower : MonoBehaviour
    {
        PlayerController _pc; Actor A => _pc.Actor; Backpack Bag => _pc.Bag;
        public float Mana { get; private set; } = 60f; public float Stamina { get; private set; } = 100f; public float MaxMana => 60f + 3f * (_pc.Progress.Level - 1) + A.Stats[StatId.MaxMana]; public float MaxStamina => 100f + 2f * (_pc.Progress.Level - 1) + A.Stats[StatId.MaxStamina];
        public readonly Dictionary<string, int> Mastery = new Dictionary<string, int>(); public readonly Dictionary<string, (float amount, float left, float dur, string name, string icon)> Buffs = new Dictionary<string, (float, float, float, string, string)>();
        public int Combo { get; private set; } public int Chain { get; private set; } public int BestChain { get; private set; } public int Parries { get; private set; } public int Executions { get; private set; } public int Casts { get; private set; } public int Orbs;
        float _comboUntil, _stamWait, _chainT, _parryT, _riposteT, _ghostT; int _level; bool _guard; readonly HashSet<Actor> _cut = new HashSet<Actor>(); ItemDef _dash;

        void Awake() { _pc = GetComponent<PlayerController>(); }
        void Start() { if (!Bag.HomeGift) { Bag.HomeGift = true; Bag.Add("scroll_home", 3); } A.Guard = Guarded; Leveled(); Mana = MaxMana; Stamina = MaxStamina; }
        public float Buff(string k) => Buffs.TryGetValue(k, out var b) ? b.amount : 0f;
        public string Class => Bag.Weapon?.Def.@class ?? ""; public static int Rank(int kills) { int r = 0; while (r < 20 && kills >= 6 * (r + 1) * (r + 2) / 2) r++; return r; } public int MasteryRank => Mastery.TryGetValue(Class, out var k) ? Rank(k) : 0;
        public bool SimGuard; public bool Guarding => _guard && _parryT <= 0f; public bool Parrying => _parryT > 0f;

        void Leveled() { _level = _pc.Progress.Level; var s = A.Stats; s.RemoveSource("level"); s.Add(new StatMod(StatId.MaxHealth, 6f * (_level - 1), 0f, "level")); s.Add(new StatMod(StatId.Damage, 0.02f * (_level - 1), 0f, "level")); }
        public bool Spend(float stam) { if (Stamina < stam) return false; Stamina -= stam; _stamWait = 0.55f; return true; }
        public void GainMana(float v) => Mana = Mathf.Min(MaxMana, Mana + v);
        public void Restore(float mana, float stam) { GainMana(mana); Stamina = Mathf.Min(MaxStamina, Stamina + stam); }

        // ---------------------------------------------------------------- weapon and element
        static readonly Color Steel = new Color(1f, 0.74f, 0.45f);
        public string Element => Buff("fire") > 0f || Bag.Weapon?.Ench == "ember" ? "fire" : Bag.Weapon?.Def.elem ?? "physical";
        public static Color Glow(string e) => e switch { "fire" => new Color(1f, 0.42f, 0.1f), "holy" => new Color(1f, 0.88f, 0.45f), "dark" or "shadow" => new Color(0.6f, 0.2f, 1f), "bleed" => new Color(1f, 0.12f, 0.12f), "ice" or "frost" => new Color(0.4f, 0.8f, 1f), "energy" => new Color(0.25f, 1f, 1f), "earth" => new Color(0.75f, 0.85f, 0.35f), _ => Steel };
        public Color Glowing => Glow(Element);
        public void Imbue(ref HitSpec h, string e, float share = 1f)
        {
            switch (e) { case "fire": h.Type = DamageType.Fire; h.ApplyBurnDps = Mathf.Max(h.ApplyBurnDps, 5f * share); break; case "holy": h.Type = DamageType.Holy; break; case "dark": case "shadow": h.Type = DamageType.Shadow; break; case "bleed": h.ApplyPoisonDps = 2.5f * share; break; case "ice": case "frost": h.Type = DamageType.Cold; h.ApplyChill = 1f; break; case "energy": h.Type = DamageType.Lightning; h.PoiseDamage *= 1.4f; break; case "earth": h.PoiseDamage *= 1.6f; h.Force *= 1.3f; break; }
        }
        public Strike.Cut Cut { get; set; } public string Special = "";

        /// <summary>How far a plain blow reaches: the arm and the weapon as it is seen in the hand (a spear is held in the middle). Dagger 1.3 m, sword 1.7 to 2.1 m, spear 2.5 m.</summary>
        public float Reach { get { var w = Bag.Weapon?.Def; string k = w?.@class ?? ""; float len = CharacterVisual.WeaponLength(k, w?.reach ?? 76f); return 0.72f + len * (k is "spear" or "lance" or "polearm" ? 0.68f : 1f); } }
        /// <summary>Turns the plain ability into this weapon's blow. The light attack becomes a five-hit chain: 3 and 5 are heavy.</summary>
        public void Arm(AbilityDef a)
        {
            if (a.Id is not ("cleave" or "sunder" or "leap")) return; var w = Bag.Weapon?.Def;
            a.Damage *= Bag.WeaponMul * (1f + 0.015f * MasteryRank + Buff("dmg") + Buff("fire")); if (w != null) { a.Poise *= w.poise; } if (a.Id != "leap") a.Range = Reach + (a.Id == "sunder" ? 0.35f : 0f);
            if (_riposteT > 0f) { _riposteT = 0f; a.Damage *= 2.5f; a.Poise *= 3f; a.Weight = 1f; FloatingText.Say(transform.position + Vector3.up * 2.6f, "RIPOSTE", new Color(1f, 0.85f, 0.4f)); }
            if (a.Id != "cleave") { Cut = Strike.Cut.Overhead; Combo = 0; return; }
            int step = Time.time < _comboUntil ? Combo % 5 + 1 : 1; if ((step == 3 || step == 5) && !Spend(9f)) step = 1; Combo = step;
            switch (step)
            {
                case 1: Cut = Strike.Cut.Right; break;
                case 2: Cut = Strike.Cut.Left; a.Windup = 0.1f; break;
                case 3: Cut = Strike.Cut.Overhead; a.Windup = 0.2f; a.Recovery = 0.26f; a.Damage *= 1.6f; a.ArcDegrees = 85f; a.Range += 0.15f; a.Weight = 0.75f; a.Force = 5f; a.Poise *= 2f; a.Lunge = 0.9f; break;
                case 4: Cut = Strike.Cut.Rising; a.Windup = 0.11f; a.Damage *= 1.15f; a.ArcDegrees = 175f; a.Lunge = 0.5f; break;
                case 5: Cut = Strike.Cut.Spin; a.Windup = 0.24f; a.Active = 0.14f; a.Recovery = 0.36f; a.Damage *= 2.1f; a.ArcDegrees = 360f; a.Range += 0.1f; a.Weight = 1f; a.Force = 8f; a.Poise *= 2.5f; a.Lunge = 0.2f; break;
            }
            Special = WeaponMoves.Shape(Class, step, a, this);
            _comboUntil = Time.time + (a.Windup + a.Active + a.Recovery) / Mathf.Max(0.3f, A.Stats[StatId.AttackSpeed]) + 0.55f;
        }
        /// <summary>The animation of the chain step.</summary>
        public void Animate(CharacterVisual v, float hitAt)
        {
            Together.Blows++; string cls = _pc.Bag.Weapon?.Def.@class ?? "";   // every kind of weapon has its own chain of blows
            void Do(CharacterVisual.Move m) => v.Act(m, hitAt); if (Combo >= 5 && cls != "" && cls != "club" && cls != "hammer") { v.Heavy(hitAt); v.Spin(hitAt, 0.3f); return; }
            switch (cls)
            {
                case "": switch (Combo) { case 1: Do(CharacterVisual.Move.Jab); return; case 2: Do(CharacterVisual.Move.Cross); return; case 3: Do(CharacterVisual.Move.Rise); return; case 4: Do(CharacterVisual.Move.Jab); return; default: Do(CharacterVisual.Move.Cross); return; }
                case "spear": case "lance": case "polearm": if (Combo == 2) v.Swing(1, hitAt); else Do(CharacterVisual.Move.Thrust); return;
                case "dagger": case "claw": switch (Combo) { case 1: v.Swing(0, hitAt); return; case 2: Do(CharacterVisual.Move.Cross); return; case 3: v.Swing(1, hitAt); return; default: Do(CharacterVisual.Move.Thrust); return; }
                case "axe": switch (Combo) { case 1: v.Swing(1, hitAt); return; case 2: v.Swing(0, hitAt); return; case 3: Do(CharacterVisual.Move.Chop); return; default: v.Swing(2, hitAt); return; }
                case "club": case "hammer": case "mace": switch (Combo) { case 1: v.Swing(0, hitAt); return; case 2: v.Swing(1, hitAt); return; case 3: v.Heavy(hitAt); return; case 4: v.Swing(2, hitAt); return; default: Do(CharacterVisual.Move.Chop); v.Spin(hitAt, 0.3f); return; }
            }
            switch (Combo) { case 1: v.Swing(0, hitAt); break; case 2: v.Swing(1, hitAt); break; case 3: v.Act(CharacterVisual.Move.Chop, hitAt); break; case 4: v.Swing(2, hitAt); break; default: v.Heavy(hitAt); v.Spin(hitAt, 0.3f); break; }
        }

        /// <summary>Everything seen and felt when the blow comes out.</summary>
        public void Show(AbilityDef a, Vector3 at, Vector3 fwd, float range, float arc, bool hit)
        {
            var c = Glowing; if (a.Id == "leap") { Strike.Ground(at, range * 0.75f, c); Strike.Slash(transform, fwd, range, 360f, Strike.Cut.Spin, c, 1f, 0.45f); FlashLight.At(at + Vector3.up, c, 13f, 9f, 0.3f); return; }
            if (a.Id == "cleave") { if (Special != "") WeaponMoves.Release(Special, a, this, A, at, fwd, range, c); return; }   // a basic blow is shown by the body and the weapon alone (owner 2026-12-30)
            Strike.Slash(transform, fwd, range, arc, Cut, c, a.Weight);   // drawn exactly as far as it hits
            if (a.Id == "sunder") { Strike.Slash(transform, fwd, range, 100f, Strike.Cut.Right, c, 1f, 0.4f); for (int i = 0; i < 3; i++) Strike.Ground(at + fwd * range * (0.45f + i * 0.25f), 0.7f - i * 0.1f, c); FlashLight.At(at + fwd * 1.5f + Vector3.up, c, 12f, 8f, 0.25f); }
            CameraRig.Shake(a.Weight >= 0.7f ? 0.22f : 0.05f);
        }

        // ---------------------------------------------------------------- parry, guard
        public void Raise() { if (_parryT > 0f || !Spend(12f)) return; _parryT = 0.24f; _guard = true; _pc.Visual?.Act(CharacterVisual.Move.Block, 0.1f); Sfx.Play("swing", transform.position, 0.3f, 1.6f); }
        /// <summary>True = the blow does nothing. In the window: a parry (attacker reels, next blow x2.5). After it: the shield eats 70%.</summary>
        bool Guarded(Actor by, ref HitSpec h)
        {
            if (_parryT > 0f && by != null)
            {
                Parries++; _parryT = 0f; Combos.Did("parry"); QuestBook.Event(ObjectiveKind.Reach, "parry"); _riposteT = 2.2f; by.Status.AddStun(1.7f); by.Knockback += (by.transform.position - transform.position).WithY(0).normalized * 3f; Restore(8f, 25f); _pc.Fury.Gain(25f); A.Health.InvulnerableTime = Mathf.Max(A.Health.InvulnerableTime, 0.35f);
                var p = transform.position + Vector3.up * 1.2f + transform.forward * 0.6f; Strike.Impact(p, transform.forward, new Color(1f, 0.9f, 0.6f), 1f, true); Strike.Shock(p, 2f, new Color(1f, 0.8f, 0.4f, 0.4f), 0.06f, 0.35f, true); FloatingText.Say(transform.position + Vector3.up * 2.5f, "PARRY", new Color(1f, 0.9f, 0.55f), 20); HitStop.Trigger(0.12f); CameraRig.Shake(0.4f); Sfx.Play("parry", p, 1f, 1.25f); return true;
            }
            if (by != null && SetAura.Moon(by)) return true;
            if (Guarding && Bag.Worn["shield"] != null && by != null && Vector3.Angle(transform.forward, (by.transform.position - transform.position).WithY(0)) < 100f && Spend(Mathf.Min(Stamina, h.BaseDamage * 0.8f)) && Stamina > 1f)
            { _pc.Visual?.ShieldBump(transform.position - by.transform.position, h.BaseDamage / 30f); h.BaseDamage *= 0.3f; h.Force *= 0.4f; h.PoiseDamage = 0f; Strike.Impact(transform.position + Vector3.up * 1.2f + transform.forward * 0.5f, transform.forward, Steel, 0.3f, false); Sfx.Play("block", transform.position, 0.8f); }
            return false;
        }

        // ---------------------------------------------------------------- kills
        public void Killed(EnemyBrain e, bool wasStunned)
        {
            var at = e.transform.position + Vector3.up * 1.2f; int orbs = e.IsBoss ? 10 : e.IsElite ? 5 : Random.Range(1, 4); for (int i = 0; i < orbs; i++) SoulOrb.Rise(at, 0.25f + i * 0.08f);
            Mastery[Class] = (Mastery.TryGetValue(Class, out var k) ? k : 0) + (e.IsElite ? 3 : 1); if (Rank(Mastery[Class]) > Rank(k) && Class != "") Hud.Feed($"{Class} mastery {Rank(Mastery[Class])}", new Color(0.6f, 0.85f, 1f));
            if (wasStunned) { Executions++; HitStop.Trigger(0.14f); CameraRig.Shake(0.5f); FloatingText.Say(at + Vector3.up, "EXECUTED", new Color(1f, 0.35f, 0.3f), 20); Strike.Impact(at, Vector3.up, new Color(1f, 0.2f, 0.15f), 1f, true); GainMana(10f); }
            Chain = _chainT > 0f ? Chain + 1 : 1; _chainT = 3.5f; BestChain = Mathf.Max(BestChain, Chain); if (Chain < 3) return;
            int bonus = 2 * Chain; Bag.Ashes += bonus; FloatingText.Say(transform.position + Vector3.up * 3f, $"x{Chain} CHAIN  +{bonus}", Chain >= 8 ? new Color(0.9f, 0.5f, 1f) : Chain >= 5 ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.9f, 0.7f), Chain >= 5 ? 20 : 16);
        }

        // ---------------------------------------------------------------- scrolls and potions
        public bool Use(int i) => Use(Bag.Bag, i); /// <summary>Drinks, eats or reads what lies in this cell of the backpack or the farmin bag.</summary>
        public bool Use(ItemStack[] box, int i)
        {
            var s = box[i]; if (s == null || !A.Alive) return false; var d = s.Def;
            if (d.type == "potion") { if ((d.heal <= 0f || A.Health.Fraction >= 0.999f) && (d.mana <= 0f || Mana >= MaxMana - 0.5f) && d.stamina <= 0f && d.boost == "") return false; if (d.boost != "") FarmBook.Taste(this, d); A.Health.Heal(d.heal * (1f + 0.04f * _level) * (d.id.StartsWith("med_") ? FarmBook.S.Heals : 1f)); Restore(d.mana, d.stamina); _pc.Visual?.Potion(); Sfx.Play("potion", transform.position); var c = d.heal > 0f ? new Color(0.9f, 0.1f, 0.1f, 0.6f) : new Color(0.2f, 0.4f, 1f, 0.6f); Fx.Ring(transform.position, 1.6f, c); Strike.Ghost(_pc.Visual?.gameObject, c * 0.8f, 0.7f); Bag.Take(box, i); return true; }
            if (d.type != "scroll" || d.boost == "") return false;
            if (d.boost == "home") { if (!HomeScroll.Read(_pc)) return false; Bag.Take(box, i); return true; }
            if (d.boost == "portal") { if (!Passage.Read(_pc)) return false; Bag.Take(box, i); return true; }
            Buffs[d.boost] = (d.amount, d.dur, d.dur, d.name, d.icon); Buffed(); var t = d.tint != null && d.tint.Length == 3 ? new Color(d.tint[0], d.tint[1], d.tint[2]) : Steel; Strike.Shock(transform.position, 3f, new Color(t.r, t.g, t.b, 0.7f), 0.04f, 0.7f); Strike.Ghost(_pc.Visual?.gameObject, t, 0.9f); Hud.Toast($"{d.name}  -  {d.dur:0} s"); Sfx.Play("key", transform.position, 0.7f, 0.8f); Bag.Take(box, i); return true;
        }
        public bool Quick(bool mana) { int best = -1; ItemStack[] from = null; float low = 1e9f; foreach (var box in new[] { Bag.Bag, Bag.Farm }) for (int i = 0; i < box.Length; i++) { var d = box[i]?.Def; if (d == null || d.type != "potion" || d.boost != "" || (mana ? d.mana : d.heal) <= 0f) continue; float v = mana ? d.mana : d.heal; if (v < low) { low = v; best = i; from = box; } } if (best < 0) { Hud.Toast(mana ? "No mana potion" : "No health potion"); return false; } return Use(from, best); }
        public void Boost(string key, float amount, float time, string name, string icon) { Buffs[key] = (amount, time, time, name, icon); Buffed(); }
        void Buffed() { var s = A.Stats; s.RemoveSource("buff"); s.Add(new StatMod(StatId.Armor, Buff("def") * 2f, 0f, "buff")); s.Add(new StatMod(StatId.CritChance, Buff("crit") + Buff("edge"), 0f, "buff")); s.Add(new StatMod(StatId.MoveSpeed, 0f, Buff("speed") + Buff("wind"), "buff")); s.Add(new StatMod(StatId.AttackSpeed, 0f, Buff("speed"), "buff")); s.Add(new StatMod(StatId.HealthRegen, Buff("regen"), 0f, "buff")); }

        // ---------------------------------------------------------------- spells
        public bool Cast(int slot, Vector3 aim)
        {
            var d = Bag.Skill(slot); if (d == null || !A.Alive || A.Status.CannotAct || _pc.Dodging || !_pc.Cooldowns.Ready(d.id)) return false; if (Mana < d.mana) { Hud.Toast("Not enough mana"); return false; }
            var dir = (aim - transform.position).WithY(0); if (dir.sqrMagnitude < 0.01f) dir = transform.forward; float dist = dir.magnitude; dir.Normalize(); _pc.Runner.Interrupt(); _pc.FaceTo(dir); Mana -= d.mana; Casts++; _pc.Cooldowns.Start(d.id, d.cd, A.Stats[StatId.CooldownReduction]);
            Release(d, dir, dist, 1f); SetPowers.Spell(this, d, dir, dist); QuestBook.Event(ObjectiveKind.Reach, "cast"); Combos.Did("spell", d.elem, d.kind, dir, dist); return true;
        }
        /// <summary>The spell itself, without mana and waiting time (echoes and combos use it too). share = how strong.</summary>
        public bool Release(ItemDef d, Vector3 dir, float dist, float share)
        {
            float dmg = share * d.dmg * 11f * (1f + A.Stats[StatId.SpellPower]) * (1f + 0.02f * (_level - 1)); var c = Glow(d.elem); var h = new HitSpec { BaseDamage = dmg, Type = DamageType.Physical, Force = 4f, PoiseDamage = 25f, Weight = 0.6f }; Imbue(ref h, d.elem, 1.5f); var hand = transform.position + Vector3.up * 1.25f + dir * 0.7f; FlashLight.At(hand, c, 18f, 7f, 0.25f);
            switch (d.kind)
            {
                case "fireball": _pc.Visual?.Act(CharacterVisual.Move.Throw, 0.12f); SpellBolt.Fire(hand, dir, 17f, h, A, c, 2.4f, 0.32f, false); Sfx.Play("explode", hand, 0.35f, 1.6f); break;
                case "pulse": _pc.Visual?.Act(CharacterVisual.Move.Cast, 0.12f); for (int i = -1; i <= 1; i++) SpellBolt.Fire(hand, Quaternion.Euler(0, i * 14f, 0) * dir, 13f, h, A, c, 0f, 0.45f, true); Strike.Shock(hand, 2.2f, new Color(c.r, c.g, c.b, 0.5f), 0.06f, 0.4f, true); Sfx.Play("boss_phase", hand, 0.4f, 1.8f); break;
                case "nova":
                    _pc.Visual?.Act(CharacterVisual.Move.Cast, 0.15f); Strike.Ground(transform.position, 2.4f, c); for (int i = 0; i < 3; i++) Strike.Shock(transform.position + Vector3.up * (0.1f + i * 0.5f), 5.5f - i, new Color(c.r, c.g, c.b, 0.9f), 0.05f, 0.55f + i * 0.12f); FlashLight.At(transform.position + Vector3.up * 2f, c, 26f, 14f, 0.6f); Physical.Push(transform.position, dir, 5.5f, 360f, 7f);
                    foreach (var t in Actor.Query(transform.position, dir, 5.5f, 360f, Team.Player)) { t.TakeHit(h, A, transform.position); t.Status.AddStun(0.5f); } A.Health.Heal(A.Health.Max * 0.06f); CameraRig.Shake(0.5f); Sfx.Play("explode", transform.position, 0.7f, 1.3f); break;
                case "spikes": _pc.Visual?.Act(CharacterVisual.Move.Chop, 0.15f); GroundMark.At(transform.position + dir * 4.5f, 3.2f, c, GroundMark.Level(2f)); StoneThorns.Line(transform.position + dir * 1.3f, dir, 8, h, A, c); Sfx.Play("stone", transform.position, 1f, 0.7f); break;
                case "dash": case "shadowdash": bool sh = d.kind == "shadowdash"; _dash = d; _cut.Clear(); _dashHit = h; _pc.Dash(dir, sh ? Mathf.Clamp(dist, 3f, 9f) : 6.5f, sh ? 0.2f : 0.26f); _pc.Visual?.Act(CharacterVisual.Move.Thrust, 0.12f); Strike.Slash(transform, dir, 3f, 60f, Strike.Cut.Thrust, c, 1f, 0.4f); if (sh) { Strike.Shock(transform.position, 2f, new Color(c.r, c.g, c.b, 0.8f), 0.07f, 0.4f); Particles.Puff(transform.position, 2f); } Sfx.Play("swing", transform.position, 1f, 0.7f); break;
                default: return Spells.Release(d.kind, this, A, dir, dist, h, c);
            }
            return true;
        }
        HitSpec _dashHit; public Vector3? SimAim; public int SimCast;

        int _wish; float _wishAt;   // a spell pressed a moment too early still comes out
        void UseHome() { int i = System.Array.FindIndex(Bag.Bag, s => s?.Def.boost == "home"); if (i >= 0) Use(i); else Hud.Toast("No Scroll of Home Town (Odile and Bram sell it)"); }
        void UsePassage() { int i = System.Array.FindIndex(Bag.Bag, s => s?.Def.boost == "portal"); if (i >= 0) Use(i); else Hud.Toast("No Scroll of Passage"); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || A.Health == null) return; if (_pc.Progress.Level != _level) { Leveled(); Bag.Touch(); A.Health.Heal(9999f); Restore(999f, 999f); Hud.Toast($"Level {_level}!"); Strike.Ground(transform.position, 2f, new Color(1f, 0.8f, 0.3f)); Strike.Ghost(_pc.Visual?.gameObject, new Color(1.5f, 1.1f, 0.4f), 1.2f); FlashLight.At(transform.position + Vector3.up * 2, new Color(1f, 0.8f, 0.4f), 50f, 12f, 1f); Sfx.Play("key", transform.position, 1f, 0.7f); }
            Mana = Mathf.Min(MaxMana, Mana + (2.5f + MaxMana * 0.015f) * dt); if ((_stamWait -= dt) <= 0f && !_guard) Stamina = Mathf.Min(MaxStamina, Stamina + 38f * dt); _parryT -= dt; _riposteT -= dt; if (_chainT > 0f && (_chainT -= dt) <= 0f) Chain = 0;
            if (Buffs.Count > 0) { bool ch = false; foreach (var k in Buffs.Keys.ToList()) { var b = Buffs[k]; b.left -= dt; if (b.left <= 0f) { Buffs.Remove(k); ch = true; } else Buffs[k] = b; } if (ch) Buffed(); }
            SetPowers.Orbit(this);
            if (_dash != null)
            {
                if (!_pc.Dodging) { if (_dash.kind == "shadowdash") { var c = Glow("dark"); Strike.Ground(transform.position, 1.4f, c); foreach (var t in Actor.Query(transform.position, transform.forward, 2.4f, 360f, Team.Player)) if (_cut.Add(t)) t.TakeHit(_dashHit, A, transform.position); } _dash = null; }
                else foreach (var t in Actor.Query(transform.position, transform.forward, 1.5f, 360f, Team.Player)) if (_cut.Add(t)) { t.TakeHit(_dashHit, A, transform.position - transform.forward); Strike.Slash(transform, transform.forward, 2.2f, 120f, _cut.Count % 2 == 0 ? Strike.Cut.Left : Strike.Cut.Right, Glow(_dash.elem), 0.8f); }
            }
            if (_pc.Dodging && (_ghostT -= dt) <= 0f) { _ghostT = 0.045f; Strike.Ghost(_pc.Visual?.gameObject, _dash != null ? Glow(_dash.elem) * 0.9f : new Color(0.25f, 0.4f, 0.6f), 0.28f); }
            if (!A.Alive || PauseMenu.Open) { _guard = false; return; } var kb = Keyboard.current; if (SimCast > 0) { Cast(SimCast - 1, SimAim ?? transform.position + transform.forward * 4f); SimCast = 0; }
            if (!Hud.PanelOpen) { int sp = Pad.Spell; if (sp > 0) { _wish = sp; _wishAt = Time.time + 0.3f; } if (_wish > 0 && (Cast(_wish - 1, _pc.Cursor()) || Time.time > _wishAt || Mana < (Bag.Skill(_wish - 1)?.mana ?? 0f))) _wish = 0; if (Pad.Parry) Raise(); if (Pad.Red) Quick(false); if (Pad.Blue) Quick(true); if (Pad.Passage) UsePassage(); }
            if (Pad.Active) { if (!Pad.Guard && !SimGuard && _parryT <= 0f) _guard = false; return; } if (kb == null) return;
            if (!Hud.PanelOpen || BackpackUi.Open)
            {
                bool talk = Npc.All.Any(n => (n.transform.position - transform.position).sqrMagnitude < 9f) || Station.All.Any(s => s.Near) || Remnant.All.Any(s => s.Near); if (!BackpackUi.Open) { if (kb.qKey.wasPressedThisFrame) Cast(0, _pc.Cursor()); if (kb.eKey.wasPressedThisFrame && !talk) Cast(1, _pc.Cursor()); if (kb.rKey.wasPressedThisFrame) Cast(2, _pc.Cursor()); if (kb.leftShiftKey.wasPressedThisFrame) Raise(); }
                if (kb.digit3Key.wasPressedThisFrame) Quick(false); if (kb.digit4Key.wasPressedThisFrame) Quick(true); if (kb.tKey.wasPressedThisFrame) UsePassage(); if (kb.hKey.wasPressedThisFrame) UseHome();
            }
            if (!kb.leftShiftKey.isPressed && !SimGuard && _parryT <= 0f) _guard = false;
        }

        public IEnumerable<string> Lines() { foreach (var kv in Mastery) yield return $"k|{kv.Key}|{kv.Value}"; }
        public void Load(IEnumerable<string> lines) { Mastery.Clear(); foreach (var l in lines) { var p = l.Split('|'); if (p[0] == "k") Mastery[p[1]] = int.Parse(p[2]); } }
    }
}
