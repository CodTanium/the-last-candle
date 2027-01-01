using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>What the unique powers of legendary things and full sets do (names and words: Core/Powers.cs). The backpack knows which ones are worn; blows, spells, kills and dodges call in here. A power never sets off another one.</summary>
    public static class SetPowers
    {
        static bool _busy; static int _blows; static float _second, _steam, _storm, _frost, _heal, _healAt; static readonly Dictionary<string, int> _used = new Dictionary<string, int>();
        /// <summary>How often each power worked (tests).</summary>
        public static int Used(string id) => _used.TryGetValue(id, out var n) ? n : 0; public static void Reset() { _used.Clear(); _blows = 0; _second = _steam = _storm = _frost = 0f; _heal = 0f; }
        static HeroPower Hero => PlayerController.Instance != null ? PlayerController.Instance.Power : null;
        public static bool Has(string id) { var pc = PlayerController.Instance; return pc != null && pc.Bag != null && pc.Bag.Has(id); }
        internal static void Count(string id) => _used[id] = Used(id) + 1;
        static bool Boss(Actor a) => a.TryGetComponent<EnemyBrain>(out var e) && e.IsBoss;
        /// <summary>Damage of a power: grows with the weapon and the level.</summary>
        public static float Base(PlayerController pc) => 9f * pc.Bag.WeaponMul * (1f + 0.02f * (pc.Progress.Level - 1));
        internal static void Hit(Actor a, HitSpec h, Vector3 from) { bool was = _busy; _busy = true; try { a.TakeHit(h, PlayerController.Instance.Actor, from); } finally { _busy = was; } }

        // ---- in the middle of a hit
        /// <summary>Last word: this blow ends a common enemy.</summary>
        public static bool Ends(Actor a, in DamageResult r) { if (_busy || !Has("execute") || a.Health.Fraction > 0.2f || r.Amount >= a.Health.Health || Boss(a)) return false; Count("execute"); FloatingText.Say(a.transform.position + Vector3.up * 2.4f, "LAST WORD", new Color(1f, 0.4f, 0.3f), 16); return true; }
        /// <summary>Second dawn: the hero should have died, but stands.</summary>
        public static bool Saved(Actor hero)
        {
            if (PlayerController.Instance != null && PlayerController.Instance.Actor == hero && SetAura.Guardian(hero)) return true;
            if (!Has("second") || Time.time < _second || PlayerController.Instance.Actor != hero) return false; _second = Time.time + 90f; Count("second"); hero.Health.Heal(hero.Health.Max * 0.5f); hero.Health.InvulnerableTime = 1.5f; var p = hero.transform.position; Juice.Pillar(p, new Color(1f, 0.8f, 0.4f), 2.2f, 12f, 1.4f); Strike.Shock(p, 5f, new Color(1f, 0.8f, 0.4f, 0.9f)); FloatingText.Say(p + Vector3.up * 2.8f, "SECOND DAWN", new Color(1f, 0.85f, 0.45f), 22); return true;
        }
        /// <summary>After a hit by the hero, or on the hero.</summary>
        public static void Landed(Actor a, Actor by, in DamageResult r, HitReaction re)
        {
            if (_busy) return; var pc = PlayerController.Instance; if (pc == null) return;
            if (a == pc.Actor)
            {
                if (by == null || !by.Alive || !Has("thorns") || r.Amount <= 0f) return; Count("thorns"); Hit(by, new HitSpec { BaseDamage = r.Amount * 0.6f + Base(pc) * 0.5f, Type = DamageType.Physical, PoiseDamage = 20f, Weight = 0.4f, Force = 3f }, a.transform.position); return;
            }
            if (Has("leech") && r.Weight < 0.99f + 1f) { _heal += r.Amount * 0.04f; if (Time.time > _healAt) { _healAt = Time.time + 0.5f; Count("leech"); pc.Actor.Health.Heal(Mathf.Min(_heal, pc.Actor.Health.Max * 0.05f)); _heal = 0f; } }
            if (r.Crit && Time.time > _storm && Has("storm")) { _storm = Time.time + 0.35f; Count("storm"); Spells.Leap(a, Base(pc) * 0.8f, 3, HeroPower.Glow("energy"), Hero); }
        }

        // ---- what the hero does
        public static void Blow(HeroPower p, AbilityDef a, Vector3 at, Vector3 fwd, List<Actor> hit)
        {
            var pc = PlayerController.Instance; if (hit.Count == 0 || pc == null) return; _blows++;
            if (Has("lantern") && _blows % 5 == 0) { Count("lantern"); Spells.Light(hit[0].transform.position, Base(pc) * 2.2f, 2.2f); }
            if (Has("pull") && (a.Weight >= 0.7f || a.Id != "cleave")) { Count("pull"); foreach (var t in Actor.Query(at, fwd, 6.5f, 360f, Team.Player)) if (!Boss(t)) { var d = (at - t.transform.position).WithY(0); if (d.magnitude > 1.6f) t.Knockback = d.normalized * Mathf.Min(13f, d.magnitude * 3.2f); } Strike.Shock(at, 5f, new Color(0.55f, 0.3f, 1f, 0.5f)); }
        }
        public static void Spell(HeroPower p, ItemDef d, Vector3 dir, float dist) { if (!Has("echo") || d.kind is "dash" or "shadowdash" or "ward") return; Count("echo"); p.StartCoroutine(Echo(p, d, dir, dist)); }
        static IEnumerator Echo(HeroPower p, ItemDef d, Vector3 dir, float dist) { yield return new WaitForSeconds(0.45f); if (p == null || !PlayerController.Instance.Actor.Alive) yield break; p.Release(d, dir, dist, 0.5f); }
        public static void Dodged(HeroPower p)
        {
            if (Has("windstep")) { Count("windstep"); p.Restore(0f, 20f); p.Boost("wind", 0.35f, 3f, "Windstep", "sp_wind-sky-1"); }
            if (Has("shade")) { Count("shade"); var hp = PlayerController.Instance.Actor.Health; hp.InvulnerableTime = Mathf.Max(hp.InvulnerableTime, 1f); p.Boost("edge", 1f, 2f, "Shade", "rm_gemBlue"); Particles.Puff(p.transform.position + Vector3.up * 0.6f, 1.6f); }
            if (!Has("steam") || Time.time < _steam) return; _steam = Time.time + 1.2f; Count("steam"); p.StartCoroutine(Steam(p.transform.position));
        }
        static IEnumerator Steam(Vector3 at)
        {
            var pc = PlayerController.Instance; for (int i = 0; i < 6; i++) { Particles.Puff(at + new Vector3(Random.Range(-1f, 1f), 0.3f, Random.Range(-1f, 1f)), 2.5f); foreach (var t in Actor.Query(at, Vector3.forward, 2.6f, 360f, Team.Player)) Hit(t, new HitSpec { BaseDamage = Base(pc) * 0.4f, Type = DamageType.Fire, ApplyBurnDps = 4f, Weight = 0.15f }, at); yield return new WaitForSeconds(0.4f); }
        }
        public static void Slain(HeroPower p, EnemyBrain e)
        {
            var pc = PlayerController.Instance; if (pc == null || e == null) return; var at = e.transform.position;
            if (Has("greed")) { Count("greed"); pc.Bag.Ashes += Mathf.CeilToInt(e.Actor.XpValue * 0.55f * (e.Small ? 0.25f : 1f)); }
            if (Has("feast") && pc.Actor.Alive) { Count("feast"); pc.Actor.Health.Heal(pc.Actor.Health.Max * 0.05f); }
            if (Has("fortune")) { Count("fortune"); pc.Bag.Ashes += Mathf.CeilToInt(e.Actor.XpValue * 0.33f * (e.Small ? 0.25f : 1f)); if (!e.Small && Random.value < 0.1f) LootDrop.Spawn(at, false, true, at + Vector3.up); }
            if (Has("haste")) { Count("haste"); p.Boost("speed", 0.2f, 4f, "Running wolf", "sp_wind-sky-1"); }
            if (_busy) return;   // frost or fire of a power does not go on for ever
            if (Has("frost") && Time.time > _frost) { _frost = Time.time + 0.25f; Count("frost"); var c = HeroPower.Glow("ice"); Strike.Shock(at + Vector3.up * 0.3f, 3f, new Color(c.r, c.g, c.b, 0.8f)); Strike.Ground(at, 1f, c); foreach (var t in Actor.Query(at, Vector3.forward, 3.2f, 360f, Team.Player)) Hit(t, new HitSpec { BaseDamage = Base(pc) * 0.8f, Type = DamageType.Cold, ApplyChill = 2f, Weight = 0.3f, Force = 2f }, at); }
            if (Has("wildfire") && e.Actor.Status.BurnTime > 0f) { Count("wildfire"); int n = 0; var c = HeroPower.Glow("fire"); foreach (var t in Actor.Query(at, Vector3.forward, 4f, 360f, Team.Player)) { if (n++ >= 4) break; t.Status.AddBurn(6f + Base(pc) * 0.3f, 4f); Strike.Star4(t.transform.position + Vector3.up, 1.2f, c); } }
        }

        // ---- three embers round the hero (called by Combos.Tick)
        static float _turn, _burn; static readonly Transform[] _embers = new Transform[3];
        public static void Orbit(HeroPower p)
        {
            SetAura.Tick(p); bool on = Has("orbit") && p != null; if (!on) { if (_embers[0] != null) foreach (var e in _embers) if (e != null) Object.Destroy(e.gameObject); _embers[0] = null; return; }
            var c = HeroPower.Glow("fire"); if (_embers[0] == null) for (int i = 0; i < 3; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(g.GetComponent<Collider>()); g.name = "ember"; g.transform.localScale = Vector3.one * 0.2f; var r = g.GetComponent<Renderer>(); r.sharedMaterial = Fx.AddMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", c * 3f); r.SetPropertyBlock(b); _embers[i] = g.transform; }
            _turn += Time.deltaTime * 150f; bool burn = (_burn -= Time.deltaTime) <= 0f; if (burn) _burn = 0.25f; for (int i = 0; i < 3; i++) { if (_embers[i] == null) continue; var q = p.transform.position + Quaternion.Euler(0, _turn + i * 120f, 0) * Vector3.forward * 2f; _embers[i].position = q + Vector3.up * 1.1f; if (!burn) continue; foreach (var t in Actor.Query(q, Vector3.forward, 0.8f, 360f, Team.Player)) { Count("orbit"); Hit(t, new HitSpec { BaseDamage = Base(PlayerController.Instance) * 0.45f, Type = DamageType.Fire, ApplyBurnDps = 4f, Weight = 0.15f }, q); } }
        }
    }
}
